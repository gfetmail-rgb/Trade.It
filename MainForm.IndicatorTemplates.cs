using System.Drawing;
using System.Windows.Forms;

namespace Trade.It
{
    public partial class MainForm
    {
        private void InitializeIndicatorTemplateMenuItems()
        {
            if (indicatorsMenuItem.DropDownItems.ContainsKey("indicatorTemplateSaveMenuItem"))
                return;

            indicatorsMenuItem.DropDownItems.Add(new ToolStripSeparator());

            var save = new ToolStripMenuItem("ذخیره الگو") { Name = "indicatorTemplateSaveMenuItem" };
            var load = new ToolStripMenuItem("بارگذاری الگو") { Name = "indicatorTemplateLoadMenuItem" };
            var delete = new ToolStripMenuItem("حذف الگو") { Name = "indicatorTemplateDeleteMenuItem" };

            save.Click += (_, _) => SaveIndicatorTemplate();
            load.Click += (_, _) => LoadIndicatorTemplate();
            delete.Click += (_, _) => DeleteIndicatorTemplates();

            indicatorsMenuItem.DropDownItems.AddRange(new ToolStripItem[] { save, load, delete });
        }

        private void SaveIndicatorTemplate()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "ذخیره الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var name = TemplateNamePrompt.Show(this, "ذخیره الگو", "نام الگو را وارد کنید:");
            if (string.IsNullOrWhiteSpace(name))
                return;

            name = name.Trim();
            var overwrite = false;
            if (ChartIndicatorTemplateStorage.Exists(name))
            {
                if (MessageBox.Show(this, $"الگوی «{name}» از قبل وجود دارد. جایگزین شود؟",
                    "ذخیره الگو", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;
                overwrite = true;
            }

            try
            {
                ChartIndicatorTemplateStorage.Save(chart.CreateIndicatorTemplateDocument(name), overwrite);
                MessageBox.Show(this, $"الگوی «{name}» ذخیره شد.", "ذخیره الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"ذخیره الگو انجام نشد:\n{ex.Message}", "ذخیره الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadIndicatorTemplate()
        {
            var chart = GetActiveChart();
            if (chart == null || chart.Points.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک چارت فعال باز کنید.", "بارگذاری الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var names = ChartIndicatorTemplateStorage.GetNames();
            if (names.Count == 0)
            {
                MessageBox.Show(this, "هیچ الگویی ذخیره نشده است.", "بارگذاری الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var selected = TemplateSelectionDialog.SelectOne(this, "بارگذاری الگو",
                "الگوی موردنظر را انتخاب کنید:", names);
            if (selected == null)
                return;

            try
            {
                var template = ChartIndicatorTemplateStorage.Load(selected);
                if (template == null)
                    throw new FileNotFoundException("فایل الگو پیدا نشد.");

                var skipped = chart.ApplyIndicatorTemplate(template);
                var message = $"الگوی «{selected}» بارگذاری شد.\n" +
                              $"اندیکاتورهای اعمال‌شده: {template.Indicators.Count - skipped.Count(x => !x.StartsWith("پنل حجم:", StringComparison.Ordinal))}";
                if (skipped.Count > 0)
                    message += "\n\nموارد اعمال‌نشده:\n• " + string.Join("\n• ", skipped);

                MessageBox.Show(this, message, "گزارش بارگذاری الگو",
                    MessageBoxButtons.OK, skipped.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"بارگذاری الگو انجام نشد:\n{ex.Message}", "بارگذاری الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteIndicatorTemplates()
        {
            var names = ChartIndicatorTemplateStorage.GetNames();
            if (names.Count == 0)
            {
                MessageBox.Show(this, "هیچ الگویی برای حذف وجود ندارد.", "حذف الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var dialog = new TemplateDeleteDialog(names);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedNames.Count == 0)
                return;

            var selected = dialog.SelectedNames;
            if (MessageBox.Show(this,
                $"آیا از حذف {selected.Count} الگوی انتخاب‌شده اطمینان دارید؟\nاین عملیات قابل بازگشت نیست.",
                "تأیید حذف الگو", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                ChartIndicatorTemplateStorage.Delete(selected);
                MessageBox.Show(this, $"{selected.Count} الگو حذف شد.", "حذف الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"حذف الگوها کامل نشد:\n{ex.Message}", "حذف الگو",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    internal sealed class TemplateNamePrompt : Form
    {
        private readonly TextBox nameTextBox = new();

        private TemplateNamePrompt(string title, string prompt)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(390, 142);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            var label = new Label { Text = prompt, AutoSize = true, Location = new Point(14, 15) };
            nameTextBox.SetBounds(14, 45, 362, 27);
            var ok = new Button { Text = "ذخیره", DialogResult = DialogResult.OK, Bounds = new Rectangle(206, 94, 80, 30) };
            var cancel = new Button { Text = "انصراف", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(296, 94, 80, 30) };
            Controls.AddRange(new Control[] { label, nameTextBox, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }

        public static string? Show(IWin32Window owner, string title, string prompt)
        {
            using var dialog = new TemplateNamePrompt(title, prompt);
            return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.nameTextBox.Text : null;
        }
    }

    internal sealed class TemplateSelectionDialog : Form
    {
        private readonly ListBox listBox = new();

        private TemplateSelectionDialog(string title, string prompt, IReadOnlyList<string> names)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(390, 330);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            var label = new Label { Text = prompt, AutoSize = true, Location = new Point(12, 12) };
            listBox.SetBounds(12, 40, 366, 235);
            listBox.Items.AddRange(names.Cast<object>().ToArray());
            if (listBox.Items.Count > 0) listBox.SelectedIndex = 0;

            var ok = new Button { Text = "بارگذاری", DialogResult = DialogResult.OK, Bounds = new Rectangle(198, 288, 84, 30) };
            var cancel = new Button { Text = "انصراف", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(294, 288, 84, 30) };
            Controls.AddRange(new Control[] { label, listBox, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }

        public static string? SelectOne(IWin32Window owner, string title, string prompt, IReadOnlyList<string> names)
        {
            using var dialog = new TemplateSelectionDialog(title, prompt, names);
            return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.listBox.SelectedItem?.ToString() : null;
        }
    }

    internal sealed class TemplateDeleteDialog : Form
    {
        private readonly CheckedListBox checkedList = new();
        private readonly CheckBox selectAllCheckBox = new();
        public IReadOnlyList<string> SelectedNames { get; private set; } = Array.Empty<string>();

        public TemplateDeleteDialog(IReadOnlyList<string> names)
        {
            Text = "حذف الگو";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(420, 390);
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            selectAllCheckBox.Text = "انتخاب همه";
            selectAllCheckBox.AutoSize = true;
            selectAllCheckBox.Location = new Point(14, 12);
            selectAllCheckBox.CheckedChanged += (_, _) =>
            {
                for (var i = 0; i < checkedList.Items.Count; i++)
                    checkedList.SetItemChecked(i, selectAllCheckBox.Checked);
            };

            checkedList.SetBounds(14, 42, 392, 280);
            checkedList.CheckOnClick = true;
            checkedList.Items.AddRange(names.Cast<object>().ToArray());
            checkedList.ItemCheck += (_, e) =>
            {
                BeginInvoke(new Action(() =>
                    selectAllCheckBox.Checked = checkedList.CheckedItems.Count == checkedList.Items.Count));
            };

            var delete = new Button { Text = "حذف انتخاب‌شده‌ها", Bounds = new Rectangle(190, 344, 126, 32) };
            var cancel = new Button { Text = "انصراف", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(326, 344, 80, 32) };
            delete.Click += (_, _) =>
            {
                SelectedNames = checkedList.CheckedItems.Cast<object>().Select(x => x.ToString()!).ToList();
                if (SelectedNames.Count == 0)
                {
                    MessageBox.Show(this, "حداقل یک الگو را انتخاب کنید.", "حذف الگو",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            Controls.AddRange(new Control[] { selectAllCheckBox, checkedList, delete, cancel });
            CancelButton = cancel;
        }
    }
}