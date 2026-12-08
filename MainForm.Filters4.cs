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

        private void ClearFiltersButton4_Click(object? sender, EventArgs e)
        {
            if (filters4Applied)
                return;

            aoGreen4.Checked = false;
            aoRed4.Checked = false;
            aoAboveZero4.Checked = false;
            aoBelowZero4.Checked = false;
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
