using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace MyComponents
{
    /// <summary>Поле ввода с подписью и пояснением ошибки рядом с полем.</summary>
    public sealed class LabeledTextBox : UserControl
    {
        private readonly TextBox editor = new TextBox { Dock = DockStyle.Fill };
        private readonly Label caption = new Label { Dock = DockStyle.Fill, AutoEllipsis = true };
        private readonly Label warning = new Label { Dock = DockStyle.Fill, ForeColor = Color.Firebrick, AutoEllipsis = true };
        private Func<string, string> rule;

        /// <summary>Создаёт поле, которому можно назначить правило в любой момент.</summary>
        public LabeledTextBox()
        {
            Size = new Size(280, 88);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 33));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(caption);
            layout.Controls.Add(editor);
            layout.Controls.Add(warning);
            Controls.Add(layout);
            editor.TextChanged += (s, e) => { ValidateInput(); OnTextChanged(EventArgs.Empty); };
        }

        /// <summary>Текст над полем и его доступное имя.</summary>
        public string Caption
        {
            get => caption.Text;
            set => caption.Text = editor.AccessibleName = value;
        }

        /// <summary>Редактируемое значение.</summary>
        [Browsable(true)]
        public override string Text
        {
            get => editor?.Text ?? string.Empty;
            set { if (editor != null) editor.Text = value ?? string.Empty; }
        }

        /// <summary>Функция возвращает сообщение об ошибке или пустую строку при успехе.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<string, string> ValidationRule
        {
            get => rule;
            set { rule = value; ValidateInput(); }
        }

        /// <summary>Результат последней проверки.</summary>
        [Browsable(false)]
        public bool IsValid => warning.Text.Length == 0;

        /// <summary>Срабатывает при появлении, изменении или исчезновении ошибки.</summary>
        public event EventHandler ValidationChanged;

        /// <summary>Применяет текущее правило и сразу показывает результат.</summary>
        public bool ValidateInput()
        {
            string message = rule?.Invoke(Text) ?? string.Empty;
            if (warning.Text != message)
            {
                warning.Text = message;
                editor.AccessibleDescription = message;
                editor.BackColor = IsValid ? SystemColors.Window : Color.MistyRose;
                ValidationChanged?.Invoke(this, EventArgs.Empty);
            }
            return IsValid;
        }
    }
}
