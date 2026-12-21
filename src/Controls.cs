using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StarRailTimeStop
{
    internal enum ButtonKind
    {
        RowEdit,
        Secondary
    }

    internal sealed class StyledButton : Button
    {
        private readonly ButtonKind kind;
        private readonly int cornerRadius;
        private bool hovered;
        private bool pressed;
        private Color cornerColor;

        public StyledButton(ButtonKind kind, int cornerRadius)
        {
            this.kind = kind;
            this.cornerRadius = cornerRadius;
            cornerColor = Theme.CardBg;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
            Font = Theme.FontButton;
            ForeColor = Theme.TextPrimary;
            BackColor = Theme.CardBg;
        }

        public void SetCornerColor(Color color)
        {
            if (cornerColor == color)
            {
                return;
            }
            cornerColor = color;
            BackColor = color;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = Theme.RoundRect(new Rectangle(0, 0, Width, Height), cornerRadius))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                pressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(cornerColor);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill;
            Color border;
            Color textColor;
            bool gradientFill = false;

            if (kind == ButtonKind.RowEdit)
            {
                if (pressed)
                {
                    fill = Color.FromArgb(101, 80, 180);
                    border = Theme.AccentSoft;
                    textColor = Color.White;
                }
                else if (hovered)
                {
                    fill = Theme.AccentDeep;
                    border = Theme.AccentSoft;
                    textColor = Color.White;
                    gradientFill = true;
                }
                else
                {
                    fill = Theme.ChipBg;
                    border = Theme.KeyBorder;
                    textColor = Color.FromArgb(217, 200, 245);
                }
            }
            else
            {
                if (pressed)
                {
                    fill = Color.FromArgb(42, 33, 59);
                    border = Theme.Accent;
                    textColor = Theme.TextPrimary;
                }
                else if (hovered)
                {
                    fill = Color.FromArgb(52, 39, 74);
                    border = Theme.AccentDeep;
                    textColor = Theme.TextPrimary;
                }
                else
                {
                    fill = Theme.WaitingBg;
                    border = Theme.WaitingBorder;
                    textColor = Color.FromArgb(215, 199, 238);
                }
            }

            if (gradientFill)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(0, 0, Width, Height), Color.FromArgb(124, 99, 214), Color.FromArgb(155, 138, 224), LinearGradientMode.Horizontal))
                {
                    Theme.FillRoundRect(g, rect, cornerRadius, brush);
                }
            }
            else
            {
                Theme.FillRoundRect(g, rect, cornerRadius, fill);
            }

            Theme.DrawRoundRect(g, rect, cornerRadius, border, 1f);

            if (Focused)
            {
                RectangleF focusRect = new RectangleF(3f, 3f, Width - 6f, Height - 6f);
                Theme.DrawRoundRect(g, focusRect, Math.Max(1f, cornerRadius - 3f), Theme.Gold, 1f);
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(0, 0, Width, Height),
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class ThemeCheckBox : CheckBox
    {
        private bool hovered;

        public ThemeCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
            Font = Theme.FontCaption;
            BackColor = Theme.BgBottom;
            ForeColor = Theme.TextSecondary;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            float boxSize = 17f;
            RectangleF box = new RectangleF(1.5f, (Height - boxSize) / 2f - 0.5f, boxSize, boxSize);
            if (Checked)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(box.X - 1f, box.Y - 1f, box.Width + 2f, box.Height + 2f), Theme.AccentDeep, Theme.Accent, LinearGradientMode.Horizontal))
                {
                    Theme.FillRoundRect(g, box, 4.5f, brush);
                }
                Theme.DrawRoundRect(g, box, 4.5f, Theme.AccentSoft, 1f);
                using (Pen check = new Pen(Color.FromArgb(250, 245, 255), 2f))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    g.DrawLines(check, new PointF[]
                    {
                        new PointF(box.X + 4.2f, box.Y + 8.8f),
                        new PointF(box.X + 7.2f, box.Y + 11.8f),
                        new PointF(box.X + 13f, box.Y + 5.2f)
                    });
                }
            }
            else
            {
                Theme.FillRoundRect(g, box, 4.5f, hovered ? Theme.CardHover : Theme.KeyBgBottom);
                Theme.DrawRoundRect(g, box, 4.5f, hovered ? Theme.AccentSoft : Theme.KeyBorder, 1f);
            }

            if (Focused)
            {
                Theme.DrawRoundRect(g, new RectangleF(0.5f, 2.5f, Width - 1f, Height - 5f), 5f, Color.FromArgb(150, Theme.Gold), 1f);
            }

            Color textColor = (Checked || hovered) ? Theme.TextPrimary : Theme.TextSecondary;
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                new Rectangle(26, 0, Width - 26, Height),
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    internal sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.CardBg;
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = Theme.RoundRect(new Rectangle(0, 0, Width, Height), 14f))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null)
                {
                    old.Dispose();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            using (GraphicsPath borderPath = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 14f))
            using (Pen borderPen = new Pen(Theme.CardBorder, 1f))
            {
                g.DrawPath(borderPen, borderPath);
            }

            TextRenderer.DrawText(g, "功能", Theme.FontHeader, new Rectangle(55, 7, 170, 24), Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, "手柄输出", Theme.FontHeader, new Rectangle(244, 7, 66, 24), Theme.TextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, "当前按键", Theme.FontHeader, new Rectangle(326, 7, 170, 24), Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            using (Pen separator = new Pen(Theme.Divider, 1f))
            {
                g.DrawLine(separator, 12, 36, Width - 12, 36);
            }
        }
    }

    internal sealed class MappingRow : Control
    {
        private readonly int rowIndex;
        private readonly string title;
        private readonly string outputName;
        private readonly StyledButton editButton;
        private string keyText;
        private bool hovered;

        public event EventHandler EditClicked;

        public MappingRow(int rowIndex, string title, string outputName, string keyText)
        {
            this.rowIndex = rowIndex;
            this.title = title;
            this.outputName = outputName;
            this.keyText = keyText;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.CardBg;
            TabStop = false;

            editButton = new StyledButton(ButtonKind.RowEdit, 8);
            editButton.Text = "修改";
            editButton.Font = Theme.FontButtonSmall;
            editButton.Size = new Size(72, 32);
            editButton.TabIndex = rowIndex;
            editButton.AccessibleName = "修改 " + title;
            editButton.Click += delegate
            {
                EventHandler handler = EditClicked;
                if (handler != null)
                {
                    handler(this, EventArgs.Empty);
                }
            };
            editButton.MouseEnter += delegate { SetHover(true); };
            editButton.MouseLeave += delegate { SetHover(false); };
            Controls.Add(editButton);

            MouseEnter += delegate { SetHover(true); };
            MouseLeave += delegate { SetHover(false); };
        }

        public string KeyText
        {
            get { return keyText; }
            set
            {
                keyText = value;
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            editButton.Location = new Point(Width - editButton.Width, (Height - editButton.Height) / 2);
        }

        private void SetHover(bool value)
        {
            if (hovered == value)
            {
                return;
            }
            hovered = value;
            editButton.SetCornerColor(value ? Theme.CardHover : Theme.CardBg);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            if (hovered)
            {
                RectangleF hoverRect = new RectangleF(0.5f, 1.5f, Width - 1f, Height - 3f);
                Theme.FillRoundRect(g, hoverRect, 10f, Theme.CardHover);
                Theme.DrawRoundRect(g, hoverRect, 10f, Color.FromArgb(76, 59, 107), 1f);
            }
            else if (rowIndex < MappingConfig.RowCount - 1)
            {
                using (Pen separator = new Pen(Theme.RowSeparator, 1f))
                {
                    g.DrawLine(separator, 43, Height - 1, Width - 4, Height - 1);
                }
            }

            int editX = Width - editButton.Width;
            int keyX = editX - 12 - 170;
            int outX = keyX - 16 - 66;

            RectangleF badgeRect = new RectangleF(7f, (Height - 26f) / 2f, 26f, 26f);
            if (rowIndex == 0)
            {
                Theme.FillRoundRect(g, badgeRect, 13f, Color.FromArgb(50, 38, 70));
                Theme.DrawRoundRect(g, badgeRect, 13f, Theme.AccentDeep, 1f);
                Theme.DrawStar(g, 20f, Height / 2f, 6.4f, Theme.Gold);
            }
            else
            {
                Theme.FillRoundRect(g, badgeRect, 13f, Color.FromArgb(44, 33, 65));
                Theme.DrawRoundRect(g, badgeRect, 13f, Color.FromArgb(90, 71, 128), 1f);
                TextRenderer.DrawText(
                    g,
                    rowIndex.ToString(),
                    Theme.FontBadge,
                    Rectangle.Round(badgeRect),
                    Color.FromArgb(231, 216, 245),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }

            Font titleFont = rowIndex == 0 ? Theme.FontRowBold : Theme.FontRow;
            Rectangle titleRect = new Rectangle(43, 0, outX - 10 - 43, Height);
            TextRenderer.DrawText(
                g,
                title,
                titleFont,
                titleRect,
                Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            RectangleF chipRect = new RectangleF(outX, (Height - 28f) / 2f, 66f, 28f);
            if (rowIndex == 0)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(chipRect.X - 1f, chipRect.Y - 1f, chipRect.Width + 2f, chipRect.Height + 2f), Color.FromArgb(124, 99, 214), Color.FromArgb(155, 138, 224), LinearGradientMode.Horizontal))
                {
                    Theme.FillRoundRect(g, chipRect, 14f, brush);
                }
                Theme.DrawRoundRect(g, chipRect, 14f, Color.FromArgb(196, 180, 245), 1f);
            }
            else
            {
                Theme.FillRoundRect(g, chipRect, 14f, Theme.ChipBg);
                Theme.DrawRoundRect(g, chipRect, 14f, Theme.ChipBorder, 1f);
            }
            Color chipText = rowIndex == 0 ? Color.White : Color.FromArgb(220, 205, 246);
            TextRenderer.DrawText(
                g,
                outputName,
                Theme.FontChip,
                Rectangle.Round(chipRect),
                chipText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            RectangleF keyRect = new RectangleF(keyX, (Height - 32f) / 2f, 170f, 32f);
            using (LinearGradientBrush keyBrush = new LinearGradientBrush(new RectangleF(keyRect.X, keyRect.Y, keyRect.Width, keyRect.Height), Theme.KeyBgTop, Theme.KeyBgBottom, LinearGradientMode.Vertical))
            {
                Theme.FillRoundRect(g, keyRect, 8f, keyBrush);
            }
            Theme.DrawRoundRect(g, keyRect, 8f, Theme.KeyBorder, 1f);
            using (Pen highlight = new Pen(Color.FromArgb(54, 167, 142, 224), 1f))
            {
                g.DrawLine(highlight, keyRect.X + 10f, keyRect.Y + 2.5f, keyRect.Right - 10f, keyRect.Y + 2.5f);
            }
            TextRenderer.DrawText(
                g,
                keyText,
                Theme.FontKey,
                Rectangle.Round(keyRect),
                Theme.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
