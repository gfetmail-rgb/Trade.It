namespace Trade.It
{
    public partial class MainForm
    {
        private TabPage tabPageFilters4 = null!;
        private GroupBox aoFilterGroup4 = null!;
        private CheckBox aoFilterEnabled4 = null!;
        private CheckBox aoGreen4 = null!;
        private CheckBox aoRed4 = null!;
        private CheckBox aoAboveZero4 = null!;
        private CheckBox aoBelowZero4 = null!;
        private CheckBox aoCrossAboveZero4 = null!;
        private CheckBox aoCrossBelowZero4 = null!;
        private GroupBox macdFilterGroup4 = null!;
        private CheckBox macdFilterEnabled4 = null!;
        private CheckBox macdRising4 = null!;
        private CheckBox macdFalling4 = null!;
        private CheckBox macdAboveZero4 = null!;
        private CheckBox macdBelowZero4 = null!;
        private CheckBox macdCrossAboveZero4 = null!;
        private CheckBox macdCrossBelowZero4 = null!;
        private GroupBox ichimokuFilterGroup4 = null!;
        private CheckBox ichimokuFilterEnabled4 = null!;
        private CheckBox ichimokuPriceAboveCloud4 = null!;
        private CheckBox ichimokuPriceInsideCloud4 = null!;
        private CheckBox ichimokuPriceBelowCloud4 = null!;
        private CheckBox ichimokuPriceExitedCloudAbove4 = null!;
        private CheckBox ichimokuPriceExitedCloudBelow4 = null!;
        private CheckBox ichimokuPriceEnteredCloudFromAbove4 = null!;
        private CheckBox ichimokuPriceEnteredCloudFromBelow4 = null!;
        private CheckBox ichimokuPriceAboveKijun4 = null!;
        private CheckBox ichimokuPriceBelowKijun4 = null!;
        private CheckBox ichimokuBullishCloud4 = null!;
        private CheckBox ichimokuBearishCloud4 = null!;
        private CheckBox ichimokuFutureBullishCloud4 = null!;
        private CheckBox ichimokuFutureBearishCloud4 = null!;
        private CheckBox ichimokuTenkanAboveKijun4 = null!;
        private CheckBox ichimokuTenkanBelowKijun4 = null!;
        private GroupBox stochRsiFilterGroup4 = null!;
        private CheckBox stochRsiFilterEnabled4 = null!;
        private TextBox stochRsiRsiPeriod4 = null!;
        private TextBox stochRsiStochPeriod4 = null!;
        private TextBox stochRsiKSmoothing4 = null!;
        private TextBox stochRsiDSmoothing4 = null!;
        private CheckBox stochRsiAbove80_4 = null!;
        private CheckBox stochRsiBelow20_4 = null!;
        private CheckBox stochRsiBetween20And80_4 = null!;
        private CheckBox stochRsiKAboveD4 = null!;
        private CheckBox stochRsiKBelowD4 = null!;
        private CheckBox stochRsiBullishCross4 = null!;
        private CheckBox stochRsiBearishCross4 = null!;
        private CheckBox stochRsiBullishCrossBelow20_4 = null!;
        private CheckBox stochRsiBearishCrossAbove80_4 = null!;
        private Button aoApplyButton4 = null!;
        private Button aoClearButton4 = null!;
        private Button macdApplyButton4 = null!;
        private Button macdClearButton4 = null!;
        private Button ichimokuApplyButton4 = null!;
        private Button ichimokuClearButton4 = null!;
        private Button stochRsiApplyButton4 = null!;
        private Button stochRsiClearButton4 = null!;

        private void UpdateFilter4GroupControlAvailability()
        {
            ConfigureFilter4GroupControls(aoFilterGroup4, aoApplyButton4, aoClearButton4, filter4GroupApplied[0]);
            ConfigureFilter4GroupControls(macdFilterGroup4, macdApplyButton4, macdClearButton4, filter4GroupApplied[1]);
            ConfigureFilter4GroupControls(ichimokuFilterGroup4, ichimokuApplyButton4, ichimokuClearButton4, filter4GroupApplied[2]);
            ConfigureFilter4GroupControls(stochRsiFilterGroup4, stochRsiApplyButton4, stochRsiClearButton4, filter4GroupApplied[3]);
        }

        private static void ConfigureFilter4GroupControls(
            GroupBox group, Button applyButton, Button clearButton, bool isApplied)
        {
            var canEdit = group.Enabled && !isApplied;
            foreach (Control control in group.Controls)
            {
                if (ReferenceEquals(control, applyButton) || ReferenceEquals(control, clearButton))
                    control.Enabled = group.Enabled;
                else
                    control.Enabled = canEdit;
            }

            applyButton.Text = "تایید";
        }

        private void ApplyFilter4Group(int filterIndex)
        {
            if (filterIndex < 0 || filterIndex >= filter4GroupApplied.Length ||
                !ValidateFilter4Group(filterIndex))
                return;

            ClearDisplayedChartIfAny();
            switch (filterIndex)
            {
                case 0: aoFilterEnabled4.Checked = true; break;
                case 1: macdFilterEnabled4.Checked = true; break;
                case 2: ichimokuFilterEnabled4.Checked = true; break;
                case 3: stochRsiFilterEnabled4.Checked = true; break;
            }
            filter4GroupApplied[filterIndex] = true;
            ApplyTradingStatusFilterWithWaitCursor();
            UpdateFilterControlAvailability();
        }

        private bool ValidateFilter4Group(int filterIndex)
        {
            bool hasConditions;
            string groupName;
            Control focusControl;

            switch (filterIndex)
            {
                case 0:
                    hasConditions = aoGreen4.Checked || aoRed4.Checked || aoAboveZero4.Checked || aoBelowZero4.Checked ||
                        aoCrossAboveZero4.Checked || aoCrossBelowZero4.Checked;
                    groupName = "AO";
                    focusControl = aoGreen4;
                    break;
                case 1:
                    hasConditions = macdRising4.Checked || macdFalling4.Checked ||
                        macdAboveZero4.Checked || macdBelowZero4.Checked ||
                        macdCrossAboveZero4.Checked || macdCrossBelowZero4.Checked;
                    groupName = "MACD";
                    focusControl = macdRising4;
                    break;
                case 2:
                    hasConditions = ichimokuPriceAboveCloud4.Checked || ichimokuPriceInsideCloud4.Checked ||
                        ichimokuPriceBelowCloud4.Checked || ichimokuPriceExitedCloudAbove4.Checked ||
                        ichimokuPriceExitedCloudBelow4.Checked ||
                        ichimokuPriceEnteredCloudFromAbove4.Checked ||
                        ichimokuPriceEnteredCloudFromBelow4.Checked || ichimokuPriceAboveKijun4.Checked ||
                        ichimokuPriceBelowKijun4.Checked || ichimokuBullishCloud4.Checked ||
                        ichimokuBearishCloud4.Checked || ichimokuFutureBullishCloud4.Checked ||
                        ichimokuFutureBearishCloud4.Checked || ichimokuTenkanAboveKijun4.Checked ||
                        ichimokuTenkanBelowKijun4.Checked;
                    groupName = "Ichimoku";
                    focusControl = ichimokuPriceAboveCloud4;
                    break;
                case 3:
                    hasConditions = stochRsiAbove80_4.Checked || stochRsiBelow20_4.Checked ||
                        stochRsiBetween20And80_4.Checked || stochRsiKAboveD4.Checked ||
                        stochRsiKBelowD4.Checked || stochRsiBullishCross4.Checked ||
                        stochRsiBearishCross4.Checked || stochRsiBullishCrossBelow20_4.Checked ||
                        stochRsiBearishCrossAbove80_4.Checked;
                    groupName = "Stochastic RSI";
                    focusControl = stochRsiAbove80_4;
                    break;
                default:
                    return false;
            }

            if (!hasConditions)
            {
                MessageBox.Show(this, $"در فیلتر {groupName} هیچ شرطی انتخاب نشده است.",
                    "فیلتر ناقص", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                focusControl.Focus();
                return false;
            }

            if (filterIndex == 3 && !ValidateStochRsiInputs4())
                return false;

            return true;
        }

        private void ClearFilter4Group(int filterIndex)
        {
            if (filterIndex < 0 || filterIndex >= filter4GroupApplied.Length)
                return;

            ClearDisplayedChartIfAny();
            resettingFilters = true;
            try
            {
                switch (filterIndex)
                {
                    case 0:
                        aoFilterEnabled4.Checked = false;
                        aoGreen4.Checked = false;
                        aoRed4.Checked = false;
                        aoAboveZero4.Checked = false;
                        aoBelowZero4.Checked = false;
                        aoCrossAboveZero4.Checked = false;
                        aoCrossBelowZero4.Checked = false;
                        break;
                    case 1:
                        ClearMacdControls4();
                        break;
                    case 2:
                        ClearIchimokuControls4();
                        break;
                    case 3:
                        ClearStochRsiControls4();
                        break;
                }
            }
            finally
            {
                resettingFilters = false;
            }

            filter4GroupApplied[filterIndex] = false;
            UpdateFilterControlAvailability();
            ApplyTradingStatusFilterWithWaitCursor();
        }

        private void ClearMacdControls4()
        {
            macdFilterEnabled4.Checked = false;
            macdRising4.Checked = false;
            macdFalling4.Checked = false;
            macdAboveZero4.Checked = false;
            macdBelowZero4.Checked = false;
            macdCrossAboveZero4.Checked = false;
            macdCrossBelowZero4.Checked = false;
        }

        private void ClearStochRsiControls4()
        {
            stochRsiFilterEnabled4.Checked = false;
            stochRsiAbove80_4.Checked = false;
            stochRsiBelow20_4.Checked = false;
            stochRsiBetween20And80_4.Checked = false;
            stochRsiKAboveD4.Checked = false;
            stochRsiKBelowD4.Checked = false;
            stochRsiBullishCross4.Checked = false;
            stochRsiBearishCross4.Checked = false;
            stochRsiBullishCrossBelow20_4.Checked = false;
            stochRsiBearishCrossAbove80_4.Checked = false;
        }

        private void ClearIchimokuControls4()
        {
            ichimokuFilterEnabled4.Checked = false;
            ichimokuPriceAboveCloud4.Checked = false;
            ichimokuPriceInsideCloud4.Checked = false;
            ichimokuPriceBelowCloud4.Checked = false;
            ichimokuPriceExitedCloudAbove4.Checked = false;
            ichimokuPriceExitedCloudBelow4.Checked = false;
            ichimokuPriceEnteredCloudFromAbove4.Checked = false;
            ichimokuPriceEnteredCloudFromBelow4.Checked = false;
            ichimokuPriceAboveKijun4.Checked = false;
            ichimokuPriceBelowKijun4.Checked = false;
            ichimokuBullishCloud4.Checked = false;
            ichimokuBearishCloud4.Checked = false;
            ichimokuFutureBullishCloud4.Checked = false;
            ichimokuFutureBearishCloud4.Checked = false;
            ichimokuTenkanAboveKijun4.Checked = false;
            ichimokuTenkanBelowKijun4.Checked = false;
        }

        private IEnumerable<string> ApplyFilters4(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext context)
        {
            if (!aoFilterEnabled4.Checked || (!aoGreen4.Checked && !aoRed4.Checked &&
                !aoAboveZero4.Checked && !aoBelowZero4.Checked &&
                !aoCrossAboveZero4.Checked && !aoCrossBelowZero4.Checked))
                return symbols;

            var highColumn = GetMappingColumn(definition, "بیشترین");
            var lowColumn = GetMappingColumn(definition, "کمترین");
            if (highColumn <= 0 || lowColumn <= 0)
                return Enumerable.Empty<string>();

            return symbols.Where(symbol =>
            {
                List<string[]> rows;
                try { rows = context.GetRows(symbol); }
                catch { return false; }

                if (rows == null || rows.Count < 35)
                    return false;

                var medianPrices = new double[rows.Count];
                for (var i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (highColumn > row.Length || lowColumn > row.Length ||
                        !TryParseTradingNumber(row[highColumn - 1], out var high) ||
                        !TryParseTradingNumber(row[lowColumn - 1], out var low) ||
                        !double.IsFinite(high) || !double.IsFinite(low) || high < low)
                        return false;

                    medianPrices[i] = (high + low) / 2.0;
                }

                var currentIndex = medianPrices.Length - 1;
                if (!TryCalculateAoAt(medianPrices, currentIndex, out var currentAo) ||
                    !TryCalculateAoAt(medianPrices, currentIndex - 1, out var previousAo))
                    return false;

                if (aoGreen4.Checked && currentAo <= previousAo)
                    return false;
                if (aoRed4.Checked && currentAo >= previousAo)
                    return false;
                if (aoAboveZero4.Checked && currentAo <= 0)
                    return false;
                if (aoBelowZero4.Checked && currentAo >= 0)
                    return false;
                if (aoCrossAboveZero4.Checked && !(previousAo < 0 && currentAo > 0))
                    return false;
                if (aoCrossBelowZero4.Checked && !(previousAo > 0 && currentAo < 0))
                    return false;

                return true;
            });
        }

        private IEnumerable<string> ApplyMacdFilters4(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext context)
        {
            if (!macdFilterEnabled4.Checked || (!macdRising4.Checked && !macdFalling4.Checked &&
                !macdAboveZero4.Checked && !macdBelowZero4.Checked &&
                !macdCrossAboveZero4.Checked && !macdCrossBelowZero4.Checked))
                return symbols;

            var closeColumn = GetMappingColumn(definition, "آخرین");
            if (closeColumn <= 0)
                return Enumerable.Empty<string>();

            return symbols.Where(symbol =>
            {
                List<string[]> rows;
                try { rows = context.GetRows(symbol); }
                catch { return false; }

                // MACD(12,26,9): current and previous histogram bars.
                if (rows == null || rows.Count < 35)
                    return false;

                var closes = new double[rows.Count];
                for (var i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (closeColumn > row.Length ||
                        !TryParseTradingNumber(row[closeColumn - 1], out var close) ||
                        !double.IsFinite(close))
                        return false;

                    closes[i] = close;
                }

                if (!TryCalculateMacdLatestAndPrevious(
                    closes,
                    out var currentHistogram,
                    out var previousHistogram))
                    return false;

                if (macdRising4.Checked && currentHistogram <= previousHistogram)
                    return false;
                if (macdFalling4.Checked && currentHistogram >= previousHistogram)
                    return false;
                if (macdAboveZero4.Checked && currentHistogram <= 0)
                    return false;
                if (macdBelowZero4.Checked && currentHistogram >= 0)
                    return false;
                if (macdCrossAboveZero4.Checked && !(previousHistogram < 0 && currentHistogram > 0))
                    return false;
                if (macdCrossBelowZero4.Checked && !(previousHistogram > 0 && currentHistogram < 0))
                    return false;

                return true;
            });
        }

        private IEnumerable<string> ApplyIchimokuFilters4(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext context)
        {
            if (!ichimokuFilterEnabled4.Checked || (!ichimokuPriceAboveCloud4.Checked &&
                !ichimokuPriceInsideCloud4.Checked &&
                !ichimokuPriceBelowCloud4.Checked &&
                !ichimokuPriceExitedCloudAbove4.Checked &&
                !ichimokuPriceExitedCloudBelow4.Checked &&
                !ichimokuPriceEnteredCloudFromAbove4.Checked &&
                !ichimokuPriceEnteredCloudFromBelow4.Checked &&
                !ichimokuPriceAboveKijun4.Checked &&
                !ichimokuPriceBelowKijun4.Checked &&
                !ichimokuBullishCloud4.Checked &&
                !ichimokuBearishCloud4.Checked &&
                !ichimokuFutureBullishCloud4.Checked &&
                !ichimokuFutureBearishCloud4.Checked &&
                !ichimokuTenkanAboveKijun4.Checked &&
                !ichimokuTenkanBelowKijun4.Checked))
                return symbols;

            var closeColumn = GetMappingColumn(definition, "آخرین");
            var highColumn = GetMappingColumn(definition, "بیشترین");
            var lowColumn = GetMappingColumn(definition, "کمترین");
            if (closeColumn <= 0 || highColumn <= 0 || lowColumn <= 0)
                return Enumerable.Empty<string>();

            return symbols.Where(symbol =>
            {
                List<string[]> rows;
                try { rows = context.GetRows(symbol); }
                catch { return false; }

                if (rows == null || !TryCalculateIchimokuLatest(
                    rows, highColumn, lowColumn, closeColumn,
                    out var close, out var tenkan, out var kijun,
                    out var currentSpanA, out var currentSpanB,
                    out var futureSpanA, out var futureSpanB,
                    out var previousClose, out var previousSpanA, out var previousSpanB))
                    return false;

                var cloudTop = Math.Max(currentSpanA, currentSpanB);
                var cloudBottom = Math.Min(currentSpanA, currentSpanB);

                if (ichimokuPriceAboveCloud4.Checked && close <= cloudTop)
                    return false;
                if (ichimokuPriceInsideCloud4.Checked &&
                    (close < cloudBottom || close > cloudTop))
                    return false;
                if (ichimokuPriceBelowCloud4.Checked && close >= cloudBottom)
                    return false;
                if (ichimokuPriceExitedCloudAbove4.Checked &&
                    (!double.IsFinite(previousClose) || !double.IsFinite(previousSpanA) ||
                     !double.IsFinite(previousSpanB) ||
                     previousClose < Math.Min(previousSpanA, previousSpanB) ||
                     previousClose > Math.Max(previousSpanA, previousSpanB) || close <= cloudTop))
                    return false;
                if (ichimokuPriceExitedCloudBelow4.Checked &&
                    (!double.IsFinite(previousClose) || !double.IsFinite(previousSpanA) ||
                     !double.IsFinite(previousSpanB) ||
                     previousClose < Math.Min(previousSpanA, previousSpanB) ||
                     previousClose > Math.Max(previousSpanA, previousSpanB) || close >= cloudBottom))
                    return false;
                if (ichimokuPriceEnteredCloudFromAbove4.Checked &&
                    (!double.IsFinite(previousClose) || !double.IsFinite(previousSpanA) ||
                     !double.IsFinite(previousSpanB) ||
                     previousClose <= Math.Max(previousSpanA, previousSpanB) ||
                     close < cloudBottom || close > cloudTop))
                    return false;
                if (ichimokuPriceEnteredCloudFromBelow4.Checked &&
                    (!double.IsFinite(previousClose) || !double.IsFinite(previousSpanA) ||
                     !double.IsFinite(previousSpanB) ||
                     previousClose >= Math.Min(previousSpanA, previousSpanB) ||
                     close < cloudBottom || close > cloudTop))
                    return false;
                if (ichimokuPriceAboveKijun4.Checked && close <= kijun)
                    return false;
                if (ichimokuPriceBelowKijun4.Checked && close >= kijun)
                    return false;
                if (ichimokuBullishCloud4.Checked && currentSpanA <= currentSpanB)
                    return false;
                if (ichimokuBearishCloud4.Checked && currentSpanA >= currentSpanB)
                    return false;
                if (ichimokuFutureBullishCloud4.Checked && futureSpanA <= futureSpanB)
                    return false;
                if (ichimokuFutureBearishCloud4.Checked && futureSpanA >= futureSpanB)
                    return false;
                if (ichimokuTenkanAboveKijun4.Checked && tenkan <= kijun)
                    return false;
                if (ichimokuTenkanBelowKijun4.Checked && tenkan >= kijun)
                    return false;

                return true;
            });
        }

        private static bool TryCalculateIchimokuLatest(
            List<string[]> rows,
            int highColumn,
            int lowColumn,
            int closeColumn,
            out double close,
            out double tenkan,
            out double kijun,
            out double currentSenkouA,
            out double currentSenkouB,
            out double futureSenkouA,
            out double futureSenkouB,
            out double previousClose,
            out double previousSenkouA,
            out double previousSenkouB)
        {
            close = tenkan = kijun = currentSenkouA = currentSenkouB =
                futureSenkouA = futureSenkouB = 0;
            previousClose = previousSenkouA = previousSenkouB = double.NaN;

            // Standard Ichimoku periods: Tenkan 9, Kijun 26, Senkou B 52.
            // The cloud visible at the current candle was calculated 26 candles earlier.
            const int displacement = 26;
            if (rows == null || rows.Count < 78 ||
                highColumn <= 0 || lowColumn <= 0 || closeColumn <= 0)
                return false;

            var highs = new double[rows.Count];
            var lows = new double[rows.Count];
            var closes = new double[rows.Count];

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (highColumn > row.Length || lowColumn > row.Length ||
                    closeColumn > row.Length ||
                    !TryParseTradingNumber(row[highColumn - 1], out highs[i]) ||
                    !TryParseTradingNumber(row[lowColumn - 1], out lows[i]) ||
                    !TryParseTradingNumber(row[closeColumn - 1], out closes[i]) ||
                    !double.IsFinite(highs[i]) || !double.IsFinite(lows[i]) ||
                    !double.IsFinite(closes[i]) || highs[i] < lows[i])
                    return false;
            }

            var current = rows.Count - 1;
            var cloudSourceIndex = current - displacement;

            close = closes[current];

            if (!TryIchimokuMidpoint(highs, lows, current, 9, out tenkan) ||
                !TryIchimokuMidpoint(highs, lows, current, 26, out kijun) ||
                !TryIchimokuMidpoint(highs, lows, cloudSourceIndex, 9, out var cloudTenkan) ||
                !TryIchimokuMidpoint(highs, lows, cloudSourceIndex, 26, out var cloudKijun) ||
                !TryIchimokuMidpoint(highs, lows, cloudSourceIndex, 52, out currentSenkouB) ||
                !TryIchimokuMidpoint(highs, lows, current, 52, out futureSenkouB))
                return false;

            currentSenkouA = (cloudTenkan + cloudKijun) / 2.0;
            futureSenkouA = (tenkan + kijun) / 2.0;

            // Cloud boundaries and closing price on the preceding candle.
            if (current >= displacement + 52)
            {
                var previousCloudSourceIndex = current - 1 - displacement;
                if (TryIchimokuMidpoint(highs, lows, previousCloudSourceIndex, 9, out var previousCloudTenkan) &&
                    TryIchimokuMidpoint(highs, lows, previousCloudSourceIndex, 26, out var previousCloudKijun) &&
                    TryIchimokuMidpoint(highs, lows, previousCloudSourceIndex, 52, out previousSenkouB))
                {
                    previousClose = closes[current - 1];
                    previousSenkouA = (previousCloudTenkan + previousCloudKijun) / 2.0;
                }
            }

            return double.IsFinite(close) &&
                   double.IsFinite(tenkan) &&
                   double.IsFinite(kijun) &&
                   double.IsFinite(currentSenkouA) &&
                   double.IsFinite(currentSenkouB) &&
                   double.IsFinite(futureSenkouA) &&
                   double.IsFinite(futureSenkouB);
        }

        private static bool TryIchimokuMidpoint(
            double[] highs, double[] lows, int endIndex, int period, out double midpoint)
        {
            midpoint = 0;
            var startIndex = endIndex - period + 1;
            if (period <= 0 || startIndex < 0 || endIndex >= highs.Length ||
                highs.Length != lows.Length)
                return false;

            var highest = double.NegativeInfinity;
            var lowest = double.PositiveInfinity;
            for (var i = startIndex; i <= endIndex; i++)
            {
                highest = Math.Max(highest, highs[i]);
                lowest = Math.Min(lowest, lows[i]);
            }

            midpoint = (highest + lowest) / 2.0;
            return double.IsFinite(midpoint);
        }

        private static bool TryCalculateAoAt(double[] medianPrices, int index, out double value)
        {
            value = 0;
            const int fastPeriod = 5;
            const int slowPeriod = 34;
            if (index < slowPeriod - 1 || index >= medianPrices.Length)
                return false;

            var fastSum = 0.0;
            for (var i = index - fastPeriod + 1; i <= index; i++)
                fastSum += medianPrices[i];

            var slowSum = 0.0;
            for (var i = index - slowPeriod + 1; i <= index; i++)
                slowSum += medianPrices[i];

            value = fastSum / fastPeriod - slowSum / slowPeriod;
            return double.IsFinite(value);
        }

        private static bool TryCalculateMacdLatestAndPrevious(
            double[] closes,
            out double currentHistogram,
            out double previousHistogram)
        {
            currentHistogram = 0;
            previousHistogram = 0;

            const int fastPeriod = 12;
            const int slowPeriod = 26;
            const int signalPeriod = 9;

            if (closes == null || closes.Length < slowPeriod + signalPeriod)
                return false;

            var fastEma = CalculateMacdEmaSeries(closes, fastPeriod);
            var slowEma = CalculateMacdEmaSeries(closes, slowPeriod);
            var macdLine = Enumerable.Repeat(double.NaN, closes.Length).ToArray();

            for (var i = 0; i < closes.Length; i++)
            {
                if (double.IsFinite(fastEma[i]) && double.IsFinite(slowEma[i]))
                    macdLine[i] = fastEma[i] - slowEma[i];
            }

            var signalLine = CalculateMacdEmaSeries(macdLine, signalPeriod);
            var currentIndex = closes.Length - 1;
            var previousIndex = currentIndex - 1;

            if (previousIndex < 0 ||
                !double.IsFinite(macdLine[currentIndex]) ||
                !double.IsFinite(signalLine[currentIndex]) ||
                !double.IsFinite(macdLine[previousIndex]) ||
                !double.IsFinite(signalLine[previousIndex]))
                return false;

            currentHistogram = macdLine[currentIndex] - signalLine[currentIndex];
            previousHistogram = macdLine[previousIndex] - signalLine[previousIndex];

            return double.IsFinite(currentHistogram) &&
                   double.IsFinite(previousHistogram);
        }

        // EMA initialization: first-period SMA, followed by standard EMA smoothing.
        private static double[] CalculateMacdEmaSeries(double[] source, int period)
        {
            var result = Enumerable.Repeat(double.NaN, source.Length).ToArray();
            if (period <= 0 || source.Length < period)
                return result;

            var firstValid = Array.FindIndex(source, double.IsFinite);
            if (firstValid < 0 || firstValid + period > source.Length)
                return result;

            var sum = 0.0;
            for (var i = firstValid; i < firstValid + period; i++)
            {
                if (!double.IsFinite(source[i]))
                    return result;

                sum += source[i];
            }

            var ema = sum / period;
            result[firstValid + period - 1] = ema;
            var multiplier = 2.0 / (period + 1.0);

            for (var i = firstValid + period; i < source.Length; i++)
            {
                if (!double.IsFinite(source[i]))
                    continue;

                ema = ((source[i] - ema) * multiplier) + ema;
                result[i] = ema;
            }

            return result;
        }

        private bool ValidateStochRsiInputs4()
        {
            var hasConditions = stochRsiFilterEnabled4.Checked && (stochRsiAbove80_4.Checked || stochRsiBelow20_4.Checked ||
                stochRsiBetween20And80_4.Checked || stochRsiKAboveD4.Checked ||
                stochRsiKBelowD4.Checked || stochRsiBullishCross4.Checked ||
                stochRsiBearishCross4.Checked || stochRsiBullishCrossBelow20_4.Checked ||
                stochRsiBearishCrossAbove80_4.Checked);
            if (!hasConditions || TryGetStochRsiParameters4(out _, out _, out _, out _))
                return true;
            MessageBox.Show(this, "پارامترهای Stochastic RSI باید عدد صحیح مثبت باشند (حداکثر 500).",
                "پارامتر نامعتبر", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            stochRsiRsiPeriod4.Focus();
            return false;
        }

        private bool TryGetStochRsiParameters4(
            out int rsiPeriod, out int stochPeriod, out int kSmoothing, out int dSmoothing)
        {
            rsiPeriod = stochPeriod = kSmoothing = dSmoothing = 0;
            return TryParsePositiveParameter4(stochRsiRsiPeriod4.Text, out rsiPeriod) &&
                   TryParsePositiveParameter4(stochRsiStochPeriod4.Text, out stochPeriod) &&
                   TryParsePositiveParameter4(stochRsiKSmoothing4.Text, out kSmoothing) &&
                   TryParsePositiveParameter4(stochRsiDSmoothing4.Text, out dSmoothing);
        }

        private static bool TryParsePositiveParameter4(string? text, out int value)
        {
            return int.TryParse(NormalizeTradingDigits(text ?? string.Empty).Trim(),
                System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out value) && value >= 1 && value <= 500;
        }

        private IEnumerable<string> ApplyStochRsiFilters4(
            IEnumerable<string> symbols, PortfolioDefinition definition, FilterRunContext context)
        {
            if (!stochRsiFilterEnabled4.Checked || (!stochRsiAbove80_4.Checked && !stochRsiBelow20_4.Checked &&
                !stochRsiBetween20And80_4.Checked && !stochRsiKAboveD4.Checked &&
                !stochRsiKBelowD4.Checked && !stochRsiBullishCross4.Checked &&
                !stochRsiBearishCross4.Checked && !stochRsiBullishCrossBelow20_4.Checked &&
                !stochRsiBearishCrossAbove80_4.Checked))
                return symbols;
            if (!TryGetStochRsiParameters4(out var rsiPeriod, out var stochPeriod,
                out var kSmoothing, out var dSmoothing))
                return Enumerable.Empty<string>();
            var closeColumn = GetMappingColumn(definition, "آخرین");
            if (closeColumn <= 0) return Enumerable.Empty<string>();

            return symbols.Where(symbol =>
            {
                List<string[]> rows;
                try { rows = context.GetRows(symbol); } catch { return false; }
                if (rows == null || rows.Count < rsiPeriod + stochPeriod + kSmoothing + dSmoothing + 2)
                    return false;
                var closes = new double[rows.Count];
                for (var i = 0; i < rows.Count; i++)
                {
                    if (closeColumn > rows[i].Length ||
                        !TryParseTradingNumber(rows[i][closeColumn - 1], out closes[i]) ||
                        !double.IsFinite(closes[i]) || closes[i] <= 0)
                        return false;
                }
                if (!TryCalculateStochRsiLatest4(closes, rsiPeriod, stochPeriod, kSmoothing, dSmoothing,
                    out var currentK, out var currentD, out var previousK, out var previousD))
                    return false;
                if (stochRsiAbove80_4.Checked && currentK <= 80) return false;
                if (stochRsiBelow20_4.Checked && currentK >= 20) return false;
                if (stochRsiBetween20And80_4.Checked && (currentK <= 20 || currentK >= 80)) return false;
                if (stochRsiKAboveD4.Checked && currentK <= currentD) return false;
                if (stochRsiKBelowD4.Checked && currentK >= currentD) return false;
                var bullishCross = previousK <= previousD && currentK > currentD;
                var bearishCross = previousK >= previousD && currentK < currentD;
                if (stochRsiBullishCross4.Checked && !bullishCross) return false;
                if (stochRsiBearishCross4.Checked && !bearishCross) return false;
                if (stochRsiBullishCrossBelow20_4.Checked &&
                    !(bullishCross && currentK < 20 && currentD < 20)) return false;
                if (stochRsiBearishCrossAbove80_4.Checked &&
                    !(bearishCross && currentK > 80 && currentD > 80)) return false;
                return true;
            });
        }

        private static bool TryCalculateStochRsiLatest4(
            double[] closes, int rsiPeriod, int stochPeriod, int kSmoothing, int dSmoothing,
            out double currentK, out double currentD, out double previousK, out double previousD)
        {
            currentK = currentD = previousK = previousD = 0;
            if (closes == null || rsiPeriod < 1 || stochPeriod < 1 || kSmoothing < 1 || dSmoothing < 1 ||
                closes.Length <= rsiPeriod) return false;
            var rsi = new double[closes.Length];
            Array.Fill(rsi, double.NaN);
            var gain = 0.0; var loss = 0.0;
            for (var i = 1; i <= rsiPeriod; i++)
            {
                var change = closes[i] - closes[i - 1];
                if (change >= 0) gain += change; else loss -= change;
            }
            var avgGain = gain / rsiPeriod;
            var avgLoss = loss / rsiPeriod;
            rsi[rsiPeriod] = CalculateRsiValue4(avgGain, avgLoss);
            for (var i = rsiPeriod + 1; i < closes.Length; i++)
            {
                var change = closes[i] - closes[i - 1];
                avgGain = (avgGain * (rsiPeriod - 1) + Math.Max(change, 0)) / rsiPeriod;
                avgLoss = (avgLoss * (rsiPeriod - 1) + Math.Max(-change, 0)) / rsiPeriod;
                rsi[i] = CalculateRsiValue4(avgGain, avgLoss);
            }
            var raw = new double[closes.Length];
            Array.Fill(raw, double.NaN);
            for (var i = rsiPeriod + stochPeriod - 1; i < closes.Length; i++)
            {
                var min = double.PositiveInfinity; var max = double.NegativeInfinity;
                for (var j = i - stochPeriod + 1; j <= i; j++)
                {
                    if (!double.IsFinite(rsi[j])) return false;
                    min = Math.Min(min, rsi[j]); max = Math.Max(max, rsi[j]);
                }
                raw[i] = max - min <= 1e-12 ? 50.0 : (rsi[i] - min) / (max - min) * 100.0;
            }
            var k = new double[closes.Length]; Array.Fill(k, double.NaN);
            for (var i = 0; i < raw.Length; i++)
            {
                var start = i - kSmoothing + 1;
                if (start < 0) continue;
                var sum = 0.0; var valid = true;
                for (var j = start; j <= i; j++)
                { if (!double.IsFinite(raw[j])) { valid = false; break; } sum += raw[j]; }
                if (valid) k[i] = sum / kSmoothing;
            }
            var d = new double[closes.Length]; Array.Fill(d, double.NaN);
            for (var i = 0; i < k.Length; i++)
            {
                var start = i - dSmoothing + 1;
                if (start < 0) continue;
                var sum = 0.0; var valid = true;
                for (var j = start; j <= i; j++)
                { if (!double.IsFinite(k[j])) { valid = false; break; } sum += k[j]; }
                if (valid) d[i] = sum / dSmoothing;
            }
            var last = closes.Length - 1;
            if (last < 1 || !double.IsFinite(k[last]) || !double.IsFinite(d[last]) ||
                !double.IsFinite(k[last - 1]) || !double.IsFinite(d[last - 1])) return false;
            currentK = k[last]; currentD = d[last]; previousK = k[last - 1]; previousD = d[last - 1];
            return true;
        }

        private static double CalculateRsiValue4(double averageGain, double averageLoss)
        {
            if (averageGain <= 0 && averageLoss <= 0) return 50;
            if (averageLoss <= 0) return 100;
            if (averageGain <= 0) return 0;
            var rs = averageGain / averageLoss;
            return 100.0 - 100.0 / (1.0 + rs);
        }

    }
}