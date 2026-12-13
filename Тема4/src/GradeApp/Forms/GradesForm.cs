using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using GradeApp.DAL;

namespace GradeApp.Forms
{
    internal sealed class GradesForm : Form
    {
        private readonly Database database;
        private readonly UserSession user;
        private readonly ComboBox student = Ui.Choice("StudentLabel", "StudentId", 345);
        private readonly ComboBox subject = Ui.Choice("SubjectName", "SubjectId", 207);
        private readonly NumericUpDown grade = new NumericUpDown { Minimum = 2, Maximum = 5, Value = 5, Width = 60 };
        private readonly Button save = Ui.Button("Сохранить оценку", true);
        private readonly Label status = Ui.TextLabel(string.Empty);
        private readonly DataGridView grades = Ui.Grid(
            Ui.Column("StudentName", "Студент", 140), Ui.Column("GroupName", "Группа", 45),
            Ui.Column("SubjectName", "Предмет", 103), Ui.Column("GradeValue", "Оценка", 50),
            Ui.Column("GradeDate", "Дата", 63, "dd.MM.yyyy"));

        internal GradesForm(Database database, UserSession user, int? studentId)
        {
            this.database = database;
            this.user = user;
            Ui.Prepare(this, "Оценки — Учёт успеваемости", new Size(1010, 520), new Size(865, 425));
            StartPosition = FormStartPosition.CenterParent;
            var page = Ui.Page();
            Ui.AddRow(page, Ui.Heading("Оценки"));
            var fields = Ui.Flow();
            fields.Controls.AddRange(new[]
            {
                Field("Студент", student), Field("Предмет", subject), Field("Оценка", grade)
            });
            var actions = Ui.Flow();
            var refresh = Ui.Button("Обновить");
            actions.Controls.AddRange(new Control[] { save, refresh });
            Ui.AddRow(page, fields);
            Ui.AddRow(page, actions);
            Ui.AddRow(page, grades, true);
            Ui.AddRow(page, status);
            Controls.Add(page);

            student.SelectedValueChanged += (sender, args) => UpdateSave();
            subject.SelectedValueChanged += (sender, args) => UpdateSave();
            Shown += (sender, args) => Ui.Run(this, () => Reload(studentId, null));
            refresh.Click += (sender, args) => Ui.Run(this, () => Reload(student.SelectedValue as int?, subject.SelectedValue as int?));
            save.Click += (sender, args) => SaveGrade();
            grades.CellClick += (sender, args) =>
            {
                if (args.RowIndex >= 0 && grades.Rows[args.RowIndex].DataBoundItem is DataRowView current)
                {
                    student.SelectedValue = current.Row.Field<int>("StudentId");
                    subject.SelectedValue = current.Row.Field<int>("SubjectId");
                    grade.Value = current.Row.Field<int>("GradeValue");
                }
            };
            UpdateSave();
        }

        private static Control Field(string title, Control field)
        {
            var panel = Ui.Flow();
            panel.FlowDirection = FlowDirection.TopDown;
            panel.WrapContents = false;
            panel.Margin = new Padding(0, 0, 8, 0);
            panel.Controls.Add(Ui.TextLabel(title));
            panel.Controls.Add(field);
            return panel;
        }

        private void Reload(int? selectedStudent, int? selectedSubject)
        {
            student.DataSource = database.GetStudents(user);
            subject.DataSource = database.GetSubjects(user);
            if (selectedStudent.HasValue)
                student.SelectedValue = selectedStudent.Value;
            if (selectedSubject.HasValue)
                subject.SelectedValue = selectedSubject.Value;
            grades.DataSource = database.GetGrades(user);
            status.Text = "Оценок в списке: " + grades.Rows.Count;
            UpdateSave();
        }

        private void UpdateSave()
        {
            save.Enabled = student.SelectedValue is int && subject.SelectedValue is int;
        }

        private void SaveGrade()
        {
            if (!(student.SelectedValue is int studentId) || !(subject.SelectedValue is int subjectId))
                return;
            Ui.Run(this, () =>
            {
                database.SetGrade(user, studentId, subjectId, Decimal.ToInt32(grade.Value));
                grades.DataSource = database.GetGrades(user);
                status.Text = "Оценка сохранена.  Оценок в списке: " + grades.Rows.Count;
            });
        }
    }
}
