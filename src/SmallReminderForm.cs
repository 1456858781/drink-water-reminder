using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DrinkWaterReminder
{
    /// <summary>小提醒：右下角轻量悬浮提示，不抢焦点、无声音，几秒后自动消失；点击打开主界面</summary>
    public class SmallReminderForm : Form
    {
        public event EventHandler Clicked;

        private System.Windows.Forms.Timer hideTimer;
        private string line2 = "";
        private bool hover;

        private static readonly Font FTitle = Theme.F(10.5f, true);
        private static readonly Font FSub = Theme.F(8.5f);

        public SmallReminderForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ClientSize = new Size(336, 64);
            BackColor = Color.White;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            hideTimer = new System.Windows.Forms.Timer();
            hideTimer.Interval = 6000;
            hideTimer.Tick += delegate { hideTimer.Stop(); Hide(); };

            UpdateRegion();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW：不出现在 Alt+Tab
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
            using (GraphicsPath p = Theme.RoundRect(new Rectangle(0, 0, Width, Height), 16))
            {
                Region old = Region;
                Region = new Region(p);
                if (old != null) old.Dispose();
            }
        }

        public void SetContent(int ml, int goalMl, string nextBigText)
        {
            string progress = string.Format("今日已喝 {0} / {1} ml", Math.Min(ml, goalMl), goalMl);
            line2 = string.IsNullOrEmpty(nextBigText)
                ? progress + " · 今天快结束啦"
                : progress + " · 下次大提醒 " + nextBigText;
            Invalidate(true);
        }

        public void ShowToast()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Right - Width - 20, wa.Bottom - Height - 20);
            if (!Visible) Show();
            hideTimer.Stop();
            hideTimer.Start();
            Invalidate(true);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible && hideTimer != null) hideTimer.Stop();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            hideTimer.Stop(); // 鼠标停在提示上时不自动消失，方便看清
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            if (Visible) { hideTimer.Stop(); hideTimer.Start(); }
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                hideTimer.Stop();
                Hide();
                if (Clicked != null) Clicked(this, EventArgs.Empty);
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.WindowEdge))
            {
                e.Graphics.FillRectangle(b, 0, 0, Width, Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float bw = 1.5f;
            RectangleF box = new RectangleF(bw, bw, Width - bw * 2f, Height - bw * 2f);
            using (GraphicsPath p = Theme.RoundRectF(box, 16f - bw * 0.6f))
            {
                GraphicsState st = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                using (SolidBrush b = new SolidBrush(hover ? Theme.BrandSoft : Color.White)) g.FillRectangle(b, 0, 0, Width, Height);
                g.Restore(st);
            }
            using (GraphicsPath bp2 = Theme.RoundRectF(box, 16f - bw * 0.6f))
            using (Pen pen = new Pen(Theme.BrandSoftHover, 1.2f))
            {
                g.DrawPath(pen, bp2);
            }

            // 小水滴徽章
            RectangleF badge = new RectangleF(14, 15, 34, 34);
            using (GraphicsPath bp = new GraphicsPath())
            {
                bp.AddEllipse(badge);
                using (LinearGradientBrush lb = new LinearGradientBrush(
                           new PointF(badge.Left, badge.Top), new PointF(badge.Right, badge.Bottom),
                           Color.FromArgb(95, 135, 255), Color.FromArgb(128, 92, 255)))
                {
                    g.FillPath(lb, bp);
                }
            }
            Gfx.IconDropSolid(g, new RectangleF(badge.X + 10.5f, badge.Y + 7.5f, 13, 19), Color.White);

            Gfx.Text(g, "小口喝点水吧", FTitle, Theme.TextDark, new RectangleF(58, 10, 260, 24), Gfx.Near, Gfx.Center);
            Gfx.Text(g, line2, FSub, Theme.TextGray, new RectangleF(59, 34, 266, 18), Gfx.Near, Gfx.Center);
        }
    }
}