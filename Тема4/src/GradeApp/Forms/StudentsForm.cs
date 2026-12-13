using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GradeApp.DAL;

namespace GradeApp.Forms
{
    internal class StudentsForm : Form
    {
        private readonly Database database;
        private readonly UserSession user;
        private readonly ComboBox filter = Ui.Choice("GroupName", "GroupId", 180);
        private readonly Button add = Ui.Button("Добавить студента", true);
        private readonly Button edit = Ui.Button("Изменить");
        private readonly Button delete = Ui.Button("Удалить");
        private readonly Label status = Ui.TextLabel(string.Empty);
        private readonly DataGridView students = Ui.Grid(
            Ui.Column("StudentId", "№", 30),
            Ui.Column("LastName", "Фамилия", 100), Ui.Column("FirstName", "Имя", 85),
            Ui.Column("MiddleName", "Отчество", 100), Ui.Column("GroupName", "Группа", 55),
            Ui.Column("BirthDate", "Дата рождения", 85, "dd.MM.yyyy"));
        private DataTable groups;
        private bool updatingGroups;

        internal StudentsForm(Database database, UserSession user)
        {
            this.database = database;
            this.user = user;
            Ui.Prepare(this, "Студенты — Учёт успеваемости", new Size(960, 550), new Size(840, 420));
            var page = Ui.Page();
            string role = user.Role == UserRole.Administrator ? "Администратор" : "Преподаватель";
            Ui.AddRow(page, Ui.Heading("Студенты", user.FullName == role ? role : user.FullName + " · " + role));

            var controls = Ui.Flow();
            var refresh = Ui.Button("Обновить");
            var grades = Ui.Button("Оценки");
            var report = Ui.Button("Средний балл");
            controls.Controls.AddRange(new Control[] { Ui.TextLabel("Группа"), filter, refresh, grades, report });
            Ui.AddRow(page, controls);
            if (user.Role == UserRole.Administrator)
            {
                var modifications = Ui.Flow();
                modifications.Controls.AddRange(new Control[] { add, edit, delete });
                Ui.AddRow(page, modifications);
            }

            Ui.AddRow(page, students, true);
            Ui.AddRow(page, status);
            Controls.Add(page);

            Shown += (sender, args) => LoadList(RefreshGroupsAndStudents);
            refresh.Click += (sender, args) => LoadList(RefreshGroupsAndStudents);
            filter.SelectedValueChanged += (sender, args) =>
            {
                if (!updatingGroups)
                    LoadList(() => ReloadStudents());
            };
            grades.Click += (sender, args) =>
            {
                using (var form = new GradesForm(database, user, SelectedStudent?.Field<int>("StudentId")))
                    form.ShowDialog(this);
            };
            report.Click += (sender, args) => OpenReport();
            add.Click += (sender, args) => OpenEditor(null);
            edit.Click += (sender, args) => OpenEditor(SelectedStudent);
            delete.Click += (sender, args) => DeleteStudent();
            students.SelectionChanged += (sender, args) => UpdateButtons();
            students.CellDoubleClick += (sender, args) =>
            {
                if (args.RowIndex >= 0 && edit.Enabled)
                    OpenEditor(SelectedStudent);
            };
            UpdateButtons();
        }

        private int? GroupFilter
        {
            get
            {
                if (filter.SelectedValue is int groupId && groupId > 0)
                    return groupId;
                return null;
            }
        }

        private DataRow SelectedStudent => (students.CurrentRow?.DataBoundItem as DataRowView)?.Row;

        private void LoadList(Action reload)
        {
            try
            {
                reload();
            }
            catch (Exception error) when (Ui.IsOperationError(error))
            {
                status.Text = Ui.ErrorMessage(error);
            }
        }

        private void RefreshGroupsAndStudents()
        {
            int? selectedGroup = GroupFilter;
            int? selectedStudentId = SelectedStudent?.Field<int>("StudentId");
            groups = database.GetGroups(user);
            var options = groups.Copy();
            var allGroups = options.NewRow();
            allGroups["GroupId"] = 0;
            allGroups["GroupName"] = "Все группы";
            options.Rows.InsertAt(allGroups, 0);

            updatingGroups = true;
            try
            {
                filter.DataSource = options;
                filter.SelectedValue = selectedGroup.HasValue &&
                                       options.AsEnumerable().Any(row => row.Field<int>("GroupId") == selectedGroup.Value)
                    ? selectedGroup.Value : 0;
            }
            finally
            {
                updatingGroups = false;
            }
            ReloadStudents(selectedStudentId);
        }

        private void ReloadStudents(int? selectedId = null, string result = null)
        {
            students.DataSource = database.GetStudents(user, GroupFilter);
            if (selectedId.HasValue)
            {
                foreach (DataGridViewRow row in students.Rows)
                {
                    if (((DataRowView)row.DataBoundItem).Row.Field<int>("StudentId") == selectedId.Value)
                    {
                        students.CurrentCell = row.Cells[0];
                        break;
                    }
                }
            }
            status.Text = "Студентов в списке: " + students.Rows.Count;
            if (result != null)
                status.Text = result + "  " + status.Text;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool isAdmin = user.Role == UserRole.Administrator;
            add.Enabled = isAdmin && groups != null && groups.Rows.Count > 0;
            edit.Enabled = delete.Enabled = isAdmin && SelectedStudent != null;
        }

        private void OpenEditor(DataRow student)
        {
            if (!add.Enabled)
                return;
            using (var dialog = new StudentEditor(database, user, groups, GroupFilter, student))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    Ui.Run(this, () => ReloadStudents(dialog.SavedId, dialog.ResultText));
            }
        }

        private void DeleteStudent()
        {
            DataRow selected = SelectedStudent;
            if (selected == null)
                return;
            string name = selected.Field<string>("LastName") + " " + selected.Field<string>("FirstName");
            if (MessageBox.Show(this, "Удалить карточку «" + name + "» и все её оценки?",
                    "Удаление студента", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
                != DialogResult.Yes)
                return;

            Ui.Run(this, () =>
            {
                bool removed = database.DeleteStudent(user, selected.Field<int>("StudentId"));
                ReloadStudents(result: removed ? "Карточка удалена." : "Карточка уже удалена.");
            });
        }

        private void OpenReport()
        {
            DataTable rows = null;
            if (!Ui.Run(this, () => rows = database.GetAverageGrades(user)))
                return;
            using (var form = new Form())
            {
                Ui.Prepare(form, "Средний балл", new Size(780, 485), new Size(650, 340), true);
                var page = Ui.Page();
                Ui.AddRow(page, Ui.Heading("Средний балл"));
                var report = Ui.Grid(Ui.Column("StudentId", "№", 25), Ui.Column("StudentName", "Студент", 145),
                    Ui.Column("GroupName", "Группа", 54), Ui.Column("GradeCount", "Оценок", 51),
                    Ui.Column("AverageGrade", "Средний балл", 81, "0.00"));
                report.DataSource = rows;
                Ui.AddRow(page, report, true);
                form.Controls.Add(page);
                form.ShowDialog(this);
            }
        }
    }
}
