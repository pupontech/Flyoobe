using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Flyby11
{
    internal static class Program
    {
        /// <summary>
        /// Der Haupteinstiegspunkt für die Anwendung.
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            // Headless elevated helper for the Lancache DNS switch: no forms.
            if (args.Length > 0 && (args[0] == LancacheDnsHelper.SessionArgument || args[0] == LancacheDnsHelper.RestoreArgument))
                return LancacheDnsHelper.Run(args);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
