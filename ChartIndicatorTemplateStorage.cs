using System.Drawing;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Trade.It
{
    internal sealed class ChartIndicatorTemplateDocument
    {
        public int Version { get; set; } = 1;
        public string Name { get; set; } = string.Empty;
        public DateTime SavedAt { get; set; } = DateTime.Now;
        public List<ChartIndicator> Indicators { get; set; } = new();
        public bool VolumePanelVisible { get; set; }
        public bool LowerPanelsHidden { get; set; }
        public double VolumePanelRatio { get; set; } = 0.10;
        public double RsiPanelRatio { get; set; } = 0.10;
        public double MacdPanelRatio { get; set; } = 0.10;
        public double AwesomeOscillatorPanelRatio { get; set; } = 0.10;
        public double StochasticPanelRatio { get; set; } = 0.10;
        public double StochasticRsiPanelRatio { get; set; } = 0.10;
        public double AtrPanelRatio { get; set; } = 0.10;
        public double AdxPanelRatio { get; set; } = 0.10;
        public double ObvPanelRatio { get; set; } = 0.10;
    }

    internal sealed class TemplateColorJsonConverter : JsonConverter<Color>
    {
        public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.Number)
                throw new JsonException("Invalid color value.");
            return Color.FromArgb(reader.GetInt32());
        }

        public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
            writer.WriteNumberValue(value.ToArgb());
    }

    internal static class ChartIndicatorTemplateStorage
    {
        private static readonly string FolderPath = Path.Combine(AppContext.BaseDirectory, "IndicatorTemplates");
        private static readonly JsonSerializerOptions SerializerOptions = CreateOptions();

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            options.Converters.Add(new TemplateColorJsonConverter());
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }

        private static string GetSafeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var safe = string.Concat(name.Trim().Select(c => invalid.Contains(c) || c == '/' || c == '\\\\' ? '_' : c));
            return safe.Trim().TrimEnd('.');
        }

        private static string GetFilePath(string name) =>
            Path.Combine(FolderPath, GetSafeFileName(name) + ".json");

        public static IReadOnlyList<string> GetNames()
        {
            if (!Directory.Exists(FolderPath))
                return Array.Empty<string>();

            return Directory.GetFiles(FolderPath, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Cast<string>()
                .OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        public static bool Exists(string name) => File.Exists(GetFilePath(name));

        public static void Save(ChartIndicatorTemplateDocument document, bool overwrite)
        {
            if (string.IsNullOrWhiteSpace(document.Name))
                throw new ArgumentException("نام الگو مشخص نشده است.", nameof(document));

            Directory.CreateDirectory(FolderPath);
            var path = GetFilePath(document.Name);
            if (File.Exists(path) && !overwrite)
                throw new IOException("الگویی با این نام از قبل وجود دارد.");

            File.WriteAllText(path, JsonSerializer.Serialize(document, SerializerOptions));
        }

        public static ChartIndicatorTemplateDocument? Load(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var path = GetFilePath(name);
            if (!File.Exists(path))
                return null;

            var document = JsonSerializer.Deserialize<ChartIndicatorTemplateDocument>(
                File.ReadAllText(path), SerializerOptions);

            if (document == null)
                return null;

            document.Name = name;
            document.Indicators ??= new List<ChartIndicator>();
            return document;
        }

        public static void Delete(IEnumerable<string> names)
        {
            foreach (var name in names.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var path = GetFilePath(name);
                if (File.Exists(path))
                    File.Delete(path);
            }
        }
    }
}