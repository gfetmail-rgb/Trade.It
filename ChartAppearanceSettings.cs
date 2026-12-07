using System.Text.Encodings.Web;
using System.Text.Json;

namespace Trade.It
{
    internal static class ChartAppearanceSettings
    {
        private sealed class StoredSettings
        {
            public double ChartRightEmptyPercent { get; set; } = 25.0;
            public double ChartTopEmptyPercent { get; set; } = 10.0;
            public int InitialVisibleCandleCount { get; set; } = 200;
            public bool InheritIndicators { get; set; } = true;
            public bool DrawingsBehindChart { get; set; } = false;
            public int RisingCandleColor { get; set; } = Color.FromArgb(35, 150, 80).ToArgb();
            public int FallingCandleColor { get; set; } = Color.FromArgb(205, 70, 70).ToArgb();
            public int LineChartColor { get; set; } = Color.FromArgb(35, 90, 160).ToArgb();
            public int TrendLineColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int TrendChannelColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int HorizontalDoubleArrowColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int VerticalDoubleArrowColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int HorizontalRayColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int TrendLineWithArrowColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int RectangleColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int EllipseColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int TriangleColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int BezierCurveColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int PathColor { get; set; } = Color.FromArgb(30, 90, 160).ToArgb();
            public int FibonacciRetracementColor { get; set; } = Color.FromArgb(45, 105, 170).ToArgb();
            public int TextLabelColor { get; set; } = Color.FromArgb(45, 105, 170).ToArgb();
            public int QuestionMarkColor { get; set; } = Color.FromArgb(45, 105, 170).ToArgb();
            public int ExclamationMarkColor { get; set; } = Color.FromArgb(45, 105, 170).ToArgb();
            public int PitchforkColor { get; set; } = Color.FromArgb(155, 80, 45).ToArgb();
            public int FibonacciExtensionColor { get; set; } = Color.FromArgb(155, 80, 45).ToArgb();
            public int MeasureColor { get; set; } = Color.FromArgb(155, 80, 45).ToArgb();
            public int FibonacciRetracementLevelsMask { get; set; } = (1 << 10) - 1;
            public int FibonacciExtensionLevelsMask { get; set; } = (1 << 10) - 1;
            public int SdpFibonacciColor { get; set; } = Color.FromArgb(155, 80, 45).ToArgb();
            public int SdpFibonacciLevelsMask { get; set; } = (1 << 6) - 1;
        }

        private static readonly string FilePath = Path.Combine(
            AppContext.BaseDirectory,
            "Setting",
            "ChartAppearance.json");

        public static double ChartRightEmptyPercent { get; private set; } = 25.0;
        public static double ChartTopEmptyPercent { get; private set; } = 10.0;
        public static int InitialVisibleCandleCount { get; private set; } = 200;
        public static bool InheritIndicators { get; private set; } = true;
        public static bool DrawingsBehindChart { get; private set; } = false;
        public static Color RisingCandleColor { get; private set; } = Color.FromArgb(35, 150, 80);
        public static Color FallingCandleColor { get; private set; } = Color.FromArgb(205, 70, 70);
        public static Color LineChartColor { get; private set; } = Color.FromArgb(35, 90, 160);
        public static Color TrendLineColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color TrendChannelColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color HorizontalDoubleArrowColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color VerticalDoubleArrowColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color HorizontalRayColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color TrendLineWithArrowColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color RectangleColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color EllipseColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color TriangleColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color BezierCurveColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color PathColor { get; private set; } = Color.FromArgb(30, 90, 160);
        public static Color FibonacciRetracementColor { get; private set; } = Color.FromArgb(45, 105, 170);
        public static Color TextLabelColor { get; private set; } = Color.FromArgb(45, 105, 170);
        public static Color QuestionMarkColor { get; private set; } = Color.FromArgb(45, 105, 170);
        public static Color ExclamationMarkColor { get; private set; } = Color.FromArgb(45, 105, 170);
        public static Color PitchforkColor { get; private set; } = Color.FromArgb(155, 80, 45);
        public static Color FibonacciExtensionColor { get; private set; } = Color.FromArgb(155, 80, 45);
        public static Color MeasureColor { get; private set; } = Color.FromArgb(155, 80, 45);
        public static int FibonacciRetracementLevelsMask { get; private set; } = (1 << 15) - 1;
        public static int FibonacciExtensionLevelsMask { get; private set; } = (1 << 10) - 1;
        public static Color SdpFibonacciColor { get; private set; } = Color.FromArgb(155, 80, 45);
        public static int SdpFibonacciLevelsMask { get; private set; } = (1 << 6) - 1;

        private static readonly (float Value, string Text)[] AllFibonacciLevels =
        {
            (0f, "0%"),
            (0.382f, "38.2%"),
            (0.5f, "50%"),
            (0.618f, "61.8%"),
            (0.786f, "78.6%"),
            (1f, "100%"),
            (1.272f, "127.2%"),
            (1.618f, "161.8%"),
            (2f, "200%"),
            (2.618f, "261.8%")
        };

        private static readonly (float Value, string Text)[] FibonacciRetracementLevels =
            AllFibonacciLevels.Concat(new (float Value, string Text)[]
            {
                (2.5f, "250%"),
                (3f, "300%"),
                (3.5f, "350%"),
                (4.5f, "450%"),
                (5f, "500%")
            }).ToArray();

        public static IReadOnlyList<(float Value, string Text)> GetAllFibonacciLevels() => AllFibonacciLevels;
        public static IReadOnlyList<(float Value, string Text)> GetFibonacciRetracementLevels() => FibonacciRetracementLevels;

        public static (float Value, string Text)[] GetEnabledFibonacciRetracementLevels() =>
            FibonacciRetracementLevels.Where((_, index) => (FibonacciRetracementLevelsMask & (1 << index)) != 0).ToArray();

        public static (float Value, string Text)[] GetEnabledFibonacciExtensionLevels() =>
            AllFibonacciLevels.Where((_, index) => (FibonacciExtensionLevelsMask & (1 << index)) != 0).ToArray();

        public static string GetFibonacciLevelText(float value) =>
            FibonacciRetracementLevels.FirstOrDefault(x => Math.Abs(x.Value - value) < 0.0001f).Text ?? $"{value * 100:0.#}%";

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                var stored = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(FilePath));
                if (stored == null) return;
                Apply(stored);
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                var folder = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrWhiteSpace(folder)) Directory.CreateDirectory(folder);
                var stored = new StoredSettings
                {
                    ChartRightEmptyPercent = ChartRightEmptyPercent,
                    ChartTopEmptyPercent = ChartTopEmptyPercent,
                    InitialVisibleCandleCount = InitialVisibleCandleCount,
                    InheritIndicators = InheritIndicators,
                    DrawingsBehindChart = DrawingsBehindChart,
                    RisingCandleColor = RisingCandleColor.ToArgb(),
                    FallingCandleColor = FallingCandleColor.ToArgb(),
                    LineChartColor = LineChartColor.ToArgb(),
                    TrendLineColor = TrendLineColor.ToArgb(),
                    TrendChannelColor = TrendChannelColor.ToArgb(),
                    HorizontalDoubleArrowColor = HorizontalDoubleArrowColor.ToArgb(),
                    VerticalDoubleArrowColor = VerticalDoubleArrowColor.ToArgb(),
                    HorizontalRayColor = HorizontalRayColor.ToArgb(),
                    TrendLineWithArrowColor = TrendLineWithArrowColor.ToArgb(),
                    RectangleColor = RectangleColor.ToArgb(),
                    EllipseColor = EllipseColor.ToArgb(),
                    TriangleColor = TriangleColor.ToArgb(),
                    BezierCurveColor = BezierCurveColor.ToArgb(),
                    PathColor = PathColor.ToArgb(),
                    FibonacciRetracementColor = FibonacciRetracementColor.ToArgb(),
                    TextLabelColor = TextLabelColor.ToArgb(),
                    QuestionMarkColor = QuestionMarkColor.ToArgb(),
                    ExclamationMarkColor = ExclamationMarkColor.ToArgb(),
                    PitchforkColor = PitchforkColor.ToArgb(),
                    FibonacciExtensionColor = FibonacciExtensionColor.ToArgb(),
                    MeasureColor = MeasureColor.ToArgb(),
                    FibonacciRetracementLevelsMask = FibonacciRetracementLevelsMask,
                    FibonacciExtensionLevelsMask = FibonacciExtensionLevelsMask,
                    SdpFibonacciColor = SdpFibonacciColor.ToArgb(),
                    SdpFibonacciLevelsMask = SdpFibonacciLevelsMask
                };
                File.WriteAllText(FilePath, JsonSerializer.Serialize(stored, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            }
            catch { }
        }

        public static void ResetChartColors()
        {
            var defaults = new StoredSettings();
            RisingCandleColor = Color.FromArgb(defaults.RisingCandleColor);
            FallingCandleColor = Color.FromArgb(defaults.FallingCandleColor);
            LineChartColor = Color.FromArgb(defaults.LineChartColor);
        }

        public static void ResetDrawingColors()
        {
            var defaults = new StoredSettings();
            TrendLineColor = Color.FromArgb(defaults.TrendLineColor);
            TrendChannelColor = Color.FromArgb(defaults.TrendChannelColor);
            HorizontalDoubleArrowColor = Color.FromArgb(defaults.HorizontalDoubleArrowColor);
            VerticalDoubleArrowColor = Color.FromArgb(defaults.VerticalDoubleArrowColor);
            HorizontalRayColor = Color.FromArgb(defaults.HorizontalRayColor);
            TrendLineWithArrowColor = Color.FromArgb(defaults.TrendLineWithArrowColor);
            RectangleColor = Color.FromArgb(defaults.RectangleColor);
            EllipseColor = Color.FromArgb(defaults.EllipseColor);
            TriangleColor = Color.FromArgb(defaults.TriangleColor);
            BezierCurveColor = Color.FromArgb(defaults.BezierCurveColor);
            PathColor = Color.FromArgb(defaults.PathColor);
            FibonacciRetracementColor = Color.FromArgb(defaults.FibonacciRetracementColor);
            TextLabelColor = Color.FromArgb(defaults.TextLabelColor);
            QuestionMarkColor = Color.FromArgb(defaults.QuestionMarkColor);
            ExclamationMarkColor = Color.FromArgb(defaults.ExclamationMarkColor);
            PitchforkColor = Color.FromArgb(defaults.PitchforkColor);
            FibonacciExtensionColor = Color.FromArgb(defaults.FibonacciExtensionColor);
            MeasureColor = Color.FromArgb(defaults.MeasureColor);
            SdpFibonacciColor = Color.FromArgb(defaults.SdpFibonacciColor);
        }

        public static void SetChartColors(Color rising, Color falling, Color line)
        {
            RisingCandleColor = rising;
            FallingCandleColor = falling;
            LineChartColor = line;
        }

        public static void SetDrawingColor(string key, Color color)
        {
            switch (key)
            {
                case nameof(TrendLineColor): TrendLineColor = color; break;
                case nameof(TrendChannelColor): TrendChannelColor = color; break;
                case nameof(HorizontalDoubleArrowColor): HorizontalDoubleArrowColor = color; break;
                case nameof(VerticalDoubleArrowColor): VerticalDoubleArrowColor = color; break;
                case nameof(HorizontalRayColor): HorizontalRayColor = color; break;
                case nameof(TrendLineWithArrowColor): TrendLineWithArrowColor = color; break;
                case nameof(RectangleColor): RectangleColor = color; break;
                case nameof(EllipseColor): EllipseColor = color; break;
                case nameof(TriangleColor): TriangleColor = color; break;
                case nameof(BezierCurveColor): BezierCurveColor = color; break;
                case nameof(PathColor): PathColor = color; break;
                case nameof(FibonacciRetracementColor): FibonacciRetracementColor = color; break;
                case nameof(TextLabelColor): TextLabelColor = color; break;
                case nameof(QuestionMarkColor): QuestionMarkColor = color; break;
                case nameof(ExclamationMarkColor): ExclamationMarkColor = color; break;
                case nameof(PitchforkColor): PitchforkColor = color; break;
                case nameof(FibonacciExtensionColor): FibonacciExtensionColor = color; break;
                case nameof(MeasureColor): MeasureColor = color; break;
            }
        }

        private static void Apply(StoredSettings stored)
        {
            ChartRightEmptyPercent = Math.Clamp(stored.ChartRightEmptyPercent, 0, 90);
            ChartTopEmptyPercent = Math.Clamp(stored.ChartTopEmptyPercent, 0, 50);
            InitialVisibleCandleCount = Math.Clamp(stored.InitialVisibleCandleCount, 10, 5000);
            InheritIndicators = stored.InheritIndicators;
            DrawingsBehindChart = stored.DrawingsBehindChart;
            RisingCandleColor = Color.FromArgb(stored.RisingCandleColor);
            FallingCandleColor = Color.FromArgb(stored.FallingCandleColor);
            LineChartColor = Color.FromArgb(stored.LineChartColor);
            TrendLineColor = Color.FromArgb(stored.TrendLineColor);
            TrendChannelColor = Color.FromArgb(stored.TrendChannelColor);
            HorizontalDoubleArrowColor = Color.FromArgb(stored.HorizontalDoubleArrowColor);
            VerticalDoubleArrowColor = Color.FromArgb(stored.VerticalDoubleArrowColor);
            HorizontalRayColor = Color.FromArgb(stored.HorizontalRayColor);
            TrendLineWithArrowColor = Color.FromArgb(stored.TrendLineWithArrowColor);
            RectangleColor = Color.FromArgb(stored.RectangleColor);
            EllipseColor = Color.FromArgb(stored.EllipseColor);
            TriangleColor = Color.FromArgb(stored.TriangleColor);
            BezierCurveColor = Color.FromArgb(stored.BezierCurveColor);
            PathColor = Color.FromArgb(stored.PathColor);
            FibonacciRetracementColor = Color.FromArgb(stored.FibonacciRetracementColor);
            TextLabelColor = Color.FromArgb(stored.TextLabelColor);
            QuestionMarkColor = Color.FromArgb(stored.QuestionMarkColor);
            ExclamationMarkColor = Color.FromArgb(stored.ExclamationMarkColor);
            PitchforkColor = Color.FromArgb(stored.PitchforkColor);
            FibonacciExtensionColor = Color.FromArgb(stored.FibonacciExtensionColor);
            MeasureColor = Color.FromArgb(stored.MeasureColor);
            FibonacciRetracementLevelsMask = stored.FibonacciRetracementLevelsMask & ((1 << 15) - 1);
            FibonacciExtensionLevelsMask = stored.FibonacciExtensionLevelsMask & ((1 << 10) - 1);
            SdpFibonacciColor = Color.FromArgb(stored.SdpFibonacciColor);
            SdpFibonacciLevelsMask = stored.SdpFibonacciLevelsMask & ((1 << 6) - 1);
            if (FibonacciRetracementLevelsMask == 0) FibonacciRetracementLevelsMask = (1 << 10) - 1;
            if (FibonacciExtensionLevelsMask == 0) FibonacciExtensionLevelsMask = (1 << 10) - 1;
        }

        public static void SetChartRightEmptyPercent(double value) => ChartRightEmptyPercent = Math.Clamp(value, 0, 90);
        public static void SetChartTopEmptyPercent(double value) => ChartTopEmptyPercent = Math.Clamp(value, 0, 50);
        public static void SetInitialVisibleCandleCount(int value) => InitialVisibleCandleCount = Math.Clamp(value, 10, 5000);
        public static void SetInheritIndicators(bool value) => InheritIndicators = value;
        public static void SetDrawingsBehindChart(bool value) => DrawingsBehindChart = value;
        public static void SetFibonacciRetracementLevelsMask(int value) => FibonacciRetracementLevelsMask = value & ((1 << 15) - 1);
        public static void SetFibonacciExtensionLevelsMask(int value) => FibonacciExtensionLevelsMask = value & ((1 << 10) - 1);
        public static void SetSdpFibonacciColor(Color value) => SdpFibonacciColor = value;
        public static void SetSdpFibonacciLevelsMask(int value) => SdpFibonacciLevelsMask = value & ((1 << 6) - 1);
        public static (float Value, string Text)[] GetEnabledSdpFibonacciLevels()
        {
            // SDP labels are offset by +1 from their actual Fibonacci ratios:
            // 1 => 2.0 (200%), 1.5 => 2.5 (250%), ..., 4 => 5.0 (500%).
            var levels = new (float Value, string Text)[] { (2f, "1"), (2.5f, "1.5"), (3f, "2"), (3.5f, "2.5"), (4.5f, "3.5"), (5f, "4") };
            return levels.Where((_, index) => (SdpFibonacciLevelsMask & (1 << index)) != 0).ToArray();
        }
    }
}