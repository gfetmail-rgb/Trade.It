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
        private readonly Dictionary<string, Color> customSeriesColors = new(StringComparer.OrdinalIgnoreCase);
        private TradingChartType chartType = TradingChartType.Candlestick;
        private DateTime fullStart, fullEnd, viewStart, viewEnd;
        private bool panning;
        private Point panStartPoint;
        private DateTime panStartDate, panEndDate;
        private Point crosshairPoint = Point.Empty;
        private RectangleF plotBounds;
        private float plotDataWidth;
        private enum ComparisonDrawingTool { None, TrendLine, VerticalLine, HorizontalLine, TrendLineArrow, QuestionMark, Text }
        private sealed class ComparisonDrawing { public ComparisonDrawingTool Tool { get; init; } public DateTime Date1 { get; init; } public DateTime Date2 { get; init; } public float Y1 { get; init; } public float Y2 { get; init; } public string? Text { get; init; } }
        private readonly List<ComparisonDrawing> drawings = new();
        private readonly Dictionary<ComparisonDrawingTool, RectangleF> drawingToolHitAreas = new();
        private ComparisonDrawingTool activeDrawingTool;
        private (DateTime Date, float Y)? drawingFirstPoint;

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
                .Select(x => new ComparisonChartSeries(
                    x.Symbol,
                    x.Points.OrderBy(p => p.Date).ToList(),
                    customSeriesColors.TryGetValue(x.Symbol, out var savedColor) ? savedColor : x.Color)));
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
            DrawComparisonDrawingToolbar(g);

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

            using (var dp = new Pen(Color.CornflowerBlue, 1.0f))
            using (var df = new Font(Font.FontFamily, 11, FontStyle.Bold))
            using (var db = new SolidBrush(Color.CornflowerBlue))
            {
                foreach (var d in drawings)
                {
                    var x1 = X(d.Date1); var y1 = plot.Top + d.Y1 * plotDataHeight;
                    var x2 = X(d.Date2); var y2 = plot.Top + d.Y2 * plotDataHeight;
                    switch (d.Tool)
                    {
                        case ComparisonDrawingTool.TrendLine: g.DrawLine(dp, x1, y1, x2, y2); break;
                        case ComparisonDrawingTool.VerticalLine: g.DrawLine(dp, x1, plot.Top, x1, plot.Bottom); break;
                        case ComparisonDrawingTool.HorizontalLine: g.DrawLine(dp, plot.Left, y1, plot.Left + plotDataWidth, y1); break;
                        case ComparisonDrawingTool.TrendLineArrow:
                        {
                            var dx = x2 - x1;
                            var dy = y2 - y1;
                            var length = MathF.Sqrt(dx * dx + dy * dy);
                            if (length < 1f)
                            {
                                g.FillEllipse(db, x2 - 2f, y2 - 2f, 4f, 4f);
                                break;
                            }

                            var ux = dx / length;
                            var uy = dy / length;
                            const float arrowLength = 11f;
                            const float arrowHalfWidth = 5f;
                            var baseX = x2 - ux * arrowLength;
                            var baseY = y2 - uy * arrowLength;
                            var perpX = -uy * arrowHalfWidth;
                            var perpY = ux * arrowHalfWidth;
                            var left = new PointF(baseX + perpX, baseY + perpY);
                            var right = new PointF(baseX - perpX, baseY - perpY);

                            g.DrawLine(dp, x1, y1, baseX, baseY);
                            var arrowPoints = new[] { new PointF(x2, y2), left, right };
                            g.FillPolygon(db, arrowPoints);
                            g.DrawPolygon(dp, arrowPoints);
                            break;
                        }
                        case ComparisonDrawingTool.QuestionMark: g.DrawString("؟", df, db, x1 - 5, y1 - 13); break;
                        case ComparisonDrawingTool.Text: if (!string.IsNullOrEmpty(d.Text)) g.DrawString(d.Text, Font, db, x1, y1); break;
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

        private void DrawComparisonDrawingToolbar(Graphics g)
        {
            drawingToolHitAreas.Clear();
            var tools = new (ComparisonDrawingTool Tool, string Glyph)[] { (ComparisonDrawingTool.TrendLine, "／"), (ComparisonDrawingTool.VerticalLine, "│"), (ComparisonDrawingTool.HorizontalLine, "―"), (ComparisonDrawingTool.TrendLineArrow, "➚"), (ComparisonDrawingTool.QuestionMark, "؟"), (ComparisonDrawingTool.Text, "T") };
            using var font = new Font(Font.FontFamily, 10, FontStyle.Bold); using var border = new Pen(Color.Gray);
            using var active = new SolidBrush(Color.FromArgb(205, 225, 250)); using var normal = new SolidBrush(Color.FromArgb(245, 245, 245)); using var brush = new SolidBrush(ForeColor);
            for (var i = 0; i < tools.Length; i++) { var r = new RectangleF(Width - 10 - 25 - i * 28, 5, 25, 25); drawingToolHitAreas[tools[i].Tool] = r; g.FillRectangle(activeDrawingTool == tools[i].Tool ? active : normal, r); g.DrawRectangle(border, r.X, r.Y, r.Width, r.Height); var z = g.MeasureString(tools[i].Glyph, font); g.DrawString(tools[i].Glyph, font, brush, r.X + (r.Width-z.Width)/2, r.Y + (r.Height-z.Height)/2); }
        }
        private void AddComparisonDrawingPoint(Point p)
        {
            var ticks = viewStart.Ticks + (long)(Math.Clamp((p.X - plotBounds.Left) / Math.Max(1f, plotDataWidth), 0f, 1f) * (viewEnd.Ticks - viewStart.Ticks));
            var date = new DateTime(Math.Clamp(ticks, fullStart.Ticks, fullEnd.Ticks));
            var topRatio = 1f - (float)(Math.Clamp(TradingChartControl.ChartTopEmptyPercent, 0.0, 50.0) / 100.0);
            var y = Math.Clamp((p.Y - plotBounds.Top) / Math.Max(1f, plotBounds.Height * topRatio), 0f, 1f);
            if (activeDrawingTool == ComparisonDrawingTool.VerticalLine || activeDrawingTool == ComparisonDrawingTool.HorizontalLine || activeDrawingTool == ComparisonDrawingTool.QuestionMark || activeDrawingTool == ComparisonDrawingTool.Text)
            {
                string? value = null;
                if (activeDrawingTool == ComparisonDrawingTool.Text) { value = PromptComparisonText(); if (string.IsNullOrWhiteSpace(value)) return; }
                drawings.Add(new ComparisonDrawing { Tool = activeDrawingTool, Date1 = date, Date2 = date, Y1 = y, Y2 = y, Text = value }); activeDrawingTool = ComparisonDrawingTool.None; drawingFirstPoint = null; Invalidate(); return;
            }
            if (!drawingFirstPoint.HasValue) { drawingFirstPoint = (date, y); Invalidate(); return; }
            var first = drawingFirstPoint.Value; drawings.Add(new ComparisonDrawing { Tool = activeDrawingTool, Date1 = first.Date, Date2 = date, Y1 = first.Y, Y2 = y }); drawingFirstPoint = null; activeDrawingTool = ComparisonDrawingTool.None; Invalidate();
        }
        private string? PromptComparisonText()
        {
            using var dialog = new Form { Text = "افزودن متن به نمودار مقایسه", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Width = 340, Height = 145, RightToLeft = RightToLeft.Yes, RightToLeftLayout = true };
            var input = new TextBox { Left = 12, Top = 12, Width = 300 }; var ok = new Button { Text = "تأیید", DialogResult = DialogResult.OK, Left = 155, Top = 48, Width = 75 }; var cancel = new Button { Text = "انصراف", DialogResult = DialogResult.Cancel, Left = 237, Top = 48, Width = 75 };
            dialog.Controls.AddRange(new Control[] { input, ok, cancel }); dialog.AcceptButton = ok; dialog.CancelButton = cancel;
            return dialog.ShowDialog(FindForm()) == DialogResult.OK ? input.Text.Trim() : null;
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                var clickedLegend = legendHitAreas.FirstOrDefault(x => x.Value.Contains(e.Location));
                if (!string.IsNullOrEmpty(clickedLegend.Key))
                {
                    var seriesIndex = series.FindIndex(x =>
                        string.Equals(x.Symbol, clickedLegend.Key, StringComparison.OrdinalIgnoreCase));
                    if (seriesIndex >= 0)
                    {
                        var current = series[seriesIndex];
                        using var colorDialog = new ColorDialog
                        {
                            Color = current.Color,
                            FullOpen = true,
                            AnyColor = true
                        };

                        if (colorDialog.ShowDialog(FindForm()) == DialogResult.OK)
                        {
                            series[seriesIndex] = current with { Color = colorDialog.Color };
                            customSeriesColors[current.Symbol] = colorDialog.Color;
                            Invalidate();
                        }
                    }
                    return;
                }
            }

            if (e.Button == MouseButtons.Left)
            {
                var hit = drawingToolHitAreas.FirstOrDefault(x => x.Value.Contains(e.Location));
                if (hit.Value != RectangleF.Empty) { activeDrawingTool = activeDrawingTool == hit.Key ? ComparisonDrawingTool.None : hit.Key; drawingFirstPoint = null; Invalidate(); return; }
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
                    if (activeDrawingTool != ComparisonDrawingTool.None && e.X <= plotBounds.Left + plotDataWidth) { AddComparisonDrawingPoint(e.Location); return; }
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
