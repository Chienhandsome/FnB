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
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    internal sealed class NetworkIpOption
    {
        public string Ip { get; set; }
        public string AdapterName { get; set; }
        public bool HasDefaultGateway { get; set; }
        public bool IsPhysical { get; set; }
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
            var virtuals = new List<NetworkIpOption>();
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
                    // tu-xa-may-khac §2: bỏ card ảo (Hyper-V, VirtualBox, VMware, WSL, VPN...) để QR không in IP card ảo.
                    // Máy quầy là máy ảo thì mọi card đều ảo: khi đó vẫn dùng danh sách card ảo.
                    bool isVirtual = IsVirtualAdapter(nic);

                    IPInterfaceProperties props = nic.GetIPProperties();
                    bool hasGateway = HasIpv4Gateway(props);
                    bool physical = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                                    nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                                    nic.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet ||
                                    nic.NetworkInterfaceType == NetworkInterfaceType.FastEthernetT;
                    foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                    {
                        if (ua.Address == null || ua.Address.AddressFamily != AddressFamily.InterNetwork)
                            continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("169.254.", StringComparison.Ordinal) || ip == "127.0.0.1")
                            continue;
                        (isVirtual ? virtuals : result).Add(new NetworkIpOption
                        {
                            Ip = ip,
                            AdapterName = nic.Name ?? "",
                            HasDefaultGateway = hasGateway,
                            IsPhysical = physical,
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
            if (result.Count == 0)
                result = virtuals;

            result.Sort((a, b) =>
            {
                int gw = b.HasDefaultGateway.CompareTo(a.HasDefaultGateway);
                if (gw != 0) return gw;
                int phy = b.IsPhysical.CompareTo(a.IsPhysical);
                if (phy != 0) return phy;
                return string.Compare(a.Ip, b.Ip, StringComparison.Ordinal);
            });
            return result;
        }

        private static readonly string[] VirtualAdapterKeywords =
        {
            "hyper-v", "vethernet", "virtualbox", "vmware", "wsl", "tap-", "tap ", "npcap", "loopback",
            "bluetooth", "vpn", "virtual", "tunnel", "wintun", "zerotier", "hamachi", "tailscale", "wireguard"
        };

        /// <summary>Card mạng ảo nhận theo tên hoặc mô tả (không phân biệt hoa thường).</summary>
        internal static bool IsVirtualAdapter(NetworkInterface nic)
        {
            string text = ((nic.Name ?? "") + " | " + (nic.Description ?? "")).ToLowerInvariant();
            for (int i = 0; i < VirtualAdapterKeywords.Length; i++)
            {
                if (text.IndexOf(VirtualAdapterKeywords[i], StringComparison.Ordinal) >= 0)
                    return true;
            }
            return false;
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

        private static readonly string DefaultRangeText = RemoteOrderSettings.DefaultPort + "-" + RemoteOrderSettings.LastDefaultPort;

        /// <summary>Tên luật tường lửa của cổng (dùng chung cho cài đặt và tự kiểm).</summary>
        public static string FirewallRuleName(int port)
        {
            int p = RemoteOrderSettings.NormalizePort(port);
            return AppBrand.Name + " Order " + (RemoteOrderSettings.IsDefaultRange(p) ? DefaultRangeText : p.ToString());
        }

        /// <summary>
        /// Cài mạng cho cổng qua MỘT lần UAC (tu-xa-may-khac §2, Chiến chốt 14/12): chạy file .cmd quyền quản trị gồm
        /// (1) đăng ký lại URL ACL bằng SDDL Everyone (không phụ thuộc ngôn ngữ Windows); cổng trong dải mặc định thì
        /// cài cả dải, để lần sau cổng bận tự nhảy sang cổng khác mà không hỏi quyền lại;
        /// (2) xóa luật tường lửa cũ cùng tên rồi thêm luật mở cổng cho MỌI profile (kể cả Public) với remoteip=localsubnet (chỉ máy cùng LAN).
        /// Mã trả của từng bước ghi ra file kết quả; bước nào hỏng thì báo đúng bước đó. Từ chối UAC thì báo, không văng lỗi.
        /// </summary>
        public static NetworkSetupResult RunNetworkSetupElevated(int port)
        {
            int p = RemoteOrderSettings.NormalizePort(port);
            string ruleName = FirewallRuleName(p);
            bool range = RemoteOrderSettings.IsDefaultRange(p);
            string ports = range ? DefaultRangeText : p.ToString();
            string stamp = Guid.NewGuid().ToString("N");
            string script = Path.Combine(Path.GetTempPath(), "kivaro-net-" + stamp + ".cmd");
            string resultFile = Path.Combine(Path.GetTempPath(), "kivaro-net-" + stamp + ".txt");
            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("set ACL=0");
            sb.AppendLine(range
                ? "for /L %%p in (" + RemoteOrderSettings.DefaultPort + ",1," + RemoteOrderSettings.LastDefaultPort + ") do call :acl %%p"
                : "call :acl " + p);
            sb.AppendLine(">\"" + resultFile + "\" echo urlacl=%ACL%");
            sb.AppendLine("netsh advfirewall firewall delete rule name=\"" + ruleName + "\" >nul 2>&1");
            sb.AppendLine("netsh advfirewall firewall add rule name=\"" + ruleName + "\" dir=in action=allow protocol=TCP localport=" + ports +
                          " profile=any remoteip=localsubnet >nul 2>&1");
            sb.AppendLine(">>\"" + resultFile + "\" echo firewall=%errorlevel%");
            sb.AppendLine("exit /b 0");
            sb.AppendLine(":acl");
            sb.AppendLine("netsh http delete urlacl url=http://+:%1/ >nul 2>&1");
            sb.AppendLine("netsh http add urlacl url=http://+:%1/ sddl=D:(A;;GX;;;WD) >nul 2>&1 || set ACL=1");
            sb.AppendLine("exit /b 0");
            try
            {
                File.WriteAllText(script, sb.ToString(), Encoding.ASCII);
                NetworkSetupResult run = RunElevatedScript(script);
                if (!run.Ok)
                    return run;
                return ReadSetupResult(resultFile, p);
            }
            catch (Exception ex)
            {
                return new NetworkSetupResult { Ok = false, Message = "Lỗi cài đặt mạng: " + UserError.Text(ex) };
            }
            finally
            {
                TryDelete(script);
                TryDelete(resultFile);
            }
        }

        private static NetworkSetupResult ReadSetupResult(string resultFile, int port)
        {
            if (!File.Exists(resultFile))
                return new NetworkSetupResult { Ok = false, Message = "Không đọc được kết quả cài đặt mạng (chưa chạy hết các bước). Bấm \"Cài đặt mạng\" để thử lại với quyền quản trị." };
            int urlacl = -1, firewall = -1;
            foreach (string line in File.ReadAllLines(resultFile))
            {
                string[] kv = line.Trim().Split('=');
                int code;
                if (kv.Length != 2 || !int.TryParse(kv[1].Trim(), out code))
                    continue;
                if (kv[0] == "urlacl") urlacl = code;
                else if (kv[0] == "firewall") firewall = code;
            }
            var errors = new List<string>();
            if (urlacl != 0)
                errors.Add("Bước 1 (cho phép nhận kết nối) chưa xong, mã " + urlacl + ".");
            if (firewall != 0)
                errors.Add("Bước 2 (mở cổng " + port + " trên tường lửa Windows) chưa xong, mã " + firewall + ".");
            if (errors.Count > 0)
            {
                return new NetworkSetupResult
                {
                    Ok = false,
                    Message = "Cài đặt mạng chưa xong:\r\n" + string.Join("\r\n", errors) +
                              "\r\nBấm \"Cài đặt mạng\" để thử lại với quyền quản trị."
                };
            }
            return new NetworkSetupResult
            {
                Ok = true,
                Message = "Đã cài đặt mạng cho cổng " + port + ": điện thoại cùng mạng Wi-Fi của quán vào được máy quầy."
            };
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }

        private static NetworkSetupResult RunElevatedScript(string scriptPath)
        {
            const string stepLabel = "cài đặt mạng";
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c \"\"" + scriptPath + "\"\"",
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                using (Process proc = Process.Start(psi))
                {
                    if (proc == null)
                        return new NetworkSetupResult { Ok = false, Message = "Không khởi chạy được lệnh " + stepLabel + "." };
                    if (!proc.WaitForExit(60000))
                        return new NetworkSetupResult { Ok = false, Message = "Lệnh " + stepLabel + " chạy quá lâu (quá 60 giây). Bấm \"Cài đặt mạng\" để thử lại." };
                    return new NetworkSetupResult { Ok = true, Message = "OK" };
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
                        Message = "Bạn đã từ chối cấp quyền quản trị. Chưa hoàn tất cài đặt mạng."
                    };
                }
                return new NetworkSetupResult { Ok = false, Message = "Chưa " + stepLabel + " được: " + UserError.Text(ex) };
            }
            catch (Exception ex)
            {
                return new NetworkSetupResult { Ok = false, Message = "Chưa " + stepLabel + " được: " + UserError.Text(ex) };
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
                    Message = "Không kết nối được tới " + url + " (" + UserError.Text(ex) + ").\r\n" +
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
