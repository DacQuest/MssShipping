using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mss.Views
{
    /// <summary>
    /// Owner-drawn button for the SlugsView2 card headers: rounded corners, icon vertically
    /// centered at its native size, text beside it, and hover / pressed / disabled / focus states.
    /// Behaves like a normal Button (Click, Enabled, Visible, Image, Text, keyboard).
    /// </summary>
    public class CardButton : Button
    {
        private const float CornerRadius = 6f;
        private const int ImageTextGap = 6;

        private bool _hover = false;
        private bool _pressed = false;
        private Image _disabledImage = null;
        private Image _disabledImageSource = null;

        public CardButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            ForeColor = StorageRackPalette.TextPrimary;
            SurfaceColor = StorageRackPalette.Card;
        }

        /// <summary>
        /// Color of whatever the button sits on (painted into the rounded corners).
        /// </summary>
        public Color SurfaceColor { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
            {
                _hover = false;
                _pressed = false;
            }
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.Clear(SurfaceColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color fill;
            Color border;
            if (!Enabled)
            {
                fill = Color.FromArgb(248, 250, 252);
                border = StorageRackPalette.CardBorder;
            }
            else if (_pressed)
            {
                fill = StorageRackPalette.Empty;
                border = StorageRackPalette.AisleRail;
            }
            else if (_hover)
            {
                fill = Color.FromArgb(241, 245, 249);
                border = StorageRackPalette.AisleRail;
            }
            else
            {
                fill = Color.White;
                border = StorageRackPalette.EmptyBorder;
            }

            RectangleF bounds = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = BinTilePainter.CreateRoundedRectangle(bounds, CornerRadius))
            using (SolidBrush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            if (Focused && ShowFocusCues && Enabled)
            {
                RectangleF focus = new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f);
                using (GraphicsPath path = BinTilePainter.CreateRoundedRectangle(focus, CornerRadius - 2f))
                using (Pen pen = new Pen(Color.FromArgb(140, StorageRackPalette.Accent), 1.5f))
                {
                    g.DrawPath(pen, path);
                }
            }

            g.SmoothingMode = SmoothingMode.None;

            // Image + text measured as one block and centered in the button.
            TextFormatFlags textFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left;
            Size textSize = TextRenderer.MeasureText(g, Text, Font, Size.Empty, textFlags);
            Image image = Image;
            int imageWidth = image?.Width ?? 0;
            int gap = (image != null && Text.Length > 0) ? ImageTextGap : 0;
            int contentWidth = imageWidth + gap + textSize.Width;
            int x = Math.Max(Padding.Left, (Width - contentWidth) / 2);
            int pressOffset = _pressed ? 1 : 0;

            if (image != null)
            {
                int y = ((Height - image.Height) / 2) + pressOffset;
                g.DrawImage(Enabled ? image : _GetDisabledImage(image), x, y, image.Width, image.Height);
                x += imageWidth + gap;
            }

            Rectangle textBounds = new Rectangle(x, pressOffset, Math.Max(0, Width - x - Padding.Right), Height);
            TextRenderer.DrawText(g, Text, Font, textBounds,
                Enabled ? ForeColor : StorageRackPalette.Invalid, textFlags | TextFormatFlags.EndEllipsis);
        }

        private Image _GetDisabledImage(Image image)
        {
            if (!ReferenceEquals(image, _disabledImageSource))
            {
                _disabledImage?.Dispose();
                _disabledImage = ToolStripRenderer.CreateDisabledImage(image);
                _disabledImageSource = image;
            }
            return _disabledImage;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _disabledImage?.Dispose();
                _disabledImage = null;
            }
            base.Dispose(disposing);
        }
    }
}
