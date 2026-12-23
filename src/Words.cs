using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace PaidFor
{
    public static class Words
    {
        public static bool Turkish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";

        public static string T(string en, string tr) { return Turkish ? tr : en; }

        public static string Name(Part part)
        {
            switch (part)
            {
                case Part.Screen: return T("SCREEN", "EKRAN");
                case Part.Memory: return T("MEMORY", "BELLEK");
                case Part.Graphics: return T("GRAPHICS CARD", "EKRAN KARTI");
                case Part.Disk: return T("DISK", "DİSK");
                case Part.Network: return T("NETWORK CABLE", "AĞ KABLOSU");
                default: return T("PROCESSOR", "İŞLEMCİ");
            }
        }

        public static string Total(IList<Item> items)
        {
            int slow = items.Count(i => i.Slow);
            if (items.Count == 0) return T("Windows does not say how fast these parts are.", "Windows bu parçaların hızını söylemiyor.");
            if (slow == 0) return T("You get everything you paid for.", "Paranın tam karşılığını alıyorsun.");
            return slow == 1 ? T("One part is slower than you paid for.", "Bir parça, ödediğinden yavaş.") : T(slow + " parts are slower than you paid for.", slow + " parça, ödediğinden yavaş.");
        }

        public static string Report(IList<Item> items)
        {
            var text = new StringBuilder();
            foreach (var i in items)
            {
                text.AppendLine(Name(i.Part) + "  " + i.Name);
                text.AppendLine("  " + T("you paid for ", "ödediğin ") + i.Paid + T(", you get ", ", aldığın ") + i.Get + (i.Slow ? "   <<< " + i.Percent + " %" : ""));
                if (i.Advice != null) text.AppendLine("  " + i.Advice);
                text.AppendLine();
            }
            return text.AppendLine(Total(items)).ToString();
        }

        /// <summary>Made up, for the picture in the README and for the tests.</summary>
        public static List<Item> Example()
        {
            return new List<Item>
            {
                Rules.Screen("Dell S2721DGF", 60, 165),
                Rules.Memory(new[] { new Stick { Number = "CMK32GX4M2D3600C18", Listed = 2133, Running = 2133, Bytes = 16L << 30 }, new Stick { Number = "CMK32GX4M2D3600C18", Listed = 2133, Running = 2133, Bytes = 16L << 30 } }),
                Rules.Graphics("NVIDIA GeForce RTX 3070", 16, 16, false),
                Rules.Disk("WD_BLACK SN850X 1000GB", 3, 4, 4, 4),
                Rules.Network("Realtek Gaming 2.5GbE Family Controller", 1000),
                Rules.Processor("AMD Ryzen 7 5800X 8-Core Processor", 100),
            };
        }
    }
}
