using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScreenCapture;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

