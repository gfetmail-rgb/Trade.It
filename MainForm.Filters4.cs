namespace Trade.It
{
    public partial class MainForm
    {
        private TabPage tabPageFilters4 = null!;
        private GroupBox aoFilterGroup4 = null!;
        private CheckBox aoGreen4 = null!;
        private CheckBox aoRed4 = null!;
        private CheckBox aoAboveZero4 = null!;
        private CheckBox aoBelowZero4 = null!;
        private GroupBox macdFilterGroup4 = null!;
        private CheckBox macdRising4 = null!;
        private CheckBox macdFalling4 = null!;
        private CheckBox macdAboveZero4 = null!;
        private CheckBox macdBelowZero4 = null!;
        private GroupBox ichimokuFilterGroup4 = null!;
        private CheckBox ichimokuPriceAboveCloud4 = null!;
        private CheckBox ichimokuPriceInsideCloud4 = null!;
        private CheckBox ichimokuPriceBelowCloud4 = null!;
        private CheckBox ichimokuPriceAboveKijun4 = null!;
        private CheckBox ichimokuPriceBelowKijun4 = null!;
        private CheckBox ichimokuBullishCloud4 = null!;
        private CheckBox ichimokuBearishCloud4 = null!;
        private CheckBox ichimokuFutureBullishCloud4 = null!;
        private CheckBox ichimokuFutureBearishCloud4 = null!;
        private CheckBox ichimokuTenkanAboveKijun4 = null!;
        private CheckBox ichimokuTenkanBelowKijun4 = null!;
        private Button filterApplyButton4 = null!;
        private Button clearFiltersButton4 = null!;

        private void ClearFiltersButton4_Click(object? sender, EventArgs e)
        {
            if (filters4Applied)
                return;

            aoGreen4.Checked = false;
            aoRed4.Checked = false;
            aoAboveZero4.Checked = false;
            aoBelowZero4.Checked = false;
            ClearMacdControls4();
            ClearIchimokuControls4();

            ApplyTradingStatusFilterWithWaitCursor();
            UpdateFilterControlAvailability();
        }

        private void ClearMacdControls4()
        {
            macdRising4.Checked = false;
            macdFalling4.Checked = false;
            macdAboveZero4.Checked = false;
            macdBelowZero4.Checked = false;
        }

        private void ClearIchimokuControls4()
        {
            ichimokuPriceAboveCloud4.Checked = false;
            ichimokuPriceInsideCloud4.Checked = false;
            ichimokuPriceBelowCloud4.Checked = false;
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
            if (!aoGreen4.Checked && !aoRed4.Checked &&
                !aoAboveZero4.Checked && !aoBelowZero4.Checked)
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

                return true;
            });
        }

        private IEnumerable<string> ApplyMacdFilters4(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext context)
        {
            if (!macdRising4.Checked && !macdFalling4.Checked &&
                !macdAboveZero4.Checked && !macdBelowZero4.Checked)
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

                return true;
            });
        }

        private IEnumerable<string> ApplyIchimokuFilters4(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext context)
        {
            if (!ichimokuPriceAboveCloud4.Checked &&
                !ichimokuPriceInsideCloud4.Checked &&
                !ichimokuPriceBelowCloud4.Checked &&
                !ichimokuPriceAboveKijun4.Checked &&
                !ichimokuPriceBelowKijun4.Checked &&
                !ichimokuBullishCloud4.Checked &&
                !ichimokuBearishCloud4.Checked &&
                !ichimokuFutureBullishCloud4.Checked &&
                !ichimokuFutureBearishCloud4.Checked &&
                !ichimokuTenkanAboveKijun4.Checked &&
                !ichimokuTenkanBelowKijun4.Checked)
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
                    out var futureSpanA, out var futureSpanB))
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
            out double futureSenkouB)
        {
            close = tenkan = kijun = currentSenkouA = currentSenkouB =
                futureSenkouA = futureSenkouB = 0;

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
    }
}