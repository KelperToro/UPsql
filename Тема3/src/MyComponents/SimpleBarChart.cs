using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MyComponents
{
    /// <summary>Столбчатая диаграмма с прокруткой для большого числа категорий.</summary>
    public sealed class SimpleBarChart : ScrollableControl
    {
        private const int Slot = 92;
        private Color barColor = Color.FromArgb(0, 119, 113);

        /// <summary>Создаёт пустую диаграмму.</summary>
        public SimpleBarChart()
        {
            AutoScroll = DoubleBuffered = ResizeRedraw = true;
            BackColor = Color.White;
        }

        /// <summary>Данные текущего набора в порядке вывода.</summary>
        public IReadOnlyList<KeyValuePair<string, double>> Items { get; private set; }
            = Array.Empty<KeyValuePair<string, double>>();

        /// <summary>Заливка всех столбцов.</summary>
        public Color BarColor
        {
            get => barColor;
            set { barColor = value; Invalidate(); }
        }

        /// <summary>Заменяет данные копией набора. Значения должны быть конечными и неотрицательными.</summary>
        public void SetData(IEnumerable<KeyValuePair<string, double>> data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            var copy = data.ToArray();
            if (copy.Any(p => p.Value < 0 || double.IsNaN(p.Value) || double.IsInfinity(p.Value)))
                throw new ArgumentException("Ожидаются конечные неотрицательные значения.", nameof(data));
            Items = Array.AsReadOnly(copy);
            AutoScrollMinSize = new Size(Items.Count * Slot, 0);
            Invalidate();
        }

        /// <summary>Перерисовывает подписи и столбцы при прокрутке.</summary>
        protected override void OnScroll(ScrollEventArgs e)
        {
            base.OnScroll(e);
            Invalidate();
        }

        /// <summary>Располагает категории на единой шкале с нулевым основанием.</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            if (Items.Count == 0)
            {
                TextRenderer.DrawText(g, "Пока нет данных", Font, ClientRectangle, Color.SlateGray, flags);
                return;
            }
            int labelHeight = Font.Height + 9;
            int baseline = ClientSize.Height - labelHeight - 8;
            int height = baseline - labelHeight - 12;
            if (height <= 0) return;
            int cell = Math.Max(Slot, ClientSize.Width / Items.Count);
            int width = Math.Min(90, cell * 3 / 5);
            double max = Items.Max(pair => pair.Value);
            g.DrawLine(Pens.LightGray, 0, baseline, ClientSize.Width, baseline);
            using (var fill = new SolidBrush(BarColor))
            {
                for (int i = 0; i < Items.Count; i++)
                {
                    int x = AutoScrollPosition.X + i * cell;
                    if (x + cell < 0 || x >= ClientSize.Width) continue;
                    var item = Items[i];
                    int h = max == 0 ? 0 : (int)Math.Round(item.Value / max * height);
                    g.FillRectangle(fill, x + (cell - width) / 2, baseline - h, width, h);
                    var valueBox = new Rectangle(x, baseline - h - labelHeight, cell, labelHeight);
                    var nameBox = new Rectangle(x, baseline + 2, cell, labelHeight);
                    TextRenderer.DrawText(g, item.Value.ToString("0.##"), Font, valueBox, ForeColor, flags);
                    TextRenderer.DrawText(g, item.Key ?? "", Font, nameBox, ForeColor, flags);
                }
            }
        }
    }
}
