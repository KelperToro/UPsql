using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GraphPathFinder.Core;

namespace GraphPathFinder
{
    /// <summary>Окно ввода графа, расчёта расстояний и просмотра маршрута.</summary>
    public sealed class MainForm : Form
    {
        private readonly Font normalFont = new Font("Segoe UI", 10);
        private readonly Font headingFont = new Font("Segoe UI", 11, FontStyle.Bold);
        private readonly Font titleFont = new Font("Segoe UI", 23, FontStyle.Bold);
        private readonly DataGridView matrix = CreateGrid(false);
        private readonly DataGridView results = CreateGrid(true);
        private readonly GraphCanvas canvas = new GraphCanvas { Dock = DockStyle.Fill, Margin = Padding.Empty };
        private readonly NumericUpDown vertexCount = new NumericUpDown
        {
            Minimum = 1,
            Maximum = GraphModel.MaximumVertexCount,
            Width = 54,
            AccessibleName = "Число вершин"
        };
        private readonly ComboBox source = CreatePicker("Начальная вершина");
        private readonly ComboBox destination = CreatePicker("Конечная вершина");
        private readonly Label resultNote = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Palette.Muted,
            AutoEllipsis = true
        };
        private readonly Label status = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        private readonly TextBox routeText = new TextBox
        {
            AccessibleName = "Найденный маршрут",
            ReadOnly = true,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = Palette.Surface,
            ForeColor = Palette.Ink,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };

        private GraphModel graph;
        private DijkstraResult dijkstra;
        private bool updating;
        private string matrixIssue;

        /// <summary>Открывает форму с контрольным примером.</summary>
        public MainForm()
        {
            Text = "Кратчайшие пути в графе";
            Font = normalFont;
            ForeColor = Palette.Ink;
            BackColor = Palette.Background;
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1160, 734);
            MinimumSize = new Size(1000, 670);
            StartPosition = FormStartPosition.CenterParent;

            var layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 4,
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 12, 20, 7)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 59));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 53));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.Controls.Add(new Label
            {
                Text = "Кратчайшие пути",
                Font = titleFont,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            }, 0, 0);
            layout.Controls.Add(CreateToolbar(), 0, 1);
            layout.Controls.Add(CreateWorkspace(), 0, 2);
            layout.Controls.Add(status, 0, 3);
            Controls.Add(layout);

            matrix.CellValueChanged += MirrorWeight;
            source.SelectedIndexChanged += (_, __) =>
            {
                if (!updating && dijkstra != null)
                {
                    ResetResults();
                    ShowStatus("Начальная вершина изменена. Запустите расчёт заново.");
                }
            };
            destination.SelectedIndexChanged += (_, __) =>
            {
                if (!updating && dijkstra != null)
                    ShowRoute();
            };

            using (var stream = typeof(MainForm).Assembly.GetManifestResourceStream("GraphPathFinder.Roads.txt"))
            using (var reader = new StreamReader(stream))
                DisplayGraph(GraphInput.Read(reader));
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                normalFont.Dispose();
                headingFont.Dispose();
                titleFont.Dispose();
            }
        }

        private Control CreateToolbar()
        {
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 2, 0, 3)
            };
            var create = CreateButton("Создать матрицу", false, (_, __) => DisplayGraph(GraphModel.WithDefaultNames((int)vertexCount.Value)));
            var load = CreateButton("Открыть файл", false, (_, __) => LoadGraph());
            load.Margin = new Padding(0, 3, 21, 3);

            toolbar.Controls.AddRange(new Control[]
            {
                ToolbarLabel("Вершин"), vertexCount, create, load,
                ToolbarLabel("Из"), source, ToolbarLabel("В"), destination,
                CreateButton("Дейкстра", true, (_, __) => RunDijkstra()),
                CreateButton("Флойд–Уоршелл", true, (_, __) => RunFloyd())
            });
            vertexCount.Margin = new Padding(0, 7, 7, 0);
            return toolbar;
        }

        private Control CreateWorkspace()
        {
            var panes = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 1,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty
            };
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            panes.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var tables = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 8, 0)
            };
            tables.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
            tables.RowStyles.Add(new RowStyle(SizeType.Percent, 44));
            var matrixCard = CreateCard("Матрица смежности", new Label
            {
                Text = "Пустая ячейка означает отсутствие дороги. Вес вводится в любой половине матрицы.",
                Dock = DockStyle.Fill,
                ForeColor = Palette.Muted,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft
            }, matrix);
            matrixCard.Margin = new Padding(0, 0, 0, 6);
            tables.Controls.Add(matrixCard, 0, 0);

            var resultCard = CreateCard("Кратчайшие расстояния", resultNote, results);
            resultCard.Margin = new Padding(0, 6, 0, 0);
            tables.Controls.Add(resultCard, 0, 1);

            var drawing = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 4,
                Dock = DockStyle.Fill,
                Padding = new Padding(13, 7, 13, 10),
                Margin = new Padding(8, 0, 0, 0),
                BackColor = Palette.Surface
            };
            drawing.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            drawing.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            drawing.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
            drawing.RowStyles.Add(new RowStyle(SizeType.Absolute, 53));
            drawing.Controls.Add(Heading("Граф дорог"), 0, 0);
            drawing.Controls.Add(canvas, 0, 1);
            drawing.Controls.Add(Heading("Маршрут"), 0, 2);
            drawing.Controls.Add(routeText, 0, 3);

            panes.Controls.Add(tables, 0, 0);
            panes.Controls.Add(drawing, 1, 0);
            return panes;
        }

        private TableLayoutPanel CreateCard(string title, Label description, DataGridView grid)
        {
            var card = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 3,
                Dock = DockStyle.Fill,
                Padding = new Padding(11, 6, 11, 11),
                BackColor = Palette.Surface
            };
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            card.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            card.Controls.Add(Heading(title), 0, 0);
            card.Controls.Add(description, 0, 1);
            card.Controls.Add(grid, 0, 2);
            grid.AccessibleName = title;
            return card;
        }

        private Label Heading(string text) => new Label
        {
            Text = text,
            Font = headingFont,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };

        private void DisplayGraph(GraphModel newGraph)
        {
            updating = true;
            try
            {
                graph = newGraph;
                matrixIssue = null;
                vertexCount.Value = graph.VertexCount;
                source.Items.Clear();
                destination.Items.Clear();
                var names = graph.Names.Cast<object>().ToArray();
                source.Items.AddRange(names);
                destination.Items.AddRange(names);
                source.SelectedIndex = 0;
                destination.SelectedIndex = graph.VertexCount - 1;
                ConfigureMatrix(matrix, graph);

                for (int row = 0; row < graph.VertexCount; row++)
                {
                    for (int column = 0; column < graph.VertexCount; column++)
                    {
                        var cell = matrix[column, row];
                        if (row == column)
                        {
                            cell.ReadOnly = true;
                            cell.Value = "—";
                            cell.Style.BackColor = Palette.Background;
                        }
                        else if (graph.GetWeight(row, column) is double weight)
                        {
                            cell.Value = weight.ToString("R", CultureInfo.CurrentCulture);
                        }
                    }
                }
            }
            finally
            {
                updating = false;
            }

            ResetResults();
            ShowStatus("Ввод и расчёт для дорог с двусторонним движением.");
        }

        private void MirrorWeight(object sender, DataGridViewCellEventArgs e)
        {
            if (updating || e.RowIndex < 0 || e.ColumnIndex < 0 || e.RowIndex == e.ColumnIndex)
                return;

            updating = true;
            try
            {
                matrix[e.RowIndex, e.ColumnIndex].Value = matrix[e.ColumnIndex, e.RowIndex].Value;
            }
            finally
            {
                updating = false;
            }

            var editedGraph = new GraphModel(graph.Names);
            matrixIssue = null;
            for (int row = 0; row < editedGraph.VertexCount; row++)
            {
                for (int column = row + 1; column < editedGraph.VertexCount; column++)
                {
                    string message = null;
                    string text = Convert.ToString(matrix[column, row].Value, CultureInfo.CurrentCulture);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        try
                        {
                            editedGraph.SetWeight(row, column, GraphInput.ParseWeight(text));
                        }
                        catch (FormatException error)
                        {
                            message = error.Message + $" ({graph.Names[row]} — {graph.Names[column]})";
                            matrixIssue = matrixIssue ?? message;
                        }
                    }
                    matrix[column, row].ErrorText = matrix[row, column].ErrorText = message ?? string.Empty;
                }
            }
            graph = editedGraph;
            ResetResults();
            ShowStatus(matrixIssue ?? "Матрица обновлена. Выберите алгоритм расчёта.", matrixIssue != null);
        }

        private bool CanCalculate()
        {
            matrix.EndEdit();
            if ((int)vertexCount.Value != graph.VertexCount)
            {
                ShowStatus("Чтобы применить новое число вершин, нажмите «Создать матрицу».", true);
                return false;
            }
            if (matrixIssue != null)
            {
                ShowStatus(matrixIssue, true);
                return false;
            }
            return true;
        }

        private void RunDijkstra()
        {
            if (!CanCalculate())
                return;

            ResetResults();
            try
            {
                int start = source.SelectedIndex;
                dijkstra = PathFinder.Dijkstra(graph, start);
                results.RowHeadersVisible = false;
                AddColumn(results, "vertex", "Вершина", DataGridViewAutoSizeColumnMode.Fill);
                AddColumn(results, "distance", "Расстояние", DataGridViewAutoSizeColumnMode.Fill);
                for (int vertex = 0; vertex < graph.VertexCount; vertex++)
                {
                    double distance = dijkstra.Distances[vertex];
                    results.Rows.Add(graph.Names[vertex], double.IsPositiveInfinity(distance) ? "∞ (недостижима)" : DistanceText(distance));
                }

                resultNote.Text = "Дейкстра · из вершины " + graph.Names[start];
                ShowRoute();
                ShowStatus("Расчёт завершён.");
            }
            catch (OverflowException error)
            {
                ShowStatus(error.Message, true);
            }
        }

        private void ShowRoute()
        {
            int end = destination.SelectedIndex;
            var route = dijkstra.RouteTo(end);
            canvas.Display(graph, route);
            if (route.Count == 0)
            {
                routeText.Text = $"Из {graph.Names[source.SelectedIndex]} в {graph.Names[end]} пути нет.";
                return;
            }

            string names = string.Join(" → ", route.Select(vertex => graph.Names[vertex]));
            routeText.Text = names + Environment.NewLine + "Длина " + DistanceText(dijkstra.Distances[end]);
        }

        private void RunFloyd()
        {
            if (!CanCalculate())
                return;

            ResetResults();
            try
            {
                var distances = PathFinder.Floyd(graph);
                ConfigureMatrix(results, graph);
                for (int from = 0; from < graph.VertexCount; from++)
                {
                    for (int to = 0; to < graph.VertexCount; to++)
                        results[to, from].Value = DistanceText(distances[from, to]);
                }
                resultNote.Text = "Флойд–Уоршелл · все пары · ∞ означает отсутствие пути";
                ShowStatus("Расчёт завершён.");
            }
            catch (OverflowException error)
            {
                ShowStatus(error.Message, true);
            }
        }

        private void ResetResults()
        {
            dijkstra = null;
            results.Rows.Clear();
            results.Columns.Clear();
            resultNote.Text = "Выберите алгоритм для расчёта расстояний.";
            routeText.Text = "Запустите алгоритм Дейкстры для выбранной пары вершин.";
            canvas.Display(graph, Array.Empty<int>());
        }

        private void LoadGraph()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = "Открыть файл графа",
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*",
                CheckFileExists = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    GraphModel loaded;
                    using (var reader = File.OpenText(dialog.FileName))
                        loaded = GraphInput.Read(reader);

                    DisplayGraph(loaded);
                    ShowStatus("Граф загружен из файла " + Path.GetFileName(dialog.FileName) + ".");
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is FormatException)
                {
                    MessageBox.Show(this, error.Message, "Ошибка загрузки графа", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void ShowStatus(string message, bool error = false)
        {
            status.Text = message;
            status.ForeColor = error ? Palette.Route : Palette.Muted;
        }

        private static void ConfigureMatrix(DataGridView grid, GraphModel model)
        {
            grid.Rows.Clear();
            grid.Columns.Clear();
            grid.RowHeadersVisible = true;
            grid.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.AutoSizeToAllHeaders;
            for (int column = 0; column < model.VertexCount; column++)
                AddColumn(grid, "vertex" + column, model.Names[column], DataGridViewAutoSizeColumnMode.None);

            grid.Rows.Add(model.VertexCount);
            for (int row = 0; row < model.VertexCount; row++)
                grid.Rows[row].HeaderCell.Value = model.Names[row];

            // Длинные имена доступны полностью при наведении на заголовок.
            grid.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
            grid.RowHeadersWidth = Math.Min(146, Math.Max(43, grid.RowHeadersWidth));
            grid.TopLeftHeaderCell.Value = "↘";
            for (int vertex = 0; vertex < model.VertexCount; vertex++)
                grid.Rows[vertex].HeaderCell.ToolTipText = model.Names[vertex];
        }

        private static void AddColumn(DataGridView grid, string name, string title, DataGridViewAutoSizeColumnMode sizeMode)
        {
            int width = TextRenderer.MeasureText(title, grid.Font).Width + 18;
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = title,
                ToolTipText = title,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                AutoSizeMode = sizeMode,
                Width = Math.Min(146, Math.Max(67, width)),
                MinimumWidth = 56
            });
        }

        private static string DistanceText(double distance) =>
            double.IsPositiveInfinity(distance) ? "∞" : distance.ToString("R", CultureInfo.CurrentCulture);

        private static DataGridView CreateGrid(bool readOnly) => new DataGridView
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            BackgroundColor = Palette.Surface,
            GridColor = Palette.Border,
            BorderStyle = BorderStyle.FixedSingle,
            RowTemplate = { Height = 27 },
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 29,
            ColumnHeadersDefaultCellStyle = { BackColor = Palette.Tint, ForeColor = Palette.Ink },
            RowHeadersDefaultCellStyle = { BackColor = Palette.Tint, ForeColor = Palette.Ink, Alignment = DataGridViewContentAlignment.MiddleLeft },
            DefaultCellStyle =
            {
                ForeColor = Palette.Ink,
                SelectionBackColor = Palette.Tint,
                SelectionForeColor = Palette.Ink,
                Alignment = DataGridViewContentAlignment.MiddleCenter
            },
            ReadOnly = readOnly,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false
        };

        private static ComboBox CreatePicker(string name) => new ComboBox
        {
            AccessibleName = name,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DropDownWidth = 176,
            Width = 86,
            Margin = new Padding(0, 7, 10, 0)
        };

        private static Label ToolbarLabel(string text) => new Label
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(0, 10, 6, 0),
            ForeColor = Palette.Muted
        };

        private static Button CreateButton(string label, bool primary, EventHandler click)
        {
            var button = new Button
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 32),
                Padding = new Padding(7, 1, 7, 1),
                Margin = new Padding(0, 3, 7, 3),
                FlatStyle = FlatStyle.Flat,
                Text = label,
                UseVisualStyleBackColor = false,
                BackColor = primary ? Palette.Accent : Palette.Surface,
                ForeColor = primary ? Palette.Surface : Palette.Ink
            };
            button.FlatAppearance.BorderColor = primary ? Palette.Accent : Palette.Border;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(0, 88, 85) : Palette.Tint;
            button.Click += click;
            return button;
        }
    }
}
