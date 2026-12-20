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
        private MainForm main;

        private DateTime currentDay;
        private DateTime lastProcessedSlot = DateTime.MinValue;
        private bool snoozePending;
        private DateTime snoozedUntil;
        private int snoozeCount;
        private bool paused;
        private DateTime pausedUntil;
        private bool hiddenTipShown;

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
                snoozePending = false;
                snoozeCount = 0;
                if (card != null && card.Visible) card.Hide();
                Store.SaveHistory(history, currentDay);
            }

            if (paused && now >= pausedUntil) paused = false;

            int target = Schedule.TargetCups(settings);
            bool workday = Schedule.IsWorkday(settings, now);
            TimeSpan startTs = TimeSpan.FromMinutes(settings.WorkStartMinutes);
            TimeSpan endTs = TimeSpan.FromMinutes(settings.WorkEndMinutes);
            TimeSpan nowTs = now.TimeOfDay;
            bool inWindow = workday && nowTs >= startTs && nowTs <= endTs.Add(TimeSpan.FromMinutes(1));

            // 稍后到点
            if (snoozePending && now >= snoozedUntil && !paused)
            {
                snoozePending = false;
                if (inWindow && TodayCups < target) ShowReminder(snoozeCount >= 2);
            }

            // 新的提醒时间点
            if (!paused && inWindow && TodayCups < target)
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
                        ShowReminder(false);
                    }
                }
            }
            else
            {
                if (card != null && card.Visible)
                {
                    bool shouldHide = paused || TodayCups >= target || !workday ||
                                      nowTs > endTs.Add(TimeSpan.FromHours(2)) ||
                                      (workday && nowTs < startTs);
                    if (shouldHide) card.Hide();
                }
                if (paused || !workday || nowTs > endTs || TodayCups >= target) snoozePending = false;
            }

            RefreshMain();
            UpdateTrayText();
        }

        private void ShowReminder(bool prominent)
        {
            int target = Schedule.TargetCups(settings);
            int cupNo = Math.Min(TodayCups + 1, target);
            if (card == null || card.IsDisposed)
            {
                card = new ReminderForm();
                card.DrinkClicked += delegate { AddCup(); };
                card.SnoozeClicked += delegate { DoSnooze(); };
                card.SkipClicked += delegate { DoSkip(); };
            }
            card.SetContent(cupNo, target, settings.CupMl, TodayCups, TodayMl, settings.DailyGoalMl, prominent);
            card.ShowCard();
            if (settings.SoundEnabled)
            {
                try { SystemSounds.Asterisk.Play(); } catch { }
            }
        }

        // ---------- 提醒卡片动作 ----------
        private void AddCup()
        {
            DayRecord r = TodayRec();
            r.Cups += 1;
            r.Ml += settings.CupMl;
            Store.SaveHistory(history, currentDay);

            snoozePending = false;
            snoozeCount = 0;
            if (card != null && card.Visible) card.Hide();

            int target = Schedule.TargetCups(settings);
            if (r.Cups == target && tray != null)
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
            if (card != null) card.Hide();
            RefreshMain();
        }

        // ---------- 主界面 ----------
        private void ShowMain()
        {
            if (main == null || main.IsDisposed)
            {
                main = new MainForm();
                main.AddCupClicked += delegate { AddCup(); };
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
            int target = Schedule.TargetCups(settings);
            if (paused) return "提醒已暂停";
            if (TodayCups >= target) return "今日已达标";
            if (!Schedule.IsWorkday(settings, now)) return "休息日 · 不提醒";
            TimeSpan start = TimeSpan.FromMinutes(settings.WorkStartMinutes);
            TimeSpan end = TimeSpan.FromMinutes(settings.WorkEndMinutes);
            if (now.TimeOfDay < start || now.TimeOfDay > end.Add(TimeSpan.FromMinutes(1))) return "非工作时段";
            if (snoozePending) return "稍后提醒中";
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
            int target = Schedule.TargetCups(settings);
            if (TodayCups >= target) return "今日已达标，明天继续保持";
            if (paused) return "已暂停，将于 " + pausedUntil.ToString("HH:mm") + " 恢复";
            if (snoozePending) return "已稍后，将于 " + snoozedUntil.ToString("HH:mm") + " 再次提醒";
            if (!Schedule.IsWorkday(settings, now)) return "今天是休息日，不提醒";
            TimeSpan start = TimeSpan.FromMinutes(settings.WorkStartMinutes);
            TimeSpan end = TimeSpan.FromMinutes(settings.WorkEndMinutes);
            if (now.TimeOfDay < start)
            {
                return Fmt(start) + "（" + MinutesText(start - now.TimeOfDay) + "后）";
            }
            if (now.TimeOfDay > end.Add(TimeSpan.FromMinutes(1)))
            {
                DateTime nd = now.Date.AddDays(1);
                while (!Schedule.IsWorkday(settings, nd)) nd = nd.AddDays(1);
                return "今天已结束，下次 " + nd.ToString("M月d日") + " " + Fmt(start);
            }
            if (card != null && card.Visible)
            {
                return "正在提醒：第 " + Math.Min(TodayCups + 1, target) + " / " + target + " 杯";
            }
            TimeSpan? next = Schedule.NextSlotAfter(settings, now.TimeOfDay);
            if (next.HasValue)
            {
                return Fmt(next.Value) + "（" + MinutesText(next.Value - now.TimeOfDay) + "后）";
            }
            return "今天工作时段已结束";
        }

        // ---------- 托盘菜单 / 气泡 ----------
        private void UpdateMenuTexts()
        {
            int target = Schedule.TargetCups(settings);
            miProgress.Text = string.Format("今日进度：{0}/{1} 杯（打开主界面）", Math.Min(TodayCups, target), target);
            miPause.Text = paused ? "恢复提醒（暂停至 " + pausedUntil.ToString("HH:mm") + "）" : "暂停提醒 1 小时";
        }

        private void UpdateTrayText()
        {
            if (tray == null) return;
            int target = Schedule.TargetCups(settings);
            string t = string.Format("喝水智能提醒\n今日 {0}/{1} 杯 · {2}ml", Math.Min(TodayCups, target), target, TodayMl);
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
            if (card != null && card.Visible) card.Hide();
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
