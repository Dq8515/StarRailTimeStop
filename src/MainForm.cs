using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace StarRailTimeStop
{
    internal sealed class MainForm : Form
    {
        private static readonly string[] RowNames = new string[]
        {
            "开启大招选择（按住）",
            "角色 1 终结技",
            "角色 2 终结技",
            "角色 3 终结技",
            "角色 4 终结技"
        };

        private static readonly string[] OutputNames = new string[] { "LT", "X", "Y", "A", "B" };

        private readonly string configPath;
        private readonly MappingConfig config;
        private readonly MappingRow[] rowControls = new MappingRow[MappingConfig.RowCount];
        private readonly Bitmap hertaBitmap;
        private StyledButton resetButton;
        private VirtualPad pad;
        private MappingEngine engine;
        private InputHook hook;
        private Timer foregroundTimer;
        private CaptureDialog captureDialog;
        private IntPtr lastForegroundWindow;
        private bool lastForegroundMatch;
        private bool gameForeground;
        private bool errorShown;
        private string runtimeError;

        public MainForm()
        {
            configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mapping.ini");
            config = MappingConfig.Load(configPath);
            hertaBitmap = Theme.LoadBitmap("StarRailTimeStop.herta.png");
            Icon appIcon = Theme.LoadIcon("StarRailTimeStop.herta.ico");
            if (appIcon != null)
            {
                Icon = appIcon;
            }

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BuildUi();

            VirtualPad createdPad = null;
            InputHook createdHook = null;
            try
            {
                createdPad = new VirtualPad();
                MappingEngine createdEngine = new MappingEngine(createdPad);
                createdEngine.SetKeys(config.Keys);
                createdHook = new InputHook(OnInput);
                pad = createdPad;
                engine = createdEngine;
                hook = createdHook;
            }
            catch
            {
                if (createdHook != null)
                {
                    createdHook.Dispose();
                }
                if (createdPad != null)
                {
                    createdPad.Dispose();
                }
                throw;
            }

            foregroundTimer = new Timer();
            foregroundTimer.Interval = 100;
            foregroundTimer.Tick += OnForegroundTimerTick;
            foregroundTimer.Start();

            UpdateKeyLabels();
            RefreshForeground();
            UpdateStatus();
        }

        private void BuildUi()
        {
            Text = "崩铁时停";
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = Theme.FontBase;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.BgTop;

            CardPanel card = new CardPanel();
            card.Location = new Point(24, 138);
            card.Size = new Size(592, 306);
            card.TabIndex = 0;

            for (int row = 0; row < MappingConfig.RowCount; row++)
            {
                MappingRow rowControl = new MappingRow(row, RowNames[row], OutputNames[row], KeyCatalog.DisplayName(config.Keys[row]));
                rowControl.Location = new Point(12, 38 + row * 52);
                rowControl.Size = new Size(568, 52);
                rowControl.TabIndex = row;
                int capturedRow = row;
                rowControl.EditClicked += delegate { OnEditRow(capturedRow); };
                rowControls[row] = rowControl;
                card.Controls.Add(rowControl);
            }
            Controls.Add(card);

            resetButton = new StyledButton(ButtonKind.Secondary, 9);
            resetButton.Text = "恢复默认";
            resetButton.Font = Theme.FontButton;
            resetButton.Size = new Size(116, 36);
            resetButton.Location = new Point(24, 484);
            resetButton.TabIndex = 1;
            resetButton.AccessibleName = "恢复默认映射";
            resetButton.SetCornerColor(Theme.BgBottom);
            resetButton.Click += OnResetClick;
            Controls.Add(resetButton);

            ClientSize = new Size(640, 548);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.EnableDarkTitleBar(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Theme.EnableDarkTitleBar(this);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.DrawBackdrop(g, ClientRectangle);
            DrawHeader(g);
            DrawDividerAndText(g);
        }

        private void DrawHeader(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Theme.DrawGlow(g, 16f, 12f, 80f, Color.FromArgb(70, 124, 99, 214));
            if (hertaBitmap != null)
            {
                g.DrawImage(hertaBitmap, new Rectangle(24, 20, 64, 64));
            }
            else
            {
                Theme.FillRoundRect(g, new RectangleF(24f, 20f, 64f, 64f), 32f, Theme.AccentDeep);
                Theme.DrawStar(g, 56f, 52f, 16f, Theme.Gold);
            }

            using (Pen ring = new Pen(Color.FromArgb(170, 139, 116, 210), 1.6f))
            {
                g.DrawEllipse(ring, 22.5f, 18.5f, 67f, 67f);
            }
            using (Pen outer = new Pen(Color.FromArgb(50, 139, 116, 210), 1f))
            {
                g.DrawEllipse(outer, 19.5f, 15.5f, 73f, 73f);
            }
            Theme.DrawStar(g, 86f, 76f, 5.8f, Theme.Gold);
            Theme.DrawStar(g, 26f, 22f, 2.8f, Color.FromArgb(190, 240, 220, 168));

            TextRenderer.DrawText(
                g,
                "崩铁时停",
                Theme.FontTitle,
                new Rectangle(104, 34, 330, 36),
                Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            Rectangle pill = new Rectangle(ClientSize.Width - 24 - 152, 36, 152, 32);
            if (runtimeError != null)
            {
                Theme.FillRoundRect(g, pill, 16f, Theme.ErrorBg);
                Theme.DrawRoundRect(g, pill, 16f, Theme.ErrorBorder, 1f);
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(232, 120, 134)))
                {
                    g.FillEllipse(dot, pill.X + 14f, pill.Y + 12f, 8f, 8f);
                }
                TextRenderer.DrawText(
                    g,
                    "运行出错",
                    Theme.FontSubtitle,
                    new Rectangle(pill.X + 30, pill.Y, pill.Width - 38, pill.Height),
                    Color.FromArgb(255, 201, 208),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
            else if (gameForeground)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(pill.X, pill.Y, pill.Width, pill.Height), Color.FromArgb(77, 58, 133), Color.FromArgb(107, 84, 181), LinearGradientMode.Horizontal))
                {
                    Theme.FillRoundRect(g, pill, 16f, brush);
                }
                Theme.DrawRoundRect(g, pill, 16f, Theme.AccentSoft, 1f);
                Theme.DrawStar(g, pill.X + 18f, pill.Y + pill.Height / 2f, 5.2f, Theme.GoldSoft);
                TextRenderer.DrawText(
                    g,
                    "映射已生效",
                    Theme.FontSubtitle,
                    new Rectangle(pill.X + 30, pill.Y, pill.Width - 38, pill.Height),
                    Color.FromArgb(250, 245, 255),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
            else
            {
                Theme.FillRoundRect(g, pill, 16f, Theme.WaitingBg);
                Theme.DrawRoundRect(g, pill, 16f, Theme.WaitingBorder, 1f);
                using (Pen dotPen = new Pen(Color.FromArgb(154, 138, 180), 1.5f))
                {
                    g.DrawEllipse(dotPen, pill.X + 14.5f, pill.Y + pill.Height / 2f - 3.5f, 7f, 7f);
                }
                TextRenderer.DrawText(
                    g,
                    "等待崩铁窗口",
                    Theme.FontSubtitle,
                    new Rectangle(pill.X + 30, pill.Y, pill.Width - 38, pill.Height),
                    Theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        private void DrawDividerAndText(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen line = new Pen(Theme.Divider, 1f))
            {
                g.DrawLine(line, 24, 98, ClientSize.Width - 24, 98);
            }
            using (LinearGradientBrush accent = new LinearGradientBrush(new Rectangle(24, 97, 84, 3), Theme.AccentDeep, Theme.Gold, LinearGradientMode.Horizontal))
            {
                g.FillRectangle(accent, 24, 97, 84, 2);
            }

            Theme.DrawStar(g, 29f, 117f, 4.8f, Color.FromArgb(220, Theme.Gold));
            TextRenderer.DrawText(
                g,
                "仅在《崩坏：星穹铁道》窗口位于前台时生效。",
                Theme.FontCaption,
                new Rectangle(42, 105, 570, 24),
                Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            string hintText = runtimeError != null
                ? ("出错：" + runtimeError)
                : "点击「修改」后按下新按键，按 Esc 取消；手柄输出固定为 LT、X、Y、A、B。";
            Color hintColor = runtimeError != null ? Theme.ErrorText : Theme.TextMuted;
            TextRenderer.DrawText(
                g,
                hintText,
                Theme.FontSmall,
                new Rectangle(28, 456, 584, 22),
                hintColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(
                g,
                "修改会自动保存到 mapping.ini",
                Theme.FontSmall,
                new Rectangle(ClientSize.Width - 24 - 260, 492, 260, 20),
                Theme.TextDim,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        private void UpdateKeyLabels()
        {
            for (int i = 0; i < MappingConfig.RowCount; i++)
            {
                rowControls[i].KeyText = KeyCatalog.DisplayName(config.Keys[i]);
            }
        }

        private void OnForegroundTimerTick(object sender, EventArgs e)
        {
            RefreshForeground();
        }

        private void RefreshForeground()
        {
            bool foreground = IsStarRailForeground();
            if (foreground == gameForeground)
            {
                return;
            }

            gameForeground = foreground;
            if (engine != null)
            {
                try
                {
                    engine.SetForeground(foreground);
                }
                catch (Exception ex)
                {
                    ShowRuntimeError(ex);
                }
            }
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            Invalidate();
        }

        private bool OnInput(int code, bool down)
        {
            if (captureDialog != null)
            {
                if (down)
                {
                    captureDialog.Submit(code);
                    return true;
                }
                return false;
            }

            try
            {
                RefreshForeground();
                return engine.ProcessInput(code, down);
            }
            catch (Exception ex)
            {
                ShowRuntimeError(ex);
                return false;
            }
        }

        private void ShowRuntimeError(Exception ex)
        {
            runtimeError = ex.Message;
            Invalidate();
            if (!errorShown)
            {
                errorShown = true;
                if (IsHandleCreated)
                {
                    BeginInvoke(new Action(delegate
                    {
                        MessageBox.Show(this, ex.Message, "崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
            }
        }

        private void OnEditRow(int row)
        {
            int newKey;
            using (CaptureDialog dialog = new CaptureDialog(Font, RowNames[row], OutputNames[row]))
            {
                captureDialog = dialog;
                try
                {
                    dialog.ShowDialog(this);
                }
                finally
                {
                    captureDialog = null;
                }
                newKey = dialog.ResultKey;
            }

            if (newKey == 0)
            {
                return;
            }

            int oldKey = config.Keys[row];
            if (!config.TrySetKey(row, newKey))
            {
                MessageBox.Show(this, "这个按键已经被其他操作使用，请换一个。", "崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                config.Save(configPath);
            }
            catch (Exception ex)
            {
                config.Keys[row] = oldKey;
                MessageBox.Show(this, "保存配置失败：" + ex.Message, "崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            UpdateKeyLabels();
            try
            {
                engine.SetKeys(config.Keys);
                runtimeError = null;
                UpdateStatus();
            }
            catch (Exception ex)
            {
                ShowRuntimeError(ex);
            }
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            int[] oldKeys = (int[])config.Keys.Clone();
            config.ResetDefaults();
            try
            {
                config.Save(configPath);
            }
            catch (Exception ex)
            {
                Array.Copy(oldKeys, config.Keys, oldKeys.Length);
                MessageBox.Show(this, "保存配置失败：" + ex.Message, "崩铁时停", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            UpdateKeyLabels();
            try
            {
                engine.SetKeys(config.Keys);
                runtimeError = null;
                UpdateStatus();
            }
            catch (Exception ex)
            {
                ShowRuntimeError(ex);
            }
        }

        private bool IsStarRailForeground()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == lastForegroundWindow)
            {
                return lastForegroundMatch;
            }

            lastForegroundWindow = hwnd;
            bool match = false;
            if (hwnd != IntPtr.Zero)
            {
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid != 0)
                {
                    IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                    if (process != IntPtr.Zero)
                    {
                        try
                        {
                            StringBuilder buffer = new StringBuilder(1024);
                            int size = buffer.Capacity;
                            if (QueryFullProcessImageName(process, 0, buffer, ref size))
                            {
                                string fileName = Path.GetFileName(buffer.ToString());
                                match = string.Equals(fileName, "StarRail.exe", StringComparison.OrdinalIgnoreCase);
                            }
                        }
                        finally
                        {
                            CloseHandle(process);
                        }
                    }
                }
            }

            lastForegroundMatch = match;
            return match;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (foregroundTimer != null)
            {
                foregroundTimer.Stop();
                foregroundTimer.Dispose();
                foregroundTimer = null;
            }
            if (hook != null)
            {
                hook.Dispose();
                hook = null;
            }
            if (pad != null)
            {
                pad.Dispose();
                pad = null;
            }
            if (hertaBitmap != null)
            {
                hertaBitmap.Dispose();
            }
            base.OnFormClosed(e);
        }

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        private sealed class CaptureDialog : Form
        {
            public int ResultKey;
            private bool done;
            private readonly string rowTitle;
            private readonly string outputName;
            private readonly Bitmap hertaBitmap;
            private readonly Icon windowIcon;

            public CaptureDialog(Font baseFont, string rowTitle, string outputName)
            {
                this.rowTitle = rowTitle;
                this.outputName = outputName;

                Text = "修改按键";
                Font = Theme.FontBase;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                ControlBox = false;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(400, 172);
                BackColor = Theme.BgTop;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

                hertaBitmap = Theme.LoadBitmap("StarRailTimeStop.herta.png");
                windowIcon = Theme.LoadIcon("StarRailTimeStop.herta.ico");
                if (windowIcon != null)
                {
                    Icon = windowIcon;
                }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                Theme.EnableDarkTitleBar(this);
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                Theme.EnableDarkTitleBar(this);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                Theme.DrawBackdrop(g, ClientRectangle);

                Theme.DrawGlow(g, 16f, 14f, 60f, Color.FromArgb(64, 124, 99, 214));
                if (hertaBitmap != null)
                {
                    g.DrawImage(hertaBitmap, new Rectangle(24, 22, 44, 44));
                }
                using (Pen ring = new Pen(Color.FromArgb(170, 139, 116, 210), 1.4f))
                {
                    g.DrawEllipse(ring, 22.5f, 20.5f, 47f, 47f);
                }
                Theme.DrawStar(g, 68f, 62f, 4f, Theme.Gold);

                TextRenderer.DrawText(
                    g,
                    "修改按键",
                    Theme.FontDialogTitle,
                    new Rectangle(84, 16, 280, 32),
                    Theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

                string context = "为「" + rowTitle + "」设置按键（输出 " + outputName + "）";
                TextRenderer.DrawText(
                    g,
                    context,
                    Theme.FontCaption,
                    new Rectangle(86, 48, 296, 22),
                    Color.FromArgb(200, 182, 224),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

                RectangleF promptRect = new RectangleF(24.5f, 84.5f, 351f, 43f);
                Theme.FillRoundRect(g, promptRect, 10f, Theme.ChipBg);
                Theme.DrawRoundRect(g, promptRect, 10f, Theme.ChipBorder, 1f);
                TextRenderer.DrawText(
                    g,
                    "请按下新的键盘键或鼠标键",
                    Theme.FontDialogPrompt,
                    new Rectangle(24, 84, 352, 44),
                    Theme.TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

                RectangleF escRect = new RectangleF(161.5f, 136.5f, 42f, 23f);
                Theme.FillRoundRect(g, escRect, 6f, Theme.KeyBgTop);
                Theme.DrawRoundRect(g, escRect, 6f, Theme.KeyBorder, 1f);
                TextRenderer.DrawText(
                    g,
                    "Esc",
                    Theme.FontKeycapSmall,
                    new Rectangle(161, 136, 43, 24),
                    Theme.TextPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                TextRenderer.DrawText(
                    g,
                    "取消",
                    Theme.FontCaption,
                    new Rectangle(209, 136, 34, 24),
                    Theme.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }

            protected override void OnFormClosed(FormClosedEventArgs e)
            {
                if (hertaBitmap != null)
                {
                    hertaBitmap.Dispose();
                }
                if (windowIcon != null)
                {
                    windowIcon.Dispose();
                }
                base.OnFormClosed(e);
            }

            public void Submit(int code)
            {
                if (done)
                {
                    return;
                }
                done = true;
                ResultKey = code == KeyCatalog.Esc ? 0 : code;
                Close();
            }
        }
    }
}
