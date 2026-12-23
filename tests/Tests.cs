using System;
using System.Linq;
using PaidFor;

public static class Tests
{
    private static int _count, _failed;

    private static void Same(object wanted, object got, string what)
    {
        _count++;
        if (Equals(wanted, got)) return;
        _failed++;
        Console.WriteLine("FAILED " + what + "\n  wanted " + wanted + "\n  got    " + got);
    }

    private static string Short(Item i) { return i == null ? "nothing" : i.Paid + " > " + i.Get + (i.Slow ? " slow " + i.Percent : ""); }

    private static Stick Ram(string number, int listed, int running) { return new Stick { Number = number, Listed = listed, Running = running, Bytes = 8L << 30 }; }

    public static int Main()
    {
        Words.Turkish = false;
        Same("165 Hz > 60 Hz slow 36", Short(Rules.Screen("x", 60, 165)), "a fast screen at 60");
        Same(false, Rules.Screen("x", 59, 60).Slow, "59 is 60");
        Same(false, Rules.Screen("x", 143, 144).Slow, "143 is 144");
        Same("75 Hz > 60 Hz slow 80", Short(Rules.Screen("x", 60, 75)), "75");

        foreach (var one in new[]
        {
            "CMK32GX4M2D3600C18 3600", "CMK16GX4M2B3200C16 3200", "CMK32GX5M2B6000C36 6000", "CMT32GX5M2X6400C36 6400", "CMK32GX5M2B6000Z30 6000", "F4-3600C16-8GVKC 3600", "F5-6000J3038F16G 6000", "F4-3200C16D-16GVK 3200", "F3-12800CL9-4GBXL 0",
            "KF432C16BB/8 3200", "KF426C16BB/8 2666", "KF560C36-16 6000", "HX432C16FB3/8 3200", "HX316C10F/8 0", "BL8G32C16U4B.8FE1 3200", "BL2K8G36C16U4B 3600", "CP16G60C36U5B 6000", "TEAMGROUP-UD4-3200 3200", "TEAMGROUP-SD5-5600 5600",
            "M471A1K43DB1-CTD 0", "HMA81GU6CJR8N-VK 0", "CT8G4DFS832A.C8FE 0", "Unknown 0",
        }) Same(int.Parse(one.Split(' ')[1]), Rules.Printed(" " + one.Split(' ')[0] + "  "), one);
        Same(0, Rules.Printed(null), "no part number");

        Same("3600 MT/s > 2133 MT/s slow 59", Short(Rules.Memory(new[] { Ram("CMK32GX4M2D3600C18", 2133, 2133) })), "XMP is off, and the board hides it");
        Same("3200 MT/s > 2400 MT/s slow 75", Short(Rules.Memory(new[] { Ram("?", 3200, 2400) })), "XMP is off");
        Same("3600 MT/s > 3600 MT/s", Short(Rules.Memory(new[] { Ram("F4-3600C16-8GVKC", 2133, 3600) })), "XMP is on");
        Same("3200 MT/s > 3200 MT/s", Short(Rules.Memory(new[] { Ram("?", 3200, 1600) })), "the board reports the clock");
        Same("2666 MT/s > 2666 MT/s", Short(Rules.Memory(new[] { Ram("?", 3200, 2666), Ram("?", 2666, 2666) })), "as fast as the slowest stick");
        Same("3733 MT/s > 3733 MT/s", Short(Rules.Memory(new[] { Ram("?", 3600, 3733) })), "faster than printed");
        Same("nothing", Short(Rules.Memory(new[] { Ram("", 0, 0) })), "a virtual machine");
        Same("nothing", Short(Rules.Memory(new Stick[0])), "no memory found");

        Same("PCIe x16 > PCIe x4 slow 25", Short(Rules.Graphics("x", 4, 16, false)), "a card in the wrong slot");
        Same(false, Rules.Graphics("x", 8, 16, false).Slow, "x8 is fine");
        Same(false, Rules.Graphics("x", 4, 16, true).Slow, "a laptop is made like this");
        Same(null, Rules.Graphics("x", 8, 8, false).Advice, "a card with eight lanes");
        Same("nothing", Short(Rules.Graphics("x", 0, 0, false)), "graphics of the processor");

        Same("7.9 GB/s > 3.9 GB/s slow 50", Short(Rules.Disk("x", 3, 4, 4, 4)), "an older slot");
        Same("3.9 GB/s > 2.0 GB/s slow 50", Short(Rules.Disk("x", 3, 2, 3, 4)), "half of the lanes");
        Same("7.9 GB/s > 7.9 GB/s", Short(Rules.Disk("x", 4, 4, 4, 4)), "a disk in the right slot");
        Same(true, Rules.Disk("x", 3, 2, 3, 4).Advice.Contains("2 of its 4"), "says which lanes");

        foreach (var one in new[] { "Realtek PCIe GbE Family Controller|1000", "Intel(R) Ethernet Controller (3) I225-V|2500", "Realtek Gaming 2.5GbE Family Controller|2500", "Intel(R) Ethernet Connection (7) I219-V|1000", "QLogic BCM5716C Gigabit Ethernet|1000",
            "Marvell AQtion 10Gbit Network Adapter|10000", "Realtek PCIe 5GbE Family Controller|5000", "Killer E3100G 2.5 Gigabit Ethernet Controller|2500", "Realtek PCIe FE Family Controller|0", "Red Hat VirtIO Ethernet Adapter|0" })
            Same(int.Parse(one.Split('|')[1]), Rules.Port(one.Split('|')[0]), one);
        Same("1 Gbit/s > 100 Mbit/s slow 10", Short(Rules.Network("Realtek PCIe GbE Family Controller", 100)), "a broken wire");
        Same("2.5 Gbit/s > 1 Gbit/s", Short(Rules.Network("Intel I225-V", 1000)), "the router is slower");
        Same("nothing", Short(Rules.Network("Virtual thing", 100)), "an adapter nobody knows");

        Same("100 % > 99 % slow 99", Short(Rules.Processor("Intel(R) Core(TM) i7-9700K CPU @ 3.60GHz", 99)), "a plan that stops the boost");
        Same("Intel Core i7-9700K", Rules.Processor("Intel(R) Core(TM) i7-9700K CPU @ 3.60GHz", 100).Name, "the name of a processor");
        Same(false, Rules.Processor("x", 0).Slow, "no such setting");

        foreach (bool turkish in new[] { false, true })
        {
            Words.Turkish = turkish;
            Same(3, Words.Example().Count(i => i.Slow), "the example");
            Same(true, Words.Example().All(i => !i.Slow || i.Advice != null), "everything slow has advice");
        }
        // Whatever this computer is, asking it must not fail
        foreach (var item in Probe.All()) Same(true, item.Name.Length > 0 && item.Percent > 0 && item.Percent <= 100, "a real " + item.Part);
        Console.WriteLine(_count + " checks, " + _failed + " failed");
        return _failed == 0 ? 0 : 1;
    }
}
