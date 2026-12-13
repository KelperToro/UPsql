using System;
using System.Windows.Forms;
using GradeApp.DAL;
using GradeApp.Forms;

namespace GradeApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LoginForm(new Database()));
        }
    }
}
