using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

/// <summary>生成应用图标 app.ico：深蓝底 + 蓝色文件夹 + 黄色挂锁（方案 C）</summary>
class MakeIcon
{
    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "app.ico";
        int[] sizes = new int[] { 256, 128, 64, 48, 32, 24, 16 };
        List<byte[]> images = new List<byte[]>();
        foreach (int s in sizes)
        {
            using (Bitmap bmp = Render(s))
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                images.Add(ms.ToArray());
            }
        }

        using (FileStream fs = new FileStream(outPath, FileMode.Create))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((short)1);
                bw.Write((short)32);
                bw.Write(images[i].Length);
                bw.Write(offset);
                offset += images[i].Length;
            }
            for (int i = 0; i < images.Count; i++) bw.Write(images[i]);
        }
        Console.WriteLine("icon written: " + outPath);
    }

    static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = radius * 2f;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static GraphicsPath BuildFolderPath()
    {
        GraphicsPath p = new GraphicsPath();
        p.AddArc(new RectangleF(40, 76, 32, 32), 180, 90);
        p.AddLine(56, 76, 100, 76);
        p.AddLine(100, 76, 126, 96);
        p.AddLine(126, 96, 200, 96);
        p.AddArc(new RectangleF(184, 96, 32, 32), 270, 90);
        p.AddLine(216, 112, 216, 188);
        p.AddArc(new RectangleF(184, 172, 32, 32), 0, 90);
        p.AddLine(200, 204, 56, 204);
        p.AddArc(new RectangleF(40, 172, 32, 32), 90, 90);
        p.CloseFigure();
        return p;
    }

    static Bitmap Render(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float k = size / 256f;
            g.ScaleTransform(k, k);

            // 深蓝渐变圆角底
            using (GraphicsPath p = RoundRect(new RectangleF(0, 0, 256, 256), 58f))
            using (LinearGradientBrush lg = new LinearGradientBrush(
                new RectangleF(0, 0, 256, 256),
                Color.FromArgb(0x20, 0x33, 0x5A), Color.FromArgb(0x0A, 0x12, 0x26), LinearGradientMode.Vertical))
                g.FillPath(lg, p);

            // 内高光描边
            using (GraphicsPath p = RoundRect(new RectangleF(5, 5, 246, 246), 54f))
            using (Pen pen = new Pen(Color.FromArgb(41, 255, 255, 255), 2f))
                g.DrawPath(pen, p);

            // 蓝色文件夹
            using (GraphicsPath fp = BuildFolderPath())
            using (LinearGradientBrush fg = new LinearGradientBrush(
                new RectangleF(0, 60, 256, 160),
                Color.FromArgb(0x6A, 0xB9, 0xFF), Color.FromArgb(0x0A, 0x7C, 0xFF), LinearGradientMode.Vertical))
                g.FillPath(fg, fp);

            // 黄色挂锁
            Color yellow = Color.FromArgb(0xFF, 0xD6, 0x0A);
            using (Pen pen = new Pen(yellow, 8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawArc(pen, 114, 124, 28, 32, 180, 180);
            }
            using (SolidBrush b = new SolidBrush(yellow))
                g.FillPath(b, RoundRect(new RectangleF(100, 140, 56, 42), 10f));

            // 钥匙孔（深蓝）
            Color navy = Color.FromArgb(0x0A, 0x12, 0x26);
            using (SolidBrush b = new SolidBrush(navy))
            {
                g.FillEllipse(b, 122.5f, 152.5f, 11f, 11f);
                g.FillPath(b, RoundRect(new RectangleF(125, 159, 6, 12), 3f));
            }
        }
        return bmp;
    }
}
