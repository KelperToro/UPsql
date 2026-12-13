using System.Windows.Forms;

namespace MyComponents
{
    /// <summary>Диалог с безопасным ответом по умолчанию.</summary>
    public static class ConfirmHelper
    {
        /// <summary>Возвращает true только при явном выборе «Да».</summary>
        public static bool Ask(IWin32Window owner, string question, string title = "Подтверждение") =>
            MessageBox.Show(owner, question, title, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }
}
