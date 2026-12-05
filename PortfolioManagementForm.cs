using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Trade.It
{
    public partial class PortfolioManagementForm : Form
    {
        private readonly Dictionary<string, string> portfolioFiles = new(StringComparer.OrdinalIgnoreCase);
        private bool internalUpdate;

        public PortfolioManagementForm()
        {
            InitializeComponent();

            portfoliosListBox.SelectionMode = SelectionMode.MultiExtended;
            portfoliosListBox.MouseClick += PortfoliosListBox_MouseClick;
            reloadButton.Click += ReloadButton_Click;
            deletePortfoliosButton.Click += DeletePortfoliosButton_Click;
            mergePortfoliosButton.Click += MergePortfoliosButton_Click;
            renamePortfolioButton.Click += RenamePortfolioButton_Click;
            deleteSymbolsButton.Click += DeleteSymbolsButton_Click;
            closeButton.Click += CloseButton_Click;

            symbolsGrid.MultiSelect = true;
            symbolsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            symbolsGrid.CellClick += SymbolsGrid_CellClick;

            Load += PortfolioManagementForm_Load;
        }

        private void PortfolioManagementForm_Load(object? sender, EventArgs e)
        {
            LoadPortfolios();
        }

        private void ReloadButton_Click(object? sender, EventArgs e)
        {
            LoadPortfolios();
        }

        private void LoadPortfolios()
        {
            internalUpdate = true;
            try
            {
                portfolioFiles.Clear();
                portfoliosListBox.Items.Clear();
                ClearPortfolioDetails();

                var folder = Path.Combine(AppContext.BaseDirectory, "Portfolios");
                if (!Directory.Exists(folder))
                {
                    statusLabel.Text = "هیچ سبدی وجود ندارد.";
                    return;
                }

                foreach (var file in Directory.GetFiles(folder, "*.json")
                             .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        var json = File.ReadAllText(file);
                        var definition = JsonSerializer.Deserialize<PortfolioDefinition>(json);
                        if (definition == null || string.IsNullOrWhiteSpace(definition.Name))
                            continue;

                        var displayName = definition.Name.Trim();
                        if (portfolioFiles.ContainsKey(displayName))
                            continue;

                        portfolioFiles[displayName] = file;
                        portfoliosListBox.Items.Add(displayName);
                    }
                    catch
                    {
                        // Invalid portfolio files are ignored; other portfolios remain available.
                    }
                }

                statusLabel.Text = portfoliosListBox.Items.Count == 0
                    ? "هیچ سبدی وجود ندارد."
                    : "یک یا چند سبد را انتخاب کنید.";
            }
            finally
            {
                internalUpdate = false;
            }
        }

        private void PortfoliosListBox_MouseClick(object? sender, MouseEventArgs e)
        {
            if (internalUpdate || e.Button != MouseButtons.Left)
                return;

            var index = portfoliosListBox.IndexFromPoint(e.Location);
            if (index < 0 || index >= portfoliosListBox.Items.Count)
                return;

            // The clicked portfolio is always the source of the details panel,
            // while the ListBox keeps all current selections for multi-delete.
            var portfolioName = Convert.ToString(portfoliosListBox.Items[index]);
            if (!string.IsNullOrWhiteSpace(portfolioName) &&
                portfolioFiles.TryGetValue(portfolioName, out var file))
            {
                LoadPortfolio(file);
            }
        }

        private void LoadPortfolio(string file)
        {
            try
            {
                var json = File.ReadAllText(file);
                var definition = JsonSerializer.Deserialize<PortfolioDefinition>(json);
                if (definition == null)
                {
                    ClearPortfolioDetails();
                    statusLabel.Text = "اطلاعات سبد معتبر نیست.";
                    return;
                }

                portfolioNameLabel.Text = definition.Name;
                sourceTypeLabel.Text = definition.FileType;
                dataPathLabel.Text = definition.DataPath;
                symbolSourceLabel.Text = definition.SymbolSource == SymbolSource.FileName
                    ? "نام فایل"
                    : "داخل فایل";
                separatorLabel.Text = GetSeparatorText(definition.Separator);
                timeFormatLabel.Text = definition.NoDateTime ? "—" : definition.TimeFormat;
                dateFormatLabel.Text = definition.NoDateTime ? "—" : definition.DateFormat;
                calendarLabel.Text = definition.NoDateTime
                    ? "—"
                    : definition.Calendar == InputCalendar.Persian ? "شمسی / فارسی" : "میلادی / لاتین";
                headerLabel.Text = definition.HasHeader ? "بله" : "خیر";
                NoDateTimeLabel.Text = definition.NoDateTime ? "بله" : "خیر";

                var symbols = definition.Symbols ?? new List<string>();
                symbolCountLabel.Text = ToPersianDigits(symbols.Count.ToString());

                symbolsGrid.Rows.Clear();
                for (var index = 0; index < symbols.Count; index++)
                    symbolsGrid.Rows.Add(ToPersianDigits((index + 1).ToString()), symbols[index]);

                statusLabel.Text = $"سبد «{definition.Name}» انتخاب شده است.";
            }
            catch (Exception ex)
            {
                ClearPortfolioDetails();
                statusLabel.Text = "خواندن اطلاعات سبد با خطا مواجه شد.";
                MessageBox.Show(this,
                    $"اطلاعات سبد خوانده نشد:\n{ex.Message}",
                    "مدیریت سبد",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        private void SymbolsGrid_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= symbolsGrid.Rows.Count)
                return;

            var symbol = Convert.ToString(symbolsGrid.Rows[e.RowIndex].Cells["symbolNameColumn"].Value)?.Trim();
            if (string.IsNullOrWhiteSpace(symbol))
                return;

            var portfolioName = portfolioNameLabel.Text.Trim();
            if (string.IsNullOrWhiteSpace(portfolioName) || portfolioName == "—" ||
                !portfolioFiles.TryGetValue(portfolioName, out var portfolioFile) || !File.Exists(portfolioFile))
            {
                ClearPreview();
                return;
            }

            try
            {
                var definition = JsonSerializer.Deserialize<PortfolioDefinition>(File.ReadAllText(portfolioFile));
                if (definition == null)
                {
                    ClearPreview();
                    return;
                }

                var dataFiles = GetPortfolioDataFiles(definition).ToList();
                string? matchingFile;
                if (definition.SymbolSource == SymbolSource.FileName)
                    matchingFile = dataFiles.FirstOrDefault(f => string.Equals(Path.GetFileNameWithoutExtension(f), symbol, StringComparison.OrdinalIgnoreCase));
                else
                    matchingFile = dataFiles.FirstOrDefault(f => FileContainsSymbol(f, definition, symbol));

                if (matchingFile == null)
                {
                    ClearPreview();
                    return;
                }

                LoadSymbolPreview(matchingFile, definition, symbol);
            }
            catch (Exception ex)
            {
                ClearPreview();
                MessageBox.Show(this, $"نمایش اطلاعات نماد انجام نشد:\n{ex.Message}", "پیش نمایش", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private IEnumerable<string> GetPortfolioDataFiles(PortfolioDefinition definition)
        {
            if (!Directory.Exists(definition.DataPath))
                yield break;

            var extension = definition.FileType?.Trim().ToUpperInvariant() switch
            {
                "CSV" => ".csv",
                "PRN" => ".prn",
                _ => ".txt"
            };

            foreach (var file in Directory.EnumerateFiles(definition.DataPath, "*" + extension, SearchOption.TopDirectoryOnly)
                         .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase))
                yield return file;
        }

        private bool FileContainsSymbol(string filePath, PortfolioDefinition definition, string symbol)
        {
            var rows = File.ReadLines(filePath, DetectEncoding(filePath))
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => SplitLine(line, definition.Separator))
                .Take(101)
                .ToList();
            if (rows.Count == 0)
                return false;

            var header = definition.HasHeader ? rows[0] : null;
            var dataRows = rows.Skip(definition.HasHeader ? 1 : 0).ToList();
            var symbolColumn = GetSymbolColumn(definition, header);
            return symbolColumn > 0 && dataRows.Any(row => symbolColumn <= row.Length &&
                string.Equals(row[symbolColumn - 1].Trim(), symbol, StringComparison.OrdinalIgnoreCase));
        }

        private void LoadSymbolPreview(string filePath, PortfolioDefinition definition, string symbol)
        {
            var rows = File.ReadLines(filePath, DetectEncoding(filePath))
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => SplitLine(line, definition.Separator))
                .ToList();
            if (rows.Count == 0)
            {
                ClearPreview();
                return;
            }

            var header = definition.HasHeader ? rows[0] : null;
            var dataRows = rows.Skip(definition.HasHeader ? 1 : 0).ToList();
            var width = Math.Min(18, Math.Max(header?.Length ?? 0, dataRows.Count == 0 ? 0 : dataRows.Max(r => r.Length)));
            if (width <= 0)
            {
                ClearPreview();
                return;
            }

            var symbolColumn = GetSymbolColumn(definition, header);
            var selectedRows = definition.SymbolSource == SymbolSource.FileName || symbolColumn <= 0
                ? dataRows
                : dataRows.Where(row => symbolColumn <= row.Length &&
                    string.Equals(row[symbolColumn - 1].Trim(), symbol, StringComparison.OrdinalIgnoreCase)).ToList();

            previewGrid.Rows.Clear();
            for (var i = 0; i < 18; i++)
            {
                var title = header != null && i < header.Length && !string.IsNullOrWhiteSpace(header[i])
                    ? $"{i + 1}: {header[i].Trim()}"
                    : $"ستون {i + 1}";
                previewGrid.Columns[i].HeaderText = title;
                previewGrid.Columns[i].Visible = i < width;
            }

            foreach (var row in selectedRows)
            {
                var values = new object[18];
                for (var i = 0; i < 18; i++)
                    values[i] = i < row.Length ? row[i].Trim() : string.Empty;
                previewGrid.Rows.Add(values);
            }

            previewGroup.Text = selectedRows.Count == 0
                ? $"پیش نمایش — {symbol} (داده‌ای یافت نشد)"
                : $"پیش نمایش — {symbol}";
        }

        private int GetSymbolColumn(PortfolioDefinition definition, string[]? header)
        {
            var mapped = definition.Mappings?.FirstOrDefault(m => string.Equals(m.Field, "نماد", StringComparison.Ordinal));
            if (mapped != null && mapped.Column > 0)
                return mapped.Column;

            if (header != null)
            {
                for (var i = 0; i < header.Length; i++)
                {
                    var h = NormalizeHeader(header[i]);
                    if (h.Contains("tickerfa") || h.Contains("symbol") || h.Contains("ticker") || h.Contains("نماد"))
                        return i + 1;
                }
            }
            return 0;
        }

        private static Encoding DetectEncoding(string filePath)
        {
            using var stream = File.OpenRead(filePath);
            Span<byte> bom = stackalloc byte[4];
            var read = stream.Read(bom);
            if (read >= 3 && bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF) return new UTF8Encoding(true);
            if (read >= 2 && bom[0] == 0xFF && bom[1] == 0xFE) return Encoding.Unicode;
            if (read >= 2 && bom[0] == 0xFE && bom[1] == 0xFF) return Encoding.BigEndianUnicode;
            return new UTF8Encoding(false);
        }

        private static string[] SplitLine(string line, string separator)
        {
            if (separator != ",")
                return line.Split(new[] { separator }, StringSplitOptions.None);

            var result = new List<string>();
            var current = new System.Text.StringBuilder();
            var quoted = false;
            for (var i = 0; i < line.Length; i++)
            {
                var ch = line[i];
                if (ch == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (ch == ',' && !quoted) { result.Add(current.ToString()); current.Clear(); }
                else current.Append(ch);
            }
            result.Add(current.ToString());
            return result.ToArray();
        }

        private static string NormalizeHeader(string value) =>
            value.Trim().Trim('<', '>').Replace("_", string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty).ToLowerInvariant();

        private void ClearPreview()
        {
            previewGrid.Rows.Clear();
            for (var i = 0; i < previewGrid.Columns.Count; i++)
            {
                previewGrid.Columns[i].Visible = false;
                previewGrid.Columns[i].HeaderText = $"ستون {i + 1}";
            }
            previewGroup.Text = "پیش نمایش";
        }


        private void MergePortfoliosButton_Click(object? sender, EventArgs e)
        {
            var selectedNames = portfoliosListBox.SelectedItems.Cast<object>()
                .Select(item => Convert.ToString(item) ?? string.Empty)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (selectedNames.Count < 2)
            {
                MessageBox.Show(this, "برای ادغام، حداقل دو سبد را انتخاب کنید.",
                    "ادغام سبدها", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var selectedDefinitions = new List<(string Name, PortfolioDefinition Definition)>();
                foreach (var name in selectedNames)
                {
                    if (!portfolioFiles.TryGetValue(name, out var file) || !File.Exists(file))
                        throw new InvalidOperationException("فایل سبد «" + name + "» پیدا نشد.");

                    var definition = JsonSerializer.Deserialize<PortfolioDefinition>(File.ReadAllText(file));
                    if (definition == null)
                        throw new InvalidOperationException("اطلاعات سبد «" + name + "» معتبر نیست.");

                    selectedDefinitions.Add((name, definition));
                }

                var reference = selectedDefinitions[0];
                var referencePath = NormalizePortfolioDataPath(reference.Definition.DataPath);
                if (!Directory.Exists(referencePath))
                    throw new InvalidOperationException(
                        "پوشه داده سبد «" + reference.Name + "» وجود ندارد یا قابل دسترسی نیست:\n" + referencePath);

                var differences = new List<string>();
                foreach (var candidate in selectedDefinitions.Skip(1))
                {
                    var fields = GetPortfolioDefinitionDifferences(
                        reference.Definition, candidate.Definition, referencePath);
                    if (fields.Count > 0)
                    {
                        differences.Add("سبد «" + candidate.Name + "» با سبد «" + reference.Name +
                            "» در این مشخصات تفاوت دارد: " + string.Join("، ", fields));
                    }
                }

                if (differences.Count > 0)
                {
                    MessageBox.Show(this,
                        "امکان ادغام سبدها وجود ندارد؛ مشخصات انتخاب‌شده یکسان نیستند.\n\n" +
                        string.Join("\n", differences),
                        "عدم تطابق مشخصات سبدها", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var portfoliosFolder = Path.Combine(AppContext.BaseDirectory, "Portfolios");
                Directory.CreateDirectory(portfoliosFolder);

                var fileNameTimestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var newName = "سبد ادغامی " + fileNameTimestamp;
                var outputFileName = string.Concat(newName.Select(c =>
                    Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)) + ".json";
                var outputFile = Path.Combine(portfoliosFolder, outputFileName);
                var duplicateIndex = 1;

                while (portfolioFiles.ContainsKey(newName) || File.Exists(outputFile))
                {
                    newName = "سبد ادغامی " + fileNameTimestamp + "_" + duplicateIndex;
                    outputFileName = string.Concat(newName.Select(c =>
                        Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)) + ".json";
                    outputFile = Path.Combine(portfoliosFolder, outputFileName);
                    duplicateIndex++;
                }

                var symbols = new List<string>();
                var seenSymbols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in selectedDefinitions)
                {
                    foreach (var symbol in item.Definition.Symbols ?? new List<string>())
                    {
                        var normalizedSymbol = symbol?.Trim();
                        if (!string.IsNullOrWhiteSpace(normalizedSymbol) && seenSymbols.Add(normalizedSymbol))
                            symbols.Add(normalizedSymbol);
                    }
                }

                var mergedDefinition = new PortfolioDefinition
                {
                    Name = newName,
                    SymbolSource = reference.Definition.SymbolSource,
                    DataPath = reference.Definition.DataPath,
                    FileType = reference.Definition.FileType,
                    Separator = reference.Definition.Separator,
                    HasHeader = reference.Definition.HasHeader,
                    NoDateTime = reference.Definition.NoDateTime,
                    Calendar = reference.Definition.Calendar,
                    DateFormat = reference.Definition.DateFormat,
                    TimeFormat = reference.Definition.TimeFormat,
                    Mappings = reference.Definition.Mappings == null
                        ? new List<PortfolioMapping>()
                        : new List<PortfolioMapping>(reference.Definition.Mappings),
                    Symbols = symbols
                };

                var json = JsonSerializer.Serialize(mergedDefinition, new JsonSerializerOptions
                {
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    WriteIndented = true
                });

                using (var stream = new FileStream(outputFile, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(true)))
                    writer.Write(json);

                LoadPortfolios();
                var createdIndex = portfoliosListBox.Items.IndexOf(newName);
                if (createdIndex >= 0)
                {
                    portfoliosListBox.SelectedItem = newName;
                    LoadPortfolio(outputFile);
                }

                statusLabel.Text = "سبد «" + newName + "» با " +
                    ToPersianDigits(symbols.Count.ToString()) + " نماد ایجاد شد.";
                MessageBox.Show(this,
                    "سبد «" + newName + "» با موفقیت ایجاد شد.\nتعداد نمادهای یکتا: " +
                    ToPersianDigits(symbols.Count.ToString()),
                    "ادغام سبدها", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "ادغام سبدها انجام نشد:\n" + ex.Message,
                    "ادغام سبدها", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string NormalizePortfolioDataPath(string? dataPath)
        {
            if (string.IsNullOrWhiteSpace(dataPath))
                throw new InvalidOperationException("مسیر پوشه داده خالی است.");

            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataPath.Trim()));
        }

        private static List<string> GetPortfolioDefinitionDifferences(
            PortfolioDefinition first, PortfolioDefinition other, string normalizedFirstPath)
        {
            var differences = new List<string>();
            string normalizedOtherPath;
            try
            {
                normalizedOtherPath = NormalizePortfolioDataPath(other.DataPath);
            }
            catch
            {
                normalizedOtherPath = string.Empty;
            }

            if (!string.Equals(normalizedFirstPath, normalizedOtherPath, StringComparison.OrdinalIgnoreCase))
                differences.Add("مسیر پوشه داده");
            if (first.SymbolSource != other.SymbolSource) differences.Add("منبع تشخیص نماد");
            if (!string.Equals(first.FileType, other.FileType, StringComparison.Ordinal)) differences.Add("نوع فایل");
            if (!string.Equals(first.Separator, other.Separator, StringComparison.Ordinal)) differences.Add("جداکننده ستون‌ها");
            if (first.HasHeader != other.HasHeader) differences.Add("وجود سرستون");
            if (first.NoDateTime != other.NoDateTime) differences.Add("وضعیت فاقد تاریخ و زمان");
            if (first.Calendar != other.Calendar) differences.Add("نوع تقویم");
            if (!string.Equals(first.DateFormat, other.DateFormat, StringComparison.Ordinal)) differences.Add("قالب تاریخ");
            if (!string.Equals(first.TimeFormat, other.TimeFormat, StringComparison.Ordinal)) differences.Add("قالب زمان");

            var firstMappings = first.Mappings ?? new List<PortfolioMapping>();
            var otherMappings = other.Mappings ?? new List<PortfolioMapping>();
            var mappingsEqual = firstMappings.Count == otherMappings.Count;
            if (mappingsEqual)
            {
                for (var i = 0; i < firstMappings.Count; i++)
                {
                    var left = firstMappings[i];
                    var right = otherMappings[i];
                    if (left == null || right == null)
                    {
                        if (left != right) mappingsEqual = false;
                    }
                    else if (!string.Equals(left.Field, right.Field, StringComparison.Ordinal) ||
                             left.Column != right.Column)
                    {
                        mappingsEqual = false;
                    }
                    if (!mappingsEqual) break;
                }
            }
            if (!mappingsEqual) differences.Add("نگاشت ستون‌ها");
            return differences;
        }

        private string? ShowPortfolioNameDialog(string currentName, string dialogTitle, string prompt)
        {
            using var dialog = new Form
            {
                Text = dialogTitle,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                ClientSize = new Size(390, 142),
                Font = Font
            };

            var promptLabel = new Label
            {
                Text = prompt,
                AutoSize = false,
                Location = new Point(15, 12),
                Size = new Size(360, 28),
                TextAlign = ContentAlignment.MiddleRight
            };
            var nameTextBox = new TextBox
            {
                Location = new Point(15, 44),
                Size = new Size(360, 28),
                RightToLeft = RightToLeft.Yes,
                Text = currentName
            };
            var okButton = new Button
            {
                Text = "تأیید",
                DialogResult = DialogResult.OK,
                Location = new Point(275, 91),
                Size = new Size(100, 36)
            };
            var cancelButton = new Button
            {
                Text = "انصراف",
                DialogResult = DialogResult.Cancel,
                Location = new Point(165, 91),
                Size = new Size(100, 36)
            };

            dialog.Controls.Add(promptLabel);
            dialog.Controls.Add(nameTextBox);
            dialog.Controls.Add(okButton);
            dialog.Controls.Add(cancelButton);
            dialog.AcceptButton = okButton;
            dialog.CancelButton = cancelButton;
            dialog.Shown += (_, _) => nameTextBox.Focus();

            return dialog.ShowDialog(this) == DialogResult.OK ? nameTextBox.Text : null;
        }

        private void RenamePortfolioButton_Click(object? sender, EventArgs e)
        {
            var selectedNames = portfoliosListBox.SelectedItems.Cast<object>()
                .Select(item => Convert.ToString(item) ?? string.Empty)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (selectedNames.Count != 1)
            {
                MessageBox.Show(this, "برای تغییر نام، فقط یک سبد را انتخاب کنید.",
                    "تغییر نام سبد", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var currentName = selectedNames[0];
            if (!portfolioFiles.TryGetValue(currentName, out var sourceFile) || !File.Exists(sourceFile))
            {
                MessageBox.Show(this, "فایل سبد انتخاب‌شده پیدا نشد.",
                    "تغییر نام سبد", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                var definition = JsonSerializer.Deserialize<PortfolioDefinition>(File.ReadAllText(sourceFile));
                if (definition == null)
                    throw new InvalidOperationException("اطلاعات سبد معتبر نیست.");

                var newName = ShowPortfolioNameDialog(
                    definition.Name,
                    "تغییر نام سبد",
                    "نام جدید سبد را وارد کنید:");

                if (newName == null)
                    return;

                newName = newName.Trim();
                if (newName.Length == 0)
                {
                    MessageBox.Show(this, "نام سبد نمی‌تواند خالی باشد.",
                        "نام نامعتبر", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (portfolioFiles.Any(item =>
                    !string.Equals(item.Key, currentName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(item.Key, newName, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show(this, "سبدی با نام «" + newName + "» از قبل وجود دارد.",
                        "نام تکراری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var folder = Path.GetDirectoryName(sourceFile)
                    ?? throw new InvalidOperationException("مسیر فایل سبد معتبر نیست.");
                var safeFileName = string.Concat(newName.Select(c =>
                    Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                var targetFile = Path.Combine(folder, safeFileName + ".json");
                var sameFile = string.Equals(
                    Path.GetFullPath(sourceFile),
                    Path.GetFullPath(targetFile),
                    StringComparison.OrdinalIgnoreCase);

                if (!sameFile && File.Exists(targetFile))
                {
                    MessageBox.Show(this, "فایلی با نام مقصد از قبل وجود دارد.",
                        "نام فایل تکراری", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                definition.Name = newName;
                var json = JsonSerializer.Serialize(definition, new JsonSerializerOptions
                {
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    WriteIndented = true
                });

                var temporaryFile = targetFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(temporaryFile, json, new UTF8Encoding(true));
                    File.Move(temporaryFile, targetFile, true);
                    if (!sameFile)
                        File.Delete(sourceFile);
                }
                finally
                {
                    if (File.Exists(temporaryFile))
                        File.Delete(temporaryFile);
                }

                LoadPortfolios();
                var newIndex = portfoliosListBox.Items.IndexOf(newName);
                if (newIndex >= 0)
                {
                    portfoliosListBox.SelectedItem = newName;
                    LoadPortfolio(targetFile);
                }

                statusLabel.Text = "نام سبد به «" + newName + "» تغییر کرد.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "تغییر نام سبد انجام نشد:\n" + ex.Message,
                    "تغییر نام سبد", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeletePortfoliosButton_Click(object? sender, EventArgs e)
        {
            var selectedPortfolios = portfoliosListBox.SelectedItems
                .Cast<object>()
                .Select(item => Convert.ToString(item) ?? string.Empty)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(name => portfolioFiles.ContainsKey(name))
                .ToList();

            if (selectedPortfolios.Count == 0)
            {
                MessageBox.Show(this,
                    "ابتدا یک یا چند سبد را انتخاب کنید.",
                    "حذف سبد",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var portfolioText = selectedPortfolios.Count == 1
                ? $"سبد «{selectedPortfolios[0]}»"
                : $"{ToPersianDigits(selectedPortfolios.Count.ToString())} سبد انتخاب‌شده";

            var result = MessageBox.Show(this,
                $"آیا از حذف {portfolioText} مطمئن هستید؟\nاین عملیات قابل بازگشت نیست.",
                "حذف سبد",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (result != DialogResult.Yes)
                return;

            try
            {
                var deletedCount = 0;
                var missingCount = 0;

                foreach (var portfolioName in selectedPortfolios)
                {
                    var file = portfolioFiles[portfolioName];
                    if (!File.Exists(file))
                    {
                        missingCount++;
                        continue;
                    }

                    File.Delete(file);
                    deletedCount++;
                }

                LoadPortfolios();

                if (deletedCount > 0 && missingCount == 0)
                    statusLabel.Text = selectedPortfolios.Count == 1
                        ? "سبد با موفقیت حذف شد."
                        : "سبدهای انتخاب‌شده با موفقیت حذف شدند.";
                else if (deletedCount > 0)
                    statusLabel.Text = "سبدهای موجود حذف شدند و فهرست به‌روزرسانی شد.";
                else
                    statusLabel.Text = "هیچ‌یک از فایل‌های سبدهای انتخاب‌شده پیدا نشد.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    $"حذف سبد انجام نشد:\n{ex.Message}",
                    "حذف سبد",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void DeleteSymbolsButton_Click(object? sender, EventArgs e)
        {
            // Symbol deletion always applies to the portfolio whose details are currently displayed.
            var portfolioName = portfolioNameLabel.Text.Trim();
            if (string.IsNullOrWhiteSpace(portfolioName) ||
                portfolioName == "—" ||
                !portfolioFiles.TryGetValue(portfolioName, out var file))
            {
                MessageBox.Show(this,
                    "ابتدا روی سبد موردنظر کلیک کنید.",
                    "حذف نماد",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var selectedRows = symbolsGrid.SelectedRows
                .Cast<DataGridViewRow>()
                .Where(row => !row.IsNewRow)
                .OrderBy(row => row.Index)
                .ToList();

            if (selectedRows.Count == 0)
            {
                MessageBox.Show(this,
                    "ابتدا یک یا چند نماد را انتخاب کنید.",
                    "حذف نماد",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            var selectedSymbols = selectedRows
                .Select(row => Convert.ToString(row.Cells["symbolNameColumn"].Value) ?? string.Empty)
                .Where(symbol => !string.IsNullOrWhiteSpace(symbol))
                .ToList();

            var symbolText = selectedSymbols.Count == 1
                ? $"نماد «{selectedSymbols[0]}»"
                : $"{ToPersianDigits(selectedSymbols.Count.ToString())} نماد انتخاب‌شده";

            var result = MessageBox.Show(this,
                $"آیا از حذف {symbolText} از سبد «{portfolioName}» مطمئن هستید؟",
                "حذف نماد",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (result != DialogResult.Yes)
                return;

            try
            {
                if (!File.Exists(file))
                {
                    LoadPortfolios();
                    MessageBox.Show(this,
                        "فایل سبد پیدا نشد و فهرست سبدها به‌روزرسانی شد.",
                        "حذف نماد",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                var json = File.ReadAllText(file);
                var definition = JsonSerializer.Deserialize<PortfolioDefinition>(json);
                if (definition == null)
                {
                    MessageBox.Show(this,
                        "اطلاعات سبد معتبر نیست.",
                        "حذف نماد",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }

                var symbols = definition.Symbols ?? new List<string>();
                var symbolsToRemove = new HashSet<string>(selectedSymbols, StringComparer.OrdinalIgnoreCase);
                definition.Symbols = symbols
                    .Where(symbol => !symbolsToRemove.Contains(symbol))
                    .ToList();

                var updatedJson = JsonSerializer.Serialize(definition, new JsonSerializerOptions
                {
                    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    WriteIndented = true
                });
                File.WriteAllText(file, updatedJson, new System.Text.UTF8Encoding(true));

                LoadPortfolio(file);
                statusLabel.Text = selectedSymbols.Count == 1
                    ? "نماد با موفقیت حذف شد."
                    : "نمادهای انتخاب‌شده با موفقیت حذف شدند.";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    $"حذف نماد انجام نشد:\n{ex.Message}",
                    "حذف نماد",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ClearPortfolioDetails()
        {
            portfolioNameLabel.Text = "—";
            sourceTypeLabel.Text = "—";
            dataPathLabel.Text = "—";
            symbolSourceLabel.Text = "—";
            separatorLabel.Text = "—";
            timeFormatLabel.Text = "—";
            dateFormatLabel.Text = "—";
            calendarLabel.Text = "—";
            headerLabel.Text = "—";
            NoDateTimeLabel.Text = "—";
            symbolCountLabel.Text = "۰";
            symbolsGrid.Rows.Clear();
            ClearPreview();
        }

        private static string GetSeparatorText(string separator)
        {
            return separator switch
            {
                "," => "کاما (,) ",
                ";" => "سمی‌کالن (;) ",
                "\t" => "Tab",
                "|" => "Pipe (|)",
                _ => separator
            };
        }

        private static string ToPersianDigits(string value)
        {
            return value
                .Replace('0', '۰')
                .Replace('1', '۱')
                .Replace('2', '۲')
                .Replace('3', '۳')
                .Replace('4', '۴')
                .Replace('5', '۵')
                .Replace('6', '۶')
                .Replace('7', '۷')
                .Replace('8', '۸')
                .Replace('9', '۹');
        }

        private void CloseButton_Click(object? sender, EventArgs e)
        {
            Close();
        }
    }
}
