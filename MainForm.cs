using System.Drawing;
﻿using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace Trade.It
{
    /*internal sealed class FullScreenToggleButton : Button
    {
        private bool active;

        public bool Active
        {
            get => active;
            set => active = value;
        }
    }*/


    public partial class MainForm : Form
    {
        private sealed class FilterRunContext
        {
            private readonly Func<string, List<string[]>> _reader;

            private readonly Dictionary<string, Lazy<List<string[]>>> _cache =
                new(StringComparer.OrdinalIgnoreCase);

            public FilterRunContext(Func<string, List<string[]>> reader)
            {
                _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            }

            public List<string[]> GetRows(string symbol)
            {
                if (!_cache.TryGetValue(symbol, out var lazyRows))
                {
                    lazyRows = new Lazy<List<string[]>>(
                        () => _reader(symbol),
                        System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);

                    _cache.Add(symbol, lazyRows);
                }

                return lazyRows.Value;
            }
        }

        private readonly Dictionary<string, PortfolioDefinition> loadedPortfolios = new(StringComparer.OrdinalIgnoreCase);
        // انتخاب‌ها مستقل از ردیف‌های فعلی جدول نگهداری می‌شوند تا جست‌وجو و فیلتر آن‌ها را از بین نبرد.
        private readonly HashSet<string> selectedStockSymbols = new(StringComparer.OrdinalIgnoreCase);
        private bool internalPortfolioUpdate;
        private string? displayedPortfolioName;
        private bool tradingStatusFilterInitialized;
        private bool resettingFilters;
        private bool comparisonFiltersInitialized;
        private bool comparisonFilterEventsAttached;
        private bool ohlcChangeFilterEventsAttached;
        private bool filtersApplied;
        private readonly bool[] filter1GroupApplied = new bool[10];
        private Button statusApplyButton1 = null!;
        private Button statusClearButton1 = null!;
        private Button nameApplyButton1 = null!;
        private Button nameClearButton1 = null!;
        private Button volumeApplyButton1 = null!;
        private Button volumeClearButton1 = null!;
        private Button pastDaysApplyButton1 = null!;
        private Button pastDaysClearButton1 = null!;
        private Button comparisonApplyButton1 = null!;
        private Button comparisonClearButton1 = null!;
        private Button comparisonApplyButton2 = null!;
        private Button comparisonClearButton2 = null!;
        private Button comparisonApplyButton3 = null!;
        private Button comparisonClearButton3 = null!;
        private Button ohlcApplyButton1 = null!;
        private Button ohlcClearButton1 = null!;
        private bool filters2Applied;
        private readonly bool[] filter2GroupApplied = new bool[7];
        private readonly bool[] filter4GroupApplied = new bool[4];
        private int latestTradeDateLoadVersion;
        private Button filterApplyButton;
        private TextBox textBox1;

        private readonly HashSet<string> appliedMarketNodeIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> marketFilterExplicitNodeIds = new(StringComparer.OrdinalIgnoreCase);
        private List<MarketStructureNode> marketFilterStructureNodes = new();
        private bool updatingMarketFilterTree;
        private bool handlingMarketFilterMouseCheck;
        private bool marketFiltersEnabled;

        public MainForm()
        {
            InitializeComponent();

            // Runtime-only icon state registration; keep InitializeComponent designer-safe.
            if (System.ComponentModel.LicenseManager.UsageMode != System.ComponentModel.LicenseUsageMode.Designtime)
                RegisterChartToolbarIcons();
            else
                ChartToolbarIcons.FitImages(chartToolbarPanel);

            if (System.ComponentModel.LicenseManager.UsageMode != System.ComponentModel.LicenseUsageMode.Designtime)
                chartTabControl.TabPages.Remove(navigationTabPage);

            // Ensure cell tooltips are enabled so CellToolTipTextNeeded is displayed.
            stocksDataGridView.ShowCellToolTips = true;

            marketFilterTreeView.BeforeCheck += MarketFilterTreeView_BeforeCheck;
            marketFilterTreeView.NodeMouseClick += MarketFilterTreeView_NodeMouseClick;
            marketFilterTreeView.AfterCheck += MarketFilterTreeView_AfterCheck;
            marketSearchTextBox.TextChanged += (_, _) => RebuildMarketFilterTreeForSearch();

            marketApplyButton.Click += (_, _) =>
            {
                ClearDisplayedChartIfAny();

                if (marketFiltersEnabled)
                {
                    marketFiltersEnabled = false;
                    marketApplyButton.Text = "تایید";
                    SetMarketFiltersLocked(false);
                    ClearAppliedMarketFiltersOnly();
                    ApplyTradingStatusFilterWithWaitCursor();
                    return;
                }

                appliedMarketNodeIds.Clear();
                foreach (var nodeId in marketFilterExplicitNodeIds)
                    appliedMarketNodeIds.Add(nodeId);

                marketFiltersEnabled = true;
                marketApplyButton.Text = "خاموش";
                SetMarketFiltersLocked(true);

                if (!string.IsNullOrWhiteSpace(displayedPortfolioName) &&
                    loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition))
                {
                    ApplyTradingStatusFilterWithWaitCursor();
                }
            };

            SetMarketFiltersLocked(false);

            comparison2ApplyButton1.Click += (_, _) => ApplyFilter2Group(1);
            comparison2ClearButton1.Click += (_, _) => ClearFilter2Group(1);
            comparison2ApplyButton2.Click += (_, _) => ApplyFilter2Group(2);
            comparison2ClearButton2.Click += (_, _) => ClearFilter2Group(2);
            comparison2ApplyButton3.Click += (_, _) => ApplyFilter2Group(3);
            comparison2ClearButton3.Click += (_, _) => ClearFilter2Group(3);
            comparisonRangeApplyButton1.Click += (_, _) => ApplyFilter2Group(4);
            comparisonRangeClearButton1.Click += (_, _) => ClearFilter2Group(4);
            comparisonRangeApplyButton2.Click += (_, _) => ApplyFilter2Group(5);
            comparisonRangeClearButton2.Click += (_, _) => ClearFilter2Group(5);
            comparisonRangeApplyButton3.Click += (_, _) => ApplyFilter2Group(6);
            comparisonRangeClearButton3.Click += (_, _) => ClearFilter2Group(6);
            comparisonRangeApplyButton4.Click += (_, _) => ApplyFilter2Group(7);
            comparisonRangeClearButton4.Click += (_, _) => ClearFilter2Group(7);
            maApplyButton3.Click += (_, _) => ApplyFilter3Group(0);
            maClearButton3.Click += (_, _) => ClearFilter3Group(0);
            rsiApplyButton3.Click += (_, _) => ApplyFilter3Group(1);
            rsiClearButton3.Click += (_, _) => ClearFilter3Group(1);
            distanceApplyButton3.Click += (_, _) => ApplyFilter3Group(2);
            distanceClearButton3.Click += (_, _) => ClearFilter3Group(2);
            volumePriceApplyButton3.Click += (_, _) => ApplyFilter3Group(3);
            volumePriceClearButton3.Click += (_, _) => ClearFilter3Group(3);
            trendStrengthApplyButton3.Click += (_, _) => ApplyFilter3Group(4);
            trendStrengthClearButton3.Click += (_, _) => ClearFilter3Group(4);
            statusApplyButton1.Click += (_, _) => ApplyFilter1Group(0);
            statusClearButton1.Click += (_, _) => ClearFilter1Group(0);
            nameApplyButton1.Click += (_, _) => ApplyFilter1Group(1);
            nameClearButton1.Click += (_, _) => ClearFilter1Group(1);
            volumeApplyButton1.Click += (_, _) => ApplyFilter1Group(2);
            volumeClearButton1.Click += (_, _) => ClearFilter1Group(2);
            candleVolumeRatioApply1.Click += (_, _) => ApplyFilter1Group(8);
            candleVolumeRatioClear1.Click += (_, _) => ClearFilter1Group(8);
            volumeTrendApplyButton1.Click += (_, _) => ApplyFilter1Group(9);
            volumeTrendClearButton1.Click += (_, _) => ClearFilter1Group(9);
            pastDaysApplyButton1.Click += (_, _) => ApplyFilter1Group(3);
            pastDaysClearButton1.Click += (_, _) => ClearFilter1Group(3);
            comparisonApplyButton1.Click += (_, _) => ApplyFilter1Group(4);
            comparisonClearButton1.Click += (_, _) => ClearFilter1Group(4);
            comparisonApplyButton2.Click += (_, _) => ApplyFilter1Group(5);
            comparisonClearButton2.Click += (_, _) => ClearFilter1Group(5);
            comparisonApplyButton3.Click += (_, _) => ApplyFilter1Group(6);
            comparisonClearButton3.Click += (_, _) => ClearFilter1Group(6);
            ohlcApplyButton1.Click += (_, _) => ApplyFilter1Group(7);
            ohlcClearButton1.Click += (_, _) => ClearFilter1Group(7);
            aoApplyButton4.Click += (_, _) => ApplyFilter4Group(0);
            aoClearButton4.Click += (_, _) => ClearFilter4Group(0);
            macdApplyButton4.Click += (_, _) => ApplyFilter4Group(1);
            macdClearButton4.Click += (_, _) => ClearFilter4Group(1);
            ichimokuApplyButton4.Click += (_, _) => ApplyFilter4Group(2);
            ichimokuClearButton4.Click += (_, _) => ClearFilter4Group(2);
            stochRsiApplyButton4.Click += (_, _) => ApplyFilter4Group(3);
            stochRsiClearButton4.Click += (_, _) => ClearFilter4Group(3);

            marketClearButton.Click += (_, _) =>
            {
                ClearDisplayedChartIfAny();
                ClearMarketSelections();

                if (!string.IsNullOrWhiteSpace(displayedPortfolioName) &&
                    loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition))
                {
                    ApplyTradingStatusFilterWithWaitCursor();
                }
            };
            // The WinForms designer creates MainForm inside the design-tools process.
            // Runtime-only initialization must not execute while the designer is loading.
            if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime)
                return;

            LoadMarketFilterItemsFromSymbolDefinition();

            mainMenuStrip.RightToLeft = RightToLeft.Yes;
            InitializeIndicatorMenuRuntime();

            portfolioDefinitionMenuItem.Click += (_, _) =>
            {
                using var form = new PortfolioDefinitionForm();
                form.ShowDialog(this);
                RefreshPortfolioListAndClearSelection();
            };

            portfolioManagementMenuItem.Click += (_, _) =>
            {
                using var form = new PortfolioManagementForm();
                form.ShowDialog(this);
                RefreshPortfolioListAndClearSelection();
            };

            marketStructureMenuItem.Click += (_, _) =>
            {
                using var form = new MarketStructureForm();
                form.ShowDialog(this);
                LoadMarketFilterItemsFromSymbolDefinition();
            };

            portfolioComboBox.SelectedIndexChanged += PortfolioComboBox_SelectedIndexChanged;
            newPortfolioButton.Click += NewPortfolioButton_Click;
            refreshButton.Click += RefreshStocksButton_Click;
            refreshButtonPortfolio.Click += RefreshPortfolioButton_Click;
            deleteButton.Click += DeleteButton_Click;
            symbolsPrintButton.Click += SymbolsPrintButton_Click;
            symbolsExcelButton.Click += SymbolsExcelButton_Click;
            selectAllCheckBox.CheckedChanged += SelectAllCheckBox_CheckedChanged;
            selectNoneCheckBox.CheckedChanged += SelectNoneCheckBox_CheckedChanged;
            stocksDataGridView.CurrentCellDirtyStateChanged += StocksDataGridView_CurrentCellDirtyStateChanged;
            stocksDataGridView.KeyDown += StocksDataGridView_KeyDownForChartNavigation;
            stocksDataGridView.CellValueChanged += StocksDataGridView_CellValueChanged;
            stocksDataGridView.CellToolTipTextNeeded += StocksDataGridView_CellToolTipTextNeeded;
            stocksDataGridView.CellMouseEnter += StocksDataGridView_CellMouseEnter;
            Load += MainForm_Portfolios_Load;
            fullScreenChartButton.Click += FullScreenChartButton_Click;

            AttachOhlcChangeFilterEvents();
            InitializeFilterComboEmptyOptions();
            stocksDataGridView.RowsAdded += (_, _) => { UpdateStocksGridCount(); UpdateFilterCounts(); };
            stocksDataGridView.RowsRemoved += (_, _) => { UpdateStocksGridCount(); UpdateFilterCounts(); };
            UpdateStocksGridCount();

        }

        private void RestoreAppliedMarketFilters()
        {
            marketFilterExplicitNodeIds.Clear();
            foreach (var nodeId in appliedMarketNodeIds)
                marketFilterExplicitNodeIds.Add(nodeId);

            RefreshMarketFilterTreeChecks();
        }

        private void SetMarketFiltersLocked(bool locked)
        {
            var hasPortfolio = !string.IsNullOrWhiteSpace(displayedPortfolioName) &&
                loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition) &&
                definition?.Symbols?.Any(s => !string.IsNullOrWhiteSpace(s)) == true;

            // بدون سبد دارای نماد، هیچ‌یک از کنترل‌های تب بازارها قابل استفاده نیست.
            marketFilterTreeView.Enabled = hasPortfolio && !locked;
            marketSearchTextBox.Enabled = hasPortfolio && !locked;
            marketClearButton.Enabled = hasPortfolio && !locked;
            // دکمه تأیید/خاموش در حالت قفل نیز باید برای خاموش‌کردن فیلتر فعال بماند.
            marketApplyButton.Enabled = hasPortfolio;
        }

        private void ClearAppliedMarketFiltersOnly()
        {
            appliedMarketNodeIds.Clear();
        }

        private void ClearMarketSelections()
        {
            appliedMarketNodeIds.Clear();
            marketFilterExplicitNodeIds.Clear();

            updatingMarketFilterTree = true;
            try
            {
                foreach (TreeNode node in GetAllTreeNodes(marketFilterTreeView))
                    node.Checked = false;
            }
            finally
            {
                updatingMarketFilterTree = false;
            }

        }

        private void MarketFilterTreeView_BeforeCheck(object? sender, TreeViewCancelEventArgs e)
        {
            if (updatingMarketFilterTree || handlingMarketFilterMouseCheck)
                return;

            // The native TreeView checkbox handling is unreliable with the RTL layout
            // used by this form. We handle the checkbox click explicitly below.
            e.Cancel = true;
        }

        private void MarketFilterTreeView_NodeMouseClick(object? sender, TreeNodeMouseClickEventArgs e)
        {
            if (updatingMarketFilterTree)
                return;

            var hit = marketFilterTreeView.HitTest(e.Location);
            if (hit.Node != e.Node || (hit.Location & TreeViewHitTestLocations.StateImage) == 0)
                return;

            handlingMarketFilterMouseCheck = true;
            try
            {
                e.Node.Checked = !e.Node.Checked;
            }
            finally
            {
                handlingMarketFilterMouseCheck = false;
            }
        }

        private void MarketFilterTreeView_AfterCheck(object? sender, TreeViewEventArgs e)
        {
            if (updatingMarketFilterTree || e.Node?.Tag is not string nodeId ||
                string.IsNullOrWhiteSpace(nodeId))
                return;

            updatingMarketFilterTree = true;
            try
            {
                if (e.Node.Checked)
                {
                    // Checking a node means selecting the complete branch below it.
                    SetMarketFilterTreeNodeAndDescendantsChecked(e.Node, true);

                    // Recalculate all ancestors from the changed node upward.
                    // A parent is checked only when all of its direct children
                    // are checked. This also restores the parent checkmark when
                    // the last previously-unchecked child is checked again.
                    var parent = e.Node.Parent;
                    while (parent != null)
                    {
                        parent.Checked = parent.Nodes.Cast<TreeNode>().All(child => child.Checked) &&
                            (string.IsNullOrWhiteSpace(marketSearchTextBox.Text) || IsMarketFilterNodeFullyVisible(parent));
                        parent = parent.Parent;
                    }
                }
                else
                {
                    // Unchecking a child removes the selection from that child
                    // and clears its ancestors, while leaving sibling branches alone.
                    SetMarketFilterTreeNodeAndDescendantsChecked(e.Node, false);
                    var parent = e.Node.Parent;
                    while (parent != null)
                    {
                        parent.Checked = false;
                        parent = parent.Parent;
                    }
                }

                RebuildMarketFilterExplicitNodeIdsFromTree();
            }
            finally
            {
                updatingMarketFilterTree = false;
            }
        }

        private void SetMarketFilterTreeNodeAndDescendantsChecked(TreeNode node, bool isChecked)
        {
            node.Checked = isChecked;

            foreach (TreeNode child in node.Nodes)
                SetMarketFilterTreeNodeAndDescendantsChecked(child, isChecked);
        }

        private void RebuildMarketFilterExplicitNodeIdsFromTree()
        {
            // Keep selections belonging to nodes hidden by the current search.
            var visibleNodeIds = GetAllTreeNodes(marketFilterTreeView)
                .Select(node => node.Tag as string)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var hiddenSelections = marketFilterExplicitNodeIds
                .Where(id => !visibleNodeIds.Contains(id))
                .ToList();

            marketFilterExplicitNodeIds.Clear();
            foreach (var nodeId in hiddenSelections)
                marketFilterExplicitNodeIds.Add(nodeId);

            foreach (TreeNode root in marketFilterTreeView.Nodes)
                CollectMarketFilterExplicitSelections(root);
        }

        private bool CollectMarketFilterExplicitSelections(TreeNode node)
        {
            if (node.Nodes.Count == 0 && !HasMarketFilterChildren(node))
            {
                if (node.Checked)
                    AddMarketFilterExplicitNode(node);

                return node.Checked;
            }

            // A filtered ancestor can have no visible children while its real
            // children are hidden. Never treat that partial node as a leaf.
            if (node.Nodes.Count == 0)
                return false;

            var allChildrenFullySelected = true;

            // Visit children even when this parent is unchecked. A user can
            // select an individual market or board without selecting its root.
            foreach (TreeNode child in node.Nodes)
            {
                if (!CollectMarketFilterExplicitSelections(child))
                    allChildrenFullySelected = false;
            }

            if (node.Checked && allChildrenFullySelected && IsMarketFilterNodeFullyVisible(node))
            {
                // The parent represents the complete selected branch.
                // Remove its descendants from the explicit set so that a
                // derived parent checkmark is never mistaken for a separate
                // filter criterion.
                foreach (TreeNode descendant in GetTreeNodeAndChildren(node))
                {
                    if (descendant == node)
                        continue;

                    if (descendant.Tag is string descendantId &&
                        !string.IsNullOrWhiteSpace(descendantId))
                    {
                        marketFilterExplicitNodeIds.Remove(descendantId);
                    }
                }

                AddMarketFilterExplicitNode(node);
                return true;
            }

            return false;
        }

        private void AddMarketFilterExplicitNode(TreeNode node)
        {
            if (node.Tag is string nodeId && !string.IsNullOrWhiteSpace(nodeId))
                marketFilterExplicitNodeIds.Add(nodeId);
        }

        private void LoadMarketFilterItemsFromSymbolDefinition()
        {
            var data = MarketStructureStore.Load();
            marketFilterStructureNodes = data.Nodes.ToList();
            RebuildMarketFilterTreeForSearch();

            var validMarketNodeIds = data.Nodes
                .Select(x => x.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            appliedMarketNodeIds.RemoveWhere(x =>
                !validMarketNodeIds.Contains(x));

            marketFilterExplicitNodeIds.Clear();
            foreach (var nodeId in appliedMarketNodeIds)
                marketFilterExplicitNodeIds.Add(nodeId);

            RefreshMarketFilterTreeChecks();
        }

        private void RebuildMarketFilterTreeForSearch()
        {
            var query = NormalizeMarketSearchText(marketSearchTextBox.Text);
            marketFilterTreeView.BeginUpdate();
            try
            {
                marketFilterTreeView.Nodes.Clear();

                var roots = marketFilterStructureNodes
                    .Where(x => string.IsNullOrWhiteSpace(x.ParentId))
                    .OrderBy(x => x.SortOrder);

                foreach (var root in roots)
                {
                    var filteredNode = CreateFilteredMarketFilterTreeNode(
                        root, marketFilterStructureNodes, query);
                    if (filteredNode != null)
                        marketFilterTreeView.Nodes.Add(filteredNode);
                }

                if (!string.IsNullOrEmpty(query))
                    marketFilterTreeView.ExpandAll();
            }
            finally
            {
                marketFilterTreeView.EndUpdate();
            }

            // Explicit selections are stored by stable node ID, not by the
            // currently visible TreeNode instances, so filtering cannot erase them.
            RefreshMarketFilterTreeChecks();
        }

        private static TreeNode? CreateFilteredMarketFilterTreeNode(
            MarketStructureNode item,
            IReadOnlyList<MarketStructureNode> allNodes,
            string query)
        {
            if (string.IsNullOrEmpty(query) ||
                NormalizeMarketSearchText(item.Title).Contains(query, StringComparison.Ordinal))
            {
                return CreateMarketFilterTreeNode(item, allNodes);
            }

            var matchingChildren = allNodes
                .Where(x => string.Equals(x.ParentId, item.Id, StringComparison.Ordinal))
                .OrderBy(x => x.SortOrder)
                .Select(child => CreateFilteredMarketFilterTreeNode(child, allNodes, query))
                .Where(child => child != null)
                .ToList();

            if (matchingChildren.Count == 0)
                return null;

            var node = new TreeNode(item.Title)
            {
                Name = item.Id,
                Tag = item.Id
            };
            foreach (var child in matchingChildren)
                node.Nodes.Add(child!);

            return node;
        }

        private static string NormalizeMarketSearchText(string? value)
        {
            return (value ?? string.Empty)
                .Trim()
                .Replace('ي', 'ی')
                .Replace('ك', 'ک')
                .ToLowerInvariant();
        }

        private static TreeNode CreateMarketFilterTreeNode(
            MarketStructureNode item,
            IReadOnlyList<MarketStructureNode> allNodes)
        {
            var node = new TreeNode(item.Title)
            {
                Name = item.Id,
                Tag = item.Id
            };

            foreach (var child in allNodes
                .Where(x => string.Equals(x.ParentId, item.Id, StringComparison.Ordinal))
                .OrderBy(x => x.SortOrder))
            {
                node.Nodes.Add(CreateMarketFilterTreeNode(child, allNodes));
            }

            return node;
        }

        private static IEnumerable<TreeNode> GetAllTreeNodes(TreeView treeView)
        {
            foreach (TreeNode root in treeView.Nodes)
            {
                foreach (var node in GetTreeNodeAndChildren(root))
                    yield return node;
            }
        }

        private static IEnumerable<TreeNode> GetTreeNodeAndChildren(TreeNode node)
        {
            yield return node;

            foreach (TreeNode child in node.Nodes)
            {
                foreach (var descendant in GetTreeNodeAndChildren(child))
                    yield return descendant;
            }
        }

        private void RefreshMarketFilterTreeChecks()
        {
            updatingMarketFilterTree = true;
            try
            {
                foreach (TreeNode node in GetAllTreeNodes(marketFilterTreeView))
                    node.Checked = false;

                foreach (var nodeId in marketFilterExplicitNodeIds)
                {
                    var node = FindMarketFilterTreeNode(nodeId);
                    if (node != null)
                        SetMarketFilterTreeNodeAndDescendantsChecked(node, true);
                }

                // Keep parent checkmarks consistent with their children.
                // A parent is checked only when all of its direct children are checked.
                if (string.IsNullOrWhiteSpace(marketSearchTextBox.Text))
                {
                    foreach (TreeNode root in marketFilterTreeView.Nodes)
                        SyncMarketFilterParentChecks(root);
                }
            }
            finally
            {
                updatingMarketFilterTree = false;
            }
        }

        private bool HasMarketFilterChildren(TreeNode node)
        {
            var nodeId = node.Tag as string ?? node.Name;
            return marketFilterStructureNodes.Any(x =>
                string.Equals(x.ParentId, nodeId, StringComparison.Ordinal));
        }

        private bool IsMarketFilterNodeFullyVisible(TreeNode node)
        {
            var nodeId = node.Tag as string ?? node.Name;
            var actualChildren = marketFilterStructureNodes
                .Where(x => string.Equals(x.ParentId, nodeId, StringComparison.Ordinal))
                .ToList();

            if (actualChildren.Count != node.Nodes.Count)
                return false;

            foreach (TreeNode child in node.Nodes)
            {
                if (!IsMarketFilterNodeFullyVisible(child))
                    return false;
            }

            return true;
        }

        private static bool SyncMarketFilterParentChecks(TreeNode node)
        {
            foreach (TreeNode child in node.Nodes)
                SyncMarketFilterParentChecks(child);

            if (node.Nodes.Count == 0)
                return node.Checked;

            var allChildrenChecked = true;
            foreach (TreeNode child in node.Nodes)
            {
                if (!child.Checked)
                {
                    allChildrenChecked = false;
                    break;
                }
            }

            node.Checked = allChildrenChecked;
            return node.Checked;
        }

        private TreeNode? FindMarketFilterTreeNode(string nodeId)
        {
            foreach (TreeNode root in marketFilterTreeView.Nodes)
            {
                var found = FindMarketFilterTreeNode(root, nodeId);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static TreeNode? FindMarketFilterTreeNode(TreeNode node, string nodeId)
        {
            var currentId = node.Tag as string ?? node.Name;
            if (string.Equals(currentId, nodeId, StringComparison.OrdinalIgnoreCase))
                return node;

            foreach (TreeNode child in node.Nodes)
            {
                var found = FindMarketFilterTreeNode(child, nodeId);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static bool MatchesSelection(string? value, HashSet<string> selected)
        {
            if (selected.Count == 0)
                return true;

            return selected.Contains(SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(value));
        }

        private void InitializeFilterComboEmptyOptions()
        {
            var filterCombos = new[]
            {
                nameComboBox,
                volumeRatioOperatorComboBox,
                pastDaysStatusComboBox,
                comparisonFirstComboBox1, comparisonOperatorComboBox1, comparisonSecondComboBox1,
                comparisonFirstComboBox2, comparisonOperatorComboBox2, comparisonSecondComboBox2,
                comparisonFirstComboBox3, comparisonOperatorComboBox3, comparisonSecondComboBox3,
                ohlcChangeFieldComboBox, ohlcChangeDirectionComboBox,
                comparison2FirstComboBox1, comparison2OperatorComboBox1, comparison2SecondComboBox1,
                comparison2FirstComboBox2, comparison2OperatorComboBox2, comparison2SecondComboBox2,
                comparison2FirstComboBox3, comparison2OperatorComboBox3, comparison2SecondComboBox3,
                comparisonRangeFirstComboBox1, comparisonRangeOperatorComboBox1, comparisonRangeSecondComboBox1,
                comparisonRangeFirstComboBox2, comparisonRangeOperatorComboBox2, comparisonRangeSecondComboBox2,
                comparisonRangeFirstComboBox3, comparisonRangeOperatorComboBox3, comparisonRangeSecondComboBox3,
                comparisonRangeFirstComboBox4, comparisonRangeOperatorComboBox4, comparisonRangeSecondComboBox4
            };

            foreach (var comboBox in filterCombos)
            {
                if (comboBox.Items.Count == 0 || !string.IsNullOrEmpty(comboBox.Items[0]?.ToString()))
                    comboBox.Items.Insert(0, string.Empty);
                comboBox.SelectedIndex = -1;
            }
        }

        private void IndividualFilterClearButton_Click(object? sender, EventArgs e)
        {
            if (sender is Button button && button.Tag is string filterKey)
                ClearIndividualFilter(filterKey);
        }

        private void ClearIndividualFilter(string filterKey)
        {
            resettingFilters = true;
            try
            {
                switch (filterKey)
                {
                    case "trading":
                        statusAllRadio.Checked = true;
                        statusPositiveRadio.Checked = false;
                        statusNegativeRadio.Checked = false;
                        break;
                    case "name":
                        nameTextBox.Clear();
                        nameComboBox.SelectedIndex = -1;
                        break;
                    case "volume":
                        volumeRatioTextBox.Clear();
                        volumeRatioOperatorComboBox.SelectedIndex = -1;
                        textBox1.Clear();
                        break;
                    case "pastDays":
                        pastDaysTextBox.Clear();
                        pastDaysStatusComboBox.SelectedIndex = -1;
                        break;
                    case "comparison7":
                        ClearComparisonFilterControls(comparisonFirstComboBox1, comparisonFirstTextBox1, comparisonOperatorComboBox1, comparisonSecondComboBox1, comparisonSecondTextBox1);
                        break;
                    case "comparison8":
                        ClearComparisonFilterControls(comparisonFirstComboBox2, comparisonFirstTextBox2, comparisonOperatorComboBox2, comparisonSecondComboBox2, comparisonSecondTextBox2);
                        break;
                    case "comparison9":
                        ClearComparisonFilterControls(comparisonFirstComboBox3, comparisonFirstTextBox3, comparisonOperatorComboBox3, comparisonSecondComboBox3, comparisonSecondTextBox3);
                        break;
                    case "ohlcChange":
                        ohlcChangeFieldComboBox.SelectedIndex = -1;
                        ohlcChangeDaysTextBox.Clear();
                        ohlcChangePercentTextBox.Clear();
                        ohlcChangeDirectionComboBox.SelectedIndex = -1;
                        break;
                }
            }
            finally
            {
                resettingFilters = false;
            }

            NameFilterChanged(this, EventArgs.Empty);
            UpdateFilterControlAvailability();
        }

        private static void ClearComparisonFilterControls(ComboBox firstFieldComboBox, TextBox firstOffsetTextBox, ComboBox operatorComboBox, ComboBox secondFieldComboBox, TextBox secondOffsetTextBox)
        {
            firstFieldComboBox.SelectedIndex = -1;
            firstOffsetTextBox.Clear();
            operatorComboBox.SelectedIndex = -1;
            secondFieldComboBox.SelectedIndex = -1;
            secondOffsetTextBox.Clear();
        }

        private bool isFullScreenChart;

        private void FullScreenChartButton_Click(object? sender, EventArgs e)
        {
            mainSplitContainer.Panel1Collapsed = !mainSplitContainer.Panel1Collapsed;
            isFullScreenChart = mainSplitContainer.Panel1Collapsed;
            ApplyFullScreenChartButtonStyle();
        }
        private void ApplyFullScreenChartButtonStyle()
        {
            fullScreenChartButton.Active = isFullScreenChart;
            ChartToolbarIcons.SetActive(fullScreenChartButton, isFullScreenChart);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            if (comparisonFiltersInitialized)
                return;

            comparisonFiltersInitialized = true;
            ConfigureComparisonFilterControls();
            BeginInvoke(new Action(AttachComparisonFilterEvents));
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (tradingStatusFilterInitialized)
                return;

            tradingStatusFilterInitialized = true;
            InitializeFilterStatusDisplay();
            statusAllRadio.CheckedChanged += TradingStatusFilterChanged;
            statusPositiveRadio.CheckedChanged += TradingStatusFilterChanged;
            statusNegativeRadio.CheckedChanged += TradingStatusFilterChanged;
            portfolioComboBox.SelectedIndexChanged += TradingStatusPortfolioChanged;
            refreshButton.Click += TradingStatusRefreshChanged;
            nameComboBox.SelectedIndexChanged += NameFilterChanged;
            nameTextBox.TextChanged += NameFilterChanged;
            symbolSearchTextBox.TextChanged += SymbolSearchTextBox_TextChanged;
            symbolSearchClearButton.Click += (_, _) => symbolSearchTextBox.Clear();
            volumeRatioTextBox.TextChanged += AdditionalFilterChanged;
            volumeRatioOperatorComboBox.SelectedIndexChanged += AdditionalFilterChanged;
            textBox1.TextChanged += AdditionalFilterChanged;
            pastDaysTextBox.TextChanged += AdditionalFilterChanged;
            pastDaysStatusComboBox.SelectedIndexChanged += AdditionalFilterChanged;
            clearFiltersButton.Click += (_, _) => ClearAllFiltersInTab(1);
            clearAllFiltersButton2.Click += (_, _) => ClearAllFiltersInTab(2);
            clearFiltersButton3.Click += (_, _) => ClearAllFiltersInTab(3);
            clearAllFiltersButton4.Click += (_, _) => ClearAllFiltersInTab(4);
            controlTabControl.SelectedIndexChanged += FilterTabSelected;
            UpdateFilterControlAvailability();
        }

        private void MainForm_Portfolios_Load(object? sender, EventArgs e)
        {
            RefreshPortfolioListAndClearSelection();
        }

        private void RefreshPortfolioButton_Click(object? sender, EventArgs e)
        {
            RefreshPortfolioListAndClearSelection();
        }

        private void RefreshStocksButton_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName))
            {
                stocksDataGridView.Rows.Clear();
                UpdateSelectionControls();
                return;
            }

            var folder = Path.Combine(AppContext.BaseDirectory, "Portfolios");
            if (!Directory.Exists(folder))
                return;

            try
            {
                var currentName = displayedPortfolioName.Trim();
                var safeName = string.Concat(currentName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                var file = Path.Combine(folder, safeName + ".json");

                if (!File.Exists(file))
                {
                    file = Directory.GetFiles(folder, "*.json")
                        .FirstOrDefault(f =>
                        {
                            try
                            {
                                var definition = JsonSerializer.Deserialize<PortfolioDefinition>(File.ReadAllText(f));
                                return definition != null && string.Equals(definition.Name?.Trim(), currentName, StringComparison.OrdinalIgnoreCase);
                            }
                            catch { return false; }
                        }) ?? string.Empty;
                }

                if (string.IsNullOrEmpty(file))
                    return;

                var refreshed = JsonSerializer.Deserialize<PortfolioDefinition>(File.ReadAllText(file));
                if (refreshed == null || string.IsNullOrWhiteSpace(refreshed.Name))
                    return;

                loadedPortfolios[currentName] = refreshed;
                PopulateStocksGrid(refreshed);

                // Refreshing the portfolio must not discard an already-applied Filters tab.
                // Reapply the committed filters without changing their button/lock state.
                if (filtersApplied || filters2Applied || !string.IsNullOrWhiteSpace(symbolSearchTextBox.Text))
                    ApplyTradingStatusFilterWithWaitCursor();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"تازه‌سازی فهرست سهام انجام نشد:\n{ex.Message}", "تازه‌سازی", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshPortfolioListAndClearSelection()
        {
            selectedStockSymbols.Clear();
            LoadPortfoliosIntoGrid();
            portfolioComboBox.SelectedIndex = -1;
            stocksDataGridView.Rows.Clear();
            displayedPortfolioName = null;
            UpdateSelectionControls();
        }

        private void LoadPortfoliosIntoGrid()
        {
            internalPortfolioUpdate = true;
            try
            {
                loadedPortfolios.Clear();
                portfolioComboBox.Items.Clear();
                stocksDataGridView.Rows.Clear();
                selectedStockSymbols.Clear();
                displayedPortfolioName = null;

                var folder = Path.Combine(AppContext.BaseDirectory, "Portfolios");
                if (!Directory.Exists(folder))
                    return;

                foreach (var file in Directory.GetFiles(folder, "*.json")
                             .OrderBy(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        var json = File.ReadAllText(file);
                        var definition = JsonSerializer.Deserialize<PortfolioDefinition>(json);
                        if (definition == null || string.IsNullOrWhiteSpace(definition.Name))
                            continue;

                        var name = definition.Name.Trim();
                        if (loadedPortfolios.ContainsKey(name))
                            continue;

                        loadedPortfolios[name] = definition;
                        portfolioComboBox.Items.Add(name);
                    }
                    catch { }
                }
            }
            finally
            {
                internalPortfolioUpdate = false;
            }
        }

        private void PortfolioComboBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (internalPortfolioUpdate)
                return;

            // با تغییر سبد، فقط وضعیت اعمال فیلترها خاموش می‌شود؛
            // مقادیر و انتخاب‌های داخل کنترل‌های فیلتر حفظ می‌شوند.
            filtersApplied = false;
            Array.Fill(filter1GroupApplied, false);
            filters2Applied = false;
            Array.Fill(filter2GroupApplied, false);
            DeactivateFilter3Groups();
            Array.Fill(filter4GroupApplied, false);
            // با تغییر سبد، فیلتر بازار غیرفعال می‌شود؛ اما انتخاب‌های درخت بازار حفظ می‌شوند.
            marketFiltersEnabled = false;
            marketApplyButton.Text = "تایید";
            SetMarketFiltersLocked(false);
            ClearAppliedMarketFiltersOnly();

            if (portfolioComboBox.SelectedItem is not string name ||
                !loadedPortfolios.TryGetValue(name, out var definition))
            {
                stocksDataGridView.Rows.Clear();
                selectedStockSymbols.Clear();
                displayedPortfolioName = null;
                volumeColumn.Visible = false;
                UpdateFilterControlAvailability();
                UpdateSelectionControls();
                UpdateFilterCounts();
                return;
            }

            displayedPortfolioName = name;
            selectedStockSymbols.Clear();
            UseWaitCursor = true;
            Cursor.Current = Cursors.WaitCursor;
            Application.DoEvents();

            try
            {
                PopulateStocksGrid(definition);
                UpdateFilterControlAvailability();

                // فیلترهای سه تب در سبد جدید خاموش‌اند؛ فقط جست‌وجوی مستقل نام نماد باقی می‌ماند.
                if (!string.IsNullOrWhiteSpace(symbolSearchTextBox.Text))
                    ApplyTradingStatusFilter();
                else
                    UpdateFilterCounts();
            }
            finally
            {
                UseWaitCursor = false;
                Cursor.Current = Cursors.Default;
            }
        }

        private List<string> GetMarketFilteredSymbols(PortfolioDefinition definition)
        {
            var portfolioSymbols = (definition.Symbols ?? new List<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            var hasMarketFilter = marketFiltersEnabled && appliedMarketNodeIds.Count > 0;

            if (!hasMarketFilter)
                return portfolioSymbols;

            var marketData = MarketStructureStore.Load();
            var nodesById = marketData.Nodes
                .ToDictionary(x => x.Id, StringComparer.Ordinal);

            var selectedNodesByRoot = appliedMarketNodeIds
                .Where(nodesById.ContainsKey)
                .GroupBy(id => GetMarketRootNodeId(id, nodesById))
                .ToDictionary(
                    rootGroup => rootGroup.Key,
                    rootGroup => rootGroup
                        .GroupBy(id => GetMarketNodeDepth(id, nodesById))
                        .ToDictionary(
                            depthGroup => depthGroup.Key,
                            depthGroup => depthGroup.ToHashSet(StringComparer.OrdinalIgnoreCase)));

            var definitions = SymbolDefinitionForm.SymbolDefinitionStore.Load()
                .ToDictionary(
                    x => SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(x.SymbolTitle),
                    StringComparer.OrdinalIgnoreCase);

            return portfolioSymbols
                .Where(symbol =>
                {
                    var key = SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(symbol);

                    if (!definitions.TryGetValue(key, out var item))
                        return false;

                    if (selectedNodesByRoot.Count > 0)
                    {
                        var pathIds = GetMarketPathIds(item.MarketNodeId, nodesById);
                        var matchingRoot = selectedNodesByRoot.Any(rootGroup =>
                            rootGroup.Value.All(depthGroup =>
                                pathIds.Count > depthGroup.Key &&
                                depthGroup.Value.Contains(pathIds[depthGroup.Key])));

                        if (!matchingRoot)
                            return false;
                    }

                    return true;
                })
                .ToList();
        }

        private static string GetMarketRootNodeId(
            string nodeId,
            IReadOnlyDictionary<string, MarketStructureNode> nodesById)
        {
            var currentId = nodeId;
            var visited = new HashSet<string>(StringComparer.Ordinal);

            while (nodesById.TryGetValue(currentId, out var node) &&
                   !string.IsNullOrWhiteSpace(node.ParentId) &&
                   visited.Add(currentId))
            {
                currentId = node.ParentId;
            }

            return currentId;
        }

        private static int GetMarketNodeDepth(
            string nodeId,
            IReadOnlyDictionary<string, MarketStructureNode> nodesById)
        {
            var depth = 0;
            var currentId = nodeId;
            var visited = new HashSet<string>(StringComparer.Ordinal);

            while (nodesById.TryGetValue(currentId, out var node) &&
                   !string.IsNullOrWhiteSpace(node.ParentId) &&
                   visited.Add(currentId))
            {
                depth++;
                currentId = node.ParentId;
            }

            return depth;
        }

        private static List<string> GetMarketPathIds(
            string nodeId,
            IReadOnlyDictionary<string, MarketStructureNode> nodesById)
        {
            var result = new List<string>();
            var currentId = nodeId;
            var visited = new HashSet<string>(StringComparer.Ordinal);

            while (!string.IsNullOrWhiteSpace(currentId) &&
                   nodesById.TryGetValue(currentId, out var node) &&
                   visited.Add(currentId))
            {
                result.Add(node.Id);
                currentId = node.ParentId;
            }

            result.Reverse();
            return result;
        }

        private void PopulateStocksGrid(PortfolioDefinition definition)
        {
            volumeColumn.Visible = HasVolumeColumn(definition);
            var symbols = GetMarketFilteredSymbols(definition);
            var loadVersion = ++latestTradeDateLoadVersion;

            internalPortfolioUpdate = true;
            try
            {
                stocksDataGridView.Rows.Clear();
                for (var i = 0; i < symbols.Count; i++)
                    stocksDataGridView.Rows.Add(i + 1, symbols[i], string.Empty, selectedStockSymbols.Contains(symbols[i]), null);
            }
            finally
            {
                internalPortfolioUpdate = false;
            }

            UpdateSelectionControls();
            _ = LoadLatestTradeDatesAsync(definition, symbols, loadVersion);
            _ = LoadLatestVolumesAsync(definition, symbols, loadVersion);
        }

        private async Task LoadLatestTradeDatesAsync(PortfolioDefinition definition, List<string> symbols, int loadVersion)
        {
            if (!HasDateColumn(definition) || symbols.Count == 0)
                return;

            var totalWatch = Stopwatch.StartNew();
            const int batchSize = 25;
            for (var start = 0; start < symbols.Count; start += batchSize)
            {
                if (loadVersion != latestTradeDateLoadVersion || IsDisposed)
                    return;

                var batchStart = start;
                string[] batch;
                var workerWatch = Stopwatch.StartNew();
                try
                {
                    batch = await Task.Run(() =>
                    {
                        var values = new string[Math.Min(batchSize, symbols.Count - batchStart)];
                        for (var i = 0; i < values.Length; i++)
                        {
                            try
                            {
                                values[i] = GetLatestTradeDateText(definition, symbols[batchStart + i]);
                            }
                            catch
                            {
                                values[i] = string.Empty;
                            }
                        }
                        return values;
                    });
                }
                catch
                {
                    batch = Enumerable.Repeat(string.Empty, Math.Min(batchSize, symbols.Count - batchStart)).ToArray();
                }
                workerWatch.Stop();

                if (loadVersion != latestTradeDateLoadVersion || IsDisposed)
                    return;

                var uiWatch = Stopwatch.StartNew();
                for (var i = 0; i < batch.Length && batchStart + i < stocksDataGridView.Rows.Count; i++)
                    stocksDataGridView.Rows[batchStart + i].Cells[lastTradeColumn.Index].Value = batch[i];
                uiWatch.Stop();

                Debug.WriteLine(
                    $"[TradeDateTiming] Batch {batchStart + 1}-{batchStart + batch.Length}/{symbols.Count}: " +
                    $"worker={workerWatch.Elapsed.TotalMilliseconds:F1}ms, " +
                    $"grid={uiWatch.Elapsed.TotalMilliseconds:F1}ms");

                await Task.Yield();
            }

            totalWatch.Stop();
            Debug.WriteLine(
                $"[TradeDateTiming] COMPLETE symbols={symbols.Count}, total={totalWatch.Elapsed.TotalMilliseconds:F1}ms");
        }

        private async Task LoadLatestVolumesAsync(PortfolioDefinition definition, List<string> symbols, int loadVersion)
        {
            if (!HasVolumeColumn(definition) || symbols.Count == 0)
                return;

            const int batchSize = 25;
            for (var start = 0; start < symbols.Count; start += batchSize)
            {
                if (loadVersion != latestTradeDateLoadVersion || IsDisposed)
                    return;

                var batchStart = start;
                double?[] batch;
                try
                {
                    batch = await Task.Run(() =>
                    {
                        var values = new double?[Math.Min(batchSize, symbols.Count - batchStart)];
                        for (var i = 0; i < values.Length; i++)
                        {
                            try
                            {
                                values[i] = GetLatestVolumeValue(definition, symbols[batchStart + i]);
                            }
                            catch
                            {
                                values[i] = null;
                            }
                        }
                        return values;
                    });
                }
                catch
                {
                    batch = new double?[Math.Min(batchSize, symbols.Count - batchStart)];
                }

                if (loadVersion != latestTradeDateLoadVersion || IsDisposed)
                    return;

                for (var i = 0; i < batch.Length && batchStart + i < stocksDataGridView.Rows.Count; i++)
                    stocksDataGridView.Rows[batchStart + i].Cells[volumeColumn.Index].Value = batch[i];

                await Task.Yield();
            }
        }

        private double? GetLatestVolumeValue(PortfolioDefinition definition, string symbol)
        {
            var volumeColumnIndex = GetMappingColumn(definition, "حجم");
            if (volumeColumnIndex <= 0 || string.IsNullOrWhiteSpace(definition.DataPath) ||
                !Directory.Exists(definition.DataPath))
                return null;

            var symbolColumn = GetMappingColumn(definition, "نماد");
            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0)
                dateColumn = GetMappingColumn(definition, "تاریخ لاتین");

            DateTime? latestDate = null;
            double? latestVolume = null;
            var foundRecordWithoutDate = false;

            foreach (var file in GetSymbolFiles(definition, symbol))
            {
                var encoding = DetectTradingDataEncoding(file);

                foreach (var line in ReadTradingDataLinesFromEnd(file, encoding))
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var row = SplitTradingDataLine(line, definition.Separator);
                    if (definition.SymbolSource == SymbolSource.InsideFile &&
                        (symbolColumn <= 0 || symbolColumn > row.Length ||
                         !string.Equals(row[symbolColumn - 1].Trim(), symbol, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    if (dateColumn > 0)
                    {
                        if (dateColumn > row.Length ||
                            !TryParseSourceDate(row[dateColumn - 1], definition, out var date))
                        {
                            // Match the ordered-row reader: rows with invalid dates
                            // are excluded, so continue backwards to the latest valid one.
                            continue;
                        }

                        if (!latestDate.HasValue || date > latestDate.Value)
                        {
                            latestDate = date;
                            latestVolume = TryReadVolumeFromRow(row, volumeColumnIndex);
                        }
                    }
                    else
                    {
                        // Without dates, preserve the existing file-order behavior:
                        // the last matching record in the last matching file wins.
                        latestVolume = TryReadVolumeFromRow(row, volumeColumnIndex);
                        foundRecordWithoutDate = true;
                    }

                    break;
                }
            }

            return dateColumn > 0 ? latestVolume : foundRecordWithoutDate ? latestVolume : null;
        }

        private static double? TryReadVolumeFromRow(string[] row, int volumeColumnIndex)
        {
            if (volumeColumnIndex > row.Length ||
                !TryParseTradingNumber(row[volumeColumnIndex - 1], out var volume) ||
                !double.IsFinite(volume))
                return null;

            return volume;
        }

        private void StocksDataGridView_KeyDownForChartNavigation(object? sender, KeyEventArgs e)
        {
            if (stocksDataGridView.Rows.Count == 0)
                return;

            var currentRow = stocksDataGridView.CurrentCell?.RowIndex ?? stocksDataGridView.CurrentRow?.Index ?? -1;
            if (currentRow < 0 || currentRow >= stocksDataGridView.Rows.Count)
                return;

            int targetRow;
            if (e.KeyCode == Keys.Up)
            {
                targetRow = Math.Max(0, currentRow - 1);
            }
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                targetRow = Math.Min(stocksDataGridView.Rows.Count - 1, currentRow + 1);
            }
            else
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;

            var targetCell = stocksDataGridView.Rows[targetRow].Cells[symbolColumn.Index];
            stocksDataGridView.CurrentCell = targetCell;
            stocksDataGridView.ClearSelection();
            stocksDataGridView.Rows[targetRow].Selected = true;

            var symbol = Convert.ToString(targetCell.Value)?.Trim();
            if (!string.IsNullOrWhiteSpace(symbol))
                ShowSymbolChart(symbol);
        }

        private void StocksDataGridView_CellMouseEnter(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != symbolColumn.Index ||
                e.RowIndex >= stocksDataGridView.Rows.Count)
            {
                return;
            }

            // Assign the tooltip directly to the cell as well as supporting
            // CellToolTipTextNeeded, so it is available through both WinForms paths.
            stocksDataGridView.Rows[e.RowIndex].Cells[e.ColumnIndex].ToolTipText =
                BuildSymbolToolTipText(e.RowIndex);
        }

        private void StocksDataGridView_CellToolTipTextNeeded(object? sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != symbolColumn.Index ||
                e.RowIndex >= stocksDataGridView.Rows.Count)
            {
                return;
            }

            e.ToolTipText = BuildSymbolToolTipText(e.RowIndex);
        }

        private string BuildSymbolToolTipText(int rowIndex)
        {
            const string missing = "-";
            var fullName = missing;
            var level1Title = missing;
            var level2Title = missing;
            var description = missing;

            try
            {
                var symbol = SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(
                    Convert.ToString(stocksDataGridView.Rows[rowIndex].Cells[symbolColumn.Index].Value) ?? "");

                if (!string.IsNullOrWhiteSpace(symbol))
                {
                    var definition = SymbolDefinitionForm.SymbolDefinitionStore.Load()
                        .FirstOrDefault(x => string.Equals(
                            SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(x.SymbolTitle),
                            symbol,
                            StringComparison.OrdinalIgnoreCase));

                    if (definition != null)
                    {
                        if (!string.IsNullOrWhiteSpace(definition.Name))
                            fullName = SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(definition.Name);

                        if (!string.IsNullOrWhiteSpace(definition.Description))
                            description = SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(definition.Description);

                        var marketData = MarketStructureStore.Load();
                        var nodesById = marketData.Nodes
                            .Where(x => !string.IsNullOrWhiteSpace(x.Id))
                            .GroupBy(x => x.Id, StringComparer.Ordinal)
                            .ToDictionary(x => x.Key, x => x.First(), StringComparer.Ordinal);

                        var nodeId = SymbolDefinitionForm.SymbolDefinitionRules.NormalizeText(definition.MarketNodeId);
                        if (!string.IsNullOrWhiteSpace(nodeId) && nodesById.TryGetValue(nodeId, out var node))
                        {
                            if (string.IsNullOrWhiteSpace(node.ParentId))
                            {
                                level1Title = string.IsNullOrWhiteSpace(node.Title) ? missing : node.Title;
                            }
                            else if (nodesById.TryGetValue(node.ParentId, out var parent))
                            {
                                level2Title = string.IsNullOrWhiteSpace(node.Title) ? missing : node.Title;
                                level1Title = string.IsNullOrWhiteSpace(parent.Title) ? missing : parent.Title;
                            }
                            else
                            {
                                level2Title = string.IsNullOrWhiteSpace(node.Title) ? missing : node.Title;
                            }
                        }
                    }
                }
            }
            catch
            {
                // A missing or unreadable definitions file must not prevent
                // the grid from showing a tooltip.
            }

            return $"{fullName}{Environment.NewLine}{level1Title}{Environment.NewLine}{level2Title}{Environment.NewLine}{description}";
        }

        private void StocksDataGridView_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
        {
            if (stocksDataGridView.IsCurrentCellDirty && stocksDataGridView.CurrentCell is DataGridViewCheckBoxCell)
                stocksDataGridView.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private void StocksDataGridView_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
        {
            if (internalPortfolioUpdate || e.RowIndex < 0 || e.ColumnIndex != selectColumn.Index)
                return;

            var row = stocksDataGridView.Rows[e.RowIndex];
            var symbol = Convert.ToString(row.Cells[symbolColumn.Index].Value)?.Trim();
            if (!string.IsNullOrWhiteSpace(symbol))
            {
                if (Convert.ToBoolean(row.Cells[selectColumn.Index].Value ?? false))
                    selectedStockSymbols.Add(symbol);
                else
                    selectedStockSymbols.Remove(symbol);
            }

            UpdateSelectionControls();
        }

        private void SelectAllCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
            if (internalPortfolioUpdate || !selectAllCheckBox.Checked)
                return;

            internalPortfolioUpdate = true;
            try
            {
                foreach (DataGridViewRow row in stocksDataGridView.Rows)
                {
                    var symbol = Convert.ToString(row.Cells[symbolColumn.Index].Value)?.Trim();
                    if (!string.IsNullOrWhiteSpace(symbol))
                        selectedStockSymbols.Add(symbol);
                    row.Cells[selectColumn.Index].Value = true;
                }
                selectNoneCheckBox.Checked = false;
            }
            finally
            {
                internalPortfolioUpdate = false;
            }
        }

        private void SelectNoneCheckBox_CheckedChanged(object? sender, EventArgs e)
        {
            if (internalPortfolioUpdate || !selectNoneCheckBox.Checked)
                return;

            internalPortfolioUpdate = true;
            try
            {
                foreach (DataGridViewRow row in stocksDataGridView.Rows)
                {
                    var symbol = Convert.ToString(row.Cells[symbolColumn.Index].Value)?.Trim();
                    if (!string.IsNullOrWhiteSpace(symbol))
                        selectedStockSymbols.Remove(symbol);
                    row.Cells[selectColumn.Index].Value = false;
                }
                selectAllCheckBox.Checked = false;
            }
            finally
            {
                internalPortfolioUpdate = false;
            }
        }

        private void NewPortfolioButton_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) || !loadedPortfolios.TryGetValue(displayedPortfolioName, out var current))
            {
                MessageBox.Show(this, "ابتدا یک سبد جاری انتخاب کنید.", "سبد جدید", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var selectedSymbols = selectedStockSymbols
                .Where(symbol => (current.Symbols ?? new List<string>()).Contains(symbol, StringComparer.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (selectedSymbols.Count == 0)
            {
                MessageBox.Show(this, "حداقل یک سهم را انتخاب کنید.", "سبد جدید", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var newName = $"{current.Name.Trim()} {DateTime.Now:yyyyMMdd-HHmmss}";
            var folder = Path.Combine(AppContext.BaseDirectory, "Portfolios");
            Directory.CreateDirectory(folder);
            var safeName = string.Concat(newName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
            var file = Path.Combine(folder, safeName + ".json");
            var suffix = 1;
            while (File.Exists(file))
                file = Path.Combine(folder, $"{safeName}-{suffix++}.json");

            var newDefinition = new PortfolioDefinition
            {
                Name = newName,
                SymbolSource = current.SymbolSource,
                DataPath = current.DataPath,
                FileType = current.FileType,
                Separator = current.Separator,
                HasHeader = current.HasHeader,
                NoDateTime = current.NoDateTime,
                Calendar = current.Calendar,
                DateFormat = current.DateFormat,
                TimeFormat = current.TimeFormat,
                Mappings = current.Mappings?.Select(m => new PortfolioMapping(m.Field, m.Column)).ToList() ?? new List<PortfolioMapping>(),
                Symbols = selectedSymbols
            };

            try
            {
                var json = JsonSerializer.Serialize(newDefinition, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                File.WriteAllText(file, json, new UTF8Encoding(false));
                RefreshPortfolioListAndClearSelection();
                var index = portfolioComboBox.Items.IndexOf(newName);
                if (index >= 0)
                    portfolioComboBox.SelectedIndex = index;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"ساخت سبد جدید انجام نشد:\n{ex.Message}", "سبد جدید", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteButton_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) || !loadedPortfolios.TryGetValue(displayedPortfolioName, out var current))
            {
                MessageBox.Show(this, "ابتدا یک سبد جاری انتخاب کنید.", "حذف سهم", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var selectedSymbols = stocksDataGridView.Rows.Cast<DataGridViewRow>()
                .Where(row => !row.IsNewRow && Convert.ToBoolean(row.Cells[selectColumn.Index].Value ?? false))
                .Select(row => Convert.ToString(row.Cells[symbolColumn.Index].Value) ?? string.Empty)
                .Where(symbol => !string.IsNullOrWhiteSpace(symbol))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (selectedSymbols.Count == 0)
            {
                MessageBox.Show(this, "ابتدا یک یا چند سهم را انتخاب کنید.", "حذف سهم", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var result = MessageBox.Show(this,
                selectedSymbols.Count == 1 ? $"آیا سهم «{selectedSymbols[0]}» از سبد «{current.Name}» حذف شود؟" : $"آیا {ToPersianDigits(selectedSymbols.Count.ToString())} سهم انتخاب‌شده از سبد «{current.Name}» حذف شوند؟",
                "حذف سهم", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes)
                return;

            try
            {
                var remove = new HashSet<string>(selectedSymbols, StringComparer.OrdinalIgnoreCase);
                current.Symbols = (current.Symbols ?? new List<string>()).Where(symbol => !remove.Contains(symbol)).ToList();

                var file = Path.Combine(Path.Combine(AppContext.BaseDirectory, "Portfolios"), string.Concat(current.Name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)) + ".json");
                if (!File.Exists(file))
                {
                    var matchingFile = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Portfolios"))
                        ? Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Portfolios"), "*.json").FirstOrDefault(f =>
                        {
                            try
                            {
                                var d = JsonSerializer.Deserialize<PortfolioDefinition>(File.ReadAllText(f));
                                return d != null && string.Equals(d.Name?.Trim(), current.Name.Trim(), StringComparison.OrdinalIgnoreCase);
                            }
                            catch { return false; }
                        })
                        : null;
                    file = matchingFile ?? file;
                }

                var json = JsonSerializer.Serialize(current, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                File.WriteAllText(file, json, new UTF8Encoding(false));
                RefreshPortfolioListAndClearSelection();
                var index = portfolioComboBox.Items.IndexOf(current.Name);
                if (index >= 0)
                    portfolioComboBox.SelectedIndex = index;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"حذف سهم انجام نشد:\n{ex.Message}", "حذف سهم", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateSelectionControls()
        {
            // تغییر نمایشی چک‌باکس‌های «انتخاب همه/هیچ‌کدام» نباید handler آن‌ها را اجرا کند.
            var previousUpdateState = internalPortfolioUpdate;
            internalPortfolioUpdate = true;
            try
            {
                if (stocksDataGridView.Rows.Count == 0)
                {
                    selectAllCheckBox.Checked = false;
                    selectNoneCheckBox.Checked = false;
                    return;
                }

                var selected = stocksDataGridView.Rows.Cast<DataGridViewRow>().Count(row => Convert.ToBoolean(row.Cells[selectColumn.Index].Value ?? false));
                selectAllCheckBox.Checked = selected == stocksDataGridView.Rows.Count;
                selectNoneCheckBox.Checked = selected == 0;
            }
            finally
            {
                internalPortfolioUpdate = previousUpdateState;
            }
        }

        private static string ToPersianDigits(string value)
        {
            return value.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳').Replace('4', '۴')
                .Replace('5', '۵').Replace('6', '۶').Replace('7', '۷').Replace('8', '۸').Replace('9', '۹');
        }

        private void InitializeFilterStatusDisplay()
        {
            ConfigureFilterComboBoxes();
        }

        private void ConfigureFilterComboBoxes()
        {
            nameComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            volumeRatioOperatorComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            pastDaysStatusComboBox.DropDownStyle = ComboBoxStyle.DropDownList;

            comparisonFirstComboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comparisonOperatorComboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comparisonSecondComboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comparisonFirstComboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comparisonOperatorComboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comparisonSecondComboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
        }

        private void FilterTabSelected(object? sender, EventArgs e)
        {
            if (controlTabControl.SelectedTab == tabPage2 || controlTabControl.SelectedTab == tabPageFilters2 ||
                controlTabControl.SelectedTab == tabPageFilters3)
            {
                // Switching tabs must not rewrite the visible market-tree checks.
                // Applied selections are captured when the user confirms market filters;
                // the current tree state should remain intact during tab navigation.
                UpdateFilterControlAvailability();
            }
        }

        private void ClearAllFiltersInTab(int tabNumber)
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) ||
                !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition) ||
                definition.Symbols == null ||
                !definition.Symbols.Any(symbol => !string.IsNullOrWhiteSpace(symbol)))
                return;

            ClearDisplayedChartIfAny();
            resettingFilters = true;
            try
            {
                switch (tabNumber)
                {
                    case 1:
                        Array.Fill(filter1GroupApplied, false);
                        filtersApplied = false;
                        break;

                    case 2:
                        Array.Fill(filter2GroupApplied, false);
                        filters2Applied = false;
                        break;

                    case 3:
                        Array.Fill(filter3GroupApplied, false);
                        filters3Applied = false;
                        maFilterEnabled3.Checked = false;
                        rsiFilterEnabled3.Checked = false;
                        distanceFilterEnabled3.Checked = false;
                        volumePriceFilterEnabled3.Checked = false;
                        trendStrengthFilterEnabled3.Checked = false;
                        break;

                    case 4:
                        Array.Fill(filter4GroupApplied, false);
                        aoFilterEnabled4.Checked = false;
                        macdFilterEnabled4.Checked = false;
                        ichimokuFilterEnabled4.Checked = false;
                        stochRsiFilterEnabled4.Checked = false;
                        break;

                    default:
                        return;
                }
            }
            finally
            {
                resettingFilters = false;
            }

            // فقط وضعیت اعمال فیلترها خاموش می‌شود؛ مقادیر و انتخاب‌های
            // پارامترها برای استفاده مجدد بدون تغییر باقی می‌مانند.
            UpdateFilterControlAvailability();
            ApplyTradingStatusFilterWithWaitCursor();
        }

        private void ClearFiltersButton_Click(object? sender, EventArgs e)
        {
            var isThirdTab = ReferenceEquals(sender, clearFiltersButton3);
            if (isThirdTab ? filters3Applied : filtersApplied)
                return;

            ClearDisplayedChartIfAny();
            resettingFilters = true;
            try
            {
                if (isThirdTab)
                {
                    ResetFilters3();
                }
                else
                {
                    statusAllRadio.Checked = true;
                    statusPositiveRadio.Checked = false;
                    statusNegativeRadio.Checked = false;
                    ResetFilterControls(tabPage2);
                    statusAllRadio.Checked = true;
                    nameComboBox.SelectedIndex = -1;
                }
            }
            finally
            {
                resettingFilters = false;
            }

            UpdateFilterControlAvailability();
            ApplyTradingStatusFilterWithWaitCursor();
        }

        private void ApplyFilter2Group(int filterIndex)
        {
            if (filterIndex < 1 || filterIndex > filter2GroupApplied.Length)
                return;

            var stateIndex = filterIndex - 1;
            if (!ValidateFilterInputs(true, filterIndex))
                return;

            ClearDisplayedChartIfAny();
            filter2GroupApplied[stateIndex] = true;
            filters2Applied = filter2GroupApplied.Any(isApplied => isApplied);

            ApplyTradingStatusFilterWithWaitCursor();
            UpdateFilterControlAvailability();
        }

        private void ClearFilter2Group(int filterIndex)
        {
            if (filterIndex < 1 || filterIndex > filter2GroupApplied.Length)
                return;

            var stateIndex = filterIndex - 1;

            var group = filterIndex switch
            {
                1 => comparison2Group1,
                2 => comparison2Group2,
                3 => comparison2Group3,
                4 => comparisonRangeGroup1,
                5 => comparisonRangeGroup2,
                6 => comparisonRangeGroup3,
                7 => comparisonRangeGroup4,
                _ => null
            };

            if (group == null)
                return;

            ClearDisplayedChartIfAny();
            resettingFilters = true;
            try
            {
                ResetFilterControls(group);
            }
            finally
            {
                resettingFilters = false;
            }

            // Clearing a group also deactivates that group, without touching other active groups.
            filter2GroupApplied[stateIndex] = false;
            filters2Applied = filter2GroupApplied.Any(isApplied => isApplied);

            UpdateFilterControlAvailability();
            ApplyTradingStatusFilterWithWaitCursor();
        }

        private static void ResetFilterControls(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is TextBox textBox)
                    textBox.Clear();
                else if (control is ComboBox comboBox)
                    comboBox.SelectedIndex = -1;
                else if (control is GroupBox || control is Panel)
                    ResetFilterControls(control);
            }
        }

        private void TradingStatusFilterChanged(object? sender, EventArgs e)
        {
            // تغییر RadioButton فقط انتخاب فیلتر را تغییر می‌دهد.
            // اعمال فیلتر و قفل شدن کنترل‌ها فقط با «تأیید» انجام می‌شود.
            if (resettingFilters)
                return;
        }

        private void TradingStatusPortfolioChanged(object? sender, EventArgs e)
        {
            if (resettingFilters)
                return;
            UpdateFilterControlAvailability();
        }

        private void TradingStatusRefreshChanged(object? sender, EventArgs e)
        {
            if (resettingFilters)
                return;
            UpdateFilterControlAvailability();
        }

        private void NameFilterChanged(object? sender, EventArgs e)
        {
            if (resettingFilters)
                return;
            UpdateFilterControlAvailability();
        }

        private void AdditionalFilterChanged(object? sender, EventArgs e)
        {
            if (resettingFilters)
                return;
            UpdateFilterControlAvailability();
        }

        private bool ValidateFilterInputs(bool validateSecondTab, int? onlySecondTabFilterIndex = null, int? onlyFirstTabFilterIndex = null)
        {
            var errors = new List<string>();
            Control? firstInvalid = null;

            void AddError(string message, Control control)
            {
                errors.Add("• " + message);
                firstInvalid ??= control;
            }

            bool HasValue(TextBox box) => !string.IsNullOrWhiteSpace(box.Text);
            bool HasSelection(ComboBox combo) => combo.SelectedIndex > 0 && !string.IsNullOrWhiteSpace(combo.SelectedItem?.ToString());
            bool HasComparisonSelection(ComboBox combo) => combo.SelectedIndex >= 0 && !string.IsNullOrWhiteSpace(combo.SelectedItem?.ToString());
            bool TryReadNumber(TextBox box, out double value)
            {
                var text = NormalizeTradingDigits(box.Text).Trim();
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
            }
            bool TryReadNonNegativeInteger(TextBox box, out int value)
            {
                return int.TryParse(NormalizeTradingDigits(box.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value >= 0;
            }
            bool IsValidOperator(ComboBox combo)
            {
                var op = combo.SelectedItem?.ToString()?.Trim();
                return op is ">" or "<" or "=" or "!=" or ">=" or "<=";
            }

            // Today's trading status requires an explicit positive or negative choice.
            if (!validateSecondTab && (onlyFirstTabFilterIndex == null || onlyFirstTabFilterIndex == 0) &&
                tradingStatusGroup.Enabled && !statusPositiveRadio.Checked && !statusNegativeRadio.Checked)
                AddError("فیلتر وضعیت معامله امروز: گزینه «دارد» یا «ندارد» را انتخاب کنید.", statusPositiveRadio);

            // Name filter: either both controls are empty, or both are valid.
            var hasNameText = HasValue(nameTextBox);
            var hasNameMode = HasSelection(nameComboBox);
            if (!validateSecondTab && (onlyFirstTabFilterIndex == null || onlyFirstTabFilterIndex == 1) &&
                nameFilterGroup.Enabled && (hasNameText != hasNameMode || onlyFirstTabFilterIndex == 1))
            {
                if (!hasNameText) AddError("فیلتر نام: کادر نام نماد پر نشده است.", nameTextBox);
                else AddError("فیلتر نام: نوع جست‌وجو را انتخاب کنید.", nameComboBox);
            }

            // Volume ratio filter.
            var hasVolumeThreshold = HasValue(volumeRatioTextBox);
            var hasVolumeDays = HasValue(textBox1);
            var hasVolumeOperator = HasSelection(volumeRatioOperatorComboBox);
            if (!validateSecondTab && (onlyFirstTabFilterIndex == null || onlyFirstTabFilterIndex == 2) &&
                volumeRatioGroup.Enabled && (hasVolumeThreshold || hasVolumeDays || hasVolumeOperator || onlyFirstTabFilterIndex == 2))
            {
                if (!hasVolumeThreshold)
                    AddError("فیلتر نسبت حجم: مقدار نسبت حجم وارد نشده است.", volumeRatioTextBox);
                else if (!TryReadNumber(volumeRatioTextBox, out var threshold) || threshold < 0)
                    AddError("فیلتر نسبت حجم: مقدار باید عددی و صفر یا بزرگ‌تر باشد.", volumeRatioTextBox);

                if (!hasVolumeDays)
                    AddError("فیلتر نسبت حجم: تعداد روزها وارد نشده است.", textBox1);
                else if (!int.TryParse(NormalizeTradingDigits(textBox1.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var volumeDays) || volumeDays <= 0)
                    AddError("فیلتر نسبت حجم: تعداد روزها باید عدد صحیح بزرگ‌تر از صفر باشد.", textBox1);

                if (!hasVolumeOperator)
                    AddError("فیلتر نسبت حجم: عملگر مقایسه انتخاب نشده است.", volumeRatioOperatorComboBox);
                else if (!IsValidOperator(volumeRatioOperatorComboBox))
                    AddError("فیلتر نسبت حجم: عملگر مقایسه معتبر نیست.", volumeRatioOperatorComboBox);
            }

            // Past-days activity filter.
            var hasPastDays = HasValue(pastDaysTextBox);
            var hasPastDaysMode = HasSelection(pastDaysStatusComboBox);
            if (!validateSecondTab && (onlyFirstTabFilterIndex == null || onlyFirstTabFilterIndex == 3) &&
                pastDaysGroup.Enabled && (hasPastDays || hasPastDaysMode || onlyFirstTabFilterIndex == 3))
            {
                if (!hasPastDays)
                    AddError("فیلتر سابقه معامله: تعداد روزها وارد نشده است.", pastDaysTextBox);
                else if (!TryReadNonNegativeInteger(pastDaysTextBox, out _))
                    AddError("فیلتر سابقه معامله: تعداد روزها باید عدد صحیح صفر یا بزرگ‌تر باشد.", pastDaysTextBox);

                if (!hasPastDaysMode)
                    AddError("فیلتر سابقه معامله: وضعیت «داشته/نداشته» انتخاب نشده است.", pastDaysStatusComboBox);
            }

            // The three OHLC comparison filters.
            var comparisons = new[]
            {
                (First: comparisonFirstComboBox1, Operator: comparisonOperatorComboBox2, Second: comparisonSecondComboBox1, FirstOffset: comparisonFirstTextBox2, SecondOffset: comparisonSecondTextBox2, GroupEnabled: comparisonGroup7.Enabled, Label: "فیلتر مقایسه ۱", Filter2Index: (int?)null, FirstTabIndex: (int?)4),
                (First: comparisonFirstComboBox2, Operator: comparisonOperatorComboBox1, Second: comparisonSecondComboBox2, FirstOffset: comparisonFirstTextBox1, SecondOffset: comparisonSecondTextBox1, GroupEnabled: comparisonGroup8.Enabled, Label: "فیلتر مقایسه ۲", Filter2Index: (int?)null, FirstTabIndex: (int?)5),
                (First: comparisonFirstComboBox3, Operator: comparisonOperatorComboBox3, Second: comparisonSecondComboBox3, FirstOffset: comparisonFirstTextBox3, SecondOffset: comparisonSecondTextBox3, GroupEnabled: groupBox3.Enabled, Label: "فیلتر مقایسه ۳", Filter2Index: (int?)null, FirstTabIndex: (int?)6),
                (First: comparison2FirstComboBox1, Operator: comparison2OperatorComboBox1, Second: comparison2SecondComboBox1, FirstOffset: comparison2FirstOffsetTextBox1, SecondOffset: comparison2SecondOffsetTextBox1, GroupEnabled: comparison2Group1.Enabled, Label: "فیلتر مقایسه ۴", Filter2Index: (int?)1, FirstTabIndex: (int?)null),
                (First: comparison2FirstComboBox2, Operator: comparison2OperatorComboBox2, Second: comparison2SecondComboBox2, FirstOffset: comparison2FirstOffsetTextBox2, SecondOffset: comparison2SecondOffsetTextBox2, GroupEnabled: comparison2Group2.Enabled, Label: "فیلتر مقایسه ۵", Filter2Index: (int?)2, FirstTabIndex: (int?)null),
                (First: comparison2FirstComboBox3, Operator: comparison2OperatorComboBox3, Second: comparison2SecondComboBox3, FirstOffset: comparison2FirstOffsetTextBox3, SecondOffset: comparison2SecondOffsetTextBox3, GroupEnabled: comparison2Group3.Enabled, Label: "فیلتر مقایسه ۶", Filter2Index: (int?)3, FirstTabIndex: (int?)null)
            };

            foreach (var filter in comparisons)
            {
                var belongsToSecondTab = filter.Filter2Index.HasValue;
                if (belongsToSecondTab != validateSecondTab || !filter.GroupEnabled ||
                    (onlySecondTabFilterIndex.HasValue && filter.Filter2Index != onlySecondTabFilterIndex) ||
                    (onlyFirstTabFilterIndex.HasValue && filter.FirstTabIndex != onlyFirstTabFilterIndex))
                    continue;
                var active = HasComparisonSelection(filter.First) || HasComparisonSelection(filter.Operator) || HasComparisonSelection(filter.Second)
                    || HasValue(filter.FirstOffset) || HasValue(filter.SecondOffset);
                if (!active && !onlySecondTabFilterIndex.HasValue && !onlyFirstTabFilterIndex.HasValue) continue;

                if (!HasComparisonSelection(filter.First))
                    AddError($"{filter.Label}: قیمت اول انتخاب نشده است.", filter.First);
                if (!HasComparisonSelection(filter.Operator))
                    AddError($"{filter.Label}: عملگر مقایسه انتخاب نشده است.", filter.Operator);
                else if (!IsValidOperator(filter.Operator))
                    AddError($"{filter.Label}: عملگر مقایسه معتبر نیست.", filter.Operator);
                if (!HasComparisonSelection(filter.Second))
                    AddError($"{filter.Label}: قیمت دوم انتخاب نشده است.", filter.Second);

                if (!HasValue(filter.FirstOffset))
                    AddError($"{filter.Label}: تعداد روزِ قیمت اول وارد نشده است.", filter.FirstOffset);
                else if (!TryReadNonNegativeInteger(filter.FirstOffset, out _))
                    AddError($"{filter.Label}: تعداد روزِ قیمت اول باید عدد صحیح صفر یا بزرگ‌تر باشد.", filter.FirstOffset);

                if (!HasValue(filter.SecondOffset))
                    AddError($"{filter.Label}: تعداد روزِ قیمت دوم وارد نشده است.", filter.SecondOffset);
                else if (!TryReadNonNegativeInteger(filter.SecondOffset, out _))
                    AddError($"{filter.Label}: تعداد روزِ قیمت دوم باید عدد صحیح صفر یا بزرگ‌تر باشد.", filter.SecondOffset);
            }

            if (validateSecondTab)
            {
                var rangeComparisons = new[]
                {
                (First: comparisonRangeFirstComboBox1, Operator: comparisonRangeOperatorComboBox1, Second: comparisonRangeSecondComboBox1, Offset: comparisonRangeOffsetTextBox1, GroupEnabled: comparisonRangeGroup1.Enabled, Label: "مقایسه قیمت بازه ۱", Filter2Index: 4),
                (First: comparisonRangeFirstComboBox2, Operator: comparisonRangeOperatorComboBox2, Second: comparisonRangeSecondComboBox2, Offset: comparisonRangeOffsetTextBox2, GroupEnabled: comparisonRangeGroup2.Enabled, Label: "مقایسه قیمت بازه ۲", Filter2Index: 5),
                (First: comparisonRangeFirstComboBox3, Operator: comparisonRangeOperatorComboBox3, Second: comparisonRangeSecondComboBox3, Offset: comparisonRangeOffsetTextBox3, GroupEnabled: comparisonRangeGroup3.Enabled, Label: "مقایسه قیمت بازه ۳", Filter2Index: 6),
                (First: comparisonRangeFirstComboBox4, Operator: comparisonRangeOperatorComboBox4, Second: comparisonRangeSecondComboBox4, Offset: comparisonRangeOffsetTextBox4, GroupEnabled: comparisonRangeGroup4.Enabled, Label: "مقایسه قیمت بازه ۴", Filter2Index: 7)
            };
                foreach (var filter in rangeComparisons)
                {
                    if (!filter.GroupEnabled ||
                        (onlySecondTabFilterIndex.HasValue && filter.Filter2Index != onlySecondTabFilterIndex.Value))
                        continue;
                    var active = HasComparisonSelection(filter.First) || HasComparisonSelection(filter.Operator) ||
                        HasComparisonSelection(filter.Second) || HasValue(filter.Offset);
                    if (!active && !onlySecondTabFilterIndex.HasValue) continue;
                    if (!HasComparisonSelection(filter.First))
                        AddError($"{filter.Label}: قیمت اول انتخاب نشده است.", filter.First);
                    if (!HasComparisonSelection(filter.Operator))
                        AddError($"{filter.Label}: عملگر مقایسه انتخاب نشده است.", filter.Operator);
                    else if (!IsValidOperator(filter.Operator))
                        AddError($"{filter.Label}: عملگر مقایسه معتبر نیست.", filter.Operator);
                    if (!HasComparisonSelection(filter.Second))
                        AddError($"{filter.Label}: قیمت دوم انتخاب نشده است.", filter.Second);
                    if (!HasValue(filter.Offset))
                        AddError($"{filter.Label}: تعداد کندل قبل وارد نشده است.", filter.Offset);
                    else if (!int.TryParse(NormalizeTradingDigits(filter.Offset.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var rangeOffset) || rangeOffset <= 0)
                        AddError($"{filter.Label}: تعداد کندل قبل باید عدد صحیح بزرگ‌تر از صفر باشد.", filter.Offset);
                }
            }

            // Percentage-change filter.
            var hasChangeField = HasSelection(ohlcChangeFieldComboBox);
            var hasChangeDays = HasValue(ohlcChangeDaysTextBox);
            var hasChangePercent = HasValue(ohlcChangePercentTextBox);
            var hasChangeOperator = HasSelection(ohlcChangeDirectionComboBox);
            if (!validateSecondTab && (onlyFirstTabFilterIndex == null || onlyFirstTabFilterIndex == 7) &&
                ohlcChangeFilterGroup.Enabled && (hasChangeField || hasChangeDays || hasChangePercent || hasChangeOperator || onlyFirstTabFilterIndex == 7))
            {
                if (!hasChangeField || string.IsNullOrEmpty(NormalizeOhlcChangeField(ohlcChangeFieldComboBox.SelectedItem?.ToString())))
                    AddError("فیلتر تغییر قیمت: نوع قیمت (اولین/بیشترین/کمترین/آخرین) انتخاب نشده است.", ohlcChangeFieldComboBox);

                if (!hasChangeDays)
                    AddError("فیلتر تغییر قیمت: تعداد روزها وارد نشده است.", ohlcChangeDaysTextBox);
                else if (!int.TryParse(NormalizeTradingDigits(ohlcChangeDaysTextBox.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var changeDays) || changeDays <= 0)
                    AddError("فیلتر تغییر قیمت: تعداد روزها باید عدد صحیح بزرگ‌تر از صفر باشد.", ohlcChangeDaysTextBox);

                if (!hasChangePercent)
                    AddError("فیلتر تغییر قیمت: درصد تغییر وارد نشده است.", ohlcChangePercentTextBox);
                else if (!TryReadNumber(ohlcChangePercentTextBox, out _))
                    AddError("فیلتر تغییر قیمت: درصد تغییر باید یک عدد معتبر باشد.", ohlcChangePercentTextBox);

                if (!hasChangeOperator)
                    AddError("فیلتر تغییر قیمت: عملگر مقایسه انتخاب نشده است.", ohlcChangeDirectionComboBox);
                else if (!IsValidOperator(ohlcChangeDirectionComboBox))
                    AddError("فیلتر تغییر قیمت: عملگر مقایسه معتبر نیست.", ohlcChangeDirectionComboBox);
            }

            if (errors.Count == 0)
                return true;

            MessageBox.Show(
                this,
                "فیلترها اعمال نشدند. موارد زیر را اصلاح کنید:\n\n" + string.Join(Environment.NewLine, errors),
                "اعتبارسنجی فیلترها",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            firstInvalid?.Focus();
            return false;
        }

        private void FilterApplyButton_Click(object? sender, EventArgs e)
        {
            var isThirdTab = ReferenceEquals(sender, filterApplyButton3);
            var isApplied = isThirdTab ? filters3Applied : filtersApplied;
            if (!isApplied)
            {
                if (isThirdTab && !ValidateFilters3Inputs())
                    return;
                if (!isThirdTab && !ValidateFilterInputs(false))
                    return;
            }

            ClearDisplayedChartIfAny();
            if (isThirdTab)
                filters3Applied = !filters3Applied;
            else
                filtersApplied = !filtersApplied;

            ApplyTradingStatusFilterWithWaitCursor();
            UpdateFilterControlAvailability();
        }

        private void ShowAllPortfolioSymbols()
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) ||
                !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition))
                return;

            // Turning off the Filters tab must remove only those filters.
            // Keep the Market tab's filter applied when it is still enabled.
            var result = GetMarketFilteredSymbols(definition)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            internalPortfolioUpdate = true;
            try
            {
                stocksDataGridView.Rows.Clear();
                for (var i = 0; i < result.Count; i++)
                    stocksDataGridView.Rows.Add(i + 1, result[i], string.Empty, selectedStockSymbols.Contains(result[i]), null);
            }
            finally
            {
                internalPortfolioUpdate = false;
            }

            UpdateSelectionControls();
            UpdateFilterCounts();
            var loadVersion = ++latestTradeDateLoadVersion;
            _ = LoadLatestTradeDatesAsync(definition, result, loadVersion);
            _ = LoadLatestVolumesAsync(definition, result, loadVersion);
        }

        private void UpdateFilterControlAvailability()
        {
            PortfolioDefinition? definition = null;
            if (!string.IsNullOrWhiteSpace(displayedPortfolioName))
                loadedPortfolios.TryGetValue(displayedPortfolioName, out definition);

            var hasStocks = definition?.Symbols?.Any(s => !string.IsNullOrWhiteSpace(s)) == true;
            var hasDate = hasStocks && HasDateColumn(definition);
            var hasVolume = hasStocks && HasVolumeColumn(definition);
            var hasVolumeTrendData = hasVolume && hasDate;
            var hasClose = hasStocks && GetMappingColumn(definition, "آخرین") > 0;
            var hasHighLow = hasClose &&
                GetMappingColumn(definition, "بیشترین") > 0 &&
                GetMappingColumn(definition, "کمترین") > 0;
            volumeColumn.Visible = HasVolumeColumn(definition);

            tradingStatusGroup.Enabled = hasStocks && hasDate;
            pastDaysGroup.Enabled = hasStocks && hasDate;
            volumeRatioGroup.Enabled = hasStocks && hasVolume;
            candleVolumeRatioGroup1.Enabled = hasStocks && hasVolume;
            volumeTrendGroup1.Enabled = hasVolumeTrendData;
            nameFilterGroup.Enabled = hasStocks;
            comparisonGroup7.Enabled = hasStocks;
            comparisonGroup8.Enabled = hasStocks;
            groupBox3.Enabled = hasStocks;
            ConfigureFilter2Group(1, comparison2Group1, comparison2ApplyButton1, comparison2ClearButton1, hasStocks);
            ConfigureFilter2Group(2, comparison2Group2, comparison2ApplyButton2, comparison2ClearButton2, hasStocks);
            ConfigureFilter2Group(3, comparison2Group3, comparison2ApplyButton3, comparison2ClearButton3, hasStocks);
            ConfigureFilter2Group(4, comparisonRangeGroup1, comparisonRangeApplyButton1, comparisonRangeClearButton1, hasStocks);
            ConfigureFilter2Group(5, comparisonRangeGroup2, comparisonRangeApplyButton2, comparisonRangeClearButton2, hasStocks);
            ConfigureFilter2Group(6, comparisonRangeGroup3, comparisonRangeApplyButton3, comparisonRangeClearButton3, hasStocks);
            ConfigureFilter2Group(7, comparisonRangeGroup4, comparisonRangeApplyButton4, comparisonRangeClearButton4, hasStocks);
            ohlcChangeFilterGroup.Enabled = hasStocks;
            UpdateFilter1GroupControlAvailability();
            maFilterGroup3.Enabled = hasStocks && hasClose;
            rsiFilterGroup3.Enabled = hasStocks && hasClose;
            distanceFilterGroup3.Enabled = hasStocks && hasHighLow;
            volumePriceFilterGroup3.Enabled = hasStocks && hasVolume && hasClose;
            trendStrengthFilterGroup3.Enabled = hasStocks && hasHighLow;
            UpdateFilter3GroupControlAvailability();
            aoFilterGroup4.Enabled = hasStocks && hasHighLow;
            macdFilterGroup4.Enabled = hasStocks && hasClose;
            ichimokuFilterGroup4.Enabled = hasStocks && hasHighLow;
            stochRsiFilterGroup4.Enabled = hasStocks && hasClose;
            UpdateFilter4GroupControlAvailability();

            filterApplyButton.Text = filtersApplied ? "خاموش" : "تایید";
            filterApplyButton.Enabled = hasStocks;
            filterApplyButton3.Text = filters3Applied ? "خاموش" : "تایید";
            filterApplyButton3.Enabled = hasStocks;
            // دکمه‌های «پاک کردن همه» با انتخاب سبد فعال می‌شوند؛
            // وضعیت فعال بودن فیلترها مانع پاک‌سازی گروهی نیست.
            clearFiltersButton.Enabled = hasStocks;
            clearAllFiltersButton2.Enabled = hasStocks;
            clearFiltersButton3.Enabled = hasStocks;
            clearAllFiltersButton4.Enabled = hasStocks;

            if (!hasDate)
            {
                statusAllRadio.Checked = true;
                pastDaysStatusComboBox.SelectedIndex = -1;
            }
        }

        private void ApplyFilter1Group(int filterIndex)
        {
            if (filterIndex < 0 || filterIndex >= filter1GroupApplied.Length)
                return;

            if (filterIndex == 8)
            {
                if (!ValidateCandleVolumeRatioFilter())
                    return;
            }
            else if (filterIndex == 9)
            {
                if (!ValidateVolumeTrendFilter())
                    return;
            }
            else if (!ValidateFilterInputs(false, null, filterIndex))
            {
                return;
            }

            ClearDisplayedChartIfAny();
            filter1GroupApplied[filterIndex] = true;
            filtersApplied = filter1GroupApplied.Any(isApplied => isApplied);
            ApplyTradingStatusFilterWithWaitCursor();
            UpdateFilterControlAvailability();
        }

        private void ClearFilter1Group(int filterIndex)
        {
            if (filterIndex < 0 || filterIndex >= filter1GroupApplied.Length)
                return;

            ClearDisplayedChartIfAny();
            resettingFilters = true;
            try
            {
                switch (filterIndex)
                {
                    case 0:
                        statusAllRadio.Checked = true;
                        statusPositiveRadio.Checked = false;
                        statusNegativeRadio.Checked = false;
                        break;
                    case 1:
                        nameComboBox.SelectedIndex = -1;
                        nameTextBox.Clear();
                        break;
                    case 2:
                        volumeRatioTextBox.Clear();
                        textBox1.Clear();
                        volumeRatioOperatorComboBox.SelectedIndex = -1;
                        break;
                    case 3:
                        pastDaysTextBox.Clear();
                        pastDaysStatusComboBox.SelectedIndex = -1;
                        break;
                    case 4: ResetFilterControls(comparisonGroup7); break;
                    case 5: ResetFilterControls(comparisonGroup8); break;
                    case 6: ResetFilterControls(groupBox3); break;
                    case 7: ResetFilterControls(ohlcChangeFilterGroup); break;
                    case 8:
                        candleVolumeReferenceOffset1.Text = string.Empty;
                        candleVolumeRatioThreshold1.Text = string.Empty;
                        candleVolumeRatioOperator1.SelectedIndex = -1;
                        break;
                    case 9:
                        volumeTrendDaysTextBox.Clear();
                        volumeTrendAscendingCheckBox1.Checked = false;
                        volumeTrendDescendingCheckBox1.Checked = false;
                        break;
                }
            }
            finally
            {
                resettingFilters = false;
            }

            filter1GroupApplied[filterIndex] = false;
            filtersApplied = filter1GroupApplied.Any(isApplied => isApplied);
            UpdateFilterControlAvailability();
            ApplyTradingStatusFilterWithWaitCursor();
        }

        private void UpdateFilter1GroupControlAvailability()
        {
            ConfigureFilter1Group(tradingStatusGroup, statusApplyButton1, statusClearButton1, filter1GroupApplied[0]);
            ConfigureFilter1Group(nameFilterGroup, nameApplyButton1, nameClearButton1, filter1GroupApplied[1]);
            ConfigureFilter1Group(volumeRatioGroup, volumeApplyButton1, volumeClearButton1, filter1GroupApplied[2]);
            ConfigureFilter1Group(candleVolumeRatioGroup1, candleVolumeRatioApply1, candleVolumeRatioClear1, filter1GroupApplied[8]);
            ConfigureFilter1Group(volumeTrendGroup1, volumeTrendApplyButton1, volumeTrendClearButton1, filter1GroupApplied[9]);
            ConfigureFilter1Group(pastDaysGroup, pastDaysApplyButton1, pastDaysClearButton1, filter1GroupApplied[3]);
            ConfigureFilter1Group(comparisonGroup7, comparisonApplyButton1, comparisonClearButton1, filter1GroupApplied[4]);
            ConfigureFilter1Group(comparisonGroup8, comparisonApplyButton2, comparisonClearButton2, filter1GroupApplied[5]);
            ConfigureFilter1Group(groupBox3, comparisonApplyButton3, comparisonClearButton3, filter1GroupApplied[6]);
            ConfigureFilter1Group(ohlcChangeFilterGroup, ohlcApplyButton1, ohlcClearButton1, filter1GroupApplied[7]);
        }

        private static void ConfigureFilter1Group(GroupBox group, Button applyButton, Button clearButton, bool isApplied)
        {
            var canEdit = group.Enabled && !isApplied;
            foreach (Control control in group.Controls)
            {
                if (ReferenceEquals(control, applyButton) || ReferenceEquals(control, clearButton))
                    control.Enabled = group.Enabled;
                else
                    control.Enabled = canEdit;
            }
            applyButton.Text = "تایید";
        }

        private void ConfigureFilter2Group(
            int filterIndex, GroupBox group, Button applyButton, Button clearButton, bool hasStocks)
        {
            var isApplied = filter2GroupApplied[filterIndex - 1];
            var inputsEnabled = hasStocks && !isApplied;

            // Keep the action buttons usable while the filter's input controls are locked.
            group.Enabled = hasStocks;
            foreach (Control control in group.Controls)
            {
                if (!ReferenceEquals(control, applyButton) && !ReferenceEquals(control, clearButton))
                    control.Enabled = inputsEnabled;
            }

            applyButton.Text = "تایید";
            applyButton.Enabled = hasStocks;
            clearButton.Enabled = hasStocks;
        }

        private string GetLatestTradeDateText(PortfolioDefinition definition, string symbol)
        {
            if (!HasDateColumn(definition) || string.IsNullOrWhiteSpace(definition.DataPath) || !Directory.Exists(definition.DataPath))
                return string.Empty;

            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0) dateColumn = GetMappingColumn(definition, "تاریخ لاتین");
            if (dateColumn <= 0) return string.Empty;

            var symbolColumn = GetMappingColumn(definition, "نماد");
            DateTime? latest = null;
            var totalWatch = Stopwatch.StartNew();
            var files = new List<string>();

            try
            {
                files = GetSymbolFiles(definition, symbol).ToList();
                foreach (var file in files)
                {
                    var encoding = DetectTradingDataEncoding(file);

                    // Read records backwards. For filename-based sources, the first
                    // non-empty line encountered is the file's final data record.
                    // For inside-file sources, continue backwards until this symbol's
                    // final record is found in the file.
                    foreach (var line in ReadTradingDataLinesFromEnd(file, encoding))
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        var row = SplitTradingDataLine(line, definition.Separator);

                        if (definition.SymbolSource == SymbolSource.InsideFile)
                        {
                            if (symbolColumn <= 0 || symbolColumn > row.Length ||
                                !string.Equals(row[symbolColumn - 1].Trim(), symbol, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }
                        }

                        if (dateColumn <= row.Length &&
                            TryParseSourceDate(row[dateColumn - 1], definition, out var date) &&
                            (!latest.HasValue || date > latest.Value))
                        {
                            latest = date;
                        }

                        // The last record for this symbol has been reached. Do not
                        // fall back to an older record if its date is malformed.
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                totalWatch.Stop();
                Debug.WriteLine(
                    $"[TradeDateTiming] Symbol={symbol}, ERROR={ex.GetType().Name}: {ex.Message}, " +
                    $"files={files.Count}, total={totalWatch.Elapsed.TotalMilliseconds:F1}ms");
                return string.Empty;
            }

            totalWatch.Stop();
            Debug.WriteLine(
                $"[TradeDateTiming] Symbol={symbol}, files={files.Count}, " +
                $"total={totalWatch.Elapsed.TotalMilliseconds:F1}ms");

            if (!latest.HasValue) return string.Empty;

            if (definition.Calendar == InputCalendar.Gregorian)
                return ToPersianDigits(latest.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture));

            var calendar = new PersianCalendar();
            var value = $"{calendar.GetYear(latest.Value):0000}/{calendar.GetMonth(latest.Value):00}/{calendar.GetDayOfMonth(latest.Value):00}";
            return ToPersianDigits(value);
        }

        private static IEnumerable<string> ReadTradingDataLinesFromEnd(string filePath, Encoding encoding)
        {
            const int bufferSize = 8192;
            var buffer = new byte[bufferSize];

            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reversedLine = new MemoryStream();
            var position = stream.Length;

            while (position > 0)
            {
                var bytesToRead = (int)Math.Min(buffer.Length, position);
                position -= bytesToRead;
                stream.Position = position;

                var bytesRead = stream.Read(buffer, 0, bytesToRead);
                for (var i = bytesRead - 1; i >= 0; i--)
                {
                    var current = buffer[i];
                    if (current == 0x0A || current == 0x0D)
                    {
                        if (reversedLine.Length == 0)
                            continue;

                        var lineBytes = reversedLine.ToArray();
                        Array.Reverse(lineBytes);
                        reversedLine.SetLength(0);
                        yield return encoding.GetString(lineBytes).TrimStart('\uFEFF');
                    }
                    else
                    {
                        reversedLine.WriteByte(current);
                    }
                }
            }

            if (reversedLine.Length > 0)
            {
                var lineBytes = reversedLine.ToArray();
                Array.Reverse(lineBytes);
                yield return encoding.GetString(lineBytes).TrimStart('\uFEFF');
            }
        }

        private static bool HasDateColumn(PortfolioDefinition? definition)
        {
            if (definition == null || definition.NoDateTime)
                return false;
            return GetMappingColumn(definition, "تاریخ") > 0 || GetMappingColumn(definition, "تاریخ لاتین") > 0;
        }

        private static bool HasVolumeColumn(PortfolioDefinition? definition)
        {
            if (definition == null)
                return false;
            return GetMappingColumn(definition, "حجم") > 0;
        }

        private void ApplyTradingStatusFilterWithWaitCursor()
        {
            UseWaitCursor = true;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                ApplyTradingStatusFilter();
            }
            finally
            {
                UseWaitCursor = false;
                Cursor.Current = Cursors.Default;
                Application.DoEvents();
            }
        }

        private void ApplyTradingStatusFilter()
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) || !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition))
            {
                UpdateFilterCounts();
                return;
            }

            var symbols = GetMarketFilteredSymbols(definition)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var persianDateCache = new Dictionary<int, DateTime>();
            var filterContext = new FilterRunContext(
                symbol => ReadOrderedSymbolRows(definition, symbol, persianDateCache));
            IEnumerable<string> filtered = symbols;
            filtered = ApplyMainSymbolNameSearch(filtered);

            if (filter1GroupApplied[0] && HasDateColumn(definition) && !statusAllRadio.Checked)
            {
                var todaySymbols = GetSymbolsTradedOnDate(definition, symbols, DateTime.Today.Date);
                var showTraded = statusPositiveRadio.Checked;
                filtered = filtered.Where(symbol => showTraded == todaySymbols.Contains(symbol));
            }
            if (filter1GroupApplied[1])
                filtered = ApplyNameFilter(filtered);
            if (filter1GroupApplied[2])
                filtered = ApplyVolumeRatioFilter(filtered, definition, filterContext);
            if (filter1GroupApplied[8])
                filtered = ApplyCandleVolumeRatioFilter(filtered, definition, filterContext);
            if (filter1GroupApplied[9])
                filtered = ApplyVolumeTrendFilter(filtered, definition, filterContext);
            if (filter1GroupApplied[3])
                filtered = ApplyPastDaysFilter(filtered, definition, filterContext);
            if (filter1GroupApplied[4])
                filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparisonFirstComboBox1, comparisonOperatorComboBox2, comparisonSecondComboBox1, comparisonFirstTextBox2, comparisonSecondTextBox2);
            if (filter1GroupApplied[5])
                filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparisonFirstComboBox2, comparisonOperatorComboBox1, comparisonSecondComboBox2, comparisonFirstTextBox1, comparisonSecondTextBox1);
            if (filter1GroupApplied[6])
                filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparisonFirstComboBox3, comparisonOperatorComboBox3, comparisonSecondComboBox3, comparisonFirstTextBox3, comparisonSecondTextBox3);

            if (filter1GroupApplied[7] && IsOhlcChangeFilterActive())
            {
                var field = NormalizeOhlcChangeField(ohlcChangeFieldComboBox.SelectedItem?.ToString());
                var nText = NormalizeTradingDigits(ohlcChangeDaysTextBox.Text).Trim();
                var percentText = NormalizeTradingDigits(ohlcChangePercentTextBox.Text).Trim();
                var op = GetOhlcChangeOperator();
                if (!string.IsNullOrEmpty(field) &&
                    int.TryParse(nText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > 0 &&
                    double.TryParse(percentText, NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) &&
                    double.IsFinite(percent) && !string.IsNullOrWhiteSpace(op))
                {
                    filtered = filtered.Where(symbol =>
                        TryGetOhlcChange(definition, symbol, field, n, filterContext, out var changePercent) &&
                        CompareNumeric(changePercent, percent, op));
                }
            }

            if (filter2GroupApplied[0])
                filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparison2FirstComboBox1, comparison2OperatorComboBox1, comparison2SecondComboBox1, comparison2FirstOffsetTextBox1, comparison2SecondOffsetTextBox1);
            if (filter2GroupApplied[1])
                filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparison2FirstComboBox2, comparison2OperatorComboBox2, comparison2SecondComboBox2, comparison2FirstOffsetTextBox2, comparison2SecondOffsetTextBox2);
            if (filter2GroupApplied[2])
                filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparison2FirstComboBox3, comparison2OperatorComboBox3, comparison2SecondComboBox3, comparison2FirstOffsetTextBox3, comparison2SecondOffsetTextBox3);
            if (filter2GroupApplied[3])
                filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox1, comparisonRangeOperatorComboBox1, comparisonRangeSecondComboBox1, comparisonRangeOffsetTextBox1);
            if (filter2GroupApplied[4])
                filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox2, comparisonRangeOperatorComboBox2, comparisonRangeSecondComboBox2, comparisonRangeOffsetTextBox2);
            if (filter2GroupApplied[5])
                filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox3, comparisonRangeOperatorComboBox3, comparisonRangeSecondComboBox3, comparisonRangeOffsetTextBox3);
            if (filter2GroupApplied[6])
                filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox4, comparisonRangeOperatorComboBox4, comparisonRangeSecondComboBox4, comparisonRangeOffsetTextBox4);

            if (filters3Applied)
                filtered = ApplyFilters3(filtered, definition, filterContext);

            if (filter4GroupApplied[0])
                filtered = ApplyFilters4(filtered, definition, filterContext);

            if (filter4GroupApplied[1])
                filtered = ApplyMacdFilters4(filtered, definition, filterContext);

            if (filter4GroupApplied[2])
                filtered = ApplyIchimokuFilters4(filtered, definition, filterContext);

            if (filter4GroupApplied[3])
                filtered = ApplyStochRsiFilters4(filtered, definition, filterContext);

            var result = filtered.ToList();
            internalPortfolioUpdate = true;
            try
            {
                stocksDataGridView.Rows.Clear();
                for (var i = 0; i < result.Count; i++)
                    stocksDataGridView.Rows.Add(i + 1, result[i], string.Empty, selectedStockSymbols.Contains(result[i]), null);
            }
            finally
            {
                internalPortfolioUpdate = false;
            }

            UpdateSelectionControls();
            UpdateFilterCounts();
            var loadVersion = ++latestTradeDateLoadVersion;
            _ = LoadLatestTradeDatesAsync(definition, result, loadVersion);
            _ = LoadLatestVolumesAsync(definition, result, loadVersion);
        }

        private void SymbolSearchTextBox_TextChanged(object? sender, EventArgs e)
        {
            if (IsDisposed || string.IsNullOrWhiteSpace(displayedPortfolioName))
                return;

            ApplyTradingStatusFilterWithWaitCursor();
        }

        private IEnumerable<string> ApplyMainSymbolNameSearch(IEnumerable<string> symbols)
        {
            var phrase = NormalizeSymbolName(symbolSearchTextBox.Text);
            if (string.IsNullOrWhiteSpace(phrase))
                return symbols;

            return symbols.Where(symbol =>
                NormalizeSymbolName(symbol).Contains(phrase, StringComparison.OrdinalIgnoreCase));
        }

        private IEnumerable<string> ApplyNameFilter(IEnumerable<string> symbols)
        {
            var phrase = NormalizeSymbolName(nameTextBox.Text);
            if (string.IsNullOrWhiteSpace(phrase))
                return symbols;
            var mode = nameComboBox.SelectedIndex - 1;
            if (mode < 0)
                return symbols;
            return symbols.Where(symbol => MatchesNameFilter(symbol, phrase, mode));
        }

        private static bool MatchesNameFilter(string symbol, string phrase, int mode)
        {
            var name = NormalizeSymbolName(symbol);
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(phrase))
                return true;
            var index = name.IndexOf(phrase, StringComparison.OrdinalIgnoreCase);
            var found = index >= 0;
            return mode switch
            {
                0 => found && index == 0,
                1 => found && index + phrase.Length == name.Length,
                2 => found && index > 0 && index + phrase.Length < name.Length,
                3 => found,
                4 => !found,
                _ => found
            };
        }

        private static string NormalizeSymbolName(string value) => (value ?? string.Empty).Trim().Replace('ي', 'ی').Replace('ى', 'ی').Replace('ك', 'ک');

        private void UpdateStocksGridCount()
        {
            if (stocksGridCountLabel != null)
                stocksGridCountLabel.Text = $"نمادها: {ToPersianDigits(stocksDataGridView.Rows.Count.ToString())}";
        }

        private void UpdateFilterCounts()
        {
            var totalCount = 0;

            if (!string.IsNullOrWhiteSpace(displayedPortfolioName) &&
                loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition))
            {
                totalCount = (definition.Symbols ?? new List<string>())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();
            }

            var foundCount = stocksDataGridView.Rows.Count;
            var text = $"کل: {ToPersianDigits(totalCount.ToString())}    پیدا شده: {ToPersianDigits(foundCount.ToString())}";

            if (filterCountLabel != null)
                filterCountLabel.Text = text;
            if (filterCountLabel2 != null)
                filterCountLabel2.Text = text;
            UpdateFilters3Count(text);
            if (filterCountLabel4 != null)
                filterCountLabel4.Text = text;

            if (marketCountLabel != null)
                marketCountLabel.Text = text;
        }

        private IEnumerable<string> ApplyVolumeRatioFilter(IEnumerable<string> symbols, PortfolioDefinition definition, FilterRunContext filterContext)
        {
            // Missing or invalid volume data excludes the symbol from the result.
            var ratioText = NormalizeTradingDigits(volumeRatioTextBox.Text).Trim();
            var nText = NormalizeTradingDigits(textBox1.Text).Trim();
            if (!double.TryParse(ratioText, NumberStyles.Float, CultureInfo.InvariantCulture, out var threshold) ||
                !double.IsFinite(threshold) ||
                !int.TryParse(nText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) || n <= 0)
                return symbols;

            if (volumeRatioOperatorComboBox.SelectedIndex < 0 || volumeRatioOperatorComboBox.SelectedItem == null)
                return symbols;

            var op = volumeRatioOperatorComboBox.SelectedItem.ToString()?.Trim() ?? string.Empty;
            var calculated = new List<(string Symbol, double Ratio)>();
            var volumeColumn = GetMappingColumn(definition, "حجم");
            var dataPathValid = !string.IsNullOrWhiteSpace(definition.DataPath) && Directory.Exists(definition.DataPath);

            foreach (var symbol in symbols)
            {
                if (volumeColumn > 0 && dataPathValid && TryGetLatestVolumeRatio(definition, symbol, n, filterContext, volumeColumn, out var ratio))
                    calculated.Add((symbol, ratio));
            }

            // Use one consistent tolerance for all three operators so >, < and =
            // form a disjoint partition of every ratio that could be calculated.
            var tolerance = 1e-10 * Math.Max(1.0, Math.Abs(threshold));

            var result = calculated
                .Where(x => MatchesVolumeRatioOperator(x.Ratio, threshold, tolerance, op))
                .Select(x => x.Symbol)
                .ToList();

            return result;
        }

        private static bool MatchesVolumeRatioOperator(double ratio, double threshold, double tolerance, string op)
        {
            var normalized = NormalizeSymbolName(op);
            var delta = ratio - threshold;

            return normalized switch
            {
                ">" or "بزرگتر از" or "بزرگتر" => delta > tolerance,
                "<" or "کوچکتر از" or "کوچکتر" => delta < -tolerance,
                "=" or "==" or "مساوی" => Math.Abs(delta) <= tolerance,
                ">=" or "بزرگتر یا مساوی" or "بزرگتر مساوی" => delta >= -tolerance,
                "<=" or "کوچکتر یا مساوی" or "کوچکتر مساوی" => delta <= tolerance,
                "!=" => Math.Abs(delta) > tolerance,
                _ => false
            };
        }

        private bool TryGetLatestVolumeRatio(PortfolioDefinition definition, string symbol, int n, FilterRunContext filterContext, int volumeColumn, out double ratio)
        {
            ratio = 0;

            List<string[]> rows;
            try
            {
                rows = filterContext.GetRows(symbol);
            }
            catch
            {
                return false;
            }

            // The ratio is valid only when the latest candle and all n preceding
            // candles have valid volumes. Never silently shorten the averaging window.
            if (n <= 0 || rows.Count - 1 < n)
                return false;

            if (volumeColumn > rows[^1].Length ||
                !TryParseTradingNumber(rows[^1][volumeColumn - 1], out var latestVolume) ||
                !double.IsFinite(latestVolume) || latestVolume < 0)
                return false;

            double volumeSum = 0;
            for (var offset = n; offset >= 1; offset--)
            {
                var row = rows[rows.Count - 1 - offset];
                if (volumeColumn > row.Length ||
                    !TryParseTradingNumber(row[volumeColumn - 1], out var volume) ||
                    !double.IsFinite(volume) || volume < 0)
                    return false;

                volumeSum += volume;
            }

            var average = volumeSum / n;
            if (average <= 0)
                return false;

            ratio = latestVolume / average;
            return double.IsFinite(ratio);
        }

        private IEnumerable<string> ApplyPastDaysFilter(IEnumerable<string> symbols, PortfolioDefinition definition, FilterRunContext filterContext)
        {
            if (!HasDateColumn(definition)) return symbols;
            var nText = NormalizeTradingDigits(pastDaysTextBox.Text).Trim();
            if (!int.TryParse(nText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) || n < 0) return symbols;
            if (pastDaysStatusComboBox.SelectedIndex < 0 || pastDaysStatusComboBox.SelectedItem == null) return symbols;

            var fromDate = DateTime.Today.Date.AddDays(-n);
            var op = pastDaysStatusComboBox.SelectedItem.ToString()?.Trim() ?? string.Empty;
            var showTraded = !IsNegativePastDaysOption(op);
            return symbols.Where(symbol => showTraded == HasTradeInDateRange(definition, symbol, fromDate, DateTime.Today.Date, filterContext));
        }

        private bool HasTradeInDateRange(PortfolioDefinition definition, string symbol, DateTime fromDate, DateTime toDate, FilterRunContext filterContext)
        {
            if (!HasDateColumn(definition) || string.IsNullOrWhiteSpace(definition.DataPath) || !Directory.Exists(definition.DataPath)) return false;
            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0) dateColumn = GetMappingColumn(definition, "تاریخ لاتین");
            if (dateColumn <= 0) return false;
            var symbolColumn = GetMappingColumn(definition, "نماد");
            try
            {
                var rows = filterContext.GetRows(symbol);
                foreach (var row in rows)
                {
                    if (dateColumn > row.Length) continue;
                    if (TryParseSourceDate(row[dateColumn - 1], definition, out var date) &&
                        date.Date >= fromDate && date.Date <= toDate)
                        return true;
                }
            }
            catch { }
            return false;
        }

        private bool FileContainsDateRange(PortfolioDefinition definition, string filePath, string symbol, int symbolColumn, int dateColumn, DateTime fromDate, DateTime toDate)
        {
            var firstLine = true;
            foreach (var line in File.ReadLines(filePath, DetectTradingDataEncoding(filePath)))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var row = SplitTradingDataLine(line, definition.Separator);
                if (firstLine && definition.HasHeader) { firstLine = false; continue; }
                firstLine = false;
                if (definition.SymbolSource == SymbolSource.InsideFile &&
                    (symbolColumn <= 0 || symbolColumn > row.Length || !string.Equals(row[symbolColumn - 1].Trim(), symbol, StringComparison.OrdinalIgnoreCase))) continue;
                if (dateColumn > row.Length || !TryParseSourceDate(row[dateColumn - 1], definition, out var date)) continue;
                if (date.Date >= fromDate && date.Date <= toDate) return true;
            }
            return false;
        }

        private static bool IsNegativePastDaysOption(string value)
        {
            var normalized = NormalizeSymbolName(value);
            return normalized.Contains("نداشته", StringComparison.OrdinalIgnoreCase) || normalized.Contains("خیر", StringComparison.OrdinalIgnoreCase) || normalized.Contains("عدم", StringComparison.OrdinalIgnoreCase);
        }

        private bool HasTradeOnDate(PortfolioDefinition definition, string symbol, DateTime targetDate)
        {
            if (!HasDateColumn(definition) || string.IsNullOrWhiteSpace(definition.DataPath) || !Directory.Exists(definition.DataPath)) return false;
            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0) dateColumn = GetMappingColumn(definition, "تاریخ لاتین");
            if (dateColumn <= 0) return false;
            var symbolColumn = GetMappingColumn(definition, "نماد");
            try
            {
                foreach (var file in GetSymbolFiles(definition, symbol))
                    if (FileContainsDate(definition, file, symbol, symbolColumn, dateColumn, targetDate)) return true;
            }
            catch { }
            return false;
        }

        private bool FileContainsDate(PortfolioDefinition definition, string filePath, string symbol, int symbolColumn, int dateColumn, DateTime targetDate)
        {
            var firstLine = true;
            foreach (var line in File.ReadLines(filePath, DetectTradingDataEncoding(filePath)))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var row = SplitTradingDataLine(line, definition.Separator);
                if (firstLine && definition.HasHeader) { firstLine = false; continue; }
                firstLine = false;
                if (definition.SymbolSource == SymbolSource.InsideFile &&
                    (symbolColumn <= 0 || symbolColumn > row.Length || !string.Equals(row[symbolColumn - 1].Trim(), symbol, StringComparison.OrdinalIgnoreCase))) continue;
                if (dateColumn <= row.Length && TryParseSourceDate(row[dateColumn - 1], definition, out var date) && date.Date == targetDate) return true;
            }
            return false;
        }

        private HashSet<string> GetSymbolsTradedOnDate(PortfolioDefinition definition, IEnumerable<string> symbols, DateTime targetDate)
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!HasDateColumn(definition) || string.IsNullOrWhiteSpace(definition.DataPath) || !Directory.Exists(definition.DataPath))
                return result;

            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0) dateColumn = GetMappingColumn(definition, "تاریخ لاتین");
            if (dateColumn <= 0) return result;

            var wanted = new HashSet<string>(symbols.Where(s => !string.IsNullOrWhiteSpace(s)), StringComparer.OrdinalIgnoreCase);
            if (wanted.Count == 0) return result;

            var symbolColumn = GetMappingColumn(definition, "نماد");
            var extension = definition.FileType?.Trim().ToUpperInvariant() switch { "CSV" => ".csv", "PRN" => ".prn", _ => ".txt" };

            try
            {
                foreach (var file in Directory.EnumerateFiles(definition.DataPath, "*" + extension, SearchOption.TopDirectoryOnly))
                {
                    if (result.Count == wanted.Count) break;

                    var fileSymbol = Path.GetFileNameWithoutExtension(file);
                    if (definition.SymbolSource == SymbolSource.FileName && !wanted.Contains(fileSymbol))
                        continue;

                    var firstLine = true;
                    foreach (var line in File.ReadLines(file, DetectTradingDataEncoding(file)))
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var row = SplitTradingDataLine(line, definition.Separator);
                        if (firstLine && definition.HasHeader) { firstLine = false; continue; }
                        firstLine = false;

                        if (dateColumn > row.Length || !TryParseSourceDate(row[dateColumn - 1], definition, out var date) || date.Date != targetDate)
                            continue;

                        var symbol = definition.SymbolSource == SymbolSource.FileName
                            ? fileSymbol
                            : (symbolColumn > 0 && symbolColumn <= row.Length ? row[symbolColumn - 1].Trim() : string.Empty);
                        if (wanted.Contains(symbol))
                            result.Add(symbol);
                    }
                }
            }
            catch { }

            return result;
        }

        private bool HasTradeOnToday(PortfolioDefinition definition, string symbol) => HasTradeOnDate(definition, symbol, DateTime.Today.Date);

        private static DateTime? ParseTradingDate(string value, PortfolioDefinition definition)
        {
            return TryParseSourceDate(value, definition, out var date) ? date : null;
        }

        private static bool TryParseSourceDate(string value, PortfolioDefinition definition, out DateTime date)
        {
            return TryParseSourceDate(value, definition,
                definition.Calendar == InputCalendar.Gregorian ? null : new PersianCalendar(), out date);
        }

        private static bool TryParseSourceDate(
            string value,
            PortfolioDefinition definition,
            PersianCalendar? persianCalendar,
            out DateTime date,
            Dictionary<int, DateTime>? persianDateCache = null)
        {
            date = default;
            var normalized = NormalizeTradingDigits(value).AsSpan().Trim();
            if (normalized.IsEmpty) return false;

            var year = 0;
            var month = 0;
            var day = 0;
            var position = 0;
            var partCount = 0;
            ReadOnlySpan<char> yearPart = default;
            ReadOnlySpan<char> monthPart = default;
            ReadOnlySpan<char> dayPart = default;

            while (position < normalized.Length && partCount < 3)
            {
                while (position < normalized.Length && IsSourceDateSeparator(normalized[position]))
                    position++;

                if (position >= normalized.Length)
                    break;

                var start = position;
                while (position < normalized.Length && !IsSourceDateSeparator(normalized[position]))
                    position++;

                var part = normalized.Slice(start, position - start);
                if (partCount == 0) yearPart = part;
                else if (partCount == 1) monthPart = part;
                else dayPart = part;
                partCount++;
            }

            var separatedDateValid =
                partCount >= 3 &&
                int.TryParse(yearPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out year) &&
                int.TryParse(monthPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out month) &&
                int.TryParse(dayPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out day);

            if (!separatedDateValid)
            {
                Span<char> digits = stackalloc char[8];
                var digitCount = 0;
                foreach (var character in normalized)
                {
                    if (char.IsDigit(character) && digitCount < digits.Length)
                        digits[digitCount++] = character;
                }

                if (digitCount < 8 ||
                    !int.TryParse(digits[..4], NumberStyles.Integer, CultureInfo.InvariantCulture, out year) ||
                    !int.TryParse(digits.Slice(4, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out month) ||
                    !int.TryParse(digits.Slice(6, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out day))
                    return false;
            }

            try
            {

                if (definition.Calendar == InputCalendar.Gregorian)
                {
                    date = new DateTime(year, month, day);
                }
                else
                {
                    var cacheKey = year * 10000 + month * 100 + day;
                    if (persianDateCache != null && persianDateCache.TryGetValue(cacheKey, out var cachedDate))
                    {
                        date = cachedDate;
                    }
                    else
                    {
                        date = (persianCalendar ?? throw new InvalidOperationException("Persian calendar was not initialized."))
                            .ToDateTime(year, month, day, 0, 0, 0, 0).Date;
                        persianDateCache?.TryAdd(cacheKey, date);
                    }
                }

                return true;
            }
            catch { return false; }
        }

        private static bool IsSourceDateSeparator(char value) =>
            value is '/' or '-' or '.' or '\\' or ' ';

        private static bool CompareNumeric(double left, double right, string op)
        {
            var normalized = NormalizeSymbolName(op);
            return normalized switch
            {
                ">" => left > right,
                ">=" => left >= right,
                "<" => left < right,
                "<=" => left <= right,
                "=" => Math.Abs(left - right) < 1e-12,
                "==" => Math.Abs(left - right) < 1e-12,
                "!=" => Math.Abs(left - right) >= 1e-12,
                "مساوی" => Math.Abs(left - right) < 1e-12,
                "بزرگتر از" => left > right,
                "بزرگتر" => left > right,
                "بزرگتر یا مساوی" => left >= right,
                "بزرگتر مساوی" => left >= right,
                "کوچکتر از" => left < right,
                "کوچکتر" => left < right,
                "کوچکتر یا مساوی" => left <= right,
                "کوچکتر مساوی" => left <= right,
                _ => false
            };
        }

        private static bool TryParseTradingNumber(string value, out double number)
        {
            var normalized = NormalizeTradingDigits(value).Trim().Replace(",", string.Empty).Replace("٬", string.Empty).Replace(" ", string.Empty);
            return double.TryParse(normalized, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out number);
        }

        private IEnumerable<string> GetSymbolFiles(PortfolioDefinition definition, string symbol)
        {
            var extension = definition.FileType?.Trim().ToUpperInvariant() switch { "CSV" => ".csv", "PRN" => ".prn", _ => ".txt" };
            if (definition.SymbolSource == SymbolSource.FileName)
            {
                var direct = Path.Combine(definition.DataPath, symbol + extension);
                if (File.Exists(direct))
                {
                    yield return direct;
                    yield break;
                }

                foreach (var file in Directory.EnumerateFiles(definition.DataPath, "*" + extension, SearchOption.TopDirectoryOnly)
                             .OrderBy(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase))
                {
                    if (string.Equals(Path.GetFileNameWithoutExtension(file), symbol, StringComparison.OrdinalIgnoreCase))
                        yield return file;
                }
                yield break;
            }

            foreach (var file in Directory.EnumerateFiles(definition.DataPath, "*" + extension, SearchOption.TopDirectoryOnly)
                         .OrderBy(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase))
                yield return file;
        }

        // All candle-offset filters use this common ordered row set. When a date
        // column is configured, rows with unparseable dates are excluded and the
        // remaining candles are sorted oldest-to-newest by their actual date.
        // This makes index 0 (from the end) the latest dated candle even when
        // one symbol's rows are spread across multiple files.
        private List<string[]> ReadOrderedSymbolRows(
            PortfolioDefinition definition,
            string symbol,
            Dictionary<int, DateTime>? persianDateCache = null)
        {
            var symbolColumn = GetMappingColumn(definition, "نماد");
            var dateColumn = GetMappingColumn(definition, "تاریخ");
            if (dateColumn <= 0)
                dateColumn = GetMappingColumn(definition, "تاریخ لاتین");

            var collected = new List<(DateTime Date, long Sequence, string[] Row)>();
            var filesContainingSymbolRows = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long sequence = 0;
            var persianCalendar = definition.Calendar == InputCalendar.Gregorian
                ? null
                : new PersianCalendar();

            foreach (var file in GetSymbolFiles(definition, symbol))
            {
                var lines = File.ReadAllLines(file, DetectTradingDataEncoding(file));

                var firstLine = true;
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var row = SplitTradingDataLine(line, definition.Separator);

                    if (firstLine && definition.HasHeader)
                    {
                        firstLine = false;
                        continue;
                    }
                    firstLine = false;

                    if (definition.SymbolSource == SymbolSource.InsideFile &&
                        (symbolColumn <= 0 || symbolColumn > row.Length ||
                         !string.Equals(row[symbolColumn - 1].Trim(), symbol, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    filesContainingSymbolRows.Add(file);
                    if (dateColumn > 0)
                    {
                        if (dateColumn > row.Length)
                            continue;

                        var validDate = TryParseSourceDate(
                            row[dateColumn - 1],
                            definition,
                            persianCalendar,
                            out var date,
                            persianDateCache);
                        if (!validDate)
                            continue;
                        collected.Add((date.Date, sequence++, row));
                    }
                    else
                    {
                        collected.Add((DateTime.MinValue, sequence++, row));
                    }
                }
            }

            // Without dates, chronology across separate inside-file data sources
            // cannot be inferred safely. Do not let arbitrary file order silently
            // produce incorrect candle offsets.
            if (dateColumn <= 0 && definition.SymbolSource == SymbolSource.InsideFile && filesContainingSymbolRows.Count > 1)
            {
                return new List<string[]>();
            }

            var orderedRows = dateColumn > 0
                ? collected.OrderBy(x => x.Date).ThenBy(x => x.Sequence).Select(x => x.Row).ToList()
                : collected.OrderBy(x => x.Sequence).Select(x => x.Row).ToList();

            return orderedRows;
        }

        private static int GetMappingColumn(PortfolioDefinition definition, string field)
        {
            if (definition.Mappings == null)
                return 0;

            var aliases = field switch
            {
                "اولین" => new[] { "اولین" },
                "آخرین" => new[] { "آخرین" },
                "حجم" => new[] { "حجم" },
                _ => new[] { field }
            };

            var mapping = definition.Mappings.FirstOrDefault(m =>
                aliases.Any(alias => string.Equals(
                    m.Field?.Trim(),
                    alias,
                    StringComparison.OrdinalIgnoreCase)));

            return mapping?.Column ?? 0;
        }

        private static string NormalizeTradingDigits(string value)
        {
            char[]? normalized = null;
            for (var i = 0; i < value.Length; i++)
            {
                var digit = value[i];
                if (digit < '۰' || digit > '۹')
                    continue;

                normalized ??= value.ToCharArray();
                normalized[i] = (char)('0' + (digit - '۰'));
            }

            return normalized == null ? value : new string(normalized);
        }

        private static string[] SplitTradingDataLine(string line, string? separator)
        {
            var actualSeparator = string.IsNullOrEmpty(separator) ? "," : separator;
            return actualSeparator.Length == 1
                ? line.Split(actualSeparator[0], StringSplitOptions.None)
                : line.Split(actualSeparator, StringSplitOptions.None);
        }

        private static Encoding DetectTradingDataEncoding(string filePath)
        {
            using var stream = File.OpenRead(filePath);
            if (stream.Length >= 3)
            {
                var bom = new byte[3];
                stream.ReadExactly(bom, 0, 3);
                if (bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF) return new UTF8Encoding(false);
            }
            return Encoding.UTF8;
        }

        private void ConfigureComparisonFilterControls()
        {
            var filters = new[]
            {
                (comparisonFirstComboBox1, comparisonOperatorComboBox2, comparisonSecondComboBox1, comparisonFirstTextBox2, comparisonSecondTextBox2),
      (comparisonFirstComboBox2, comparisonOperatorComboBox1, comparisonSecondComboBox2, comparisonFirstTextBox1, comparisonSecondTextBox1),
      (comparisonFirstComboBox3, comparisonOperatorComboBox3, comparisonSecondComboBox3, comparisonFirstTextBox3, comparisonSecondTextBox3),
      (comparison2FirstComboBox1, comparison2OperatorComboBox1, comparison2SecondComboBox1, comparison2FirstOffsetTextBox1, comparison2SecondOffsetTextBox1),
      (comparison2FirstComboBox2, comparison2OperatorComboBox2, comparison2SecondComboBox2, comparison2FirstOffsetTextBox2, comparison2SecondOffsetTextBox2),
      (comparison2FirstComboBox3, comparison2OperatorComboBox3, comparison2SecondComboBox3, comparison2FirstOffsetTextBox3, comparison2SecondOffsetTextBox3)
            };
            foreach (var filter in filters)
            {
                filter.Item1.DropDownStyle = ComboBoxStyle.DropDownList;
                filter.Item2.DropDownStyle = ComboBoxStyle.DropDownList;
                filter.Item3.DropDownStyle = ComboBoxStyle.DropDownList;
            }
        }

        private void AttachComparisonFilterEvents()
        {
            if (comparisonFilterEventsAttached || IsDisposed) return;
            comparisonFilterEventsAttached = true;
            var filters = new[]
            {
                (comparisonFirstComboBox1, comparisonOperatorComboBox2, comparisonSecondComboBox1, comparisonFirstTextBox2, comparisonSecondTextBox2),
      (comparisonFirstComboBox2, comparisonOperatorComboBox1, comparisonSecondComboBox2, comparisonFirstTextBox1, comparisonSecondTextBox1),
      (comparisonFirstComboBox3, comparisonOperatorComboBox3, comparisonSecondComboBox3, comparisonFirstTextBox3, comparisonSecondTextBox3),
      (comparison2FirstComboBox1, comparison2OperatorComboBox1, comparison2SecondComboBox1, comparison2FirstOffsetTextBox1, comparison2SecondOffsetTextBox1),
      (comparison2FirstComboBox2, comparison2OperatorComboBox2, comparison2SecondComboBox2, comparison2FirstOffsetTextBox2, comparison2SecondOffsetTextBox2),
      (comparison2FirstComboBox3, comparison2OperatorComboBox3, comparison2SecondComboBox3, comparison2FirstOffsetTextBox3, comparison2SecondOffsetTextBox3)
            };
            foreach (var filter in filters)
            {
                filter.Item1.SelectedIndexChanged += ComparisonFilterChanged;
                filter.Item2.SelectedIndexChanged += ComparisonFilterChanged;
                filter.Item3.SelectedIndexChanged += ComparisonFilterChanged;
                filter.Item4.TextChanged += ComparisonFilterChanged;
                filter.Item5.TextChanged += ComparisonFilterChanged;
            }
            foreach (var range in new[]
            {
                (comparisonRangeFirstComboBox1, comparisonRangeOperatorComboBox1, comparisonRangeSecondComboBox1, comparisonRangeOffsetTextBox1),
                (comparisonRangeFirstComboBox2, comparisonRangeOperatorComboBox2, comparisonRangeSecondComboBox2, comparisonRangeOffsetTextBox2),
                (comparisonRangeFirstComboBox3, comparisonRangeOperatorComboBox3, comparisonRangeSecondComboBox3, comparisonRangeOffsetTextBox3),
                (comparisonRangeFirstComboBox4, comparisonRangeOperatorComboBox4, comparisonRangeSecondComboBox4, comparisonRangeOffsetTextBox4)
            })
            {
                range.Item1.SelectedIndexChanged += ComparisonFilterChanged;
                range.Item2.SelectedIndexChanged += ComparisonFilterChanged;
                range.Item3.SelectedIndexChanged += ComparisonFilterChanged;
                range.Item4.TextChanged += ComparisonFilterChanged;
            }
            nameComboBox.SelectedIndexChanged += ComparisonBaseFilterChanged;
            nameTextBox.TextChanged += ComparisonBaseFilterChanged;
            volumeRatioTextBox.TextChanged += ComparisonBaseFilterChanged;
            volumeRatioOperatorComboBox.SelectedIndexChanged += ComparisonBaseFilterChanged;
            textBox1.TextChanged += ComparisonBaseFilterChanged;
            pastDaysTextBox.TextChanged += ComparisonBaseFilterChanged;
            pastDaysStatusComboBox.SelectedIndexChanged += ComparisonBaseFilterChanged;
            portfolioComboBox.SelectedIndexChanged += ComparisonBaseFilterChanged;
            refreshButton.Click += ComparisonBaseFilterChanged;
            // Filter controls are intentionally not applied while editing.
            // The user must press the main "تایید" button below the filters.
        }

        private void ComparisonFilterChanged(object? sender, EventArgs e)
        {
            if (resettingFilters) return;
        }

        private void ComparisonBaseFilterChanged(object? sender, EventArgs e)
        {
            if (resettingFilters) return;
            UpdateFilterControlAvailability();
        }

        private void ApplyComparisonFiltersToGridWithWaitCursor()
        {
            ApplyTradingStatusFilterWithWaitCursor();
        }

        private void ApplyComparisonFiltersToGrid()
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) || !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition)) return;
            var filterContext = new FilterRunContext(symbol => ReadOrderedSymbolRows(definition, symbol));
            IEnumerable<string> filtered = (definition.Symbols ?? new List<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase);
            filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparisonFirstComboBox1, comparisonOperatorComboBox2, comparisonSecondComboBox1, comparisonFirstTextBox2, comparisonSecondTextBox2);
            filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparisonFirstComboBox2, comparisonOperatorComboBox1, comparisonSecondComboBox2, comparisonFirstTextBox1, comparisonSecondTextBox1);
            filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparisonFirstComboBox3, comparisonOperatorComboBox3, comparisonSecondComboBox3, comparisonFirstTextBox3, comparisonSecondTextBox3);
            filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparison2FirstComboBox1, comparison2OperatorComboBox1, comparison2SecondComboBox1, comparison2FirstOffsetTextBox1, comparison2SecondOffsetTextBox1);
            filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparison2FirstComboBox2, comparison2OperatorComboBox2, comparison2SecondComboBox2, comparison2FirstOffsetTextBox2, comparison2SecondOffsetTextBox2);
            filtered = ApplyComparisonFilter(filtered, definition, filterContext, comparison2FirstComboBox3, comparison2OperatorComboBox3, comparison2SecondComboBox3, comparison2FirstOffsetTextBox3, comparison2SecondOffsetTextBox3);
            filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox1, comparisonRangeOperatorComboBox1, comparisonRangeSecondComboBox1, comparisonRangeOffsetTextBox1);
            filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox2, comparisonRangeOperatorComboBox2, comparisonRangeSecondComboBox2, comparisonRangeOffsetTextBox2);
            filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox3, comparisonRangeOperatorComboBox3, comparisonRangeSecondComboBox3, comparisonRangeOffsetTextBox3);
            filtered = ApplyComparisonRangeFilter(filtered, definition, filterContext, comparisonRangeFirstComboBox4, comparisonRangeOperatorComboBox4, comparisonRangeSecondComboBox4, comparisonRangeOffsetTextBox4);
            var result = filtered.ToList();
            var totalCount = (definition.Symbols ?? new List<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            UpdateFilterCounts();
            internalPortfolioUpdate = true;
            try
            {
                stocksDataGridView.Rows.Clear();
                for (var i = 0; i < result.Count; i++) stocksDataGridView.Rows.Add(i + 1, result[i], "", selectedStockSymbols.Contains(result[i]), null);
            }
            finally { internalPortfolioUpdate = false; }
            UpdateSelectionControls();
            UpdateFilterCounts();
        }

        private IEnumerable<string> GetDisplayedGridSymbols()
        {
            foreach (DataGridViewRow row in stocksDataGridView.Rows)
            {
                if (row.IsNewRow) continue;
                var symbol = Convert.ToString(row.Cells.Count > 1 ? row.Cells[1].Value : null)?.Trim();
                if (!string.IsNullOrWhiteSpace(symbol)) yield return symbol;
            }
        }

        private bool HasAnyActiveComparisonFilter() =>
            IsComparisonFilterActive(comparisonFirstComboBox1, comparisonOperatorComboBox2, comparisonSecondComboBox1, comparisonFirstTextBox2, comparisonSecondTextBox2) ||
            IsComparisonFilterActive(comparisonFirstComboBox2, comparisonOperatorComboBox1, comparisonSecondComboBox2, comparisonFirstTextBox1, comparisonSecondTextBox1) ||
            IsComparisonFilterActive(comparisonFirstComboBox3, comparisonOperatorComboBox3, comparisonSecondComboBox3, comparisonFirstTextBox3, comparisonSecondTextBox3) ||
            IsComparisonFilterActive(comparison2FirstComboBox1, comparison2OperatorComboBox1, comparison2SecondComboBox1, comparison2FirstOffsetTextBox1, comparison2SecondOffsetTextBox1) ||
            IsComparisonFilterActive(comparison2FirstComboBox2, comparison2OperatorComboBox2, comparison2SecondComboBox2, comparison2FirstOffsetTextBox2, comparison2SecondOffsetTextBox2) ||
            IsComparisonFilterActive(comparison2FirstComboBox3, comparison2OperatorComboBox3, comparison2SecondComboBox3, comparison2FirstOffsetTextBox3, comparison2SecondOffsetTextBox3) ||
            IsComparisonRangeFilterActive(comparisonRangeFirstComboBox1, comparisonRangeOperatorComboBox1, comparisonRangeSecondComboBox1, comparisonRangeOffsetTextBox1) ||
            IsComparisonRangeFilterActive(comparisonRangeFirstComboBox2, comparisonRangeOperatorComboBox2, comparisonRangeSecondComboBox2, comparisonRangeOffsetTextBox2) ||
            IsComparisonRangeFilterActive(comparisonRangeFirstComboBox3, comparisonRangeOperatorComboBox3, comparisonRangeSecondComboBox3, comparisonRangeOffsetTextBox3) ||
            IsComparisonRangeFilterActive(comparisonRangeFirstComboBox4, comparisonRangeOperatorComboBox4, comparisonRangeSecondComboBox4, comparisonRangeOffsetTextBox4);

        private static bool IsComparisonFilterActive(ComboBox firstFieldComboBox, ComboBox operatorComboBox, ComboBox secondFieldComboBox, TextBox firstOffsetTextBox, TextBox secondOffsetTextBox) =>
            TryGetComparisonSettings(firstFieldComboBox, operatorComboBox, secondFieldComboBox, firstOffsetTextBox, secondOffsetTextBox, out _, out _, out _, out _, out _);

        private static bool IsComparisonRangeFilterActive(ComboBox firstFieldComboBox, ComboBox operatorComboBox, ComboBox secondFieldComboBox, TextBox offsetTextBox) =>
            firstFieldComboBox.SelectedItem != null && operatorComboBox.SelectedItem != null && secondFieldComboBox.SelectedItem != null &&
            int.TryParse(NormalizeTradingDigits(offsetTextBox.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset) && offset >= 0;

        private IEnumerable<string> ApplyComparisonFilter(IEnumerable<string> symbols, PortfolioDefinition definition, FilterRunContext filterContext, ComboBox firstFieldComboBox, ComboBox operatorComboBox, ComboBox secondFieldComboBox, TextBox firstOffsetTextBox, TextBox secondOffsetTextBox)
        {
            if (!TryGetComparisonSettings(firstFieldComboBox, operatorComboBox, secondFieldComboBox, firstOffsetTextBox, secondOffsetTextBox, out var firstField, out var op, out var secondField, out var firstOffset, out var relativeOffset)) return symbols;
            var firstColumn = GetMappingColumn(definition, firstField);
            var secondColumn = GetMappingColumn(definition, secondField);
            var dataPathValid = !string.IsNullOrWhiteSpace(definition.DataPath) && Directory.Exists(definition.DataPath);
            return symbols.Where(symbol =>
            {
                if (firstColumn <= 0 || secondColumn <= 0 || !dataPathValid ||
                    !TryGetComparisonValues(symbol, firstColumn, secondColumn, firstOffset, relativeOffset, filterContext, out var left, out var right))
                {
                    return false;
                }
                return CompareComparisonOperator(left, right, op);
            });
        }

        private IEnumerable<string> ApplyComparisonRangeFilter(IEnumerable<string> symbols, PortfolioDefinition definition, FilterRunContext filterContext, ComboBox firstFieldComboBox, ComboBox operatorComboBox, ComboBox secondFieldComboBox, TextBox offsetTextBox)
        {
            if (firstFieldComboBox.SelectedItem == null || operatorComboBox.SelectedItem == null || secondFieldComboBox.SelectedItem == null)
                return symbols;
            if (!int.TryParse(NormalizeTradingDigits(offsetTextBox.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset) || offset <= 0)
                return symbols;

            var firstField = NormalizeComparisonField(firstFieldComboBox.SelectedItem.ToString());
            var secondField = NormalizeComparisonField(secondFieldComboBox.SelectedItem.ToString());
            var op = operatorComboBox.SelectedItem.ToString()?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(firstField) || string.IsNullOrWhiteSpace(secondField) || string.IsNullOrWhiteSpace(op))
                return symbols;

            var firstColumn = GetMappingColumn(definition, firstField);
            var secondColumn = GetMappingColumn(definition, secondField);
            var dataPathValid = !string.IsNullOrWhiteSpace(definition.DataPath) && Directory.Exists(definition.DataPath);
            if (firstColumn <= 0 || secondColumn <= 0 || !dataPathValid)
                return symbols.Where(_ =>
                {
                    return false;
                });

            return symbols.Where(symbol =>
            {
                List<string[]> rows;
                try
                {
                    rows = filterContext.GetRows(symbol);
                }
                catch
                {
                    return false;
                }

                // Files are ordered oldest to newest. Offset 0 is the latest candle;
                // compare its first-field value against the second-field value of
                // every preceding candle from 1 through the configured offset.
                if (rows.Count <= offset)
                {
                    return false;
                }

                var latestRow = rows[^1];
                if (firstColumn > latestRow.Length ||
                    !TryParseTradingNumber(latestRow[firstColumn - 1], out var latestValue) ||
                    !double.IsFinite(latestValue))
                {
                    return false;
                }

                for (var candleOffset = 1; candleOffset <= offset; candleOffset++)
                {
                    var row = rows[rows.Count - 1 - candleOffset];
                    if (secondColumn > row.Length ||
                        !TryParseTradingNumber(row[secondColumn - 1], out var rangeValue) ||
                        !double.IsFinite(rangeValue))
                    {
                        return false;
                    }
                    if (!CompareComparisonOperator(latestValue, rangeValue, op))
                        return false;
                }

                return true;
            });
        }

        private static bool TryGetComparisonSettings(ComboBox firstFieldComboBox, ComboBox operatorComboBox, ComboBox secondFieldComboBox, TextBox firstOffsetTextBox, TextBox secondOffsetTextBox, out string firstField, out string op, out string secondField, out int firstOffset, out int relativeOffset)
        {
            firstField = string.Empty; op = string.Empty; secondField = string.Empty; firstOffset = 0; relativeOffset = 0;
            if (firstFieldComboBox.SelectedItem == null || operatorComboBox.SelectedItem == null || secondFieldComboBox.SelectedItem == null) return false;
            if (!int.TryParse(NormalizeTradingDigits(firstOffsetTextBox.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out firstOffset) || firstOffset < 0) return false;
            if (!int.TryParse(NormalizeTradingDigits(secondOffsetTextBox.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out relativeOffset) || relativeOffset < 0) return false;
            firstField = NormalizeComparisonField(firstFieldComboBox.SelectedItem.ToString());
            secondField = NormalizeComparisonField(secondFieldComboBox.SelectedItem.ToString());
            op = operatorComboBox.SelectedItem.ToString()?.Trim() ?? string.Empty;
            return !string.IsNullOrEmpty(firstField) && !string.IsNullOrEmpty(secondField) && !string.IsNullOrEmpty(op);
        }

        private static string NormalizeComparisonField(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "O" => "اولین",
            "اولین" => "اولین",
            "H" or "بیشترین" => "بیشترین",
            "L" or "کمترین" => "کمترین",
            "C" or "آخرین" => "آخرین",
            _ => string.Empty
        };

        private bool TryGetComparisonValues(string symbol, int firstColumn, int secondColumn, int firstOffset, int secondOffset, FilterRunContext filterContext, out double left, out double right)
        {
            left = 0;
            right = 0;

            List<string[]> rows;
            try
            {
                rows = filterContext.GetRows(symbol);
            }
            catch
            {
                return false;
            }

            var firstIndex = rows.Count - 1 - firstOffset;
            var secondIndex = rows.Count - 1 - secondOffset;
            if (firstOffset < 0 || secondOffset < 0 || firstIndex < 0 || secondIndex < 0 ||
                firstIndex >= rows.Count || secondIndex >= rows.Count)
                return false;

            var firstRow = rows[firstIndex];
            var secondRow = rows[secondIndex];
            if (firstColumn > firstRow.Length || secondColumn > secondRow.Length ||
                !TryParseTradingNumber(firstRow[firstColumn - 1], out left) ||
                !TryParseTradingNumber(secondRow[secondColumn - 1], out right))
                return false;

            // Zero and negative OHLC values are not valid market prices for comparison filters.
            return double.IsFinite(left) && double.IsFinite(right) && left > 0 && right > 0;
        }

        private static bool CompareComparisonOperator(double left, double right, string op) => op.Trim() switch
        {
            ">" => left > right,
            "<" => left < right,
            "=" => Math.Abs(left - right) < 1e-12,
            ">=" => left >= right,
            "<=" => left <= right,
            "!=" => Math.Abs(left - right) >= 1e-12,
            _ => false
        };

        private void AttachOhlcChangeFilterEvents()
        {
            if (ohlcChangeFilterEventsAttached || IsDisposed) return;
            ohlcChangeFilterEventsAttached = true;
            ohlcChangeFieldComboBox.SelectedIndexChanged += OhlcChangeFilterChanged;
            ohlcChangeDaysTextBox.TextChanged += OhlcChangeFilterChanged;
            ohlcChangePercentTextBox.TextChanged += OhlcChangeFilterChanged;
            ohlcChangeDirectionComboBox.SelectedIndexChanged += OhlcChangeFilterChanged;
            nameComboBox.SelectedIndexChanged += OhlcBaseFilterChanged;
            nameTextBox.TextChanged += OhlcBaseFilterChanged;
            volumeRatioTextBox.TextChanged += OhlcBaseFilterChanged;
            volumeRatioOperatorComboBox.SelectedIndexChanged += OhlcBaseFilterChanged;
            textBox1.TextChanged += OhlcBaseFilterChanged;
            pastDaysTextBox.TextChanged += OhlcBaseFilterChanged;
            pastDaysStatusComboBox.SelectedIndexChanged += OhlcBaseFilterChanged;
            portfolioComboBox.SelectedIndexChanged += OhlcBaseFilterChanged;
            refreshButton.Click += OhlcBaseFilterChanged;
            UpdateOhlcChangeFilterAvailability();
        }

        private void OhlcChangeFilterChanged(object? sender, EventArgs e)
        {
            if (resettingFilters) return;
            UpdateOhlcChangeFilterAvailability();
        }

        private void OhlcBaseFilterChanged(object? sender, EventArgs e)
        {
            if (resettingFilters) return;
            UpdateOhlcChangeFilterAvailability();
        }

        private void UpdateOhlcChangeFilterAvailability() => UpdateFilterControlAvailability();

        private void ApplyOhlcChangeFilterToGridWithWaitCursor()
        {
            ApplyTradingStatusFilterWithWaitCursor();
        }

        private bool IsOhlcChangeFilterActive()
        {
            if (ohlcChangeFieldComboBox.SelectedItem == null || ohlcChangeDirectionComboBox.SelectedItem == null) return false;
            if (string.IsNullOrEmpty(NormalizeOhlcChangeField(ohlcChangeFieldComboBox.SelectedItem.ToString()))) return false;
            if (!int.TryParse(NormalizeTradingDigits(ohlcChangeDaysTextBox.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) || n <= 0) return false;
            if (!double.TryParse(NormalizeTradingDigits(ohlcChangePercentTextBox.Text).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var percent)) return false;
            return !string.IsNullOrWhiteSpace(GetOhlcChangeOperator());
        }

        private string GetOhlcChangeOperator()
        {
            return ohlcChangeDirectionComboBox.SelectedItem?.ToString()?.Trim() ?? string.Empty;
        }

        private void ApplyOhlcChangeFilterToGrid()
        {
            if (string.IsNullOrWhiteSpace(displayedPortfolioName) || !loadedPortfolios.TryGetValue(displayedPortfolioName, out var definition)) return;
            var field = NormalizeOhlcChangeField(ohlcChangeFieldComboBox.SelectedItem?.ToString());
            if (string.IsNullOrEmpty(field)) return;
            if (!int.TryParse(NormalizeTradingDigits(ohlcChangeDaysTextBox.Text).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) || n <= 0) return;
            if (!double.TryParse(NormalizeTradingDigits(ohlcChangePercentTextBox.Text).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var percent)) return;
            var op = GetOhlcChangeOperator();
            if (string.IsNullOrWhiteSpace(op)) return;
            var symbols = (definition.Symbols ?? new List<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var filterContext = new FilterRunContext(symbol => ReadOrderedSymbolRows(definition, symbol));
            var result = symbols.Where(symbol => TryGetOhlcChange(definition, symbol, field, n, filterContext, out var changePercent) && CompareNumeric(changePercent, percent, op)).ToList();
            var totalCount = (definition.Symbols ?? new List<string>()).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            UpdateFilterCounts();
            internalPortfolioUpdate = true;
            try
            {
                stocksDataGridView.Rows.Clear();
                for (var i = 0; i < result.Count; i++) stocksDataGridView.Rows.Add(i + 1, result[i], "", selectedStockSymbols.Contains(result[i]), null);
            }
            finally { internalPortfolioUpdate = false; }
            UpdateSelectionControls();
            var loadVersion = ++latestTradeDateLoadVersion;
            _ = LoadLatestTradeDatesAsync(definition, result, loadVersion);
            _ = LoadLatestVolumesAsync(definition, result, loadVersion);
        }

        private IEnumerable<string> GetDisplayedGridSymbolsForOhlcFilter()
        {
            foreach (DataGridViewRow row in stocksDataGridView.Rows)
            {
                if (row.IsNewRow) continue;
                var symbol = Convert.ToString(row.Cells.Count > 1 ? row.Cells[1].Value : null)?.Trim();
                if (!string.IsNullOrWhiteSpace(symbol)) yield return symbol;
            }
        }

        private bool TryGetOhlcChange(PortfolioDefinition definition, string symbol, string field, int n, FilterRunContext filterContext, out double changePercent)
        {
            changePercent = 0;
            var column = GetMappingColumn(definition, field);
            if (column <= 0 || string.IsNullOrWhiteSpace(definition.DataPath) || !Directory.Exists(definition.DataPath))
                return false;

            List<string[]> rows;
            try
            {
                rows = filterContext.GetRows(symbol);
            }
            catch
            {
                return false;
            }

            if (n <= 0 || rows.Count <= n)
                return false;

            var latestRow = rows[^1];
            var previousRow = rows[rows.Count - 1 - n];
            if (column > latestRow.Length || column > previousRow.Length ||
                !TryParseTradingNumber(latestRow[column - 1], out var latest) ||
                !TryParseTradingNumber(previousRow[column - 1], out var previous) ||
                latest <= 0 || previous <= 0 || !double.IsFinite(latest) || !double.IsFinite(previous))
                return false;

            changePercent = (latest - previous) / Math.Abs(previous) * 100.0;
            return double.IsFinite(changePercent);
        }

        private static string NormalizeOhlcChangeField(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            "O" or "اولین" => "اولین",
            "H" or "بیشترین" => "بیشترین",
            "L" or "کمترین" => "کمترین",
            "C" or "آخرین" => "آخرین",
            _ => string.Empty
        };

        private void hideChartButton_Click(object sender, EventArgs e)
        {

        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }

        private void symbolDefinitionMenuItem_Click(object sender, EventArgs e)
        {
            using var form = new SymbolDefinitionForm();
            form.ShowDialog(this);

            LoadMarketFilterItemsFromSymbolDefinition();
        }

        private void label17_Click(object sender, EventArgs e)
        {

        }

        private void RegisterChartToolbarIcons()
        {
            var resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            ChartToolbarIcons.Register(closeAllChartsToolbarButton, closeAllChartsToolbarButton.Image!, closeAllChartsToolbarButton.Image!);
            ChartToolbarIcons.Register(saveAnalysisButton, saveAnalysisButton.Image!, (Image)resources.GetObject("saveAnalysisButton.ActiveImage")!, (Image)resources.GetObject("saveAnalysisButton.SuccessImage")!);
            ChartToolbarIcons.Register(gridButton, gridButton.Image!, (Image)resources.GetObject("gridButton.ActiveImage")!);
            ChartToolbarIcons.Register(crossButton, crossButton.Image!, (Image)resources.GetObject("crossButton.ActiveImage")!);
            ChartToolbarIcons.Register(indicatorPanelButton, indicatorPanelButton.Image!, (Image)resources.GetObject("indicatorPanelButton.ActiveImage")!);
            ChartToolbarIcons.Register(testModeButton, testModeButton.Image!, (Image)resources.GetObject("testModeButton.ActiveImage")!);
            ChartToolbarIcons.Register(testStepBackButton, testStepBackButton.Image!, (Image)resources.GetObject("testStepBackButton.ActiveImage")!);
            ChartToolbarIcons.Register(testStepForwardButton, testStepForwardButton.Image!, (Image)resources.GetObject("testStepForwardButton.ActiveImage")!);
            ChartToolbarIcons.Register(zoomInButton, zoomInButton.Image!, (Image)resources.GetObject("zoomInButton.ActiveImage")!);
            ChartToolbarIcons.Register(zoomOutButton, zoomOutButton.Image!, (Image)resources.GetObject("zoomOutButton.ActiveImage")!);
            ChartToolbarIcons.Register(resetChartButton, resetChartButton.Image!, (Image)resources.GetObject("resetChartButton.ActiveImage")!);
            ChartToolbarIcons.Register(hideChartButton, hideChartButton.Image!, (Image)resources.GetObject("hideChartButton.ActiveImage")!);
            ChartToolbarIcons.Register(hideToolsButton, hideToolsButton.Image!, (Image)resources.GetObject("hideToolsButton.ActiveImage")!);
            ChartToolbarIcons.Register(printChartButton, printChartButton.Image!, (Image)resources.GetObject("printChartButton.ActiveImage")!);
            ChartToolbarIcons.Register(snapshotChartButton, snapshotChartButton.Image!, (Image)resources.GetObject("snapshotChartButton.ActiveImage")!);
            ChartToolbarIcons.Register(fullScreenChartButton, fullScreenChartButton.Image!, (Image)resources.GetObject("fullScreenChartButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawTrendLineButton, drawTrendLineButton.Image!, (Image)resources.GetObject("drawTrendLineButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawTrendChannelButton, drawTrendChannelButton.Image!, (Image)resources.GetObject("drawTrendChannelButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawHorizontalDoubleButton, drawHorizontalDoubleButton.Image!, (Image)resources.GetObject("drawHorizontalDoubleButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawVerticalDoubleButton, drawVerticalDoubleButton.Image!, (Image)resources.GetObject("drawVerticalDoubleButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawHorizontalRayButton, drawHorizontalRayButton.Image!, (Image)resources.GetObject("drawHorizontalRayButton.ActiveImage")!);
            using (var trendLineArrowIcon = ChartToolbarIcons.CreateTrendLineArrowIcon(Color.FromArgb(70, 70, 70)))
            using (var activeTrendLineArrowIcon = ChartToolbarIcons.CreateTrendLineArrowIcon(Color.FromArgb(0, 120, 215)))
                ChartToolbarIcons.Register(drawTrendLineArrowButton, trendLineArrowIcon, activeTrendLineArrowIcon);
            ChartToolbarIcons.Register(drawFibonacciButton, drawFibonacciButton.Image!, (Image)resources.GetObject("drawFibonacciButton.ActiveImage")!);
            drawSdpButton.Image = null;
            drawSdpButton.Text = "SDP";
            ChartToolbarIcons.Register(drawTextButton, drawTextButton.Image!, (Image)resources.GetObject("drawTextButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawPitchforkButton, drawPitchforkButton.Image!, (Image)resources.GetObject("drawPitchforkButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawFibonacciExtensionButton, drawFibonacciExtensionButton.Image!, (Image)resources.GetObject("drawFibonacciExtensionButton.ActiveImage")!);
            ChartToolbarIcons.Register(drawMeasureButton, drawMeasureButton.Image!, (Image)resources.GetObject("drawMeasureButton.ActiveImage")!);

            // مقیاس آیکون‌های باقی‌مانده نوار ابزار نیز یکسان‌سازی می‌شود.
            ChartToolbarIcons.FitImages(chartToolbarPanel);
        }

        private void codalButton_Click(object? sender, EventArgs e)
        {
            var row = stocksDataGridView.CurrentRow;
            if (row == null || row.IsNewRow) return;
            var symbol = Convert.ToString(row.Cells[symbolColumn.Index].Value)?.Trim();
            if (string.IsNullOrWhiteSpace(symbol)) return;
            var url = "https://codal.ir/ReportList.aspx?search&Symbol=" + Uri.EscapeDataString(symbol);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }

        private void distanceFilterGroup3_Enter(object sender, EventArgs e)
        {

        }

        private void ichimokuPriceAboveCloud4_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void clearAllFiltersButton4_Click(object sender, EventArgs e)
        {

        }
    }
}