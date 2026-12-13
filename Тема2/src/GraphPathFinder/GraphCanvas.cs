using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using GraphPathFinder.Core;

namespace GraphPathFinder
{
    internal sealed class GraphCanvas : Panel
    {
        private const float NodeRadius = 16;
        private GraphModel graph;
        private IReadOnlyList<int> route = Array.Empty<int>();
        private readonly ToolTip vertexTip = new ToolTip();
        private RectangleF[] vertexBounds = Array.Empty<RectangleF>();
        private int hoveredVertex = -1;

        internal GraphCanvas()
        {
            BackColor = Palette.Background;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        internal void Display(GraphModel currentGraph, IReadOnlyList<int> currentRoute)
        {
            graph = currentGraph;
            route = currentRoute;
            hoveredVertex = -1;
            vertexBounds = Array.Empty<RectangleF>();
            vertexTip.SetToolTip(this, null);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (graph == null || Width < 2 * NodeRadius || Height < 2 * NodeRadius)
                return;

            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var center = new PointF(Width / 2f, Height / 2f);
            var positions = new PointF[graph.VertexCount];
            vertexBounds = new RectangleF[graph.VertexCount];
            bool useOuterLabels = false;
            foreach (string name in graph.Names)
                useOuterLabels |= graphics.MeasureString(name, Font).Width > 2 * NodeRadius - 3;

            float radiusX = Math.Max(0, center.X - (useOuterLabels ? 104 : 32));
            float radiusY = Math.Max(0, center.Y - (useOuterLabels ? 54 : 32));
            for (int vertex = 0; vertex < positions.Length; vertex++)
            {
                double angle = -Math.PI / 2 + vertex * 2 * Math.PI / positions.Length;
                var position = positions.Length == 1
                    ? center
                    : new PointF(center.X + radiusX * (float)Math.Cos(angle), center.Y + radiusY * (float)Math.Sin(angle));
                positions[vertex] = position;
                vertexBounds[vertex] = new RectangleF(position.X - NodeRadius, position.Y - NodeRadius, 2 * NodeRadius, 2 * NodeRadius);
            }

            var routeEdges = new HashSet<(int, int)>();
            var routeVertices = new HashSet<int>(route);
            for (int index = 1; index < route.Count; index++)
            {
                int first = Math.Min(route[index - 1], route[index]);
                int second = Math.Max(route[index - 1], route[index]);
                routeEdges.Add((first, second));
            }

            using (var edgePen = new Pen(Color.FromArgb(145, 165, 181), 1.25f))
            using (var routePen = new Pen(Palette.Route, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var routeOutline = new Pen(Palette.Route, 1.75f))
            using (var nodeOutline = new Pen(Palette.Accent, 1.75f))
            using (var nodeFill = new SolidBrush(Palette.Surface))
            using (var labelBackground = new SolidBrush(BackColor))
            using (var ink = new SolidBrush(Palette.Ink))
            using (var redInk = new SolidBrush(Palette.Route))
            using (var weightFont = new Font(Font.FontFamily, 8.5f))
            {
                var labels = new List<(int First, int Second, string Text)>();
                for (int first = 0; first < positions.Length; first++)
                {
                    for (int second = first + 1; second < positions.Length; second++)
                    {
                        double? weight = graph.GetWeight(first, second);
                        if (!weight.HasValue)
                            continue;

                        if (!routeEdges.Contains((first, second)))
                            graphics.DrawLine(edgePen, positions[first], positions[second]);
                        labels.Add((first, second, weight.Value.ToString("G")));
                    }
                }
                foreach (var edge in routeEdges)
                    graphics.DrawLine(routePen, positions[edge.Item1], positions[edge.Item2]);

                var occupied = new List<RectangleF>(vertexBounds);
                foreach (var edge in labels)
                {
                    var size = graphics.MeasureString(edge.Text, weightFont);
                    var bounds = FindLabelPosition(positions[edge.First], positions[edge.Second], size, occupied);
                    occupied.Add(bounds);
                    graphics.FillRectangle(labelBackground, bounds);
                    graphics.DrawString(edge.Text, weightFont, routeEdges.Contains((edge.First, edge.Second)) ? redInk : ink, bounds.Location);
                }

                for (int vertex = 0; vertex < positions.Length; vertex++)
                {
                    bool inRoute = routeVertices.Contains(vertex);
                    graphics.FillEllipse(nodeFill, vertexBounds[vertex]);
                    graphics.DrawEllipse(inRoute ? routeOutline : nodeOutline, vertexBounds[vertex]);

                    string name = graph.Names[vertex];
                    var nameBounds = Rectangle.Round(vertexBounds[vertex]);
                    if (graphics.MeasureString(name, Font).Width > 2 * NodeRadius - 3)
                        nameBounds = OuterLabelBounds(positions[vertex], center);

                    TextRenderer.DrawText(graphics, name, Font, nameBounds, inRoute ? Palette.Route : Palette.Ink,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = Array.FindIndex(vertexBounds, bounds => bounds.Contains(e.Location));
            if (hit != hoveredVertex)
            {
                hoveredVertex = hit;
                vertexTip.SetToolTip(this, hit < 0 ? null : graph.Names[hit]);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                vertexTip.Dispose();
            base.Dispose(disposing);
        }

        private Rectangle OuterLabelBounds(PointF position, PointF center)
        {
            const int labelWidth = 100;
            int labelHeight = Font.Height + 4;
            float dx = position.X - center.X;
            float dy = position.Y - center.Y;
            float x = position.X - labelWidth / 2f;
            float y = position.Y - labelHeight / 2f;
            if (Math.Abs(dx) > Math.Abs(dy))
                x = dx > 0 ? position.X + NodeRadius : position.X - NodeRadius - labelWidth;
            else
                y = dy < 0 ? position.Y - NodeRadius - labelHeight : position.Y + NodeRadius;

            return new Rectangle(
                (int)Math.Max(0, Math.Min(Width - labelWidth, x)),
                (int)Math.Max(0, Math.Min(Height - labelHeight, y)),
                labelWidth, labelHeight);
        }

        private static RectangleF FindLabelPosition(PointF start, PointF end, SizeF size, List<RectangleF> occupied)
        {
            var fractions = new[] { 0.5f, 0.38f, 0.62f, 0.28f, 0.72f };
            foreach (float fraction in fractions)
            {
                var bounds = CenteredLabel(start, end, size, fraction);
                if (!occupied.Exists(previous => previous.IntersectsWith(bounds)))
                    return bounds;
            }

            return CenteredLabel(start, end, size, 0.5f);
        }

        private static RectangleF CenteredLabel(PointF start, PointF end, SizeF size, float fraction) =>
            new RectangleF(start.X + (end.X - start.X) * fraction - size.Width / 2,
                start.Y + (end.Y - start.Y) * fraction - size.Height / 2, size.Width, size.Height);
    }
}
