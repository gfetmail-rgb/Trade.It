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
        private GroupBox candleVolumeRatioGroup1 = null!;
        private TextBox candleVolumeReferenceOffset1 = null!;
        private ComboBox candleVolumeRatioOperator1 = null!;
        private TextBox candleVolumeRatioThreshold1 = null!;
        private Button candleVolumeRatioApply1 = null!;
        private Button candleVolumeRatioClear1 = null!;

        private void InitializeCandleVolumeRatioFilterUi()
        {
            candleVolumeRatioGroup1 = new GroupBox
            {
                Name = "candleVolumeRatioGroup1",
                Text = "نسبت حجم آخرین کندل به کندل مرجع",
                Dock = DockStyle.Top,
                Height = 85,
                RightToLeft = RightToLeft.Yes,
                TabStop = false
            };

            candleVolumeRatioApply1 = new Button
            {
                Name = "candleVolumeRatioApply1",
                Text = "تایید",
                Location = new Point(8, 8),
                Size = new Size(52, 25)
            };
            candleVolumeRatioClear1 = new Button
            {
                Name = "candleVolumeRatioClear1",
                Text = "پاک",
                Location = new Point(64, 8),
                Size = new Size(52, 25)
            };

            var referenceLabel = new Label
            {
                AutoSize = false,
                Text = "شماره کندل",
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(265, 38),
                Size = new Size(88, 28)
            };
            candleVolumeReferenceOffset1 = new TextBox
            {
                Name = "candleVolumeReferenceOffset1",
                Text = "1",
                TextAlign = HorizontalAlignment.Center,
                Location = new Point(220, 40),
                Size = new Size(42, 27)
            };

            var ratioLabel = new Label
            {
                AutoSize = false,
                Text = "نسبت",
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(160, 38),
                Size = new Size(52, 28)
            };
            candleVolumeRatioThreshold1 = new TextBox
            {
                Name = "candleVolumeRatioThreshold1",
                Text = "1",
                TextAlign = HorizontalAlignment.Center,
                Location = new Point(112, 40),
                Size = new Size(45, 27)
            };
            candleVolumeRatioOperator1 = new ComboBox
            {
                Name = "candleVolumeRatioOperator1",
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(8, 40),
                Size = new Size(96, 27)
            };
            candleVolumeRatioOperator1.Items.AddRange(new object[] { ">", "=", "<" });
            candleVolumeRatioOperator1.SelectedIndex = 0;

            candleVolumeRatioGroup1.Controls.Add(referenceLabel);
            candleVolumeRatioGroup1.Controls.Add(candleVolumeReferenceOffset1);
            candleVolumeRatioGroup1.Controls.Add(ratioLabel);
            candleVolumeRatioGroup1.Controls.Add(candleVolumeRatioThreshold1);
            candleVolumeRatioGroup1.Controls.Add(candleVolumeRatioOperator1);
            candleVolumeRatioGroup1.Controls.Add(candleVolumeRatioApply1);
            candleVolumeRatioGroup1.Controls.Add(candleVolumeRatioClear1);

            tabPage2.Controls.Add(candleVolumeRatioGroup1);
            tabPage2.Controls.SetChildIndex(candleVolumeRatioGroup1,
                tabPage2.Controls.GetChildIndex(volumeRatioGroup) + 1);

            candleVolumeRatioApply1.Click += (_, _) => ApplyFilter1Group(8);
            candleVolumeRatioClear1.Click += (_, _) => ClearFilter1Group(8);
        }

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
            var threshold = ReadDouble(candleVolumeRatioThreshold1);
            var op = candleVolumeRatioOperator1.SelectedItem?.ToString() ?? string.Empty;
            var volumeColumn = GetMappingColumn(definition, "حجم");
            if (volumeColumn <= 0 || string.IsNullOrWhiteSpace(definition.DataPath) ||
                !Directory.Exists(definition.DataPath))
                return Enumerable.Empty<string>();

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