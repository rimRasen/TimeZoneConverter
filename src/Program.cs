using System;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Time Zone Converter")]
[assembly: System.Reflection.AssemblyProduct("Time Zone Converter")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace TimeZoneConverter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
