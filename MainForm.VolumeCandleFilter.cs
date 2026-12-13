using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Trade.It
{
    public partial class MainForm
    {
        private bool ValidateCandleVolumeRatioFilter()
        {
            var errors = new List<string>();
            Control? firstInvalid = null;

            if (string.IsNullOrWhiteSpace(candleVolumeReferenceOffset1.Text))
                AddError("فیلتر نسبت حجم کندل‌ها: شماره کندل مرجع وارد نشده است.", candleVolumeReferenceOffset1);
            else if (!int.TryParse(NormalizeTradingDigits(candleVolumeReferenceOffset1.Text).Trim(),
                         NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset) || offset < 0)
                AddError("فیلتر نسبت حجم کندل‌ها: شماره کندل باید عدد صحیح صفر یا بزرگ‌تر باشد.", candleVolumeReferenceOffset1);

            if (string.IsNullOrWhiteSpace(candleVolumeRatioThreshold1.Text))
                AddError("فیلتر نسبت حجم کندل‌ها: مقدار نسبت وارد نشده است.", candleVolumeRatioThreshold1);
            else if (!double.TryParse(NormalizeTradingDigits(candleVolumeRatioThreshold1.Text).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var threshold) || !double.IsFinite(threshold) || threshold < 0)
                AddError("فیلتر نسبت حجم کندل‌ها: مقدار نسبت باید عددی و صفر یا بزرگ‌تر باشد.", candleVolumeRatioThreshold1);

            if (candleVolumeRatioOperator1.SelectedItem == null ||
                !new[] { ">", "=", "<" }.Contains(candleVolumeRatioOperator1.SelectedItem.ToString()))
                AddError("فیلتر نسبت حجم کندل‌ها: عملگر مقایسه انتخاب نشده یا نامعتبر است.", candleVolumeRatioOperator1);

            if (errors.Count == 0)
                return true;

            MessageBox.Show(this,
                "فیلتر اعمال نشد. موارد زیر را اصلاح کنید:\n\n" + string.Join(Environment.NewLine, errors),
                "اعتبارسنجی فیلتر",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            firstInvalid?.Focus();
            return false;

            void AddError(string message, Control control)
            {
                errors.Add(message);
                firstInvalid ??= control;
            }
        }

        private IEnumerable<string> ApplyCandleVolumeRatioFilter(
            IEnumerable<string> symbols, PortfolioDefinition definition, FilterRunContext filterContext)
        {
            var offset = int.Parse(NormalizeTradingDigits(candleVolumeReferenceOffset1.Text).Trim(),
                NumberStyles.Integer, CultureInfo.InvariantCulture);
            if (!double.TryParse(NormalizeTradingDigits(candleVolumeRatioThreshold1.Text).Trim(),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out var threshold) || !double.IsFinite(threshold))
                yield break;
            var op = candleVolumeRatioOperator1.SelectedItem?.ToString() ?? string.Empty;
            var volumeColumn = GetMappingColumn(definition, "حجم");
            if (volumeColumn <= 0 || string.IsNullOrWhiteSpace(definition.DataPath) ||
                !Directory.Exists(definition.DataPath))
                yield break;

            var tolerance = 1e-10 * Math.Max(1.0, Math.Abs(threshold));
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

                if (offset >= rows.Count)
                    continue;

                var latestRow = rows[^1];
                var referenceRow = rows[rows.Count - 1 - offset];
                if (volumeColumn > latestRow.Length || volumeColumn > referenceRow.Length ||
                    !TryParseTradingNumber(latestRow[volumeColumn - 1], out var latestVolume) ||
                    !TryParseTradingNumber(referenceRow[volumeColumn - 1], out var referenceVolume) ||
                    !double.IsFinite(latestVolume) || !double.IsFinite(referenceVolume) ||
                    latestVolume < 0 || referenceVolume <= 0)
                    continue;

                var ratio = latestVolume / referenceVolume;
                if (double.IsFinite(ratio) &&
                    MatchesVolumeRatioOperator(ratio, threshold, tolerance, op))
                    yield return symbol;
            }
        }
    }
}