using System;
using System.Windows;
using System.Windows.Media;

namespace Stagehand
{
    sealed class Visualizer : FrameworkElement
    {
        public const int Bands = 32;
        const int Columns = Bands * 2;
        readonly DrawingGroup drawing = new DrawingGroup();
        readonly double[] fast = new double[Columns], slow = new double[Columns], soft = new double[Columns], softSlow = new double[Columns], scratch = new double[Columns];
        const int Points = Columns / 2;
        readonly Point[] upper = new Point[Points], lower = new Point[Points];
        Color tint;
        double paintedHeight;
        Brush rising, centred, back, core;
        Pen edge;

        public Visualizer()
        {
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext dc) => dc.DrawDrawing(drawing);

        public void Clear()
        {
            using (drawing.Open()) { }
            Array.Clear(fast, 0, Columns);
            Array.Clear(slow, 0, Columns);
        }

        public void Draw(double[] levels, string style, Color accent, double width, double height, double dt)
        {
            if (accent != tint || height != paintedHeight) Paint(accent, height);
            for (var column = 0; column < Columns; column++)
            {
                fast[column] = levels[column < Bands ? Bands - 1 - column : column - Bands];
                slow[column] += (fast[column] - slow[column]) * (1 - Math.Exp(-dt * 2.5));
            }
            Smooth(fast, soft);
            Smooth(slow, softSlow);
            var slot = width / Columns;
            using (var dc = drawing.Open())
            {
                if (style == "Mirror") Mirror(dc, slot, height);
                else if (style == "Wave") Wave(dc, width, height);
                else if (style == "Ribbon") Ribbon(dc, width, height);
                else Bars(dc, slot, height);
            }
        }

        void Paint(Color accent, double height)
        {
            tint = accent;
            paintedHeight = height;
            var lit = Mix(accent, Colors.White, 0.35);
            rising = Gradient(height, Stop(accent, 0xB0, 1), Stop(accent, 0x38, 0.55), Stop(accent, 0x00, 0.12));
            centred = Gradient(height, Stop(accent, 0x00, 0.1), Stop(accent, 0x90, 0.5), Stop(accent, 0x00, 0.9));
            back = Gradient(height, Stop(accent, 0x70, 1), Stop(accent, 0x00, 0.3));
            core = Brush(lit, 0xB0);
            edge = new Pen(Brush(lit, 0xD0), 2.5) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            edge.Freeze();
        }

        void Bars(DrawingContext dc, double slot, double height)
        {
            var width = slot * 0.42;
            for (var column = 0; column < Columns; column++)
            {
                var tall = width + fast[column] * height * 0.42;
                dc.DrawRoundedRectangle(rising, null, new Rect(slot * column + (slot - width) / 2, height - tall, width, tall), width / 2, width / 2);
            }
        }

        void Mirror(DrawingContext dc, double slot, double height)
        {
            var width = slot * 0.5;
            for (var column = 0; column < Columns; column++)
            {
                var tall = width + fast[column] * height * 0.78;
                dc.DrawRoundedRectangle(centred, null, new Rect(slot * column + (slot - width) / 2, (height - tall) / 2, width, tall), width / 2, width / 2);
            }
        }

        static double At(double[] values, int point) => (values[point * 2] + values[point * 2 + 1]) / 2;

        void Wave(DrawingContext dc, double width, double height)
        {
            var slot = width / Points;
            for (var point = 0; point < Points; point++)
            {
                upper[point] = new Point(slot * (point + 0.5), height - 6 - Math.Min(1, At(softSlow, point) * 1.15 + 0.04) * height * 0.5);
                lower[point] = new Point(slot * (point + 0.5), height - 4 - At(soft, point) * height * 0.44);
            }
            dc.DrawGeometry(back, null, Area(upper, width, height));
            dc.DrawGeometry(rising, edge, Area(lower, width, height));
        }

        void Ribbon(DrawingContext dc, double width, double height)
        {
            Band(dc, centred, softSlow, 3, 0.34, width, height);
            Band(dc, centred, soft, 2, 0.22, width, height);
            Band(dc, core, soft, 1, 0.03, width, height);
        }

        void Band(DrawingContext dc, Brush fill, double[] values, double least, double reach, double width, double height)
        {
            var slot = width / Points;
            var middle = height * 0.55;
            for (var point = 0; point < Points; point++)
            {
                var half = least + At(values, point) * height * reach;
                upper[point] = new Point(slot * (point + 0.5), middle - half);
                lower[point] = new Point(slot * (point + 0.5), middle + half);
            }
            dc.DrawGeometry(fill, null, Outline(upper, lower, width, middle));
        }

        void Smooth(double[] source, double[] target)
        {
            Array.Copy(source, target, Columns);
            for (var pass = 0; pass < 2; pass++)
            {
                Array.Copy(target, scratch, Columns);
                for (var column = 0; column < Columns; column++)
                    target[column] = 0.25 * scratch[Math.Max(0, column - 1)] + 0.5 * scratch[column] + 0.25 * scratch[Math.Min(Columns - 1, column + 1)];
            }
        }

        static Geometry Area(Point[] points, double width, double height)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new Point(0, height), true, true);
                context.LineTo(new Point(0, points[0].Y), false, false);
                Curve(context, points, false);
                context.LineTo(new Point(width, points[points.Length - 1].Y), true, true);
                context.LineTo(new Point(width, height), false, false);
            }
            geometry.Freeze();
            return geometry;
        }

        static Geometry Outline(Point[] top, Point[] bottom, double width, double middle)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new Point(0, middle), true, true);
                context.LineTo(top[0], true, true);
                Curve(context, top, false);
                context.LineTo(new Point(width, middle), true, true);
                context.LineTo(bottom[bottom.Length - 1], true, true);
                Curve(context, bottom, true);
            }
            geometry.Freeze();
            return geometry;
        }

        static void Curve(StreamGeometryContext context, Point[] points, bool reversed)
        {
            var count = points.Length;
            Func<int, Point> at = i => points[reversed ? count - 1 - Math.Max(0, Math.Min(count - 1, i)) : Math.Max(0, Math.Min(count - 1, i))];
            if (!reversed) context.LineTo(at(0), true, true);
            for (var i = 0; i < count - 1; i++)
            {
                Point before = at(i - 1), from = at(i), to = at(i + 1), after = at(i + 2);
                context.BezierTo(new Point(from.X + (to.X - before.X) / 6, from.Y + (to.Y - before.Y) / 6),
                    new Point(to.X - (after.X - from.X) / 6, to.Y - (after.Y - from.Y) / 6), to, true, true);
            }
        }

        static Brush Gradient(double height, params Tuple<Color, double>[] stops)
        {
            var brush = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, height), EndPoint = new Point(0, 0) };
            foreach (var stop in stops) brush.GradientStops.Add(new GradientStop(stop.Item1, 1 - stop.Item2));
            brush.Freeze();
            return brush;
        }

        static Tuple<Color, double> Stop(Color color, byte alpha, double at) => Tuple.Create(Color.FromArgb(alpha, color.R, color.G, color.B), at);

        static Brush Brush(Color color, byte alpha) => Graphite.Brush(color, alpha);

        static Color Mix(Color from, Color to, double amount) => Color.FromRgb(
            (byte)(from.R + (to.R - from.R) * amount), (byte)(from.G + (to.G - from.G) * amount), (byte)(from.B + (to.B - from.B) * amount));
    }
}
