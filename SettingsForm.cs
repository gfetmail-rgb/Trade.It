using System.Drawing.Drawing2D;

namespace Trade.It
{
    public enum ChartDisplayMode
    {
        SeparateTabs,
        SingleTab
    }

    public partial class SettingsForm : Form
    {
        private readonly Dictionary<Button, string> drawingColorKeys = new();
        private readonly List<CheckBox> sdpFibonacciCheckBoxes = new();
        private Button sdpFibonacciColorButton = null!;

        public bool InheritIndicators
        {
            get => inheritIndicatorsCheckBox.Checked;
            set => inheritIndicatorsCheckBox.Checked = value;
        }

        public ChartDisplayMode ChartDisplayMode
        {
            get => separateTabsRadioButton.Checked ? ChartDisplayMode.SeparateTabs : ChartDisplayMode.SingleTab;
            set
            {
                separateTabsRadioButton.Checked = value == ChartDisplayMode.SeparateTabs;
                singleTabRadioButton.Checked = value == ChartDisplayMode.SingleTab;
            }
        }

        public double ChartRightEmptyPercent
        {
            get => double.TryParse(chartRightEmptyPercentTextBox.Text.Trim(), out var value) ? value : 25.0;
            set => chartRightEmptyPercentTextBox.Text = value.ToString("0.##");
        }

        public double ChartTopEmptyPercent
        {
            get => double.TryParse(chartTopEmptyPercentTextBox.Text.Trim(), out var value) ? value : 10.0;
            set => chartTopEmptyPercentTextBox.Text = value.ToString("0.##");
        }

        public int InitialVisibleCandleCount
        {
            get => (int)initialVisibleCandleCountNumeric.Value;
            set => initialVisibleCandleCountNumeric.Value = Math.Clamp(value, 10, 5000);
        }

        public SettingsForm(ChartDisplayMode currentMode, double chartRightEmptyPercent = 25.0, double chartTopEmptyPercent = 10.0, int initialVisibleCandleCount = 200, bool inheritIndicators = true)
        {
            InitializeComponent();
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            ChartDisplayMode = currentMode;
            ChartRightEmptyPercent = chartRightEmptyPercent;
            ChartTopEmptyPercent = chartTopEmptyPercent;
            InitialVisibleCandleCount = initialVisibleCandleCount;
            InheritIndicators = inheritIndicators;
            LoadColorButtons();
            InitializeLineSettingsControls();
            InitializeFibonacciLevelControls();
            InitializeSdpFibonacciControls();
            AttachColorEvents();
            AttachLineSettingsEvents();
            okButton.Click += okButton_Click;
            cancelButton.Click += cancelButton_Click;
        }

        private readonly List<CheckBox> fibonacciRetracementCheckBoxes = new();
        private readonly List<CheckBox> fibonacciExtensionCheckBoxes = new();

        private void InitializeFibonacciLevelControls()
        {
            fibonacciRetracementCheckBoxes.AddRange(new CheckBox[]
            {
                fibonacciRetracementLevel0CheckBox,
                fibonacciRetracementLevel1CheckBox,
                fibonacciRetracementLevel2CheckBox,
                fibonacciRetracementLevel3CheckBox,
                fibonacciRetracementLevel4CheckBox,
                fibonacciRetracementLevel5CheckBox,
                fibonacciRetracementLevel6CheckBox,
                fibonacciRetracementLevel7CheckBox,
                fibonacciRetracementLevel8CheckBox,
                fibonacciRetracementLevel9CheckBox,
                fibonacciRetracementLevel10CheckBox,
                fibonacciRetracementLevel11CheckBox,
                fibonacciRetracementLevel12CheckBox,
                fibonacciRetracementLevel13CheckBox,
                fibonacciRetracementLevel14CheckBox
            });
            fibonacciExtensionCheckBoxes.AddRange(new CheckBox[]
            {
                fibonacciExtensionLevel0CheckBox,
                fibonacciExtensionLevel1CheckBox,
                fibonacciExtensionLevel2CheckBox,
                fibonacciExtensionLevel3CheckBox,
                fibonacciExtensionLevel4CheckBox,
                fibonacciExtensionLevel5CheckBox,
                fibonacciExtensionLevel6CheckBox,
                fibonacciExtensionLevel7CheckBox,
                fibonacciExtensionLevel8CheckBox,
                fibonacciExtensionLevel9CheckBox
            });

            var retracementMask = ChartAppearanceSettings.FibonacciRetracementLevelsMask;
            var extensionMask = ChartAppearanceSettings.FibonacciExtensionLevelsMask;

            for (var i = 0; i < fibonacciRetracementCheckBoxes.Count; i++)
                fibonacciRetracementCheckBoxes[i].Checked = (retracementMask & (1 << i)) != 0;

            for (var i = 0; i < fibonacciExtensionCheckBoxes.Count; i++)
                fibonacciExtensionCheckBoxes[i].Checked = (extensionMask & (1 << i)) != 0;

            fibonacciRetracementSelectAllButton.Click += (_, _) => fibonacciRetracementCheckBoxes.ForEach(x => x.Checked = true);
            fibonacciRetracementClearAllButton.Click += (_, _) => fibonacciRetracementCheckBoxes.ForEach(x => x.Checked = false);
            fibonacciExtensionSelectAllButton.Click += (_, _) => fibonacciExtensionCheckBoxes.ForEach(x => x.Checked = true);
            fibonacciExtensionClearAllButton.Click += (_, _) => fibonacciExtensionCheckBoxes.ForEach(x => x.Checked = false);
        }

        private static int GetSelectedFibonacciLevelsMask(List<CheckBox> checkBoxes)
        {
            var mask = 0;
            for (var i = 0; i < checkBoxes.Count; i++)
            {
                if (checkBoxes[i].Checked)
                    mask |= 1 << i;
            }
            return mask;
        }

        private void InitializeSdpFibonacciControls()
        {
            var group = new GroupBox
            {
                Name = "sdpFibonacciGroupBox",
                Text = "فیبوناچی SDP",
                Location = new Point(9, 620),
                Size = new Size(502, 170),
                RightToLeft = RightToLeft.Yes
            };

            sdpFibonacciColorButton = new Button
            {
                Name = "sdpFibonacciColorButton",
                Text = "رنگ خطوط SDP",
                Location = new Point(8, 24),
                Size = new Size(132, 32),
                BackColor = ChartAppearanceSettings.SdpFibonacciColor,
                ForeColor = ChartAppearanceSettings.SdpFibonacciColor.GetBrightness() < 0.5f ? Color.White : Color.Black,
                UseVisualStyleBackColor = false
            };
            sdpFibonacciColorButton.Click += (_, _) =>
            {
                using var dialog = new ColorDialog { Color = ChartAppearanceSettings.SdpFibonacciColor, FullOpen = true };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                ChartAppearanceSettings.SetSdpFibonacciColor(dialog.Color);
                SetColorButton(sdpFibonacciColorButton, dialog.Color);
                RefreshOwnerCharts();
            };
            group.Controls.Add(sdpFibonacciColorButton);

            var levels = new[] { "1", "1.5", "2", "2.5", "3.5", "4" };
            for (var i = 0; i < levels.Length; i++)
            {
                var checkBox = new CheckBox
                {
                    Name = $"sdpFibonacciLevel{i}CheckBox",
                    Text = levels[i],
                    Location = new Point(160 + (i % 3) * 105, 27 + (i / 3) * 34),
                    Size = new Size(95, 27),
                    RightToLeft = RightToLeft.Yes,
                    TextAlign = ContentAlignment.MiddleRight,
                    Checked = (ChartAppearanceSettings.SdpFibonacciLevelsMask & (1 << i)) != 0
                };
                sdpFibonacciCheckBoxes.Add(checkBox);
                group.Controls.Add(checkBox);
            }

            var selectAll = new Button { Text = "انتخاب همه", Location = new Point(265, 105), Size = new Size(105, 30) };
            selectAll.Click += (_, _) => sdpFibonacciCheckBoxes.ForEach(x => x.Checked = true);
            var clearAll = new Button { Text = "حذف همه", Location = new Point(380, 105), Size = new Size(105, 30) };
            clearAll.Click += (_, _) => sdpFibonacciCheckBoxes.ForEach(x => x.Checked = false);
            group.Controls.Add(selectAll);
            group.Controls.Add(clearAll);

            fibonacciLevelsGroupBox.Size = new Size(520, 810);
            fibonacciLevelsGroupBox.Controls.Add(group);
            group.BringToFront();
        }

        private static int GetSelectedSdpFibonacciLevelsMask(List<CheckBox> checkBoxes)
        {
            var mask = 0;
            for (var i = 0; i < checkBoxes.Count; i++)
                if (checkBoxes[i].Checked) mask |= 1 << i;
            return mask;
        }

        private void InitializeLineSettingsControls()
        {
            chartLineWidthNumeric.Value = (decimal)Math.Clamp(LineAppearanceSettings.ChartLineWidth, 0.5f, 8.0f);
            chartLineStyleCombo.SelectedIndex = StyleToIndex(LineAppearanceSettings.ChartLineStyle);
            drawingLineWidthNumeric.Value = (decimal)Math.Clamp(LineAppearanceSettings.DrawingLineWidth, 0.5f, 8.0f);
            drawingLineStyleCombo.SelectedIndex = StyleToIndex(LineAppearanceSettings.DrawingLineStyle);
            crosshairLineWidthNumeric.Value = (decimal)Math.Clamp(LineAppearanceSettings.CrosshairLineWidth, 0.5f, 8.0f);
            crosshairLineStyleCombo.SelectedIndex = StyleToIndex(LineAppearanceSettings.CrosshairLineStyle);
            gridLineWidthNumeric.Value = (decimal)Math.Clamp(LineAppearanceSettings.GridLineWidth, 0.5f, 8.0f);
            gridLineStyleCombo.SelectedIndex = StyleToIndex(LineAppearanceSettings.GridLineStyle);
        }

        private static int StyleToIndex(DashStyle style) => style switch
        {
            DashStyle.Solid => 0,
            DashStyle.Dash => 1,
            DashStyle.Dot => 2,
            DashStyle.DashDot => 3,
            DashStyle.DashDotDot => 4,
            _ => 0
        };

        private void LoadColorButtons()
        {
            SetColorButton(risingColorButton, ChartAppearanceSettings.RisingCandleColor);
            SetColorButton(fallingColorButton, ChartAppearanceSettings.FallingCandleColor);
            SetColorButton(lineColorButton, ChartAppearanceSettings.LineChartColor);
            drawingColorKeys.Clear();
            drawingColorKeys[trendLineColorButton] = nameof(ChartAppearanceSettings.TrendLineColor);
            drawingColorKeys[trendChannelColorButton] = nameof(ChartAppearanceSettings.TrendChannelColor);
            drawingColorKeys[horizontalDoubleArrowColorButton] = nameof(ChartAppearanceSettings.HorizontalDoubleArrowColor);
            drawingColorKeys[verticalDoubleArrowColorButton] = nameof(ChartAppearanceSettings.VerticalDoubleArrowColor);
            drawingColorKeys[horizontalRayColorButton] = nameof(ChartAppearanceSettings.HorizontalRayColor);
            drawingColorKeys[trendLineWithArrowColorButton] = nameof(ChartAppearanceSettings.TrendLineWithArrowColor);
            drawingColorKeys[rectangleColorButton] = nameof(ChartAppearanceSettings.RectangleColor);
            drawingColorKeys[triangleColorButton] = nameof(ChartAppearanceSettings.TriangleColor);
            drawingColorKeys[bezierCurveColorButton] = nameof(ChartAppearanceSettings.BezierCurveColor);
            drawingColorKeys[pathColorButton] = nameof(ChartAppearanceSettings.PathColor);
            drawingColorKeys[fibonacciRetracementColorButton] = nameof(ChartAppearanceSettings.FibonacciRetracementColor);
            drawingColorKeys[textLabelColorButton] = nameof(ChartAppearanceSettings.TextLabelColor);
            drawingColorKeys[pitchforkColorButton] = nameof(ChartAppearanceSettings.PitchforkColor);
            drawingColorKeys[fibonacciExtensionColorButton] = nameof(ChartAppearanceSettings.FibonacciExtensionColor);
            drawingColorKeys[measureColorButton] = nameof(ChartAppearanceSettings.MeasureColor);
            foreach (var pair in drawingColorKeys) SetColorButton(pair.Key, GetDrawingColor(pair.Value));
            if (sdpFibonacciColorButton != null) SetColorButton(sdpFibonacciColorButton, ChartAppearanceSettings.SdpFibonacciColor);
        }

        private void AttachColorEvents()
        {
            risingColorButton.Click += (_, _) => PickColor(risingColorButton, ChartAppearanceSettings.RisingCandleColor);
            fallingColorButton.Click += (_, _) => PickColor(fallingColorButton, ChartAppearanceSettings.FallingCandleColor);
            lineColorButton.Click += (_, _) => PickColor(lineColorButton, ChartAppearanceSettings.LineChartColor);
            foreach (var pair in drawingColorKeys) pair.Key.Click += (_, _) => PickDrawingColor(pair.Key, pair.Value);
            resetChartColorsButton.Click += (_, _) => { ChartAppearanceSettings.ResetChartColors(); LoadColorButtons(); RefreshOwnerCharts(); };
            resetDrawingColorsButton.Click += (_, _) => { ChartAppearanceSettings.ResetDrawingColors(); LoadColorButtons(); RefreshOwnerCharts(); };
        }

        private void AttachLineSettingsEvents()
        {
            crosshairColorButton.Click += (_, _) => PickLineColor(crosshairColorButton, true);
            gridColorButton.Click += (_, _) => PickLineColor(gridColorButton, false);
            chartLineWidthNumeric.ValueChanged += (_, _) => ApplyLineSettingsFromControls();
            chartLineStyleCombo.SelectedIndexChanged += (_, _) => ApplyLineSettingsFromControls();
            drawingLineWidthNumeric.ValueChanged += (_, _) => ApplyLineSettingsFromControls();
            drawingLineStyleCombo.SelectedIndexChanged += (_, _) => ApplyLineSettingsFromControls();
            crosshairLineWidthNumeric.ValueChanged += (_, _) => ApplyLineSettingsFromControls();
            crosshairLineStyleCombo.SelectedIndexChanged += (_, _) => ApplyLineSettingsFromControls();
            gridLineWidthNumeric.ValueChanged += (_, _) => ApplyLineSettingsFromControls();
            gridLineStyleCombo.SelectedIndexChanged += (_, _) => ApplyLineSettingsFromControls();
        }

        private void ApplyLineSettingsFromControls()
        {
            if (chartLineWidthNumeric == null) return;
            LineAppearanceSettings.SetChartLine((float)chartLineWidthNumeric.Value, IndexToStyle(chartLineStyleCombo.SelectedIndex));
            LineAppearanceSettings.SetDrawingLine((float)drawingLineWidthNumeric.Value, IndexToStyle(drawingLineStyleCombo.SelectedIndex));
            LineAppearanceSettings.SetCrosshair(LineAppearanceSettings.CrosshairColor, (float)crosshairLineWidthNumeric.Value, IndexToStyle(crosshairLineStyleCombo.SelectedIndex));
            LineAppearanceSettings.SetGrid(LineAppearanceSettings.GridColor, (float)gridLineWidthNumeric.Value, IndexToStyle(gridLineStyleCombo.SelectedIndex));
            RefreshOwnerCharts();
        }

        private void PickLineColor(Button button, bool crosshair)
        {
            var current = crosshair ? LineAppearanceSettings.CrosshairColor : LineAppearanceSettings.GridColor;
            using var dialog = new ColorDialog { Color = current, FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SetColorButton(button, dialog.Color);
            if (crosshair) LineAppearanceSettings.SetCrosshair(dialog.Color, LineAppearanceSettings.CrosshairLineWidth, LineAppearanceSettings.CrosshairLineStyle);
            else LineAppearanceSettings.SetGrid(dialog.Color, LineAppearanceSettings.GridLineWidth, LineAppearanceSettings.GridLineStyle);
            RefreshOwnerCharts();
        }

        private void PickColor(Button button, Color current)
        {
            using var dialog = new ColorDialog { Color = current, FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            SetColorButton(button, dialog.Color);
            if (button == risingColorButton) ChartAppearanceSettings.SetChartColors(dialog.Color, ChartAppearanceSettings.FallingCandleColor, ChartAppearanceSettings.LineChartColor);
            else if (button == fallingColorButton) ChartAppearanceSettings.SetChartColors(ChartAppearanceSettings.RisingCandleColor, dialog.Color, ChartAppearanceSettings.LineChartColor);
            else ChartAppearanceSettings.SetChartColors(ChartAppearanceSettings.RisingCandleColor, ChartAppearanceSettings.FallingCandleColor, dialog.Color);
            RefreshOwnerCharts();
        }

        private void PickDrawingColor(Button button, string key)
        {
            using var dialog = new ColorDialog { Color = GetDrawingColor(key), FullOpen = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            ChartAppearanceSettings.SetDrawingColor(key, dialog.Color);
            SetColorButton(button, dialog.Color);
            RefreshOwnerCharts();
        }

        private void RefreshOwnerCharts()
        {
            if (Owner is MainForm mainForm && !mainForm.IsDisposed)
                mainForm.Refresh();
        }

        private static void SetColorButton(Button button, Color color)
        {
            button.BackColor = color;
            button.ForeColor = color.GetBrightness() < 0.5f ? Color.White : Color.Black;
        }

        private static Color GetDrawingColor(string key) => key switch
        {
            nameof(ChartAppearanceSettings.TrendLineColor) => ChartAppearanceSettings.TrendLineColor,
            nameof(ChartAppearanceSettings.TrendChannelColor) => ChartAppearanceSettings.TrendChannelColor,
            nameof(ChartAppearanceSettings.HorizontalDoubleArrowColor) => ChartAppearanceSettings.HorizontalDoubleArrowColor,
            nameof(ChartAppearanceSettings.VerticalDoubleArrowColor) => ChartAppearanceSettings.VerticalDoubleArrowColor,
            nameof(ChartAppearanceSettings.HorizontalRayColor) => ChartAppearanceSettings.HorizontalRayColor,
            nameof(ChartAppearanceSettings.TrendLineWithArrowColor) => ChartAppearanceSettings.TrendLineWithArrowColor,
            nameof(ChartAppearanceSettings.RectangleColor) => ChartAppearanceSettings.RectangleColor,
            nameof(ChartAppearanceSettings.TriangleColor) => ChartAppearanceSettings.TriangleColor,
            nameof(ChartAppearanceSettings.BezierCurveColor) => ChartAppearanceSettings.BezierCurveColor,
            nameof(ChartAppearanceSettings.PathColor) => ChartAppearanceSettings.PathColor,
            nameof(ChartAppearanceSettings.FibonacciRetracementColor) => ChartAppearanceSettings.FibonacciRetracementColor,
            nameof(ChartAppearanceSettings.TextLabelColor) => ChartAppearanceSettings.TextLabelColor,
            nameof(ChartAppearanceSettings.PitchforkColor) => ChartAppearanceSettings.PitchforkColor,
            nameof(ChartAppearanceSettings.FibonacciExtensionColor) => ChartAppearanceSettings.FibonacciExtensionColor,
            nameof(ChartAppearanceSettings.MeasureColor) => ChartAppearanceSettings.MeasureColor,
            _ => Color.Black
        };

        private static DashStyle IndexToStyle(int index) => index switch
        {
            1 => DashStyle.Dash,
            2 => DashStyle.Dot,
            3 => DashStyle.DashDot,
            4 => DashStyle.DashDotDot,
            _ => DashStyle.Solid
        };

        private void okButton_Click(object? sender, EventArgs e)
        {
            if (ChartRightEmptyPercent < 0 || ChartRightEmptyPercent > 90)
            {
                MessageBox.Show(this, "درصد فضای خالی سمت راست باید بین ۰ تا ۹۰ باشد.", "تنظیمات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                chartRightEmptyPercentTextBox.Focus(); chartRightEmptyPercentTextBox.SelectAll(); return;
            }
            if (ChartTopEmptyPercent < 0 || ChartTopEmptyPercent > 50)
            {
                MessageBox.Show(this, "درصد فضای خالی بالای نمودار باید بین ۰ تا ۵۰ باشد.", "تنظیمات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                chartTopEmptyPercentTextBox.Focus(); chartTopEmptyPercentTextBox.SelectAll(); return;
            }
            ApplyLineSettingsFromControls();
            ChartAppearanceSettings.SetChartRightEmptyPercent(ChartRightEmptyPercent);
            ChartAppearanceSettings.SetChartTopEmptyPercent(ChartTopEmptyPercent);
            ChartAppearanceSettings.SetInitialVisibleCandleCount(InitialVisibleCandleCount);
            ChartAppearanceSettings.SetInheritIndicators(InheritIndicators);
            var fibonacciRetracementMask = GetSelectedFibonacciLevelsMask(fibonacciRetracementCheckBoxes);
            var fibonacciExtensionMask = GetSelectedFibonacciLevelsMask(fibonacciExtensionCheckBoxes);
            var sdpFibonacciMask = GetSelectedSdpFibonacciLevelsMask(sdpFibonacciCheckBoxes);
            if (fibonacciRetracementMask == 0 || fibonacciExtensionMask == 0)
            {
                MessageBox.Show(this, "برای هر دو فیبوناچی حداقل یک سطح را انتخاب کنید.", "تنظیمات", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ChartAppearanceSettings.SetFibonacciRetracementLevelsMask(fibonacciRetracementMask);
            ChartAppearanceSettings.SetFibonacciExtensionLevelsMask(fibonacciExtensionMask);
            ChartAppearanceSettings.SetSdpFibonacciLevelsMask(sdpFibonacciMask);
            ChartAppearanceSettings.Save();
            LineAppearanceSettings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void cancelButton_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}