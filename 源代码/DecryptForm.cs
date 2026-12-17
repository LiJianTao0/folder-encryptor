using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FolderEncryptor
{
    /// <summary>
    /// 解密窗口 — 苹果设置风格，整窗自绘，支持高 DPI 缩放
    /// </summary>
    public class DecryptForm : IosCanvasForm
    {
        private readonly int Pad = Dpi.S(20);

        private string baseDir;
        private int segIndex = 0;
        private int hoverId = 0;

        private TextField fPwd;

        private Rectangle helpRect;
        private Rectangle segRect;
        private Rectangle btnPrimaryRect;
        private Rectangle btnSecondaryRect;

        public DecryptForm(string baseDir)
        {
            this.baseDir = baseDir;
            this.Text = "文件夹解密";
            this.ClientSize = new Size(Dpi.S(380), Dpi.S(348));

            BuildLayout();
            this.KeyDown += DecryptForm_KeyDown;
            this.Shown += (s, e) => { fPwd.Box.Focus(); };
        }

        private void BuildLayout()
        {
            int w = this.ClientSize.Width;
            int cw = w - Pad * 2;

            helpRect = new Rectangle(w - Pad - Dpi.S(30), Dpi.S(48), Dpi.S(30), Dpi.S(30));
            fPwd = AddField(Pad, Dpi.S(120), cw, Dpi.S(58), "解密密码", true);
            segRect = new Rectangle(Pad, Dpi.S(192), cw, Dpi.S(36));

            int btnY = Dpi.S(242);
            int btnW = (cw - Dpi.S(10)) / 2;
            btnPrimaryRect = new Rectangle(Pad, btnY, btnW, Dpi.S(44));
            btnSecondaryRect = new Rectangle(Pad + btnW + Dpi.S(10), btnY, btnW, Dpi.S(44));
        }

        protected override void OnCanvasPaint(Graphics g)
        {
            DrawText(g, "文件夹解密", FontHero, Theme.Label,
                new Rectangle(Pad, Dpi.S(40), Dpi.S(260), Dpi.S(42)), ContentAlignment.MiddleLeft);
            DrawText(g, "输入密码以解锁文件夹", FontSub, Theme.Label2,
                new Rectangle(Pad, Dpi.S(80), Dpi.S(260), Dpi.S(20)), ContentAlignment.MiddleLeft);

            if (hoverId == 20)
            {
                using (GraphicsPath p = RoundRectF(new RectangleF(helpRect.X, helpRect.Y, helpRect.Width, helpRect.Height), helpRect.Width / 2f))
                using (SolidBrush b = new SolidBrush(Theme.Track))
                    g.FillPath(b, p);
            }
            DrawText(g, "?", FontIcon, Theme.Label2, helpRect, ContentAlignment.MiddleCenter);

            DrawSegmented(g, segRect, new string[] { "临时解密", "完全解密" }, segIndex);

            DrawButton(g, btnPrimaryRect, "解密", true, hoverId == 23, false);
            DrawButton(g, btnSecondaryRect, "取消", false, hoverId == 24, false);

            DrawText(g, "临时解密关闭窗口后自动恢复加密", FontHint, Theme.Label2,
                new Rectangle(Pad, Dpi.S(300), this.ClientSize.Width - Pad * 2, Dpi.S(20)), ContentAlignment.MiddleCenter);
        }

        protected override void OnCanvasMouseMove(MouseEventArgs e)
        {
            int id = 0;
            Point p = e.Location;
            if (helpRect.Contains(p)) id = 20;
            else if (btnPrimaryRect.Contains(p)) id = 23;
            else if (btnSecondaryRect.Contains(p)) id = 24;
            else if (segRect.Contains(p) || fPwd.Rect.Contains(p)) id = 30;

            if (id != hoverId) { hoverId = id; this.Invalidate(); }
            if (id == 20 || id == 23 || id == 24) this.Cursor = Cursors.Hand;
        }

        protected override void OnCanvasMouseLeave()
        {
            hoverId = 0;
            this.Invalidate();
        }

        protected override void OnCanvasMouseDown(MouseEventArgs e)
        {
            Point p = e.Location;
            if (helpRect.Contains(p)) { ShowHelp(); return; }
            if (segRect.Contains(p))
            {
                segIndex = p.X < segRect.X + segRect.Width / 2 ? 0 : 1;
                this.Invalidate();
                return;
            }
            if (btnPrimaryRect.Contains(p)) { DoDecrypt(); return; }
            if (btnSecondaryRect.Contains(p)) { this.Close(); return; }
        }

        private void DoDecrypt()
        {
            if (string.IsNullOrEmpty(fPwd.Box.Text))
            {
                MessageBox.Show("请输入解密密码!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                fPwd.Box.Focus();
                return;
            }
            try
            {
                if (segIndex == 1)
                {
                    FolderCrypto.Decrypt(baseDir, fPwd.Box.Text);
                    MessageBox.Show("文件夹解密成功", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Close();
                }
                else
                {
                    FolderCrypto.TempDecrypt(baseDir, fPwd.Box.Text);
                    this.Hide();
                    using (var f = new TempDecryptForm(baseDir, fPwd.Box.Text))
                    {
                        f.ShowDialog();
                    }
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "解密失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowHelp()
        {
            string text =
                "特别提示\r\n" +
                "\r\n" +
                "常见问题\r\n" +
                "\r\n" +
                "Q：解密程序被误删了怎么办？\r\n" +
                "A：这是个解密程序，再复制本软件到该文件夹内即可解开。\r\n" +
                "\r\n" +
                "Q：忘记密码了怎么办？\r\n" +
                "A：密码采用不可逆加密，无法找回。请妥善保管，忘记密码将无法解密该文件夹。\r\n" +
                "\r\n" +
                "Q：临时解密和完全解密有什么区别？\r\n" +
                "A：临时解密只临时还原内容，关闭窗口后自动恢复加密；完全解密会彻底移除加密保护。\r\n" +
                "\r\n" +
                "Q：为什么加密后文件看不到了？\r\n" +
                "A：文件被安全移动到加密容器中，只有通过正确密码解密才能访问。";
            using (var f = new HelpForm("特别提示", text)) f.ShowDialog();
        }

        private void DecryptForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) DoDecrypt();
            else if (e.KeyCode == Keys.Escape) this.Close();
        }
    }
}
