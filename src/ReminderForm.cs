using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DrinkWaterReminder
{
    /// <summary>置顶提醒卡片：不抢键盘焦点，必须点按钮处理</summary>
    public class ReminderForm : Form
    {
        public event EventHandler DrinkClicked;
        public event EventHandler SnoozeClicked;
        public event EventHandler SkipClicked;

        private bool prominent;
        private string cupText = "";
        private string todayText = "";
        private string hintText = "";
        private RoundedButton btnDrink;
        private RoundedButton btnSnooze;
        private RoundedButton btnSkip;

        private static readonly Font FTitle = Theme.F(15f, true);
        private static readonly Font FSub = Theme.F(10.5f);
        private static readonly Font FSmall = Theme.F(8.5f);
        private static readonly Font FBtn = Theme.F(10f, true);
        private static readonly Font FBtnSmall = Theme.F(9.5f, true);
        private static readonly Font FBtnGhost = Theme.F(9.5f, false);

        public ReminderForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ClientSize = new Size(412, 180);
            Font = Theme.F(9.5f);
            BackColor = Color.White;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            btnDrink = new RoundedButton();
            btnDrink.Text = "喝了 \u2713";
            btnDrink.FillColor = Theme.BrandBlue;
            btnDrink.FillColor2 = Theme.BrandViolet;
            btnDrink.TextColor = Color.White;
            btnDrink.Size = new Size(122, 38);
            btnDrink.Location = new Point(22, 122);
            btnDrink.Radius = 19;
            btnDrink.Font = FBtn;
            btnDrink.BackColor = Color.White;
            btnDrink.Click += delegate { if (DrinkClicked != null) DrinkClicked(this, EventArgs.Empty); };
            Controls.Add(btnDrink);

            btnSnooze = new RoundedButton();
            btnSnooze.Text = "稍后 10 分钟";
            btnSnooze.FillColor = Theme.BrandSoft;
            btnSnooze.HoverColor = Theme.BrandSoftHover;
            btnSnooze.TextColor = Theme.BrandBlue;
            btnSnooze.Size = new Size(126, 38);
            btnSnooze.Location = new Point(154, 122);
            btnSnooze.Radius = 19;
            btnSnooze.Font = FBtnSmall;
            btnSnooze.BackColor = Color.White;
            btnSnooze.Click += delegate { if (SnoozeClicked != null) SnoozeClicked(this, EventArgs.Empty); };
            Controls.Add(btnSnooze);

            btnSkip = new RoundedButton();
            btnSkip.Text = "跳过本次";
            btnSkip.FillColor = Theme.Ghost;
            btnSkip.HoverColor = Theme.GhostHover;
            btnSkip.TextColor = Theme.TextGray;
            btnSkip.Size = new Size(100, 38);
            btnSkip.Location = new Point(290, 122);
            btnSkip.Radius = 19;
            btnSkip.Font = FBtnGhost;
            btnSkip.BackColor = Color.White;
            btnSkip.Click += delegate { if (SkipClicked != null) SkipClicked(this, EventArgs.Empty); };
            Controls.Add(btnSkip);

            UpdateRegion();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080;  // WS_EX_TOOLWINDOW，不在 Alt+Tab 中出现
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateRegion();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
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

        public void SetContent(int cupNo, int target, PaceAdvice advice, int cups, int ml, int goalMl, bool isProminent)
        {
            prominent = isProminent;
            int suggested = advice != null ? advice.SuggestedMl : 0;
            cupText = string.Format("第 {0} / {1} 杯  ·  本次建议 {2} ml", cupNo, target, suggested);
            todayText = string.Format("今日已喝 {0} 杯 · {1} / {2} ml", cups, ml, goalMl);
            if (advice != null && !advice.CanFinish)
                hintText = "今天时间不多了 · 喝完这些就好，没喝完的不用硬补";
            else if (advice != null && advice.CatchUp)
                hintText = "落下的已平摊到后面的提醒，不用一次猛喝";
            else
                hintText = "";

            Color bg = prominent ? Theme.OrangeBgSoft : Color.White;
            BackColor = bg;
            btnDrink.BackColor = bg;
            btnSnooze.BackColor = bg;
            btnSkip.BackColor = bg;

            if (prominent)
            {
                btnDrink.FillColor = Color.FromArgb(255, 178, 66);
                btnDrink.FillColor2 = Color.FromArgb(246, 128, 42);
                btnDrink.TextColor = Color.White;
                btnSnooze.FillColor = Color.FromArgb(255, 235, 203);
                btnSnooze.HoverColor = Color.FromArgb(255, 224, 176);
                btnSnooze.TextColor = Theme.OrangeDark;
                btnSkip.FillColor = Color.FromArgb(251, 240, 221);
                btnSkip.HoverColor = Color.FromArgb(246, 231, 204);
                btnSkip.TextColor = Color.FromArgb(176, 138, 90);
            }
            else
            {
                btnDrink.FillColor = Theme.BrandBlue;
                btnDrink.FillColor2 = Theme.BrandViolet;
                btnDrink.TextColor = Color.White;
                btnSnooze.FillColor = Theme.BrandSoft;
                btnSnooze.HoverColor = Theme.BrandSoftHover;
                btnSnooze.TextColor = Theme.BrandBlue;
                btnSkip.FillColor = Theme.Ghost;
                btnSkip.HoverColor = Theme.GhostHover;
                btnSkip.TextColor = Theme.TextGray;
            }
            Invalidate(true);
        }

        public void ShowCard()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (prominent)
            {
                // 连续点了两次「稍后」：改为屏幕中央醒目提示
                Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2 - 60);
            }
            else
            {
                Location = new Point(wa.Right - Width - 20, wa.Bottom - Height - 20);
            }
            if (!Visible) Show();
            Invalidate(true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // 纯色铺满整个客户区作为外沿描边底色（实色、无抗锯齿，避免窗口最外缘出现黑线）
            using (SolidBrush b = new SolidBrush(prominent ? Theme.Orange : Theme.WindowEdge))
            {
                e.Graphics.FillRectangle(b, 0, 0, Width, Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = prominent ? Theme.OrangeBgSoft : Color.White;
            float bw = prominent ? 2.4f : 1.5f;
            RectangleF box = new RectangleF(bw, bw, Width - bw * 2f, Height - bw * 2f);
            using (GraphicsPath p = Theme.RoundRectF(box, 18f - bw * 0.6f))
            {
                GraphicsState st = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, 0, 0, Width, Height);
                g.Restore(st);
            }

            // 渐变圆形徽章 + 白色水滴
            RectangleF badge = new RectangleF(24, 20, 58, 58);
            Color c1 = prominent ? Color.FromArgb(255, 186, 84) : Color.FromArgb(95, 135, 255);
            Color c2 = prominent ? Color.FromArgb(245, 128, 42) : Color.FromArgb(128, 92, 255);
            using (GraphicsPath bp = new GraphicsPath())
            {
                bp.AddEllipse(badge);
                using (LinearGradientBrush lb = new LinearGradientBrush(
                           new PointF(badge.Left, badge.Top), new PointF(badge.Right, badge.Bottom), c1, c2))
                {
                    g.FillPath(lb, bp);
                }
            }
            Gfx.IconDropSolid(g, new RectangleF(badge.X + 18, badge.Y + 13, 22, 32), Color.White);

            Gfx.Text(g, prominent ? "该喝水了！" : "该喝水了", FTitle, prominent ? Theme.OrangeDark : Theme.TextDark,
                new RectangleF(96, 12, 290, 30), Gfx.Near, Gfx.Center);
            Gfx.Text(g, cupText, FSub, prominent ? Color.FromArgb(122, 90, 46) : Color.FromArgb(74, 80, 104),
                new RectangleF(97, 45, 300, 22), Gfx.Near, Gfx.Center);
            Gfx.Text(g, todayText, FSmall, prominent ? Color.FromArgb(176, 138, 90) : Theme.TextLight,
                new RectangleF(97, 68, 300, 18), Gfx.Near, Gfx.Center);
            if (hintText.Length > 0)
            {
                Gfx.Text(g, hintText, FSmall, prominent ? Color.FromArgb(160, 112, 56) : Theme.TextGray,
                    new RectangleF(97, 86, 300, 18), Gfx.Near, Gfx.Center);
            }
        }
    }
}