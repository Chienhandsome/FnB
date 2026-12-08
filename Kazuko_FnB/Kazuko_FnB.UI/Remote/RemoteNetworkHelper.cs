using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using Kazuko_FnB.Services.Remote;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.UI
{
    internal sealed class NetworkIpOption
    {
        public string Ip { get; set; }
        public string AdapterName { get; set; }
        public bool HasDefaultGateway { get; set; }
        public string DisplayText { get; set; }

        public override string ToString()
        {
            return DisplayText ?? Ip ?? "";
        }
    }

    internal sealed class NetworkSetupResult
    {
        public bool Ok { get; set; }
        public bool CancelledByUser { get; set; }
        public string Message { get; set; }
    }

    internal sealed class PingTestResult
    {
        public bool Ok { get; set; }
        public string Url { get; set; }
        public string Message { get; set; }
    }

    /// <summary>
    /// Hỗ trợ mạng nội bộ cho tab "Từ xa": liệt kê IPv4 (ưu tiên card có default gateway),
    /// kiểm tra hồ sơ mạng Windows Public/Private không cần admin, chạy netsh qua UAC, và gọi /ping tự kiểm tra.
    /// </summary>
    internal static class RemoteNetworkHelper
    {
        private const int ErrorCancelled = 1223;
        private const int NlmEnumNetworkConnected = 1;
        private const int NlmCategoryPublic = 0;

        public static List<NetworkIpOption> GetLocalIpv4Options()
        {
            var result = new List<NetworkIpOption>();
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up)
                        continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                        continue;

                    IPInterfaceProperties props = nic.GetIPProperties();
                    bool hasGateway = HasIpv4Gateway(props);
                    foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                    {
                        if (ua.Address == null || ua.Address.AddressFamily != AddressFamily.InterNetwork)
                            continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("169.254.", StringComparison.Ordinal) || ip == "127.0.0.1")
                            continue;
                        result.Add(new NetworkIpOption
                        {
                            Ip = ip,
                            AdapterName = nic.Name ?? "",
                            HasDefaultGateway = hasGateway,
                            DisplayText = hasGateway
                                ? ip + " (" + nic.Name + " — mặc định)"
                                : ip + " (" + nic.Name + ")"
                        });
                    }
                }
            }
            catch
            {
            }

            result.Sort((a, b) =>
            {
                int gw = b.HasDefaultGateway.CompareTo(a.HasDefaultGateway);
                if (gw != 0) return gw;
                return string.Compare(a.Ip, b.Ip, StringComparison.Ordinal);
            });
            return result;
        }

        public static string GetDefaultIpv4(IList<NetworkIpOption> options)
        {
            if (options != null && options.Count > 0)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (options[i].HasDefaultGateway && !string.IsNullOrEmpty(options[i].Ip))
                        return options[i].Ip;
                }
                if (!string.IsNullOrEmpty(options[0].Ip))
                    return options[0].Ip;
            }
            return "127.0.0.1";
        }

        /// <summary>
        /// Kiểm tra xem máy có đang kết nối mạng Windows ở chế độ Public hay không (không cần quyền admin).
        /// Trả null nếu không phát hiện được.
        /// </summary>
        public static bool? IsActiveNetworkPublic()
        {
            object mgr = null;
            try
            {
                Type nlmType = Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B"));
                if (nlmType == null)
                    return null;
                mgr = Activator.CreateInstance(nlmType);
                dynamic dMgr = mgr;
                dynamic networks = dMgr.GetNetworks(NlmEnumNetworkConnected);
                bool anyConnected = false;
                bool anyPublic = false;
                foreach (dynamic net in networks)
                {
                    anyConnected = true;
                    int cat = (int)net.GetCategory();
                    if (cat == NlmCategoryPublic)
                        anyPublic = true;
                    Marshal.FinalReleaseComObject(net);
                }
                Marshal.FinalReleaseComObject(networks);
                return anyConnected ? (bool?)anyPublic : null;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (mgr != null)
                {
                    try { Marshal.FinalReleaseComObject(mgr); } catch { }
                }
            }
        }

        /// <summary>
        /// Chạy 2 lệnh netsh qua UAC (Verb="runas"): đăng ký URL ACL bằng SDDL (không phụ thuộc ngôn ngữ Windows)
        /// và mở cổng tường lửa cho mạng Private/Domain. Từ chối UAC thì báo, không văng lỗi.
        /// </summary>
        public static NetworkSetupResult RunNetworkSetupElevated(int port)
        {
            int p = RemoteOrderSettings.NormalizePort(port);
            string ruleName = "Kazuko FnB Order tu xa " + p;
            string urlPrefix = "http://+:" + p + "/";

            // Bước 1: đăng ký urlacl (dùng SDDL cho Everyone để hoạt động cả trên Windows tiếng Việt/Anh).
            NetworkSetupResult r1 = RunElevatedNetsh(
                "http add urlacl url=" + urlPrefix + " sddl=D:(A;;GX;;;WD)",
                "đăng ký địa chỉ nghe HTTP");
            if (r1.CancelledByUser)
                return r1;

            // Bước 2: mở cổng tường lửa Windows cho Private và Domain.
            NetworkSetupResult r2 = RunElevatedNetsh(
                "advfirewall firewall add rule name=\"" + ruleName + "\" dir=in action=allow protocol=TCP localport=" + p + " profile=private,domain",
                "mở cổng tường lửa Windows");
            if (r2.CancelledByUser)
                return r2;

            if (!r2.Ok)
                return r2;

            // Lưu ý: urlacl có thể trả mã 1 nếu đã được đăng ký sẵn từ lần trước; báo rõ để người dùng bật thử server.
            string msg = r1.Ok
                ? "Đã cài đặt mạng thành công cho cổng " + p + " (URL ACL + tường lửa Private/Domain)."
                : "Đã mở tường lửa cho cổng " + p + ". Đăng ký URL ACL trả mã khác 0 (có thể cổng đã được đăng ký trước đó); bạn hãy thử bật server.";
            return new NetworkSetupResult { Ok = true, Message = msg };
        }

        private static NetworkSetupResult RunElevatedNetsh(string arguments, string stepLabel)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = arguments,
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process proc = Process.Start(psi))
                {
                    if (proc == null)
                        return new NetworkSetupResult { Ok = false, Message = "Không khởi chạy được lệnh netsh (" + stepLabel + ")." };
                    proc.WaitForExit(30000);
                    return new NetworkSetupResult
                    {
                        Ok = proc.ExitCode == 0,
                        Message = proc.ExitCode == 0
                            ? "OK"
                            : "Lệnh netsh (" + stepLabel + ") kết thúc với mã lỗi " + proc.ExitCode + "."
                    };
                }
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == ErrorCancelled)
                {
                    return new NetworkSetupResult
                    {
                        Ok = false,
                        CancelledByUser = true,
                        Message = "Bạn đã từ chối cấp quyền quản trị (UAC). Chưa hoàn tất cài đặt mạng."
                    };
                }
                return new NetworkSetupResult { Ok = false, Message = "Lỗi chạy netsh (" + stepLabel + "): " + ex.Message };
            }
            catch (Exception ex)
            {
                return new NetworkSetupResult { Ok = false, Message = "Lỗi chạy netsh (" + stepLabel + "): " + ex.Message };
            }
        }

        /// <summary>Gọi http://&lt;host&gt;:&lt;port&gt;/ping với timeout 3 giây trên luồng nền.</summary>
        public static PingTestResult TestPing(string host, int port)
        {
            string h = (host ?? "").Trim();
            int p = RemoteOrderSettings.NormalizePort(port);
            if (h.Length == 0)
            {
                return new PingTestResult
                {
                    Ok = false,
                    Url = "",
                    Message = "Không xác định được địa chỉ IP để kiểm tra."
                };
            }

            string url = "http://" + h + ":" + p + "/ping";
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = 3000;
                req.ReadWriteTimeout = 3000;
                req.Proxy = null;

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (var reader = new StreamReader(stream ?? Stream.Null, Encoding.UTF8))
                {
                    string body = reader.ReadToEnd();
                    JObject json = JObject.Parse(body);
                    bool ok = json["ok"] != null && json["ok"].Value<bool>();
                    if (resp.StatusCode == HttpStatusCode.OK && ok)
                    {
                        return new PingTestResult
                        {
                            Ok = true,
                            Url = url,
                            Message = "Kiểm tra thành công: máy quầy phản hồi tốt tại " + url + ".\r\n" +
                                      "Nếu điện thoại vẫn không vào được, hãy kiểm tra: Wi-Fi nội bộ (không dùng 4G / Wi-Fi khách), " +
                                      "mạng Windows đang ở chế độ Private và tường lửa đã mở cổng " + p + "."
                        };
                    }
                }
                return new PingTestResult
                {
                    Ok = false,
                    Url = url,
                    Message = "Phản hồi từ " + url + " không hợp lệ. Kiểm tra xem cổng " + p + " có bị ứng dụng khác chiếm không."
                };
            }
            catch (Exception ex)
            {
                return new PingTestResult
                {
                    Ok = false,
                    Url = url,
                    Message = "Không kết nối được tới " + url + " (" + ex.Message + ").\r\n" +
                              "Gợi ý: đảm bảo đã bật \"Cho phép order từ xa\", bấm \"Cài đặt mạng\", " +
                              "chọn đúng IP máy quầy và kiểm tra tường lửa / chuyển cổng router."
                };
            }
        }

        private static bool HasIpv4Gateway(IPInterfaceProperties props)
        {
            if (props == null || props.GatewayAddresses == null)
                return false;
            foreach (GatewayIPAddressInformation gw in props.GatewayAddresses)
            {
                if (gw.Address != null &&
                    gw.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.Any.Equals(gw.Address))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
