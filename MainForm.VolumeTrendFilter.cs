using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Trade.It
{
    public partial class MainForm
    {
        private bool ValidateVolumeTrendFilter()
        {
            var text = NormalizeTradingDigits(volumeTrendDaysTextBox.Text).Trim();
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days) && days >= 0)
                return true;

            MessageBox.Show(this,
                "تعداد روزها باید یک عدد صحیح صفر یا بزرگ‌تر باشد.",
                "اعتبارسنجی فیلتر حجم صعودی",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            volumeTrendDaysTextBox.Focus();
            return false;
        }

        private IEnumerable<string> ApplyVolumeTrendFilter(
            IEnumerable<string> symbols,
            PortfolioDefinition definition,
            FilterRunContext filterContext)
        {
            var text = NormalizeTradingDigits(volumeTrendDaysTextBox.Text).Trim();
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days) || days < 0)
                return Enumerable.Empty<string>();

            var volumeColumn = GetMappingColumn(definition, "حجم");
            if (volumeColumn <= 0)
                return Enumerable.Empty<string>();

            var result = new List<string>();
            foreach (var symbol in symbols)
            {
                List<string[]> rows;
                try
                {
                    rows = filterContext.GetRows(symbol);
                }
                catch
                {
                    continue;
                }

                // X days means today (offset 0) plus the preceding X trading days.
                // Each day must have a valid volume that is >= the previous day's volume.
                // Therefore X=3 requires four comparisons and five daily candles.
                if (rows.Count < days + 2)
                    continue;

                var isNonDecreasing = true;
                for (var offset = 0; offset <= days; offset++)
                {
                    var currentRow = rows[rows.Count - 1 - offset];
                    var previousRow = rows[rows.Count - 2 - offset];
                    if (volumeColumn > currentRow.Length ||
                        volumeColumn > previousRow.Length ||
                        !TryParseTradingNumber(currentRow[volumeColumn - 1], out var currentVolume) ||
                        !TryParseTradingNumber(previousRow[volumeColumn - 1], out var previousVolume) ||
                        !double.IsFinite(currentVolume) ||
                        !double.IsFinite(previousVolume) ||
                        currentVolume < 0 ||
                        previousVolume < 0 ||
                        currentVolume < previousVolume)
                    {
                        isNonDecreasing = false;
                        break;
                    }
                }

                if (isNonDecreasing)
                    result.Add(symbol);
            }

            return result;
        }
    }
}