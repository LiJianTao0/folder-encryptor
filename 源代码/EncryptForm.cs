using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FolderEncryptor
{
    /// <summary>
    /// 加密窗口 — 苹果设置风格，整窗自绘，支持高 DPI 缩放
    /// </summary>
    public class EncryptForm : IosCanvasForm
    {
        private readonly int Pad = Dpi.S(20);

        private string baseDir;
        private int segIndex = 0;
        private string otherPath = null;
        private bool showFlag = true;
        private int hoverId = 0;

        private TextField fPwd1;
        private TextField fPwd2;
        private FolderBrowserDialog folderBrowserDialog;

        private Rectangle helpRect;
        private Rectangle segRect;
        private Rectangle cardRect;
        private Rectangle row1Rect;
        private Rectangle row2Rect;
        private Rectangle sw1Rect;
        private Rectangle sw2Rect;
        private Rectangle btnPrimaryRect;
        private Rectangle btnSecondaryRect;

        public EncryptForm(string baseDir)
        {
            this.baseDir = baseDir;
            this.Text = "文件夹加密器 v1.0";
            this.ClientSize = new Size(Dpi.S(380), Dpi.S(480));
            this.showFlag = FolderCrypto.ShowEncryptFlag;

            folderBrowserDialog = new FolderBrowserDialog();
            folderBrowserDialog.Description = "请不要加密\"我的文档\",\"我的电脑\"等系统文件夹";

            BuildLayout();
            this.KeyDown += EncryptForm_KeyDown;
            this.Shown += (s, e) => { fPwd1.Box.Focus(); };
        }

        private void BuildLayout()
        {
            int w = this.ClientSize.Width;
            int cw = w - Pad * 2;

            helpRect = new Rectangle(w - Pad - Dpi.S(30), Dpi.S(48), Dpi.S(30), Dpi.S(30));

            segRect = new Rectangle(Pad, Dpi.S(112), cw, Dpi.S(36));

            cardRect = new Rectangle(Pad, Dpi.S(162), cw, Dpi.S(96));
            row1Rect = new Rectangle(cardRect.X, cardRect.Y, cardRect.Width, Dpi.S(48));
            row2Rect = new Rectangle(cardRect.X, cardRect.Y + Dpi.S(48), cardRect.Width, Dpi.S(48));
            sw1Rect = new Rectangle(cardRect.Right - Dpi.S(16) - Dpi.S(50), row1Rect.Y + Dpi.S(9), Dpi.S(50), Dpi.S(30));
            sw2Rect = new Rectangle(cardRect.Right - Dpi.S(16) - Dpi.S(50), row2Rect.Y + Dpi.S(9), Dpi.S(50), Dpi.S(30));

            fPwd1 = AddField(Pad, Dpi.S(274), cw, Dpi.S(58), "输入密码", true);
            fPwd2 = AddField(Pad, Dpi.S(342), cw, Dpi.S(58), "再次输入", true);

            int btnY = Dpi.S(416);
            int btnW = (cw - Dpi.S(10)) / 2;
            btnPrimaryRect = new Rectangle(Pad, btnY, btnW, Dpi.S(44));
            btnSecondaryRect = new Rectangle(Pad + btnW + Dpi.S(10), btnY, btnW, Dpi.S(44));
        }

        protected override void OnCanvasPaint(Graphics g)
        {
            DrawText(g, "文件夹加密", FontHero, Theme.Label,
                new Rectangle(Pad, Dpi.S(40), Dpi.S(260), Dpi.S(42)), ContentAlignment.MiddleLeft);
            DrawText(g, "作者 李建涛  ·  v1.0", FontSub, Theme.Label2,
                new Rectangle(Pad, Dpi.S(80), Dpi.S(260), Dpi.S(20)), ContentAlignment.MiddleLeft);

            // 帮助 ?
            if (hoverId == 20)
            {
                using (GraphicsPath p = RoundRectF(new RectangleF(helpRect.X, helpRect.Y, helpRect.Width, helpRect.Height), helpRect.Width / 2f))
                using (SolidBrush b = new SolidBrush(Theme.Track))
                    g.FillPath(b, p);
            }
            DrawText(g, "?", FontIcon, Theme.Label2, helpRect, ContentAlignment.MiddleCenter);

            // 分段控件
            DrawSegmented(g, segRect, new string[] { "加密当前文件夹", "加密其他文件夹" }, segIndex);

            // 分组卡片
            using (GraphicsPath p = RoundRectF(new RectangleF(cardRect.X, cardRect.Y, cardRect.Width, cardRect.Height), Dpi.SF(12f)))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.CardBorder, Dpi.SF(1f)))
                    g.DrawPath(pen, p);
            }
            using (Pen sp = new Pen(Theme.Sep, Dpi.SF(1f)))
                g.DrawLine(sp, cardRect.X + Dpi.S(16), cardRect.Y + Dpi.S(48), cardRect.Right - Dpi.S(16), cardRect.Y + Dpi.S(48));

            DrawText(g, "深色模式", FontBody, Theme.Label,
                new Rectangle(cardRect.X + Dpi.S(16), row1Rect.Y, Dpi.S(180), row1Rect.Height), ContentAlignment.MiddleLeft);
            DrawText(g, "显示加密标志", FontBody, Theme.Label,
                new Rectangle(cardRect.X + Dpi.S(16), row2Rect.Y, Dpi.S(180), row2Rect.Height), ContentAlignment.MiddleLeft);

            DrawSwitch(g, sw1Rect, Theme.IsDark);
            DrawSwitch(g, sw2Rect, showFlag);

            // 按钮
            DrawButton(g, btnPrimaryRect, "加密", true, hoverId == 23, false);
            DrawButton(g, btnSecondaryRect, "取消", false, hoverId == 24, false);
        }

        protected override void OnCanvasMouseMove(MouseEventArgs e)
        {
            int id = 0;
            Point p = e.Location;
            if (helpRect.Contains(p)) id = 20;
            else if (sw1Rect.Contains(p)) id = 21;
            else if (sw2Rect.Contains(p)) id = 22;
            else if (btnPrimaryRect.Contains(p)) id = 23;
            else if (btnSecondaryRect.Contains(p)) id = 24;
            else if (segRect.Contains(p)) id = 30;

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
            if (helpRect.Contains(p)) { ShowHelp(); return; }
            if (sw1Rect.Contains(p)) { Theme.SetDark(!Theme.IsDark); return; }
            if (sw2Rect.Contains(p)) { showFlag = !showFlag; this.Invalidate(); return; }
            if (segRect.Contains(p))
            {
                int idx = p.X < segRect.X + segRect.Width / 2 ? 0 : 1;
                SetSegment(idx);
                return;
            }
            if (btnPrimaryRect.Contains(p)) { DoEncrypt(); return; }
            if (btnSecondaryRect.Contains(p)) { this.Close(); return; }
        }

        private void SetSegment(int idx)
        {
            if (idx == 1 && segIndex != 1)
            {
                DialogResult r = folderBrowserDialog.ShowDialog();
                if (r == DialogResult.OK)
                {
                    otherPath = folderBrowserDialog.SelectedPath;
                    segIndex = 1;
                }
                else
                {
                    segIndex = 0;
                }
            }
            else
            {
                segIndex = idx;
            }
            this.Invalidate();
        }

        private void DoEncrypt()
        {
            if (string.IsNullOrEmpty(fPwd1.Box.Text))
            {
                MessageBox.Show("请输入密码!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                fPwd1.Box.Focus();
                return;
            }
            if (fPwd1.Box.Text != fPwd2.Box.Text)
            {
                MessageBox.Show("两次输入的密码不一致!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                fPwd2.Box.Focus();
                return;
            }
            try
            {
                FolderCrypto.ShowEncryptFlag = showFlag;
                if (segIndex == 0)
                {
                    FolderCrypto.EncryptCurrentFolder(baseDir, fPwd1.Box.Text);
                }
                else
                {
                    if (string.IsNullOrEmpty(otherPath))
                    {
                        MessageBox.Show("请选择要加密的文件夹!", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    FolderCrypto.EncryptOtherFolder(otherPath, fPwd1.Box.Text);
                }
                MessageBox.Show("文件夹加密成功", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "加密失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowHelp()
        {
            string text =
                "使用说明\r\n" +
                "\r\n" +
                "1. 将本软件复制到需要加密的文件夹中，双击运行后点击「加密」即可完成加密。\r\n" +
                "2. 也可直接运行软件，选择「加密其他文件夹」，无需移动软件即可加密任意位置的文件夹。\r\n" +
                "3. 加密后文件夹会显示锁图标，再次在该文件夹内运行本软件，输入正确密码即可解密。\r\n" +
                "4. 选择「临时解密」可临时查看内容，关闭窗口后自动恢复加密状态，无需重新输入密码。\r\n" +
                "5. 关闭「显示加密标志」后，被加密的文件夹不会显示锁图标，更加隐蔽。\r\n" +
                "6. 请牢记密码，密码一旦遗忘将无法找回。\r\n" +
                "\r\n" +
                "版本：v1.0\r\n" +
                "作者：李建涛";
            using (var f = new HelpForm("使用说明", text)) f.ShowDialog();
        }

        private void EncryptForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) DoEncrypt();
            else if (e.KeyCode == Keys.Escape) this.Close();
        }
    }
}
