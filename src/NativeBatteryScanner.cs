using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace CyberBarn
{
    public static class NativeBatteryScanner
    {
        private const uint DIGCF_PRESENT = 0x00000002;
        private const uint DIGCF_ALLCLASSES = 0x00000004;

        private const uint DEVPROP_TYPE_BYTE = 0x00000003;
        private const uint DEVPROP_TYPE_UINT32 = 0x00000007;
        private const uint DEVPROP_TYPE_GUID = 0x0000000D;
        private const uint DEVPROP_TYPE_BOOLEAN = 0x00000011;
        private const uint DEVPROP_TYPE_STRING = 0x00000012;

        private static readonly Guid GUID_DEVCLASS_KEYBOARD = new Guid("4D36E96B-E325-11CE-BFC1-08002BE10318");
        private static readonly Guid GUID_DEVCLASS_MOUSE = new Guid("4D36E96F-E325-11CE-BFC1-08002BE10318");
        private static readonly Guid GUID_DEVCLASS_MEDIA = new Guid("4D36E96C-E325-11CE-BFC1-08002BE10318");
        private static readonly Guid GUID_DEVCLASS_AUDIO = new Guid("C166523C-FE0C-4A94-A586-F1A80CFBBF3E");

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevsW(
            IntPtr ClassGuid, string Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiEnumDeviceInfo(
            IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetupDiGetDevicePropertyW(
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData,
            ref DEVPROPKEY PropertyKey,
            out uint PropertyType,
            byte[] PropertyBuffer,
            uint PropertyBufferSize,
            out uint RequiredSize,
            uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        // DEVPKEY_Bluetooth_Battery: {104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2
        private static DEVPROPKEY KEY_BT_BATTERY = new DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 };
        // DEVPKEY_Device_IsConnected (PnP Bluetooth connected): {83DA6326-97A6-4088-9453-A1923F573B29} 15
        private static DEVPROPKEY KEY_BT_CONNECTED = new DEVPROPKEY { fmtid = new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), pid = 15 };
        // DEVPKEY_Device_FriendlyName: {A45C254E-DF1C-4EFD-8020-67D146A850E0} 14
        private static DEVPROPKEY KEY_FRIENDLY_NAME = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 14 };
        // DEVPKEY_Device_DeviceDesc: {A45C254E-DF1C-4EFD-8020-67D146A850E0} 2
        private static DEVPROPKEY KEY_DEVICE_DESC = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 2 };
        // DEVPKEY_Device_Class: {A45C254E-DF1C-4EFD-8020-67D146A850E0} 9
        private static DEVPROPKEY KEY_DEVICE_CLASS = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 9 };
        // DEVPKEY_Device_ClassGuid: {A45C254E-DF1C-4EFD-8020-67D146A850E0} 10
        private static DEVPROPKEY KEY_DEVICE_CLASS_GUID = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 10 };
        // DEVPKEY_Device_InstanceId: {78C34FC8-104A-4ACA-9EA4-524D52996E57} 256
        private static DEVPROPKEY KEY_INSTANCE_ID = new DEVPROPKEY { fmtid = new Guid("78C34FC8-104A-4ACA-9EA4-524D52996E57"), pid = 256 };
        // DEVPKEY_Device_ContainerId: {8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C} 2
        private static DEVPROPKEY KEY_CONTAINER_ID = new DEVPROPKEY { fmtid = new Guid("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"), pid = 2 };

        private static readonly Regex RxMac = new Regex(@"(?:DEV_|_)([0-9A-Fa-f]{12})(?:[^0-9A-Fa-f]|$)", RegexOptions.Compiled);

        private class BtGroup
        {
            public string GroupKey;
            public string RootName;
            public string AnyName;
            public int? Battery;
            public bool? Connected;
            public bool IsBluetooth;
            public bool HasActiveHidNode;
            public bool HasKeyboardNode;
            public bool HasMouseNode;
            public bool HasAudioNode;
            public bool HasGamepadNode;
        }

        public static List<DeviceBattery> ScanBluetoothPnP(out string diagSummary)
        {
            List<DeviceBattery> results = new List<DeviceBattery>();
            StringBuilder diag = new StringBuilder();
            IntPtr hDevInfo = IntPtr.Zero;

            try
            {
                hDevInfo = SetupDiGetClassDevsW(IntPtr.Zero, null, IntPtr.Zero, DIGCF_PRESENT | DIGCF_ALLCLASSES);
                if (hDevInfo == IntPtr.Zero || hDevInfo.ToInt64() == -1)
                {
                    diagSummary = "SetupDiGetClassDevsW failed";
                    return results;
                }

                Dictionary<string, BtGroup> groups = new Dictionary<string, BtGroup>(StringComparer.OrdinalIgnoreCase);
                byte[] buf = new byte[1024];

                SP_DEVINFO_DATA devData = new SP_DEVINFO_DATA();
                devData.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));

                uint idx = 0;
                while (SetupDiEnumDeviceInfo(hDevInfo, idx, ref devData))
                {
                    idx++;
                    string instId = ReadStringProp(hDevInfo, ref devData, ref KEY_INSTANCE_ID, buf);
                    if (string.IsNullOrEmpty(instId)) continue;

                    string up = instId.ToUpperInvariant();
                    string containerKey = ReadGuidStringProp(hDevInfo, ref devData, ref KEY_CONTAINER_ID, buf);
                    string mac = ExtractMac(up);

                    bool isBt = up.StartsWith("BTHENUM\\") || up.StartsWith("BTHLE\\") || up.StartsWith("BTHLEDEVICE\\");
                    bool isHid = up.StartsWith("HID\\");
                    bool isHidBt = up.StartsWith("HID\\{00001812") || up.StartsWith("HID\\{00001124") || up.Contains("BTH");
                    int? bat = ReadBatteryProp(hDevInfo, ref devData, buf);

                    // 保留所有带 ContainerId 的 HID/Keyboard/Mouse/BT 节点，防止蓝牙键盘的 HID 节点被提前过滤
                    if (!isBt && !isHid && !bat.HasValue) continue;

                    string gKey = !string.IsNullOrEmpty(containerKey) ? ("cid:" + containerKey)
                        : (!string.IsNullOrEmpty(mac) ? ("mac:" + mac) : ("id:" + up));

                    BtGroup g;
                    if (!groups.TryGetValue(gKey, out g))
                    {
                        g = new BtGroup();
                        g.GroupKey = gKey;
                        groups[gKey] = g;
                    }

                    if (isBt || isHidBt || bat.HasValue) g.IsBluetooth = true;
                    if (isHid) g.HasActiveHidNode = true;

                    string fname = ReadStringProp(hDevInfo, ref devData, ref KEY_FRIENDLY_NAME, buf);
                    string desc = ReadStringProp(hDevInfo, ref devData, ref KEY_DEVICE_DESC, buf);
                    string cls = ReadStringProp(hDevInfo, ref devData, ref KEY_DEVICE_CLASS, buf);
                    Guid? clsGuid = ReadGuidProp(hDevInfo, ref devData, ref KEY_DEVICE_CLASS_GUID, buf);
                    bool? conn = ReadBoolProp(hDevInfo, ref devData, ref KEY_BT_CONNECTED, buf);

                    if (bat.HasValue) g.Battery = bat.Value;
                    if (conn.HasValue) g.Connected = (g.Connected == true) || conn.Value;

                    bool isRoot = up.StartsWith("BTHENUM\\DEV_") || up.StartsWith("BTHLE\\DEV_");
                    string bestName = !string.IsNullOrEmpty(fname) ? fname : desc;
                    if (!string.IsNullOrEmpty(bestName))
                    {
                        if (isRoot && string.IsNullOrEmpty(g.RootName)) g.RootName = bestName;
                        if (string.IsNullOrEmpty(g.AnyName) && !IsGenericNodeName(bestName)) g.AnyName = bestName;
                    }

                    string clsLow = (cls ?? "").ToLowerInvariant();
                    string descLow = (desc ?? "").ToLowerInvariant();
                    if ((clsGuid.HasValue && clsGuid.Value == GUID_DEVCLASS_KEYBOARD) ||
                        clsLow == "keyboard" || descLow.Contains("keyboard") || descLow.Contains("键盘"))
                        g.HasKeyboardNode = true;
                    if ((clsGuid.HasValue && clsGuid.Value == GUID_DEVCLASS_MOUSE) ||
                        clsLow == "mouse" || descLow.Contains("mouse") || descLow.Contains("鼠标"))
                        g.HasMouseNode = true;
                    if ((clsGuid.HasValue && (clsGuid.Value == GUID_DEVCLASS_MEDIA || clsGuid.Value == GUID_DEVCLASS_AUDIO)) ||
                        clsLow == "media" || clsLow == "audioendpoint" ||
                        up.Contains("0000110B-") || up.Contains("0000111E-") || up.Contains("00001108-"))
                        g.HasAudioNode = true;
                    if (descLow.Contains("xbox") || descLow.Contains("controller") || descLow.Contains("gamepad"))
                        g.HasGamepadNode = true;
                }

                foreach (BtGroup g in groups.Values)
                {
                    if (!g.IsBluetooth || !g.Battery.HasValue) continue;

                    // BLE 键盘浅休眠时 Connected 可能为 false，但只要 HID 键盘节点在线就保留
                    bool explicitlyDisconnected = g.Connected.HasValue && !g.Connected.Value;
                    if (explicitlyDisconnected && !(g.HasKeyboardNode && g.HasActiveHidNode))
                        continue;

                    string name = !string.IsNullOrEmpty(g.RootName) ? g.RootName
                        : (!string.IsNullOrEmpty(g.AnyName) ? g.AnyName : "蓝牙外设");
                    string kind = InferKind(g, name);

                    DeviceBattery db = new DeviceBattery();
                    db.Id = "native-bt:" + g.GroupKey;
                    db.Name = name;
                    db.Kind = kind;
                    db.Percent = g.Battery.Value;
                    db.Charging = false;
                    db.Online = !explicitlyDisconnected;
                    db.Transport = "Bluetooth";
                    results.Add(db);

                    if (diag.Length > 0) diag.Append(" | ");
                    diag.AppendFormat("{0}({1}, {2}%, kb={3}, ms={4}, conn={5})",
                        name, kind, g.Battery.Value, g.HasKeyboardNode, g.HasMouseNode,
                        g.Connected.HasValue ? g.Connected.Value.ToString() : "present");
                }
            }
            catch (Exception ex)
            {
                diag.Append("NativeBt error: " + ex.Message);
            }
            finally
            {
                if (hDevInfo != IntPtr.Zero && hDevInfo.ToInt64() != -1)
                    SetupDiDestroyDeviceInfoList(hDevInfo);
            }

            diagSummary = diag.Length > 0 ? diag.ToString() : "none";
            return results;
        }

        private static bool IsGenericNodeName(string n)
        {
            string l = n.ToLowerInvariant();
            return l.Contains("hid-compliant") || l.Contains("generic") || l.Contains("bluetooth le") ||
                   l.Contains("battery service") || l.Contains("gatt") ||
                   l.Contains("符合 hid") || l.Contains("标准") || l.Contains("服务") || l.Contains("电池");
        }

        private static string InferKind(BtGroup g, string name)
        {
            if (g.HasKeyboardNode && !g.HasMouseNode) return "keyboard";
            if (g.HasMouseNode && !g.HasKeyboardNode) return "mouse";
            if (g.HasAudioNode && !g.HasKeyboardNode) return "headset";
            if (g.HasGamepadNode) return "gamepad";

            string n = (name ?? "").ToLowerInvariant();
            if (IsMouseName(n)) return "mouse";
            if (IsKeyboardName(n)) return "keyboard";
            if (IsHeadsetName(n)) return "headset";

            // 客制化/多模键盘常自带虚拟 Mouse Keys 节点，同时有键盘和鼠标节点时优先判键盘
            if (g.HasKeyboardNode) return "keyboard";
            if (g.HasMouseNode) return "mouse";
            if (g.HasAudioNode) return "headset";
            return "device";
        }

        public static bool IsKeyboardName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.Contains("keyboard") || n.Contains("keychron") || n.Contains("nuphy") ||
                   n.Contains("rainy") || n.Contains("aula") || n.Contains("leobog") ||
                   n.Contains("mx keys") || n.Contains("g915") || n.Contains("g715") ||
                   n.Contains("k380") || n.Contains("k780") || n.Contains("filco") ||
                   n.Contains("hhkb") || n.Contains("akko") || n.Contains("monsgeek") ||
                   n.Contains("lofree") || n.Contains("epomaker") || n.Contains("melgeek") ||
                   n.Contains("iqunix") || n.Contains("ajazz") || n.Contains("royal kludge") ||
                   n.Contains("rk61") || n.Contains("rk68") || n.Contains("rk84") || n.Contains("rk98") ||
                   n.Contains("rkm") || n.Contains("hi75") || n.Contains("f75") || n.Contains("f87") ||
                   n.Contains("f99") || n.Contains("g75") || n.Contains("g87") || n.Contains("g98") ||
                   n.Contains("k87") || n.Contains("k99") || n.Contains("v75") || n.Contains("nj80") ||
                   n.Contains("ak820") || n.Contains("ek75") || n.Contains("azoth") || n.Contains("falchion") ||
                   n.Contains("blackwidow") || n.Contains("deathstalker") || n.Contains("huntsman") ||
                   n.Contains("apex pro") || n.Contains("wooting") || n.Contains("varmilo") ||
                   n.Contains("leopold") || n.Contains("realforce") || n.Contains("wobkey") ||
                   n.Contains("crush80") || n.Contains("bridge75") || n.Contains("yunzii") ||
                   n.Contains("kbd") || n.Contains("键盘");
        }

        public static bool IsMouseName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.Contains("mouse") || n.Contains("mx master") || n.Contains("anywhere") ||
                   n.Contains("viper") || n.Contains("deathadder") || n.Contains("basilisk") ||
                   n.Contains("superlight") || n.Contains("gpx") || n.Contains("g304") ||
                   n.Contains("g502") || n.Contains("dragonfly") || n.Contains("鼠标");
        }

        public static bool IsHeadsetName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            return n.Contains("headset") || n.Contains("headphone") || n.Contains("airpods") ||
                   n.Contains("buds") || n.Contains("wh-1000") || n.Contains("wf-1000") ||
                   n.Contains("bose") || n.Contains("jbl") || n.Contains("beats") ||
                   n.Contains("blackshark") || n.Contains("barracuda") || n.Contains("kraken") ||
                   n.Contains("arctis") || n.Contains("cloud ") || n.Contains("耳机");
        }

        private static string ExtractMac(string upperInstId)
        {
            Match m = RxMac.Match(upperInstId);
            return m.Success ? m.Groups[1].Value : null;
        }

        private static string ReadStringProp(IntPtr hDevInfo, ref SP_DEVINFO_DATA devData, ref DEVPROPKEY key, byte[] buf)
        {
            uint pType, req;
            if (!SetupDiGetDevicePropertyW(hDevInfo, ref devData, ref key, out pType, buf, (uint)buf.Length, out req, 0))
                return null;
            if (pType != DEVPROP_TYPE_STRING || req < 2) return null;
            int len = (int)Math.Min(req, (uint)buf.Length);
            return Encoding.Unicode.GetString(buf, 0, len).TrimEnd('\0');
        }

        private static Guid? ReadGuidProp(IntPtr hDevInfo, ref SP_DEVINFO_DATA devData, ref DEVPROPKEY key, byte[] buf)
        {
            uint pType, req;
            if (!SetupDiGetDevicePropertyW(hDevInfo, ref devData, ref key, out pType, buf, (uint)buf.Length, out req, 0))
                return null;
            if (pType != DEVPROP_TYPE_GUID || req < 16) return null;
            byte[] gBytes = new byte[16];
            Array.Copy(buf, 0, gBytes, 0, 16);
            Guid g = new Guid(gBytes);
            return (g == Guid.Empty) ? (Guid?)null : g;
        }

        private static string ReadGuidStringProp(IntPtr hDevInfo, ref SP_DEVINFO_DATA devData, ref DEVPROPKEY key, byte[] buf)
        {
            Guid? g = ReadGuidProp(hDevInfo, ref devData, ref key, buf);
            return g.HasValue ? g.Value.ToString("N") : null;
        }

        private static int? ReadBatteryProp(IntPtr hDevInfo, ref SP_DEVINFO_DATA devData, byte[] buf)
        {
            uint pType, req;
            if (!SetupDiGetDevicePropertyW(hDevInfo, ref devData, ref KEY_BT_BATTERY, out pType, buf, (uint)buf.Length, out req, 0))
                return null;
            int val = -1;
            if (pType == DEVPROP_TYPE_BYTE && req >= 1) val = buf[0];
            else if (pType == DEVPROP_TYPE_UINT32 && req >= 4) val = (int)BitConverter.ToUInt32(buf, 0);
            if (val >= 0 && val <= 100) return val;
            return null;
        }

        private static bool? ReadBoolProp(IntPtr hDevInfo, ref SP_DEVINFO_DATA devData, ref DEVPROPKEY key, byte[] buf)
        {
            uint pType, req;
            if (!SetupDiGetDevicePropertyW(hDevInfo, ref devData, ref key, out pType, buf, (uint)buf.Length, out req, 0))
                return null;
            if (pType == DEVPROP_TYPE_BOOLEAN && req >= 1) return buf[0] != 0;
            if (pType == DEVPROP_TYPE_BYTE && req >= 1) return buf[0] != 0;
            return null;
        }
    }
}
