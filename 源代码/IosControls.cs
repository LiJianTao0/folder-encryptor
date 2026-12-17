using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FolderEncryptor
{
    internal static class NativeMethods
    {
        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern int GetDeviceCaps(IntPtr hDC, int index);
    }

    /// <summary>DPI 缩放工具：设计坐标按 96 DPI 写，运行时按系统 DPI 等比放大，保证高分屏清晰</summary>
    public static class Dpi
    {
        public static readonly float Scale = InitScale();

        private static float InitScale()
        {
            try
            {
                IntPtr dc = NativeMethods.GetDC(IntPtr.Zero);
                int dpi = NativeMethods.GetDeviceCaps(dc, 88); // LOGPIXELSX
                NativeMethods.ReleaseDC(IntPtr.Zero, dc);
                if (dpi > 0) return dpi / 96f;
            }
            catch { }
            return 1f;
        }

        public static int S(int v) { return (int)Math.Round(v * Scale); }
        public static float SF(float v) { return v * Scale; }
    }

    /// <summary>自绘输入框（圆角卡片 + 标签 + 无边框文本框）</summary>
    public class TextField
    {
        public Rectangle Rect;
        public string Label;
        public TextBox Box;
        public bool Focused;
    }

    /// <summary>
    /// 整窗自绘的「苹果设置」风格窗体基类：
    /// 窗口背景、圆角、标题栏、关闭/最小化、输入框卡片、按钮、开关、分段控件全部由 GDI+ 自己绘制，
    /// 不依赖系统原生控件的默认绘制，彻底避免底色/边框/错位问题。
    /// </summary>
    public abstract class IosCanvasForm : Form
    {
        protected static readonly int TitleBarH = Dpi.S(36);
        protected static readonly int WinRadius = Dpi.S(14);

        protected static readonly Font FontTitleBar = new Font("微软雅黑", 9F);
        protected static readonly Font FontHero = new Font("微软雅黑", 20F, FontStyle.Bold);
        protected static readonly Font FontSub = new Font("微软雅黑", 9F);
        protected static readonly Font FontBody = new Font("微软雅黑", 10F);
        protected static readonly Font FontSeg = new Font("微软雅黑", 9.5F);
        protected static readonly Font FontSegBold = new Font("微软雅黑", 9.5F, FontStyle.Bold);
        protected static readonly Font FontButton = new Font("微软雅黑", 10.5F, FontStyle.Bold);
        protected static readonly Font FontButtonPlain = new Font("微软雅黑", 10.5F);
        protected static readonly Font FontSmall = new Font("微软雅黑", 8.5F);
        protected static readonly Font FontField = new Font("微软雅黑", 11F);
        protected static readonly Font FontHint = new Font("微软雅黑", 9F);
        protected static readonly Font FontIcon = new Font("微软雅黑", 12F, FontStyle.Bold);

        protected List<TextField> fields = new List<TextField>();
        private Rectangle closeRect;
        private Rectangle minRect;
        private int hoverBtn = 0;
        private EventHandler themeHandler;

        public IosCanvasForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Theme.Bg;
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                          ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            themeHandler = (s, e) => { OnThemeChanged(); };
            Theme.Changed += themeHandler;
            this.FormClosed += (s, e) => { Theme.Changed -= themeHandler; };
        }

        // ==================== 主题 ====================

        protected virtual void OnThemeChanged()
        {
            this.BackColor = Theme.Bg;
            foreach (TextField f in fields)
            {
                f.Box.BackColor = Theme.Card;
                f.Box.ForeColor = Theme.Label;
            }
            this.Invalidate(true);
        }

        // ==================== 布局 / 区域 ====================

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            UpdateChrome();
        }

        private void UpdateRegion()
        {
            if (this.Width <= 0 || this.Height <= 0) return;
            using (GraphicsPath p = RoundRectF(new RectangleF(0, 0, this.Width, this.Height), WinRadius))
            {
                this.Region = new Region(p);
            }
        }

        private void UpdateChrome()
        {
            int btnW = Dpi.S(30), btnH = Dpi.S(24);
            int y = (TitleBarH - btnH) / 2;
            closeRect = new Rectangle(this.ClientSize.Width - Dpi.S(8) - btnW, y, btnW, btnH);
            minRect = new Rectangle(closeRect.X - btnW - Dpi.S(2), y, btnW, btnH);
        }

        // ==================== 绘制 ====================

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // 全部在 OnPaint 中绘制
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (SolidBrush bg = new SolidBrush(Theme.Bg))
                g.FillRectangle(bg, this.ClientRectangle);

            OnCanvasPaint(g);
            DrawFields(g);
            DrawWindowBorder(g);
            DrawTitleBar(g);
        }

        protected abstract void OnCanvasPaint(Graphics g);

        private void DrawWindowBorder(Graphics g)
        {
            RectangleF r = new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f);
            using (GraphicsPath p = RoundRectF(r, WinRadius))
            using (Pen pen = new Pen(Theme.WindowBorder, Dpi.SF(1f)))
                g.DrawPath(pen, p);
        }

        private void DrawTitleBar(Graphics g)
        {
            DrawText(g, this.Text, FontTitleBar, Theme.Label2,
                new Rectangle(Dpi.S(50), 0, this.Width - Dpi.S(100), TitleBarH), ContentAlignment.MiddleCenter);

            // 最小化
            if (hoverBtn == 2)
            {
                using (GraphicsPath p = RoundRectF(new RectangleF(minRect.X, minRect.Y, minRect.Width, minRect.Height), Dpi.SF(6f)))
                using (SolidBrush b = new SolidBrush(Theme.Track))
                    g.FillPath(b, p);
            }
            {
                float cx = minRect.X + minRect.Width / 2f;
                float cy = minRect.Y + minRect.Height / 2f;
                using (Pen pen = new Pen(hoverBtn == 2 ? Theme.Label : Theme.Label2, Dpi.SF(1.6f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, cx - Dpi.SF(5f), cy, cx + Dpi.SF(5f), cy);
                }
            }

            // 关闭
            if (hoverBtn == 1)
            {
                using (GraphicsPath p = RoundRectF(new RectangleF(closeRect.X, closeRect.Y, closeRect.Width, closeRect.Height), Dpi.SF(6f)))
                using (SolidBrush b = new SolidBrush(Theme.Red))
                    g.FillPath(b, p);
            }
            {
                float cx = closeRect.X + closeRect.Width / 2f;
                float cy = closeRect.Y + closeRect.Height / 2f;
                Color c = hoverBtn == 1 ? Color.White : Theme.Label2;
                using (Pen pen = new Pen(c, Dpi.SF(1.6f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    float d = Dpi.SF(4.5f);
                    g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(pen, cx - d, cy + d, cx + d, cy - d);
                }
            }
        }

        private void DrawFields(Graphics g)
        {
            foreach (TextField f in fields)
            {
                Rectangle r = f.Rect;
                using (GraphicsPath p = RoundRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), Dpi.SF(10f)))
                {
                    using (SolidBrush b = new SolidBrush(Theme.Card))
                        g.FillPath(b, p);
                    using (Pen pen = new Pen(f.Focused ? Theme.Blue : Theme.CardBorder, f.Focused ? Dpi.SF(1.6f) : Dpi.SF(1f)))
                        g.DrawPath(pen, p);
                }
                DrawText(g, f.Label, FontSmall, Theme.Label2,
                    new Rectangle(r.X + Dpi.S(14), r.Y + Dpi.S(6), r.Width - Dpi.S(28), Dpi.S(18)), ContentAlignment.MiddleLeft);
            }
        }

        protected TextField AddField(int x, int y, int w, int h, string label, bool password)
        {
            TextField f = new TextField();
            f.Rect = new Rectangle(x, y, w, h);
            f.Label = label;

            TextBox tb = new TextBox();
            tb.BorderStyle = BorderStyle.None;
            tb.Font = FontField;
            tb.BackColor = Theme.Card;
            tb.ForeColor = Theme.Label;
            tb.UseSystemPasswordChar = password;
            tb.Location = new Point(x + Dpi.S(14), y + Dpi.S(24));
            tb.Width = w - Dpi.S(28);
            tb.Enter += (s, e) => { f.Focused = true; this.Invalidate(); };
            tb.Leave += (s, e) => { f.Focused = false; this.Invalidate(); };

            f.Box = tb;
            fields.Add(f);
            this.Controls.Add(tb);
            return f;
        }

        // ==================== 通用绘制工具 ====================

        public static GraphicsPath RoundRectF(RectangleF r, float radius)
        {
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            GraphicsPath p = new GraphicsPath();
            if (d <= 0f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle rect, ContentAlignment align)
        {
            // 使用 GDI TextRenderer（ClearType）渲染，文字比 GDI+ DrawString 更锐利清晰
            TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            switch (align)
            {
                case ContentAlignment.MiddleCenter:
                    flags |= TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter; break;
                case ContentAlignment.MiddleRight:
                    flags |= TextFormatFlags.Right | TextFormatFlags.VerticalCenter; break;
                case ContentAlignment.TopLeft:
                    flags |= TextFormatFlags.Left | TextFormatFlags.Top; break;
                case ContentAlignment.TopCenter:
                    flags |= TextFormatFlags.HorizontalCenter | TextFormatFlags.Top; break;
                default:
                    flags |= TextFormatFlags.Left | TextFormatFlags.VerticalCenter; break;
            }
            TextRenderer.DrawText(g, text, font, rect, color, flags);
        }

        protected void DrawSwitch(Graphics g, Rectangle r, bool on)
        {
            using (GraphicsPath p = RoundRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), r.Height / 2f))
            using (SolidBrush b = new SolidBrush(on ? Theme.Green : Theme.SwitchOff))
                g.FillPath(b, p);

            float thumb = r.Height - Dpi.SF(4f);
            float tx = on ? r.Right - Dpi.SF(2f) - thumb : r.X + Dpi.SF(2f);
            float ty = r.Y + Dpi.SF(2f);

            using (SolidBrush sh = new SolidBrush(Color.FromArgb(38, 0, 0, 0)))
                g.FillEllipse(sh, tx, ty + Dpi.SF(1f), thumb, thumb);
            using (SolidBrush wb = new SolidBrush(Color.White))
                g.FillEllipse(wb, tx, ty, thumb, thumb);
        }

        protected void DrawSegmented(Graphics g, Rectangle r, string[] items, int selected)
        {
            using (GraphicsPath p = RoundRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), Dpi.SF(9f)))
            using (SolidBrush b = new SolidBrush(Theme.Track))
                g.FillPath(b, p);

            float pad = Dpi.SF(2f);
            float segW = (r.Width - pad * 2f) / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF sr = new RectangleF(r.X + pad + i * segW, r.Y + pad, segW, r.Height - pad * 2f);
                if (i == selected)
                {
                    using (GraphicsPath sp = RoundRectF(sr, Dpi.SF(7f)))
                    {
                        using (SolidBrush sb = new SolidBrush(Theme.SegSelected))
                            g.FillPath(sb, sp);
                        using (Pen pen = new Pen(Color.FromArgb(28, 0, 0, 0), Dpi.SF(1f)))
                            g.DrawPath(pen, sp);
                    }
                }
                Font tf = (i == selected) ? FontSegBold : FontSeg;
                Color tc = (i == selected) ? Theme.Label : Theme.Label2;
                DrawText(g, items[i], tf, tc, Rectangle.Round(sr), ContentAlignment.MiddleCenter);
            }
        }

        protected void DrawButton(Graphics g, Rectangle r, string text, bool primary, bool hover, bool pressed)
        {
            Color bg;
            Color fg;
            if (primary)
            {
                bg = pressed ? Theme.BluePress : Theme.Blue;
                fg = Color.White;
            }
            else
            {
                bg = Theme.ButtonSecondaryBg;
                fg = Theme.Blue;
            }
            using (GraphicsPath p = RoundRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), Dpi.SF(12f)))
            using (SolidBrush b = new SolidBrush(bg))
                g.FillPath(b, p);

            DrawText(g, text, primary ? FontButton : FontButtonPlain, fg, r, ContentAlignment.MiddleCenter);
        }

        // ==================== 鼠标 / 键盘 ====================

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                if (closeRect.Contains(e.Location)) { this.Close(); return; }
                if (minRect.Contains(e.Location)) { this.WindowState = FormWindowState.Minimized; return; }
                if (e.Y < TitleBarH)
                {
                    NativeMethods.ReleaseCapture();
                    NativeMethods.SendMessage(this.Handle, NativeMethods.WM_NCLBUTTONDOWN, NativeMethods.HTCAPTION, 0);
                    return;
                }
            }
            OnCanvasMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hb = 0;
            if (closeRect.Contains(e.Location)) hb = 1;
            else if (minRect.Contains(e.Location)) hb = 2;
            if (hb != hoverBtn) { hoverBtn = hb; this.Invalidate(); }

            if (hb != 0) this.Cursor = Cursors.Hand;
            else if (e.Y < TitleBarH) this.Cursor = Cursors.SizeAll;
            else this.Cursor = Cursors.Default;

            OnCanvasMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverBtn != 0) { hoverBtn = 0; this.Invalidate(); }
            OnCanvasMouseLeave();
        }

        protected virtual void OnCanvasMouseDown(MouseEventArgs e) { }
        protected virtual void OnCanvasMouseMove(MouseEventArgs e) { }
        protected virtual void OnCanvasMouseLeave() { }
    }
}
