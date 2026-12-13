using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using GradeApp.DAL;

namespace GradeApp.Forms
{
    internal sealed class StudentEditor : Form
    {
        private readonly Database database;
        private readonly UserSession user;
        private readonly int? studentId;
        private readonly TextBox lastName = new TextBox { Dock = DockStyle.Fill, MaxLength = StudentDetails.NameLength };
        private readonly TextBox firstName = new TextBox { Dock = DockStyle.Fill, MaxLength = StudentDetails.NameLength };
        private readonly TextBox middleName = new TextBox { Dock = DockStyle.Fill, MaxLength = StudentDetails.NameLength };
        private readonly ComboBox group = Ui.Choice("GroupName", "GroupId", 230);
        private readonly DateTimePicker birth = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short, Width = 160,
            MinDate = StudentDetails.EarliestBirthDate, MaxDate = DateTime.Today
        };

        internal StudentEditor(Database database, UserSession user, DataTable groups, int? defaultGroupId, DataRow row)
        {
            this.database = database;
            this.user = user;
            studentId = row?.Field<int>("StudentId");
            string title = studentId.HasValue ? "Карточка студента" : "Новый студент";
            Ui.Prepare(this, title, new Size(485, 465), new Size(485, 465), true);
            group.DataSource = groups;
            if (studentId.HasValue)
            {
                lastName.Text = row.Field<string>("LastName");
                firstName.Text = row.Field<string>("FirstName");
                middleName.Text = row.Field<string>("MiddleName");
                group.SelectedValue = row.Field<int>("GroupId");
                birth.Value = row.Field<DateTime>("BirthDate");
            }
            else
            {
                if (defaultGroupId.HasValue)
                    group.SelectedValue = defaultGroupId.Value;
                birth.Value = DateTime.Today.AddYears(-18);
            }

            var page = Ui.Page();
            Ui.AddRow(page, Ui.Heading(title));
            Ui.AddRow(page, Ui.TextLabel("Фамилия"));
            Ui.AddRow(page, lastName);
            Ui.AddRow(page, Ui.TextLabel("Имя"));
            Ui.AddRow(page, firstName);
            Ui.AddRow(page, Ui.TextLabel("Отчество"));
            Ui.AddRow(page, middleName);
            Ui.AddRow(page, Ui.TextLabel("Группа"));
            Ui.AddRow(page, group);
            Ui.AddRow(page, Ui.TextLabel("Дата рождения"));
            Ui.AddRow(page, birth);
            var actions = Ui.Flow();
            actions.Margin = new Padding(0, 10, 0, 0);
            var save = Ui.Button("Сохранить", true);
            var cancel = Ui.Button("Отмена");
            cancel.DialogResult = DialogResult.Cancel;
            actions.Controls.AddRange(new Control[] { save, cancel });
            Ui.AddRow(page, actions);
            Controls.Add(page);
            AcceptButton = save;
            CancelButton = cancel;
            save.Click += (sender, args) => Save();
        }

        internal int? SavedId { get; private set; }
        internal string ResultText { get; private set; }

        private void Save()
        {
            if (Ui.Run(this, () =>
            {
                var details = new StudentDetails(group.SelectedValue is int id ? id : 0, lastName.Text,
                    firstName.Text, middleName.Text, birth.Value);
                if (studentId.HasValue)
                {
                    bool changed = database.UpdateStudent(user, studentId.Value, details);
                    SavedId = changed ? studentId : null;
                    ResultText = changed ? "Карточка обновлена." : "Карточка уже удалена.";
                }
                else
                {
                    SavedId = database.AddStudent(user, details);
                    ResultText = "Студент добавлен.";
                }
            }))
                DialogResult = DialogResult.OK;
        }
    }
}
