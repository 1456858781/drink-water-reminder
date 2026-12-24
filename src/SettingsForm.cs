using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DrinkWaterReminder
{
    /// <summary>小胶囊标签（如「≈ 8 杯」）</summary>
    public class Chip : Control
    {
        public Color Fill = Theme.BrandSoft;
        public Color TextColor = Theme.BrandBlue;
        public Color Stroke = Color.Empty;
        public int Radius = 12;

        public Chip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Theme.F(9f, true);
            BackColor = Color.White;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0.6f, 0.6f, Width - 1.4f, Height - 1.4f);
            using (GraphicsPath p = Theme.RoundRectF(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, p);
                if (!Stroke.IsEmpty)
                {
                    using (Pen pen = new Pen(Stroke, 1.2f)) g.DrawPath(pen, p);
                }
            }
            Gfx.Text(g, Text, Font, TextColor, new RectangleF(0, 0, Width, Height), StringAlignment.Center, StringAlignment.Center);
        }
    }

    /// <summary>设置窗口：无边框圆角卡片风格</summary>
    public class SettingsForm : Form
    {
        public Settings Result;

        private TimeStepper tsStart, tsEnd, tsLunchStart, tsLunchEnd;
        private NumericUpDown numInterval, numCup, numGoal, numSmall;
        private ToggleSwitch swLunch, swWeekday, swSound, swAuto, swSmart, swSmall;
        private Chip chipCups;
        private RoundedButton btnSave, btnCancel, btnReset, btnClear;
        private Action clearHistory;
        private static readonly Rectangle CloseRect = new Rectangle(466, 18, 32, 32);
        private static readonly Font FClose = Theme.F(9f, true);
        private bool closeHover;

        private static readonly Font FHead = Theme.F(16f, true);
        private static readonly Font FHeadSub = Theme.F(9f);
        private static readonly Font FCardTitle = Theme.F(11f, true);
        private static readonly Font FRow = Theme.F(10f);
        private static readonly Font FSuffix = Theme.F(9.5f);
        private static readonly Font FTip = Theme.F(8.5f);

        public SettingsForm(Settings current, Action clearHistoryCallback)
        {
            clearHistory = clearHistoryCallback;

            Text = "设置 - 喝水智能提醒";
            FormBorderStyle = FormBorderStyle.None;
            ClientSize = new Size(520, 750);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            BackColor = Theme.BgStart;
            Font = Theme.F(9.5f);
            Icon = Theme.AppIcon;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            // ---------------- 卡片 1：提醒计划 ----------------
            MakeLabel("工作时段", 46, 140, 150, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);
            tsStart = MakeStepper(252, 140, 98);
            MakeLabel("至", 354, 140, 20, 34, FSuffix, Theme.TextGray, ContentAlignment.MiddleCenter);
            tsEnd = MakeStepper(378, 140, 98);

            MakeLabel("大提醒间隔", 46, 184, 150, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);
            numInterval = MakeNumBox(252, 184, 98, 5, 240, 5);
            MakeLabel("分钟", 358, 184, 60, 34, FSuffix, Theme.TextGray, ContentAlignment.MiddleLeft);

            MakeLabel("小提醒（轻提示）", 46, 228, 200, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);
            swSmall = MakeToggle(252, 228);
            swSmall.CheckedChanged += delegate { UpdateSmallEnabled(); };
            numSmall = MakeNumBox(316, 228, 70, 5, 60, 5);
            MakeLabel("分钟", 394, 228, 50, 34, FSuffix, Theme.TextGray, ContentAlignment.MiddleLeft);

            MakeLabel("每次喝水量", 46, 272, 150, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);
            numCup = MakeNumBox(252, 272, 98, 50, 1000, 50);
            MakeLabel("ml", 358, 272, 50, 34, FSuffix, Theme.TextGray, ContentAlignment.MiddleLeft);

            MakeLabel("每日目标", 46, 316, 150, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);
            numGoal = MakeNumBox(252, 316, 98, 200, 5000, 100);
            MakeLabel("ml", 358, 316, 40, 34, FSuffix, Theme.TextGray, ContentAlignment.MiddleLeft);

            chipCups = new Chip();
            chipCups.Text = "≈ 8 杯";
            chipCups.Location = new Point(398, 321);
            chipCups.Size = new Size(74, 24);
            chipCups.BackColor = Color.White;
            Controls.Add(chipCups);

            // ---------------- 卡片 2：午休与启动 ----------------
            swLunch = MakeToggle(44, 436);
            swLunch.CheckedChanged += delegate { UpdateLunchEnabled(); };
            MakeLabel("午休时段不提醒", 100, 432, 150, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);
            tsLunchStart = MakeStepper(252, 432, 98);
            MakeLabel("至", 354, 432, 20, 34, FSuffix, Theme.TextGray, ContentAlignment.MiddleCenter);
            tsLunchEnd = MakeStepper(378, 432, 98);

            swWeekday = MakeToggle(44, 480);
            MakeLabel("仅工作日提醒（周一至周五）", 100, 476, 300, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);

            swSound = MakeToggle(44, 524);
            MakeLabel("提醒时播放提示音", 100, 520, 240, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);

            swAuto = MakeToggle(44, 568);
            MakeLabel("开机自动启动", 100, 564, 240, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);

            swSmart = MakeToggle(44, 612);
            MakeLabel("忘记喝水时自动平摊（避免最后猛喝）", 100, 608, 380, 34, FRow, Theme.TextBody, ContentAlignment.MiddleLeft);

            // ---------------- 底部按钮 ----------------
            Color bgBottom = Color.FromArgb(237, 241, 255);
            btnSave = new RoundedButton();
            btnSave.Text = "保存并应用";
            btnSave.FillColor = Theme.BrandBlue;
            btnSave.FillColor2 = Theme.BrandViolet;
            btnSave.TextColor = Color.White;
            btnSave.Font = Theme.F(10.5f, true);
            btnSave.Radius = 21;
            btnSave.Location = new Point(24, 672);
            btnSave.Size = new Size(150, 42);
            btnSave.BackColor = bgBottom;
            btnSave.Click += delegate { OnSave(); };
            Controls.Add(btnSave);

            btnCancel = new RoundedButton();
            btnCancel.Text = "取消";
            btnCancel.FillColor = Color.White;
            btnCancel.HoverColor = Theme.BrandSoftHover;
            btnCancel.TextColor = Theme.TextBody;
            btnCancel.OutlineColor = Color.FromArgb(214, 220, 240);
            btnCancel.Font = Theme.F(10.5f, true);
            btnCancel.Radius = 21;
            btnCancel.Location = new Point(186, 672);
            btnCancel.Size = new Size(96, 42);
            btnCancel.BackColor = bgBottom;
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            btnReset = new RoundedButton();
            btnReset.Text = "恢复默认";
            btnReset.FillColor = Color.White;
            btnReset.HoverColor = Theme.BrandSoftHover;
            btnReset.TextColor = Theme.BrandBlue;
            btnReset.Font = Theme.F(9f, true);
            btnReset.Radius = 18;
            btnReset.Location = new Point(318, 675);
            btnReset.Size = new Size(84, 36);
            btnReset.BackColor = bgBottom;
            btnReset.Click += delegate { Fill(new Settings()); };
            Controls.Add(btnReset);

            btnClear = new RoundedButton();
            btnClear.Text = "清空历史";
            btnClear.FillColor = Color.White;
            btnClear.HoverColor = Theme.RedBg;
            btnClear.TextColor = Theme.Red;
            btnClear.Font = Theme.F(9f, true);
            btnClear.Radius = 18;
            btnClear.Location = new Point(408, 675);
            btnClear.Size = new Size(88, 36);
            btnClear.BackColor = bgBottom;
            btnClear.Click += delegate { OnClear(); };
            Controls.Add(btnClear);

            numCup.ValueChanged += delegate { UpdateHint(); };
            numGoal.ValueChanged += delegate { UpdateHint(); };

            Fill(current);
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
            if (m.Msg == 0x0084 && (int)m.Result == 1)
            {
                Point cp = PointToClient(Cursor.Position);
                if (cp.Y >= 0 && cp.Y < 84 && !CloseRect.Contains(cp)) m.Result = (IntPtr)2; // 顶部可拖动（关闭按钮除外）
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
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            base.OnMouseClick(e);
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

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Gfx.DrawAppBackground(e.Graphics, new Rectangle(0, 0, Width, Height), 18);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Gfx.Text(g, "提醒设置", FHead, Theme.TextDark, new RectangleF(28, 16, 300, 34), Gfx.Near, Gfx.Center);
            Gfx.Text(g, "修改后点击「保存并应用」立即生效", FHeadSub, Theme.TextGray, new RectangleF(30, 50, 360, 20), Gfx.Near, Gfx.Center);

            Gfx.Card(g, new RectangleF(24, 92, 472, 276), 16f, Color.White, Theme.CardBorder, true);
            Gfx.Text(g, "提醒计划", FCardTitle, Theme.TextDark, new RectangleF(46, 104, 200, 24), Gfx.Near, Gfx.Center);

            Gfx.Card(g, new RectangleF(24, 382, 472, 270), 16f, Color.White, Theme.CardBorder, true);
            Gfx.Text(g, "午休与启动", FCardTitle, Theme.TextDark, new RectangleF(46, 394, 200, 24), Gfx.Near, Gfx.Center);

            Gfx.Text(g, "设置与记录仅保存在本机（%APPDATA%\\喝水智能提醒），不会上传。", FTip, Theme.TextGray,
                new RectangleF(24, 720, 472, 18), Gfx.Center, Gfx.Center);
            DrawClose(g);
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, Font f, Color c, ContentAlignment align)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = f;
            l.ForeColor = c;
            l.BackColor = Color.White;
            l.AutoSize = false;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.TextAlign = align;
            l.UseMnemonic = false;
            Controls.Add(l);
            return l;
        }

        private TimeStepper MakeStepper(int x, int y, int w)
        {
            TimeStepper t = new TimeStepper();
            t.Location = new Point(x, y);
            t.Size = new Size(w, 34);
            t.BackColor = Color.White;
            Controls.Add(t);
            return t;
        }

        private ToggleSwitch MakeToggle(int x, int y)
        {
            ToggleSwitch t = new ToggleSwitch();
            t.Location = new Point(x, y);
            t.Size = new Size(46, 26);
            t.BackColor = Color.White;
            Controls.Add(t);
            return t;
        }

        private NumericUpDown MakeNumBox(int x, int y, int w, int min, int max, int inc)
        {
            Panel p = new Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, 34);
            p.BackColor = Color.White;
            p.Paint += delegate(object s, PaintEventArgs pe)
            {
                Graphics g = pe.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF r = new RectangleF(0.6f, 0.6f, p.Width - 1.4f, p.Height - 1.4f);
                using (GraphicsPath gp = Theme.RoundRectF(r, 9f))
                using (SolidBrush b = new SolidBrush(Theme.FieldBg))
                {
                    g.FillPath(b, gp);
                }
                using (GraphicsPath gp2 = Theme.RoundRectF(r, 9f))
                using (Pen pen = new Pen(Theme.FieldBorder, 1.2f))
                {
                    g.DrawPath(pen, gp2);
                }
            };
            NumericUpDown n = new NumericUpDown();
            n.BorderStyle = BorderStyle.None;
            n.BackColor = Theme.FieldBg;
            n.ForeColor = Theme.TextDark;
            n.Font = Theme.F(10f, true);
            n.Minimum = min;
            n.Maximum = max;
            n.Increment = inc;
            n.TextAlign = HorizontalAlignment.Left;
            n.Size = new Size(w - 24, 24);
            n.Location = new Point(12, 6);
            p.Controls.Add(n);
            Controls.Add(p);
            return n;
        }

        private static decimal ClampDec(decimal v, decimal min, decimal max)
        {
            return Math.Max(min, Math.Min(max, v));
        }

        private void Fill(Settings s)
        {
            tsStart.Minutes = s.WorkStartMinutes;
            tsEnd.Minutes = s.WorkEndMinutes;
            numInterval.Value = ClampDec(s.IntervalMinutes, numInterval.Minimum, numInterval.Maximum);
            swSmall.Checked = s.SmallReminderEnabled;
            numSmall.Value = ClampDec(s.SmallReminderMinutes, numSmall.Minimum, numSmall.Maximum);
            numCup.Value = ClampDec(s.CupMl, numCup.Minimum, numCup.Maximum);
            numGoal.Value = ClampDec(s.DailyGoalMl, numGoal.Minimum, numGoal.Maximum);
            swLunch.Checked = s.LunchEnabled;
            tsLunchStart.Minutes = s.LunchStartMinutes;
            tsLunchEnd.Minutes = s.LunchEndMinutes;
            swWeekday.Checked = s.WeekdayOnly;
            swSound.Checked = s.SoundEnabled;
            swAuto.Checked = s.AutoStart;
            swSmart.Checked = s.SmartPacing;
            UpdateLunchEnabled();
            UpdateSmallEnabled();
            UpdateHint();
        }

        private void UpdateLunchEnabled()
        {
            tsLunchStart.Enabled = swLunch.Checked;
            tsLunchEnd.Enabled = swLunch.Checked;
        }

        private void UpdateSmallEnabled()
        {
            numSmall.Enabled = swSmall.Checked;
        }

        private void UpdateHint()
        {
            int cup = Math.Max(1, (int)numCup.Value);
            int goal = (int)numGoal.Value;
            int cups = Math.Max(1, (int)Math.Ceiling(goal / (double)cup));
            chipCups.Text = "≈ " + cups + " 杯";
            chipCups.Invalidate();
        }

        private void OnSave()
        {
            int ws = tsStart.Minutes;
            int we = tsEnd.Minutes;
            if (we <= ws)
            {
                MessageBox.Show(this, "工作结束时间必须晚于工作开始时间。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            int ls = tsLunchStart.Minutes;
            int le = tsLunchEnd.Minutes;
            if (swLunch.Checked && le <= ls)
            {
                MessageBox.Show(this, "午休结束时间必须晚于午休开始时间。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Settings s = new Settings();
            s.WorkStartMinutes = ws;
            s.WorkEndMinutes = we;
            s.IntervalMinutes = (int)numInterval.Value;
            s.SmallReminderEnabled = swSmall.Checked;
            s.SmallReminderMinutes = (int)numSmall.Value;
            s.CupMl = (int)numCup.Value;
            s.DailyGoalMl = (int)numGoal.Value;
            s.LunchEnabled = swLunch.Checked;
            s.LunchStartMinutes = ls;
            s.LunchEndMinutes = le;
            s.WeekdayOnly = swWeekday.Checked;
            s.SoundEnabled = swSound.Checked;
            s.AutoStart = swAuto.Checked;
            s.SmartPacing = swSmart.Checked;
            Result = s;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnClear()
        {
            DialogResult r = MessageBox.Show(this,
                "确定要清空全部喝水历史记录吗？今天的进度也会归零，此操作不可恢复。",
                "清空历史记录", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Yes)
            {
                if (clearHistory != null) clearHistory();
                MessageBox.Show(this, "已清空所有历史记录。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}