using System.Drawing;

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
        private Button filterApplyButton4 = null!;
        private Button clearFiltersButton4 = null!;
        private GroupBox macdFilterGroup4 = null!;
        private CheckBox macdRising4 = null!;
        private CheckBox macdFalling4 = null!;
        private CheckBox macdAboveZero4 = null!;
        private CheckBox macdBelowZero4 = null!;

        private void ClearFiltersButton4_Click(object? sender, EventArgs e)
        {
            if (filters4Applied)
                return;

            aoGreen4.Checked = false;
            aoRed4.Checked = false;
            aoAboveZero4.Checked = false;
            aoBelowZero4.Checked = false;
            ClearMacdControls4();
            ApplyTradingStatusFilterWithWaitCursor();
            UpdateFilterControlAvailability();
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

        private CheckBox macdRising4 = null!;
        private CheckBox macdFalling4 = null!;
        private CheckBox macdAboveZero4 = null!;
        private CheckBox macdBelowZero4 = null!;

        private void ClearMacdFilters4(object? sender, EventArgs e)
        {
            if (filters4Applied)
                return;

            macdRising4.Checked = false;
            macdFalling4.Checked = false;
            macdAboveZero4.Checked = false;
            macdBelowZero4.Checked = false;

        }

        private IEnumerable<string> ApplyMacdFilters4(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext context)
        {
            if (!macdRising4.Checked && !macdFalling4.Checked &&
                !macdAboveZero4.Checked && !macdBelowZero4.Checked &&
)
                return symbols;

            var closeColumn = GetMappingColumn(definition, "آخرین");
            if (closeColumn <= 0)
                return Enumerable.Empty<string>();

            return symbols.Where(symbol =>
            {
                List<string[]> rows;
                try { rows = context.GetRows(symbol); }
                catch { return false; }

                // MACD(12,26,9) needs at least 35 closes to compare
                // the latest and previous fully-formed histogram bars.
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
                    out _,
                    out _,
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

        private static bool TryCalculateMacdLatestAndPrevious(
            double[] closes,
            out double currentMacd,
            out double currentSignal,
            out double currentHistogram,
            out double previousHistogram)
        {
            currentMacd = 0;
            currentSignal = 0;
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

            currentMacd = macdLine[currentIndex];
            currentSignal = signalLine[currentIndex];
            currentHistogram = currentMacd - currentSignal;
            previousHistogram = macdLine[previousIndex] - signalLine[previousIndex];

            return double.IsFinite(currentHistogram) &&
                   double.IsFinite(previousHistogram);
        }

        // Matches the chart's EMA convention: seed with the first-period SMA,
        // then apply alpha = 2 / (period + 1).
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
    }
}
