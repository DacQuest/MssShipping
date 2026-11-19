using DacQuest.DFX.Core;
using DacQuest.DFX.Core.DataItems;
using DacQuest.DFX.Core.DataItems.Collections;
using DacQuest.DFX.Core.DataItems.Proxy;
using DacQuest.DFX.Core.Messaging;
using DacQuest.DFX.DataItemEditors;
using DevAge.Drawing;
using Mss.Collections;
using Mss.Common;
using SourceGrid;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mss.Views
{
    /// <summary>
    /// One level (Upper or Lower) of one slug: 9 rows x 3 lanes.
    ///
    /// Same behavior as <see cref="SlugGrid"/> (proxy handling, cell text, shortage marking,
    /// right-click menu and its actions); only the drawing differs: cells are rounded tiles in the
    /// StorageRackView style, colored with the existing LoadItem.GetLoadStatusColors scheme.
    /// A shortage (SlugGrid's 3 px red border) is a red ring around the tile.
    /// </summary>
    public partial class SlugGrid2 : Grid
    {
        public const int MinimumRowHeight = 36;
        public const int HeaderRowHeight = 26;
        public const int HeaderColumnWidth = 64;
        private const int TileInsetX = 3;
        private const int TileInsetY = 2;
        private const int TextInsetX = 6;            // text margin inside a tile; clears the 3 px shortage ring
        private const float MaximumLineFontSize = 12F;   // SlugGrid's font size
        private const float SmallestLineFontSize = 7F;
        private const float LineFontSizeStep = 0.25F;

        // Widest possible top line of _FormatCellText: pallet ID, CSN, crane ("C1".."C4" / "C-")
        // and pick-mode code, two spaces apart. Consolas is monospaced, so any characters will do.
        private static readonly string _widestTopLine = new string('0',
            Constant.PalletIDLength + 2
            + BroadcastItem.MakeCsn(0, Constant.VehicleRow1CsnSuffix).Length + 2
            + 2 + 2
            + 1);

        private static int _minimumLaneWidth = 0;

        /// <summary>
        /// Narrowest lane that still shows the whole top line at the font used for
        /// MinimumRowHeight. The view stops shrinking the lanes here and scrolls instead.
        /// </summary>
        public static int MinimumLaneWidth
        {
            get
            {
                if (_minimumLaneWidth == 0)
                {
                    _minimumLaneWidth = _GetLaneWidthForFontSize(_GetLineFontSize(MinimumRowHeight, int.MaxValue));
                }
                return _minimumLaneWidth;
            }
        }

        private Levels _level = Levels.None;
        private SlugProxy _slugProxy = null;
        private readonly int _rowCount = Constant.LoadSize / 6;

        private SlugLetter _slugLetter;
        private bool _allowReprintLabel = false;
        private bool _allowEditItem = false;
        private bool _allowRollback = false;
        private bool _showShortages = false;
        private bool _allowInsertEmpty = false;
        private int _clickedLoadIndex = -1;
        private bool _flashInverted = false;
        private int _flashDelayedPalletTimeoutSeconds = 0;

        // What each lane cell shows, set by RefreshItem. [grid row, lane], both 1-based.
        private readonly LoadItem[,] _cellItems;
        private readonly bool[,] _cellFlash;
        private string _title = string.Empty;
        private Position _hotCell = Position.Empty;

        private readonly SlugCellView _cellView;
        private readonly HotTrackController _hotTrackController;
        private Font _lineFont = new Font("Consolas", 12F);   // resized in ApplyCellSize so both lines fit
        private readonly Font _headerFont = new Font("Segoe UI Semibold", 9F);

        public SlugGrid2()
        {
            InitializeComponent();
            _cellItems = new LoadItem[_rowCount + 1, 4];
            _cellFlash = new bool[_rowCount + 1, 4];
            _cellView = new SlugCellView(this);
            _hotTrackController = new HotTrackController(this);
        }

        public void Initialize(
            SlugLetter slugLetter,
            Levels level,
            bool allowLabelReprint,
            bool allowItemEdit,
            bool allowRollback,
            bool allowInsertEmpty,
            bool showShortages,
            int flashDelayedPalletTimeoutSeconds)
        {
            _slugLetter = slugLetter;
            _level = level;
            _allowReprintLabel = allowLabelReprint;
            _allowRollback = allowRollback;
            _allowEditItem = allowItemEdit;
            _allowInsertEmpty = allowInsertEmpty;
            _showShortages = showShortages;
            _flashDelayedPalletTimeoutSeconds = flashDelayedPalletTimeoutSeconds;

            XProxyCache.Acquire(_slugLetter.SlugName(), out _slugProxy);
            _slugProxy.DataItemChanged += _SlugProxy_DataItemChanged;
            _slugProxy.CollectionRefreshed += _SlugProxy_CollectionRefreshed;

            _SetUpGrid();

            RefreshItems(_slugProxy.Items);

            _flashTimer.Enabled = _flashDelayedPalletTimeoutSeconds > 0;
        }

        private void _SetUpGrid()
        {
            BorderStyle = System.Windows.Forms.BorderStyle.None;
            BackColor = StorageRackPalette.Card;
            _title = $"{_level.ToText()} {_slugLetter.ToText()}";

            ColumnsCount = 4;
            RowsCount = _rowCount + 1;
            FixedColumns = 1;
            FixedRows = 1;
            for (int column = 0; column < ColumnsCount; column++)
            {
                Columns[column].AutoSizeMode = SourceGrid.AutoSizeMode.None;
            }
            for (int row = 0; row < RowsCount; row++)
            {
                Rows[row].AutoSizeMode = SourceGrid.AutoSizeMode.None;
            }

            // One custom-drawn view serves every cell (headers and lanes); see SlugCellView.
            for (int row = 0; row < RowsCount; row++)
            {
                for (int column = 0; column < ColumnsCount; column++)
                {
                    SourceGrid.Cells.Cell cell = new SourceGrid.Cells.Cell
                    {
                        View = _cellView
                    };
                    cell.AddController(SourceGrid.Cells.Controllers.Unselectable.Default);
                    if (row > 0 && column > 0)
                    {
                        cell.AddController(_hotTrackController);
                    }
                    this[row, column] = cell;
                }
            }
        }

        /// <summary>
        /// Sizes the cells and returns the size the grid needs to show all of them without scrolling.
        /// </summary>
        public Size ApplyCellSize(int laneWidth, int rowHeight)
        {
            Columns[0].Width = HeaderColumnWidth;
            Rows[0].Height = HeaderRowHeight;
            for (int column = 1; column < ColumnsCount; column++)
            {
                Columns[column].Width = laneWidth;
            }
            for (int row = 1; row < RowsCount; row++)
            {
                Rows[row].Height = rowHeight;
            }
            _FitLineFont(rowHeight, laneWidth);
            return new Size(
                HeaderColumnWidth + (laneWidth * 3),
                HeaderRowHeight + (rowHeight * _rowCount));
        }

        /// <summary>
        /// Uses the largest Consolas size (SlugGrid's 12 pt at most) at which both text lines fit
        /// inside a tile, both in height and in width.
        /// </summary>
        private void _FitLineFont(int rowHeight, int laneWidth)
        {
            float size = _GetLineFontSize(rowHeight, laneWidth);
            if (Math.Abs(_lineFont.Size - size) > 0.01F)
            {
                Font previous = _lineFont;
                _lineFont = new Font("Consolas", size);
                previous.Dispose();
                Invalidate();
            }
        }

        /// <summary>
        /// Largest Consolas size, in LineFontSizeStep steps, at which the two lines fit the row
        /// height (tile inset and the divider row's 2 px line allowed for) and the top line fits
        /// the lane width.
        /// </summary>
        private static float _GetLineFontSize(int rowHeight, int laneWidth)
        {
            int availableHeight = rowHeight - (2 * TileInsetY) - 2 - 2;
            float size = MaximumLineFontSize;
            while (size > SmallestLineFontSize)
            {
                using (Font candidate = new Font("Consolas", size))
                {
                    if ((2 * candidate.Height) <= availableHeight
                        && _GetLaneWidthForFont(candidate) <= laneWidth)
                    {
                        break;
                    }
                }
                size -= LineFontSizeStep;
            }
            return size;
        }

        private static int _GetLaneWidthForFontSize(float size)
        {
            using (Font font = new Font("Consolas", size))
            {
                return _GetLaneWidthForFont(font);
            }
        }

        /// <summary>
        /// Lane width needed for the widest top line in this font, plus the tile and text insets
        /// and 2 px to spare.
        /// </summary>
        private static int _GetLaneWidthForFont(Font font)
            => StorageRackPalette.MeasureTextWidth(
                    _widestTopLine,
                    font,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine)
                + (2 * TileInsetX)
                + (2 * TextInsetX)
                + 2;

        private void _SlugProxy_DataItemChanged(object sender, XDataItemChangedEventArgs eventArgs)
        {
            RefreshItem((LoadItem)eventArgs.DataItem, false);
        }

        private void _SlugProxy_CollectionRefreshed(object sender, EventArgs eventArgs)
        {
            RefreshItems(_slugProxy.Items);
        }

        public void RefreshItem(LoadItem loadItem, bool applyFlash)
        {
            if (loadItem.SlugLevel == _level)
            {
                Position position = ConvertToGridPosition(loadItem.NodeIndex);
                _cellItems[position.Row, position.Column] = loadItem;
                _cellFlash[position.Row, position.Column] = applyFlash;
                InvalidateRange(new Range(position));
                Update();
            }
        }

        private bool _IsShortage(LoadItem loadItem)
            => _showShortages
                && loadItem.Status >= LoadItemStatus.Pending
                && loadItem.Status <= LoadItemStatus.Pickable
                && loadItem.Broadcast.Shortage;

        private string _FormatCellText(LoadItem loadItem)
        {
            if (loadItem.Status == LoadItemStatus.Invalid)
            {
                return string.Empty;
            }

            string palletID = loadItem.Pallet.PalletID == Constant.NoPalletID
                ? new string('-', Constant.PalletIDLength)
                : loadItem.Pallet.PalletID;

            string csn = loadItem.Broadcast.Csn;
            if (csn.Length == 0)
            {
                csn = new string('-', BroadcastItem.MakeCsn(0, Constant.VehicleRow1CsnSuffix).Length);
            }

            string crane = "C-";
            if (loadItem.Crane > CraneNumber.None)
            {
                crane = $"C{(int)loadItem.Crane}";
            }

            string pickModeCode = loadItem.Broadcast.PickMode.Code();

            string sku = loadItem.Broadcast.Sku;
            if (sku.Length == 0)
            {
                sku = new string('-', Constant.ActualSkuLength - sku.Length);
            }

            return string.Format(
                "{0}  {1}  {2}  {3}\n{4}",
                palletID,
                csn,
                crane,
                pickModeCode,
                sku);
        }

        public void RefreshItems()
        {
            _slugProxy.Refresh();
        }

        public void RefreshItems(IEnumerable<LoadItem> loadItems)
        {
            foreach (LoadItem loadItem in loadItems)
            {
                RefreshItem(loadItem, false);
            }
        }

        public static Position ConvertToGridPosition(int loadIndex)
        {
            int row = LoadItem.GridRowIndexFromNodeIndex(loadIndex);
            int col = LoadItem.LaneFromNodeIndex(loadIndex);
            return new Position(row, col);
        }

        private int _ConvertToLoadIndex(Position position)
        {
            return _ConvertToLoadIndex(position.Row, position.Column);
        }

        private int _ConvertToLoadIndex(int row, int column)
        {
            return LoadItem.LoadIndexFromGridRowColumn(_level, row, column);
        }

        #region Right-click menu (unchanged from SlugGrid)

        private void _LoadGrid_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right
                && m_MouseCellPosition.Row > 0
                && m_MouseCellPosition.Column > 0)
            {
                _clickedLoadIndex = _ConvertToLoadIndex(m_MouseCellPosition);
                LoadItem loadItem = _slugProxy.Items[_clickedLoadIndex];

                LoadItemStatus status = loadItem.Status;

                bool allowReprintShippingLabel = _allowReprintLabel
                    && status >= LoadItemStatus.Presequenced
                    && status <= LoadItemStatus.Loadable;
                contextMenuReprintShippingLabel.Visible = allowReprintShippingLabel;

                bool allowReprintLoadLabel = _allowReprintLabel
                    && _slugProxy.LoadLoadable;
                contextMenuReprintLoadLabel.Visible = allowReprintLoadLabel;

                contextMenuEditItem.Visible = _allowEditItem;

                bool allowRollback = _allowRollback
                    && status > LoadItemStatus.Pickable
                    && status < LoadItemStatus.Sequenced;
                contextMenuRollback.Visible = allowRollback;

                // Insert Empty
                bool allowInsertEmptyPallet = false;
                contextMenuInsertEmptyPallet.Visible = allowInsertEmptyPallet;

                // Show Context Menu
                if (allowReprintShippingLabel
                    || allowReprintLoadLabel
                    || _allowEditItem
                    || allowRollback
                    || allowInsertEmptyPallet)
                {
                    contextMenu.Show(this, e.X, e.Y);
                }
            }
        }

        private void _ReprintShippingLabel(int loadIndex)
        {
            LoadItem loadItem = _slugProxy.Items[loadIndex];

            using (ReprintLabelConfirmationForm form = new ReprintLabelConfirmationForm(
                true,
                $"Do you want to reprint the Shipping Label for Pallet {loadItem.Pallet.PalletID}"))
            {
                if (form.ShowDialog(this) == DialogResult.Yes)
                {
                    XMessaging.Publish(
                        PrintLabelMessageData.ReprintShippingLabelRequest,
                        new PrintLabelMessageData(
                            loadItem.SlugLetter,
                            loadItem.SlugLevel,
                            loadItem.NodeIndex),
                        XMessageScopes.All,
                        this);
                }
            }
        }

        private void _ReprintLoadLabel()
        {
            string smallestRotation = _slugProxy.SmallestRotation;
            string largestRotation = _slugProxy.LargestRotation;
            int palletCount = _slugProxy.PalletCount;

            using (ReprintLabelConfirmationForm form = new ReprintLabelConfirmationForm(
                false,
                $"Do you want to reprint the Load Label for Slug {_slugLetter}"))
            {
                if (form.ShowDialog(this) == DialogResult.Yes)
                {
                    XMessaging.Publish(
                        PrintLabelMessageData.ReprintLoadLabelRequest,
                        new PrintLabelMessageData(
                            _slugProxy.SlugLetter,
                            smallestRotation,
                            largestRotation,
                            palletCount),
                        XMessageScopes.All,
                        this);
                }
            }
        }

        private void _Rollback(int loadIndex)
        {
            LoadItem loadItem = _slugProxy.Items[loadIndex];

            RollbackConfirmationForm form = new RollbackConfirmationForm(
                $"Do you want to rollback Pallet {loadItem.Pallet.PalletID}");
            if (form.ShowDialog(this) == DialogResult.Yes)
            {
                XMessaging.Publish(
                    RollbackLoadItemMessageData.RollbackRequest,
                    new RollbackLoadItemMessageData(loadItem.SlugLetter, loadItem.NodeIndex),
                    XMessageScopes.All,
                    this);
            }
            form.Dispose();
        }

        private void _EditItem(int loadIndex)
        {
            LoadItem loadItem = _slugProxy.Items[loadIndex];
            XDataItemEditorForm<LoadItem> editForm = new XDataItemEditorForm<LoadItem>();
            editForm.Initialize(
                "Load Item Editor",
                loadItem);
            if (editForm.ShowDialog(this) == DialogResult.OK)
            {
                LoadItem editedItem = editForm.EditedDataItem;
                if (!_slugProxy.SafeSetAt(
                    loadIndex,
                    editForm.OriginalDataItem,
                    ref editedItem))
                {
                    MessageBox.Show(
                        this,
                        "Edit failed because the original Load Item was stale.",
                        "Edit Failed");
                }
            }
            editForm.Dispose();
        }

        private void _ContextMenu_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            contextMenu.Hide();
            if (ReferenceEquals(e.ClickedItem, contextMenuReprintShippingLabel))
            {
                _ReprintShippingLabel(_clickedLoadIndex);
            }
            else if (ReferenceEquals(e.ClickedItem, contextMenuReprintLoadLabel))
            {
                _ReprintLoadLabel();
            }
            else if (ReferenceEquals(e.ClickedItem, contextMenuEditItem))
            {
                _EditItem(_clickedLoadIndex);
            }
            else if (ReferenceEquals(e.ClickedItem, contextMenuRollback))
            {
                _Rollback(_clickedLoadIndex);
            }
        }

        private void _flashTimer_Tick(object sender, EventArgs e)
        {
            // Unchanged from SlugGrid: the delayed-pallet flash is disabled there too.
        }

        #endregion

        #region Drawing

        private void _SetHotCell(Position position)
        {
            Position previous = _hotCell;
            _hotCell = position;
            if (previous != Position.Empty)
            {
                InvalidateRange(new Range(previous));
            }
            if (position != Position.Empty)
            {
                InvalidateRange(new Range(position));
            }
        }

        private void _DrawCell(Graphics graphics, RectangleF area, Position position)
        {
            using (SolidBrush cardBrush = new SolidBrush(StorageRackPalette.Card))
            {
                graphics.FillRectangle(cardBrush, area);
            }

            if (position.Row == 0 || position.Column == 0)
            {
                _DrawHeader(graphics, area, position);
            }
            else
            {
                _DrawTile(graphics, area, position);
            }

            // The divider SlugGrid draws under row header (rowCount / 2), carried across the lanes.
            if (position.Row == _rowCount / 2)
            {
                using (SolidBrush dividerBrush = new SolidBrush(StorageRackPalette.Aisle))
                {
                    graphics.FillRectangle(dividerBrush, area.Left, area.Bottom - 2, area.Width, 2);
                }
            }
        }

        private void _DrawHeader(Graphics graphics, RectangleF area, Position position)
        {
            string text;
            Color color = StorageRackPalette.TextMuted;
            if (position.Row == 0 && position.Column == 0)
            {
                text = _title;
                color = StorageRackPalette.TextPrimary;
            }
            else if (position.Row == 0)
            {
                text = $"Lane {position.Column}";
            }
            else
            {
                text = (_rowCount - position.Row + 1).ToString();
            }
            TextRenderer.DrawText(
                graphics,
                text,
                _headerFont,
                Rectangle.Round(area),
                color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }

        private void _DrawTile(Graphics graphics, RectangleF area, Position position)
        {
            LoadItem loadItem = _cellItems[position.Row, position.Column];
            (Color fore, Color back) = loadItem == null
                ? LoadItem.GetLoadStatusColors(LoadItemStatus.Invalid, false, false)
                : LoadItem.GetLoadStatusColors(
                    loadItem.Status,
                    loadItem.Transferring,
                    _cellFlash[position.Row, position.Column] && _flashInverted);
            if (position == _hotCell)
            {
                back = StorageRackPalette.Blend(back, Color.White, 0.18f);
            }

            RectangleF tile = RectangleF.Inflate(area, -TileInsetX, -TileInsetY);
            if (position.Row == _rowCount / 2)
            {
                tile.Height -= 2f;   // leave the divider clear
            }
            if (tile.Width < 6 || tile.Height < 6)
            {
                return;
            }

            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = BinTilePainter.CreateRoundedRectangle(tile, 4f))
                {
                    using (SolidBrush fillBrush = new SolidBrush(back))
                    {
                        graphics.FillPath(fillBrush, path);
                    }
                    if (loadItem != null && _IsShortage(loadItem))
                    {
                        using (GraphicsPath ringPath = BinTilePainter.CreateRoundedRectangle(RectangleF.Inflate(tile, -1.5f, -1.5f), 3f))
                        using (Pen shortagePen = new Pen(Color.Red, 3f))
                        {
                            graphics.DrawPath(shortagePen, ringPath);
                        }
                    }
                }

                string text = loadItem == null ? string.Empty : _FormatCellText(loadItem);
                if (text.Length > 0)
                {
                    TextRenderer.DrawText(
                        graphics,
                        text,
                        _lineFont,
                        Rectangle.Round(RectangleF.Inflate(tile, -TextInsetX, -1f)),
                        fore,
                        TextFormatFlags.HorizontalCenter
                            | TextFormatFlags.VerticalCenter
                            | TextFormatFlags.NoPrefix
                            | TextFormatFlags.NoPadding);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        /// <summary>
        /// Shared by every cell; PrepareView runs just before each cell is drawn.
        /// </summary>
        private sealed class SlugCellView : SourceGrid.Cells.Views.Cell
        {
            private readonly SlugGrid2 _owner;
            private Position _position;

            public SlugCellView(SlugGrid2 owner)
            {
                _owner = owner;
            }

            protected override void PrepareView(CellContext context)
            {
                base.PrepareView(context);
                _position = context.Position;
            }

            protected override void OnDraw(GraphicsCache graphics, RectangleF area)
                => _owner._DrawCell(graphics.Graphics, area, _position);
        }

        private sealed class HotTrackController : SourceGrid.Cells.Controllers.ControllerBase
        {
            private readonly SlugGrid2 _owner;

            public HotTrackController(SlugGrid2 owner)
            {
                _owner = owner;
            }

            public override void OnMouseEnter(CellContext sender, EventArgs e)
            {
                base.OnMouseEnter(sender, e);
                _owner._SetHotCell(sender.Position);
            }

            public override void OnMouseLeave(CellContext sender, EventArgs e)
            {
                base.OnMouseLeave(sender, e);
                _owner._SetHotCell(Position.Empty);
            }
        }

        #endregion
    }
}
