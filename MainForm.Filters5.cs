namespace Trade.It
{
    public partial class MainForm
    {
        private TabPage tabPageFilters5 = null!;
        private GroupBox macdFilterGroup5 = null!;
        private CheckBox macdRising5 = null!;
        private CheckBox macdFalling5 = null!;
        private CheckBox macdAboveZero5 = null!;
        private CheckBox macdBelowZero5 = null!;
        private CheckBox macdLineAboveSignal5 = null!;
        private CheckBox macdLineBelowSignal5 = null!;
        private Button filterApplyButton5 = null!;
        private Button clearFiltersButton5 = null!;

        private void ClearFiltersButton5_Click(object? sender, EventArgs e)
        {
            if (filters5Applied)
                return;

            macdRising5.Checked = false;
            macdFalling5.Checked = false;
            macdAboveZero5.Checked = false;
            macdBelowZero5.Checked = false;
            macdLineAboveSignal5.Checked = false;
            macdLineBelowSignal5.Checked = false;

            ApplyTradingStatusFilterWithWaitCursor();
            UpdateFilterControlAvailability();
        }

        private IEnumerable<string> ApplyFilters5(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext context)
        {
            if (!macdRising5.Checked && !macdFalling5.Checked &&
                !macdAboveZero5.Checked && !macdBelowZero5.Checked &&
                !macdLineAboveSignal5.Checked && !macdLineBelowSignal5.Checked)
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
                    out var currentMacd,
                    out var currentSignal,
                    out var currentHistogram,
                    out var previousHistogram))
                    return false;

                if (macdRising5.Checked && currentHistogram <= previousHistogram)
                    return false;
                if (macdFalling5.Checked && currentHistogram >= previousHistogram)
                    return false;
                if (macdAboveZero5.Checked && currentHistogram <= 0)
                    return false;
                if (macdBelowZero5.Checked && currentHistogram >= 0)
                    return false;
                if (macdLineAboveSignal5.Checked && currentMacd <= currentSignal)
                    return false;
                if (macdLineBelowSignal5.Checked && currentMacd >= currentSignal)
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
