using System;
using System.Linq;
using System.Text;

namespace PaidFor
{
    public static class Program
    {
        public const string Version = "0.1.0";

        [STAThread]
        public static int Main(string[] args)
        {
#if WINDOW
            if (args.Length == 3 && args[0] == "--picture")
            {
                // or nothing is drawn while no screen is connected
                AppContext.SetSwitch("Switch.System.Windows.Media.ShouldRenderEvenWhenNoDisplayDevicesAreAvailable", true);
                System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
                Words.Turkish = args[2] == "tr";
                MainWindow.Picture(args[1]);
                return 0;
            }
            return new System.Windows.Application().Run(new MainWindow());
#else
            Console.OutputEncoding = new UTF8Encoding(false);
            bool example = false;
            foreach (var option in args)
            {
                if (option == "--en" || option == "--tr") Words.Turkish = option == "--tr";
                else if (option == "--example") example = true;
                else if (option == "--version") { Console.WriteLine("paidfor " + Version); return 0; }
                else
                {
                    Console.WriteLine("paidfor: shows which parts of this PC run slower than what you paid for\n\n  paidfor-cli [--en|--tr]\n\n  --example   show made-up parts\n  --version\n\nEnds with 0 when all is well, 1 when something is slow, 2 after a mistake in the command.");
                    return option == "--help" ? 0 : 2;
                }
            }
            var items = example ? Words.Example() : Probe.All();
            Console.Write(Words.Report(items));
            return items.Any(i => i.Slow) ? 1 : 0;
#endif
        }
    }
}
