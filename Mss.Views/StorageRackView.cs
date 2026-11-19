using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DacQuest.DFX.Core.Configuration;
using DacQuest.DFX.Core.DataItems;
using DacQuest.DFX.Core.DataItems.Collections;
using DacQuest.DFX.Core.DataItems.Proxy;
using DacQuest.DFX.Core.MessageBox;
using DacQuest.DFX.SnapInViews;
using DevExpress.XtraReports.UI;
using Mss.Collections;
using Mss.Common;

namespace Mss.Views
{
    /// <summary>
    /// Side elevation of the two racks served by one crane. Horizontal 1 is at the left,
    /// Horizontal 23 at the right, Vertical 1 at the bottom. One crane is shown at a time;
    /// the crane is chosen from the navigator.
    ///
    /// Same functionality as StorageRackView2, with the classic look of the other Mss views:
    /// standard WinForms controls, GroupBoxes, square bin cells in named colors
    /// (see <see cref="RackBinPainter"/>).
    /// </summary>
    public partial class StorageRackView : XSnapInView
    {
        private const int OuterMargin = 8;
        private const int Gap = 8;
        private const int SidePanelWidth = 300;
        private const int GroupCaptionHeight = 20;   // top of a GroupBox's content, below its caption
        private const int GroupPadding = 8;
        private const int SummaryHeight = 18;
        private const int AisleHeight = 26;
        private const int TotalsHeight = 28;          // Crane Totals panel
        private const int MinimumBinWidth = 26;
        private const int MaximumBinWidth = 72;
        private const int MaximumBinHeight = 52;
        private const int DetailCaptionWidth = 76;
        private const int DetailRowHeight = 23;
        private const int DetailValueHeight = 21;
        private const int SwatchSize = 15;
        private const int ButtonHeight = 28;
        private const int LegendSectionHeight = 18;
        private const int LegendRowHeight = 20;
        private const int LegendSwatchWidth = 28;
        private const int LegendSwatchHeight = 16;

        private StorageRackViewParameterSetWrapper _parameters;
        private StorageProxy _storageProxy;
        private HoldCodesProxy _holdCodesProxy;
        private PitProxy _upperPitProxy;    // used only by the Inventory Summary report
        private PitProxy _lowerPitProxy;    // used only by the Inventory Summary report
        private readonly BinItem[] _bins = new BinItem[Constant.StorageSize];
        private readonly int[,,] _nodeIndexes = new int[
            Constant.CraneSides + 1,
            Constant.MaxHorizontal + 1,
            Constant.MaxVertical + 1];
        private CraneNumber _craneNumber = CraneNumber.Crane1;
        private int _selectedNodeIndex = -1;
        private bool _initializingControls;
        private readonly List<LegendSection> _legendSections = new List<LegendSection>();

        // Bin Details rows, created in _CreateDetailRows.
        private Label _lblBinSection;
        private Label _lblPalletSection;
        private DetailRow _rowBinStatus;
        private DetailRow _rowBinSize;
        private DetailRow _rowAttributes;
        private DetailRow _rowStoredOn;
        private DetailRow _rowAge;
        private DetailRow _rowPalletID;
        private DetailRow _rowSku;
        private DetailRow _rowJobID;
        private DetailRow _rowPalletStatus;
        private DetailRow _rowHoldCode;
        private DetailRow _rowBuiltOn;
        private DetailRow _rowComment;
        private int _minimumDetailsHeight;

        private readonly Font _sectionFont = new Font("Segoe UI", 9F, FontStyle.Bold);

        public StorageRackView()
        {
            InitializeComponent();
            // The Reports dropdown list takes the Windows menu font unless told otherwise.
            _ddReports.DropDown.Font = Font;
            _CreateDetailRows();
        }

        #region XSnapInView

        protected override void ProcessParameters(XConfigurationParameterSet parameters)
        {
            _parameters = parameters as StorageRackViewParameterSetWrapper;
        }

        protected override void OpenView()
        {
            XProxyCache.Acquire(Constant.StorageName, out _storageProxy);
            _storageProxy.DataItemChanged += _StorageProxy_DataItemChanged;
            _storageProxy.CollectionRefreshed += _StorageProxy_CollectionRefreshed;

            XProxyCache.Acquire(Constant.HoldCodesName, out _holdCodesProxy);
            _holdCodesProxy.DataItemChanged += _HoldCodesProxy_DataItemChanged;
            _holdCodesProxy.CollectionRefreshed += _HoldCodesProxy_CollectionRefreshed;

            XProxyCache.Acquire(Constant.UpperPitName, out _upperPitProxy);
            XProxyCache.Acquire(Constant.LowerPitName, out _lowerPitProxy);

            _InitializeControls();
            _LoadAllBins(_storageProxy.Items);
        }

        public override bool ViewClosing(bool force)
        {
            if (_storageProxy != null)
            {
                _storageProxy.DataItemChanged -= _StorageProxy_DataItemChanged;
                _storageProxy.CollectionRefreshed -= _StorageProxy_CollectionRefreshed;
                XProxyCache.Release(_storageProxy);
                _storageProxy = null;
            }
            if (_holdCodesProxy != null)
            {
                _holdCodesProxy.DataItemChanged -= _HoldCodesProxy_DataItemChanged;
                _holdCodesProxy.CollectionRefreshed -= _HoldCodesProxy_CollectionRefreshed;
                XProxyCache.Release(_holdCodesProxy);
                _holdCodesProxy = null;
            }
            if (_upperPitProxy != null)
            {
                XProxyCache.Release(_upperPitProxy);
                _upperPitProxy = null;
            }
            if (_lowerPitProxy != null)
            {
                XProxyCache.Release(_lowerPitProxy);
                _lowerPitProxy = null;
            }
            return true;
        }

        #endregion

        #region Setup

        private void _InitializeControls()
        {
            _initializingControls = true;

            _cmbCrane.Items.Clear();
            for (int crane = 1; crane <= Constant.MaxCranes; crane++)
            {
                _cmbCrane.Items.Add($"Crane {crane}");
            }

            // Side 1 is always above the aisle, Side 2 below it.
            _topGrid.Initialize(
                1,
                (horizontal, vertical) => _GetBin(1, horizontal, vertical),
                (horizontal, vertical) => _GetToolTipText(1, horizontal, vertical));
            _bottomGrid.Initialize(
                2,
                (horizontal, vertical) => _GetBin(2, horizontal, vertical),
                (horizontal, vertical) => _GetToolTipText(2, horizontal, vertical));
            _topGrid.ShowBinSize = _parameters.ShowBinSize;
            _bottomGrid.ShowBinSize = _parameters.ShowBinSize;
            _topGrid.BinClicked += _Grid_BinClicked;
            _bottomGrid.BinClicked += _Grid_BinClicked;
            _topGrid.BinDoubleClicked += _Grid_BinDoubleClicked;
            _bottomGrid.BinDoubleClicked += _Grid_BinDoubleClicked;
            _topGrid.NavigateKey += _Grid_NavigateKey;
            _bottomGrid.NavigateKey += _Grid_NavigateKey;
            if (_parameters.AllowBinAttributeEditing)
            {
                _topGrid.BinRightClicked += _Grid_BinRightClicked;
                _bottomGrid.BinRightClicked += _Grid_BinRightClicked;
            }

            _BuildLegend();
            _btnShowPalletIDs.Checked = _parameters.ShowPalletIDs;
            _BtnShowPalletIDs_CheckedChanged(this, EventArgs.Empty);   // apply even when already in that state

            _initializingControls = false;

            int initialCrane = Math.Max(1, Math.Min(Constant.MaxCranes, _parameters.InitialCrane));
            _ShowCrane((CraneNumber)initialCrane);
            _LayoutBody();
        }

        private void _BuildLegend()
        {
            _legendSections.Clear();

            LegendSection binStatuses = new LegendSection("Bin Status");
            binStatuses.Add(BinStatus.Empty, "Empty");
            binStatuses.Add(BinStatus.Pickable, "Pickable");
            binStatuses.Add(BinStatus.GetAllocated, "Get Allocated");
            binStatuses.Add(BinStatus.PutAllocated, "Put Allocated");
            binStatuses.Add(BinStatus.Offline, "Offline");
            binStatuses.Add(BinStatus.OfflineDuplicate, "Offline Duplicate");
            _legendSections.Add(binStatuses);

            LegendSection binAttributes = new LegendSection("Bin Attributes");
            binAttributes.Add(BinStatus.Empty, "Not Usable").NotUsable = true;
            binAttributes.Add(BinStatus.Pickable, "Disabled").Disabled = true;
            binAttributes.Add(BinStatus.Empty, "Pick Only").PickOnly = true;
            binAttributes.Add(BinStatus.Empty, "Audit").Audit = true;
            if (_parameters.ShowBinSize)
            {
                binAttributes.Add(BinStatus.Empty, "Small Bin").BinSize = BinSize.Small;
            }
            _legendSections.Add(binAttributes);

            LegendSection palletStatuses = new LegendSection("Pallet Status");
            palletStatuses.AddPallet(PalletStatus.OK, "OK (no bar)");
            palletStatuses.AddPallet(PalletStatus.Hold, "Hold");
            palletStatuses.AddPallet(PalletStatus.Reserved, "Reserved");
            palletStatuses.AddPallet(PalletStatus.Purge, "Purge");
            palletStatuses.AddPallet(PalletStatus.Unknown, "Unknown");
            _legendSections.Add(palletStatuses);

            _legendPanel.Invalidate();
        }

        /// <summary>
        /// Bin Details rows: a caption Label and a read-only value Label (like SystemSettingsView),
        /// with a color swatch for the two status rows. Laid out top to bottom in the Bin Details
        /// GroupBox; the Open in Storage View button sits at the bottom of the box.
        /// </summary>
        private void _CreateDetailRows()
        {
            int x = GroupPadding + 2;
            int y = _lblLocationDetail.Bottom + 8;
            int width = _detailsGroup.Width - (2 * x);

            _lblBinSection = _CreateSectionLabel("Bin", x, ref y, width);
            _rowBinStatus = new DetailRow(_detailsGroup, "Status", x, ref y, width, true, 1);
            _rowBinSize = new DetailRow(_detailsGroup, "Size", x, ref y, width, false, 1);
            _rowAttributes = new DetailRow(_detailsGroup, "Attributes", x, ref y, width, false, 1);
            _rowStoredOn = new DetailRow(_detailsGroup, "Stored On", x, ref y, width, false, 1);
            _rowAge = new DetailRow(_detailsGroup, "Age", x, ref y, width, false, 1);
            y += 6;
            _lblPalletSection = _CreateSectionLabel("Pallet", x, ref y, width);
            _rowPalletID = new DetailRow(_detailsGroup, "Pallet ID", x, ref y, width, false, 1);
            _rowSku = new DetailRow(_detailsGroup, "SKU", x, ref y, width, false, 1);
            _rowJobID = new DetailRow(_detailsGroup, "Job ID", x, ref y, width, false, 1);
            _rowPalletStatus = new DetailRow(_detailsGroup, "Status", x, ref y, width, true, 1);
            _rowHoldCode = new DetailRow(_detailsGroup, "Hold Code", x, ref y, width, false, 1);
            _rowBuiltOn = new DetailRow(_detailsGroup, "Built On", x, ref y, width, false, 1);
            _rowComment = new DetailRow(_detailsGroup, "Comment", x, ref y, width, false, 2);

            _minimumDetailsHeight = y + 8 + ButtonHeight + GroupPadding;
            _UpdateDetails();
        }

        private Label _CreateSectionLabel(string text, int x, ref int y, int width)
        {
            Label label = new Label
            {
                AutoSize = false,
                Font = _sectionFont,
                Text = text,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(x, y, width, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _detailsGroup.Controls.Add(label);
            y += 22;
            return label;
        }

        #endregion

        #region Data

        private void _LoadAllBins(IEnumerable<BinItem> bins)
        {
            Array.Clear(_bins, 0, _bins.Length);
            foreach (BinItem bin in bins)
            {
                if (bin.NodeIndex >= 0 && bin.NodeIndex < _bins.Length)
                {
                    _bins[bin.NodeIndex] = bin;
                }
            }
            _topGrid.Invalidate();
            _bottomGrid.Invalidate();
            _UpdateSummaries();
            _UpdateDetails();
        }

        private BinItem _GetBin(int side, int horizontal, int vertical)
            => _bins[_nodeIndexes[side, horizontal, vertical]];

        private RackSideGrid _GetGridForSide(int side)
            => side == 1 ? _topGrid : _bottomGrid;

        private void _StorageProxy_DataItemChanged(object sender, XDataItemChangedEventArgs e)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => _StorageProxy_DataItemChanged(sender, e)));
                return;
            }
            if (!(e.DataItem is BinItem bin)
                || bin.NodeIndex < 0
                || bin.NodeIndex >= _bins.Length)
            {
                return;
            }
            _bins[bin.NodeIndex] = bin;
            if (bin.CraneNumber != _craneNumber)
            {
                return;
            }
            _GetGridForSide(bin.BinSideNumber).InvalidateBin(bin.BinHorizontalNumber, bin.BinVerticalNumber);
            _UpdateSummaries();
            if (bin.NodeIndex == _selectedNodeIndex)
            {
                _UpdateDetails();
            }
        }

        private void _StorageProxy_CollectionRefreshed(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => _StorageProxy_CollectionRefreshed(sender, e)));
                return;
            }
            if (_storageProxy != null)
            {
                _LoadAllBins(_storageProxy.Items);
            }
        }

        // Hold code descriptions appear in the bin details and tool tips; tool tips are built on hover,
        // so only the details need updating.
        private void _HoldCodesProxy_DataItemChanged(object sender, XDataItemChangedEventArgs e)
            => _RefreshDetails();

        private void _HoldCodesProxy_CollectionRefreshed(object sender, EventArgs e)
            => _RefreshDetails();

        private void _RefreshDetails()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(_RefreshDetails));
                return;
            }
            _UpdateDetails();
        }

        private string _GetHoldCodeText(int holdCode)
        {
            if (holdCode == 0)
            {
                return "—";
            }
            if (_holdCodesProxy != null
                && _holdCodesProxy.TryGetItem(holdCode, out HoldCodeItem holdCodeItem))
            {
                return holdCodeItem.Description;
            }
            return $"{holdCode} (unknown)";
        }

        #endregion

        #region Crane and bin selection

        private void _ShowCrane(CraneNumber craneNumber)
        {
            _craneNumber = craneNumber;
            for (int side = 1; side <= Constant.CraneSides; side++)
            {
                for (int horizontal = 1; horizontal <= Constant.MaxHorizontal; horizontal++)
                {
                    for (int vertical = 1; vertical <= Constant.MaxVertical; vertical++)
                    {
                        _nodeIndexes[side, horizontal, vertical] = BinItem.LocationCoordinatesToNodeIndex(
                            (int)craneNumber,
                            side,
                            horizontal,
                            vertical);
                    }
                }
            }

            bool wasInitializing = _initializingControls;
            _initializingControls = true;
            _cmbCrane.SelectedIndex = (int)craneNumber - 1;
            _initializingControls = wasInitializing;

            _lblTotalsTitle.Text = $"Crane {(int)craneNumber} Totals";
            _topGroup.Text = $"Crane {(int)craneNumber} - Side 1";
            _bottomGroup.Text = $"Crane {(int)craneNumber} - Side 2";
            _lblAisle.Text = $"CRANE {(int)craneNumber} AISLE";

            _ClearSelectedBin();
            _topGrid.Invalidate();
            _bottomGrid.Invalidate();
            _UpdateSummaries();
        }

        private void _StepCrane(int step)
        {
            int crane = (int)_craneNumber + step;
            if (crane < 1)
            {
                crane = Constant.MaxCranes;
            }
            else if (crane > Constant.MaxCranes)
            {
                crane = 1;
            }
            _ShowCrane((CraneNumber)crane);
        }

        private void _SelectBin(int side, int horizontal, int vertical)
        {
            _selectedNodeIndex = _nodeIndexes[side, horizontal, vertical];
            RackSideGrid grid = _GetGridForSide(side);
            grid.SetSelectedBin(horizontal, vertical);
            _GetGridForSide(side == 1 ? 2 : 1).ClearSelectedBin();
            grid.Focus();   // so the arrow keys go to the grid holding the selection
            _UpdateDetails();
        }

        /// <summary>
        /// Moves the selection one bin in the direction of the arrow key, as the racks appear on
        /// screen: Side 1 above the aisle, Side 2 below it. Up/Down cross the aisle between
        /// Side 1 Vertical 1 and Side 2 Vertical 6; every other edge stops the selection.
        /// </summary>
        private void _MoveSelection(Keys key)
        {
            if (_selectedNodeIndex < 0)
            {
                return;
            }
            int side = BinItem.GetBinSideNumber(_selectedNodeIndex);
            int horizontal = BinItem.GetBinHorizontalNumber(_selectedNodeIndex);
            int vertical = BinItem.GetBinVerticalNumber(_selectedNodeIndex);

            switch (key)
            {
                case Keys.Left:
                    horizontal = Math.Max(1, horizontal - 1);
                    break;
                case Keys.Right:
                    horizontal = Math.Min(Constant.MaxHorizontal, horizontal + 1);
                    break;
                case Keys.Up:
                    if (vertical < Constant.MaxVertical)
                    {
                        vertical++;
                    }
                    else if (side == 2)
                    {
                        side = 1;
                        vertical = 1;
                    }
                    break;
                case Keys.Down:
                    if (vertical > 1)
                    {
                        vertical--;
                    }
                    else if (side == 1)
                    {
                        side = 2;
                        vertical = Constant.MaxVertical;
                    }
                    break;
            }

            if (_nodeIndexes[side, horizontal, vertical] != _selectedNodeIndex)
            {
                _SelectBin(side, horizontal, vertical);
            }
        }

        private void _Grid_NavigateKey(object sender, RackNavigateEventArgs e) => _MoveSelection(e.Key);

        private void _ClearSelectedBin()
        {
            _selectedNodeIndex = -1;
            _topGrid.ClearSelectedBin();
            _bottomGrid.ClearSelectedBin();
            _UpdateDetails();
        }

        private void _OpenInStorageView()
        {
            string viewName = _parameters.StorageViewName;
            if (_selectedNodeIndex < 0
                || string.IsNullOrWhiteSpace(viewName)
                || !CanSwitchToView(viewName))
            {
                return;
            }
            SetViewMessage(Constant.StorageViewInitialNodeIndexMessageName, _selectedNodeIndex);
            SwitchToView(viewName);
        }

        private void _Grid_BinClicked(object sender, RackBinEventArgs e)
            => _SelectBin(e.Side, e.Horizontal, e.Vertical);

        private void _Grid_BinDoubleClicked(object sender, RackBinEventArgs e)
        {
            _SelectBin(e.Side, e.Horizontal, e.Vertical);
            _OpenInStorageView();
        }

        private void _CmbCrane_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_initializingControls || _cmbCrane.SelectedIndex < 0)
            {
                return;
            }
            _ShowCrane((CraneNumber)(_cmbCrane.SelectedIndex + 1));
        }

        private void _BtnPreviousCrane_Click(object sender, EventArgs e) => _StepCrane(-1);

        private void _BtnNextCrane_Click(object sender, EventArgs e) => _StepCrane(1);

        /// <summary>
        /// Pallet IDs checked: each bin with a pallet shows its Pallet ID. Unchecked: no text.
        /// </summary>
        private void _BtnShowPalletIDs_CheckedChanged(object sender, EventArgs e)
        {
            StorageRackCellText cellText = _btnShowPalletIDs.Checked
                ? StorageRackCellText.PalletID
                : StorageRackCellText.None;
            _topGrid.CellText = cellText;
            _bottomGrid.CellText = cellText;
        }

        private void _BtnOpenInStorageView_Click(object sender, EventArgs e) => _OpenInStorageView();

        #endregion

        #region Bin attribute editing (right-click menu; AllowBinAttributeEditing parameter)

        private enum BinAttribute
        {
            PickOnly,
            Audit,
            Disabled
        }

        /// <summary>
        /// Selects the bin, then shows Pick Only / Audit / Disabled with the bin's current settings
        /// checked. Choosing an item sets the attribute if it is clear, or clears it if it is set.
        /// No menu for Not Usable bins or bins with status Invalid.
        /// </summary>
        private void _Grid_BinRightClicked(object sender, RackBinEventArgs e)
        {
            _SelectBin(e.Side, e.Horizontal, e.Vertical);
            if (!_PrepareBinMenu())
            {
                return;
            }
            _binMenu.Show(Cursor.Position);
        }

        /// <summary>
        /// Sets the menu's checks for the selected bin. Returns false (no menu) when there is no bin
        /// data or the bin can't be edited.
        /// </summary>
        private bool _PrepareBinMenu()
        {
            BinItem bin = _selectedNodeIndex >= 0 ? _bins[_selectedNodeIndex] : null;
            if (!_CanEditAttributes(bin))
            {
                return false;
            }
            _mnuPickOnly.Checked = bin.PickOnly;
            _mnuAudit.Checked = bin.Audit;
            _mnuDisabled.Checked = bin.Disabled;
            return true;
        }

        private static bool _CanEditAttributes(BinItem bin)
            => bin != null
                && !bin.NotUsable
                && bin.BinStatus != BinStatus.Invalid;

        private void _MnuPickOnly_Click(object sender, EventArgs e) => _ToggleAttribute(BinAttribute.PickOnly);

        private void _MnuAudit_Click(object sender, EventArgs e) => _ToggleAttribute(BinAttribute.Audit);

        private void _MnuDisabled_Click(object sender, EventArgs e) => _ToggleAttribute(BinAttribute.Disabled);

        /// <summary>
        /// Saves the change the same way StorageView does: clone the proxy's current bin, change the
        /// clone, and SafeSetAt (which refuses the write if the bin changed in the meantime). The
        /// proxy's DataItemChanged event then repaints the bin and the details.
        /// </summary>
        private void _ToggleAttribute(BinAttribute attribute)
        {
            if (_selectedNodeIndex < 0 || _storageProxy == null)
            {
                return;
            }
            int nodeIndex = _selectedNodeIndex;
            BinItem originalBinItem = _storageProxy.GetAt(nodeIndex);
            if (!_CanEditAttributes(originalBinItem))
            {
                return;
            }
            BinItem newBinItem = XDataItem.Clone(originalBinItem);
            switch (attribute)
            {
                case BinAttribute.PickOnly:
                    newBinItem.PickOnly = !originalBinItem.PickOnly;
                    break;
                case BinAttribute.Audit:
                    newBinItem.Audit = !originalBinItem.Audit;
                    break;
                case BinAttribute.Disabled:
                    newBinItem.Disabled = !originalBinItem.Disabled;
                    break;
            }
            if (!_storageProxy.SafeSetAt(nodeIndex, originalBinItem, ref newBinItem))
            {
                XMessageBox.Show(
                    this,
                    "Stale data. Changes NOT saved. Fresh data is now displayed.",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                _storageProxy.Refresh();
            }
        }

        #endregion

        #region Refresh

        private void _NavigatorBtnRefreshItem_Click(object sender, EventArgs e)
        {
            _holdCodesProxy?.Refresh();
            _storageProxy?.Refresh();
        }

        #endregion

        #region Reports

        private void _MnuInventorySummary_Click(object sender, EventArgs e)
        {
            InventorySummaryReport report = new InventorySummaryReport(
                _storageProxy,
                _upperPitProxy,
                _lowerPitProxy);
            ReportPrintTool printTool = new ReportPrintTool(report);
            printTool.ShowPreview();
        }

        private void _MnuFullInventory_Click(object sender, EventArgs e)
        {
            FullInventoryReport report = new FullInventoryReport(_storageProxy.Items);
            ReportPrintTool printTool = new ReportPrintTool(report);
            printTool.ShowPreview();
        }

        #endregion

        #region Tool tips

        private string _GetToolTipText(int side, int horizontal, int vertical)
        {
            int nodeIndex = _nodeIndexes[side, horizontal, vertical];
            BinItem bin = _bins[nodeIndex];
            string location = $"{BinItem.NodeIndexToLocationText(nodeIndex)}   (H{horizontal:00} V{vertical})";
            if (bin == null)
            {
                return location;
            }
            List<string> lines = new List<string>
            {
                location,
                bin.NotUsable
                    ? "Not Usable"
                    : StorageRackPalette.GetBinStatusText(bin.BinStatus)
            };
            string attributes = _GetAttributesText(bin, false);
            if (attributes.Length > 0)
            {
                lines.Add(attributes);
            }
            if (BinTilePainter.HasPallet(bin))
            {
                PalletItem pallet = bin.Pallet;
                lines.Add($"Pallet {pallet.PalletID}   SKU {pallet.Sku}");
                string age = BinTilePainter.GetAgeText(bin.StoredOn);
                string status = StorageRackPalette.GetPalletStatusText(pallet.Status);
                if (pallet.Status == PalletStatus.Hold)
                {
                    status += $" - {_GetHoldCodeText(pallet.HoldCode)}";
                }
                lines.Add(age.Length > 0
                    ? $"{status}   Stored {age} ago"
                    : status);
            }
            return string.Join(Environment.NewLine, lines);
        }

        private static string _GetAttributesText(BinItem bin, bool includeSize)
        {
            List<string> attributes = new List<string>();
            if (bin.NotUsable)
            {
                attributes.Add("Not Usable");
            }
            if (bin.Disabled)
            {
                attributes.Add("Disabled");
            }
            if (bin.PickOnly)
            {
                attributes.Add("Pick Only");
            }
            if (bin.Audit)
            {
                attributes.Add("Audit");
            }
            if (includeSize && bin.BinSize == BinSize.Small)
            {
                attributes.Add("Small Bin");
            }
            return string.Join(", ", attributes);
        }

        #endregion

        #region Summaries

        /// <summary>
        /// One line per rack side, above its grid, and one for the whole crane in the Totals box:
        /// pallet and bin status counts, then attribute counts.
        /// </summary>
        private void _UpdateSummaries()
        {
            BinCounts side1 = _CountSide(1);
            BinCounts side2 = _CountSide(2);
            _lblTopSummary.Text = side1.ToText();
            _lblBottomSummary.Text = side2.ToText();
            _lblCraneTotals.Text = BinCounts.Sum(side1, side2).ToText();
        }

        private BinCounts _CountSide(int side)
        {
            BinCounts counts = new BinCounts();
            for (int horizontal = 1; horizontal <= Constant.MaxHorizontal; horizontal++)
            {
                for (int vertical = 1; vertical <= Constant.MaxVertical; vertical++)
                {
                    counts.Add(_GetBin(side, horizontal, vertical));
                }
            }
            return counts;
        }

        /// <summary>
        /// Counts shown in the summary lines. Not Usable bins are counted only as Not Usable.
        /// </summary>
        private sealed class BinCounts
        {
            public int Pallets;
            public int Empty;
            public int Allocated;
            public int OnHold;
            public int Offline;
            public int PickOnly;
            public int Audit;
            public int Disabled;
            public int NotUsable;

            public void Add(BinItem bin)
            {
                if (bin == null)
                {
                    return;
                }
                if (bin.NotUsable)
                {
                    NotUsable++;
                    return;
                }
                if (BinTilePainter.HasPallet(bin))
                {
                    Pallets++;
                    if (bin.Pallet.Status == PalletStatus.Hold)
                    {
                        OnHold++;
                    }
                }
                switch (bin.BinStatus)
                {
                    case BinStatus.Empty:
                        Empty++;
                        break;
                    case BinStatus.GetAllocated:
                    case BinStatus.PutAllocated:
                        Allocated++;
                        break;
                    case BinStatus.Offline:
                    case BinStatus.OfflineDuplicate:
                        Offline++;
                        break;
                }
                if (bin.PickOnly)
                {
                    PickOnly++;
                }
                if (bin.Audit)
                {
                    Audit++;
                }
                if (bin.Disabled)
                {
                    Disabled++;
                }
            }

            public static BinCounts Sum(BinCounts a, BinCounts b)
                => new BinCounts
                {
                    Pallets = a.Pallets + b.Pallets,
                    Empty = a.Empty + b.Empty,
                    Allocated = a.Allocated + b.Allocated,
                    OnHold = a.OnHold + b.OnHold,
                    Offline = a.Offline + b.Offline,
                    PickOnly = a.PickOnly + b.PickOnly,
                    Audit = a.Audit + b.Audit,
                    Disabled = a.Disabled + b.Disabled,
                    NotUsable = a.NotUsable + b.NotUsable
                };

            public string ToText()
                => $"Pallets: {Pallets}     Empty: {Empty}     Allocated: {Allocated}     On Hold: {OnHold}     Offline: {Offline}"
                    + $"          Pick Only: {PickOnly}     Audit: {Audit}     Disabled: {Disabled}     Not Usable: {NotUsable}";
        }

        #endregion

        #region Layout

        private void _Body_Resize(object sender, EventArgs e) => _LayoutBody();

        /// <summary>
        /// Rack GroupBoxes on the left (Side 1, aisle, Side 2), Bin Details and Legend on the right.
        /// The top of Bin Details lines up with the top of Side 1 and the bottom of the Legend with
        /// the bottom of Side 2. Below the smallest height where that works, the view scrolls.
        /// </summary>
        private void _LayoutBody()
        {
            if (_topGrid.ColumnsCount == 0)
            {
                return;
            }
            int minimumHeight = _GetMinimumLayoutHeight();
            if (_body.AutoScrollMinSize.Height != minimumHeight)
            {
                _body.AutoScrollMinSize = new Size(0, minimumHeight);   // vertical scrolling only
            }

            Size client = _body.ClientSize;
            int height = Math.Max(client.Height, minimumHeight);
            Point scroll = _body.AutoScrollPosition;

            int rackAreaWidth = client.Width - (2 * OuterMargin) - Gap - SidePanelWidth;
            int gridChromeWidth = RackSideGrid.HeaderColumnWidth + RackSideGrid.BorderSize;
            int binWidth = _Clamp(
                (rackAreaWidth - (2 * GroupPadding) - gridChromeWidth) / Constant.MaxHorizontal,
                MinimumBinWidth,
                MaximumBinWidth);
            int binHeight = Math.Min(
                (height - _GetRackFixedHeight()) / (2 * Constant.MaxVertical),
                MaximumBinHeight);
            binHeight = Math.Min(binHeight, binWidth);
            binHeight = Math.Max(binHeight, _GetMinimumBinHeight());

            Size gridSize = _topGrid.ApplyBinSize(binWidth, binHeight);
            _bottomGrid.ApplyBinSize(binWidth, binHeight);

            int groupWidth = gridSize.Width + (2 * GroupPadding);
            int groupHeight = GroupCaptionHeight + SummaryHeight + 4 + gridSize.Height + GroupPadding;
            int left = OuterMargin + Math.Max(0, (rackAreaWidth - groupWidth) / 2) + scroll.X;
            int totalsTop = OuterMargin + scroll.Y;
            int top = totalsTop + TotalsHeight + Gap;

            _topGroup.Bounds = new Rectangle(left, top, groupWidth, groupHeight);
            _lblAisle.Bounds = new Rectangle(left, _topGroup.Bottom + Gap, groupWidth, AisleHeight);
            _bottomGroup.Bounds = new Rectangle(left, _lblAisle.Bottom + Gap, groupWidth, groupHeight);
            _PlaceRackContents(_topGroup, _lblTopSummary, _topGrid, gridSize);
            _PlaceRackContents(_bottomGroup, _lblBottomSummary, _bottomGrid, gridSize);

            int sideLeft = client.Width - OuterMargin - SidePanelWidth + scroll.X;
            int legendHeight = _GetLegendHeight();
            int detailsHeight = Math.Max(
                _minimumDetailsHeight,
                _bottomGroup.Bottom - top - Gap - legendHeight);
            _detailsGroup.Bounds = new Rectangle(sideLeft, top, SidePanelWidth, detailsHeight);
            _legendGroup.Bounds = new Rectangle(sideLeft, _detailsGroup.Bottom + Gap, SidePanelWidth, legendHeight);
            _legendPanel.Bounds = new Rectangle(
                GroupPadding,
                GroupCaptionHeight,
                SidePanelWidth - (2 * GroupPadding),
                legendHeight - GroupCaptionHeight - GroupPadding);
            // Crane totals across the top, from the left edge of Side 1 to the right edge of the side panel.
            _totalsPanel.Bounds = new Rectangle(left, totalsTop, _detailsGroup.Right - left, TotalsHeight);
            _lblCraneTotals.Bounds = new Rectangle(
                _lblTotalsTitle.Right,
                0,
                _totalsPanel.ClientSize.Width - _lblTotalsTitle.Right - GroupPadding,
                _totalsPanel.ClientSize.Height);

            _btnOpenInStorageView.Bounds = new Rectangle(
                GroupPadding + 2,
                detailsHeight - GroupPadding - ButtonHeight,
                SidePanelWidth - (2 * (GroupPadding + 2)),
                ButtonHeight);
        }

        private static void _PlaceRackContents(GroupBox group, Label summary, RackSideGrid grid, Size gridSize)
        {
            summary.Bounds = new Rectangle(GroupPadding, GroupCaptionHeight, gridSize.Width, SummaryHeight);
            grid.Bounds = new Rectangle(GroupPadding, GroupCaptionHeight + SummaryHeight + 4, gridSize.Width, gridSize.Height);
        }

        /// <summary>
        /// Height of everything in the rack column except the bins: margins, the Crane Totals box,
        /// both GroupBoxes' captions, summaries, header rows and borders, and the aisle.
        /// </summary>
        private static int _GetRackFixedHeight()
            => (2 * OuterMargin)
                + TotalsHeight
                + Gap
                + (2 * (GroupCaptionHeight + SummaryHeight + 4 + RackSideGrid.HeaderRowHeight + RackSideGrid.BorderSize + GroupPadding))
                + AisleHeight
                + (2 * Gap);

        /// <summary>
        /// Smallest bin height at which the bottom of Side 2 still reaches the bottom of the Legend
        /// (with Bin Details at its minimum height).
        /// </summary>
        private int _GetMinimumBinHeight()
        {
            int sideHeight = _minimumDetailsHeight + Gap + _GetLegendHeight();
            int binsHeight = sideHeight + (2 * OuterMargin) + TotalsHeight + Gap - _GetRackFixedHeight();
            int rows = 2 * Constant.MaxVertical;
            return Math.Max(1, (binsHeight + rows - 1) / rows);
        }

        /// <summary>
        /// Below this height the view stops shrinking and scrolls instead.
        /// </summary>
        private int _GetMinimumLayoutHeight()
            => _GetRackFixedHeight() + (2 * Constant.MaxVertical * _GetMinimumBinHeight());

        private int _GetLegendHeight()
        {
            int height = GroupCaptionHeight + GroupPadding + 2;
            foreach (LegendSection section in _legendSections)
            {
                height += LegendSectionHeight + (((section.Items.Count + 1) / 2) * LegendRowHeight) + 4;
            }
            return height;
        }

        #endregion

        #region Bin details

        private void _UpdateDetails()
        {
            if (_rowBinStatus == null)
            {
                return;   // detail rows not created yet
            }
            bool selected = _selectedNodeIndex >= 0;
            BinItem bin = selected ? _bins[_selectedNodeIndex] : null;

            _lblNoSelection.Visible = !selected || bin == null;
            _lblNoSelection.Text = selected
                ? "No data for this bin."
                : "Click a bin to see its details." + Environment.NewLine
                    + "Hover over a bin for a quick summary.";
            _lblLocation.Visible = selected;
            _lblLocationDetail.Visible = selected;
            _btnOpenInStorageView.Visible = selected
                && !string.IsNullOrWhiteSpace(_parameters?.StorageViewName);

            bool showBin = bin != null;
            bool showPallet = showBin && BinTilePainter.HasPallet(bin);
            _lblBinSection.Visible = showBin;
            _lblPalletSection.Visible = showBin;
            foreach (DetailRow row in new[] { _rowBinStatus, _rowBinSize, _rowAttributes, _rowStoredOn, _rowAge, _rowPalletID })
            {
                row.Visible = showBin;
            }
            foreach (DetailRow row in new[] { _rowSku, _rowJobID, _rowPalletStatus, _rowHoldCode, _rowBuiltOn, _rowComment })
            {
                row.Visible = showPallet;
            }

            if (!selected)
            {
                _lblNoSelection.Top = _lblLocation.Top;
                return;
            }
            int nodeIndex = _selectedNodeIndex;
            _lblNoSelection.Top = _lblLocationDetail.Bottom + 8;
            _lblLocation.Text = BinItem.NodeIndexToLocationText(nodeIndex);
            _lblLocationDetail.Text =
                $"Crane {(int)BinItem.GetCraneNumber(nodeIndex)} - Side {BinItem.GetBinSideNumber(nodeIndex)} - "
                + $"H{BinItem.GetBinHorizontalNumber(nodeIndex):00} - V{BinItem.GetBinVerticalNumber(nodeIndex)} - "
                + $"Bin {nodeIndex + 1}";
            if (!showBin)
            {
                return;
            }

            _rowBinStatus.SetValue(StorageRackPalette.GetBinStatusText(bin.BinStatus), RackBinPainter.GetBinStatusColor(bin.BinStatus));
            _rowBinSize.SetValue(bin.BinSize == BinSize.None ? "—" : bin.BinSize.ToString());
            string attributes = _GetAttributesText(bin, false);
            _rowAttributes.SetValue(attributes.Length > 0 ? attributes : "—");
            bool stored = bin.StoredOn > Constant.BeginningOfTime;
            _rowStoredOn.SetValue(stored ? bin.StoredOn.ToString(Constant.DisplayDateTimeFormat12) : "—");
            _rowAge.SetValue(stored ? _GetLongAgeText(bin.StoredOn) : "—");

            if (!showPallet)
            {
                _rowPalletID.SetValue("No pallet");
                return;
            }
            PalletItem pallet = bin.Pallet;
            _rowPalletID.SetValue(pallet.PalletID);
            _rowSku.SetValue(pallet.Sku);
            _rowJobID.SetValue(string.IsNullOrWhiteSpace(pallet.JobID) ? "—" : pallet.JobID);
            _rowPalletStatus.SetValue(
                StorageRackPalette.GetPalletStatusText(pallet.Status),
                RackBinPainter.TryGetPalletStatusColor(pallet.Status, out Color barColor) ? barColor : (Color?)null);
            _rowHoldCode.SetValue(_GetHoldCodeText(pallet.HoldCode));
            _rowBuiltOn.SetValue(pallet.BuiltOn > Constant.BeginningOfTime ? pallet.BuiltOn.ToString(Constant.DisplayDateTimeFormat12) : "—");
            _rowComment.SetValue(string.IsNullOrWhiteSpace(pallet.Comment) ? "—" : pallet.Comment);
        }

        private static string _GetLongAgeText(DateTime storedOn)
        {
            TimeSpan age = DateTime.Now - storedOn;
            return age.TotalHours < 1
                ? "<1 Hour"
                : age.TotalHours <= 24.0
                    ? $"{age.TotalHours:0.0} Hours"
                    : $"{age.TotalDays:0.0} Days";
        }

        #endregion

        #region Legend

        private void _LegendPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            int width = _legendPanel.ClientSize.Width;
            int columnWidth = width / 2;
            int y = 0;
            foreach (LegendSection section in _legendSections)
            {
                TextRenderer.DrawText(
                    graphics,
                    section.Title,
                    _sectionFont,
                    new Rectangle(0, y, width, LegendSectionHeight),
                    SystemColors.ControlText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                y += LegendSectionHeight;
                for (int index = 0; index < section.Items.Count; index++)
                {
                    LegendItem item = section.Items[index];
                    int itemX = (index % 2) * columnWidth;
                    int itemY = y + ((index / 2) * LegendRowHeight);
                    RackBinPainter.Paint(
                        graphics,
                        new Rectangle(itemX, itemY + ((LegendRowHeight - LegendSwatchHeight) / 2), LegendSwatchWidth, LegendSwatchHeight),
                        item.Sample,
                        StorageRackCellText.None,
                        null,
                        true,
                        false,
                        false,
                        false);
                    TextRenderer.DrawText(
                        graphics,
                        item.Caption,
                        Font,
                        new Rectangle(itemX + LegendSwatchWidth + 6, itemY, columnWidth - LegendSwatchWidth - 8, LegendRowHeight),
                        SystemColors.ControlText,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                }
                y += (((section.Items.Count + 1) / 2) * LegendRowHeight) + 4;
            }
        }

        #endregion

        private static int _Clamp(int value, int minimum, int maximum)
            => Math.Max(minimum, Math.Min(maximum, value));

        /// <summary>
        /// One Bin Details row: caption Label, optional color swatch, read-only value Label.
        /// </summary>
        private sealed class DetailRow
        {
            private readonly Label _caption;
            private readonly Label _swatch;
            private readonly Label _value;

            public DetailRow(Control parent, string caption, int x, ref int y, int width, bool hasSwatch, int lines)
            {
                int valueHeight = DetailValueHeight + ((lines - 1) * 17);
                _caption = new Label
                {
                    AutoSize = false,
                    Text = caption,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Bounds = new Rectangle(x, y, DetailCaptionWidth, DetailValueHeight)
                };
                int valueX = x + DetailCaptionWidth;
                if (hasSwatch)
                {
                    _swatch = new Label
                    {
                        AutoSize = false,
                        BorderStyle = BorderStyle.FixedSingle,
                        Bounds = new Rectangle(valueX, y + ((DetailValueHeight - SwatchSize) / 2), SwatchSize, SwatchSize)
                    };
                    parent.Controls.Add(_swatch);
                    valueX += SwatchSize + 5;
                }
                _value = new Label
                {
                    AutoSize = false,
                    AutoEllipsis = true,
                    BackColor = SystemColors.Window,
                    BorderStyle = BorderStyle.FixedSingle,
                    TextAlign = lines > 1 ? ContentAlignment.TopLeft : ContentAlignment.MiddleLeft,
                    Bounds = new Rectangle(valueX, y, x + width - valueX, valueHeight),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                parent.Controls.Add(_caption);
                parent.Controls.Add(_value);
                y += DetailRowHeight + (valueHeight - DetailValueHeight);
            }

            // Tracked here: Control.Visible reads false until the view itself is shown.
            private bool _shown = true;
            private bool _hasSwatchColor;

            public bool Visible
            {
                set
                {
                    _shown = value;
                    _caption.Visible = value;
                    _value.Visible = value;
                    if (_swatch != null)
                    {
                        _swatch.Visible = value && _hasSwatchColor;
                    }
                }
            }

            public void SetValue(string text, Color? swatchColor = null)
            {
                _value.Text = text;
                if (_swatch != null)
                {
                    _hasSwatchColor = swatchColor.HasValue;
                    _swatch.Visible = _shown && _hasSwatchColor;
                    _swatch.BackColor = swatchColor ?? SystemColors.Control;
                    // Without a color (e.g. pallet status OK) the value takes the swatch's place.
                    int right = _value.Right;
                    _value.Left = _hasSwatchColor ? _swatch.Right + 5 : _swatch.Left;
                    _value.Width = right - _value.Left;
                }
            }
        }

        private sealed class LegendItem
        {
            public LegendItem(string caption, BinItem sample)
            {
                Caption = caption;
                Sample = sample;
            }

            public string Caption { get; }
            public BinItem Sample { get; }
        }

        private sealed class LegendSection
        {
            public LegendSection(string title)
            {
                Title = title;
            }

            public string Title { get; }
            public List<LegendItem> Items { get; } = new List<LegendItem>();

            public BinItem Add(BinStatus binStatus, string caption)
            {
                BinItem sample = new BinItem
                {
                    BinStatus = binStatus
                };
                Items.Add(new LegendItem(caption, sample));
                return sample;
            }

            public void AddPallet(PalletStatus palletStatus, string caption)
            {
                BinItem sample = Add(BinStatus.Pickable, caption);
                sample.Pallet = new PalletItem
                {
                    PalletID = "LEGEND",
                    Status = palletStatus
                };
            }
        }
    }
}
