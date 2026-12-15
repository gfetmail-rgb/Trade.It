using System.Drawing;
using System.Drawing.Drawing2D;

namespace Trade.It
{
    internal sealed record ComparisonChartSeries(string Symbol, IReadOnlyList<TradingChartPoint> Points, Color Color);

    internal sealed class ComparisonChartControl : Control
    {
        private readonly List<ComparisonChartSeries> series = new();
        private readonly HashSet<string> hiddenSymbols = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, RectangleF> legendHitAreas = new(StringComparer.OrdinalIgnoreCase);
        private TradingChartType chartType = TradingChartType.Candlestick;
        private DateTime fullStart, fullEnd, viewStart, viewEnd;
        private bool panning;
        private Point panStartPoint;
        private DateTime panStartDate, panEndDate;
        private Point crosshairPoint = Point.Empty;
        private RectangleF plotBounds;
        private float plotDataWidth;

        public ComparisonChartControl()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            MinimumSize = new Size(250, 180);
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
        }

        public void SetSeries(IEnumerable<ComparisonChartSeries> values)
        {
            series.Clear();
            hiddenSymbols.Clear();
            legendHitAreas.Clear();
            series.AddRange(values.Where(x => x.Points.Count > 0)
                .Select(x => new ComparisonChartSeries(x.Symbol, x.Points.OrderBy(p => p.Date).ToList(), x.Color)));
            if (series.Count == 0)
                fullStart = fullEnd = viewStart = viewEnd = DateTime.Today;
            else
            {
                fullStart = series.Min(x => x.Points[0].Date);
                fullEnd = series.Max(x => x.Points[^1].Date);
                if (fullEnd <= fullStart) { fullStart = fullStart.AddHours(-12); fullEnd = fullEnd.AddHours(12); }
                viewStart = fullStart;
                viewEnd = fullEnd;
            }
            crosshairPoint = Point.Empty;
            Invalidate();
        }

        public TradingChartType ChartType => chartType;
        public void SetChartType(TradingChartType value) { chartType = value; Invalidate(); }
        public void ResetView() { viewStart = fullStart; viewEnd = fullEnd; Invalidate(); }

        public void Zoom(double factor)
        {
            if (factor <= 0 || viewEnd <= viewStart) return;
            var center = viewStart.Ticks + (viewEnd.Ticks - viewStart.Ticks) / 2;
            var minSpan = Math.Max(1L, Math.Min(TimeSpan.TicksPerMinute, fullEnd.Ticks - fullStart.Ticks));
            var maxSpan = Math.Max(minSpan, fullEnd.Ticks - fullStart.Ticks);
            var span = Math.Clamp((long)((viewEnd.Ticks - viewStart.Ticks) * factor), minSpan, maxSpan);
            var start = Math.Max(fullStart.Ticks, center - span / 2);
            var end = Math.Min(fullEnd.Ticks, start + span);
            start = Math.Max(fullStart.Ticks, end - span);
            viewStart = new DateTime(start);
            viewEnd = new DateTime(Math.Max(start + 1, end));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            using var titleFont = new Font(Font.FontFamily, 10, FontStyle.Bold);
            using var axisFont = new Font(Font.FontFamily, 8);
            using var axisPen = new Pen(Color.FromArgb(175, 175, 175));
            using var muted = new SolidBrush(Color.DimGray);
            using var textBrush = new SolidBrush(ForeColor);

            TextRenderer.DrawText(g, "مقایسه نسبی نمادها | مبنا: آخرین کندل معتبر تا امروز = ۱۰۰",
                titleFont, new Point(12, 8), ForeColor, TextFormatFlags.RightToLeft | TextFormatFlags.NoPadding);

            legendHitAreas.Clear();
            float legendX = 12, legendY = 34;
            foreach (var item in series)
            {
                var isHidden = hiddenSymbols.Contains(item.Symbol);
                using var swatch = new SolidBrush(isHidden ? Color.FromArgb(55, item.Color) : item.Color);
                using var legendText = new SolidBrush(isHidden ? Color.Gray : ForeColor);
                g.FillRectangle(swatch, legendX, legendY + 4, 10, 10);
                if (isHidden)
                {
                    using var outline = new Pen(Color.Gray);
                    g.DrawRectangle(outline, legendX, legendY + 4, 10, 10);
                }

                var textSize = g.MeasureString(item.Symbol, axisFont);
                g.DrawString(item.Symbol, axisFont, legendText, legendX + 15, legendY);
                if (isHidden)
                {
                    using var strikePen = new Pen(Color.Gray);
                    g.DrawLine(strikePen, legendX + 15, legendY + textSize.Height / 2,
                        legendX + 15 + textSize.Width, legendY + textSize.Height / 2);
                }

                legendHitAreas[item.Symbol] = new RectangleF(legendX - 3, legendY - 2,
                    21 + textSize.Width, Math.Max(16, textSize.Height + 4));
                legendX += 25 + textSize.Width;
                if (legendX > Width - 100) { legendX = 12; legendY += 18; }
            }

            var top = Math.Max(60, legendY + 22);
            var plot = new RectangleF(72, top, Math.Max(20, Width - 112), Math.Max(20, Height - top - 48));
            plotBounds = plot;
            if (series.Count == 0) return;

            var visible = series.Where(x => !hiddenSymbols.Contains(x.Symbol)).Select(x => new
            {
                Series = x,
                Points = x.Points.Where(p => p.Date >= viewStart && p.Date <= viewEnd).ToList()
            }).Where(x => x.Points.Count > 0).ToList();
            if (visible.Count == 0)
            {
                var message = series.All(x => hiddenSymbols.Contains(x.Symbol))
                    ? "تمام نمودارها مخفی هستند؛ برای نمایش، روی نام نماد در بالای نمودار کلیک کنید."
                    : "در بازه فعلی داده‌ای وجود ندارد؛ نمای نمودار را بازنشانی کنید.";
                TextRenderer.DrawText(g, message, Font, ClientRectangle, ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            var low = visible.SelectMany(x => x.Points).Min(p => p.Low);
            var high = visible.SelectMany(x => x.Points).Max(p => p.High);
            if (!double.IsFinite(low) || !double.IsFinite(high)) return;
            if (high <= low) { high += 1; low -= 1; }

            // Match the normal chart's user-configured empty margins.
            // Keep the full plot rectangle as the clipping boundary, but map
            // market data only into the portion left after the right/top margins.
            var rightMargin = (float)(Math.Clamp(TradingChartControl.ChartRightEmptyPercent, 0.0, 90.0) / 100.0);
            var topMargin = (float)(Math.Clamp(TradingChartControl.ChartTopEmptyPercent, 0.0, 50.0) / 100.0);
            plotDataWidth = Math.Max(1f, plot.Width * (1f - rightMargin));
            var plotDataHeight = Math.Max(1f, plot.Height * (1f - topMargin));
            float X(DateTime d) => plot.Left + (float)((d.Ticks - viewStart.Ticks) / (double)Math.Max(1, viewEnd.Ticks - viewStart.Ticks) * plotDataWidth);
            float Y(double v) => plot.Bottom - (float)((v - low) / (high - low) * plotDataHeight);

            for (var i = 0; i <= 5; i++)
            {
                var value = high - (high - low) * i / 5;
                var y = Y(value);
                g.DrawString(value.ToString("0.##"), axisFont, muted, 8, y - 8);
                var x = plot.Left + plotDataWidth * i / 5f;
                var ticks = viewStart.Ticks + (long)((viewEnd.Ticks - viewStart.Ticks) * (i / 5d));
                var date = new DateTime(Math.Clamp(ticks, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks));
                var label = date.TimeOfDay == TimeSpan.Zero ? date.ToString("yyyy-MM-dd") : date.ToString("MM-dd HH:mm");
                var w = g.MeasureString(label, axisFont).Width;
                g.DrawString(label, axisFont, muted, x - w / 2, plot.Bottom + 7);
            }
            g.DrawRectangle(axisPen, plot.X, plot.Y, plot.Width, plot.Height);

            var distinctDates = Math.Max(1, visible.SelectMany(x => x.Points).Select(p => p.Date).Distinct().Count());
            var candleWidth = Math.Max(1f, Math.Min(8f, plotDataWidth / Math.Max(30f, distinctDates) * .72f / Math.Max(1, visible.Count)));
            var graphicsState = g.Save();
            g.SetClip(plot, CombineMode.Intersect);
            for (var visibleIndex = 0; visibleIndex < visible.Count; visibleIndex++)
            {
                var entry = visible[visibleIndex];
                using var pen = new Pen(entry.Series.Color, 1.25f);
                using var fill = new SolidBrush(Color.FromArgb(115, entry.Series.Color));
                if (chartType == TradingChartType.Line)
                {
                    PointF? previous = null;
                    foreach (var p in entry.Points)
                    {
                        var current = new PointF(X(p.Date), Y(p.Close));
                        if (previous.HasValue) g.DrawLine(pen, previous.Value, current);
                        previous = current;
                    }
                }
                else
                {
                    var offset = (visibleIndex - (visible.Count - 1) / 2f) * candleWidth;
                    foreach (var p in entry.Points)
                    {
                        var x = X(p.Date) + offset;
                        var hi = Y(p.High); var lo = Y(p.Low);
                        var op = Y(p.Open); var cl = Y(p.Close);
                        g.DrawLine(pen, x, hi, x, lo);
                        if (chartType == TradingChartType.Bar)
                        {
                            g.DrawLine(pen, x - 4, op, x, op);
                            g.DrawLine(pen, x, cl, x + 4, cl);
                        }
                        else
                        {
                            var body = new RectangleF(x - candleWidth / 2, Math.Min(op, cl), candleWidth, Math.Max(1, Math.Abs(cl - op)));
                            g.FillRectangle(fill, body);
                            g.DrawRectangle(pen, body.X, body.Y, body.Width, body.Height);
                        }
                    }
                }
            }

            g.Restore(graphicsState);

            if (crosshairPoint != Point.Empty && plot.Contains(crosshairPoint))
            {
                using var crossPen = new Pen(Color.FromArgb(130, 80, 80, 80)) { DashStyle = DashStyle.Dash };
                g.DrawLine(crossPen, crosshairPoint.X, plot.Top, crosshairPoint.X, plot.Bottom);
                var timeRatio = Math.Clamp((crosshairPoint.X - plot.Left) / Math.Max(1f, plotDataWidth), 0f, 1f);
                var t = viewStart.Ticks + (long)(timeRatio * (viewEnd.Ticks - viewStart.Ticks));
                var label = new DateTime(Math.Clamp(t, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks)).ToString("yyyy-MM-dd HH:mm");
                var size = g.MeasureString(label, axisFont);
                var x = Math.Clamp(crosshairPoint.X - size.Width / 2, plot.Left, plot.Right - size.Width);
                g.FillRectangle(Brushes.WhiteSmoke, x, plot.Bottom + 24, size.Width + 4, size.Height + 2);
                g.DrawString(label, axisFont, textBrush, x + 2, plot.Bottom + 24);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                var clickedLegend = legendHitAreas.FirstOrDefault(x => x.Value.Contains(e.Location));
                if (!string.IsNullOrEmpty(clickedLegend.Key))
                {
                    if (!hiddenSymbols.Add(clickedLegend.Key))
                        hiddenSymbols.Remove(clickedLegend.Key);
                    Invalidate();
                    return;
                }

                if (plotBounds.Contains(e.Location))
                {
                    Focus(); panning = true; panStartPoint = e.Location;
                    panStartDate = viewStart; panEndDate = viewEnd; Capture = true;
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (panning)
            {
                var span = panEndDate.Ticks - panStartDate.Ticks;
                var delta = (long)(panStartPoint.X - e.X) * span / Math.Max(1, (long)plotDataWidth);
                var start = panStartDate.Ticks + delta;
                var end = panEndDate.Ticks + delta;
                if (start < fullStart.Ticks) { end += fullStart.Ticks - start; start = fullStart.Ticks; }
                if (end > fullEnd.Ticks) { start -= end - fullEnd.Ticks; end = fullEnd.Ticks; }
                start = Math.Max(fullStart.Ticks, start);
                viewStart = new DateTime(start);
                viewEnd = new DateTime(Math.Max(start + 1, end));
            }
            else crosshairPoint = plotBounds.Contains(e.Location) ? e.Location : Point.Empty;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) { panning = false; Capture = false; }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!panning) { crosshairPoint = Point.Empty; Invalidate(); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (viewEnd <= viewStart) return;
            // مانند نمودارهای عادی، لبه راست محدوده داده‌ها ثابت می‌ماند
            // و زوم فقط از سمت چپ باز یا بسته می‌شود؛ محل نشانگر ماوس لنگر زوم نیست.
            var anchor = viewEnd.Ticks;
            var span = Math.Max(1L, (long)((viewEnd.Ticks - viewStart.Ticks) * (e.Delta > 0 ? .8 : 1.25)));
            span = Math.Min(span, Math.Max(1L, fullEnd.Ticks - fullStart.Ticks));
            var start = anchor - span;
            var end = anchor;
            if (start < fullStart.Ticks) { end += fullStart.Ticks - start; start = fullStart.Ticks; }
            if (end > fullEnd.Ticks) { start -= end - fullEnd.Ticks; end = fullEnd.Ticks; }
            viewStart = new DateTime(Math.Max(fullStart.Ticks, start));
            viewEnd = new DateTime(Math.Max(viewStart.Ticks + 1, end));
            Invalidate();
        }
    }
}
