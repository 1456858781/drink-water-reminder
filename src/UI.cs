using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DrinkWaterReminder
{
    /// <summary>视觉规范：淡紫蓝渐变底 + 白色圆角卡片 + 蓝紫渐变主色</summary>
    public static class Theme
    {
        // 背景与卡片
        public static readonly Color BgStart = Color.FromArgb(243, 241, 254);
        public static readonly Color BgEnd = Color.FromArgb(233, 242, 255);
        public static readonly Color Card = Color.White;
        public static readonly Color CardBorder = Color.FromArgb(230, 233, 247);
        public static readonly Color Track = Color.FromArgb(237, 240, 251);
        public static readonly Color FieldBg = Color.FromArgb(248, 249, 254);
        public static readonly Color FieldBorder = Color.FromArgb(224, 228, 244);

        // 品牌色（蓝 → 紫）
        public static readonly Color BrandBlue = Color.FromArgb(79, 124, 255);
        public static readonly Color BrandBlueDark = Color.FromArgb(62, 104, 235);
        public static readonly Color BrandViolet = Color.FromArgb(124, 92, 255);
        public static readonly Color BrandSoft = Color.FromArgb(238, 241, 255);
        public static readonly Color BrandSoftHover = Color.FromArgb(221, 228, 255);

        // 文字
        public static readonly Color TextDark = Color.FromArgb(31, 36, 55);
        public static readonly Color TextBody = Color.FromArgb(74, 80, 104);
        public static readonly Color TextGray = Color.FromArgb(138, 144, 166);
        public static readonly Color TextLight = Color.FromArgb(169, 174, 194);

        // 功能色
        public static readonly Color Success = Color.FromArgb(18, 184, 134);
        public static readonly Color SuccessBg = Color.FromArgb(230, 248, 241);
        public static readonly Color Orange = Color.FromArgb(245, 158, 11);
        public static readonly Color OrangeBg = Color.FromArgb(255, 244, 230);
        public static readonly Color OrangeDark = Color.FromArgb(194, 98, 10);
        public static readonly Color OrangeBgSoft = Color.FromArgb(255, 248, 236);
        public static readonly Color PurpleBg = Color.FromArgb(241, 236, 255);
        public static readonly Color BlueBg = Color.FromArgb(234, 240, 255);
        public static readonly Color Red = Color.FromArgb(224, 82, 82);
        public static readonly Color RedBg = Color.FromArgb(255, 236, 236);
        public static readonly Color Ghost = Color.FromArgb(243, 244, 249);
        public static readonly Color GhostHover = Color.FromArgb(232, 234, 242);
        // 无边框窗口外沿的浅色描边色
        public static readonly Color WindowEdge = Color.FromArgb(214, 219, 241);
        public static readonly Color WindowEdgeWarm = Color.FromArgb(255, 206, 140);

        // 兼容旧命名
        public static readonly Color Primary = BrandBlue;
        public static readonly Color PrimaryDark = BrandBlueDark;
        public static readonly Color PrimaryLight = BrandSoft;
        public static readonly Color PrimaryLightHover = BrandSoftHover;
        public static readonly Color Bg = BgStart;
        public static readonly Color Border = CardBorder;
        public static readonly Color Accent = Orange;
        public static readonly Color AccentDark = OrangeDark;
        public static readonly Color AccentBg = OrangeBgSoft;

        public static Font F(float size, bool bold = false)
        {
            return new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            return RoundRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), radius);
        }

        public static GraphicsPath RoundRectF(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>水滴形状路径：上方尖、下方圆</summary>
        public static GraphicsPath DropPath(RectangleF r)
        {
            GraphicsPath p = new GraphicsPath();
            float cx = r.X + r.Width / 2f;
            float top = r.Y + r.Height * 0.02f;
            float bottom = r.Y + r.Height * 0.98f;
            float rad = Math.Min(r.Width, r.Height) * 0.30f;
            float cy = bottom - rad;
            float midY = top + (cy - top) * 0.45f;
            p.AddBezier(new PointF(cx, top),
                        new PointF(cx - rad * 0.50f, midY),
                        new PointF(cx - rad, cy - rad * 0.75f),
                        new PointF(cx - rad, cy));
            p.AddArc(cx - rad, cy - rad, rad * 2f, rad * 2f, 180, -180);
            p.AddBezier(new PointF(cx + rad, cy),
                        new PointF(cx + rad, cy - rad * 0.75f),
                        new PointF(cx + rad * 0.50f, midY),
                        new PointF(cx, top));
            p.CloseFigure();
            return p;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Icon CreateDropIcon(int size)
        {
            using (Bitmap bmp = new Bitmap(size, size))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    RectangleF rr = new RectangleF(size * 0.12f, size * 0.04f, size * 0.76f, size * 0.92f);
                    using (GraphicsPath p = DropPath(rr))
                    {
                        using (LinearGradientBrush lb = new LinearGradientBrush(
                                   new PointF(0, size * 0.05f), new PointF(0, size * 0.95f),
                                   Color.FromArgb(110, 190, 255), Color.FromArgb(37, 99, 235)))
                        {
                            g.FillPath(lb, p);
                        }
                        if (size >= 24)
                        {
                            float cx = rr.X + rr.Width / 2f;
                            float rad = rr.Width * 0.30f;
                            float cy = rr.Y + rr.Height * 0.98f - rad;
                            using (SolidBrush hb = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
                            {
                                g.FillEllipse(hb, cx - rad * 0.62f, cy - rad * 0.38f, rad * 0.42f, rad * 0.62f);
                            }
                        }
                    }
                }
                IntPtr h = bmp.GetHicon();
                Icon tmp = Icon.FromHandle(h);
                Icon result = (Icon)tmp.Clone();
                tmp.Dispose();
                DestroyIcon(h);
                return result;
            }
        }

        private static Icon _appIcon;
        public static Icon AppIcon
        {
            get
            {
                if (_appIcon == null) _appIcon = CreateDropIcon(32);
                return _appIcon;
            }
        }
    }

    /// <summary>绘图工具：文字、卡片、矢量小图标</summary>
    public static class Gfx
    {
        public static readonly StringAlignment Near = StringAlignment.Near;
        public static readonly StringAlignment Center = StringAlignment.Center;
        public static readonly StringAlignment Far = StringAlignment.Far;

        public static void Text(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h, StringAlignment v)
        {
            if (string.IsNullOrEmpty(s)) return;
            using (SolidBrush b = new SolidBrush(c))
            {
                using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
                {
                    sf.Alignment = h;
                    sf.LineAlignment = v;
                    sf.FormatFlags = StringFormatFlags.NoWrap;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    g.DrawString(s, f, b, r, sf);
                }
            }
        }

        /// <summary>白色圆角卡片（带柔和投影）</summary>
        public static void Card(Graphics g, RectangleF r, float radius, Color fill, Color border, bool shadow)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (shadow)
            {
                for (int i = 4; i >= 1; i--)
                {
                    RectangleF sr = RectangleF.Inflate(r, i * 0.9f, i * 0.9f);
                    sr.Offset(0, 1.5f + i * 0.6f);
                    int alpha = 5 + (5 - i) * 3;
                    using (GraphicsPath sp = Theme.RoundRectF(sr, radius + i * 0.9f))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(alpha, 70, 82, 160)))
                    {
                        g.FillPath(sb, sp);
                    }
                }
            }
            using (GraphicsPath p = Theme.RoundRectF(r, radius))
            using (SolidBrush b = new SolidBrush(fill))
            {
                g.FillPath(b, p);
            }
            if (border.A > 0)
            {
                using (GraphicsPath p = Theme.RoundRectF(r, radius))
                using (Pen pen = new Pen(border, 1.2f))
                {
                    g.DrawPath(pen, p);
                }
            }
        }

        public static Pen MakePen(Color c, float w)
        {
            Pen p = new Pen(c, w);
            p.StartCap = LineCap.Round;
            p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            return p;
        }

        public static void IconDrop(Graphics g, RectangleF r, Color c1, Color c2)
        {
            using (GraphicsPath dp = Theme.DropPath(r))
            using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(0, r.Top), new PointF(0, r.Bottom), c1, c2))
            {
                g.FillPath(lb, dp);
            }
        }

        public static void IconDropSolid(Graphics g, RectangleF r, Color c)
        {
            using (GraphicsPath dp = Theme.DropPath(r))
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillPath(b, dp);
            }
        }

        public static void IconGrid(Graphics g, RectangleF r, Color c)
        {
            float s = r.Width * 0.36f;
            float gap = r.Width - s * 2f; if (gap < 2f) gap = 2f;
            float x0 = r.X + (r.Width - (s * 2f + gap)) / 2f;
            float y0 = r.Y + (r.Height - (s * 2f + gap)) / 2f;
            float rad = Math.Max(2f, s * 0.32f);
            using (Pen p = MakePen(c, Math.Max(1.6f, r.Width * 0.085f)))
            {
                for (int i = 0; i < 2; i++)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        using (GraphicsPath gp = Theme.RoundRectF(new RectangleF(x0 + i * (s + gap), y0 + j * (s + gap), s, s), rad))
                        {
                            g.DrawPath(p, gp);
                        }
                    }
                }
            }
        }

        public static void IconSliders(Graphics g, RectangleF r, Color c, Color bg)
        {
            float lw = Math.Max(1.6f, r.Width * 0.085f);
            float y1 = r.Y + r.Height * 0.32f, y2 = r.Y + r.Height * 0.68f;
            float xL = r.X + r.Width * 0.08f, xR = r.Right - r.Width * 0.08f;
            using (Pen p = MakePen(c, lw))
            {
                g.DrawLine(p, xL, y1, xR, y1);
                g.DrawLine(p, xL, y2, xR, y2);
            }
            float kr = r.Width * 0.14f;
            float k1x = r.X + r.Width * 0.36f, k2x = r.X + r.Width * 0.64f;
            using (SolidBrush b = new SolidBrush(bg))
            {
                g.FillEllipse(b, k1x - kr, y1 - kr, kr * 2f, kr * 2f);
                g.FillEllipse(b, k2x - kr, y2 - kr, kr * 2f, kr * 2f);
            }
            using (Pen p = MakePen(c, lw))
            {
                g.DrawEllipse(p, k1x - kr, y1 - kr, kr * 2f, kr * 2f);
                g.DrawEllipse(p, k2x - kr, y2 - kr, kr * 2f, kr * 2f);
            }
        }

        public static void IconTrayDown(Graphics g, RectangleF r, Color c)
        {
            float lw = Math.Max(1.6f, r.Width * 0.085f);
            float cx = r.X + r.Width / 2f;
            using (Pen p = MakePen(c, lw))
            {
                g.DrawLine(p, cx, r.Y + r.Height * 0.08f, cx, r.Y + r.Height * 0.56f);
                g.DrawLine(p, cx - r.Width * 0.17f, r.Y + r.Height * 0.38f, cx, r.Y + r.Height * 0.58f);
                g.DrawLine(p, cx + r.Width * 0.17f, r.Y + r.Height * 0.38f, cx, r.Y + r.Height * 0.58f);
                g.DrawLine(p, r.X + r.Width * 0.10f, r.Y + r.Height * 0.70f, r.X + r.Width * 0.10f, r.Y + r.Height * 0.90f);
                g.DrawLine(p, r.X + r.Width * 0.10f, r.Y + r.Height * 0.90f, r.X + r.Width * 0.90f, r.Y + r.Height * 0.90f);
                g.DrawLine(p, r.X + r.Width * 0.90f, r.Y + r.Height * 0.90f, r.X + r.Width * 0.90f, r.Y + r.Height * 0.70f);
            }
        }

        public static void IconPower(Graphics g, RectangleF r, Color c)
        {
            float lw = Math.Max(1.6f, r.Width * 0.085f);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height * 0.56f;
            float rad = r.Width * 0.34f;
            using (Pen p = MakePen(c, lw))
            {
                g.DrawArc(p, cx - rad, cy - rad, rad * 2f, rad * 2f, -52f, 284f);
                g.DrawLine(p, cx, r.Y + r.Height * 0.10f, cx, cy - rad * 0.15f);
            }
        }

        public static void IconClock(Graphics g, RectangleF r, Color c)
        {
            float lw = Math.Max(1.7f, r.Width * 0.085f);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, rad = r.Width * 0.40f;
            using (Pen p = MakePen(c, lw))
            {
                g.DrawEllipse(p, cx - rad, cy - rad, rad * 2f, rad * 2f);
                g.DrawLine(p, cx, cy, cx, cy - rad * 0.55f);
                g.DrawLine(p, cx, cy, cx + rad * 0.42f, cy + rad * 0.12f);
            }
        }

        public static void IconTarget(Graphics g, RectangleF r, Color c)
        {
            float lw = Math.Max(1.7f, r.Width * 0.085f);
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, rad = r.Width * 0.40f;
            using (Pen p = MakePen(c, lw))
            {
                g.DrawEllipse(p, cx - rad, cy - rad, rad * 2f, rad * 2f);
                g.DrawEllipse(p, cx - rad * 0.55f, cy - rad * 0.55f, rad * 1.1f, rad * 1.1f);
            }
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillEllipse(b, cx - rad * 0.16f, cy - rad * 0.16f, rad * 0.32f, rad * 0.32f);
            }
        }

        public static void IconTrend(Graphics g, RectangleF r, Color c)
        {
            float lw = Math.Max(1.7f, r.Width * 0.085f);
            PointF[] pts = new PointF[] {
                new PointF(r.X + r.Width * 0.10f, r.Y + r.Height * 0.68f),
                new PointF(r.X + r.Width * 0.38f, r.Y + r.Height * 0.42f),
                new PointF(r.X + r.Width * 0.58f, r.Y + r.Height * 0.58f),
                new PointF(r.X + r.Width * 0.90f, r.Y + r.Height * 0.24f)
            };
            using (Pen p = MakePen(c, lw))
            {
                g.DrawLines(p, pts);
                g.DrawLine(p, r.X + r.Width * 0.64f, r.Y + r.Height * 0.24f, r.X + r.Width * 0.90f, r.Y + r.Height * 0.24f);
                g.DrawLine(p, r.X + r.Width * 0.90f, r.Y + r.Height * 0.24f, r.X + r.Width * 0.90f, r.Y + r.Height * 0.48f);
            }
        }

        public static void IconCheck(Graphics g, RectangleF r, Color c, float w)
        {
            using (Pen p = MakePen(c, w))
            {
                g.DrawLines(p, new PointF[] {
                    new PointF(r.X + r.Width * 0.16f, r.Y + r.Height * 0.54f),
                    new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.78f),
                    new PointF(r.X + r.Width * 0.86f, r.Y + r.Height * 0.24f)
                });
            }
        }

        /// <summary>窗口底色：淡紫蓝渐变 + 两个柔光圆</summary>
        /// <summary>无边框圆角窗口的渐变背景：最外 1.5px 先铺实色描边，再在内侧圆角区域画渐变，
        /// 避免抗锯齿在窗口最外缘与未绘制像素混合而出现黑线。</summary>
        public static void DrawAppBackground(Graphics g, Rectangle r, int cornerRadius)
        {
            using (SolidBrush edge = new SolidBrush(Theme.WindowEdge))
            {
                g.FillRectangle(edge, r);
            }
            GraphicsState state = g.Save();
            float inset = 1.5f;
            using (GraphicsPath clip = Theme.RoundRectF(new RectangleF(r.Left + inset, r.Top + inset,
                       r.Width - inset * 2f, r.Height - inset * 2f), Math.Max(1f, cornerRadius - inset)))
            {
                g.SetClip(clip, CombineMode.Intersect);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush bg = new LinearGradientBrush(new Point(r.Left, r.Top), new Point(r.Right, r.Bottom), Theme.BgStart, Theme.BgEnd))
                {
                    g.FillRectangle(bg, r);
                }
                DrawGlow(g, new RectangleF(r.Right - 420, r.Top - 180, 520, 520), Color.FromArgb(46, 124, 92, 255));
                DrawGlow(g, new RectangleF(r.Left - 200, r.Bottom - 300, 440, 440), Color.FromArgb(34, 167, 139, 250));
                DrawGlow(g, new RectangleF(r.Left + 380, r.Bottom - 200, 360, 360), Color.FromArgb(28, 96, 165, 250));
            }
            g.Restore(state);
        }

        private static void DrawGlow(Graphics g, RectangleF rect, Color color)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(rect);
                using (PathGradientBrush pg = new PathGradientBrush(p))
                {
                    pg.CenterColor = color;
                    pg.SurroundColors = new Color[] { Color.FromArgb(0, color.R, color.G, color.B) };
                    g.FillPath(pg, p);
                }
            }
        }
    }

    /// <summary>胶囊按钮：支持纯色/渐变、描边、悬停与按下反馈</summary>
    public class RoundedButton : Button
    {
        public Color FillColor = Theme.BrandBlue;
        public Color FillColor2 = Color.Empty;   // 非空时水平渐变
        public Color HoverColor = Theme.BrandBlueDark;
        public Color TextColor = Color.White;
        public Color OutlineColor = Color.Empty;
        public int Radius = 19;
        private bool hover;
        private bool down;

        public RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.White;
            Font = Theme.F(10f, true);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        private static Color Shift(Color c, float k)
        {
            if (k == 0f) return c;
            int r = (int)Math.Max(0, Math.Min(255, c.R - 255 * k));
            int gg = (int)Math.Max(0, Math.Min(255, c.G - 255 * k));
            int b = (int)Math.Max(0, Math.Min(255, c.B - 255 * k));
            return Color.FromArgb(c.A, r, gg, b);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { down = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { down = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);

            Color c1, c2;
            if (!Enabled)
            {
                c1 = Color.FromArgb(210, 214, 228);
                c2 = c1;
            }
            else if (!FillColor2.IsEmpty)
            {
                float k = down ? 0.12f : (hover ? 0.07f : 0f);
                c1 = Shift(FillColor, k);
                c2 = Shift(FillColor2, k);
            }
            else
            {
                if (down) c1 = ControlPaint.Dark(hover ? HoverColor : FillColor, 0.06f);
                else c1 = hover ? HoverColor : FillColor;
                c2 = c1;
            }

            RectangleF r = new RectangleF(0, 0, Width - 1f, Height - 1f);
            using (GraphicsPath p = Theme.RoundRectF(r, Radius))
            {
                if (c1 == c2)
                {
                    using (SolidBrush b = new SolidBrush(c1)) g.FillPath(b, p);
                }
                else
                {
                    using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(0, 0), new PointF(Math.Max(1, Width), 0), c1, c2))
                    {
                        g.FillPath(lb, p);
                    }
                }
                if (!OutlineColor.IsEmpty)
                {
                    using (Pen pen = new Pen(Enabled ? OutlineColor : Theme.FieldBorder, 1.3f))
                    {
                        g.DrawPath(pen, p);
                    }
                }
            }

            Color fore = Enabled ? TextColor : Color.FromArgb(250, 250, 255);
            Gfx.Text(g, Text, Font, fore, new RectangleF(0, 0, Width, Height), StringAlignment.Center, StringAlignment.Center);
        }
    }

    /// <summary>白色圆角卡片容器</summary>
    public class CardPanel : Panel
    {
        public Color Fill = Color.White;
        public Color Stroke = Theme.CardBorder;
        public int Radius = 16;
        public bool Shadow = true;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath p = Theme.RoundRect(new Rectangle(0, 0, Width, Height), Radius))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Color.White); // 圆角外区域由父级/区域裁剪
            using (GraphicsPath p = Theme.RoundRectF(new RectangleF(0.6f, 0.6f, Width - 1.2f, Height - 1.2f), Radius))
            using (SolidBrush b = new SolidBrush(Fill))
            {
                g.FillPath(b, p);
            }
            using (GraphicsPath p2 = Theme.RoundRectF(new RectangleF(0.6f, 0.6f, Width - 1.2f, Height - 1.2f), Radius))
            using (Pen pen = new Pen(Stroke, 1.2f))
            {
                g.DrawPath(pen, p2);
            }
        }
    }

    /// <summary>圆角进度条，Value 取 0–100</summary>
    public class ProgressBarEx : Control
    {
        private int _value;
        public Color TrackColor = Theme.Track;
        public Color FillStart = Theme.BrandBlue;
        public Color FillEnd = Theme.BrandViolet;

        public ProgressBarEx()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(0, Math.Min(100, value));
                if (v != _value) { _value = v; Invalidate(); }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Height;
            int rad = h / 2;
            using (GraphicsPath bg = Theme.RoundRect(new Rectangle(0, 0, Width, h), rad))
            using (SolidBrush bb = new SolidBrush(TrackColor))
            {
                g.FillPath(bb, bg);
            }
            if (_value > 0)
            {
                int w = (int)Math.Round(Width * (_value / 100.0));
                if (w < h) w = Math.Min(h, Width);
                if (_value >= 100) w = Width;
                using (GraphicsPath fg = Theme.RoundRect(new Rectangle(0, 0, w, h), rad))
                using (LinearGradientBrush lb = new LinearGradientBrush(
                           new Point(0, 0), new Point(Math.Max(1, Width), 0), FillStart, FillEnd))
                {
                    g.FillPath(lb, fg);
                }
            }
        }
    }

    /// <summary>胶囊开关</summary>
    public class ToggleSwitch : Control
    {
        private bool _checked;
        public event EventHandler CheckedChanged;
        public Color OnColor = Theme.BrandBlue;
        public Color OnColor2 = Theme.BrandViolet;
        public Color OffColor = Color.FromArgb(214, 219, 234);
        private bool hover;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(46, 26);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled) Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF track = new RectangleF(0, 1, Width - 1f, Height - 2f);
            float rad = track.Height / 2f;
            using (GraphicsPath tp = Theme.RoundRectF(track, rad))
            {
                if (_checked && Enabled)
                {
                    using (LinearGradientBrush lb = new LinearGradientBrush(track, OnColor, OnColor2, 0f))
                    {
                        g.FillPath(lb, tp);
                    }
                }
                else
                {
                    Color off = !Enabled ? Color.FromArgb(232, 235, 243) : (hover ? Color.FromArgb(198, 204, 224) : OffColor);
                    using (SolidBrush b = new SolidBrush(off)) g.FillPath(b, tp);
                }
            }
            float d = Height - 6f;
            float kx = _checked ? Width - 3f - d : 3f;
            using (SolidBrush kb = new SolidBrush(Color.White))
            {
                g.FillEllipse(kb, kx, 3f, d, d);
            }
            using (Pen kp = new Pen(Color.FromArgb(40, 50, 80, 60), 1f))
            {
                g.DrawEllipse(kp, kx, 3f, d, d);
            }
        }
    }

    /// <summary>时间步进器：圆角框显示 HH:mm，右侧上下箭头每次 ±StepMinutes，支持滚轮与方向键</summary>
    public class TimeStepper : Control
    {
        private int _minutes;
        private bool hoverUp, hoverDown;
        public int StepMinutes = 15;
        public event EventHandler ValueChanged;

        public TimeStepper()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(98, 34);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            TabStop = true;
            Font = Theme.F(10f, true);
        }

        public int Minutes
        {
            get { return _minutes; }
            set
            {
                int v = ((value % 1440) + 1440) % 1440;
                if (v != _minutes)
                {
                    _minutes = v;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public string TextValue
        {
            get
            {
                int h = _minutes / 60, m = _minutes % 60;
                return h.ToString("00") + ":" + m.ToString("00");
            }
        }

        private void Add(int delta)
        {
            if (!Enabled) return;
            int v = (((_minutes + delta) % 1440) + 1440) % 1440;
            if (v != _minutes)
            {
                _minutes = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Up || keyData == Keys.Down) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up) { Add(StepMinutes); e.Handled = true; }
            else if (e.KeyCode == Keys.Down) { Add(-StepMinutes); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Add(e.Delta > 0 ? StepMinutes : -StepMinutes);
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool up = IsUp(e.Location), dn = IsDown(e.Location);
            if (up != hoverUp || dn != hoverDown) { hoverUp = up; hoverDown = dn; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverUp = hoverDown = false; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (IsUp(e.Location)) Add(StepMinutes);
            else if (IsDown(e.Location)) Add(-StepMinutes);
            base.OnMouseDown(e);
        }

        private bool IsUp(Point p) { return Enabled && p.X >= Width - 28 && p.Y < Height / 2; }
        private bool IsDown(Point p) { return Enabled && p.X >= Width - 28 && p.Y >= Height / 2; }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { hoverUp = hoverDown = false; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF box = new RectangleF(0.6f, 0.6f, Width - 1.4f, Height - 1.4f);
            using (GraphicsPath p = Theme.RoundRectF(box, 9f))
            {
                using (SolidBrush b = new SolidBrush(Enabled ? Theme.FieldBg : Color.FromArgb(246, 247, 250)))
                {
                    g.FillPath(b, p);
                }
                Color bc = !Enabled ? Color.FromArgb(236, 238, 246) : (Focused ? Theme.BrandBlue : Theme.FieldBorder);
                using (Pen pen = new Pen(bc, Focused ? 1.6f : 1.2f))
                {
                    g.DrawPath(pen, p);
                }
            }
            Gfx.Text(g, TextValue, Font, Enabled ? Theme.TextDark : Theme.TextLight,
                new RectangleF(12, 0, Width - 40, Height), StringAlignment.Near, StringAlignment.Center);

            Color ac = Enabled ? Theme.TextGray : Color.FromArgb(201, 205, 219);
            Color upc = hoverUp ? Theme.BrandBlue : ac;
            Color dnc = hoverDown ? Theme.BrandBlue : ac;
            float ax = Width - 15f, ay1 = Height * 0.34f, ay2 = Height * 0.66f, s = 4f;
            using (Pen p1 = Gfx.MakePen(upc, 1.7f))
            {
                g.DrawLines(p1, new PointF[] { new PointF(ax - s, ay1 + s * 0.6f), new PointF(ax, ay1 - s * 0.6f), new PointF(ax + s, ay1 + s * 0.6f) });
            }
            using (Pen p2 = Gfx.MakePen(dnc, 1.7f))
            {
                g.DrawLines(p2, new PointF[] { new PointF(ax - s, ay2 - s * 0.6f), new PointF(ax, ay2 + s * 0.6f), new PointF(ax + s, ay2 - s * 0.6f) });
            }
        }
    }
}
