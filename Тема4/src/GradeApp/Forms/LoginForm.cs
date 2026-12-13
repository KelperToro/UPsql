using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using GradeApp.DAL;

namespace GradeApp.Forms
{
    internal sealed class LoginForm : Form
    {
        private readonly Database database;
        private readonly TextBox login = new TextBox { Dock = DockStyle.Fill, MaxLength = 50 };
        private readonly TextBox password = new TextBox { Dock = DockStyle.Fill, MaxLength = 256, UseSystemPasswordChar = true };
        private readonly Button signIn = Ui.Button("Войти", true);
        private readonly Label status = Ui.TextLabel(string.Empty);
        private bool databaseReady;

        internal LoginForm(Database database)
        {
            this.database = database;
            Ui.Prepare(this, "Вход — Учёт успеваемости", new Size(435, 305), new Size(435, 305));
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            var page = Ui.Page();
            Ui.AddRow(page, Ui.Heading("Учёт успеваемости", "Вход в систему"));
            Ui.AddRow(page, Ui.TextLabel("Логин"));
            Ui.AddRow(page, login);
            Ui.AddRow(page, Ui.TextLabel("Пароль"));
            Ui.AddRow(page, password);
            Ui.AddRow(page, status);
            signIn.Margin = new Padding(0, 8, 0, 0);
            Ui.AddRow(page, signIn);
            Controls.Add(page);
            AcceptButton = signIn;
            signIn.Click += async (sender, args) => await Authenticate();
        }

        private async Task Authenticate()
        {
            if (string.IsNullOrWhiteSpace(login.Text) || password.Text.Length == 0)
            {
                status.Text = "Введите логин и пароль.";
                return;
            }

            string account = login.Text;
            string secret = password.Text;
            status.Text = "Подключение к базе данных…";
            signIn.Enabled = login.Enabled = password.Enabled = false;
            try
            {
                UserSession user = await Task.Run(() =>
                {
                    if (!databaseReady)
                    {
                        database.Initialize();
                        databaseReady = true;
                    }
                    return database.Authenticate(account, secret);
                });
                if (IsDisposed)
                    return;
                if (user == null)
                {
                    status.Text = "Неверный логин или пароль.";
                    return;
                }

                Hide();
                using (var main = new StudentsForm(database, user))
                    main.ShowDialog();
                Close();
            }
            catch (Exception error) when (Ui.IsOperationError(error))
            {
                if (!IsDisposed)
                {
                    status.Text = string.Empty;
                    Ui.ShowError(this, error);
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    signIn.Enabled = login.Enabled = password.Enabled = true;
                    password.Clear();
                    password.Focus();
                }
            }
        }
    }
}
