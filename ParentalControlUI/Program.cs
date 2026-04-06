using System;
using System.Runtime.Versioning;
using System.Windows.Forms;

namespace ParentalControlUI;

[SupportedOSPlatform("windows")]
internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
