using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Trade.It
{
    public partial class MainForm
    {
        private readonly System.Windows.Forms.Timer analysisSavedFeedbackTimer = new() { Interval = 500 };
        private readonly Dictionary<string, TradingChartControl> chartControls = new(StringComparer.OrdinalIgnoreCase);
        private bool chartRuntimeInitialized;
        private string? activeChartSymbol;
        private bool testMode;
        private bool multiTimeframeTestMode;
        private bool syncingMultiTimeframeTest;
        private DateTime? multiTimeframeTestReferenceTime;

        // آخرین تنظیمات عمومی پنل حجم؛ برای چارت‌های جدید استفاده می‌شود.
        private bool lastVolumePanelVisible = true;
        private double lastVolumePanelRatio = 0.11;
        private string? lastChartDataLoadError;
        private TabPage? comparisonTabPage;
        private ComparisonChartControl? comparisonChart;
        private string? comparisonPortfolioName;

        private bool chartDrawingToolsInitialized;
        private readonly System.Windows.Forms.Timer drawingStateTimer = new();

        private void InitializeChartRuntime()
        {
            if (chartRuntimeInitialized) return;
            chartRuntimeInitialized = true;
            chartTypeComboBox.SelectedIndexChanged += ChartTypeComboBox_SelectedIndexChanged;
            chartTabControl.SelectedIndexChanged += ChartTabControl_SelectedIndexChangedForChartType;
            stocksDataGridView.CellClick += StocksDataGridView_CellClickForChart;
            compareButton.Click += CompareButton_Click;
            resetChartButton.Click += (_, _) =>
            {
                if (GetActiveComparisonChart() is { } comparison) comparison.ResetView();
                else GetActiveChart()?.ResetView();
            };
            zoomInButton.Click += (_, _) =>
            {
                if (GetActiveComparisonChart() is { } comparison) comparison.Zoom(0.75);
                else GetActiveChart()?.ZoomX(0.75);
            };
            zoomOutButton.Click += (_, _) =>
            {
                if (GetActiveComparisonChart() is { } comparison) comparison.Zoom(1.35);
                else GetActiveChart()?.ZoomX(1.35);
            };
            gridButton.Click += GridButton_Click;
            crossButton.Click += CrossButton_Click;
            indicatorPanelButton.Click += IndicatorPanelButton_Click;
            hideLowerPanelsButton.Click += HideLowerPanelsButton_Click;
            chartToolsToolTip.SetToolTip(hideLowerPanelsButton, "مخفی/نمایش پنل‌های اندیکاتور زیر نمودار");
            testModeButton.Click += TestModeButton_Click;
            testStepBackButton.Click += TestStepBackButton_Click;
            testStepForwardButton.Click += TestStepForwardButton_Click;
            hideChartButton.Click += HideChartButton_Click;
            exitMultiTimeframeMenuItem.Click += ExitMultiTimeframeMenuItem_Click;
            printChartButton.Click += PrintChartButton_Click;
            snapshotChartButton.Click += SnapshotChartButton_Click;
            saveAnalysisButton.Click += SaveAnalysisButton_Click;
            analysisSavedFeedbackTimer.Tick += (_, _) =>
            {
                analysisSavedFeedbackTimer.Stop();
                saveAnalysisButton.Text = string.Empty;
                ChartToolbarIcons.SetSaveFeedback(saveAnalysisButton, false);
                saveAnalysisButton.UseVisualStyleBackColor = true;
                saveAnalysisButton.ForeColor = SystemColors.ControlText;
            };

            if (chartTypeComboBox.SelectedIndex < 0) chartTypeComboBox.SelectedIndex = 0;
            SetToggleButtonState(gridButton, false);
            SetToggleButtonState(crossButton, true);
            SetIndicatorPanelButtonState(GetActiveChart());
            SetToggleButtonState(hideChartButton, false);
            ApplyChartDisplayMode();
        }

        private void MultiTimeframeAnalysisMenuItem_DropDownOpening(object? sender, EventArgs e)
        {
            var items = new[]
            {
                analysisM1MenuItem,
                analysisM5MenuItem,
                analysisM15MenuItem,
                analysisM30MenuItem,
                analysis1HMenuItem,
                analysis4HMenuItem,
                analysisDMenuItem,
                analysisWMenuItem,
                analysisMMenuItem,
                analysisYMenuItem
            };

            foreach (var item in items)
                item.Enabled = false;

            var activeChart = GetActiveChart();
            exitMultiTimeframeMenuItem.Enabled = activeChart != null &&
                !string.IsNullOrWhiteSpace(activeChart.ChartTimeFrame);

            var symbol = activeChartSymbol;
            if (string.IsNullOrWhiteSpace(symbol) ||
                string.IsNullOrWhiteSpace(displayedPortfolioName) ||
                !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition))
                return;

            var files = GetSymbolTimeframeFiles(definition, symbol);
            var available = files
                .Select(x => NormalizeTimeframe(x.TimeFrame))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            analysisM1MenuItem.Enabled = available.Contains("M1");
            analysisM5MenuItem.Enabled = available.Contains("M5");
            analysisM15MenuItem.Enabled = available.Contains("M15");
            analysisM30MenuItem.Enabled = available.Contains("M30");
            analysis1HMenuItem.Enabled = available.Contains("1H");
            analysis4HMenuItem.Enabled = available.Contains("4H");
            analysisDMenuItem.Enabled = available.Contains("D");
            analysisWMenuItem.Enabled = available.Contains("W");
            analysisMMenuItem.Enabled = available.Contains("M");
            analysisYMenuItem.Enabled = available.Contains("Y");
        }

        private static string NormalizeTimeframe(string value)
        {
            return value.Trim().ToUpperInvariant() switch
            {
                "H1" => "1H",
                "H4" => "4H",
                "1H" => "1H",
                "4H" => "4H",
                "M1" => "M1",
                "M5" => "M5",
                "M15" => "M15",
                "M30" => "M30",
                "D" => "D",
                "W" => "W",
                "M" => "M",
                "Y" => "Y",
                _ => value.Trim().ToUpperInvariant()
            };
        }

        private void ExitMultiTimeframeMenuItem_Click(object? sender, EventArgs e)
        {
            var activeChart = GetActiveChart();
            if (activeChart == null || string.IsNullOrWhiteSpace(activeChart.ChartTimeFrame))
                return;

            var symbol = activeChart.ChartSymbol;
            if (string.IsNullOrWhiteSpace(symbol))
                return;

            var timeframeCharts = chartControls
                .Where(pair =>
                    string.Equals(pair.Value.ChartSymbol, symbol, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(pair.Value.ChartTimeFrame))
                .ToList();

            multiTimeframeTestMode = false;
            multiTimeframeTestReferenceTime = null;
            syncingMultiTimeframeTest = true;
            try
            {
                foreach (var pair in timeframeCharts)
                    pair.Value.SetTestMode(false);
            }
            finally
            {
                syncingMultiTimeframeTest = false;
            }

            // کنترل‌های تایم‌فریم این نماد دیگر لازم نیستند؛ آن‌ها را از
            // دیکشنری و والد UI خارج می‌کنیم تا بعداً قابل جمع‌آوری باشند.
            foreach (var pair in timeframeCharts)
            {
                var timeframeChart = pair.Value;
                var parent = timeframeChart.Parent;
                parent?.Controls.Remove(timeframeChart);
                chartControls.Remove(pair.Key);
                timeframeChart.Dispose();

                if (parent is TabPage tabPage &&
                    !ReferenceEquals(tabPage, chartTabPage) &&
                    chartTabControl.TabPages.Contains(tabPage))
                {
                    chartTabControl.TabPages.Remove(tabPage);
                    tabPage.Dispose();
                }
            }

            activeChartSymbol = symbol;
            if (chartControls.TryGetValue(symbol, out var primaryChart))
            {
                AttachChartToTab(primaryChart, symbol);
                primaryChart.Visible = true;
                testMode = primaryChart.TestMode;
                SetToggleButtonState(crossButton, primaryChart.CrosshairVisible);
                SetIndicatorPanelButtonState(primaryChart);
                SyncChartToolbarFromActiveChart();
                chartInfoLabel.Text = $"{symbol}";
                chartPlaceholderLabel.Visible = false;
            }
            else
            {
                // حالت پشتیبان برای زمانی که چارت اصلی از قبل در حافظه نباشد.
                ShowSymbolChart(symbol);
            }
            SetToggleButtonState(testModeButton, testMode);
            SetToggleButtonState(hideChartButton, false);
        }

        private void MultiTimeframeAnalysisMenuItem_Click(object? sender, EventArgs e)
        {
            if (sender is not ToolStripMenuItem item || string.IsNullOrWhiteSpace(item.Text))
                return;

            var symbol = activeChartSymbol;
            if (string.IsNullOrWhiteSpace(symbol))
            {
                MessageBox.Show(this, "ابتدا یک نماد را باز کنید.", "تحلیل چند تایم‌فریمی",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ShowMultiTimeframeAnalysis(symbol, item.Text.Trim());
        }

        private void ShowMultiTimeframeAnalysis(string symbol, string timeFrame)
        {
            timeFrame = NormalizeTimeframe(timeFrame);

            if (string.IsNullOrWhiteSpace(displayedPortfolioName) ||
                !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition))
                return;

            try
            {
                var file = GetSymbolTimeframeFile(definition, symbol, timeFrame);
                if (file == null)
                {
                    MessageBox.Show(this,
                        $"فایل تایم‌فریم «{timeFrame}» برای «{symbol}» در پوشه داده پیدا نشد.",
                        "تحلیل چند تایم‌فریمی",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                var currentChart = GetActiveChart();

                // اگر تست روی چارت اصلی نماد پیش از ورود به تحلیل چندتایم‌فریمی
                // روشن شده باشد، همان وضعیت باید به Viewهای تایم‌فریم منتقل شود.
                if (currentChart != null &&
                    string.Equals(currentChart.ChartSymbol, symbol, StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(currentChart.ChartTimeFrame) &&
                    currentChart.TestMode)
                {
                    multiTimeframeTestMode = true;
                }

                // وضعیت تست را همچنین از تمام Viewهای تایم‌فریم همین نماد بازیابی می‌کنیم،
                // نه فقط از چارت فعال؛ ممکن است هنگام جابه‌جایی، چارت فعال موقتاً
                // نمایندهٔ وضعیت مشترک نباشد.
                if (chartControls.Values.Any(c =>
                    string.Equals(c.ChartSymbol, symbol, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(c.ChartTimeFrame) &&
                    c.TestMode))
                {
                    multiTimeframeTestMode = true;
                }

                var points = LoadChartData(definition, symbol, new[] { file.Value.FilePath });
                if (points.Count == 0)
                {
                    chartInfoLabel.Text = $"داده قابل رسم برای «{symbol}» پیدا نشد.";
                    chartPlaceholderLabel.Visible = true;
                    return;
                }

                // هر تایم‌فریم باید چارت مستقل خودش را داشته باشد؛
                // در غیر این صورت با نگه‌داشتن یک کنترل مشترک، وضعیت داخلی چارت
                // می‌تواند باعث شود تعویض فایل تایم‌فریم در ظاهر دیده نشود.
                var chartKey = symbol.Trim() + "|" + timeFrame.Trim().ToUpperInvariant();
                var isNewTimeframeChart = !chartControls.ContainsKey(chartKey);
                var chart = GetOrCreateChart(chartKey);

                // هر تایم‌فریم یک View مستقل دارد. چارت موجود دوباره SetData نمی‌شود،
                // تا زوم، پن و وضعیت تست خودش را از دست ندهد.
                if (isNewTimeframeChart)
                {
                    chart.SetData(points, symbol, timeFrame, dataIsOrdered: true);
                    if (ChartAppearanceSettings.InheritIndicators && currentChart != null)
                        chart.CopyIndicatorConfigurationFrom(currentChart);
                    else
                        chart.SetVolumePanelVisible(false);
                }

                // هنگام باز کردن تایم‌فریم تازه، وضعیت و زمان مرجع تست مشترک
                // باید از فضای چندتایم‌فریمی به آن منتقل شود.
                // وضعیت تست از چارت قبلی/پرچم مشترک حفظ می‌شود؛
                // View تایم‌فریم مقصد نباید ناخواسته از حالت تست خارج شود.
                if (multiTimeframeTestMode && !chart.TestMode)
                    chart.SetTestMode(true);
                if (multiTimeframeTestMode && multiTimeframeTestReferenceTime.HasValue)
                    chart.SetTestReferenceTime(multiTimeframeTestReferenceTime.Value);

                chart.SetChartType(GetSelectedChartType());

                // فقط Drawingهای مشترک از تحلیل نماد به View تایم‌فریم منتقل می‌شوند.
                // وضعیت View چارت اصلی یا تایم‌فریم دیگر نباید روی این View اعمال شود.
                var savedAnalysis = ChartAnalysisStorage.Load(symbol);
                if (savedAnalysis != null)
                    chart.ApplySharedAnalysisDrawings(savedAnalysis);

                activeChartSymbol = symbol;
                chartInfoLabel.Text = $"{symbol}   |   {timeFrame}   |   {points.Count:N0} رکورد";
                chartPlaceholderLabel.Visible = false;
                chart.Visible = true;
                var targetPage = chart.Parent as TabPage ?? chartTabPage;
                if (chart.Parent != null && !ReferenceEquals(chart.Parent, targetPage))
                    chart.Parent.Controls.Remove(chart);
                targetPage.Controls.Clear();
                targetPage.Controls.Add(chart);
                targetPage.Text = symbol + " | " + timeFrame;
                chartTabControl.SelectedTab = targetPage;
                chartTabControl.Visible = true;

                // پس از تعویض Tab، اندازهٔ نهایی کنترل چارت ممکن است تا پایان
                // چرخهٔ Layout ویندوزفرمز مشخص نشود. بعد از نمایش، نمای اولیه را
                // با ابعاد واقعی صفحه تنظیم می‌کنیم تا چارت از ابتدا درست جا بگیرد.
                if (isNewTimeframeChart && !chart.TestMode && chart.IsHandleCreated)
                {
                    chart.BeginInvoke(new Action(() =>
                    {
                        if (chart.IsDisposed || !chart.Visible)
                            return;

                        targetPage.PerformLayout();
                        chart.PerformLayout();
                        chart.ResetView();
                        chart.Invalidate();
                    }));
                }

                testMode = chart.TestMode;
                SetToggleButtonState(testModeButton, testMode);
                SetToggleButtonState(hideChartButton, false);
                SetToggleButtonState(crossButton, chart.CrosshairVisible);
                SetIndicatorPanelButtonState(chart);
                SyncChartToolbarFromActiveChart();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    $"تعویض تایم‌فریم انجام نشد:\n{ex.Message}",
                    "تحلیل چند تایم‌فریمی",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        private void TestModeButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null)
                return;

            testMode = !testMode;
            if (!string.IsNullOrWhiteSpace(chart.ChartTimeFrame))
            {
                // تست در تحلیل چندتایم‌فریمی یک وضعیت مشترک برای تمام
                // تایم‌فریم‌های همان نماد است؛ چارت عادی دست‌نخورده می‌ماند.
                multiTimeframeTestMode = testMode;
                multiTimeframeTestReferenceTime = null;
                syncingMultiTimeframeTest = true;
                try
                {
                    foreach (var timeframeChart in chartControls.Values.Where(c =>
                        string.Equals(c.ChartSymbol, chart.ChartSymbol, StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(c.ChartTimeFrame)))
                        timeframeChart.SetTestMode(testMode);
                }
                finally
                {
                    syncingMultiTimeframeTest = false;
                }
            }
            else
            {
                chart.SetTestMode(testMode);
            }
            SetToggleButtonState(testModeButton, testMode);
        }

        private void Chart_TestReferenceTimeChanged(TradingChartControl source, DateTime referenceTime)
        {
            if (syncingMultiTimeframeTest)
                return;

            // چارت اصلی هم باید زمان نقطهٔ انتخاب‌شده در تست را ذخیره کند.
            // این رویداد ممکن است پیش از اولین ورود به تحلیل چندتایم‌فریمی رخ دهد؛
            // اگر آن را نادیده بگیریم، تایم‌فریم مقصد فقط TestMode را می‌گیرد
            // و بدون نقطهٔ شروع، کل نمودار را نمایش می‌دهد.
            if (string.IsNullOrWhiteSpace(source.ChartTimeFrame))
            {
                if (source.TestMode)
                {
                    multiTimeframeTestMode = true;
                    multiTimeframeTestReferenceTime = referenceTime;
                }
                return;
            }

            if (!multiTimeframeTestMode)
                return;

            multiTimeframeTestReferenceTime = referenceTime;
            syncingMultiTimeframeTest = true;
            try
            {
                foreach (var timeframeChart in chartControls.Values.Where(c =>
                    !ReferenceEquals(c, source) &&
                    string.Equals(c.ChartSymbol, source.ChartSymbol, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrWhiteSpace(c.ChartTimeFrame) && c.TestMode))
                    timeframeChart.SetTestReferenceTime(referenceTime);
            }
            finally
            {
                syncingMultiTimeframeTest = false;
            }
        }

        private void TestStepBackButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart != null && chart.TestMode)
                chart.StepTest(-1);
        }

        private void TestStepForwardButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart(); if (chart != null && chart.TestMode)
                chart.StepTest(1);
        }

        private void IndicatorPanelButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null)
                return;

            chart.ToggleVolumePanel();
            SetIndicatorPanelButtonState(chart);
        }

        private void HideLowerPanelsButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null || !chart.HasLowerPanels)
                return;

            chart.ToggleLowerPanelsVisibility();
            SetIndicatorPanelButtonState(chart);
        }

        private void SetIndicatorPanelButtonState(TradingChartControl? chart)
        {
            if (chart == null)
            {
                SetToggleButtonState(indicatorPanelButton, false);
                SetToggleButtonState(hideLowerPanelsButton, false);
                return;
            }

            SetToggleButtonState(indicatorPanelButton, chart.VolumePanelVisible);
            SetToggleButtonState(hideLowerPanelsButton, chart.LowerPanelsHidden);
        }

        private void SaveAnalysisButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null || string.IsNullOrWhiteSpace(chart.ChartSymbol))
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال انتخاب کنید.", "ذخیره تحلیل", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                SaveAnalysisForChart(chart);
                SaveAnalysisButton_MouseEnter(saveAnalysisButton, EventArgs.Empty);

                // تأیید ذخیره بدون پنجرهٔ مزاحم؛ دکمه برای مدت کوتاهی سبز می‌شود.
                analysisSavedFeedbackTimer.Stop();
                saveAnalysisButton.UseVisualStyleBackColor = false;
                saveAnalysisButton.BackColor = System.Drawing.Color.FromArgb(198, 239, 206);
                saveAnalysisButton.ForeColor = System.Drawing.Color.FromArgb(0, 97, 0);
                saveAnalysisButton.Text = string.Empty;
                ChartToolbarIcons.SetSaveFeedback(saveAnalysisButton, true);
                analysisSavedFeedbackTimer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    $"ذخیره تحلیل انجام نشد:\n{ex.Message}",
                    "ذخیره تحلیل",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static bool IsPrimaryChart(TradingChartControl chart) =>
            string.IsNullOrWhiteSpace(chart.ChartTimeFrame);

        private static void CopySharedDrawings(
            ChartAnalysisDocument target,
            ChartAnalysisDocument source)
        {
            target.Drawings = source.Drawings ?? new List<ChartAnalysisDrawing>();
            target.AdvancedDrawings = source.AdvancedDrawings ?? new List<ChartAnalysisDrawing>();
            target.ExtraDrawings = source.ExtraDrawings ?? new List<ChartAnalysisDrawing>();
            target.SavedAt = DateTime.Now;
        }

        private static void SaveAnalysisForChart(TradingChartControl chart)
        {
            var current = chart.CreateAnalysisDocument();

            // چارت اصلی مالک وضعیت کامل تحلیل است؛ بنابراین رفتار تک‌چارتی
            // بدون تغییر باقی می‌ماند و View نیز ذخیره می‌شود.
            if (IsPrimaryChart(chart))
            {
                ChartAnalysisStorage.Save(current);
                return;
            }

            // چارت‌های بازشده از «تحلیل چندتایم‌فریمی» فقط یک View از تحلیل
            // مشترک نماد هستند. وضعیت View تایم‌فریم (زوم، پن، تعداد کندل و ...)
            // نباید جای وضعیت چارت اصلی را در فایل مشترک بگیرد.
            var shared = ChartAnalysisStorage.Load(chart.ChartSymbol)
                         ?? new ChartAnalysisDocument { Symbol = chart.ChartSymbol };

            CopySharedDrawings(shared, current);
            ChartAnalysisStorage.Save(shared);
        }

        private void ApplyAnalysisDocument(TradingChartControl chart, ChartAnalysisDocument document, bool restoreView = true)
        {
            chart.RestoreAnalysisDocument(document, restoreView);
            SetToggleButtonState(gridButton, chart.GridVisible);
            SetToggleButtonState(crossButton, chart.CrosshairVisible);

            if (chart.ChartType == TradingChartType.Candlestick)
                chartTypeComboBox.SelectedIndex = 0;
            else if (chart.ChartType == TradingChartType.Line)
                chartTypeComboBox.SelectedIndex = 1;
            else
                chartTypeComboBox.SelectedIndex = 2;

            ResetDrawingToolButtons();
        }

        private void InitializeChartDrawingTools()
        {
            if (chartDrawingToolsInitialized)
                return;

            if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
                return;

            chartDrawingToolsInitialized = true;

            drawTrendLineButton.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.TrendLine, drawTrendLineButton);
            drawTrendChannelButton.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.TrendChannel, drawTrendChannelButton);
            drawHorizontalDoubleButton.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.HorizontalLine, drawHorizontalDoubleButton);
            drawVerticalDoubleButton.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.VerticalLine, drawVerticalDoubleButton);
            drawHorizontalRayButton.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.HorizontalRay, drawHorizontalRayButton);
            drawTrendLineArrowButton.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.TrendLineWithArrow, drawTrendLineArrowButton);
            drawRectangleButton.Click += (_, _) =>
            {
                var chart = GetActiveChart();
                if (chart == null) return;

                if (chart.ActiveDrawingTool is ChartDrawingTool.Rectangle or ChartDrawingTool.Ellipse or
                    ChartDrawingTool.Triangle or ChartDrawingTool.Path or ChartDrawingTool.BezierCurve or
                    ChartDrawingTool.LongPosition or ChartDrawingTool.ShortPosition or ChartDrawingTool.HollowArrow)
                {
                    chart.CancelDrawing();
                    ResetDrawingToolButtons();
                    return;
                }

                drawingShapesMenu.Show(drawRectangleButton, new Point(0, drawRectangleButton.Height));
            };
            rectangleShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.Rectangle, drawRectangleButton);
            ellipseShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.Ellipse, drawRectangleButton);
            triangleShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.Triangle, drawRectangleButton);
            pathShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.Path, drawRectangleButton);
            bezierShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.BezierCurve, drawRectangleButton);
            questionMarkShapeMenuItem.Click += (_, _) => ActivateAdvancedDrawingTool(AdvancedDrawingSelection.QuestionMark, drawRectangleButton);
            exclamationMarkShapeMenuItem.Click += (_, _) => ActivateAdvancedDrawingTool(AdvancedDrawingSelection.ExclamationMark, drawRectangleButton);
            longPositionShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.LongPosition, drawRectangleButton);
            shortPositionShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.ShortPosition, drawRectangleButton);
            hollowArrowShapeMenuItem.Click += (_, _) => ActivateDrawingTool(ChartDrawingTool.HollowArrow, drawRectangleButton);
            drawFibonacciButton.Click += (_, _) => ActivateAdvancedDrawingTool(AdvancedDrawingSelection.Fibonacci, drawFibonacciButton);
            drawSdpButton.Click += (_, _) => ActivateAdvancedDrawingTool(AdvancedDrawingSelection.SDP, drawSdpButton);
            drawTextButton.Click += (_, _) => ActivateAdvancedDrawingTool(AdvancedDrawingSelection.Text, drawTextButton);
            drawPitchforkButton.Click += (_, _) => ActivateExtraDrawingTool(ExtraDrawingSelection.Pitchfork, drawPitchforkButton);
            drawFibonacciExtensionButton.Click += (_, _) => ActivateExtraDrawingTool(ExtraDrawingSelection.FibonacciExtension, drawFibonacciExtensionButton);
            drawMeasureButton.Click += (_, _) => ActivateExtraDrawingTool(ExtraDrawingSelection.Measure, drawMeasureButton);
            hideToolsButton.Click += (_, _) =>
            {
                var result = MessageBox.Show(
                    this,
                    "آیا از حذف همه ابزارهای رسم روی این چارت مطمئن هستید؟",
                    "حذف ابزارها",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);

                if (result != DialogResult.Yes)
                    return;

                GetActiveChart()?.ClearAllDrawings();
                ResetDrawingToolButtons();
            };

            chartTabControl.SelectedIndexChanged += ChartDrawingTabChanged;
            drawingStateTimer.Interval = 100;
            drawingStateTimer.Tick += DrawingStateTimer_Tick;
            drawingStateTimer.Start();
            ResetDrawingToolButtons();
        }

        private enum AdvancedDrawingSelection
        {
            Fibonacci,
            SDP,
            Text,
            QuestionMark,
            ExclamationMark
        }

        private enum ExtraDrawingSelection
        {
            Pitchfork,
            FibonacciExtension,
            Measure
        }

        private void ActivateDrawingTool(ChartDrawingTool tool, Button selectedButton)
        {
            var chart = GetActiveChart();
            if (chart == null)
                return;

            chart.CancelAdvancedDrawing();
            chart.CancelExtraDrawing();
            chart.EnableExtraDrawingMouseSafety();

            if (chart.ActiveDrawingTool == tool)
            {
                chart.CancelDrawing();
                ResetDrawingToolButtons();
                return;
            }

            chart.CancelDrawing();
            chart.SetDrawingTool(tool);
            ResetDrawingToolButtons();
            SetToggleButtonState(selectedButton, true);
        }

        private void ActivateAdvancedDrawingTool(AdvancedDrawingSelection selection, Button selectedButton)
        {
            var chart = GetActiveChart();
            if (chart == null)
                return;

            chart.CancelDrawing();
            chart.CancelExtraDrawing();
            chart.EnableExtraDrawingMouseSafety();

            switch (selection)
            {
                case AdvancedDrawingSelection.Fibonacci:
                    chart.ActivateFibonacciRetracement();
                    break;
                case AdvancedDrawingSelection.SDP:
                    chart.ActivateSdpFibonacci();
                    break;
                case AdvancedDrawingSelection.Text:
                    chart.ActivateTextLabel();
                    break;
                case AdvancedDrawingSelection.QuestionMark:
                    chart.ActivateQuestionMark();
                    break;
                case AdvancedDrawingSelection.ExclamationMark:
                    chart.ActivateExclamationMark();
                    break;
            }

            ResetDrawingToolButtons();
            SetToggleButtonState(selectedButton, chart.AdvancedDrawingActive);
        }

        private void ActivateExtraDrawingTool(ExtraDrawingSelection selection, Button selectedButton)
        {
            var chart = GetActiveChart();
            if (chart == null)
                return;

            chart.CancelDrawing();
            chart.CancelAdvancedDrawing();

            if (selection == ExtraDrawingSelection.Pitchfork)
                chart.ActivatePitchfork();
            else if (selection == ExtraDrawingSelection.FibonacciExtension)
                chart.ActivateFibonacciExtension();
            else
                chart.ActivateMeasureTool();

            chart.EnableExtraDrawingMouseSafety();

            ResetDrawingToolButtons();
            SetToggleButtonState(selectedButton, chart.ExtraDrawingActive);
        }

        private void DrawingStateTimer_Tick(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null ||
                (chart.ActiveDrawingTool == ChartDrawingTool.None &&
                 !chart.AdvancedDrawingActive &&
                 !chart.ExtraDrawingActive))
                ResetDrawingToolButtons();
        }

        private void ChartDrawingTabChanged(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart != null && !string.IsNullOrWhiteSpace(chart.ChartSymbol))
                activeChartSymbol = chart.ChartSymbol;

            chart?.CancelDrawing();
            chart?.CancelAdvancedDrawing();
            chart?.CancelExtraDrawing();
            chart?.EnableExtraDrawingMouseSafety();

            // در تحلیل چندتایم‌فریمی، وضعیت مشترک تست مرجع است؛
            // تغییر Tab نباید آن را از وضعیت داخلی یک View بازنویسی کند.
            if (chart != null && !string.IsNullOrWhiteSpace(chart.ChartTimeFrame))
            {
                // اگر هر View تایم‌فریم همین نماد هنوز در تست است، تعویض Tab
                // نباید وضعیت مشترک را خاموش کند.
                if (!multiTimeframeTestMode)
                {
                    multiTimeframeTestMode = chartControls.Values.Any(c =>
                        string.Equals(c.ChartSymbol, chart.ChartSymbol, StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(c.ChartTimeFrame) &&
                        c.TestMode);
                }

                if (multiTimeframeTestMode && !chart.TestMode)
                    chart.SetTestMode(true);

                // SetTestMode(true) resets the local test cursor. Restore the
                // shared reference immediately after re-enabling a timeframe view.
                if (multiTimeframeTestMode && multiTimeframeTestReferenceTime.HasValue)
                    chart.SetTestReferenceTime(multiTimeframeTestReferenceTime.Value);

                testMode = multiTimeframeTestMode;
            }
            else
            {
                testMode = chart?.TestMode == true;
            }
            SetToggleButtonState(testModeButton, testMode);

            ResetDrawingToolButtons();
        }

        private void ResetDrawingToolButtons()
        {
            SetToggleButtonState(drawTrendLineButton, false);
            SetToggleButtonState(drawTrendChannelButton, false);
            SetToggleButtonState(drawHorizontalDoubleButton, false);
            SetToggleButtonState(drawVerticalDoubleButton, false);
            SetToggleButtonState(drawHorizontalRayButton, false);
            SetToggleButtonState(drawTrendLineArrowButton, false);
            SetToggleButtonState(drawRectangleButton, false);
            SetToggleButtonState(drawFibonacciButton, false); SetToggleButtonState(drawSdpButton, false); SetToggleButtonState(drawTextButton, false);
            SetToggleButtonState(drawPitchforkButton, false);
            SetToggleButtonState(drawFibonacciExtensionButton, false);
            SetToggleButtonState(drawMeasureButton, false);
        }

        private void ApplyChartDisplayMode()
        {
            if (!chartRuntimeInitialized) return;
            if (chartDisplayMode == ChartDisplayMode.SingleTab)
            {
                if (comparisonTabPage != null && chartTabControl.TabPages.Contains(comparisonTabPage))
                {
                    comparisonChart?.Dispose();
                    chartTabControl.TabPages.Remove(comparisonTabPage);
                    comparisonTabPage.Dispose();
                    comparisonChart = null;
                    comparisonTabPage = null;
                    comparisonPortfolioName = null;
                    SetToggleButtonState(compareButton, false);
                }
                while (chartTabControl.TabPages.Count > 1) chartTabControl.TabPages.RemoveAt(chartTabControl.TabPages.Count - 1);
                if (chartTabControl.TabPages.Count == 0) chartTabControl.TabPages.Add(chartTabPage);
                chartTabPage.Text = string.IsNullOrWhiteSpace(activeChartSymbol) ? "چارت" : activeChartSymbol;
                chartTabControl.SelectedTab = chartTabPage;
            }
            else if (!string.IsNullOrWhiteSpace(activeChartSymbol) && chartControls.TryGetValue(activeChartSymbol, out var chart) && chart.Parent is null)
            {
                AttachChartToTab(chart, activeChartSymbol);
            }
        }

        private void StocksDataGridView_CellClickForChart(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != symbolColumn.Index) return;
            var symbol = Convert.ToString(stocksDataGridView.Rows[e.RowIndex].Cells[symbolColumn.Index].Value)?.Trim();
            if (!string.IsNullOrWhiteSpace(symbol)) ShowSymbolChart(symbol);
        }

        private void ChartTabControl_SelectedIndexChangedForChartType(object? sender, EventArgs e)
        {
            var activeType = GetActiveComparisonChart()?.ChartType ?? GetActiveChart()?.ChartType;
            if (activeType.HasValue)
            {
                var item = activeType.Value switch
                {
                    TradingChartType.Line => "خطی",
                    TradingChartType.Bar => "میله ای",
                    _ => "شمعی"
                };
                var index = chartTypeComboBox.Items.IndexOf(item);
                if (index >= 0 && chartTypeComboBox.SelectedIndex != index)
                    chartTypeComboBox.SelectedIndex = index;
            }

            SetToggleButtonState(compareButton,
                comparisonTabPage != null && chartTabControl.TabPages.Contains(comparisonTabPage));
        }

        private void ChartTypeComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            var type = GetSelectedChartType();
            if (GetActiveComparisonChart() is { } comparison)
                comparison.SetChartType(type);
            else
                GetActiveChart()?.SetChartType(type);
        }

        private TradingChartType GetSelectedChartType()
        {
            var text = chartTypeComboBox.SelectedItem?.ToString() ?? string.Empty;
            if (text.Contains("خط", StringComparison.OrdinalIgnoreCase)) return TradingChartType.Line;
            if (text.Contains("میله", StringComparison.OrdinalIgnoreCase) || text.Contains("OHLC", StringComparison.OrdinalIgnoreCase)) return TradingChartType.Bar;
            return TradingChartType.Candlestick;
        }

        private void ShowSymbolChart(string symbol)
        {
            var currentChart = GetActiveChart();
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) || !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition)) return;
            try
            {
                var points = LoadChartData(definition, symbol);
                if (points.Count == 0)
                {
                    var diagnostic = string.IsNullOrWhiteSpace(lastChartDataLoadError)
                        ? "lastChartDataLoadError خالی است."
                        : lastChartDataLoadError;

                    MessageBox.Show(
                        this,
                        $"نماد: {symbol}{Environment.NewLine}{diagnostic}",
                        "تشخیص بارگذاری چارت",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    chartInfoLabel.Text = $"داده قابل رسم برای «{symbol}» پیدا نشد.";
                    chartPlaceholderLabel.Visible = true;
                    return;
                }
                activeChartSymbol = symbol;
                chartInfoLabel.Text = $"{symbol}   |   {points.Count:N0} رکورد";
                chartPlaceholderLabel.Visible = false;
                var isNewChart = !chartControls.ContainsKey(symbol);
                var chart = GetOrCreateChart(symbol);
                chart.SetData(points, symbol, dataIsOrdered: true);
                chart.SetChartType(GetSelectedChartType());

                if (isNewChart)
                {
                    var savedAnalysis = ChartAnalysisStorage.Load(symbol);
                    if (savedAnalysis != null)
                        ApplyAnalysisDocument(chart, savedAnalysis);

                    // A saved indicator layout always takes priority.
                    // Inheritance applies only when no indicator layout was saved.
                    if (savedAnalysis?.Indicators == null)
                    {
                        if (ChartAppearanceSettings.InheritIndicators && currentChart != null)
                            chart.CopyIndicatorConfigurationFrom(currentChart);
                        else
                            chart.SetVolumePanelVisible(false);
                    }
                }
                // حالت تست متعلق به همان چارت فعال است. با تعویض نماد، چارت جدید
                // نباید وضعیت تست چارت قبلی را به دکمه منتقل کند.
                testMode = chart.TestMode;
                SetToggleButtonState(testModeButton, testMode);

                chart.Visible = true;
                SetToggleButtonState(hideChartButton, false);
                SetToggleButtonState(crossButton, chart.CrosshairVisible);
                SetIndicatorPanelButtonState(chart);
                AttachChartToTab(chart, symbol);

                // بعد از نمایش چارت، فوکوس را روی فهرست سهام نگه می‌داریم
                // تا کلیدهای ناوبری مستقیماً روی فهرست عمل کنند.
                var selectedRow = stocksDataGridView.Rows
                    .Cast<DataGridViewRow>()
                    .FirstOrDefault(row => string.Equals(
                        Convert.ToString(row.Cells[symbolColumn.Index].Value)?.Trim(),
                        symbol,
                        StringComparison.OrdinalIgnoreCase));

                if (selectedRow != null)
                {
                    stocksDataGridView.CurrentCell = selectedRow.Cells[symbolColumn.Index];
                    stocksDataGridView.ClearSelection();
                    selectedRow.Selected = true;
                    stocksDataGridView.Focus();
                }
            }
            catch (Exception ex)
            {
                chartInfoLabel.Text = $"خطا در رسم چارت «{symbol}»: {ex.Message}";
                chartPlaceholderLabel.Visible = true;
            }
        }

        private TradingChartControl GetOrCreateChart(string symbol)
        {
            if (chartControls.TryGetValue(symbol, out var existing)) return existing;
            var chart = new TradingChartControl
            {
                Dock = DockStyle.Fill,
                ContextMenuStrip = indicatorContextMenuStrip
            };
            chart.VolumeSettingsChanged += Chart_VolumeSettingsChanged;
            chart.TestReferenceTimeChanged += Chart_TestReferenceTimeChanged;
            chart.SetVolumePanelVisible(lastVolumePanelVisible);
            chart.VolumePanelRatio = lastVolumePanelRatio;
            chartControls[symbol] = chart;
            return chart;
        }

        private void AttachChartToTab(TradingChartControl chart, string symbol)
        {
            if (chartDisplayMode == ChartDisplayMode.SingleTab)
            {
                chartTabPage.Controls.Clear();
                chartTabPage.Controls.Add(chart);
                chartTabPage.Text = symbol;
                chartTabControl.SelectedTab = chartTabPage;
                return;
            }
            if (chart.Parent is TabPage currentPage) { chartTabControl.SelectedTab = currentPage; return; }
            if (chartTabControl.TabPages.Count == 1 && chartTabPage.Controls.OfType<TradingChartControl>().Count() == 0)
            {
                chartTabPage.Controls.Clear();
                chartTabPage.Controls.Add(chart);
                chartTabPage.Text = symbol;
                chartTabControl.SelectedTab = chartTabPage;
                return;
            }
            var tab = new TabPage(symbol) { RightToLeft = RightToLeft.Yes };
            tab.Controls.Add(chart);
            chartTabControl.TabPages.Add(tab);
            chartTabControl.SelectedTab = tab;
        }

        private TradingChartControl? GetActiveChart()
        {
            if (chartDisplayMode == ChartDisplayMode.SingleTab)
                return chartTabPage.Controls.OfType<TradingChartControl>().FirstOrDefault();

            return chartTabControl.SelectedTab?.Controls.OfType<TradingChartControl>().FirstOrDefault();
        }

        private ComparisonChartControl? GetActiveComparisonChart() =>
            chartTabControl.SelectedTab?.Controls.OfType<ComparisonChartControl>().FirstOrDefault();

        private static Color GetComparisonSeriesColor(int index)
        {
            // Golden-angle hue spacing keeps adjacent series visually distinct without a fixed series limit.
            var hue = (index * 137.50776405003785) % 360.0;
            var saturation = 0.68;
            var value = 0.88;
            var chroma = value * saturation;
            var x = chroma * (1 - Math.Abs((hue / 60.0) % 2 - 1));
            var m = value - chroma;
            var (r, g, b) = hue switch
            {
                < 60 => (chroma, x, 0d),
                < 120 => (x, chroma, 0d),
                < 180 => (0d, chroma, x),
                < 240 => (0d, x, chroma),
                < 300 => (x, 0d, chroma),
                _ => (chroma, 0d, x)
            };
            return Color.FromArgb(
                (int)Math.Round((r + m) * 255),
                (int)Math.Round((g + m) * 255),
                (int)Math.Round((b + m) * 255));
        }

        private void CompareButton_Click(object? sender, EventArgs e)
        {
            PortfolioDefinition? definition = null;
            if (!string.IsNullOrWhiteSpace(displayedPortfolioName))
                loadedPortfolios.TryGetValue(displayedPortfolioName, out definition);

            var selected = definition != null
                ? (definition.Symbols ?? new List<string>())
                    .Where(symbol => selectedStockSymbols.Contains(symbol))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList()
                : new List<string>();

            if (comparisonTabPage != null && chartTabControl.TabPages.Contains(comparisonTabPage) &&
                (definition == null ||
                 string.Equals(comparisonPortfolioName, displayedPortfolioName, StringComparison.OrdinalIgnoreCase)))
            {
                CloseSingleChartTab(chartTabControl.TabPages.IndexOf(comparisonTabPage));
                return;
            }

            if (definition == null || string.IsNullOrWhiteSpace(displayedPortfolioName))
            {
                MessageBox.Show(this, "ابتدا یک سبد انتخاب کنید.", "مقایسه نمودارها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (definition.NoDateTime)
            {
                MessageBox.Show(this, "برای مقایسه، داده‌های نمادها باید تاریخ واقعی داشته باشند.",
                    "مقایسه نمودارها", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selected.Count < 2)
            {
                MessageBox.Show(this, "برای مقایسه، حداقل دو نماد را در ستون انتخاب تیک بزنید.",
                    "مقایسه نمودارها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            UseWaitCursor = true;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                var todayEnd = DateTime.Today.AddDays(1).AddTicks(-1);
                var series = new List<ComparisonChartSeries>();
                var skipped = new List<string>();

                for (var i = 0; i < selected.Count; i++)
                {
                    var symbol = selected[i];
                    var sourcePoints = LoadChartData(definition, symbol)
                        .Where(point => point.Date <= todayEnd && double.IsFinite(point.Close) && point.Close > 0)
                        .OrderBy(point => point.Date)
                        .ToList();

                    if (sourcePoints.Count == 0 || !double.IsFinite(sourcePoints[^1].Close) || sourcePoints[^1].Close <= 0)
                    {
                        skipped.Add(symbol);
                        continue;
                    }

                    // هر نماد مستقل از آخرین کندل معتبر خودش تا پایان امروز نرمال می‌شود.
                    var baseClose = sourcePoints[^1].Close;
                    var normalized = sourcePoints.Select(point => new TradingChartPoint
                    {
                        Date = point.Date,
                        HasRealDate = true,
                        Open = point.Open / baseClose * 100.0,
                        High = point.High / baseClose * 100.0,
                        Low = point.Low / baseClose * 100.0,
                        Close = point.Close / baseClose * 100.0,
                        Volume = point.Volume
                    }).ToList();

                    series.Add(new ComparisonChartSeries(symbol, normalized, GetComparisonSeriesColor(i)));
                }

                if (series.Count < 2)
                {
                    var detail = skipped.Count > 0
                        ? Environment.NewLine + "داده معتبر پیدا نشد: " + string.Join("، ", skipped)
                        : string.Empty;
                    MessageBox.Show(this, "برای حداقل دو نماد داده تاریخی معتبر تا امروز پیدا نشد." + detail,
                        "مقایسه نمودارها", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (comparisonTabPage == null || !chartTabControl.TabPages.Contains(comparisonTabPage))
                {
                    comparisonTabPage = new TabPage("مقایسه") { RightToLeft = RightToLeft.Yes };
                    comparisonChart = new ComparisonChartControl { Dock = DockStyle.Fill };
                    comparisonTabPage.Controls.Add(comparisonChart);
                    chartTabControl.TabPages.Add(comparisonTabPage);
                }

                comparisonTabPage.Text = $"مقایسه ({series.Count})";
                comparisonChart ??= comparisonTabPage.Controls.OfType<ComparisonChartControl>().FirstOrDefault();
                if (comparisonChart == null)
                {
                    comparisonChart = new ComparisonChartControl { Dock = DockStyle.Fill };
                    comparisonTabPage.Controls.Add(comparisonChart);
                }

                comparisonChart.SetSeries(series);
                comparisonChart.SetChartType(GetSelectedChartType());
                comparisonPortfolioName = displayedPortfolioName;
                chartTabControl.SelectedTab = comparisonTabPage;
                SetToggleButtonState(compareButton, true);

                if (skipped.Count > 0)
                {
                    MessageBox.Show(this,
                        "این نمادها به دلیل نداشتن داده معتبر تا امروز از مقایسه کنار گذاشته شدند:" +
                        Environment.NewLine + string.Join("، ", skipped),
                        "مقایسه نمودارها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"ساخت نمودار مقایسه انجام نشد: {ex.Message}",
                    "مقایسه نمودارها", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                UseWaitCursor = false;
                Cursor.Current = Cursors.Default;
            }
        }


        private List<(string FilePath, string TimeFrame)> GetSymbolTimeframeFiles(
            PortfolioDefinition definition,
            string symbol)
        {
            var result = new List<(string FilePath, string TimeFrame)>();
            if (definition == null ||
                string.IsNullOrWhiteSpace(definition.DataPath) ||
                !Directory.Exists(definition.DataPath) ||
                string.IsNullOrWhiteSpace(symbol))
                return result;

            // فقط فایل‌هایی مجازند که نماد/فایل آن‌ها در همین سبد انتخاب شده باشد.
            // وجود فایل تایم‌فریم در پوشه به‌تنهایی به معنی عضویت آن در سبد نیست.
            var selectedSymbols = new HashSet<string>(
                definition.Symbols ?? new List<string>(),
                StringComparer.OrdinalIgnoreCase);
            if (selectedSymbols.Count == 0)
                return result;

            var baseSymbol = symbol.Trim();

            // activeChartSymbol ممکن است نام فایلِ دارای پسوند تایم‌فریم باشد؛
            // پسوند را جدا می‌کنیم تا تایم‌فریم‌های انتخاب‌شدهٔ همان نماد پیدا شوند.
            foreach (var timeFrame in new[] { "M30", "M15", "M5", "M1", "H4", "H1", "D", "W", "M", "Y" })
            {
                if (!baseSymbol.EndsWith(timeFrame, StringComparison.OrdinalIgnoreCase))
                    continue;

                var prefix = baseSymbol[..^timeFrame.Length];
                if (prefix.Length == 0)
                    break;

                baseSymbol = prefix;
                break;
            }

            var selectedExtension = definition.FileType?.Trim().ToUpperInvariant() switch
            {
                "CSV" => ".csv",
                "PRN" => ".prn",
                _ => ".txt"
            };

            foreach (var filePath in Directory.EnumerateFiles(definition.DataPath, "*" + selectedExtension, SearchOption.TopDirectoryOnly))
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath);

                // در حالت انتخاب بر اساس نام فایل، فقط فایل‌هایی که در سبد تیک خورده‌اند
                // باید در منوی تایم‌فریم‌ها ظاهر شوند و قابل باز شدن باشند.
                if (definition.SymbolSource == SymbolSource.FileName &&
                    !selectedSymbols.Contains(fileName))
                    continue;

                var suffix = GetTimeframeSuffix(fileName, baseSymbol);
                if (suffix == null)
                    continue;

                // در حالت «داخل فایل»، نماد انتخاب‌شده باید واقعاً در همان فایل وجود داشته باشد.
                if (definition.SymbolSource == SymbolSource.InsideFile &&
                    !selectedSymbols.Contains(symbol.Trim()))
                    continue;

                result.Add((filePath, suffix));
            }

            return result
                .GroupBy(x => x.TimeFrame, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(x => TimeframeOrder(x.TimeFrame))
                .ToList();
        }
        private (string FilePath, string TimeFrame)? GetSymbolTimeframeFile(
            PortfolioDefinition definition,
            string symbol,
            string timeFrame)
        {
            if (string.IsNullOrWhiteSpace(timeFrame))
                return null;

            var normalizedTimeFrame = NormalizeTimeframe(timeFrame);
            return GetSymbolTimeframeFiles(definition, symbol)
                .FirstOrDefault(x => string.Equals(
                    NormalizeTimeframe(x.TimeFrame),
                    normalizedTimeFrame,
                    StringComparison.OrdinalIgnoreCase));
        }

        private static string? GetTimeframeSuffix(string fileNameWithoutExtension, string symbol)
        {
            // نماد پایه باید ابتدای نام فایل باشد.
            // هر چیزی بین نماد پایه و تایم‌فریم (مثل @، _، -، فاصله و ...)
            // بخشی از نام مشترک فایل است و نباید به‌عنوان جداکننده معنایی تفسیر شود.
            // فقط بخش انتهایی نام فایل، تایم‌فریم را تعیین می‌کند.
            var fileName = fileNameWithoutExtension.Trim();
            var expectedSymbol = symbol.Trim();

            if (expectedSymbol.Length == 0 ||
                !fileName.StartsWith(expectedSymbol, StringComparison.OrdinalIgnoreCase))
                return null;

            var remainder = fileName.Substring(expectedSymbol.Length);
            if (remainder.Length == 0)
                return null;

            remainder = remainder.TrimStart('@', '_', '-', '.', ' ', '\\');

            return remainder.ToUpperInvariant() switch
            {
                "M1" => "M1",
                "M5" => "M5",
                "M15" => "M15",
                "M30" => "M30",
                "H1" => "H1",
                "H4" => "H4",
                "1H" => "H1",
                "4H" => "H4",
                "D" => "D",
                "W" => "W",
                "M" => "M",
                "Y" => "Y",
                _ => null
            };
        }
        private string? DetectTimeframeFromFile(PortfolioDefinition definition, string filePath)
        {
            if (definition.NoDateTime)
                return null;

            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0) dateColumn = GetMappingColumn(definition, "تاریخ لاتین");
            var timeColumn = GetMappingColumn(definition, "زمان");
            if (timeColumn <= 0) timeColumn = GetMappingColumn(definition, "ساعت لاتین");

            if (dateColumn <= 0)
                return null;

            var dates = new List<DateTime>();
            try
            {
                foreach (var line in File.ReadLines(filePath, DetectTradingDataEncoding(filePath)))
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var row = SplitTradingDataLine(line, definition.Separator);
                    if (definition.HasHeader && dates.Count == 0)
                    {
                        // هدر فقط زمانی رد می‌شود که ستون تاریخ در آن قابل تبدیل نباشد.
                        if (dateColumn > row.Length ||
                            !TryParseChartDate(row[dateColumn - 1], definition, out _))
                            continue;
                    }

                    if (dateColumn > row.Length ||
                        !TryParseChartDate(row[dateColumn - 1], definition, out var date))
                        continue;

                    if (timeColumn > 0 && timeColumn <= row.Length &&
                        TryParseChartTime(row[timeColumn - 1], out var time))
                        date = date.Date.Add(time);

                    dates.Add(date);
                    if (dates.Count >= 300)
                        break;
                }
            }
            catch
            {
                return null;
            }

            if (dates.Count < 3)
                return null;

            dates = dates.OrderBy(x => x).Distinct().ToList();
            if (dates.Count < 3)
                return null;

            var minuteSteps = new List<double>();
            for (var i = 1; i < dates.Count; i++)
            {
                var minutes = (dates[i] - dates[i - 1]).TotalMinutes;
                if (minutes > 0 && minutes < 10000000)
                    minuteSteps.Add(minutes);
            }

            if (minuteSteps.Count == 0)
                return null;

            var median = minuteSteps.OrderBy(x => x).ElementAt(minuteSteps.Count / 2);

            if (median <= 1.5) return "M1";
            if (median <= 6) return "M5";
            if (median <= 16) return "M15";
            if (median <= 31) return "M30";
            if (median <= 90) return "H1";
            if (median <= 300) return "H4";

            var first = dates[0];
            var second = dates[1];

            if (first.AddYears(1).Year == second.Year &&
                first.Month == second.Month &&
                first.Day == second.Day)
                return "Y";

            if (first.AddMonths(1).Year == second.Year &&
                first.AddMonths(1).Month == second.Month)
                return "M";

            if (first.Date.AddDays(1) == second.Date)
                return "D";

            // برای فایل‌هایی که به دلیل تعطیلی بازار فاصله‌های چندروزه دارند،
            // وجود یک تغییر روزانه/تقویمی همچنان می‌تواند Daily باشد.
            if (first.TimeOfDay == second.TimeOfDay &&
                second.Date > first.Date &&
                (second.Date - first.Date).TotalDays <= 7)
                return "D";

            return null;
        }

        private static int TimeframeOrder(string value) => value.ToUpperInvariant() switch
        {
            "M1" => 1,
            "M5" => 2,
            "M15" => 3,
            "M30" => 4,
            "H1" => 5,
            "H4" => 6,
            "D" => 7,
            "W" => 8,
            "M" => 9,
            "Y" => 10,
            _ => 99
        };

        private void CloseAllChartTabs()
        {
            comparisonChart?.Dispose();
            comparisonChart = null;
            comparisonTabPage?.Dispose();
            comparisonTabPage = null;
            comparisonPortfolioName = null;
            SetToggleButtonState(compareButton, false);

            foreach (var chart in chartControls.Values.ToList())
                chart.Parent = null;

            chartControls.Clear();
            activeChartSymbol = null;
            chartTabPage.Controls.Clear();
            chartTabPage.Controls.Add(chartInfoPanel);
            chartTabPage.Controls.Add(chartPlaceholderLabel);
            chartTabPage.Text = "چارت";
            chartTabControl.SelectedTab = chartTabPage;

            while (chartTabControl.TabPages.Count > 1)
                chartTabControl.TabPages.RemoveAt(chartTabControl.TabPages.Count - 1);

            chartInfoLabel.Text = "هنوز سهمی برای نمایش انتخاب نشده است.";
            chartPlaceholderLabel.Visible = true;
            SetToggleButtonState(gridButton, false);
            SetToggleButtonState(crossButton, false);
            SetToggleButtonState(hideChartButton, false);
        }

        private void Chart_VolumeSettingsChanged(object? sender, EventArgs e)
        {
            if (sender is not TradingChartControl chart)
                return;

            lastVolumePanelVisible = chart.VolumePanelVisible;
            lastVolumePanelRatio = chart.VolumePanelRatio;
        }

        private void GridButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null) return;
            chart.ToggleGrid();
            SetToggleButtonState(gridButton, chart.GridVisible);
        }

        private void CrossButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null) return;
            chart.ToggleCrosshair();
            SetToggleButtonState(crossButton, chart.CrosshairVisible);
        }


        private void HideChartButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null) return;
            chart.Visible = !chart.Visible;
            SetToggleButtonState(hideChartButton, !chart.Visible);
        }


        private static void SetToggleButtonState(Button button, bool active)
        {
            if (active)
            {
                // پس‌زمینهٔ آبی با شدت ۴۰ درصد بیشتر از رنگ فعلی.
                button.UseVisualStyleBackColor = false;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 1;
                button.BackColor = System.Drawing.Color.FromArgb(205, 226, 247);
                button.ForeColor = SystemColors.ControlText;
                button.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(145, 187, 234);
                button.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(190, 218, 247);
                button.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(170, 205, 244);
            }
            else
            {
                // در حالت عادی ظاهر از Theme/Designer ویندوز گرفته می‌شود.
                button.UseVisualStyleBackColor = true;
                button.FlatStyle = FlatStyle.Standard;
                button.ForeColor = SystemColors.ControlText;
                button.FlatAppearance.BorderSize = 1;
            }

            ChartToolbarIcons.SetActive(button, active);
            button.Invalidate();
        }


        private void PrintChartButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Width <= 0 || chart.Height <= 0) return;
            using var bitmap = new Bitmap(chart.Width, chart.Height);
            chart.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            using var document = new PrintDocument { DocumentName = string.IsNullOrWhiteSpace(activeChartSymbol) ? "Trade.It Chart" : activeChartSymbol };
            document.PrintPage += (_, args) =>
            {
                var bounds = args.MarginBounds;
                var scale = Math.Min(bounds.Width / (float)bitmap.Width, bounds.Height / (float)bitmap.Height);
                var width = (int)(bitmap.Width * scale);
                var height = (int)(bitmap.Height * scale);
                args.Graphics.DrawImage(bitmap, new Rectangle(bounds.Left + (bounds.Width - width) / 2, bounds.Top + (bounds.Height - height) / 2, width, height));
            };
            using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) document.Print();
        }


        private void SnapshotChartButton_Click(object? sender, EventArgs e)
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Width <= 0 || chart.Height <= 0) return;
            using var dialog = new SaveFileDialog
            {
                Filter = "PNG Image|*.png|JPEG Image|*.jpg;*.jpeg|Bitmap Image|*.bmp",
                DefaultExt = "png",
                AddExtension = true,
                FileName = string.IsNullOrWhiteSpace(activeChartSymbol) ? "chart.png" : activeChartSymbol + ".png"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            using var bitmap = new Bitmap(chart.Width, chart.Height);
            chart.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
            var extension = Path.GetExtension(dialog.FileName).ToLowerInvariant();
            var format = extension switch { ".jpg" or ".jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg, ".bmp" => System.Drawing.Imaging.ImageFormat.Bmp, _ => System.Drawing.Imaging.ImageFormat.Png };
            bitmap.Save(dialog.FileName, format);
        }


        private List<TradingChartPoint> LoadChartData(PortfolioDefinition definition, string symbol, IEnumerable<string>? specificFiles = null)
        {
            var result = new List<TradingChartPoint>();

            if (definition == null || string.IsNullOrWhiteSpace(symbol) ||
                string.IsNullOrWhiteSpace(definition.DataPath) || !Directory.Exists(definition.DataPath))
            {
                lastChartDataLoadError = $"مسیر داده نامعتبر است: [{definition?.DataPath}]";
                return result;
            }

            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0) dateColumn = GetMappingColumn(definition, "تاریخ لاتین");

            var timeColumn = GetMappingColumn(definition, "زمان");
            if (timeColumn <= 0) timeColumn = GetMappingColumn(definition, "ساعت لاتین");

            var openColumn = GetMappingColumn(definition, "اولین");
            var highColumn = GetMappingColumn(definition, "بیشترین");
            var lowColumn = GetMappingColumn(definition, "کمترین");
            var closeColumn = GetMappingColumn(definition, "آخرین");
            var volumeColumn = GetMappingColumn(definition, "حجم");

            if (openColumn <= 0 || highColumn <= 0 || lowColumn <= 0 || closeColumn <= 0)
            {
                lastChartDataLoadError =
                    $"نگاشت OHLC ناقص است: Open={openColumn}, High={highColumn}, Low={lowColumn}, Close={closeColumn}.";
                return result;
            }

            var symbolColumn = GetMappingColumn(definition, "نماد");
            var maxMappedColumn = Math.Max(
                Math.Max(Math.Max(openColumn, highColumn), Math.Max(lowColumn, closeColumn)),
                Math.Max(
                    definition.NoDateTime ? 0 : dateColumn,
                    Math.Max(timeColumn, Math.Max(volumeColumn,
                        definition.SymbolSource == SymbolSource.InsideFile ? symbolColumn : 0))));
            var requiredColumnCount = Math.Max(
                Math.Max(Math.Max(openColumn, highColumn), Math.Max(lowColumn, closeColumn)),
                Math.Max(
                    definition.NoDateTime ? 0 : dateColumn,
                    definition.SymbolSource == SymbolSource.InsideFile ? symbolColumn : 0));
            var columnRanges = new Range[Math.Max(1, maxMappedColumn)];
            var syntheticIndex = 0L;
            List<string> filesToLoad = new();

            try
            {
                filesToLoad = (specificFiles ?? GetSymbolFiles(definition, symbol)).ToList();
                // Cache date-only values: M1 files commonly repeat the same date across
                // hundreds of candles, so parsing it for every row is unnecessary.
                var dateParseCache = new Dictionary<string, DateTime?>(StringComparer.Ordinal);
                string? lastRawDate = null;
                DateTime? lastParsedDate = null;
                foreach (var filePath in filesToLoad)
                {
                    var firstLine = true;
                    using var lineEnumerator = File.ReadLines(filePath, DetectTradingDataEncoding(filePath)).GetEnumerator();
                    while (true)
                    {
                        var hasNextLine = lineEnumerator.MoveNext();
                        if (!hasNextLine)
                            break;

                        var line = lineEnumerator.Current;
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        var lineSpan = line.AsSpan();
                        var separator = string.IsNullOrEmpty(definition.Separator) ? "," : definition.Separator;

                        if (firstLine && definition.HasHeader)
                        {
                            firstLine = false;
                            continue;
                        }
                        firstLine = false;

                        if (!TrySplitTradingLine(lineSpan, separator.AsSpan(), columnRanges, out var columnCount) ||
                            columnCount < requiredColumnCount)
                            continue;

                        if (definition.SymbolSource == SymbolSource.InsideFile &&
                            (symbolColumn <= 0 ||
                             !lineSpan[columnRanges[symbolColumn - 1]].Trim().Equals(symbol.AsSpan(), StringComparison.OrdinalIgnoreCase)))
                            continue;

                        var openValue = lineSpan[columnRanges[openColumn - 1]];
                        var highValue = lineSpan[columnRanges[highColumn - 1]];
                        var lowValue = lineSpan[columnRanges[lowColumn - 1]];
                        var closeValue = lineSpan[columnRanges[closeColumn - 1]];
                        var dateValue = !definition.NoDateTime && dateColumn > 0
                            ? lineSpan[columnRanges[dateColumn - 1]]
                            : ReadOnlySpan<char>.Empty;
                        var hasTimeValue = timeColumn > 0 && timeColumn <= columnCount;
                        var timeValue = hasTimeValue
                            ? lineSpan[columnRanges[timeColumn - 1]]
                            : ReadOnlySpan<char>.Empty;
                        var hasVolumeValue = volumeColumn > 0 && volumeColumn <= columnCount;
                        var volumeValue = hasVolumeValue
                            ? lineSpan[columnRanges[volumeColumn - 1]]
                            : ReadOnlySpan<char>.Empty;
                        var hasDateValue = definition.NoDateTime || dateColumn > 0;

                        DateTime date;
                        if (!definition.NoDateTime)
                        {
                            if (!hasDateValue)
                                continue;


                            DateTime? cachedDate;
                            if (lastRawDate != null &&
                                dateValue.SequenceEqual(lastRawDate.AsSpan()))
                            {
                                cachedDate = lastParsedDate;
                            }
                            else
                            {
                                var rawDate = dateValue.ToString();
                                if (!dateParseCache.TryGetValue(rawDate, out cachedDate))
                                {
                                    cachedDate = TryParseChartDate(rawDate, definition, out var parsedDate)
                                        ? parsedDate
                                        : null;
                                    dateParseCache.Add(rawDate, cachedDate);
                                }

                                lastRawDate = rawDate;
                                lastParsedDate = cachedDate;
                            }

                            if (!cachedDate.HasValue)
                                continue;

                            date = cachedDate.Value;
                            if (hasTimeValue)
                            {

                                if (hasTimeValue && TryParseChartTime(timeValue.ToString(), out var time))
                                    date = date.Date.Add(time);

                            }
                        }
                        else
                        {
                            date = DateTime.UnixEpoch.AddDays(syntheticIndex++);
                        }

                        if (!TryParseTradingNumber(openValue, out var open) ||
                            !TryParseTradingNumber(highValue, out var high) ||
                            !TryParseTradingNumber(lowValue, out var low) ||
                            !TryParseTradingNumber(closeValue, out var close))
                        {
                            continue;
                        }

                        var volume = 0d;
                        if (hasVolumeValue)
                            TryParseTradingNumber(volumeValue, out volume);

                        if (double.IsNaN(open) || double.IsInfinity(open) ||
                            double.IsNaN(high) || double.IsInfinity(high) ||
                            double.IsNaN(low) || double.IsInfinity(low) ||
                            double.IsNaN(close) || double.IsInfinity(close))
                            continue;

                        result.Add(new TradingChartPoint
                        {
                            Date = date,
                            Open = open,
                            High = high,
                            Low = low,
                            Close = close,
                            Volume = double.IsNaN(volume) || double.IsInfinity(volume) ? 0d : volume
                        });

                    }
                }
            }
            catch (Exception ex)
            {
                lastChartDataLoadError = $"خطا هنگام خواندن داده: {ex.Message}";
                return new List<TradingChartPoint>();
            }

            if (result.Count == 0)
            {
                var diagnosticFiles = (specificFiles ?? GetSymbolFiles(definition, symbol)).ToList();
                lastChartDataLoadError =
                    $"Files={diagnosticFiles.Count} [{string.Join(" | ", diagnosticFiles.Select(Path.GetFileName))}]; " +
                    $"Mappings: Date={dateColumn}, Time={timeColumn}, Open={openColumn}, High={highColumn}, Low={lowColumn}, Close={closeColumn}, Volume={volumeColumn}, Symbol={symbolColumn}; " +
                    $"Separator=[{definition.Separator}]; HasHeader={definition.HasHeader}; SymbolSource={definition.SymbolSource}; Calendar={definition.Calendar}; NoDateTime={definition.NoDateTime}";
            }

            var sortedResult = result.OrderBy(x => x.Date).ToList();
            return sortedResult;
        }


        private static bool TrySplitTradingLine(
            ReadOnlySpan<char> line,
            ReadOnlySpan<char> separator,
            Span<Range> columns,
            out int columnCount)
        {
            columnCount = 0;
            if (separator.IsEmpty || columns.IsEmpty)
                return false;

            // The common CSV case has a one-character separator. Span.IndexOf
            // uses an optimized search and avoids comparing the separator at
            // every character in every one of the millions of input rows.
            if (separator.Length == 1)
            {
                var start = 0;
                while (true)
                {
                    var relativeIndex = line[start..].IndexOf(separator[0]);
                    var end = relativeIndex < 0 ? line.Length : start + relativeIndex;

                    columns[columnCount] = new Range(start, end);
                    columnCount++;

                    if (relativeIndex < 0 || columnCount == columns.Length)
                        return true;

                    start = end + 1;
                }
            }

            var fieldStart = 0;
            for (var i = 0; i <= line.Length; i++)
            {
                var isSeparator = i == line.Length ||
                    (i + separator.Length <= line.Length &&
                     line.Slice(i, separator.Length).SequenceEqual(separator));

                if (!isSeparator)
                    continue;

                columns[columnCount] = new Range(fieldStart, i);
                columnCount++;

                if (columnCount == columns.Length || i == line.Length)
                    return true;

                i += separator.Length - 1;
                fieldStart = i + 1;
            }

            return true;
        }


        private static bool TryParseTradingNumber(ReadOnlySpan<char> value, out double number)
        {
            value = value.Trim();
            if (value.IsEmpty)
            {
                number = 0;
                return false;
            }

            Span<char> buffer = value.Length <= 256
                ? stackalloc char[value.Length]
                : new char[value.Length];
            var length = 0;

            foreach (var character in value)
            {
                if (character is ',' or '٬' or ' ')
                    continue;

                buffer[length++] = character is >= '۰' and <= '۹'
                    ? (char)('0' + character - '۰')
                    : character;
            }

            return double.TryParse(
                buffer[..length],
                NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture,
                out number);
        }

        private static bool TryParseChartDate(string value, PortfolioDefinition definition, out DateTime date)
        {
            date = default;
            var normalized = NormalizeTradingDigits(value).Trim();
            if (string.IsNullOrWhiteSpace(normalized))
                return false;

            var parts = normalized.Split(new[] { '/', '-', '.', '\\', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int year;
            int month;
            int day;

            if (parts.Length >= 3 &&
                int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out year) &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out month) &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out day))
            {
            }
            else
            {
                var digits = new string(normalized.Where(char.IsDigit).ToArray());
                if (digits.Length < 8)
                    return false;

                if (!int.TryParse(digits[..4], NumberStyles.Integer, CultureInfo.InvariantCulture, out year) ||
                    !int.TryParse(digits.Substring(4, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out month) ||
                    !int.TryParse(digits.Substring(6, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out day))
                    return false;
            }

            try
            {
                date = definition.Calendar == InputCalendar.Gregorian
                    ? new DateTime(year, month, day)
                    : new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0);
                return true;
            }
            catch
            {
                return false;
            }
        }


        private static bool TryParseChartTime(string value, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            var normalized = NormalizeTradingDigits(value).Trim();
            if (string.IsNullOrWhiteSpace(normalized))
                return false;

            if (TimeSpan.TryParse(normalized, CultureInfo.InvariantCulture, out time))
                return time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);

            var digits = new string(normalized.Where(char.IsDigit).ToArray());
            if (digits.Length < 4)
                return false;

            if (!int.TryParse(digits[..2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var hour) ||
                !int.TryParse(digits.Substring(2, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out var minute))
                return false;

            var second = 0;
            if (digits.Length >= 6 && !int.TryParse(digits.Substring(4, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out second))
                return false;

            if (hour is < 0 or > 23 || minute is < 0 or > 59 || second is < 0 or > 59)
                return false;

            time = new TimeSpan(hour, minute, second);
            return true;
        }

    }
}
