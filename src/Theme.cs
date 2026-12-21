using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StarRailTimeStop
{
    internal static class Theme
    {
        public static readonly Color BgTop = Color.FromArgb(23, 19, 29);
        public static readonly Color BgBottom = Color.FromArgb(32, 25, 44);
        public static readonly Color CardBg = Color.FromArgb(33, 26, 45);
        public static readonly Color CardHover = Color.FromArgb(47, 36, 68);
        public static readonly Color CardBorder = Color.FromArgb(70, 55, 95);
        public static readonly Color Divider = Color.FromArgb(46, 36, 66);
        public static readonly Color RowSeparator = Color.FromArgb(45, 35, 64);
        public static readonly Color TextPrimary = Color.FromArgb(244, 236, 252);
        public static readonly Color TextSecondary = Color.FromArgb(180, 159, 187);
        public static readonly Color TextMuted = Color.FromArgb(140, 122, 160);
        public static readonly Color TextDim = Color.FromArgb(110, 94, 132);
        public static readonly Color Accent = Color.FromArgb(155, 138, 224);
        public static readonly Color AccentDeep = Color.FromArgb(124, 99, 214);
        public static readonly Color AccentSoft = Color.FromArgb(185, 166, 240);
        public static readonly Color Gold = Color.FromArgb(231, 201, 138);
        public static readonly Color GoldSoft = Color.FromArgb(240, 220, 168);
        public static readonly Color KeyBgTop = Color.FromArgb(44, 34, 62);
        public static readonly Color KeyBgBottom = Color.FromArgb(35, 27, 50);
        public static readonly Color KeyBorder = Color.FromArgb(90, 72, 122);
        public static readonly Color ChipBg = Color.FromArgb(42, 32, 59);
        public static readonly Color ChipBorder = Color.FromArgb(93, 73, 133);
        public static readonly Color WaitingBg = Color.FromArgb(38, 30, 53);
        public static readonly Color WaitingBorder = Color.FromArgb(69, 54, 95);
        public static readonly Color ErrorText = Color.FromArgb(255, 154, 168);
        public static readonly Color ErrorBg = Color.FromArgb(58, 34, 40);
        public static readonly Color ErrorBorder = Color.FromArgb(142, 68, 80);

        public static readonly Font FontBase = new Font("Microsoft YaHei UI", 9F);
        public static readonly Font FontTitle = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold);
        public static readonly Font FontSubtitle = new Font("Microsoft YaHei UI", 9F);
        public static readonly Font FontCaption = new Font("Microsoft YaHei UI", 8.8F);
        public static readonly Font FontRow = new Font("Microsoft YaHei UI", 9.5F);
        public static readonly Font FontRowBold = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        public static readonly Font FontSmall = new Font("Microsoft YaHei UI", 8.3F);
        public static readonly Font FontChip = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Bold);
        public static readonly Font FontKey = new Font("Microsoft YaHei UI", 8.8F, FontStyle.Bold);
        public static readonly Font FontButton = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        public static readonly Font FontButtonSmall = new Font("Microsoft YaHei UI", 8.6F, FontStyle.Bold);
        public static readonly Font FontHeader = new Font("Microsoft YaHei UI", 8.2F);
        public static readonly Font FontBadge = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        public static readonly Font FontDialogTitle = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        public static readonly Font FontDialogPrompt = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        public static readonly Font FontKeycapSmall = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);

        public static GraphicsPath RoundRect(RectangleF rect, float radius)
        {
            float diameter = radius * 2f;
            if (diameter > rect.Width)
            {
                diameter = rect.Width;
            }
            if (diameter > rect.Height)
            {
                diameter = rect.Height;
            }

            GraphicsPath path = new GraphicsPath();
            if (diameter <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.AddArc(rect.X, rect.Y, diameter, diameter, 180f, 90f);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270f, 90f);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRoundRect(Graphics g, RectangleF rect, float radius, Color color)
        {
            using (GraphicsPath path = RoundRect(rect, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        public static void FillRoundRect(Graphics g, RectangleF rect, float radius, Brush brush)
        {
            using (GraphicsPath path = RoundRect(rect, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRoundRect(Graphics g, RectangleF rect, float radius, Color color, float width)
        {
            using (GraphicsPath path = RoundRect(rect, radius))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, path);
            }
        }

        public static void DrawStar(Graphics g, float cx, float cy, float radius, Color color)
        {
            float inner = radius * 0.28f;
            PointF[] points = new PointF[]
            {
                new PointF(cx, cy - radius),
                new PointF(cx + inner, cy - inner),
                new PointF(cx + radius, cy),
                new PointF(cx + inner, cy + inner),
                new PointF(cx, cy + radius),
                new PointF(cx - inner, cy + inner),
                new PointF(cx - radius, cy),
                new PointF(cx - inner, cy - inner)
            };
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPolygon(brush, points);
            }
        }

        public static void DrawGlow(Graphics g, float x, float y, float size, Color color)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(x, y, size, size);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = color;
                    brush.SurroundColors = new Color[] { Color.FromArgb(0, color.R, color.G, color.B) };
                    g.FillPath(brush, path);
                }
            }
        }

        public static void DrawBackdrop(Graphics g, Rectangle bounds)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush background = new LinearGradientBrush(bounds, BgTop, BgBottom, 55f))
            {
                g.FillRectangle(background, bounds);
            }

            DrawGlow(g, bounds.Width - 70f, -50f, 300f, Color.FromArgb(48, 124, 99, 214));
            DrawGlow(g, -70f, bounds.Height - 40f, 280f, Color.FromArgb(34, 101, 84, 155));

            Random random = new Random(83);
            using (SolidBrush dot = new SolidBrush(Color.FromArgb(40, 217, 200, 245)))
            {
                for (int i = 0; i < 48; i++)
                {
                    float x = (float)random.NextDouble() * bounds.Width;
                    float y = (float)random.NextDouble() * bounds.Height;
                    float size = 1f + (float)random.NextDouble() * 1.3f;
                    int alpha = 24 + random.Next(46);
                    dot.Color = Color.FromArgb(alpha, 217, 200, 245);
                    g.FillEllipse(dot, x, y, size, size);
                }
            }

            float[][] stars = new float[][]
            {
                new float[] { 0.92f, 0.12f, 4.5f, 90f },
                new float[] { 0.06f, 0.42f, 3.2f, 55f },
                new float[] { 0.85f, 0.78f, 3.6f, 48f },
                new float[] { 0.98f, 0.58f, 2.6f, 55f },
                new float[] { 0.50f, 0.04f, 2.4f, 40f },
                new float[] { 0.35f, 0.95f, 2.8f, 50f }
            };
            for (int i = 0; i < stars.Length; i++)
            {
                Color color = (i % 2 == 0)
                    ? Color.FromArgb((int)stars[i][3], Gold)
                    : Color.FromArgb((int)stars[i][3], AccentSoft);
                DrawStar(g, stars[i][0] * bounds.Width, stars[i][1] * bounds.Height, stars[i][2], color);
            }
        }

        public static Bitmap LoadBitmap(string resourceName)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                return null;
            }

            try
            {
                using (Bitmap source = new Bitmap(stream))
                {
                    return new Bitmap(source);
                }
            }
            finally
            {
                stream.Dispose();
            }
        }

        public static Icon LoadIcon(string resourceName)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                return null;
            }

            try
            {
                using (Icon source = new Icon(stream))
                {
                    return (Icon)source.Clone();
                }
            }
            finally
            {
                stream.Dispose();
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void EnableDarkTitleBar(Form form)
        {
            if (!form.IsHandleCreated)
            {
                return;
            }

            int enabled = 1;
            int result = DwmSetWindowAttribute(form.Handle, 20, ref enabled, 4);
            if (result != 0)
            {
                DwmSetWindowAttribute(form.Handle, 19, ref enabled, 4);
            }
        }
    }
}
