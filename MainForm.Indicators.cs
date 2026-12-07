namespace Trade.It
{
    public partial class MainForm
    {
        private TradingChartControl? indicatorContextChart;
        private static int onFuMoradiClickSequence;
        private int currentOnFuMoradiClickSequence;

        private static int indicatorMenuRuntimeInitializationCount;

        private void InitializeIndicatorMenuRuntime()
        {
            var initialization = System.Threading.Interlocked.Increment(ref indicatorMenuRuntimeInitializationCount);
            System.Diagnostics.Debug.WriteLine($"[OnFuMoradiInit] InitializeIndicatorMenuRuntime Count={initialization}, MainForm={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this)}, Thread={Environment.CurrentManagedThreadId}, Tick={Environment.TickCount64}, Stack={Environment.StackTrace}");
            indicatorBollingerMenuItem.Text = "Bollinger Bands";
            indicatorDonchianMenuItem.Text = "Donchian Channel";
            indicatorMaMenuItem.Click += (_, _) => AddMovingAverageToActiveChart();
            indicatorEmaMenuItem.Click += (_, _) => AddExponentialMovingAverageToActiveChart();
            indicatorIchimokuMenuItem.Click += (_, _) => AddIchimokuToActiveChart();
            indicatorRsiMenuItem.Click += (_, _) => AddRsiToActiveChart();
            indicatorMacdMenuItem.Click += (_, _) => AddMacdToActiveChart();
            indicatorStochasticMenuItem.Click += (_, _) => AddStochasticToActiveChart();
            indicatorStochasticRsiMenuItem.Click += (_, _) => AddStochasticRsiToActiveChart();
            indicatorAtrMenuItem.Click += (_, _) => AddAtrToActiveChart();
            indicatorAdxMenuItem.Click += (_, _) => AddAdxToActiveChart();
            indicatorBollingerMenuItem.Click += (_, _) => AddBollingerToActiveChart();
            indicatorObvMenuItem.Click += (_, _) => AddObvToActiveChart();
            indicatorVwapMenuItem.Click += (_, _) => AddVwapToActiveChart();
            indicatorDonchianMenuItem.Click += (_, _) => AddDonchianToActiveChart();
            indicatorAwesomeOscillatorMenuItem.Click += (_, _) => AddAwesomeOscillatorToActiveChart();
            indicatorOnFuMoradiMenuItem.MouseDown += (_, e) =>
            {
                System.Diagnostics.Debug.WriteLine($"[OnFuMoradiInput] MOUSE_DOWN Button={e.Button}, Clicks={e.Clicks}, X={e.X}, Y={e.Y}, MainForm={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this)}, Thread={Environment.CurrentManagedThreadId}, Tick={Environment.TickCount64}");
            };
            indicatorOnFuMoradiMenuItem.MouseUp += (_, e) =>
            {
                System.Diagnostics.Debug.WriteLine($"[OnFuMoradiInput] MOUSE_UP Button={e.Button}, Clicks={e.Clicks}, X={e.X}, Y={e.Y}, MainForm={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this)}, Thread={Environment.CurrentManagedThreadId}, Tick={Environment.TickCount64}");
            };
            indicatorOnFuMoradiMenuItem.DoubleClick += (_, _) =>
            {
                System.Diagnostics.Debug.WriteLine($"[OnFuMoradiInput] DOUBLE_CLICK MainForm={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this)}, Thread={Environment.CurrentManagedThreadId}, Tick={Environment.TickCount64}");
            };
            indicatorOnFuMoradiMenuItem.Click += (_, _) =>
            {
                var sequence = System.Threading.Interlocked.Increment(ref onFuMoradiClickSequence);
                currentOnFuMoradiClickSequence = sequence;
                System.Diagnostics.Debug.WriteLine($"[OnFuMoradiTrace] MENU_CLICK Seq={sequence}, MainForm={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this)}, Thread={Environment.CurrentManagedThreadId}, Tick={Environment.TickCount64}");
                AddOnFuMoradiToActiveChart();
            };
            indicatorClearMenuItem.Click += (_, _) => ClearOverlayIndicatorsFromActiveChart();
            indicatorClearLowerMenuItem.Click += (_, _) => ClearLowerPanelIndicatorsFromActiveChart();

            indicatorContextMenuStrip.Opening += IndicatorContextMenuStrip_Opening;
            indicatorDeleteMenuItem.Click += (_, _) => DeleteContextIndicator();
            indicatorSettingsMenuItem.Click += (_, _) => OpenIndicatorSettings();
        }

        private void AddMovingAverageToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddMovingAverage(21);
        }

        private void AddIchimokuToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddIchimoku();
        }

        private void AddRsiToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddRelativeStrengthIndex(13);
        }

        private void AddStochasticToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            chart.AddStochastic();
        }

        private void AddStochasticRsiToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            chart.AddStochasticRelativeStrengthIndex();
        }

        private void AddAtrToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddAverageTrueRange(13);
        }

        private void AddBollingerToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            chart.AddBollingerBands(21, 2.0);
        }

        private void AddObvToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            chart.AddOnBalanceVolume();
        }

        private void AddAwesomeOscillatorToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddAwesomeOscillator();
        }

        private void AddOnFuMoradiToActiveChart()
        {
            System.Diagnostics.Debug.WriteLine($"[OnFuMoradiTrace] ADD_HANDLER Seq={currentOnFuMoradiClickSequence}, MainForm={System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this)}, Thread={Environment.CurrentManagedThreadId}, Tick={Environment.TickCount64}");
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0 ||
                !string.IsNullOrWhiteSpace(chart.ChartTimeFrame))
            {
                MessageBox.Show(this, "OnFuMoradi فقط روی چارت معمولی نماد قابل استفاده است؛ در تحلیل چندتایم‌فریمی در دسترس نیست.",
                    "OnFuMoradi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.ToggleOnFuMoradi();
        }

        private void AddDonchianToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddDonchianChannel(21);
        }

        private void AddVwapToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            chart.AddVolumeWeightedAveragePrice();
        }

        private void AddAdxToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddAverageDirectionalIndex(13);
        }

        private void AddMacdToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddMovingAverageConvergenceDivergence();
        }

        private void AddExponentialMovingAverageToActiveChart()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "اندیکاتورها",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            chart.AddExponentialMovingAverage(21);
        }

        private void IndicatorContextMenuStrip_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            var source = indicatorContextMenuStrip.SourceControl;
            if (source is Button button && button.Tag is ChartIndicator indicatorFromButton &&
                button.Parent is TradingChartControl buttonChart)
            {
                indicatorContextChart = buttonChart;
                buttonChart.SelectIndicator(indicatorFromButton);
            }
            else
            {
                indicatorContextChart = source as TradingChartControl;
            }

            e.Cancel = indicatorContextChart == null ||
                       indicatorContextChart.SelectedIndicatorIndex < 0 ||
                       indicatorContextChart.SelectedIndicatorIndex >= indicatorContextChart.Indicators.Count;

            if (e.Cancel)
                return;

            var indicator = indicatorContextChart!.Indicators[indicatorContextChart.SelectedIndicatorIndex];
            indicatorSettingsMenuItem.Enabled = indicator.Type != ChartIndicatorType.VolumeWeightedAveragePrice &&
                                                indicator.Type != ChartIndicatorType.AwesomeOscillator;
        }

        private void OpenIndicatorSettings()
        {
            var chart = indicatorContextChart;
            if (chart == null)
                return;

            var index = chart.SelectedIndicatorIndex;
            if (index < 0 || index >= chart.Indicators.Count)
                return;

            if (chart.Indicators[index].Type == ChartIndicatorType.OnFuMoradi)
            {
                using var dialog = new OnFuMoradiSettingsForm(chart.Indicators[index]);
                if (dialog.ShowDialog(this) == DialogResult.OK &&
                    !chart.TryApplyOnFuMoradiManualSettings(
                        index,
                        dialog.TrendWeight,
                        dialog.MomentumWeight,
                        dialog.MeanReversionWeight,
                        dialog.VolatilityLimit,
                        dialog.WickPatternWeight,
                        dialog.ForecastCandleCount,
                        out var error))
                {
                    MessageBox.Show(this, $"ذخیره تنظیمات OnFuMoradi انجام نشد: {error}",
                        "OnFuMoradi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else if (chart.Indicators[index].Type == ChartIndicatorType.StochasticRelativeStrengthIndex)
            {
                using var dialog = new StochasticRsiSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    chart.ApplyStochasticRsiSettings(index, dialog.RsiPeriod, dialog.StochasticPeriod, dialog.KPeriod, dialog.DPeriod, dialog.ShowK, dialog.ShowD, dialog.Show20, dialog.Show80, dialog.KColor, dialog.DColor, dialog.C20Color, dialog.C80Color);
            }
            else if (chart.Indicators[index].Type == ChartIndicatorType.Stochastic)
            {
                using var dialog = new StochasticSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    chart.ApplyStochasticSettings(index, dialog.Period, dialog.KPeriod, dialog.DPeriod, dialog.ShowK, dialog.ShowD, dialog.Show20, dialog.Show80, dialog.KColor, dialog.DColor, dialog.C20Color, dialog.C80Color);
            }
            else             if (chart.Indicators[index].Type == ChartIndicatorType.MovingAverageConvergenceDivergence)
            {
                using var dialog = new MacdSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    chart.ApplyMacdSettings(
                        index,
                        dialog.FastPeriod,
                        dialog.SlowPeriod,
                        dialog.SignalPeriod,
                        dialog.ShowMacdLine,
                        dialog.ShowMacdSignal,
                        dialog.ShowMacdHistogram,
                        dialog.ShowMacdZero,
                        dialog.MacdLineColor,
                        dialog.MacdSignalColor,
                        dialog.MacdBullishHistogramColor,
                        dialog.MacdBearishHistogramColor,
                        dialog.MacdZeroColor);
                }
            }
            else if (chart.Indicators[index].Type == ChartIndicatorType.Ichimoku)
            {
                using var dialog = new IchimokuSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    chart.ApplyIchimokuSettings(
                        index,
                        dialog.TenkanPeriod,
                        dialog.KijunPeriod,
                        dialog.SpanBPeriod,
                        dialog.Displacement,
                        dialog.ShowTenkan,
                        dialog.ShowKijun,
                        dialog.ShowSpanA,
                        dialog.ShowSpanB,
                        dialog.ShowChikou,
                        dialog.ShowBullishCloud,
                        dialog.ShowBearishCloud,
                        dialog.TenkanColor,
                        dialog.KijunColor,
                        dialog.SpanAColor,
                        dialog.SpanBColor,
                        dialog.ChikouColor,
                        dialog.BullishCloudColor,
                        dialog.BearishCloudColor);
                }
            }
            else if (chart.Indicators[index].Type == ChartIndicatorType.BollingerBands)
            {
                using var dialog = new BollingerSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    chart.ApplyBollingerSettings(index, dialog.Period, dialog.StandardDeviation, dialog.ShowMiddle, dialog.ShowUpper, dialog.ShowLower, dialog.MiddleColor, dialog.UpperColor, dialog.LowerColor);
            }
            else if (chart.Indicators[index].Type == ChartIndicatorType.OnBalanceVolume)
            {
                using var dialog = new ObvSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    chart.ApplyObvSettings(index, dialog.ShowLine, dialog.ShowZero, dialog.LineColor, dialog.ZeroColor);
            }
            else if (chart.Indicators[index].Type == ChartIndicatorType.AverageDirectionalIndex)
            {
                using var dialog = new AdxSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    chart.ApplyAdxSettings(
                        index,
                        dialog.Period,
                        dialog.ShowAdxLine,
                        dialog.ShowAdxPlusDi,
                        dialog.ShowAdxMinusDi,
                        dialog.ShowAdx25,
                        dialog.AdxLineColor,
                        dialog.AdxPlusDiColor,
                        dialog.AdxMinusDiColor,
                        dialog.Adx25Color);
                }
            }
            else if (chart.Indicators[index].Type == ChartIndicatorType.RelativeStrengthIndex)
            {
                using var dialog = new RsiSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    chart.ApplyRsiSettings(
                        index,
                        dialog.Period,
                        dialog.ShowRsiLine,
                        dialog.ShowRsi30,
                        dialog.ShowRsi70,
                        dialog.RsiLineColor,
                        dialog.Rsi30Color,
                        dialog.Rsi70Color);
                }
            }
            else
            {
                using var dialog = new IndicatorSettingsForm(chart.Indicators[index], chart.Points.Count);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    chart.ApplyIndicatorSettings(index, dialog.Period, dialog.LineColor, dialog.BackgroundColor);
            }

            indicatorContextChart = null;
        }

        private void DeleteContextIndicator()
        {
            var chart = indicatorContextChart;
            if (chart == null)
                return;

            chart.RemoveIndicatorAt(chart.SelectedIndicatorIndex);
            indicatorContextChart = null;
        }

        private void SetContextIndicatorPeriod(int period)
        {
            var chart = indicatorContextChart;
            if (chart == null)
                return;

            chart.SetIndicatorPeriod(chart.SelectedIndicatorIndex, period);
            indicatorContextChart = null;
        }

        private void ClearOverlayIndicatorsFromActiveChart()
        {
            ConfirmAndClearIndicators(
                chart => chart.RemoveOverlayIndicators(),
                "اندیکاتورهای روی چارت حذف شوند؟",
                "حذف اندیکاتورهای روی چارت",
                chart => chart.Indicators.Any(x =>
                    x.Type == ChartIndicatorType.MovingAverage ||
                    x.Type == ChartIndicatorType.ExponentialMovingAverage ||
                    x.Type == ChartIndicatorType.Ichimoku ||
                    x.Type == ChartIndicatorType.BollingerBands ||
                    x.Type == ChartIndicatorType.VolumeWeightedAveragePrice ||
                    x.Type == ChartIndicatorType.DonchianChannel ||
                    x.Type == ChartIndicatorType.OnFuMoradi));
        }

        private void ClearLowerPanelIndicatorsFromActiveChart()
        {
            ConfirmAndClearIndicators(
                chart => chart.RemoveLowerPanelIndicators(),
                "اندیکاتورهای زیر چارت حذف شوند؟",
                "حذف اندیکاتورهای زیر چارت",
                chart => chart.Indicators.Any(x =>
                    x.Type == ChartIndicatorType.RelativeStrengthIndex ||
                    x.Type == ChartIndicatorType.MovingAverageConvergenceDivergence ||
                    x.Type == ChartIndicatorType.Stochastic ||
                    x.Type == ChartIndicatorType.StochasticRelativeStrengthIndex ||
                    x.Type == ChartIndicatorType.AverageTrueRange ||
                    x.Type == ChartIndicatorType.AverageDirectionalIndex ||
                    x.Type == ChartIndicatorType.OnBalanceVolume ||
                    x.Type == ChartIndicatorType.AwesomeOscillator));
        }

        private void ConfirmAndClearIndicators(
            Action<TradingChartControl> clearAction,
            string confirmationText,
            string title,
            Func<TradingChartControl, bool> hasIndicators)
        {
            var chart = GetActiveChart();
            if (chart == null || !hasIndicators(chart))
                return;

            var wasTopMost = TopMost;
            DialogResult result;

            try
            {
                TopMost = false;
                result = MessageBox.Show(
                    this,
                    confirmationText,
                    title,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
            }
            finally
            {
                TopMost = wasTopMost;
            }

            if (result == DialogResult.Yes)
                clearAction(chart);
        }
    }
}