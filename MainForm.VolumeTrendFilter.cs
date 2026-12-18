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
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var days) && days >= 0 &&
                (volumeTrendAscendingCheckBox1.Checked || volumeTrendDescendingCheckBox1.Checked))
                return true;

            MessageBox.Show(this,
                "تعداد روزها باید عدد صحیح صفر یا بزرگ‌تر باشد و حداقل یکی از گزینه‌های صعودی یا نزولی انتخاب شود.",
                "اعتبارسنجی فیلتر روند حجم",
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
                if (days > rows.Count - 2)
                    continue;

                var isNonDecreasing = true;
                var isNonIncreasing = true;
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
                        previousVolume < 0)
                    {
                        isNonDecreasing = false;
                        isNonIncreasing = false;
                        break;
                    }

                    if (currentVolume < previousVolume)
                        isNonDecreasing = false;
                    if (currentVolume > previousVolume)
                        isNonIncreasing = false;

                    if (!isNonDecreasing && !isNonIncreasing)
                        break;
                }

                var matchesAscending = volumeTrendAscendingCheckBox1.Checked && isNonDecreasing;
                var matchesDescending = volumeTrendDescendingCheckBox1.Checked && isNonIncreasing;
                if (matchesAscending || matchesDescending)
                    result.Add(symbol);
            }

            return result;
        }
    }
}