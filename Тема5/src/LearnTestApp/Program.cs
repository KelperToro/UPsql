using System;
using System.IO;
using System.Windows.Forms;
using LearnTestApp.Core;

namespace LearnTestApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LearnTestApp");
            Application.Run(new AuthForm(new Storage(dataFolder)));
        }
    }
}
