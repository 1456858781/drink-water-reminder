using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DrinkWaterReminder
{
    /// <summary>左侧导航栏：Logo + 菜单 + 状态卡片</summary>
    public class SidebarPanel : Control
    {
        public event EventHandler SettingsClicked;
        public event EventHandler HideClicked;
        public event EventHandler ExitClicked;

        private int hoverIndex = -1;
        private string statusText = "自动提醒中";
        private Color statusDot = Theme.Success;
        private readonly Rectangle[] itemRects = new Rectangle[4];
        private readonly string[] itemTitles = { "今日概览", "设置", "隐藏到托盘", "退出程序" };

        public SidebarPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Font = Theme.F(9.5f);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            for (int i = 0; i < 4; i++)
            {
                itemRects[i] = new Rectangle(14, 112 + i * 48, Width - 28, 42);
            }
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath p = Theme.RoundRect(new Rectangle(0, 0, Width, Height), 16))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        public void SetStatus(string text)
        {
            string t = text ?? "";
            if (t == statusText) return;
            statusText = t;
            if (t.Contains("暂停")) statusDot = Theme.Orange;
            else if (t.Contains("休息") || t.Contains("非工作") || t.Contains("结束")) statusDot = Theme.BrandViolet;
            else statusDot = Theme.Success;
            Invalidate();
        }

        private int HitIndex(Point p)
        {
            for (int i = 0; i < 4; i++)
            {
                if (itemRects[i].Contains(p)) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitIndex(e.Location);
            if (idx == hoverIndex) return;
            hoverIndex = idx;
            Cursor = idx >= 1 ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIndex = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int idx = HitIndex(e.Location);
            if (idx == 1 && SettingsClicked != null) SettingsClicked(this, EventArgs.Empty);
            else if (idx == 2 && HideClicked != null) HideClicked(this, EventArgs.Empty);
            else if (idx == 3 && ExitClicked != null) ExitClicked(this, EventArgs.Empty);
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            using (GraphicsPath bp = Theme.RoundRectF(new RectangleF(0.6f, 0.6f, Width - 1.2f, Height - 1.2f), 16f))
            using (Pen pen = new Pen(Theme.CardBorder, 1.2f))
            {
                g.DrawPath(pen, bp);
            }

            // Logo 徽章
            RectangleF badge = new RectangleF(16, 18, 40, 40);
            using (GraphicsPath gp = Theme.RoundRectF(badge, 12f))
            using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(badge.Left, badge.Top), new PointF(badge.Right, badge.Bottom), Color.FromArgb(91, 123, 255), Color.FromArgb(128, 90, 255)))
            {
                g.FillPath(lb, gp);
            }
            Gfx.IconDropSolid(g, new RectangleF(badge.X + 13.5f, badge.Y + 9.5f, 13, 21), Color.White);

            Gfx.Text(g, "喝水智能提醒", Theme.F(11.5f, true), Theme.TextDark, new RectangleF(66, 16, 112, 24), Gfx.Near, Gfx.Center);
            Gfx.Text(g, "WATER REMINDER", Theme.F(6.5f, true), Theme.TextLight, new RectangleF(67, 40, 112, 14), Gfx.Near, Gfx.Center);

            Gfx.Text(g, "功能菜单", Theme.F(8f), Theme.TextLight, new RectangleF(24, 86, 100, 16), Gfx.Near, Gfx.Center);

            for (int i = 0; i < 4; i++)
            {
                Rectangle r = itemRects[i];
                bool active = i == 0;
                bool hover = i == hoverIndex && i > 0;
                Color bg = active ? Theme.BrandSoft : (hover ? Color.FromArgb(245, 246, 253) : Color.White);
                Color fg = active ? Theme.BrandBlue : (hover ? Theme.BrandBlue : (i == 3 && hover ? Theme.Red : Theme.TextBody));
                Color iconColor = active ? Theme.BrandBlue : (i == 3 && hover ? Theme.Red : (hover ? Theme.BrandBlue : Theme.TextGray));
                if (i == 1 && hover) { bg = Color.FromArgb(245, 246, 253); fg = Theme.BrandBlue; iconColor = Theme.BrandBlue; }

                if (active || hover)
                {
                    using (GraphicsPath ip = Theme.RoundRectF(new RectangleF(r.X, r.Y, r.Width, r.Height), 12f))
                    using (SolidBrush ib = new SolidBrush(i == 3 && hover ? Theme.RedBg : bg))
                    {
                        g.FillPath(ib, ip);
                    }
                }

                RectangleF ir = new RectangleF(r.X + 12, r.Y + 11, 20, 20);
                if (i == 0) Gfx.IconGrid(g, ir, iconColor);
                else if (i == 1) Gfx.IconSliders(g, ir, iconColor, active || hover ? bg : Color.White);
                else if (i == 2) Gfx.IconTrayDown(g, ir, iconColor);
                else Gfx.IconPower(g, ir, iconColor);

                Gfx.Text(g, itemTitles[i], Theme.F(9.5f, active || hover), fg,
                    new RectangleF(r.X + 42, r.Y, r.Width - 42, r.Height), Gfx.Near, Gfx.Center);
            }

            // 底部状态卡片
            RectangleF sr = new RectangleF(14, Height - 14 - 86, Width - 28, 86);
            using (GraphicsPath sp = Theme.RoundRectF(sr, 14f))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(246, 248, 254)))
            {
                g.FillPath(sb, sp);
            }
            using (GraphicsPath sp2 = Theme.RoundRectF(sr, 14f))
            using (Pen spen = new Pen(Color.FromArgb(233, 237, 251), 1.2f))
            {
                g.DrawPath(spen, sp2);
            }
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(46, statusDot)))
            {
                g.FillEllipse(halo, sr.X + 14, sr.Y + 16, 18, 18);
            }
            using (SolidBrush dot = new SolidBrush(statusDot))
            {
                g.FillEllipse(dot, sr.X + 19, sr.Y + 21, 8, 8);
            }
            Gfx.Text(g, statusText, Theme.F(9.5f, true), Theme.TextDark, new RectangleF(sr.X + 38, sr.Y + 14, sr.Width - 46, 22), Gfx.Near, Gfx.Center);
            Gfx.Text(g, "数据仅保存在本机", Theme.F(8f), Theme.TextGray, new RectangleF(sr.X + 16, sr.Y + 44, sr.Width - 24, 18), Gfx.Near, Gfx.Center);
            Gfx.Text(g, "不联网 · 不上传", Theme.F(8f), Theme.TextLight, new RectangleF(sr.X + 16, sr.Y + 62, sr.Width - 24, 16), Gfx.Near, Gfx.Center);
        }
    }

    /// <summary>近 7 天记录：竖向圆角柱状图，今天高亮</summary>
    public class WeekChart : Control
    {
        private Dictionary<string, DayRecord> history;
        private DateTime today = DateTime.Today;
        private int targetCups = 8;
        private int goalMl = 2000;
        private int cupMl = 250;

        public WeekChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        public void Bind(Dictionary<string, DayRecord> h, DateTime todayDate, int target, int goal, int cup)
        {
            history = h;
            today = todayDate;
            targetCups = Math.Max(1, target);
            goalMl = Math.Max(1, goal);
            cupMl = Math.Max(1, cup);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            if (history == null) return;

            float h = Height;
            float colW = Width / 7f;
            string[] weekNames = { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };
            float barW = 18f;
            float barTop = 24f;
            float barBottom = h - 38f;
            float barH = barBottom - barTop;
            if (barH < 20f) barH = 20f;

            for (int i = 0; i < 7; i++)
            {
                DateTime d = today.AddDays(-6 + i);
                string key = d.ToString("yyyy-MM-dd");
                DayRecord rec;
                int ml = 0;
                if (history.TryGetValue(key, out rec) && rec != null) ml = Math.Max(0, rec.Ml);
                int cups = ml <= 0 ? 0 : Math.Max(1, (int)Math.Round(ml / (double)cupMl, MidpointRounding.AwayFromZero));

                float cx = colW * i + colW / 2f;
                bool isToday = i == 6;
                bool done = ml >= goalMl && ml > 0;

                if (isToday)
                {
                    using (GraphicsPath hp = Theme.RoundRectF(new RectangleF(colW * i + 8, 0, colW - 16, h), 12f))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(243, 245, 255)))
                    {
                        g.FillPath(hb, hp);
                    }
                }

                Color valColor = cups == 0 ? Theme.TextLight : (done ? Theme.Success : (isToday ? Theme.BrandBlue : Theme.TextDark));
                Gfx.Text(g, cups.ToString(), Theme.F(11f, true), valColor, new RectangleF(cx - 30, 4, 60, 18), Gfx.Center, Gfx.Center);

                RectangleF track = new RectangleF(cx - barW / 2f, barTop, barW, barH);
                using (GraphicsPath tp = Theme.RoundRectF(track, barW / 2f))
                using (SolidBrush tb = new SolidBrush(Theme.Track))
                {
                    g.FillPath(tb, tp);
                }
                if (cups > 0)
                {
                    double ratio = Math.Min(1.0, ml / (double)goalMl);
                    float fh = (float)(barH * ratio);
                    if (fh < barW) fh = Math.Min(barW, barH);
                    if (done) fh = barH;
                    RectangleF fr = new RectangleF(cx - barW / 2f, barBottom - fh, barW, fh);
                    Color topC = done ? Color.FromArgb(64, 224, 180) : Color.FromArgb(124, 150, 255);
                    Color botC = done ? Color.FromArgb(18, 184, 134) : Color.FromArgb(124, 92, 255);
                    using (GraphicsPath fp = Theme.RoundRectF(fr, barW / 2f))
                    using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(0, barBottom - fh), new PointF(0, barBottom), topC, botC))
                    {
                        g.FillPath(lb, fp);
                    }
                }

                string dayStr = isToday ? "今天" : weekNames[(int)d.DayOfWeek];
                Gfx.Text(g, dayStr, Theme.F(9f, isToday), isToday ? Theme.BrandBlue : Theme.TextBody,
                    new RectangleF(cx - 36, barBottom + 5, 72, 16), Gfx.Center, Gfx.Center);
                Gfx.Text(g, d.ToString("MM-dd"), Theme.F(7.5f), Theme.TextLight,
                    new RectangleF(cx - 36, barBottom + 21, 72, 14), Gfx.Center, Gfx.Center);
            }
        }
    }

    /// <summary>主界面：无边框圆角窗口 = 左侧导航 + 右侧概览</summary>
    public class MainForm : Form
    {
        public event EventHandler AddCupClicked;
        public event EventHandler SettingsClicked;
        public event EventHandler HiddenToTray;
        public event EventHandler ExitClicked;

        private const int SW = 920;
        private const int SH = 660;

        private SidebarPanel sidebar;
        private RoundedButton btnAdd;
        private WeekChart chart;

        private Settings settings = new Settings();
        private int cups;
        private int ml;
        private int goalMl = 2000;
        private int targetCups = 8;
        private string nextText = "";
        private Dictionary<string, DayRecord> history = new Dictionary<string, DayRecord>();
        private DateTime today = DateTime.Today;
        private bool allowClose;

        private static readonly Font FTitle = Theme.F(20f, true);
        private static readonly Font FSub = Theme.F(9.5f);
        private static readonly Font FHeroSmall = Theme.F(10f);
        private static readonly Font FHeroBig = Theme.F(30f, true);
        private static readonly Font FHeroSub = Theme.F(9.5f);
        private static readonly Font FRing = Theme.F(14f, true);
        private static readonly Font FStatLabel = Theme.F(8.5f);
        private static readonly Font FStatValue = Theme.F(14f, true);
        private static readonly Font FCardCaption = Theme.F(8.5f);
        private static readonly Font FCardValue = Theme.F(10.5f, true);
        private static readonly Font FCardTitle = Theme.F(11f, true);
        private static readonly Font FLegend = Theme.F(8.5f);
        private static readonly Font FClose = Theme.F(9f, true);
        private static readonly Rectangle CloseRect = new Rectangle(870, 16, 32, 32);
        private bool closeHover;

        public MainForm()
        {
            Text = "喝水智能提醒";
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(SW, SH);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.BgStart;
            Icon = Theme.AppIcon;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            sidebar = new SidebarPanel();
            sidebar.Location = new Point(14, 14);
            sidebar.Size = new Size(182, SH - 28);
            sidebar.SettingsClicked += delegate { if (SettingsClicked != null) SettingsClicked(this, EventArgs.Empty); };
            sidebar.HideClicked += delegate
            {
                Hide();
                if (HiddenToTray != null) HiddenToTray(this, EventArgs.Empty);
            };
            sidebar.ExitClicked += delegate { if (ExitClicked != null) ExitClicked(this, EventArgs.Empty); };
            Controls.Add(sidebar);

            chart = new WeekChart();
            chart.Location = new Point(234, 498);
            chart.Size = new Size(646, 130);
            Controls.Add(chart);

            btnAdd = new RoundedButton();
            btnAdd.Text = "我现在喝了一杯（+250 ml）";
            btnAdd.FillColor = Theme.BrandBlue;
            btnAdd.FillColor2 = Theme.BrandViolet;
            btnAdd.TextColor = Color.White;
            btnAdd.Font = Theme.F(10.5f, true);
            btnAdd.Radius = 22;
            btnAdd.Location = new Point(628, 381);
            btnAdd.Size = new Size(244, 44);
            btnAdd.BackColor = Color.White;
            btnAdd.Click += delegate { if (AddCupClicked != null) AddCupClicked(this, EventArgs.Empty); };
            Controls.Add(btnAdd);
        }

        public void RefreshView(Settings s, int cups, int ml, int targetCups, string nextText, string statusText,
                                Dictionary<string, DayRecord> history, DateTime today)
        {
            this.settings = s;
            this.cups = cups;
            this.ml = ml;
            this.goalMl = Math.Max(1, s.DailyGoalMl);
            this.targetCups = Math.Max(1, targetCups);
            this.nextText = nextText ?? "";
            this.history = history ?? new Dictionary<string, DayRecord>();
            this.today = today;
            btnAdd.Text = string.Format("我现在喝了一杯（+{0} ml）", s.CupMl);
            sidebar.SetStatus(statusText);
            chart.Bind(this.history, today, this.targetCups, this.goalMl, Math.Max(1, s.CupMl));
            Invalidate();
        }

        private int Pct
        {
            get { return goalMl > 0 ? Math.Min(100, (int)Math.Round(ml * 100.0 / goalMl)) : 0; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath p = Theme.RoundRect(new Rectangle(0, 0, Width, Height), 18))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x0084 && (int)m.Result == 1) // WM_NCHITTEST -> HTCLIENT
            {
                Point cp = PointToClient(Cursor.Position);
                if (cp.Y >= 0 && cp.Y < 78 && cp.X < 840)
                {
                    m.Result = (IntPtr)2; // HTCAPTION：顶部区域可拖动窗口
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = CloseRect.Contains(e.Location);
            if (h != closeHover)
            {
                closeHover = h;
                Cursor = h ? Cursors.Hand : Cursors.Default;
                Invalidate(CloseRect);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (closeHover)
            {
                closeHover = false;
                Cursor = Cursors.Default;
                Invalidate(CloseRect);
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && CloseRect.Contains(e.Location))
            {
                Hide();
                if (HiddenToTray != null) HiddenToTray(this, EventArgs.Empty);
                return;
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Gfx.DrawAppBackground(e.Graphics, new Rectangle(0, 0, Width, Height), 18);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawHeader(g);
            DrawHero(g);
            DrawStat(g, new RectangleF(220, 262, 214, 84), Theme.BlueBg, Theme.BrandBlue, 0, "已喝水量", string.Format("{0} ml", ml));
            DrawStat(g, new RectangleF(450, 262, 214, 84), Theme.PurpleBg, Theme.BrandViolet, 1, "每日目标", string.Format("{0} ml", settings.DailyGoalMl));
            DrawStat(g, new RectangleF(680, 262, 214, 84), Theme.SuccessBg, Theme.Success, 2, "完成度", Pct + "%");
            DrawAction(g);
            DrawWeekFrame(g);
            DrawClose(g);
        }

        private void DrawClose(Graphics g)
        {
            RectangleF r = new RectangleF(CloseRect.X, CloseRect.Y, CloseRect.Width, CloseRect.Height);
            if (closeHover)
            {
                using (GraphicsPath p = Theme.RoundRectF(r, 16f))
                using (SolidBrush b = new SolidBrush(Theme.RedBg))
                {
                    g.FillPath(b, p);
                }
            }
            Gfx.Text(g, "\u2715", FClose, closeHover ? Theme.Red : Theme.TextGray, r, Gfx.Center, Gfx.Center);
        }

        private void DrawHeader(Graphics g)
        {
            string[] weekNames = { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };
            Gfx.Text(g, "今日概览", FTitle, Theme.TextDark, new RectangleF(220, 16, 320, 38), Gfx.Near, Gfx.Center);
            string sub = today.ToString("M月d日") + " " + weekNames[(int)today.DayOfWeek] + "  ·  按时喝水，上班也能照顾好自己";
            Gfx.Text(g, sub, FSub, Theme.TextGray, new RectangleF(222, 55, 560, 22), Gfx.Near, Gfx.Center);
        }

        private void DrawHero(Graphics g)
        {
            RectangleF hr = new RectangleF(220, 90, 674, 158);
            using (GraphicsPath hp = Theme.RoundRectF(hr, 18f))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(hr.Left, hr.Top), new PointF(hr.Right, hr.Bottom), Color.FromArgb(91, 123, 255), Color.FromArgb(128, 90, 255)))
                {
                    g.FillPath(lb, hp);
                }
                GraphicsState st = g.Save();
                g.SetClip(hp, CombineMode.Intersect);
                using (SolidBrush d1 = new SolidBrush(Color.FromArgb(22, 255, 255, 255))) g.FillEllipse(d1, hr.Right - 210, hr.Top - 120, 300, 300);
                using (SolidBrush d2 = new SolidBrush(Color.FromArgb(16, 255, 255, 255))) g.FillEllipse(d2, hr.Right - 310, hr.Bottom - 70, 210, 210);
                using (SolidBrush d3 = new SolidBrush(Color.FromArgb(14, 255, 255, 255))) g.FillEllipse(d3, hr.Left - 70, hr.Top + 86, 190, 190);
                g.Restore(st);
            }

            Gfx.Text(g, "今日饮水进度", FHeroSmall, Color.FromArgb(232, 255, 255, 255), new RectangleF(hr.X + 26, hr.Y + 14, 240, 20), Gfx.Near, Gfx.Center);
            string big = string.Format("{0} / {1} ml", ml, goalMl);
            Gfx.Text(g, big, FHeroBig, Color.White, new RectangleF(hr.X + 22, hr.Y + 32, 420, 50), Gfx.Near, Gfx.Center);
            string subHero = ml >= goalMl
                ? "今日目标已完成，太棒了！"
                : string.Format("已喝 {0} 杯 · 还差 {1} ml 达标", cups, Math.Max(0, goalMl - ml));
            Gfx.Text(g, subHero, FHeroSub, Color.FromArgb(226, 255, 255, 255), new RectangleF(hr.X + 26, hr.Y + 90, 440, 22), Gfx.Near, Gfx.Center);

            float barX = hr.X + 26, barY = hr.Y + 124, barW = 600, barH = 12;
            using (GraphicsPath tp = Theme.RoundRectF(new RectangleF(barX, barY, barW, barH), 6f))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(76, 255, 255, 255)))
            {
                g.FillPath(tb, tp);
            }
            int pct = Pct;
            if (pct > 0)
            {
                float fw = (float)(barW * pct / 100.0);
                if (fw < barH) fw = barH;
                if (pct >= 100) fw = barW;
                using (GraphicsPath fp = Theme.RoundRectF(new RectangleF(barX, barY, fw, barH), 6f))
                using (SolidBrush fb = new SolidBrush(Color.White))
                {
                    g.FillPath(fb, fp);
                }
            }

            // 右侧环形进度
            float rcx = hr.Right - 86, rcy = hr.Y + 79, rr = 38f;
            using (Pen track = new Pen(Color.FromArgb(84, 255, 255, 255), 9f))
            {
                track.StartCap = LineCap.Round;
                track.EndCap = LineCap.Round;
                g.DrawEllipse(track, rcx - rr, rcy - rr, rr * 2f, rr * 2f);
            }
            if (pct > 0)
            {
                using (Pen ap = new Pen(Color.White, 9f))
                {
                    ap.StartCap = LineCap.Round;
                    ap.EndCap = LineCap.Round;
                    g.DrawArc(ap, rcx - rr, rcy - rr, rr * 2f, rr * 2f, -90f, 360f * pct / 100f);
                }
            }
            Gfx.Text(g, pct + "%", FRing, Color.White, new RectangleF(rcx - 40, rcy - 14, 80, 28), Gfx.Center, Gfx.Center);
        }

        private void DrawStat(Graphics g, RectangleF r, Color chipBg, Color iconColor, int iconKind, string label, string value)
        {
            Gfx.Card(g, r, 16f, Color.White, Theme.CardBorder, true);
            RectangleF chip = new RectangleF(r.X + 16, r.Y + 22, 40, 40);
            using (GraphicsPath cp = Theme.RoundRectF(chip, 12f))
            using (SolidBrush cb = new SolidBrush(chipBg))
            {
                g.FillPath(cb, cp);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (iconKind == 0)
            {
                Gfx.IconDrop(g, new RectangleF(chip.X + 13, chip.Y + 10, 14, 20), Color.FromArgb(96, 160, 255), Theme.BrandBlue);
            }
            else if (iconKind == 1)
            {
                Gfx.IconTarget(g, new RectangleF(chip.X + 10, chip.Y + 10, 20, 20), iconColor);
            }
            else
            {
                Gfx.IconTrend(g, new RectangleF(chip.X + 10, chip.Y + 10, 20, 20), iconColor);
            }
            Gfx.Text(g, label, FStatLabel, Theme.TextGray, new RectangleF(r.X + 68, r.Y + 18, r.Width - 80, 20), Gfx.Near, Gfx.Center);
            Gfx.Text(g, value, FStatValue, Theme.TextDark, new RectangleF(r.X + 68, r.Y + 38, r.Width - 80, 30), Gfx.Near, Gfx.Center);
        }

        private void DrawAction(Graphics g)
        {
            RectangleF ar = new RectangleF(220, 360, 674, 86);
            Gfx.Card(g, ar, 16f, Color.White, Theme.CardBorder, true);
            RectangleF chip = new RectangleF(ar.X + 22, ar.Y + 21, 44, 44);
            using (GraphicsPath cp = Theme.RoundRectF(chip, 13f))
            using (SolidBrush cb = new SolidBrush(Theme.OrangeBg))
            {
                g.FillPath(cb, cp);
            }
            Gfx.IconClock(g, new RectangleF(chip.X + 11, chip.Y + 11, 22, 22), Theme.Orange);
            Gfx.Text(g, "下一次提醒", FCardCaption, Theme.TextGray, new RectangleF(ar.X + 80, ar.Y + 16, 220, 20), Gfx.Near, Gfx.Center);
            Gfx.Text(g, nextText, FCardValue, Theme.TextDark, new RectangleF(ar.X + 80, ar.Y + 38, 320, 30), Gfx.Near, Gfx.Center);
        }

        private void DrawWeekFrame(Graphics g)
        {
            RectangleF wr = new RectangleF(220, 460, 674, 180);
            Gfx.Card(g, wr, 16f, Color.White, Theme.CardBorder, true);
            Gfx.Text(g, "近 7 天记录", FCardTitle, Theme.TextDark, new RectangleF(wr.X + 20, wr.Y + 12, 200, 24), Gfx.Near, Gfx.Center);
            Gfx.Text(g, string.Format("目标 {0} 杯 / 天", targetCups), FLegend, Theme.TextGray, new RectangleF(wr.Right - 20 - 140, wr.Y + 12, 140, 24), Gfx.Far, Gfx.Center);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!allowClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                if (HiddenToTray != null) HiddenToTray(this, EventArgs.Empty);
                return;
            }
            base.OnFormClosing(e);
        }

        public void ForceClose()
        {
            allowClose = true;
            Close();
        }
    }
}