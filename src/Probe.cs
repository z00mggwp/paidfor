using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;

namespace PaidFor
{
    /// <summary>Asks Windows. Changes nothing, and needs no administrator.</summary>
    public static class Probe
    {
        public static List<Item> All()
        {
            var items = new List<Item>();
            foreach (var part in new Func<IEnumerable<Item>>[] { Screens, Memory, Links, Networks, Processor })
            {
                // One part that Windows cannot read must not hide the others
                try { items.AddRange(part().Where(i => i != null)); }
                catch (ManagementException) { }
                catch (COMException) { }
                catch (UnauthorizedAccessException) { }
                catch (NetworkInformationException) { }
            }
            return items.OrderBy(i => i.Part).ToList();
        }

        private static IEnumerable<ManagementBaseObject> Query(string query)
        {
            using (var searcher = new ManagementObjectSearcher(query))
            using (var found = searcher.Get())
                return found.Cast<ManagementBaseObject>().ToList();
        }

        private static long Number(object value) { return value == null ? 0 : Convert.ToInt64(value); }

        // ---- screens

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettingsW(string device, int mode, byte[] result);
        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out int paths, out int modes);
        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref int paths, byte[] path, ref int modes, byte[] mode, IntPtr topology);
        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(byte[] request);

        private const int PathSize = 72, ModeSize = 64;

        private static IEnumerable<Item> Screens()
        {
            int paths, modes;
            const uint active = 2;
            if (GetDisplayConfigBufferSizes(active, out paths, out modes) != 0) yield break;
            byte[] path = new byte[paths * PathSize], mode = new byte[modes * ModeSize];
            if (QueryDisplayConfig(active, ref paths, path, ref modes, mode, IntPtr.Zero) != 0) yield break;
            for (int i = 0; i < paths; i++)
            {
                var source = Ask(1, 84, path, i * PathSize);
                var target = Ask(2, 420, path, i * PathSize + 20);
                if (source == null) continue;
                var name = target == null ? "" : Text(target, 36, 128);
                int hz, best;
                if (Rates(Text(source, 20, 64), out hz, out best)) yield return Rules.Screen(name.Length > 0 ? name : Words.T("Built-in screen", "Dahili ekran"), hz, best);
            }
        }

        /// <summary>type, size, adapter and number of the device, then the answer</summary>
        private static byte[] Ask(int type, int size, byte[] path, int at)
        {
            var request = new byte[size];
            BitConverter.GetBytes(type).CopyTo(request, 0);
            BitConverter.GetBytes(size).CopyTo(request, 4);
            Array.Copy(path, at, request, 8, 12);
            return DisplayConfigGetDeviceInfo(request) == 0 ? request : null;
        }

        private static string Text(byte[] from, int at, int length) { return Encoding.Unicode.GetString(from, at, length).Split('\0')[0].Trim(); }

        private static bool Rates(string device, out int hz, out int best)
        {
            hz = best = 0;
            var now = Settings(device, -1);
            if (now == null) return false;
            hz = Field(now, 184);
            // 0 and 1 mean: whatever the hardware does
            if (hz <= 1) return false;
            for (int i = 0; ; i++)
            {
                var one = Settings(device, i);
                if (one == null) break;
                bool interlaced = (Field(one, 180) & 2) != 0;
                if (!interlaced && Field(one, 172) == Field(now, 172) && Field(one, 176) == Field(now, 176)) best = Math.Max(best, Field(one, 184));
            }
            return best > 0;
        }

        /// <summary>A DEVMODE: size at 68, width at 172, height at 176, flags at 180, rate at 184</summary>
        private static byte[] Settings(string device, int mode)
        {
            var result = new byte[220];
            BitConverter.GetBytes((short)220).CopyTo(result, 68);
            return EnumDisplaySettingsW(device, mode, result) ? result : null;
        }

        private static int Field(byte[] from, int at) { return BitConverter.ToInt32(from, at); }

        // ---- memory

        private static IEnumerable<Item> Memory()
        {
            var sticks = Query("SELECT PartNumber, Speed, ConfiguredClockSpeed, Capacity FROM Win32_PhysicalMemory")
                .Select(m => new Stick { Number = m["PartNumber"] as string, Listed = (int)Number(m["Speed"]), Running = (int)Number(m["ConfiguredClockSpeed"]), Bytes = Number(m["Capacity"]) }).ToList();
            yield return Rules.Memory(sticks);
        }

        // ---- graphics cards and disks

        [StructLayout(LayoutKind.Sequential)]
        private struct Key { public Guid Set; public int Id; }

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_DevNode_PropertyW(uint node, ref Key key, out uint type, byte[] buffer, ref int size, uint flags);
        [DllImport("cfgmgr32.dll")]
        private static extern int CM_Get_Child(out uint child, uint node, uint flags);

        private static int Pci(uint node, int id)
        {
            var key = new Key { Set = new Guid("3ab22e31-8264-4b4e-9af5-a8d2d8e33e62"), Id = id };
            var buffer = new byte[4];
            int size = 4;
            uint type;
            return CM_Get_DevNode_PropertyW(node, ref key, out type, buffer, ref size, 0) == 0 ? BitConverter.ToInt32(buffer, 0) : 0;
        }

        private static string FriendlyName(uint node)
        {
            var key = new Key { Set = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Id = 14 };
            var buffer = new byte[512];
            int size = buffer.Length;
            uint type;
            return CM_Get_DevNode_PropertyW(node, ref key, out type, buffer, ref size, 0) == 0 ? Text(buffer, 0, size) : "";
        }

        private static IEnumerable<Item> Links()
        {
            bool laptop = Query("SELECT DeviceID FROM Win32_Battery").Any();
            foreach (var device in Query("SELECT DeviceID, Name FROM Win32_PnPEntity WHERE DeviceID LIKE 'PCI\\\\%'"))
            {
                uint node;
                if (CM_Locate_DevNodeW(out node, (string)device["DeviceID"], 0) != 0) continue;
                int speed = Pci(node, 9), width = Pci(node, 10), bestSpeed = Pci(node, 11), bestWidth = Pci(node, 12);
                int kind = Pci(node, 3), detail = Pci(node, 4);
                var name = device["Name"] as string ?? "";
                // A card slows its link down while it has nothing to do, so only the number of lanes says something
                if (kind == 3) yield return Rules.Graphics(name, width, bestWidth, laptop);
                if (kind == 1 && detail == 8)
                {
                    uint disk;
                    var own = CM_Get_Child(out disk, node, 0) == 0 ? FriendlyName(disk) : "";
                    yield return Rules.Disk(own.Length > 0 ? own : name, speed, width, bestSpeed, bestWidth);
                }
            }
        }

        // ---- network

        private static IEnumerable<Item> Networks()
        {
            var real = new HashSet<string>(Query("SELECT GUID, PNPDeviceID FROM Win32_NetworkAdapter WHERE PhysicalAdapter = TRUE")
                .Where(a => { var id = a["PNPDeviceID"] as string ?? ""; return id.StartsWith("PCI\\") || id.StartsWith("USB\\"); }).Select(a => a["GUID"] as string), StringComparer.OrdinalIgnoreCase);
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211 && real.Contains(n.Id))
                .Select(n => Rules.Network(System.Text.RegularExpressions.Regex.Replace(n.Description, @" #\d+$", ""), n.Speed / 1000000)).ToList();
        }

        // ---- processor

        [DllImport("powrprof.dll")]
        private static extern int PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
        [DllImport("powrprof.dll")]
        private static extern int PowerReadACValueIndex(IntPtr root, IntPtr scheme, ref Guid group, ref Guid setting, out int value);
        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        private static IEnumerable<Item> Processor()
        {
            int most = 100;
            IntPtr scheme;
            if (PowerGetActiveScheme(IntPtr.Zero, out scheme) == 0)
            {
                Guid group = new Guid("54533251-82be-4824-96c1-47b60b740d00"), setting = new Guid("bc5038f7-23e0-4960-96da-33abaf5935ec");
                int value;
                if (PowerReadACValueIndex(IntPtr.Zero, scheme, ref group, ref setting, out value) == 0) most = value;
                LocalFree(scheme);
            }
            var name = Query("SELECT Name FROM Win32_Processor").Select(p => p["Name"] as string).FirstOrDefault();
            if (name != null) yield return Rules.Processor(name, most);
        }
    }
}
