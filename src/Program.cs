using System;
using System.Windows;

[assembly: System.Reflection.AssemblyTitle("Time Zone Converter")]
[assembly: System.Reflection.AssemblyProduct("Time Zone Converter")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]

namespace TimeZoneConverter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.Run(new MainWindow());
        }
    }
}
