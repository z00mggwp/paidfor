using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace PaidFor
{
    public enum Part { Screen, Memory, Graphics, Disk, Network, Processor }

    /// <summary>One line of the receipt.</summary>
    public sealed class Item
    {
        public Part Part;
        public string Name, Paid, Get;
        /// <summary>How much of it you get, 0 to 100.</summary>
        public int Percent = 100;
        public bool Slow;
        /// <summary>What to do, or a remark when all is well.</summary>
        public string Advice;
        /// <summary>A page of the Windows settings, when it is the place to change it.</summary>
        public string Settings;
    }

    public sealed class Stick
    {
        public string Number;
        /// <summary>In millions of transfers per second, as the maker prints it on the box.</summary>
        public int Listed, Running;
        public long Bytes;
    }

    /// <summary>Decides what is slower than it should be. Reads nothing from the computer.</summary>
    public static class Rules
    {
        private static string T(string en, string tr) { return Words.T(en, tr); }

        public static Item Screen(string name, int hz, int best)
        {
            // 59 and 60, or 143 and 144, are the same
            bool slow = best - hz > 2;
            return new Item
            {
                Part = Part.Screen, Name = name, Paid = Math.Max(hz, best) + " Hz", Get = hz + " Hz", Slow = slow, Percent = slow ? hz * 100 / best : 100, Settings = slow ? "ms-settings:display-advanced" : null,
                Advice = !slow ? null : T("Windows uses a slower rate than your screen can do. Choose " + best + " Hz in the advanced display settings.", "Windows, ekranının yapabildiğinden yavaş çalışıyor. Gelişmiş ekran ayarlarından " + best + " Hz seç."),
            };
        }

        /// <summary>The speed that is printed on the box, from the part number, or 0.</summary>
        public static int Printed(string number)
        {
            number = (number ?? "").Trim().ToUpperInvariant();
            foreach (var pattern in new[]
            {
                @"^CM\w+GX[45]M\d+[A-Z](\d{4})[CZ]\d\d", // Corsair CMK32GX4M2B3200C16
                @"^F[45]-(\d{4})[CJU]\d\d",             // G.Skill F4-3600C16-8GVKC
                @"^TEAMGROUP-(?:UD|SD)[45]-(\d{4})$",
            })
            {
                var m = Regex.Match(number, pattern);
                if (m.Success) return Plausible(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture));
            }
            foreach (var pattern in new[]
            {
                @"^KF[45](\d\d)[CSR]\d\d", // Kingston KF436C17BB/8
                @"^HX4(\d\d)[CS]\d\d",     // HyperX HX432C16FB3/8
                @"^BL\w*?\d+G(\d\d)C\d\d", // Crucial Ballistix BL8G32C16U4B
                @"^CP\d+G(\d\d)C\d\d",     // Crucial Pro CP16G60C36U5B
            })
            {
                var m = Regex.Match(number, pattern);
                if (!m.Success) continue;
                switch (m.Groups[1].Value)
                {
                    case "21": return 2133;
                    case "26": return 2666;
                    case "29": return 2933;
                    default: return Plausible(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 100);
                }
            }
            return 0;
        }

        private static int Plausible(int speed) { return speed >= 2133 && speed <= 10000 ? speed : 0; }

        public static Item Memory(IList<Stick> sticks)
        {
            if (sticks.Count == 0) return null;
            // All sticks run at the speed of the slowest one
            int running = sticks.Min(s => s.Running);
            int paid = sticks.Min(s => Math.Max(s.Listed, Printed(s.Number)));
            if (running <= 0 || paid <= 0) return null;
            // Some boards report the clock, which is half of the number on the box
            if (Math.Abs(running * 2 - paid) <= paid * 0.03) running *= 2;
            bool slow = running < paid * 0.97;
            long size = sticks.Sum(s => s.Bytes) >> 30;
            var number = (sticks[0].Number ?? "").Trim();
            return new Item
            {
                Part = Part.Memory, Name = size + " GB, " + sticks.Count + " x " + (number.Length > 2 ? number : (sticks[0].Bytes >> 30) + " GB"), Paid = Math.Max(paid, running) + " MT/s", Get = running + " MT/s", Slow = slow, Percent = slow ? running * 100 / paid : 100,
                Advice = !slow ? null : T("Fast memory starts at a safe speed until you turn on its profile. Look in the BIOS for XMP, EXPO or DOCP. If there is no such setting, as in most laptops, the board or the processor cannot go faster.",
                    "Hızlı bellek, profili açılana kadar güvenli bir hızda çalışır. BIOS'ta XMP, EXPO ya da DOCP ayarını ara. Çoğu dizüstünde olduğu gibi böyle bir ayar yoksa, anakart ya da işlemci daha hızlısını yapamıyordur."),
            };
        }

        public static Item Graphics(string name, int width, int most, bool laptop)
        {
            if (width <= 0 || most <= 0) return null;
            bool slow = width < most && width <= 4 && !laptop;
            string advice = null;
            if (slow) advice = T("The card has only " + width + " of its " + most + " lanes. Put it into the long slot next to the processor, and push it in until it clicks.", "Kart " + most + " hattından yalnızca " + width + " tanesini kullanıyor. İşlemciye en yakın uzun yuvaya tak ve klik sesi gelene kadar bastır.");
            else if (width < most) advice = laptop ? T("Laptops are built like this. You cannot change it.", "Dizüstü bilgisayarlar böyle yapılır, değiştiremezsin.") : T("Half of the lanes cost a few percent at most.", "Hatların yarısı en çok yüzde birkaç kayıp demektir.");
            return new Item { Part = Part.Graphics, Name = name, Paid = "PCIe x" + most, Get = "PCIe x" + width, Slow = slow, Percent = slow ? width * 100 / most : 100, Advice = advice };
        }

        /// <summary>What a link carries, in GB per second for each lane.</summary>
        private static double Lane(int generation)
        {
            double[] each = { 0, 0.25, 0.5, 0.985, 1.969, 3.938, 7.563 };
            return each[Math.Min(generation, each.Length - 1)];
        }

        public static Item Disk(string name, int generation, int width, int bestGeneration, int bestWidth)
        {
            if (generation <= 0 || width <= 0 || bestGeneration <= 0 || bestWidth <= 0) return null;
            double now = Lane(generation) * width, best = Lane(bestGeneration) * bestWidth;
            bool slow = now < best * 0.97;
            string advice = null;
            if (slow && width < bestWidth) advice = T("The disk has " + width + " of its " + bestWidth + " lanes. Some slots share lanes with others: the manual of the board says which one has all.", "Disk " + bestWidth + " hattından " + width + " tanesini kullanıyor. Bazı yuvalar hatlarını paylaşır; hangisinin tam olduğu anakart kılavuzunda yazar.");
            else if (slow) advice = T("The slot is older than the disk. If your board has a faster M.2 slot, usually the one next to the processor, move it there. If not, this is as fast as it gets.", "Yuva diskten eski. Anakartta daha hızlı bir M.2 yuvası varsa (genelde işlemcinin yanındaki) diski oraya tak. Yoksa daha hızlısı olmaz.");
            return new Item { Part = Part.Disk, Name = name, Paid = Speed(best), Get = Speed(now), Slow = slow, Percent = slow ? (int)Math.Round(now * 100 / best) : 100, Advice = advice };
        }

        private static string Speed(double gigabytes) { return gigabytes.ToString("0.0", CultureInfo.InvariantCulture) + " GB/s"; }

        /// <summary>What an adapter can do, in Mbit per second, from its name, or 0.</summary>
        public static int Port(string name)
        {
            var m = Regex.Match(name, @"(?<![A-Za-z\d.])(\d+(?:\.\d)?)\s?G(?:be|bE|bps|bit|igabit|b\b|\b)", RegexOptions.IgnoreCase);
            if (m.Success) return (int)(double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 1000);
            if (Regex.IsMatch(name, @"I22[56]-|E3[01]\d0|RTL8125|RTL8156", RegexOptions.IgnoreCase)) return 2500;
            if (Regex.IsMatch(name, @"Gigabit|\bGbE\b|I21[0179]|RTL8111|RTL8168|RTL8153|82579", RegexOptions.IgnoreCase)) return 1000;
            return 0;
        }

        public static Item Network(string name, long megabits)
        {
            int best = Port(name);
            if (best == 0 || megabits <= 0) return null;
            // One gigabit on a faster port only means that the router has no faster one
            bool slow = megabits <= 100 && best >= 1000;
            return new Item
            {
                Part = Part.Network, Name = name, Paid = Bits(Math.Max(best, megabits)), Get = Bits(megabits), Slow = slow, Percent = slow ? (int)Math.Max(1, megabits * 100 / best) : 100,
                Advice = slow ? T("The cable has eight wires, and 100 Mbit is what is left when one is broken. Try another cable first, then another port of the router.", "Kabloda sekiz tel var; biri koptuğunda geriye 100 Mbit kalır. Önce başka bir kablo, sonra yönlendiricinin başka bir girişini dene.")
                    : megabits < best ? T("This is as fast as the other end of the cable.", "Kablonun öbür ucu bu kadar hızlı.") : null,
            };
        }

        private static string Bits(long megabits) { return megabits >= 1000 ? (megabits / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + " Gbit/s" : megabits + " Mbit/s"; }

        public static Item Processor(string name, int most)
        {
            bool slow = most > 0 && most < 100;
            return new Item
            {
                Part = Part.Processor, Name = Regex.Replace(Regex.Replace(name, @"\((R|TM|C)\)|\bCPU\b|@.*$", "", RegexOptions.IgnoreCase), @"\s+", " ").Trim(), Paid = "100 %", Get = (slow ? most : 100) + " %", Slow = slow, Percent = slow ? most : 100, Settings = slow ? "control:powercfg.cpl" : null,
                Advice = !slow ? null : T("Your power plan holds the processor back. Open the plan, then the advanced settings, and set the maximum processor state to 100 %." + (most == 99 ? " At 99 % it never uses its boost." : ""),
                    "Güç planın işlemciyi sınırlıyor. Planı, ardından gelişmiş ayarları aç ve en yüksek işlemci durumunu %100 yap." + (most == 99 ? " %99'da hızlandırma hiç çalışmaz." : "")),
            };
        }
    }
}
