using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Mss.Collections;
using Mss.Common;

namespace Mss.Views
{
    /// <summary>
    /// What, if anything, is written inside each bin tile.
    /// </summary>
    public enum StorageRackCellText
    {
        None,
        Sku,
        PalletID,
        Age
    }

    /// <summary>
    /// Colors used by the Storage Rack View. The rack grids and the legend both draw through
    /// <see cref="BinTilePainter"/>, so the legend always matches the bins exactly.
    ///
    /// Encoding:
    ///   Bin Status      = tile fill color
    ///   Bin Attributes  = overlays (Not Usable replaces the fill, Disabled = hatching,
    ///                     Pick Only = top-left corner, Audit = top-right corner,
    ///                     Small Bin = dot when the ShowBinSize parameter is true)
    ///   Pallet Status   = bar along the bottom of the tile (no bar for OK)
    /// </summary>
    public static class StorageRackPalette
    {
        /// <summary>
        /// Text width as TextRenderer.DrawText will draw it on a control. Measures through a
        /// Graphics: the TextRenderer.MeasureText overloads without one overstate widths by ~20%.
        /// </summary>
        public static int MeasureTextWidth(string text, Font font, TextFormatFlags flags)
        {
            using (Bitmap bitmap = new Bitmap(1, 1))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                return TextRenderer.MeasureText(graphics, text, font, Size.Empty, flags).Width;
            }
        }

        // Surfaces
        public static readonly Color Background = Color.FromArgb(241, 244, 248);
        public static readonly Color Card = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(222, 227, 234);
        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color Aisle = Color.FromArgb(51, 65, 85);
        public static readonly Color AisleRail = Color.FromArgb(148, 163, 184);

        // Bin Status (tile fill)
        public static readonly Color Invalid = Color.FromArgb(148, 163, 184);
        public static readonly Color Empty = Color.FromArgb(226, 232, 240);
        public static readonly Color EmptyBorder = Color.FromArgb(203, 213, 225);
        public static readonly Color Pickable = Color.FromArgb(22, 163, 74);
        public static readonly Color GetAllocated = Color.FromArgb(124, 58, 237);
        public static readonly Color PutAllocated = Color.FromArgb(8, 145, 178);
        public static readonly Color Offline = Color.FromArgb(220, 38, 38);
        public static readonly Color OfflineDuplicate = Color.FromArgb(159, 18, 57);

        // Bin Attributes
        public static readonly Color NotUsable = Color.FromArgb(30, 41, 59);
        public static readonly Color DisabledHatch = Color.FromArgb(95, 15, 23, 42);
        public static readonly Color PickOnly = Color.FromArgb(245, 158, 11);
        public static readonly Color Audit = Color.FromArgb(232, 121, 249);
        public static readonly Color SmallBin = Color.White;

        // Pallet Status (bottom bar)
        public static readonly Color Hold = Color.FromArgb(249, 115, 22);
        public static readonly Color Reserved = Color.FromArgb(59, 130, 246);
        public static readonly Color Purge = Color.FromArgb(17, 24, 39);
        public static readonly Color Unknown = Color.FromArgb(248, 250, 252);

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

        public static string GetBinStatusText(BinStatus binStatus)
        {
            switch (binStatus)
            {
                case BinStatus.Empty:
                    return "Empty";
                case BinStatus.Pickable:
                    return "Pickable";
                case BinStatus.GetAllocated:
                    return "Get Allocated";
                case BinStatus.PutAllocated:
                    return "Put Allocated";
                case BinStatus.Offline:
                    return "Offline";
                case BinStatus.OfflineDuplicate:
                    return "Offline Duplicate";
                default:
                    return "Invalid";
            }
        }

        public static string GetPalletStatusText(PalletStatus palletStatus)
        {
            switch (palletStatus)
            {
                case PalletStatus.OK:
                    return "OK";
                case PalletStatus.Hold:
                    return "Hold";
                case PalletStatus.Reserved:
                    return "Reserved";
                case PalletStatus.Purge:
                    return "Purge";
                case PalletStatus.Unknown:
                    return "Unknown";
                default:
                    return "Invalid";
            }
        }

        public static bool IsDark(Color color)
            => (0.299 * color.R) + (0.587 * color.G) + (0.114 * color.B) < 150;

        public static Color Blend(Color color, Color with, float amount)
            => Color.FromArgb(
                color.A,
                (int)(color.R + ((with.R - color.R) * amount)),
                (int)(color.G + ((with.G - color.G) * amount)),
                (int)(color.B + ((with.B - color.B) * amount)));
    }

    /// <summary>
    /// Double-buffered panel used as a painted surface (StorageRackView2, SlugsView2).
    /// </summary>
    public class StorageRackCanvas : Panel
    {
        public StorageRackCanvas()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = StorageRackPalette.Background;
        }
    }

    /// <summary>
    /// Draws one bin as a rounded tile. Used by the rack grids and by the legend.
    /// </summary>
    public static class BinTilePainter
    {
        private const float TileInset = 2f;
        private const float CornerRadius = 4f;

        public static bool HasPallet(BinItem bin)
            => bin != null && !string.IsNullOrWhiteSpace(bin.Pallet.PalletID);

        public static string GetAgeText(DateTime storedOn)
        {
            if (storedOn <= Constant.BeginningOfTime)
            {
                return string.Empty;
            }
            TimeSpan age = DateTime.Now - storedOn;
            if (age.TotalHours < 1)
            {
                return "<1h";
            }
            return age.TotalHours < 24
                ? $"{(int)age.TotalHours}h"
                : $"{(int)age.TotalDays}d";
        }

        public static string GetCellText(BinItem bin, StorageRackCellText cellText)
        {
            if (!HasPallet(bin))
            {
                return string.Empty;
            }
            switch (cellText)
            {
                case StorageRackCellText.Sku:
                    return bin.Pallet.Sku;
                case StorageRackCellText.PalletID:
                    return bin.Pallet.PalletID;
                case StorageRackCellText.Age:
                    return GetAgeText(bin.StoredOn);
                default:
                    return string.Empty;
            }
        }

        public static void Paint(
            Graphics graphics,
            RectangleF cellBounds,
            BinItem bin,
            StorageRackCellText cellText,
            Font font,
            bool showBinSize,
            bool selected,
            bool hot)
        {
            GraphicsState state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush cardBrush = new SolidBrush(StorageRackPalette.Card))
                {
                    graphics.FillRectangle(cardBrush, cellBounds);
                }

                RectangleF tile = RectangleF.Inflate(cellBounds, -TileInset, -TileInset);
                if (tile.Width < 6 || tile.Height < 6)
                {
                    return;
                }

                bool notUsable = bin != null && bin.NotUsable;
                Color fill = bin == null
                    ? StorageRackPalette.Invalid
                    : notUsable
                        ? StorageRackPalette.NotUsable
                        : StorageRackPalette.GetBinStatusColor(bin.BinStatus);
                if (hot)
                {
                    fill = StorageRackPalette.Blend(fill, Color.White, 0.22f);
                }

                using (GraphicsPath tilePath = CreateRoundedRectangle(tile, CornerRadius))
                {
                    using (SolidBrush fillBrush = new SolidBrush(fill))
                    {
                        graphics.FillPath(fillBrush, tilePath);
                    }

                    if (bin != null)
                    {
                        GraphicsState clipState = graphics.Save();
                        graphics.SetClip(tilePath, CombineMode.Intersect);
                        _PaintOverlays(graphics, tile, bin, notUsable, cellText, font, showBinSize, fill);
                        graphics.Restore(clipState);
                    }

                    if (bin != null && !notUsable && bin.BinStatus == BinStatus.Empty)
                    {
                        using (Pen borderPen = new Pen(StorageRackPalette.EmptyBorder))
                        {
                            graphics.DrawPath(borderPen, tilePath);
                        }
                    }
                }

                if (selected)
                {
                    RectangleF ring = RectangleF.Inflate(tile, 1f, 1f);
                    using (GraphicsPath ringPath = CreateRoundedRectangle(ring, CornerRadius + 1))
                    using (Pen accentPen = new Pen(StorageRackPalette.Accent, 2.5f))
                    {
                        graphics.DrawPath(accentPen, ringPath);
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
            RectangleF tile,
            BinItem bin,
            bool notUsable,
            StorageRackCellText cellText,
            Font font,
            bool showBinSize,
            Color fill)
        {
            if (notUsable)
            {
                using (HatchBrush hatch = new HatchBrush(
                    HatchStyle.WideUpwardDiagonal,
                    Color.FromArgb(40, 255, 255, 255),
                    Color.Transparent))
                {
                    graphics.FillRectangle(hatch, tile);
                }
                return;
            }

            if (bin.Disabled)
            {
                using (HatchBrush hatch = new HatchBrush(
                    HatchStyle.WideUpwardDiagonal,
                    StorageRackPalette.DisabledHatch,
                    Color.Transparent))
                {
                    graphics.FillRectangle(hatch, tile);
                }
            }

            float marker = Math.Min(12f, tile.Height * 0.42f);
            if (bin.PickOnly)
            {
                _FillTriangle(
                    graphics,
                    StorageRackPalette.PickOnly,
                    new PointF(tile.Left, tile.Top),
                    new PointF(tile.Left + marker, tile.Top),
                    new PointF(tile.Left, tile.Top + marker));
            }
            if (bin.Audit)
            {
                _FillTriangle(
                    graphics,
                    StorageRackPalette.Audit,
                    new PointF(tile.Right, tile.Top),
                    new PointF(tile.Right - marker, tile.Top),
                    new PointF(tile.Right, tile.Top + marker));
            }
            if (showBinSize && bin.BinSize == BinSize.Small)
            {
                float dot = Math.Max(4f, Math.Min(6f, tile.Height * 0.2f));
                RectangleF dotBounds = new RectangleF(
                    tile.Left + ((tile.Width - dot) / 2f),
                    tile.Top + 3f,
                    dot,
                    dot);
                using (SolidBrush dotBrush = new SolidBrush(StorageRackPalette.SmallBin))
                using (Pen dotPen = new Pen(Color.FromArgb(140, 15, 23, 42)))
                {
                    graphics.FillEllipse(dotBrush, dotBounds);
                    graphics.DrawEllipse(dotPen, dotBounds);
                }
            }

            bool hasPallet = HasPallet(bin);
            float barHeight = 0f;
            if (hasPallet
                && StorageRackPalette.TryGetPalletStatusColor(bin.Pallet.Status, out Color barColor))
            {
                barHeight = Math.Max(4f, Math.Min(7f, tile.Height * 0.2f));
                RectangleF bar = new RectangleF(
                    tile.Left + 3f,
                    tile.Bottom - barHeight - 3f,
                    tile.Width - 6f,
                    barHeight);
                using (GraphicsPath barPath = CreateRoundedRectangle(bar, barHeight / 2f))
                using (SolidBrush barBrush = new SolidBrush(barColor))
                using (Pen barPen = new Pen(Color.FromArgb(210, 255, 255, 255)))
                {
                    graphics.FillPath(barBrush, barPath);
                    graphics.DrawPath(barPen, barPath);
                }
            }

            string text = GetCellText(bin, cellText);
            if (!string.IsNullOrEmpty(text) && font != null)
            {
                Rectangle textBounds = Rectangle.Round(new RectangleF(
                    tile.Left + 2f,
                    tile.Top + 1f,
                    tile.Width - 4f,
                    tile.Height - barHeight - 3f));
                Color textColor = StorageRackPalette.IsDark(fill)
                    ? Color.White
                    : StorageRackPalette.TextPrimary;
                TextRenderer.DrawText(
                    graphics,
                    text,
                    font,
                    textBounds,
                    textColor,
                    TextFormatFlags.HorizontalCenter
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.NoPadding);
            }
        }

        private static void _FillTriangle(Graphics graphics, Color color, PointF a, PointF b, PointF c)
        {
            using (SolidBrush brush = new SolidBrush(color))
            {
                graphics.FillPolygon(brush, new[] { a, b, c });
            }
        }

        public static GraphicsPath CreateRoundedRectangle(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float diameter = Math.Min(radius * 2f, Math.Min(bounds.Width, bounds.Height));
            if (diameter <= 0.5f)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
