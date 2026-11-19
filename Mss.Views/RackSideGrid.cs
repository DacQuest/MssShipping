using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevAge.Drawing;
using Mss.Collections;
using Mss.Common;
using SourceGrid;

namespace Mss.Views
{
    public class RackNavigateEventArgs : EventArgs
    {
        public RackNavigateEventArgs(int side, Keys key)
        {
            Side = side;
            Key = key;
        }

        public int Side { get; }
        public Keys Key { get; }
    }

    public class RackBinEventArgs : EventArgs
    {
        public RackBinEventArgs(int side, int horizontal, int vertical)
        {
            Side = side;
            Horizontal = horizontal;
            Vertical = vertical;
        }

        public int Side { get; }
        public int Horizontal { get; }
        public int Vertical { get; }
    }

    /// <summary>
    /// One side of one crane's rack, drawn as a side elevation:
    /// Horizontal 1 at the left, Horizontal 23 at the right, Vertical 1 at the bottom.
    /// The grid holds no bin data; it asks its owner for the bin at (horizontal, vertical)
    /// each time a cell is painted, so switching cranes is just a repaint.
    ///
    /// Classic look (like SlugGrid): standard header cells, a single-line border and square bin
    /// cells drawn by <see cref="RackBinPainter"/>.
    /// </summary>
    public class RackSideGrid : Grid
    {
        public const int HeaderRowHeight = 22;
        public const int HeaderColumnWidth = 28;

        /// <summary>Width and height the FixedSingle border adds around the cells.</summary>
        public const int BorderSize = 2;

        private static readonly Point NoBin = Point.Empty;

        private readonly BinCellView _binView;
        private readonly BinCellController _binController;
        private readonly Font _cellFont = new Font("Segoe UI", 9.25F);
        private readonly Font _headerFont = new Font("Segoe UI", 8.25F);

        private Func<int, int, BinItem> _getBin;
        private Func<int, int, string> _getToolTipText;
        private StorageRackCellText _cellText = StorageRackCellText.None;
        private Point _selectedBin = NoBin;   // X = Horizontal, Y = Vertical
        private Point _hotBin = NoBin;

        public event EventHandler<RackBinEventArgs> BinClicked;
        public event EventHandler<RackBinEventArgs> BinDoubleClicked;

        /// <summary>Raised when a bin cell is clicked with the right mouse button.</summary>
        public event EventHandler<RackBinEventArgs> BinRightClicked;

        /// <summary>
        /// Raised for an arrow key while this grid has focus and holds the selected bin.
        /// The owner decides where the selection moves (it may cross the aisle to the other grid).
        /// </summary>
        public event EventHandler<RackNavigateEventArgs> NavigateKey;

        public RackSideGrid()
        {
            _binView = new BinCellView(this);
            _binController = new BinCellController(this);
        }

        public int Side { get; private set; }

        public StorageRackCellText CellText
        {
            get => _cellText;
            set
            {
                if (_cellText != value)
                {
                    _cellText = value;
                    Invalidate();
                }
            }
        }

        public bool ShowBinSize { get; set; } = true;

        public void Initialize(
            int side,
            Func<int, int, BinItem> getBin,
            Func<int, int, string> getToolTipText)
        {
            Side = side;
            _getBin = getBin;
            _getToolTipText = getToolTipText;

            BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            BackColor = SystemColors.Control;
            SelectionMode = GridSelectionMode.Cell;
            Selection.EnableMultiSelection = false;
            Selection.FocusStyle = FocusStyle.None;
            ToolTip.InitialDelay = 400;
            ToolTip.ReshowDelay = 100;

            SourceGrid.Cells.Views.Header headerView = new SourceGrid.Cells.Views.Header
            {
                Font = _headerFont,
                TextAlignment = DevAge.Drawing.ContentAlignment.MiddleCenter
            };

            RowsCount = Constant.MaxVertical + 1;
            ColumnsCount = Constant.MaxHorizontal + 1;
            FixedRows = 1;
            FixedColumns = 1;

            for (int column = 0; column < ColumnsCount; column++)
            {
                Columns[column].AutoSizeMode = SourceGrid.AutoSizeMode.None;
            }
            for (int row = 0; row < RowsCount; row++)
            {
                Rows[row].AutoSizeMode = SourceGrid.AutoSizeMode.None;
            }

            this[0, 0] = _CreateHeaderCell(string.Empty, headerView);
            for (int horizontal = 1; horizontal <= Constant.MaxHorizontal; horizontal++)
            {
                this[0, horizontal] = _CreateHeaderCell(horizontal.ToString(), headerView);
            }

            for (int row = 1; row < RowsCount; row++)
            {
                this[row, 0] = _CreateHeaderCell(ToVertical(row).ToString(), headerView);
                for (int horizontal = 1; horizontal <= Constant.MaxHorizontal; horizontal++)
                {
                    SourceGrid.Cells.Cell cell = new SourceGrid.Cells.Cell
                    {
                        View = _binView
                    };
                    cell.AddController(_binController);
                    cell.AddController(SourceGrid.Cells.Controllers.Unselectable.Default);
                    this[row, horizontal] = cell;
                }
            }
        }

        /// <summary>
        /// Sizes every bin cell and returns the size the grid control needs (border included) to
        /// show all of them without scrolling.
        /// </summary>
        public Size ApplyBinSize(int binWidth, int binHeight)
        {
            Columns[0].Width = HeaderColumnWidth;
            Rows[0].Height = HeaderRowHeight;
            for (int column = 1; column < ColumnsCount; column++)
            {
                Columns[column].Width = binWidth;
            }
            for (int row = 1; row < RowsCount; row++)
            {
                Rows[row].Height = binHeight;
            }
            return new Size(
                HeaderColumnWidth + (binWidth * Constant.MaxHorizontal) + BorderSize,
                HeaderRowHeight + (binHeight * Constant.MaxVertical) + BorderSize);
        }

        public void SetSelectedBin(int horizontal, int vertical)
        {
            Point previous = _selectedBin;
            _selectedBin = new Point(horizontal, vertical);
            _InvalidateBin(previous);
            _InvalidateBin(_selectedBin);
        }

        public void ClearSelectedBin()
        {
            Point previous = _selectedBin;
            _selectedBin = NoBin;
            _InvalidateBin(previous);
        }

        public void InvalidateBin(int horizontal, int vertical)
            => _InvalidateBin(new Point(horizontal, vertical));

        /// <summary>
        /// Arrow keys are taken here, ahead of SourceGrid's own OnKeyDown handling (which would try
        /// to move its cell selection, and every bin cell is Unselectable).
        /// </summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            const int WM_KEYDOWN = 0x100;
            if (msg.Msg == WM_KEYDOWN && _selectedBin != NoBin)
            {
                switch (keyData)
                {
                    case Keys.Up:
                    case Keys.Down:
                    case Keys.Left:
                    case Keys.Right:
                        NavigateKey?.Invoke(this, new RackNavigateEventArgs(Side, keyData));
                        return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public static int ToRow(int vertical) => Constant.MaxVertical - vertical + 1;

        public static int ToVertical(int row) => Constant.MaxVertical - row + 1;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _cellFont.Dispose();
                _headerFont.Dispose();
            }
            base.Dispose(disposing);
        }

        private static SourceGrid.Cells.Cell _CreateHeaderCell(string text, SourceGrid.Cells.Views.Header view)
        {
            SourceGrid.Cells.Cell cell = new SourceGrid.Cells.Cell(text)
            {
                View = view
            };
            cell.AddController(SourceGrid.Cells.Controllers.Unselectable.Default);
            return cell;
        }

        private void _InvalidateBin(Point bin)
        {
            if (bin == NoBin)
            {
                return;
            }
            int row = ToRow(bin.Y);
            InvalidateRange(new Range(row, bin.X, row, bin.X));
        }

        private BinItem _GetBin(Position position)
            => _getBin?.Invoke(position.Column, ToVertical(position.Row));

        private static Point _ToBin(Position position)
            => new Point(position.Column, ToVertical(position.Row));

        private void _OnMouseEnterBin(CellContext context)
        {
            Point previous = _hotBin;
            _hotBin = _ToBin(context.Position);
            _InvalidateBin(previous);
            _InvalidateBin(_hotBin);
            context.Grid.ToolTipText = _getToolTipText?.Invoke(_hotBin.X, _hotBin.Y);
        }

        private void _OnMouseLeaveBin(CellContext context)
        {
            Point previous = _hotBin;
            _hotBin = NoBin;
            _InvalidateBin(previous);
            context.Grid.ToolTipText = null;
        }

        private void _OnClickBin(CellContext context)
        {
            Point bin = _ToBin(context.Position);
            BinClicked?.Invoke(this, new RackBinEventArgs(Side, bin.X, bin.Y));
        }

        private void _OnDoubleClickBin(CellContext context)
        {
            Point bin = _ToBin(context.Position);
            BinDoubleClicked?.Invoke(this, new RackBinEventArgs(Side, bin.X, bin.Y));
        }

        private void _OnRightClickBin(CellContext context)
        {
            Point bin = _ToBin(context.Position);
            BinRightClicked?.Invoke(this, new RackBinEventArgs(Side, bin.X, bin.Y));
        }

        /// <summary>
        /// Shared by every bin cell. PrepareView is called immediately before each cell is drawn,
        /// so it records which cell is about to be drawn.
        /// </summary>
        private sealed class BinCellView : SourceGrid.Cells.Views.Cell
        {
            private readonly RackSideGrid _owner;
            private Position _position;

            public BinCellView(RackSideGrid owner)
            {
                _owner = owner;
            }

            protected override void PrepareView(CellContext context)
            {
                base.PrepareView(context);
                _position = context.Position;
            }

            protected override void OnDraw(GraphicsCache graphics, RectangleF area)
            {
                Point bin = _ToBin(_position);
                RackBinPainter.Paint(
                    graphics.Graphics,
                    Rectangle.Round(area),
                    _owner._GetBin(_position),
                    _owner._cellText,
                    _owner._cellFont,
                    _owner.ShowBinSize,
                    bin == _owner._selectedBin,
                    bin == _owner._hotBin,
                    true);
            }
        }

        private sealed class BinCellController : SourceGrid.Cells.Controllers.ControllerBase
        {
            private readonly RackSideGrid _owner;

            public BinCellController(RackSideGrid owner)
            {
                _owner = owner;
            }

            public override void OnMouseEnter(CellContext sender, EventArgs e)
            {
                base.OnMouseEnter(sender, e);
                _owner._OnMouseEnterBin(sender);
            }

            public override void OnMouseLeave(CellContext sender, EventArgs e)
            {
                base.OnMouseLeave(sender, e);
                _owner._OnMouseLeaveBin(sender);
            }

            public override void OnClick(CellContext sender, EventArgs e)
            {
                base.OnClick(sender, e);
                _owner._OnClickBin(sender);
            }

            public override void OnDoubleClick(CellContext sender, EventArgs e)
            {
                base.OnDoubleClick(sender, e);
                _owner._OnDoubleClickBin(sender);
            }

            public override void OnMouseUp(CellContext sender, MouseEventArgs e)
            {
                base.OnMouseUp(sender, e);
                if (e.Button == MouseButtons.Right)
                {
                    _owner._OnRightClickBin(sender);
                }
            }
        }
    }

    /// <summary>
    /// Draws one bin as a square cell in the classic named colors. Used by the rack grids and the
    /// legend, so the legend always matches the bins.
    ///
    /// Encoding (same meaning as StorageRackView2):
    ///   Bin Status      = cell color
    ///   Bin Attributes  = Not Usable (black, hatched), Disabled (hatching), Pick Only (top-left
    ///                     corner), Audit (top-right corner), Small Bin (small square, when the
    ///                     ShowBinSize parameter is true)
    ///   Pallet Status   = bar along the bottom of the cell (no bar for OK)
    /// </summary>
    public static class RackBinPainter
    {
        // Bin Status
        public static readonly Color Invalid = Color.Gray;
        public static readonly Color Empty = Color.WhiteSmoke;      // very faint gray
        public static readonly Color Pickable = Color.LimeGreen;    // a little darker than Lime, so black text reads well
        public static readonly Color GetAllocated = Color.Yellow;
        public static readonly Color PutAllocated = Color.Cyan;
        public static readonly Color Offline = Color.Red;
        public static readonly Color OfflineDuplicate = Color.Maroon;

        // Bin Attributes
        public static readonly Color NotUsable = Color.Black;
        public static readonly Color PickOnly = Color.Magenta;
        public static readonly Color Audit = Color.Blue;

        // Pallet Status
        public static readonly Color Hold = Color.DarkOrange;
        public static readonly Color Reserved = Color.Blue;
        public static readonly Color Purge = Color.Black;
        public static readonly Color Unknown = Color.White;

        public static readonly Color GridLine = Color.Gray;

        public static Color GetBinStatusColor(BinStatus binStatus)
        {
            switch (binStatus)
            {
                case BinStatus.Empty:
                    return Empty;
                case BinStatus.Pickable:
                    return Pickable;
                case BinStatus.GetAllocated:
                    return GetAllocated;
                case BinStatus.PutAllocated:
                    return PutAllocated;
                case BinStatus.Offline:
                    return Offline;
                case BinStatus.OfflineDuplicate:
                    return OfflineDuplicate;
                default:
                    return Invalid;
            }
        }

        /// <summary>
        /// Returns false for OK and Invalid, which get no bar.
        /// </summary>
        public static bool TryGetPalletStatusColor(PalletStatus palletStatus, out Color color)
        {
            switch (palletStatus)
            {
                case PalletStatus.Hold:
                    color = Hold;
                    return true;
                case PalletStatus.Reserved:
                    color = Reserved;
                    return true;
                case PalletStatus.Purge:
                    color = Purge;
                    return true;
                case PalletStatus.Unknown:
                    color = Unknown;
                    return true;
                default:
                    color = Color.Empty;
                    return false;
            }
        }

        /// <param name="gridLines">True in the rack grids (1 px lines on the right and bottom of
        /// each cell); false in the legend, where the swatch gets a full single-line border.</param>
        public static void Paint(
            Graphics graphics,
            Rectangle cell,
            BinItem bin,
            StorageRackCellText cellText,
            Font font,
            bool showBinSize,
            bool selected,
            bool hot,
            bool gridLines)
        {
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.None;

                // The colored area: the cell less its right/bottom grid line, or the swatch less its border.
                Rectangle fillArea = gridLines
                    ? new Rectangle(cell.Left, cell.Top, cell.Width - 1, cell.Height - 1)
                    : Rectangle.Inflate(cell, -1, -1);
                if (fillArea.Width < 2 || fillArea.Height < 2)
                {
                    return;
                }

                bool notUsable = bin != null && bin.NotUsable;
                Color fill = bin == null
                    ? Invalid
                    : notUsable
                        ? NotUsable
                        : GetBinStatusColor(bin.BinStatus);
                Color statusFill = fill;   // text color follows the status color, not the hover tint
                if (hot)
                {
                    fill = StorageRackPalette.Blend(fill, Color.White, 0.3f);
                }
                using (SolidBrush fillBrush = new SolidBrush(fill))
                {
                    graphics.FillRectangle(fillBrush, fillArea);
                }

                if (bin != null)
                {
                    GraphicsState clipState = graphics.Save();
                    graphics.SetClip(fillArea, CombineMode.Intersect);
                    _PaintOverlays(graphics, fillArea, bin, notUsable, cellText, font, showBinSize, statusFill);
                    graphics.Restore(clipState);
                }

                using (Pen linePen = new Pen(gridLines ? GridLine : Color.Black))
                {
                    if (gridLines)
                    {
                        graphics.DrawLine(linePen, cell.Right - 1, cell.Top, cell.Right - 1, cell.Bottom - 1);
                        graphics.DrawLine(linePen, cell.Left, cell.Bottom - 1, cell.Right - 1, cell.Bottom - 1);
                    }
                    else
                    {
                        graphics.DrawRectangle(linePen, cell.Left, cell.Top, cell.Width - 1, cell.Height - 1);
                    }
                }

                if (selected)
                {
                    // Black outer frame with a white inner line: visible on every cell color.
                    using (Pen outer = new Pen(Color.Black, 2f))
                    using (Pen inner = new Pen(Color.White, 1f))
                    {
                        graphics.DrawRectangle(outer, fillArea.Left + 1, fillArea.Top + 1, fillArea.Width - 2, fillArea.Height - 2);
                        graphics.DrawRectangle(inner, fillArea.Left + 2, fillArea.Top + 2, fillArea.Width - 5, fillArea.Height - 5);
                    }
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        private static void _PaintOverlays(
            Graphics graphics,
            Rectangle area,
            BinItem bin,
            bool notUsable,
            StorageRackCellText cellText,
            Font font,
            bool showBinSize,
            Color fill)
        {
            if (notUsable)
            {
                using (HatchBrush hatch = new HatchBrush(HatchStyle.WideUpwardDiagonal, Color.DimGray, Color.Transparent))
                {
                    graphics.FillRectangle(hatch, area);
                }
                return;
            }

            if (bin.Disabled)
            {
                using (HatchBrush hatch = new HatchBrush(HatchStyle.WideUpwardDiagonal, Color.FromArgb(150, Color.Black), Color.Transparent))
                {
                    graphics.FillRectangle(hatch, area);
                }
            }

            // Large enough to stay visible inside the selected-bin frame (which covers 3 px of each edge).
            int marker = (int)Math.Min(18f, Math.Min(area.Height * 0.5f, area.Width * 0.4f));
            if (bin.PickOnly)
            {
                _FillTriangle(
                    graphics,
                    PickOnly,
                    new Point(area.Left, area.Top),
                    new Point(area.Left + marker, area.Top),
                    new Point(area.Left, area.Top + marker));
            }
            if (bin.Audit)
            {
                _FillTriangle(
                    graphics,
                    Audit,
                    new Point(area.Right, area.Top),
                    new Point(area.Right - marker, area.Top),
                    new Point(area.Right, area.Top + marker));
            }
            if (showBinSize && bin.BinSize == BinSize.Small)
            {
                int size = Math.Max(4, Math.Min(6, area.Height / 5));
                Rectangle square = new Rectangle(area.Left + ((area.Width - size) / 2), area.Top + 2, size, size);
                graphics.FillRectangle(Brushes.White, square);
                graphics.DrawRectangle(Pens.Black, square);
            }

            int barHeight = 0;
            if (BinTilePainter.HasPallet(bin)
                && TryGetPalletStatusColor(bin.Pallet.Status, out Color barColor))
            {
                barHeight = Math.Max(4, Math.Min(7, area.Height / 5));
                Rectangle bar = new Rectangle(area.Left + 2, area.Bottom - barHeight - 2, area.Width - 5, barHeight);
                using (SolidBrush barBrush = new SolidBrush(barColor))
                {
                    graphics.FillRectangle(barBrush, bar);
                }
                graphics.DrawRectangle(Pens.Black, bar);
            }

            string text = BinTilePainter.GetCellText(bin, cellText);
            if (!string.IsNullOrEmpty(text) && font != null)
            {
                Rectangle textBounds = new Rectangle(
                    area.Left + 1,
                    area.Top + 1,
                    area.Width - 2,
                    area.Height - barHeight - 3);
                TextRenderer.DrawText(
                    graphics,
                    text,
                    font,
                    textBounds,
                    _UsesWhiteText(fill) ? Color.White : Color.Black,
                    TextFormatFlags.HorizontalCenter
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.NoPadding);
            }
        }

        /// <summary>
        /// White text on Pickable (LimeGreen) and on the dark fills (Red, Maroon, Black); Yellow,
        /// Cyan and the grays keep black text.
        /// </summary>
        private static bool _UsesWhiteText(Color statusFill)
            => statusFill.ToArgb() == Pickable.ToArgb()
                || (0.299 * statusFill.R) + (0.587 * statusFill.G) + (0.114 * statusFill.B) < 120;

        private static void _FillTriangle(Graphics graphics, Color color, Point a, Point b, Point c)
        {
            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.FillPolygon(brush, new[] { a, b, c });
            }
        }
    }
}
