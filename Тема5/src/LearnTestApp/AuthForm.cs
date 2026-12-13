using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using LearnTestApp.Core;

namespace LearnTestApp
{
    internal sealed class AuthForm : Form
    {
        private readonly Storage _storage;
        private readonly TabControl _tabs = new TabControl { Dock = DockStyle.Fill, Margin = new Padding(0, 14, 0, 0) };
        private readonly Label _status = Theme.Label("");

        internal AuthForm(Storage storage)
        {
            _storage = storage;
            Theme.Apply(this, "Учебный практикум", new Size(520, 425), Size.Empty);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            var frame = Theme.Layout(1, 3, new Padding(24));
            frame.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            frame.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            frame.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            frame.Controls.Add(Theme.Title("Учебный практикум"), 0, 0);
            frame.Controls.Add(_tabs, 0, 1);
            frame.Controls.Add(_status, 0, 2);
            _status.Anchor = AnchorStyles.Left;
            _status.ForeColor = Theme.Muted;
            Controls.Add(frame);

            var signIn = AddPage("Вход", false);
            var register = AddPage("Регистрация", true);
            _tabs.SelectedIndexChanged += (sender, args) =>
            {
                _status.Text = "";
                AcceptButton = _tabs.SelectedIndex == 0 ? signIn : register;
            };
            AcceptButton = signIn;
        }

        private Button AddPage(string caption, bool registration)
        {
            var tab = new TabPage(caption) { BackColor = Color.White };
            var fields = Theme.Layout(1, registration ? 7 : 5, new Padding(16));
            var login = AddField(fields, 0, "Логин");
            var password = AddField(fields, 2, "Пароль");
            password.UseSystemPasswordChar = true;
            TextBox fullName = registration ? AddField(fields, 4, "Имя для отображения (необязательно)") : null;

            var action = Theme.Button(registration ? "Создать профиль" : "Войти", true);
            action.Margin = new Padding(0, 4, 0, 0);
            action.Click += async (sender, args) =>
                await OpenProfile(registration, login.Text, password, fullName?.Text);
            fields.Controls.Add(action, 0, registration ? 6 : 4);
            tab.Controls.Add(fields);
            _tabs.TabPages.Add(tab);
            return action;
        }

        private static TextBox AddField(TableLayoutPanel layout, int row, string name)
        {
            var label = Theme.Label(name);
            label.Margin = new Padding(0, 0, 0, 3);
            var field = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 12),
                AccessibleName = name
            };
            layout.Controls.Add(label, 0, row);
            layout.Controls.Add(field, 0, row + 1);
            return field;
        }

        private async Task OpenProfile(bool registration, string login, TextBox passwordField, string fullName)
        {
            if (!_tabs.Enabled)
                return;

            string password = passwordField.Text;
            _tabs.Enabled = false;
            _status.Text = "Открываем профиль…";
            try
            {
                var profile = await Task.Run(() => registration
                    ? _storage.Register(login, password, fullName)
                    : _storage.SignIn(login, password));
                if (IsDisposed)
                    return;

                if (profile == null)
                {
                    _status.Text = registration ? "Такой логин уже существует." : "Неверный логин или пароль.";
                    return;
                }

                _status.Text = "";
                passwordField.Clear();
                Hide();
                using (var main = new MainForm(_storage, profile))
                {
                    main.StartPosition = FormStartPosition.CenterScreen;
                    main.ShowDialog();
                }
                Show();
            }
            catch (Exception error) when (error is StorageException || error is ArgumentException)
            {
                if (IsDisposed)
                    return;

                _status.Text = error is ArgumentException ? error.Message : "Данные профиля недоступны.";
                if (error is StorageException)
                    Theme.Error(this, error);
            }
            finally
            {
                if (!IsDisposed)
                    _tabs.Enabled = true;
            }
        }
    }
}
