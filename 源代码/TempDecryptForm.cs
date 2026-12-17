using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FolderEncryptor
{
    /// <summary>
    /// 临时解密独立小窗 — 苹果设置风格，整窗自绘，支持高 DPI 缩放
    /// </summary>
    public class TempDecryptForm : IosCanvasForm
    {
        private readonly int Pad = Dpi.S(24);

        private string baseDir;
        private string password;
        private bool settled = false;

        private int hoverId = 0;
        private Rectangle btnRestoreRect;
        private Rectangle btnTrayRect;
        private Rectangle btnDangerRect;
        private Rectangle iconRect;

        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;

        public TempDecryptForm(string baseDir, string password)
        {
            this.baseDir = baseDir;
            this.password = password;
            this.Text = "解密";
            this.ClientSize = new Size(Dpi.S(360), Dpi.S(304));

            BuildLayout();
            BuildTray();
            this.FormClosing += TempDecryptForm_FormClosing;
        }

        private void BuildLayout()
        {
            int w = this.ClientSize.Width;
            int cw = w - Pad * 2;

            iconRect = new Rectangle((w - Dpi.S(56)) / 2, Dpi.S(44), Dpi.S(56), Dpi.S(56));

            int btnY = Dpi.S(176);
            int btnW = (cw - Dpi.S(10)) / 2;
            btnRestoreRect = new Rectangle(Pad, btnY, btnW, Dpi.S(44));
            btnTrayRect = new Rectangle(Pad + btnW + Dpi.S(10), btnY, btnW, Dpi.S(44));
            btnDangerRect = new Rectangle(Pad, Dpi.S(234), cw, Dpi.S(40));
        }

        private void BuildTray()
        {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("恢复窗口", null, (s, e) => ShowFromTray());
            trayMenu.Items.Add("重新加密", null, (s, e) => { ShowFromTray(); DoRestore(); });
            trayMenu.Items.Add("取消文件加密", null, (s, e) => { ShowFromTray(); DoCancel(); });

            trayIcon = new NotifyIcon();
            trayIcon.Text = "文件夹已临时解密 - 双击恢复";
            try { trayIcon.Icon = SystemIcons.Application; } catch { }
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.DoubleClick += (s, e) => ShowFromTray();
        }

        protected override void OnCanvasPaint(Graphics g)
        {
            // 圆形绿色锁图标
            Color green = Theme.Green;
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(26, green.R, green.G, green.B)))
                g.FillEllipse(bg, iconRect);

            float cx = iconRect.X + iconRect.Width / 2f;
            float cy = iconRect.Y + iconRect.Height / 2f;
            float bw = Dpi.SF(22f), bh = Dpi.SF(17f);
            RectangleF body = new RectangleF(cx - bw / 2f, cy - Dpi.SF(2f), bw, bh);
            using (GraphicsPath p = RoundRectF(body, Dpi.SF(4f)))
            using (SolidBrush b = new SolidBrush(green))
                g.FillPath(b, p);
            using (Pen pen = new Pen(green, Dpi.SF(2.6f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawArc(pen, cx - Dpi.SF(7f), cy - Dpi.SF(15f), Dpi.SF(14f), Dpi.SF(16f), 180, 180);
                g.DrawLine(pen, cx - Dpi.SF(7f), cy - Dpi.SF(7f), cx - Dpi.SF(7f), cy - Dpi.SF(1f));
                g.DrawLine(pen, cx + Dpi.SF(7f), cy - Dpi.SF(7f), cx + Dpi.SF(7f), cy - Dpi.SF(1f));
            }
            using (SolidBrush wb = new SolidBrush(Color.White))
                g.FillEllipse(wb, cx - Dpi.SF(2.5f), cy + Dpi.SF(2.5f), Dpi.SF(5f), Dpi.SF(5f));

            DrawText(g, "文件夹已临时解开", FontButton, Theme.Label,
                new Rectangle(Pad, Dpi.S(108), this.ClientSize.Width - Pad * 2, Dpi.S(26)), ContentAlignment.MiddleCenter);
            DrawText(g, "查看完毕后请恢复加密状态", FontHint, Theme.Label2,
                new Rectangle(Pad, Dpi.S(134), this.ClientSize.Width - Pad * 2, Dpi.S(20)), ContentAlignment.MiddleCenter);

            DrawButton(g, btnRestoreRect, "恢复加密状态", true, hoverId == 1, false);
            DrawButton(g, btnTrayRect, "最小化到托盘", false, hoverId == 2, false);

            // 危险文字按钮
            if (hoverId == 3)
            {
                using (GraphicsPath p = RoundRectF(new RectangleF(btnDangerRect.X, btnDangerRect.Y, btnDangerRect.Width, btnDangerRect.Height), Dpi.SF(10f)))
                using (SolidBrush b = new SolidBrush(Theme.Track))
                    g.FillPath(b, p);
            }
            DrawText(g, "取消文件加密（完全解密）", FontButtonPlain, Theme.Red, btnDangerRect, ContentAlignment.MiddleCenter);
        }

        protected override void OnCanvasMouseMove(MouseEventArgs e)
        {
            int id = 0;
            Point p = e.Location;
            if (btnRestoreRect.Contains(p)) id = 1;
            else if (btnTrayRect.Contains(p)) id = 2;
            else if (btnDangerRect.Contains(p)) id = 3;

            if (id != hoverId) { hoverId = id; this.Invalidate(); }
            if (id != 0) this.Cursor = Cursors.Hand;
        }

        protected override void OnCanvasMouseLeave()
        {
            hoverId = 0;
            this.Invalidate();
        }

        protected override void OnCanvasMouseDown(MouseEventArgs e)
        {
            Point p = e.Location;
            if (btnRestoreRect.Contains(p)) { DoRestore(); return; }
            if (btnTrayRect.Contains(p)) { DoTray(); return; }
            if (btnDangerRect.Contains(p)) { DoCancel(); return; }
        }

        private void DoRestore()
        {
            try
            {
                FolderCrypto.ReEncrypt(baseDir, password);
                settled = true;
                MessageBox.Show("文件夹已重新加密!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DoTray()
        {
            this.Hide();
            trayIcon.Visible = true;
        }

        private void ShowFromTray()
        {
            trayIcon.Visible = false;
            this.Show();
            this.Activate();
        }

        private void DoCancel()
        {
            try
            {
                FolderCrypto.Decrypt(baseDir, password);
                settled = true;
                MessageBox.Show("文件夹已完全解密!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TempDecryptForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!settled)
            {
                try { FolderCrypto.ReEncrypt(baseDir, password); }
                catch { }
            }
            if (trayIcon != null) { trayIcon.Visible = false; trayIcon.Dispose(); }
        }
    }
}
