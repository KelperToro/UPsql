using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using GradeApp.DAL;

namespace GradeApp.Forms
{
    internal static class Ui
    {
        private static readonly Color Canvas = Color.FromArgb(245, 248, 252);
        private static readonly Color Navy = Color.FromArgb(24, 43, 69);
        private static readonly Color Muted = Color.FromArgb(66, 87, 112);
        private static readonly Color Teal = Color.FromArgb(0, 115, 116);
        private static readonly Color Border = Color.FromArgb(211, 221, 231);
        private static readonly Font BodyFont = new Font("Segoe UI", 10);
        private static readonly Font HeadingFont = new Font("Segoe UI", 21, FontStyle.Bold);

        internal static void Prepare(Form form, string name, Size size, Size minimum, bool dialog = false)
        {
            form.Text = name;
            form.Font = BodyFont;
            form.AutoScaleMode = AutoScaleMode.Font;
            form.ForeColor = Navy;
            form.BackColor = Canvas;
            form.ClientSize = size;
            form.MinimumSize = minimum;
            form.StartPosition = dialog ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
            if (dialog)
            {
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ShowInTaskbar = false;
            }
        }

        internal static TableLayoutPanel Page()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(24, 18, 24, 18) };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return panel;
        }

        internal static void AddRow(TableLayoutPanel page, Control control, bool fill = false)
        {
            page.RowStyles.Add(new RowStyle(fill ? SizeType.Percent : SizeType.AutoSize, fill ? 100 : 0));
            page.Controls.Add(control, 0, page.RowCount);
            page.RowCount++;
        }

        internal static FlowLayoutPanel Flow()
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 10)
            };
        }

        internal static Control Heading(string title, string detail = null)
        {
            var panel = Flow();
            panel.FlowDirection = FlowDirection.TopDown;
            panel.WrapContents = false;
            panel.Margin = new Padding(0, 0, 0, 15);
            panel.Controls.Add(new Label { Text = title, Font = HeadingFont, ForeColor = Navy, AutoSize = true, Margin = Padding.Empty });
            if (!string.IsNullOrEmpty(detail))
                panel.Controls.Add(TextLabel(detail));
            return panel;
        }

        internal static Label TextLabel(string text)
        {
            return new Label { Text = text, AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 4, 8, 4) };
        }

        internal static Button Button(string text, bool primary = false)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                MinimumSize = new Size(96, 38),
                Padding = new Padding(8, 0, 8, 0),
                Margin = new Padding(0, 0, 8, 4),
                UseVisualStyleBackColor = false,
                FlatStyle = FlatStyle.Flat,
                BackColor = primary ? Teal : Color.White,
                ForeColor = primary ? Color.White : Navy
            };
            button.FlatAppearance.BorderColor = primary ? Teal : Border;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(0, 94, 96) : Color.FromArgb(233, 241, 248);
            return button;
        }

        internal static ComboBox Choice(string label, string value, int width)
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DisplayMember = label,
                ValueMember = value,
                Width = width,
                Margin = new Padding(0, 4, 12, 4)
            };
        }

        internal static DataGridView Grid(params DataGridViewColumn[] columns)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = Border,
                ReadOnly = true,
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 38,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };
            grid.RowTemplate.Height = 30;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(233, 240, 248);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Navy;
            grid.DefaultCellStyle.ForeColor = Navy;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(206, 237, 236);
            grid.DefaultCellStyle.SelectionForeColor = Navy;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 253);
            grid.Columns.AddRange(columns);
            return grid;
        }

        internal static DataGridViewTextBoxColumn Column(string value, string header, float weight, string format = null)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = value,
                HeaderText = header,
                FillWeight = weight,
                MinimumWidth = 40,
                DefaultCellStyle = new DataGridViewCellStyle { Format = format, NullValue = "—" }
            };
        }

        internal static bool Run(Form owner, Action operation)
        {
            using (new WaitCursor(owner))
            {
                try
                {
                    operation();
                    return true;
                }
                catch (Exception error) when (IsOperationError(error))
                {
                    ShowError(owner, error);
                    return false;
                }
            }
        }

        internal static bool IsOperationError(Exception error)
        {
            return error is DatabaseConnectionException || error is SqlException ||
                   error is ArgumentException || error is UnauthorizedAccessException;
        }

        internal static void ShowError(Form owner, Exception error)
        {
            MessageBox.Show(owner, ErrorMessage(error), "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        internal static string ErrorMessage(Exception error)
        {
            string message = error.Message;
            if (error is SqlException sql)
            {
                switch (sql.Number)
                {
                    case 51010:
                    case 51011:
                    case 51012:
                    case 51013:
                        break;
                    case 547:
                        message = "Проверьте выбранные группу, студента и предмет, а также диапазон оценки от 2 до 5.";
                        break;
                    default:
                        message = "SQL Server не выполнил операцию. Обновите данные и повторите попытку.";
                        break;
                }
            }
            return message;
        }

        private sealed class WaitCursor : IDisposable
        {
            private readonly Form form;

            internal WaitCursor(Form form)
            {
                this.form = form;
                form.UseWaitCursor = true;
            }

            public void Dispose()
            {
                form.UseWaitCursor = false;
            }
        }
    }
}
