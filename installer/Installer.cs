using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace StarRailTimeStop
{
    internal enum InstallButtonKind
    {
        Primary,
        Secondary
    }

    internal sealed class InstallButton : Button
    {
        private readonly InstallButtonKind kind;
        private readonly int cornerRadius;
        private bool hovered;
        private bool pressed;
        private Color cornerColor;

        public InstallButton(InstallButtonKind kind, int cornerRadius)
        {
            this.kind = kind;
            this.cornerRadius = cornerRadius;
            cornerColor = Theme.BgBottom;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
            Font = Theme.FontButton;
            ForeColor = Theme.TextPrimary;
            BackColor = cornerColor;
        }

        public void SetCornerColor(Color color)
        {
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

            if (kind == InstallButtonKind.Primary)
            {
                if (pressed)
                {
                    fill = Color.FromArgb(101, 80, 180);
                    border = Theme.AccentSoft;
                    textColor = Color.White;
                }
                else if (hovered)
                {
                    fill = Color.FromArgb(142, 118, 232);
                    border = Theme.GoldSoft;
                    textColor = Color.White;
                }
                else
                {
                    fill = Theme.AccentDeep;
                    border = Theme.Accent;
                    textColor = Color.White;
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

            Theme.FillRoundRect(g, rect, cornerRadius, fill);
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

    internal sealed class InstallerForm : Form
    {
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\StarRailTimeStop";
        private const int CardX = 24;
        private const int CardY = 98;
        private const int CardWidth = 552;
        private const int CardHeight = 326;

        private readonly TextBox pathBox;
        private readonly CheckBox cbDesktop;
        private readonly CheckBox cbStartMenu;
        private readonly CheckBox cbDriver;
        private readonly CheckBox cbRun;
        private readonly InstallButton browseButton;
        private readonly InstallButton cancelButton;
        private readonly InstallButton installButton;
        private readonly Bitmap hertaBitmap;

        private bool driverInstalled;
        private bool installing;
        private bool completed;
        private int progress;
        private string statusText;
        private string installDir;
        private string installedExePath;

        public InstallerForm()
        {
            hertaBitmap = Theme.LoadBitmap("StarRailTimeStop.herta.png");
            Icon appIcon = Theme.LoadIcon("StarRailTimeStop.herta.ico");
            if (appIcon != null)
            {
                Icon = appIcon;
            }

            driverInstalled = IsViGEmBusInstalled();
            statusText = "准备安装";

            Text = "崩铁时停 安装程序";
            Font = Theme.FontBase;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(600, 542);
            BackColor = Theme.BgTop;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "StarRailTimeStop");
            pathBox = new TextBox();
            pathBox.Text = defaultDir;
            pathBox.Location = new Point(48, 136);
            pathBox.Size = new Size(430, 28);
            pathBox.Font = Theme.FontRow;
            pathBox.BackColor = Theme.KeyBgTop;
            pathBox.ForeColor = Theme.TextPrimary;
            pathBox.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(pathBox);

            browseButton = new InstallButton(InstallButtonKind.Secondary, 8);
            browseButton.Text = "浏览…";
            browseButton.Font = Theme.FontButtonSmall;
            browseButton.SetCornerColor(Theme.CardBg);
            browseButton.Location = new Point(486, 135);
            browseButton.Size = new Size(66, 30);
            browseButton.Click += OnBrowseClick;
            Controls.Add(browseButton);

            cbDesktop = new CheckBox();
            cbDesktop.Text = "创建桌面快捷方式";
            cbDesktop.Checked = true;
            cbDesktop.Location = new Point(46, 226);
            cbDesktop.Size = new Size(320, 24);
            cbDesktop.Font = Theme.FontRow;
            cbDesktop.BackColor = Theme.CardBg;
            cbDesktop.ForeColor = Theme.TextPrimary;
            cbDesktop.FlatStyle = FlatStyle.Flat;
            Controls.Add(cbDesktop);

            cbStartMenu = new CheckBox();
            cbStartMenu.Text = "创建开始菜单快捷方式";
            cbStartMenu.Checked = true;
            cbStartMenu.Location = new Point(46, 252);
            cbStartMenu.Size = new Size(320, 24);
            cbStartMenu.Font = Theme.FontRow;
            cbStartMenu.BackColor = Theme.CardBg;
            cbStartMenu.ForeColor = Theme.TextPrimary;
            cbStartMenu.FlatStyle = FlatStyle.Flat;
            Controls.Add(cbStartMenu);

            cbDriver = new CheckBox();
            cbDriver.Text = "安装 ViGEmBus 驱动（官方 1.22，需要管理员权限）";
            cbDriver.Checked = true;
            cbDriver.Location = new Point(46, 354);
            cbDriver.Size = new Size(506, 24);
            cbDriver.Font = Theme.FontRow;
            cbDriver.BackColor = Theme.CardBg;
            cbDriver.ForeColor = Theme.TextPrimary;
            cbDriver.FlatStyle = FlatStyle.Flat;
            cbDriver.Visible = !driverInstalled;
            Controls.Add(cbDriver);

            cbRun = new CheckBox();
            cbRun.Text = "立即运行崩铁时停";
            cbRun.Checked = true;
            cbRun.Location = new Point(24, 488);
            cbRun.Size = new Size(300, 24);
            cbRun.Font = Theme.FontRow;
            cbRun.BackColor = Theme.BgBottom;
            cbRun.ForeColor = Theme.TextPrimary;
            cbRun.FlatStyle = FlatStyle.Flat;
            cbRun.Visible = false;
            Controls.Add(cbRun);

            cancelButton = new InstallButton(InstallButtonKind.Secondary, 9);
            cancelButton.Text = "取消";
            cancelButton.Location = new Point(356, 482);
            cancelButton.Size = new Size(92, 36);
            cancelButton.Click += OnCancelClick;
            Controls.Add(cancelButton);

            installButton = new InstallButton(InstallButtonKind.Primary, 9);
            installButton.Text = "安装";
            installButton.Location = new Point(460, 482);
            installButton.Size = new Size(116, 36);
            installButton.Click += OnInstallClick;
            Controls.Add(installButton);

            AcceptButton = installButton;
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
            installButton.Focus();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.DrawBackdrop(g, ClientRectangle);

            if (hertaBitmap != null)
            {
                g.DrawImage(hertaBitmap, new Rectangle(24, 20, 56, 56));
            }
            else
            {
                Theme.FillRoundRect(g, new RectangleF(24f, 20f, 56f, 56f), 28f, Theme.AccentDeep);
                Theme.DrawStar(g, 52f, 48f, 14f, Theme.Gold);
            }
            using (Pen ring = new Pen(Color.FromArgb(170, 139, 116, 210), 1.5f))
            {
                g.DrawEllipse(ring, 22.5f, 18.5f, 59f, 59f);
            }
            using (Pen outer = new Pen(Color.FromArgb(50, 139, 116, 210), 1f))
            {
                g.DrawEllipse(outer, 19.5f, 15.5f, 65f, 65f);
            }
            Theme.DrawStar(g, 78f, 70f, 5.2f, Theme.Gold);
            Theme.DrawStar(g, 26f, 22f, 2.5f, Color.FromArgb(190, 240, 220, 168));

            TextRenderer.DrawText(
                g,
                "崩铁时停 安装程序",
                Theme.FontTitle,
                new Rectangle(96, 18, 420, 36),
                Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(
                g,
                "v" + BuildInfo.Version + " · 将手柄终结技时停映射到键鼠",
                Theme.FontSubtitle,
                new Rectangle(97, 54, 440, 22),
                Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            RectangleF card = new RectangleF(CardX + 0.5f, CardY + 0.5f, CardWidth - 1f, CardHeight - 1f);
            Theme.FillRoundRect(g, card, 14f, Theme.CardBg);
            Theme.DrawRoundRect(g, card, 14f, Theme.CardBorder, 1f);

            TextRenderer.DrawText(
                g,
                "安装位置",
                Theme.FontRowBold,
                new Rectangle(48, 110, 240, 22),
                Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(
                g,
                "每用户安装，不需要管理员权限；不会覆盖已有的 mapping.ini。",
                Theme.FontSmall,
                new Rectangle(48, 170, 504, 20),
                Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            using (Pen separator = new Pen(Theme.Divider, 1f))
            {
                g.DrawLine(separator, 48, 196, 552, 196);
                g.DrawLine(separator, 48, 286, 552, 286);
            }

            TextRenderer.DrawText(
                g,
                "快捷方式",
                Theme.FontRowBold,
                new Rectangle(48, 202, 240, 22),
                Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            string driverTitle = driverInstalled ? "ViGEmBus 驱动：已安装" : "ViGEmBus 驱动：未安装";
            Color driverColor = driverInstalled ? Theme.GoldSoft : Theme.Gold;
            using (SolidBrush dot = new SolidBrush(driverColor))
            {
                g.FillEllipse(dot, 48f, 303f, 8f, 8f);
            }
            TextRenderer.DrawText(
                g,
                driverTitle,
                Theme.FontRowBold,
                new Rectangle(64, 294, 440, 22),
                driverColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            string driverDetail = driverInstalled
                ? "已经检测到虚拟手柄驱动，不需要额外安装。"
                : "崩铁时停需要 ViGEmBus 才能创建虚拟 Xbox 手柄。安装时可以同时运行官方驱动安装程序。";
            TextRenderer.DrawText(
                g,
                driverDetail,
                Theme.FontSmall,
                new Rectangle(48, 316, 504, 38),
                Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak);
            if (driverInstalled)
            {
                TextRenderer.DrawText(
                    g,
                    "安装内容：主程序、ViGEmClient、卸载器和许可证文件。",
                    Theme.FontSmall,
                    new Rectangle(48, 366, 504, 20),
                    Theme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            TextRenderer.DrawText(
                g,
                statusText,
                Theme.FontSubtitle,
                new Rectangle(24, 438, 552, 22),
                completed ? Theme.GoldSoft : Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            RectangleF track = new RectangleF(24f, 466f, 552f, 10f);
            Theme.FillRoundRect(g, track, 5f, Theme.KeyBgTop);
            Theme.DrawRoundRect(g, track, 5f, Theme.WaitingBorder, 1f);
            if (progress > 0)
            {
                float width = Math.Max(10f, 552f * progress / 100f);
                if (width > 552f)
                {
                    width = 552f;
                }
                RectangleF fill = new RectangleF(24f, 466f, width, 10f);
                using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(24f, 466f, 552f, 10f), Theme.AccentDeep, Theme.Accent, LinearGradientMode.Horizontal))
                {
                    Theme.FillRoundRect(g, fill, 5f, brush);
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (installing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (hertaBitmap != null)
            {
                hertaBitmap.Dispose();
            }
            base.OnFormClosed(e);
        }

        private static bool IsViGEmBusInstalled()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ViGEmBus"))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择崩铁时停的安装位置";
                dialog.SelectedPath = pathBox.Text;
                dialog.ShowNewFolderButton = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    pathBox.Text = dialog.SelectedPath;
                }
            }
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            if (!installing)
            {
                Close();
            }
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            if (completed)
            {
                if (cbRun.Checked && !string.IsNullOrEmpty(installedExePath))
                {
                    try
                    {
                        ProcessStartInfo info = new ProcessStartInfo(installedExePath);
                        info.WorkingDirectory = installDir;
                        info.UseShellExecute = true;
                        Process.Start(info);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "启动崩铁时停失败：" + ex.Message, "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                Close();
                return;
            }

            string targetDir;
            if (!ValidateInstallDir(out targetDir))
            {
                return;
            }
            if (!ConfirmCloseRunningApp())
            {
                return;
            }

            SetInstalling(true);
            SetStatus("正在检查系统环境…");
            SetProgress(8);
            Application.DoEvents();

            if (!EnsureDriverStep())
            {
                SetInstalling(false);
                SetStatus("安装已取消");
                SetProgress(0);
                return;
            }

            try
            {
                SetStatus("正在复制程序文件…");
                SetProgress(38);
                Application.DoEvents();

                Directory.CreateDirectory(targetDir);
                string exePath = Path.Combine(targetDir, "StarRailTimeStop.exe");
                string uninstallerPath = Path.Combine(targetDir, "Uninstall.exe");
                WriteResource("payload.app", exePath);
                WriteResource("payload.vigemclient", Path.Combine(targetDir, "ViGEmClient.dll"));
                WriteResource("payload.uninstall", uninstallerPath);

                string licensesDir = Path.Combine(targetDir, "licenses");
                Directory.CreateDirectory(licensesDir);
                WriteResource("payload.license", Path.Combine(licensesDir, "LICENSE"));
                WriteResource("payload.notices", Path.Combine(licensesDir, "THIRD-PARTY-NOTICES.md"));
                WriteResource("payload.iconsource", Path.Combine(licensesDir, "icon-source.txt"));

                SetStatus("正在创建快捷方式…");
                SetProgress(72);
                Application.DoEvents();

                string shortcutWarning = null;
                if (cbDesktop.Checked)
                {
                    string desktopLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "崩铁时停.lnk");
                    if (!CreateShortcut(desktopLink, exePath, targetDir, "崩铁时停"))
                    {
                        shortcutWarning = "桌面快捷方式创建失败";
                    }
                }
                if (cbStartMenu.Checked)
                {
                    string startLink = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "崩铁时停.lnk");
                    if (!CreateShortcut(startLink, exePath, targetDir, "崩铁时停"))
                    {
                        shortcutWarning = string.IsNullOrEmpty(shortcutWarning) ? "开始菜单快捷方式创建失败" : shortcutWarning + "；开始菜单快捷方式创建失败";
                    }
                }

                SetStatus("正在写入卸载信息…");
                SetProgress(88);
                Application.DoEvents();
                WriteUninstallRegistry(targetDir, exePath, uninstallerPath);

                installDir = targetDir;
                installedExePath = exePath;
                completed = true;
                SetStatus("安装完成，点击「完成」退出安装程序。");
                SetProgress(100);
                cancelButton.Visible = false;
                cbRun.Visible = true;
                installButton.Text = "完成";
                SetInstalling(false);
                cbRun.Focus();

                if (!string.IsNullOrEmpty(shortcutWarning))
                {
                    MessageBox.Show(this, shortcutWarning + "，但程序已成功安装。", "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                SetInstalling(false);
                SetStatus("安装失败");
                SetProgress(0);
                MessageBox.Show(this, "安装失败：\r\n" + ex.Message, "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInstallDir(out string targetDir)
        {
            targetDir = null;
            string value = pathBox.Text.Trim().Trim('"');
            if (string.IsNullOrEmpty(value))
            {
                MessageBox.Show(this, "请填写安装位置。", "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            try
            {
                value = Path.GetFullPath(value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "安装位置无效：" + ex.Message, "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            string root = Path.GetPathRoot(value);
            if (string.Equals(value.TrimEnd(Path.DirectorySeparatorChar), root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "不能安装到磁盘根目录，请选择其他文件夹。", "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            if (Directory.Exists(value))
            {
                string[] entries = Directory.GetFileSystemEntries(value);
                bool existingInstall = File.Exists(Path.Combine(value, "StarRailTimeStop.exe")) || File.Exists(Path.Combine(value, "Uninstall.exe"));
                if (entries.Length > 0 && !existingInstall)
                {
                    MessageBox.Show(this, "目标文件夹不是空的，请选择空文件夹或其他位置。", "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
            }

            targetDir = value;
            pathBox.Text = value;
            return true;
        }

        private bool ConfirmCloseRunningApp()
        {
            Process[] processes = Process.GetProcessesByName("StarRailTimeStop");
            if (processes.Length == 0)
            {
                return true;
            }

            DialogResult result = MessageBox.Show(
                this,
                "检测到「崩铁时停」正在运行。安装前需要先关闭它。\r\n\r\n是否自动关闭并继续安装？",
                "崩铁时停 安装程序",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button1);
            if (result != DialogResult.Yes)
            {
                return false;
            }

            for (int i = 0; i < processes.Length; i++)
            {
                try
                {
                    processes[i].Kill();
                    processes[i].WaitForExit(3000);
                }
                catch
                {
                }
            }
            return true;
        }

        private bool EnsureDriverStep()
        {
            if (driverInstalled)
            {
                return true;
            }

            if (!cbDriver.Checked)
            {
                DialogResult skip = MessageBox.Show(
                    this,
                    "没有选择安装 ViGEmBus 驱动。\r\n如果系统还没有该驱动，崩铁时停将无法创建虚拟手柄。\r\n\r\n是否继续安装？",
                    "崩铁时停 安装程序",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2);
                return skip == DialogResult.Yes;
            }

            SetStatus("正在启动 ViGEmBus 驱动安装程序，请在弹出的窗口完成安装…");
            SetProgress(18);
            Application.DoEvents();

            string driverExe = Path.Combine(Path.GetTempPath(), "ViGEmBus_Setup_1.22.0.exe");
            string failure = null;
            try
            {
                WriteResource("payload.vigembus", driverExe);
                ProcessStartInfo info = new ProcessStartInfo(driverExe);
                info.UseShellExecute = true;
                info.Verb = "runas";
                Process process = Process.Start(info);
                if (process != null)
                {
                    while (!process.WaitForExit(50))
                    {
                        Application.DoEvents();
                    }
                    process.Dispose();
                }
                for (int i = 0; i < 30 && !driverInstalled; i++)
                {
                    driverInstalled = IsViGEmBusInstalled();
                    if (!driverInstalled)
                    {
                        System.Threading.Thread.Sleep(100);
                    }
                }
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode != 1223)
                {
                    failure = ex.Message;
                }
            }
            catch (Exception ex)
            {
                failure = ex.Message;
            }
            finally
            {
                try
                {
                    if (File.Exists(driverExe))
                    {
                        File.Delete(driverExe);
                    }
                }
                catch
                {
                }
            }

            if (driverInstalled)
            {
                Invalidate();
                return true;
            }

            string message = "ViGEmBus 驱动尚未安装。\r\n\r\n崩铁时停必须依赖 ViGEmBus 才能创建虚拟 Xbox 手柄。";
            if (!string.IsNullOrEmpty(failure))
            {
                message += "\r\n驱动安装程序错误：" + failure;
            }
            message += "\r\n\r\n是否仍继续安装崩铁时停？之后可以重新运行安装程序来安装驱动。";
            DialogResult result = MessageBox.Show(this, message, "崩铁时停 安装程序", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1);
            return result == DialogResult.Yes;
        }

        private static void WriteResource(string name, string destination)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("安装包缺少资源：" + name);
                }
                using (FileStream file = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        file.Write(buffer, 0, read);
                    }
                }
            }
        }

        private static bool CreateShortcut(string linkPath, string targetPath, string workingDir, string description)
        {
            object shell = null;
            object shortcut = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null)
                {
                    return false;
                }
                shell = Activator.CreateInstance(shellType);
                shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { linkPath });
                Type linkType = shortcut.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (shortcut != null)
                {
                    try
                    {
                        Marshal.FinalReleaseComObject(shortcut);
                    }
                    catch
                    {
                    }
                }
                if (shell != null)
                {
                    try
                    {
                        Marshal.FinalReleaseComObject(shell);
                    }
                    catch
                    {
                    }
                }
            }
        }

        private static void WriteUninstallRegistry(string targetDir, string exePath, string uninstallerPath)
        {
            long bytes = 0;
            try
            {
                string[] files = Directory.GetFiles(targetDir, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length; i++)
                {
                    bytes += new FileInfo(files[i]).Length;
                }
            }
            catch
            {
            }
            int estimatedKb = (int)Math.Max(1, bytes / 1024);

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                key.SetValue("DisplayName", "崩铁时停 (StarRailTimeStop)");
                key.SetValue("DisplayVersion", BuildInfo.Version);
                key.SetValue("Publisher", "Dq8515");
                key.SetValue("DisplayIcon", exePath + ",0");
                key.SetValue("InstallLocation", targetDir);
                key.SetValue("UninstallString", "\"" + uninstallerPath + "\"");
                key.SetValue("URLInfoAbout", "https://github.com/Dq8515/StarRailTimeStop");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", estimatedKb, RegistryValueKind.DWord);
            }
        }

        private void SetInstalling(bool value)
        {
            installing = value;
            pathBox.Enabled = !value;
            browseButton.Enabled = !value;
            cbDesktop.Enabled = !value;
            cbStartMenu.Enabled = !value;
            cbDriver.Enabled = !value;
            installButton.Enabled = !value;
            cancelButton.Enabled = !value;
            if (!completed)
            {
                cancelButton.Text = value ? "安装中…" : "取消";
            }
        }

        private void SetProgress(int value)
        {
            progress = Math.Max(0, Math.Min(100, value));
            Invalidate();
        }

        private void SetStatus(string value)
        {
            statusText = value;
            Invalidate();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new InstallerForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show("安装程序启动失败：\r\n" + ex.Message, "崩铁时停 安装程序", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
