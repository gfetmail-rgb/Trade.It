namespace Trade.It
{
    partial class PortfolioManagementForm
    {
        private System.ComponentModel.IContainer components = null;
        private Button reloadButton;
        private Label portfolioNameCaption;
        private Label portfolioNameLabel;
        private Label sourceTypeCaption;
        private Label sourceTypeLabel;
        private Label dataPathCaption;
        private Label dataPathLabel;
        private Label symbolSourceCaption;
        private Label symbolSourceLabel;
        private Label separatorCaption;
        private Label separatorLabel;
        private Label timeFormatCaption;
        private Label timeFormatLabel;
        private Label dateFormatCaption;
        private Label dateFormatLabel;
        private Label headerCaption;
        private Label headerLabel;
        private Label calendarCaption;
        private Label calendarLabel;
        private Label symbolCountCaption;
        private Label symbolCountLabel;
        private Label existingTitleLabel;
        private ListBox portfoliosListBox;
        private Button deletePortfoliosButton;
        private Button mergePortfoliosButton;
        private Button renamePortfolioButton;
        private Label symbolsTitleLabel;
        private DataGridView symbolsGrid;
        private DataGridViewTextBoxColumn symbolRowColumn;
        private DataGridViewTextBoxColumn symbolNameColumn;
        private Button deleteSymbolsButton;
        private Label statusLabel;
        private Button closeButton;
        private GroupBox previewGroup;
        private DataGridView previewGrid;
        private DataGridViewTextBoxColumn previewColumn1;
        private DataGridViewTextBoxColumn previewColumn2;
        private DataGridViewTextBoxColumn previewColumn3;
        private DataGridViewTextBoxColumn previewColumn4;
        private DataGridViewTextBoxColumn previewColumn5;
        private DataGridViewTextBoxColumn previewColumn6;
        private DataGridViewTextBoxColumn previewColumn7;
        private DataGridViewTextBoxColumn previewColumn8;
        private DataGridViewTextBoxColumn previewColumn9;
        private DataGridViewTextBoxColumn previewColumn10;
        private DataGridViewTextBoxColumn previewColumn11;
        private DataGridViewTextBoxColumn previewColumn12;
        private DataGridViewTextBoxColumn previewColumn13;
        private DataGridViewTextBoxColumn previewColumn14;
        private DataGridViewTextBoxColumn previewColumn15;
        private DataGridViewTextBoxColumn previewColumn16;
        private DataGridViewTextBoxColumn previewColumn17;
        private DataGridViewTextBoxColumn previewColumn18;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            reloadButton = new Button();
            portfolioNameCaption = new Label();
            portfolioNameLabel = new Label();
            sourceTypeCaption = new Label();
            sourceTypeLabel = new Label();
            dataPathCaption = new Label();
            dataPathLabel = new Label();
            symbolSourceCaption = new Label();
            symbolSourceLabel = new Label();
            separatorCaption = new Label();
            separatorLabel = new Label();
            timeFormatCaption = new Label();
            timeFormatLabel = new Label();
            dateFormatCaption = new Label();
            dateFormatLabel = new Label();
            headerCaption = new Label();
            headerLabel = new Label();
            calendarCaption = new Label();
            calendarLabel = new Label();
            symbolCountCaption = new Label();
            symbolCountLabel = new Label();
            existingTitleLabel = new Label();
            portfoliosListBox = new ListBox();
            deletePortfoliosButton = new Button();
            mergePortfoliosButton = new Button();
            renamePortfolioButton = new Button();
            symbolsTitleLabel = new Label();
            symbolsGrid = new DataGridView();
            symbolRowColumn = new DataGridViewTextBoxColumn();
            symbolNameColumn = new DataGridViewTextBoxColumn();
            deleteSymbolsButton = new Button();
            statusLabel = new Label();
            closeButton = new Button();
            previewGroup = new GroupBox();
            previewGrid = new DataGridView();
            previewColumn1 = new DataGridViewTextBoxColumn();
            previewColumn2 = new DataGridViewTextBoxColumn();
            previewColumn3 = new DataGridViewTextBoxColumn();
            previewColumn4 = new DataGridViewTextBoxColumn();
            previewColumn5 = new DataGridViewTextBoxColumn();
            previewColumn6 = new DataGridViewTextBoxColumn();
            previewColumn7 = new DataGridViewTextBoxColumn();
            previewColumn8 = new DataGridViewTextBoxColumn();
            previewColumn9 = new DataGridViewTextBoxColumn();
            previewColumn10 = new DataGridViewTextBoxColumn();
            previewColumn11 = new DataGridViewTextBoxColumn();
            previewColumn12 = new DataGridViewTextBoxColumn();
            previewColumn13 = new DataGridViewTextBoxColumn();
            previewColumn14 = new DataGridViewTextBoxColumn();
            previewColumn15 = new DataGridViewTextBoxColumn();
            previewColumn16 = new DataGridViewTextBoxColumn();
            previewColumn17 = new DataGridViewTextBoxColumn();
            previewColumn18 = new DataGridViewTextBoxColumn();
            groupBox1 = new GroupBox();
            NoDateTimeLabel = new Label();
            label2 = new Label();
            ((System.ComponentModel.ISupportInitialize)symbolsGrid).BeginInit();
            previewGroup.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)previewGrid).BeginInit();
            groupBox1.SuspendLayout();
            SuspendLayout();
            // 
            // reloadButton
            // 
            reloadButton.Anchor = AnchorStyles.Bottom;
            reloadButton.Location = new Point(717, 916);
            reloadButton.Name = "reloadButton";
            reloadButton.Size = new Size(110, 41);
            reloadButton.TabIndex = 1;
            reloadButton.Text = "بازنشانی";
            // 
            // portfolioNameCaption
            // 
            portfolioNameCaption.Location = new Point(727, 51);
            portfolioNameCaption.Name = "portfolioNameCaption";
            portfolioNameCaption.Size = new Size(100, 34);
            portfolioNameCaption.TabIndex = 3;
            portfolioNameCaption.Text = "نام سبد:";
            portfolioNameCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // portfolioNameLabel
            // 
            portfolioNameLabel.BorderStyle = BorderStyle.FixedSingle;
            portfolioNameLabel.Location = new Point(421, 51);
            portfolioNameLabel.Name = "portfolioNameLabel";
            portfolioNameLabel.Size = new Size(300, 34);
            portfolioNameLabel.TabIndex = 4;
            portfolioNameLabel.Text = "—";
            portfolioNameLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // sourceTypeCaption
            // 
            sourceTypeCaption.Location = new Point(727, 169);
            sourceTypeCaption.Name = "sourceTypeCaption";
            sourceTypeCaption.Size = new Size(135, 34);
            sourceTypeCaption.TabIndex = 5;
            sourceTypeCaption.Text = "نوع فایل داده:";
            sourceTypeCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // sourceTypeLabel
            // 
            sourceTypeLabel.BorderStyle = BorderStyle.FixedSingle;
            sourceTypeLabel.Location = new Point(421, 169);
            sourceTypeLabel.Name = "sourceTypeLabel";
            sourceTypeLabel.Size = new Size(300, 34);
            sourceTypeLabel.TabIndex = 6;
            sourceTypeLabel.Text = "—";
            sourceTypeLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // dataPathCaption
            // 
            dataPathCaption.Location = new Point(727, 91);
            dataPathCaption.Name = "dataPathCaption";
            dataPathCaption.Size = new Size(100, 34);
            dataPathCaption.TabIndex = 7;
            dataPathCaption.Text = "مسیر داده:";
            dataPathCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // dataPathLabel
            // 
            dataPathLabel.AutoEllipsis = true;
            dataPathLabel.BorderStyle = BorderStyle.FixedSingle;
            dataPathLabel.Location = new Point(421, 91);
            dataPathLabel.Name = "dataPathLabel";
            dataPathLabel.Size = new Size(300, 34);
            dataPathLabel.TabIndex = 8;
            dataPathLabel.Text = "—";
            dataPathLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // symbolSourceCaption
            // 
            symbolSourceCaption.Location = new Point(726, 130);
            symbolSourceCaption.Name = "symbolSourceCaption";
            symbolSourceCaption.Size = new Size(129, 34);
            symbolSourceCaption.TabIndex = 11;
            symbolSourceCaption.Text = "منبع نام نماد:";
            symbolSourceCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // symbolSourceLabel
            // 
            symbolSourceLabel.BorderStyle = BorderStyle.FixedSingle;
            symbolSourceLabel.Location = new Point(421, 130);
            symbolSourceLabel.Name = "symbolSourceLabel";
            symbolSourceLabel.Size = new Size(300, 34);
            symbolSourceLabel.TabIndex = 12;
            symbolSourceLabel.Text = "—";
            symbolSourceLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // separatorCaption
            // 
            separatorCaption.Location = new Point(229, 51);
            separatorCaption.Name = "separatorCaption";
            separatorCaption.Size = new Size(100, 34);
            separatorCaption.TabIndex = 13;
            separatorCaption.Text = "جداکننده:";
            separatorCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // separatorLabel
            // 
            separatorLabel.BorderStyle = BorderStyle.FixedSingle;
            separatorLabel.Location = new Point(11, 51);
            separatorLabel.Name = "separatorLabel";
            separatorLabel.Size = new Size(204, 34);
            separatorLabel.TabIndex = 14;
            separatorLabel.Text = "—";
            separatorLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // timeFormatCaption
            // 
            timeFormatCaption.Location = new Point(229, 208);
            timeFormatCaption.Name = "timeFormatCaption";
            timeFormatCaption.Size = new Size(111, 34);
            timeFormatCaption.TabIndex = 15;
            timeFormatCaption.Text = "فرمت زمان:";
            timeFormatCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // timeFormatLabel
            // 
            timeFormatLabel.BorderStyle = BorderStyle.FixedSingle;
            timeFormatLabel.Location = new Point(11, 208);
            timeFormatLabel.Name = "timeFormatLabel";
            timeFormatLabel.Size = new Size(204, 34);
            timeFormatLabel.TabIndex = 16;
            timeFormatLabel.Text = "—";
            timeFormatLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // dateFormatCaption
            // 
            dateFormatCaption.Location = new Point(229, 168);
            dateFormatCaption.Name = "dateFormatCaption";
            dateFormatCaption.Size = new Size(122, 34);
            dateFormatCaption.TabIndex = 17;
            dateFormatCaption.Text = "فرمت تاریخ:";
            dateFormatCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // dateFormatLabel
            // 
            dateFormatLabel.BorderStyle = BorderStyle.FixedSingle;
            dateFormatLabel.Location = new Point(11, 168);
            dateFormatLabel.Name = "dateFormatLabel";
            dateFormatLabel.Size = new Size(204, 34);
            dateFormatLabel.TabIndex = 18;
            dateFormatLabel.Text = "—";
            dateFormatLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // headerCaption
            // 
            headerCaption.Location = new Point(727, 208);
            headerCaption.Name = "headerCaption";
            headerCaption.Size = new Size(100, 34);
            headerCaption.TabIndex = 19;
            headerCaption.Text = "Header:";
            headerCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // headerLabel
            // 
            headerLabel.BorderStyle = BorderStyle.FixedSingle;
            headerLabel.Location = new Point(421, 208);
            headerLabel.Name = "headerLabel";
            headerLabel.Size = new Size(300, 34);
            headerLabel.TabIndex = 20;
            headerLabel.Text = "—";
            headerLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // calendarCaption
            // 
            calendarCaption.Location = new Point(232, 128);
            calendarCaption.Name = "calendarCaption";
            calendarCaption.Size = new Size(100, 34);
            calendarCaption.TabIndex = 21;
            calendarCaption.Text = "تقویم:";
            calendarCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // calendarLabel
            // 
            calendarLabel.BorderStyle = BorderStyle.FixedSingle;
            calendarLabel.Location = new Point(11, 128);
            calendarLabel.Name = "calendarLabel";
            calendarLabel.Size = new Size(204, 34);
            calendarLabel.TabIndex = 22;
            calendarLabel.Text = "—";
            calendarLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // symbolCountCaption
            // 
            symbolCountCaption.Location = new Point(726, 251);
            symbolCountCaption.Name = "symbolCountCaption";
            symbolCountCaption.Size = new Size(100, 34);
            symbolCountCaption.TabIndex = 23;
            symbolCountCaption.Text = "تعداد نماد:";
            symbolCountCaption.TextAlign = ContentAlignment.MiddleRight;
            // 
            // symbolCountLabel
            // 
            symbolCountLabel.BorderStyle = BorderStyle.FixedSingle;
            symbolCountLabel.Location = new Point(421, 251);
            symbolCountLabel.Name = "symbolCountLabel";
            symbolCountLabel.Size = new Size(300, 34);
            symbolCountLabel.TabIndex = 24;
            symbolCountLabel.Text = "۰";
            symbolCountLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // existingTitleLabel
            // 
            existingTitleLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            existingTitleLabel.Location = new Point(1213, 9);
            existingTitleLabel.Name = "existingTitleLabel";
            existingTitleLabel.Size = new Size(180, 34);
            existingTitleLabel.TabIndex = 25;
            existingTitleLabel.Text = "سبدهای موجود";
            existingTitleLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // portfoliosListBox
            // 
            portfoliosListBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            portfoliosListBox.IntegralHeight = false;
            portfoliosListBox.ItemHeight = 28;
            portfoliosListBox.Location = new Point(920, 49);
            portfoliosListBox.Name = "portfoliosListBox";
            portfoliosListBox.Size = new Size(442, 216);
            portfoliosListBox.TabIndex = 26;
            // 
            // deletePortfoliosButton
            // 
            deletePortfoliosButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            deletePortfoliosButton.Location = new Point(1250, 271);
            deletePortfoliosButton.Name = "deletePortfoliosButton";
            deletePortfoliosButton.Size = new Size(112, 44);
            deletePortfoliosButton.TabIndex = 27;
            deletePortfoliosButton.Text = "حذف سبد";
            // 
            // mergePortfoliosButton
            // 
            mergePortfoliosButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            mergePortfoliosButton.Location = new Point(1128, 271);
            mergePortfoliosButton.Name = "mergePortfoliosButton";
            mergePortfoliosButton.Size = new Size(112, 44);
            mergePortfoliosButton.TabIndex = 35;
            mergePortfoliosButton.Text = "ادغام";
            // 
            // renamePortfolioButton
            // 
            renamePortfolioButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            renamePortfolioButton.Location = new Point(1006, 271);
            renamePortfolioButton.Name = "renamePortfolioButton";
            renamePortfolioButton.Size = new Size(112, 44);
            renamePortfolioButton.TabIndex = 36;
            renamePortfolioButton.Text = "تغییر نام";
            // 
            // symbolsTitleLabel
            // 
            symbolsTitleLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            symbolsTitleLabel.Location = new Point(1271, 353);
            symbolsTitleLabel.Name = "symbolsTitleLabel";
            symbolsTitleLabel.Size = new Size(127, 34);
            symbolsTitleLabel.TabIndex = 28;
            symbolsTitleLabel.Text = "نمادهای سبد";
            symbolsTitleLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // symbolsGrid
            // 
            symbolsGrid.AllowUserToAddRows = false;
            symbolsGrid.AllowUserToDeleteRows = false;
            symbolsGrid.BackgroundColor = SystemColors.Window;
            symbolsGrid.ColumnHeadersHeight = 34;
            symbolsGrid.Columns.AddRange(new DataGridViewColumn[] { symbolRowColumn, symbolNameColumn });
            symbolsGrid.Location = new Point(20, 390);
            symbolsGrid.Name = "symbolsGrid";
            symbolsGrid.ReadOnly = true;
            symbolsGrid.RightToLeft = RightToLeft.Yes;
            symbolsGrid.RowHeadersVisible = false;
            symbolsGrid.RowHeadersWidth = 62;
            symbolsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            symbolsGrid.Size = new Size(1368, 186);
            symbolsGrid.TabIndex = 29;
            // 
            // symbolRowColumn
            // 
            symbolRowColumn.HeaderText = "ردیف";
            symbolRowColumn.MinimumWidth = 8;
            symbolRowColumn.Name = "symbolRowColumn";
            symbolRowColumn.ReadOnly = true;
            symbolRowColumn.Width = 90;
            // 
            // symbolNameColumn
            // 
            symbolNameColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            symbolNameColumn.HeaderText = "نماد";
            symbolNameColumn.MinimumWidth = 8;
            symbolNameColumn.Name = "symbolNameColumn";
            symbolNameColumn.ReadOnly = true;
            // 
            // deleteSymbolsButton
            // 
            deleteSymbolsButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            deleteSymbolsButton.Location = new Point(1281, 582);
            deleteSymbolsButton.Name = "deleteSymbolsButton";
            deleteSymbolsButton.Size = new Size(107, 45);
            deleteSymbolsButton.TabIndex = 30;
            deleteSymbolsButton.Text = "حذف نماد";
            // 
            // statusLabel
            // 
            statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            statusLabel.Font = new Font("Segoe UI", 9F);
            statusLabel.Location = new Point(920, 318);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new Size(442, 28);
            statusLabel.TabIndex = 31;
            statusLabel.Text = "هیچ سبدی انتخاب نشده است.";
            statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // closeButton
            // 
            closeButton.Anchor = AnchorStyles.Bottom;
            closeButton.Location = new Point(568, 916);
            closeButton.Name = "closeButton";
            closeButton.Size = new Size(125, 41);
            closeButton.TabIndex = 32;
            closeButton.Text = "بستن";
            // 
            // previewGroup
            // 
            previewGroup.Controls.Add(previewGrid);
            previewGroup.Location = new Point(20, 642);
            previewGroup.Name = "previewGroup";
            previewGroup.Size = new Size(1368, 270);
            previewGroup.TabIndex = 34;
            previewGroup.TabStop = false;
            previewGroup.Text = "پیش نمایش";
            // 
            // previewGrid
            // 
            previewGrid.AllowUserToAddRows = false;
            previewGrid.AllowUserToDeleteRows = false;
            previewGrid.BackgroundColor = SystemColors.Window;
            previewGrid.ColumnHeadersHeight = 34;
            previewGrid.Columns.AddRange(new DataGridViewColumn[] { previewColumn1, previewColumn2, previewColumn3, previewColumn4, previewColumn5, previewColumn6, previewColumn7, previewColumn8, previewColumn9, previewColumn10, previewColumn11, previewColumn12, previewColumn13, previewColumn14, previewColumn15, previewColumn16, previewColumn17, previewColumn18 });
            previewGrid.Dock = DockStyle.Fill;
            previewGrid.Location = new Point(3, 30);
            previewGrid.Name = "previewGrid";
            previewGrid.ReadOnly = true;
            previewGrid.RightToLeft = RightToLeft.Yes;
            previewGrid.RowHeadersVisible = false;
            previewGrid.RowHeadersWidth = 62;
            previewGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            previewGrid.Size = new Size(1362, 237);
            previewGrid.TabIndex = 0;
            // 
            // previewColumn1
            // 
            previewColumn1.HeaderText = "ستون 1";
            previewColumn1.MinimumWidth = 8;
            previewColumn1.Name = "previewColumn1";
            previewColumn1.ReadOnly = true;
            previewColumn1.Width = 120;
            // 
            // previewColumn2
            // 
            previewColumn2.HeaderText = "ستون 2";
            previewColumn2.MinimumWidth = 8;
            previewColumn2.Name = "previewColumn2";
            previewColumn2.ReadOnly = true;
            previewColumn2.Width = 120;
            // 
            // previewColumn3
            // 
            previewColumn3.HeaderText = "ستون 3";
            previewColumn3.MinimumWidth = 8;
            previewColumn3.Name = "previewColumn3";
            previewColumn3.ReadOnly = true;
            previewColumn3.Width = 120;
            // 
            // previewColumn4
            // 
            previewColumn4.HeaderText = "ستون 4";
            previewColumn4.MinimumWidth = 8;
            previewColumn4.Name = "previewColumn4";
            previewColumn4.ReadOnly = true;
            previewColumn4.Width = 120;
            // 
            // previewColumn5
            // 
            previewColumn5.HeaderText = "ستون 5";
            previewColumn5.MinimumWidth = 8;
            previewColumn5.Name = "previewColumn5";
            previewColumn5.ReadOnly = true;
            previewColumn5.Width = 120;
            // 
            // previewColumn6
            // 
            previewColumn6.HeaderText = "ستون 6";
            previewColumn6.MinimumWidth = 8;
            previewColumn6.Name = "previewColumn6";
            previewColumn6.ReadOnly = true;
            previewColumn6.Width = 120;
            // 
            // previewColumn7
            // 
            previewColumn7.HeaderText = "ستون 7";
            previewColumn7.MinimumWidth = 8;
            previewColumn7.Name = "previewColumn7";
            previewColumn7.ReadOnly = true;
            previewColumn7.Width = 120;
            // 
            // previewColumn8
            // 
            previewColumn8.HeaderText = "ستون 8";
            previewColumn8.MinimumWidth = 8;
            previewColumn8.Name = "previewColumn8";
            previewColumn8.ReadOnly = true;
            previewColumn8.Width = 120;
            // 
            // previewColumn9
            // 
            previewColumn9.HeaderText = "ستون 9";
            previewColumn9.MinimumWidth = 8;
            previewColumn9.Name = "previewColumn9";
            previewColumn9.ReadOnly = true;
            previewColumn9.Width = 120;
            // 
            // previewColumn10
            // 
            previewColumn10.HeaderText = "ستون 10";
            previewColumn10.MinimumWidth = 8;
            previewColumn10.Name = "previewColumn10";
            previewColumn10.ReadOnly = true;
            previewColumn10.Width = 120;
            // 
            // previewColumn11
            // 
            previewColumn11.HeaderText = "ستون 11";
            previewColumn11.MinimumWidth = 8;
            previewColumn11.Name = "previewColumn11";
            previewColumn11.ReadOnly = true;
            previewColumn11.Width = 120;
            // 
            // previewColumn12
            // 
            previewColumn12.HeaderText = "ستون 12";
            previewColumn12.MinimumWidth = 8;
            previewColumn12.Name = "previewColumn12";
            previewColumn12.ReadOnly = true;
            previewColumn12.Width = 120;
            // 
            // previewColumn13
            // 
            previewColumn13.HeaderText = "ستون 13";
            previewColumn13.MinimumWidth = 8;
            previewColumn13.Name = "previewColumn13";
            previewColumn13.ReadOnly = true;
            previewColumn13.Width = 120;
            // 
            // previewColumn14
            // 
            previewColumn14.HeaderText = "ستون 14";
            previewColumn14.MinimumWidth = 8;
            previewColumn14.Name = "previewColumn14";
            previewColumn14.ReadOnly = true;
            previewColumn14.Width = 120;
            // 
            // previewColumn15
            // 
            previewColumn15.HeaderText = "ستون 15";
            previewColumn15.MinimumWidth = 8;
            previewColumn15.Name = "previewColumn15";
            previewColumn15.ReadOnly = true;
            previewColumn15.Width = 120;
            // 
            // previewColumn16
            // 
            previewColumn16.HeaderText = "ستون 16";
            previewColumn16.MinimumWidth = 8;
            previewColumn16.Name = "previewColumn16";
            previewColumn16.ReadOnly = true;
            previewColumn16.Width = 120;
            // 
            // previewColumn17
            // 
            previewColumn17.HeaderText = "ستون 17";
            previewColumn17.MinimumWidth = 8;
            previewColumn17.Name = "previewColumn17";
            previewColumn17.ReadOnly = true;
            previewColumn17.Width = 120;
            // 
            // previewColumn18
            // 
            previewColumn18.HeaderText = "ستون 18";
            previewColumn18.MinimumWidth = 8;
            previewColumn18.Name = "previewColumn18";
            previewColumn18.ReadOnly = true;
            previewColumn18.Width = 120;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(NoDateTimeLabel);
            groupBox1.Controls.Add(label2);
            groupBox1.Controls.Add(dataPathCaption);
            groupBox1.Controls.Add(symbolCountCaption);
            groupBox1.Controls.Add(headerCaption);
            groupBox1.Controls.Add(timeFormatCaption);
            groupBox1.Controls.Add(dateFormatLabel);
            groupBox1.Controls.Add(dateFormatCaption);
            groupBox1.Controls.Add(separatorLabel);
            groupBox1.Controls.Add(separatorCaption);
            groupBox1.Controls.Add(calendarLabel);
            groupBox1.Controls.Add(calendarCaption);
            groupBox1.Controls.Add(sourceTypeLabel);
            groupBox1.Controls.Add(sourceTypeCaption);
            groupBox1.Controls.Add(portfolioNameLabel);
            groupBox1.Controls.Add(portfolioNameCaption);
            groupBox1.Controls.Add(symbolSourceCaption);
            groupBox1.Controls.Add(dataPathLabel);
            groupBox1.Controls.Add(symbolCountLabel);
            groupBox1.Controls.Add(headerLabel);
            groupBox1.Controls.Add(timeFormatLabel);
            groupBox1.Controls.Add(symbolSourceLabel);
            groupBox1.Location = new Point(12, 12);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(868, 306);
            groupBox1.TabIndex = 33;
            groupBox1.TabStop = false;
            groupBox1.Text = "پارامترهای سبد:";
            // 
            // NoDateTimeLabel
            // 
            NoDateTimeLabel.BorderStyle = BorderStyle.FixedSingle;
            NoDateTimeLabel.Location = new Point(11, 91);
            NoDateTimeLabel.Name = "NoDateTimeLabel";
            NoDateTimeLabel.Size = new Size(204, 34);
            NoDateTimeLabel.TabIndex = 26;
            NoDateTimeLabel.Text = "—";
            NoDateTimeLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label2
            // 
            label2.Location = new Point(229, 91);
            label2.Name = "label2";
            label2.Size = new Size(176, 34);
            label2.TabIndex = 25;
            label2.Text = "فاقد تاریخ و زمان؟:";
            label2.TextAlign = ContentAlignment.MiddleRight;
            // 
            // PortfolioManagementForm
            // 
            ClientSize = new Size(1400, 964);
            Controls.Add(groupBox1);
            Controls.Add(deleteSymbolsButton);
            Controls.Add(reloadButton);
            Controls.Add(portfoliosListBox);
            Controls.Add(existingTitleLabel);
            Controls.Add(deletePortfoliosButton);
            Controls.Add(mergePortfoliosButton);
            Controls.Add(renamePortfolioButton);
            Controls.Add(symbolsTitleLabel);
            Controls.Add(symbolsGrid);
            Controls.Add(previewGroup);
            Controls.Add(statusLabel);
            Controls.Add(closeButton);
            Font = new Font("Segoe UI", 10F);
            MinimumSize = new Size(1100, 700);
            Name = "PortfolioManagementForm";
            RightToLeft = RightToLeft.Yes;
            StartPosition = FormStartPosition.CenterParent;
            Text = "مدیریت سبدها";
            ((System.ComponentModel.ISupportInitialize)symbolsGrid).EndInit();
            previewGroup.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)previewGrid).EndInit();
            groupBox1.ResumeLayout(false);
            ResumeLayout(false);
        }
        private GroupBox groupBox1;
        private Label NoDateTimeLabel;
        private Label label2;
    }
}