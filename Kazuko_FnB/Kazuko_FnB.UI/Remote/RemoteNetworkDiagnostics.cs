using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace Kazuko_FnB.UI
{
    internal sealed class ConnectionCheckReport
    {
        public bool AllOk { get; set; }
        public string Message { get; set; }
    }

    /// <summary>
    /// Nút "Kiểm tra" ở tab Từ xa (tu-xa-may-khac §2): (a) máy chủ trả lời qua IP LAN đã chọn (không qua localhost);
    /// (b) có luật tường lửa của cổng, đang bật và áp cho profile mạng hiện tại; (c) IP nằm cùng dải với gateway.
    /// Mỗi mục báo Đạt/Lỗi + một câu cách sửa. Đọc tường lửa bằng COM HNetCfg.FwPolicy2 (không cần quyền quản trị,
    /// không phụ thuộc ngôn ngữ Windows).
    /// </summary>
    internal static class RemoteNetworkDiagnostics
    {
        private const int ProfileDomain = 1, ProfilePrivate = 2, ProfilePublic = 4;

        public static ConnectionCheckReport Run(string host, int port)
        {
            var lines = new List<string>();
            bool allOk = true;

            PingTestResult ping = RemoteNetworkHelper.TestPing(host, port);
            allOk &= ping.Ok;
            lines.Add(ping.Ok
                ? "Đạt - Máy chủ trả lời tại " + ping.Url + "."
                : "Lỗi - Máy chủ không trả lời tại http://" + host + ":" + port + "/. Bật \"Cho phép order từ xa\", chọn đúng IP máy quầy rồi thử lại.");

            bool? fwOk;
            lines.Add(CheckFirewall(port, out fwOk));
            if (fwOk == false) allOk = false;

            bool? subnetOk;
            lines.Add(CheckSubnet(host, out subnetOk));
            if (subnetOk == false) allOk = false;

            return new ConnectionCheckReport { AllOk = allOk, Message = string.Join("\r\n", lines) };
        }

        private static string ProfileName(int profiles)
        {
            var names = new List<string>();
            if ((profiles & ProfilePublic) != 0) names.Add("Công cộng (Public)");
            if ((profiles & ProfilePrivate) != 0) names.Add("Riêng tư (Private)");
            if ((profiles & ProfileDomain) != 0) names.Add("Miền (Domain)");
            return names.Count == 0 ? "không rõ" : string.Join(", ", names);
        }

        private static string CheckFirewall(int port, out bool? ok)
        {
            ok = null;
            object policy = null;
            object rules = null;
            object rule = null;
            try
            {
                Type t = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
                if (t == null)
                    return "Chưa rõ - Không đọc được tường lửa Windows trên máy này.";
                policy = Activator.CreateInstance(t);
                dynamic pol = policy;
                int current = (int)pol.CurrentProfileTypes;
                string profileText = ProfileName(current);
                bool firewallOn = false;
                foreach (int bit in new[] { ProfileDomain, ProfilePrivate, ProfilePublic })
                {
                    if ((current & bit) != 0 && (bool)pol.FirewallEnabled[bit])
                        firewallOn = true;
                }
                if (!firewallOn)
                {
                    ok = true;
                    return "Đạt - Tường lửa Windows đang tắt ở mạng " + profileText + ".";
                }
                rules = pol.Rules;
                dynamic dRules = rules;
                try
                {
                    rule = dRules.Item(RemoteNetworkHelper.FirewallRuleName(port));
                }
                catch (COMException)
                {
                    rule = null;
                }
                if (rule == null)
                {
                    ok = false;
                    return "Lỗi - Chưa có luật tường lửa mở cổng " + port + " (mạng hiện tại: " + profileText + "). Bấm \"Cài đặt mạng\".";
                }
                dynamic r = rule;
                bool enabled = (bool)r.Enabled;
                int ruleProfiles = (int)r.Profiles;
                if (!enabled || (ruleProfiles & current) == 0)
                {
                    ok = false;
                    return "Lỗi - Luật tường lửa cổng " + port + " không áp cho mạng hiện tại (" + profileText + "). Bấm \"Cài đặt mạng\" để mở cho mọi loại mạng.";
                }
                ok = true;
                return "Đạt - Tường lửa đã mở cổng " + port + " cho mạng hiện tại (" + profileText + ").";
            }
            catch (Exception ex)
            {
                return "Chưa rõ - Không đọc được tường lửa Windows (" + ex.Message + ").";
            }
            finally
            {
                Release(rule);
                Release(rules);
                Release(policy);
            }
        }

        private static void Release(object com)
        {
            if (com == null || !Marshal.IsComObject(com))
                return;
            try { Marshal.FinalReleaseComObject(com); } catch { }
        }

        /// <summary>IP chọn phải cùng dải (theo mặt nạ mạng) với gateway của card chứa IP đó.</summary>
        private static string CheckSubnet(string host, out bool? ok)
        {
            ok = null;
            IPAddress ip;
            if (!IPAddress.TryParse((host ?? "").Trim(), out ip) || ip.AddressFamily != AddressFamily.InterNetwork)
                return "Chưa rõ - Địa chỉ \"" + host + "\" không phải IP nên không so được với dải mạng.";
            try
            {
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    IPInterfaceProperties props = nic.GetIPProperties();
                    foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                    {
                        if (!ip.Equals(ua.Address))
                            continue;
                        IPAddress mask = ua.IPv4Mask;
                        foreach (GatewayIPAddressInformation gw in props.GatewayAddresses)
                        {
                            if (gw.Address == null || gw.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.Any.Equals(gw.Address))
                                continue;
                            bool same = mask != null && SameSubnet(ip, gw.Address, mask);
                            ok = same;
                            return same
                                ? "Đạt - IP " + ip + " cùng dải với gateway " + gw.Address + " (" + nic.Name + ")."
                                : "Lỗi - IP " + ip + " khác dải với gateway " + gw.Address + ". Chọn IP của card Wi-Fi/LAN đang dùng.";
                        }
                        ok = false;
                        return "Lỗi - Card \"" + nic.Name + "\" của IP " + ip + " không có gateway (có thể là card ảo). Chọn IP của card Wi-Fi/LAN đang dùng.";
                    }
                }
            }
            catch (Exception ex)
            {
                return "Chưa rõ - Không đọc được card mạng (" + ex.Message + ").";
            }
            ok = false;
            return "Lỗi - Máy này không có IP " + ip + ". Chọn lại IP ở ô \"IP máy quầy\".";
        }

        private static bool SameSubnet(IPAddress a, IPAddress b, IPAddress mask)
        {
            byte[] x = a.GetAddressBytes(), y = b.GetAddressBytes(), m = mask.GetAddressBytes();
            if (x.Length != 4 || y.Length != 4 || m.Length != 4)
                return false;
            for (int i = 0; i < 4; i++)
            {
                if ((x[i] & m[i]) != (y[i] & m[i]))
                    return false;
            }
            return true;
        }
    }
}
