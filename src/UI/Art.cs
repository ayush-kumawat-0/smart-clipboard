using System;
using System.Drawing;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using SmartClipboard.Core;

namespace SmartClipboard.UI
{
    internal static class Art
    {
        // One palette for the copy button, dial, overlay windows and tray.
        internal static readonly Color Ink = C(0xFAF8F3), Paper = C(0x242321), Dim = C(0xC0BBB4),
            Quiet = C(0x494641), Soft = C(0x312F2C), Orange = C(0xFFA460), Peach = C(0x4C3527),
            Clay = C(0xFFBC87), White = Color.White, Deep = C(0x1A1917);
        internal static Color C(int rgb) => Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        internal static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
        internal static float Ease(float t)
        {
            t = Math.Min(1, Math.Max(0, t));
            return 1 - (1 - t) * (1 - t) * (1 - t);
        }
        internal static float Smooth(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }
        internal static float Pop(float t) { t = Math.Min(1, Math.Max(0, t)) - 1; return 1 + 2.2f * t * t * t + 1.2f * t * t; }
        internal static void Prepare(Graphics g, float scale)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.AssumeLinear;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(scale, scale);
        }
        internal static void Zoom(Graphics g, float x, float y, float factor)
        {
            g.TranslateTransform(x, y);
            g.ScaleTransform(factor, factor);
            g.TranslateTransform(-x, -y);
        }
        internal static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(Math.Min(w, h), 2 * r);
            if (d <= 0)
            { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        internal static Pen Pen(Color c, float width) => new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        internal static void Box(Graphics g, float x, float y, float w, float h, float r, Color c, Color? stroke = null)
        {
            using (var shape = Round(x, y, w, h, r))
            using (var b = new SolidBrush(c))
            {
                g.FillPath(b, shape);
                if (stroke != null)
                    using (var p = Pen(stroke.Value, 1))
                        g.DrawPath(p, shape);
            }
        }
        internal static void Card(Graphics g, float x, float y, float w, float h, float r)
        {
            for (int i = 3; i >= 1; --i)
                Box(g, x - 3 * i, y + 4 - 2 * i, w + 6 * i, h + 4 * i, r + 2 * i, Color.FromArgb(45 - 11 * i, 0, 0, 0));
            Box(g, x, y, w, h, r, Paper, C(0x504C47));
        }
        internal static void Dot(Graphics g, float x, float y, float r, Color c)
        {
            using (var b = new SolidBrush(c))
                g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
        }
        internal static void Stroke(Graphics g, float x1, float y1, float x2, float y2, Color c, float width = 1)
        { using (var p = Pen(c, width)) g.DrawLine(p, x1, y1, x2, y2); }
        internal static void Arc(Graphics g, float x, float y, float r, float a, float sweep, Color c, float width)
        { using (var p = Pen(c, width)) g.DrawArc(p, x - r, y - r, 2 * r, 2 * r, a, sweep); }
        internal static Font Face(float size, bool bold = false, bool book = false) => new Font(book ? "Georgia" : "Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        [ThreadStatic] private static Dictionary<int, Font> faces;
        private static Font CachedFace(float size, bool bold, bool book)
        {
            // A fixed set of design sizes. Keep GDI resources on their drawing thread.
            if (faces == null)
                faces = new Dictionary<int, Font>();
            int key = ((int)Math.Round(size * 100)) * 4 + (bold ? 1 : 0) + (book ? 2 : 0);
            if (!faces.TryGetValue(key, out Font f))
                faces[key] = f = Face(size, bold, book);
            return f;
        }
        internal static void Label(Graphics g, string value, float x, float y, float size, Color color, bool bold = false, float width = 0, bool book = false)
        {
            if (string.IsNullOrEmpty(value))
                return;
            var f = CachedFace(size, bold, book);
            using (var b = new SolidBrush(color))
            using (var format = new StringFormat { Alignment = width == 0 ? StringAlignment.Center : StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            {
                if (width == 0)
                    g.DrawString(value, f, b, x, y, format);
                else
                    g.DrawString(value, f, b, new RectangleF(x - 1.5f, y - size, width, size * 2), format);
            }
        }
        internal static void Mark(Graphics g, float cx, float cy, float side, float progress = 1)
        {
            var s = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(side / 24, side / 24);
            g.RotateTransform(-16 * progress);
            Box(g, -10, -9, 15, 18, 3, C(0xFFD2AB));
            g.RotateTransform(16 * progress);
            Box(g, -6 + progress * 2, -8, 14, 18, 3, Orange);
            Stroke(g, 0, -2, 6, -2, Paper, 1.65f);
            Stroke(g, 0, 2, 4, 2, Paper, 1.65f);
            g.Restore(s);
        }
        internal static void AppIcon(Graphics g, int side)
        {
            Prepare(g, side / 32f);
            Box(g, .5f, .5f, 31, 31, 8, Paper);
            Mark(g, 16, 16, 24);
        }
        internal static void Icon(Graphics g, string id, float x, float y, float size, Color c)
        {
            var s = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(size / 24, size / 24);
            using (var p = Pen(c, 1.9f))
            {
                void Seg(params int[] v)
                { var pts = new Point[v.Length / 2]; for (int i = 0; i < pts.Length; i++) pts[i] = new Point(v[2 * i], v[2 * i + 1]); g.DrawLines(p, pts); }
                void Outline(int a, int b, int w, int h, int r)
                { using (var path = Round(a, b, w, h, r)) g.DrawPath(p, path); }
                switch (id)
                {
                    case "writing":
                        Seg(-10, 5, -5, -8, 0, 5);
                        Seg(-8, 0, -2, 0);
                        Seg(-1, 6, 3, 10, 11, 0);
                        break;
                    case "tone":
                        Seg(-9, 6, -8, 1, 4, -11, 9, -6, -3, 6, -9, 7, -9, 6);
                        Seg(1, -8, 6, -3);
                        Seg(-8, 11, 9, 11);
                        break;
                    case "history":
                        g.DrawArc(p, -9, -9, 18, 18, -148, 308);
                        Seg(-10, -9, -10, -4, -5, -4);
                        Seg(0, -5, 0, 0, 4, 3);
                        break;
                    case "more":
                        for (int i = -1; i <= 1; i++)
                            Dot(g, i * 8, 0, 2.1f, c);
                        break;
                    case "screen":
                        Seg(-10, -4, -10, -9, -5, -9);
                        Seg(10, -4, 10, -9, 5, -9);
                        Seg(-10, 4, -10, 9, -5, 9);
                        Seg(10, 4, 10, 9, 5, 9);
                        Seg(-5, -4, 5, -4);
                        Seg(0, -4, 0, 5);
                        break;
                    case "Plain":
                        Seg(-8, -5, -8, -8, 8, -8, 8, -5);
                        Seg(0, -8, 0, 8);
                        Seg(-4, 8, 4, 8);
                        Seg(-9, 10, 9, -6);
                        break;
                    case "LetterCase":
                        Label(g, "Aa", 0, -1, 20, c, true);
                        break;
                    case "OneLine":
                        Seg(-9, 0, 9, 0);
                        Seg(-6, -7, 0, -4, 6, -7);
                        Seg(-6, 7, 0, 4, 6, 7);
                        break;
                    case "Paragraphs":
                        Seg(-9, -7, 9, -7);
                        Seg(-9, -1, 2, -1);
                        Seg(-9, 6, -5, 6);
                        Seg(9, -1, 9, 6, 0, 6);
                        Seg(3, 3, 0, 6, 3, 9);
                        break;
                    case "Spacing":
                        Seg(-10, -7, -10, 7);
                        Seg(10, -7, 10, 7);
                        Seg(-6, 0, 6, 0);
                        Seg(-3, -3, -6, 0, -3, 3);
                        Seg(3, 3, 6, 0, 3, -3);
                        break;
                    case "copy":
                        Outline(-5, -5, 13, 15, 3);
                        Seg(-9, 5, -9, -9, 3, -9);
                        break;
                    case "paste":
                        Outline(-8, -8, 16, 18, 3);
                        Box(g, -5, -10, 10, 5, 2, c);
                        Seg(-4, 0, 4, 0);
                        Seg(-4, 4, 2, 4);
                        break;
                    case "close":
                        Seg(-6, -6, 6, 6);
                        Seg(-6, 6, 6, -6);
                        break;
                    case "check":
                        Seg(-8, 0, -3, 5, 8, -6);
                        break;
                    case "right":
                        Seg(-3, -6, 3, 0, -3, 6);
                        break;
                    case "back":
                        Seg(3, -6, -3, 0, 3, 6);
                        break;
                    case "next":
                        Seg(-7, 0, 7, 0);
                        Seg(2, -5, 7, 0, 2, 5);
                        break;
                    case "up":
                        Seg(-6, 3, 0, -3, 6, 3);
                        break;
                    case "down":
                        Seg(-6, -3, 0, 3, 6, -3);
                        break;
                    case "Code":
                        Seg(-5, -5, -10, 0, -5, 5);
                        Seg(5, -5, 10, 0, 5, 5);
                        Seg(2, -9, -2, 9);
                        break;
                    case "Link":
                        g.RotateTransform(-45);
                        Outline(-11, -4, 9, 8, 4);
                        Outline(2, -4, 9, 8, 4);
                        Seg(-5, 0, 5, 0);
                        break;
                    case "Image":
                        Outline(-10, -8, 20, 16, 3);
                        Dot(g, 4, -3, 2, c);
                        Seg(-9, 4, -4, -1, 4, 7);
                        Seg(1, 4, 5, 1, 9, 5);
                        break;
                    case "Files":
                        Seg(-9, -7, -2, -7, 1, -4, 9, -4, 9, 7, -9, 7, -9, -7);
                        break;
                    case "queue":
                        for (int y0 = -6; y0 <= 6; y0 += 6)
                        { Dot(g, -8, y0, 1.4f, c); Seg(-3, y0, 8, y0); }
                        break;
                    case "time":
                        g.DrawEllipse(p, -9, -9, 18, 18);
                        Seg(0, -5, 0, 0, 4, 2);
                        break;
                    case "Text":
                        Seg(-8, -6, 8, -6);
                        Seg(-8, 0, 8, 0);
                        Seg(-8, 6, 2, 6);
                        break;
                }
            }
            g.Restore(s);
        }
    }
}
