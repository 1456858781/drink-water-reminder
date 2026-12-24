using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace DrinkWaterReminder
{
    /// <summary>托盘常驻 + 调度核心</summary>
    public class TrayContext : ApplicationContext
    {
        private Settings settings;
        private Dictionary<string, DayRecord> history;
        private NotifyIcon tray;
        private ContextMenuStrip menu;
        private ToolStripMenuItem miProgress, miPause, miSettings, miExit;
        private System.Windows.Forms.Timer timer;
        private ReminderForm card;
        private SmallReminderForm smallToast;
        private MainForm main;

        private DateTime currentDay;
        private DateTime lastProcessedSlot = DateTime.MinValue;
        private DateTime lastProcessedSmallSlot = DateTime.MinValue;
        private DateTime lastDrinkAt = DateTime.MinValue;
        private bool snoozePending;
        private DateTime snoozedUntil;
        private int snoozeCount;
        private bool paused;
        private DateTime pausedUntil;
        private bool hiddenTipShown;
        private int lastSuggestedMl;

        public TrayContext()
        {
            settings = Store.LoadSettings();
            history = Store.LoadHistory();
            currentDay = DateTime.Today;
            try { AutoStart.Apply(settings.AutoStart); } catch { }

            menu = new ContextMenuStrip();
            miProgress = new ToolStripMenuItem("今日进度");
            miPause = new ToolStripMenuItem("暂停提醒 1 小时");
            miSettings = new ToolStripMenuItem("设置...");
            miExit = new ToolStripMenuItem("退出");
            miProgress.Click += delegate { ShowMain(); };
            miPause.Click += delegate { TogglePause(); };
            miSettings.Click += delegate { OpenSettings(); };
            miExit.Click += delegate { ExitApp(); };
            menu.Items.Add(miProgress);
            menu.Items.Add(miPause);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miSettings);
            menu.Items.Add(miExit);
            menu.Opening += delegate { UpdateMenuTexts(); };

            tray = new NotifyIcon();
            tray.Icon = Theme.AppIcon;
            tray.Text = "喝水智能提醒";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowMain(); };

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += OnTick;
            timer.Start();

            UpdateTrayText();
        }

        /// <summary>silent=true 表示开机自启，只驻留托盘不弹主窗口</summary>
        public void Start(bool silent)
        {
            if (!silent) ShowMain();
        }

        // ---------- 今日记录 ----------
        private DayRecord TodayRec()
        {
            string k = Store.TodayKey(currentDay);
            DayRecord r;
            if (!history.TryGetValue(k, out r) || r == null)
            {
                r = new DayRecord();
                history[k] = r;
            }
            return r;
        }

        private int TodayCups { get { return TodayRec().Cups; } }
        private int TodayMl { get { return TodayRec().Ml; } }

        // ---------- 调度 ----------
        private void OnTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;

            if (now.Date != currentDay)
            {
                currentDay = now.Date;
                lastProcessedSlot = DateTime.MinValue;
                lastProcessedSmallSlot = DateTime.MinValue;
                lastDrinkAt = DateTime.MinValue;
                snoozePending = false;
                snoozeCount = 0;
                if (card != null && card.Visible) card.Hide();
                HideSmall();
                Store.SaveHistory(history, currentDay);
            }

            if (paused && now >= pausedUntil) paused = false;

            bool goalDone = TodayMl >= settings.DailyGoalMl;
            bool workday = Schedule.IsWorkday(settings, now);
            TimeSpan startTs = TimeSpan.FromMinutes(settings.WorkStartMinutes);
            TimeSpan endTs = TimeSpan.FromMinutes(settings.WorkEndMinutes);
            TimeSpan nowTs = now.TimeOfDay;
            bool inWindow = workday && nowTs >= startTs && nowTs <= endTs;

            // 稍后到点
            if (snoozePending && now >= snoozedUntil && !paused)
            {
                snoozePending = false;
                if (inWindow && !goalDone) ShowReminder(snoozeCount >= 2, nowTs);
            }

            // 新的提醒时间点
            if (!paused && inWindow && !goalDone)
            {
                TimeSpan due = Schedule.LatestSlotDue(settings, nowTs);
                if (due != TimeSpan.MinValue)
                {
                    DateTime slotDt = now.Date + due;
                    if (slotDt > lastProcessedSlot)
                    {
                        lastProcessedSlot = slotDt;
                        snoozePending = false;
                        snoozeCount = 0;
                        ShowReminder(false, due);
                    }
                }
            }
            else
            {
                if (card != null && card.Visible)
                {
                    bool shouldHide = paused || goalDone || !workday || nowTs > endTs || nowTs < startTs;
                    if (shouldHide) card.Hide();
                }
                if (paused || !workday || nowTs > endTs || goalDone) snoozePending = false;
            }

            // 小提醒：两次大提醒之间的轻提示，大卡片正在显示 / 稍后等待中 / 暂停 / 已达标时不打扰
            bool bigCardVisible = card != null && card.Visible;
            if (!paused && inWindow && !goalDone && !snoozePending && !bigCardVisible && settings.SmallReminderEnabled)
            {
                TimeSpan smallDue = Schedule.LatestSmallSlotDue(settings, nowTs);
                if (smallDue != TimeSpan.MinValue)
                {
                    DateTime smallDt = now.Date + smallDue;
                    if (smallDt > lastProcessedSmallSlot)
                    {
                        lastProcessedSmallSlot = smallDt;
                        bool justDrank = lastDrinkAt != DateTime.MinValue &&
                                         (now - lastDrinkAt).TotalMinutes < Math.Max(1, settings.SmallReminderMinutes - 1);
                        if (!justDrank) ShowSmallReminder(now);
                    }
                }
            }
            else
            {
                if (paused || goalDone || !workday || nowTs > endTs || nowTs < startTs || !settings.SmallReminderEnabled)
                {
                    HideSmall();
                }
            }

            RefreshMain();
            UpdateTrayText();
        }

        private void ShowSmallReminder(DateTime now)
        {
            if (card != null && card.Visible) return;
            if (smallToast == null || smallToast.IsDisposed)
            {
                smallToast = new SmallReminderForm();
                smallToast.Clicked += delegate { ShowMain(); };
            }
            TimeSpan? nextBig = Schedule.NextSlotAfter(settings, now.TimeOfDay);
            smallToast.SetContent(TodayMl, settings.DailyGoalMl, nextBig.HasValue ? Fmt(nextBig.Value) : "");
            smallToast.ShowToast();
        }

        private void HideSmall()
        {
            if (smallToast != null && smallToast.Visible) smallToast.Hide();
        }

        private void ShowReminder(bool prominent, TimeSpan fromTime)
        {
            PaceAdvice advice = Pace.Advise(settings, TodayMl, fromTime);
            if (advice.SuggestedMl <= 0) return;
            HideSmall();
            lastSuggestedMl = advice.SuggestedMl;

            int target = Schedule.TargetCups(settings);
            int cupNo = Math.Min(TodayCups + 1, target);
            if (card == null || card.IsDisposed)
            {
                card = new ReminderForm();
                card.DrinkClicked += delegate { AddDrink(lastSuggestedMl > 0 ? lastSuggestedMl : settings.CupMl); };
                card.SnoozeClicked += delegate { DoSnooze(); };
                card.SkipClicked += delegate { DoSkip(); };
            }
            card.SetContent(cupNo, target, advice, TodayCups, TodayMl, settings.DailyGoalMl, prominent);
            card.ShowCard();
            if (settings.SoundEnabled)
            {
                try { SystemSounds.Asterisk.Play(); } catch { }
            }
        }

        // ---------- 提醒卡片动作 ----------
        private void AddDrink(int amountMl)
        {
            if (amountMl <= 0) return;
            DayRecord r = TodayRec();
            int goal = settings.DailyGoalMl;
            bool wasDone = r.Ml >= goal;
            r.Cups += 1;
            r.Ml += amountMl;
            Store.SaveHistory(history, currentDay);

            snoozePending = false;
            snoozeCount = 0;
            lastSuggestedMl = 0;
            lastDrinkAt = DateTime.Now;
            HideSmall();
            if (card != null && card.Visible) card.Hide();

            if (!wasDone && r.Ml >= goal && tray != null)
            {
                try { tray.ShowBalloonTip(5000, "喝水智能提醒", "今日饮水目标已达成，太棒了！", ToolTipIcon.Info); } catch { }
            }
            UpdateTrayText();
            RefreshMain();
        }

        private void DoSnooze()
        {
            snoozeCount++;
            snoozedUntil = DateTime.Now.AddMinutes(10);
            snoozePending = true;
            if (card != null) card.Hide();
            RefreshMain();
        }

        private void DoSkip()
        {
            snoozePending = false;
            snoozeCount = 0;
            lastProcessedSmallSlot = DateTime.Now; // 刚跳过，不要让 10 分钟小提醒马上补一个
            if (card != null) card.Hide();
            RefreshMain();
        }

        // ---------- 主界面 ----------
        private void ShowMain()
        {
            if (main == null || main.IsDisposed)
            {
                main = new MainForm();
                main.AddCupClicked += delegate { AddDrink(settings.CupMl); };
                main.SettingsClicked += delegate { OpenSettings(); };
                main.ExitClicked += delegate { ExitApp(); };
                main.HiddenToTray += delegate
                {
                    if (!hiddenTipShown && tray != null)
                    {
                        hiddenTipShown = true;
                        try { tray.ShowBalloonTip(3500, "喝水智能提醒", "程序已最小化到右下角托盘，会继续按时提醒你喝水。", ToolTipIcon.Info); } catch { }
                    }
                };
            }
            RefreshMain();
            main.Show();
            main.Activate();
        }

        private void RefreshMain()
        {
            if (main == null || main.IsDisposed) return;
            DateTime now = DateTime.Now;
            int target = Schedule.TargetCups(settings);
            main.RefreshView(settings, TodayCups, TodayMl, target, GetNextText(now), GetStatusText(now), history, currentDay);
        }

        /// <summary>左侧状态卡片文字</summary>
        private string GetStatusText(DateTime now)
        {
            if (paused) return "提醒已暂停";
            if (TodayMl >= settings.DailyGoalMl) return "今日已达标";
            if (!Schedule.IsWorkday(settings, now)) return "休息日 · 不提醒";
            TimeSpan start = TimeSpan.FromMinutes(settings.WorkStartMinutes);
            TimeSpan end = TimeSpan.FromMinutes(settings.WorkEndMinutes);
            if (now.TimeOfDay < start || now.TimeOfDay > end) return "非工作时段";
            if (snoozePending) return "稍后提醒中";
            if (card != null && card.Visible) return "正在提醒";
            TimeSpan? next = Schedule.NextSlotAfter(settings, now.TimeOfDay);
            if (!next.HasValue) return "今日提醒已结束";
            PaceAdvice a = Pace.Advise(settings, TodayMl, now.TimeOfDay);
            if (!a.CanFinish) return "量力而行 · 别硬喝";
            return "自动提醒中";
        }

        private string Fmt(TimeSpan ts)
        {
            int total = (int)ts.TotalMinutes;
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        private string MinutesText(TimeSpan diff)
        {
            int secs = (int)Math.Ceiling(diff.TotalSeconds);
            if (secs < 60) return "不到 1 分钟";
            int mins = secs / 60;
            if (mins < 60) return mins + " 分钟";
            return (mins / 60) + " 小时 " + (mins % 60) + " 分钟";
        }

        /// <summary>主界面「下一次提醒」卡片里的值文字（不带前缀，界面已有标题）</summary>
        private string GetNextText(DateTime now)
        {
            int goal = settings.DailyGoalMl;
            if (TodayMl >= goal) return "今日已达标，明天继续保持";
            if (paused) return "已暂停，将于 " + pausedUntil.ToString("HH:mm") + " 恢复";
            if (snoozePending) return "已稍后，将于 " + snoozedUntil.ToString("HH:mm") + " 再次提醒";
            if (!Schedule.IsWorkday(settings, now)) return "今天是休息日，不提醒";
            TimeSpan start = TimeSpan.FromMinutes(settings.WorkStartMinutes);
            TimeSpan end = TimeSpan.FromMinutes(settings.WorkEndMinutes);
            if (now.TimeOfDay < start)
            {
                return Fmt(start) + "（" + MinutesText(start - now.TimeOfDay) + "后）";
            }
            if (now.TimeOfDay > end)
            {
                DateTime nd = now.Date.AddDays(1);
                while (!Schedule.IsWorkday(settings, nd)) nd = nd.AddDays(1);
                if (nd == now.Date.AddDays(1)) return "今天结束，没喝完的不用补，明天 " + Fmt(start);
                return "今天结束，没喝完的不用补，下次 " + nd.ToString("M月d日") + " " + Fmt(start);
            }
            if (card != null && card.Visible)
            {
                PaceAdvice cur = Pace.Advise(settings, TodayMl, now.TimeOfDay);
                if (cur.SuggestedMl > 0) return "正在提醒：本次建议 " + cur.SuggestedMl + " ml";
                return "正在提醒";
            }
            TimeSpan? next = Schedule.NextSlotAfter(settings, now.TimeOfDay);
            if (next.HasValue)
            {
                PaceAdvice a = Pace.Advise(settings, TodayMl, next.Value);
                string tail = a.SuggestedMl > 0 ? " · 建议 " + a.SuggestedMl + " ml" : "";
                return Fmt(next.Value) + "（" + MinutesText(next.Value - now.TimeOfDay) + "后）" + tail;
            }
            return "今天提醒已结束，没喝完的不用补";
        }

        // ---------- 托盘菜单 / 气泡 ----------
        private void UpdateMenuTexts()
        {
            int goal = settings.DailyGoalMl;
            miProgress.Text = string.Format("今日进度：{0} / {1} ml（打开主界面）", Math.Min(TodayMl, goal), goal);
            miPause.Text = paused ? "恢复提醒（暂停至 " + pausedUntil.ToString("HH:mm") + "）" : "暂停提醒 1 小时";
        }

        private void UpdateTrayText()
        {
            if (tray == null) return;
            int goal = settings.DailyGoalMl;
            string t = string.Format("喝水智能提醒\n今日 {0}/{1} ml · 已喝 {2} 杯", Math.Min(TodayMl, goal), goal, TodayCups);
            if (TodayMl >= goal) t += "\n今日已达标";
            if (paused) t += "\n提醒已暂停";
            try { tray.Text = t; } catch { }
        }

        private void TogglePause()
        {
            if (paused)
            {
                paused = false;
            }
            else
            {
                paused = true;
                pausedUntil = DateTime.Now.AddHours(1);
                snoozePending = false;
                snoozeCount = 0;
                if (card != null && card.Visible) card.Hide();
                HideSmall();
            }
            UpdateTrayText();
            RefreshMain();
        }

        // ---------- 设置 ----------
        private void OpenSettings()
        {
            SettingsForm f = new SettingsForm(settings, delegate { ClearHistory(); });
            DialogResult dr = f.ShowDialog();
            if (dr == DialogResult.OK && f.Result != null)
            {
                settings = f.Result;
                Store.SaveSettings(settings);
                lastProcessedSmallSlot = DateTime.MinValue;
                try { AutoStart.Apply(settings.AutoStart); } catch { }
                UpdateTrayText();
                RefreshMain();
            }
            f.Dispose();
        }

        private void ClearHistory()
        {
            history.Clear();
            snoozePending = false;
            snoozeCount = 0;
            lastDrinkAt = DateTime.MinValue;
            lastProcessedSmallSlot = DateTime.Now;
            if (card != null && card.Visible) card.Hide();
            HideSmall();
            Store.SaveHistory(history, currentDay);
            UpdateTrayText();
            RefreshMain();
        }

        // ---------- 退出 ----------
        private void ExitApp()
        {
            timer.Stop();
            if (card != null)
            {
                card.Hide();
                card.Dispose();
                card = null;
            }
            if (smallToast != null)
            {
                smallToast.Hide();
                smallToast.Dispose();
                smallToast = null;
            }
            if (main != null)
            {
                main.ForceClose();
                main.Dispose();
                main = null;
            }
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
                tray = null;
            }
            ExitThread();
        }
    }
}