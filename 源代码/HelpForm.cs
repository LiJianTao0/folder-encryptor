using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FolderEncryptor
{
    /// <summary>通用帮助窗 — 苹果设置风格，整窗自绘，支持高 DPI 缩放</summary>
    public class HelpForm : IosCanvasForm
    {
        private readonly int Pad = Dpi.S(24);

        private string helpTitle;
        private string helpText;
        private TextBox tb;
        private Rectangle cardRect;
        private Rectangle okRect;
        private int hoverId = 0;

        public HelpForm(string title, string text)
        {
            this.helpTitle = title;
            this.helpText = text;
            this.Text = title;
            this.ClientSize = new Size(Dpi.S(440), Dpi.S(460));

            BuildLayout();
        }

        private void BuildLayout()
        {
            int w = this.ClientSize.Width;
            int cw = w - Pad * 2;

            cardRect = new Rectangle(Pad, Dpi.S(96), cw, Dpi.S(270));
            okRect = new Rectangle(Pad, Dpi.S(386), cw, Dpi.S(44));

            tb = new TextBox();
            tb.Multiline = true;
            tb.ReadOnly = true;
            tb.ScrollBars = ScrollBars.Vertical;
            tb.BorderStyle = BorderStyle.None;
            tb.Font = new Font("微软雅黑", 10F);
            tb.BackColor = Theme.Card;
            tb.ForeColor = Theme.Label;
            tb.Location = new Point(cardRect.X + Dpi.S(14), cardRect.Y + Dpi.S(14));
            tb.Size = new Size(cardRect.Width - Dpi.S(28), cardRect.Height - Dpi.S(28));
            tb.Text = helpText;
            tb.Select(0, 0);
            this.Controls.Add(tb);
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            if (tb != null)
            {
                tb.BackColor = Theme.Card;
                tb.ForeColor = Theme.Label;
            }
        }

        protected override void OnCanvasPaint(Graphics g)
        {
            DrawText(g, helpTitle, FontHero, Theme.Label,
                new Rectangle(Pad, Dpi.S(40), Dpi.S(360), Dpi.S(42)), ContentAlignment.MiddleLeft);

            using (GraphicsPath p = RoundRectF(new RectangleF(cardRect.X, cardRect.Y, cardRect.Width, cardRect.Height), Dpi.SF(12f)))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card))
                    g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.CardBorder, Dpi.SF(1f)))
                    g.DrawPath(pen, p);
            }

            DrawButton(g, okRect, "确定", true, hoverId == 1, false);
        }

        protected override void OnCanvasMouseMove(MouseEventArgs e)
        {
            int id = okRect.Contains(e.Location) ? 1 : 0;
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
            if (okRect.Contains(e.Location)) this.Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) this.Close();
        }
    }
}
