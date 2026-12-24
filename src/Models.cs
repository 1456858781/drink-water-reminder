using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DrinkWaterReminder
{
    /// <summary>用户设置（全部用分钟/毫升的整数保存，便于序列化）</summary>
    public class Settings
    {
        public int WorkStartMinutes = 9 * 60;      // 09:00
        public int WorkEndMinutes = 18 * 60;       // 18:00
        public int IntervalMinutes = 45;           // 每 45 分钟提醒一次
        public int CupMl = 250;                    // 每次 250ml
        public int DailyGoalMl = 2000;             // 每日目标 2000ml（8 杯）
        public bool LunchEnabled = true;           // 午休静默
        public int LunchStartMinutes = 12 * 60;    // 12:00
        public int LunchEndMinutes = 13 * 60 + 30; // 13:30
        public bool WeekdayOnly = true;            // 仅工作日提醒
        public bool SoundEnabled = true;           // 提示音
        public bool AutoStart = true;              // 开机自动启动
        public bool SmartPacing = true;            // 忘记喝水时自动把落下的量平摊到后面的提醒
        public bool SmallReminderEnabled = true;   // 两次大提醒之间的小提醒（轻提示）
        public int SmallReminderMinutes = 10;      // 小提醒间隔（分钟）
    }

    public class DayRecord
    {
        public int Cups;
        public int Ml;
    }

    /// <summary>本地数据存储：%APPDATA%\喝水智能提醒\settings.json & history.json</summary>
    public static class Store
    {
        public static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "喝水智能提醒");
        private static readonly JavaScriptSerializer Ser = new JavaScriptSerializer();

        private static string SettingsPath { get { return Path.Combine(DataDir, "settings.json"); } }
        private static string HistoryPath { get { return Path.Combine(DataDir, "history.json"); } }

        public static string TodayKey(DateTime d) { return d.ToString("yyyy-MM-dd"); }

        public static Settings LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath, Encoding.UTF8);
                    Settings s = Ser.Deserialize<Settings>(json);
                    if (s != null) return Sanitize(s);
                }
            }
            catch { }
            return new Settings();
        }

        private static Settings Sanitize(Settings s)
        {
            s.WorkStartMinutes = Clamp(s.WorkStartMinutes, 0, 1439);
            s.WorkEndMinutes = Clamp(s.WorkEndMinutes, 0, 1439);
            if (s.WorkEndMinutes <= s.WorkStartMinutes) s.WorkEndMinutes = Math.Min(1439, s.WorkStartMinutes + 60);
            s.IntervalMinutes = Clamp(s.IntervalMinutes, 1, 480);
            s.CupMl = Clamp(s.CupMl, 10, 2000);
            s.DailyGoalMl = Clamp(s.DailyGoalMl, 100, 10000);
            s.LunchStartMinutes = Clamp(s.LunchStartMinutes, 0, 1439);
            s.LunchEndMinutes = Clamp(s.LunchEndMinutes, 0, 1439);
            if (s.LunchEndMinutes <= s.LunchStartMinutes) s.LunchEndMinutes = Math.Min(1439, s.LunchStartMinutes + 30);
            s.SmallReminderMinutes = Clamp(s.SmallReminderMinutes, 5, 120);
            return s;
        }

        private static int Clamp(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }

        public static void SaveSettings(Settings s)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(SettingsPath, Ser.Serialize(s), Encoding.UTF8);
            }
            catch { }
        }

        public static Dictionary<string, DayRecord> LoadHistory()
        {
            try
            {
                if (File.Exists(HistoryPath))
                {
                    string json = File.ReadAllText(HistoryPath, Encoding.UTF8);
                    Dictionary<string, DayRecord> h = Ser.Deserialize<Dictionary<string, DayRecord>>(json);
                    if (h != null) return h;
                }
            }
            catch { }
            return new Dictionary<string, DayRecord>();
        }

        /// <summary>保存并只保留最近 30 天</summary>
        public static void SaveHistory(Dictionary<string, DayRecord> history, DateTime today)
        {
            try
            {
                string cutoff = TodayKey(today.AddDays(-29));
                List<string> old = new List<string>();
                foreach (string k in history.Keys) { if (string.CompareOrdinal(k, cutoff) < 0) old.Add(k); }
                foreach (string k in old) history.Remove(k);
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(HistoryPath, Ser.Serialize(history), Encoding.UTF8);
            }
            catch { }
        }
    }

    /// <summary>开机自启：当前用户注册表 Run 项，不需要管理员权限</summary>
    public static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "喝水智能提醒";

        public static void Apply(bool enable)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (enable)
                    {
                        k.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --autostart");
                    }
                    else
                    {
                        if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName, false);
                    }
                }
            }
            catch { }
        }
    }

    /// <summary>提醒时间计划</summary>
    public static class Schedule
    {
        public static bool IsWorkday(Settings s, DateTime d)
        {
            if (!s.WeekdayOnly) return true;
            return d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday;
        }

        public static int TargetCups(Settings s)
        {
            int cup = Math.Max(1, s.CupMl);
            return Math.Max(1, (int)Math.Ceiling(s.DailyGoalMl / (double)cup));
        }

        /// <summary>下班前多少分钟不再安排新的提醒，留出消化时间，避免临下班猛喝</summary>
        public const int EndBufferMinutes = 30;

        private static int ClampMinute(int v) { return Math.Max(0, Math.Min(1439, v)); }

        public static bool InLunch(Settings s, TimeSpan t)
        {
            if (!s.LunchEnabled) return false;
            return t >= TimeSpan.FromMinutes(s.LunchStartMinutes) && t < TimeSpan.FromMinutes(s.LunchEndMinutes);
        }

        /// <summary>今天所有大提醒时间点（从上班后一个 interval 开始，即 9:00 上班首次为 9:45，跳过午休，且不晚于下班前 30 分钟）</summary>
        public static List<TimeSpan> GetSlots(Settings s)
        {
            List<TimeSpan> list = new List<TimeSpan>();
            int start = ClampMinute(s.WorkStartMinutes);
            int end = ClampMinute(s.WorkEndMinutes);
            int last = Math.Max(start, end - EndBufferMinutes);
            int step = Math.Max(1, s.IntervalMinutes);
            for (int m = start + step; m <= last; m += step)
            {
                TimeSpan t = TimeSpan.FromMinutes(m);
                if (InLunch(s, t)) continue;
                list.Add(t);
            }
            if (list.Count == 0) list.Add(TimeSpan.FromMinutes(start));
            return list;
        }

        /// <summary>已经到点、最新的一班提醒时间；没有则返回 TimeSpan.MinValue</summary>
        public static TimeSpan LatestSlotDue(Settings s, TimeSpan now)
        {
            TimeSpan best = TimeSpan.MinValue;
            bool found = false;
            foreach (TimeSpan t in GetSlots(s))
            {
                if (t <= now) { best = t; found = true; }
                else break;
            }
            return found ? best : TimeSpan.MinValue;
        }

        /// <summary>严格晚于 now 的下一班提醒；没有则 null</summary>
        public static TimeSpan? NextSlotAfter(Settings s, TimeSpan now)
        {
            foreach (TimeSpan t in GetSlots(s))
            {
                if (t > now) return t;
            }
            return null;
        }

        /// <summary>
        /// 小提醒时间点：从工作开始时间起每 SmallReminderMinutes 分钟一次（第一次在上班后一个间隔），
        /// 跳过午休、下班前缓冲时段，以及与「大提醒」完全重合的时间点。
        /// </summary>
        public static List<TimeSpan> GetSmallSlots(Settings s)
        {
            List<TimeSpan> list = new List<TimeSpan>();
            if (!s.SmallReminderEnabled) return list;
            int start = ClampMinute(s.WorkStartMinutes);
            int end = ClampMinute(s.WorkEndMinutes);
            int last = Math.Max(start, end - EndBufferMinutes);
            int step = Math.Max(1, s.SmallReminderMinutes);

            HashSet<int> big = new HashSet<int>();
            foreach (TimeSpan t in GetSlots(s)) big.Add((int)t.TotalMinutes);

            for (int m = start + step; m <= last; m += step)
            {
                if (big.Contains(m)) continue;
                TimeSpan t = TimeSpan.FromMinutes(m);
                if (InLunch(s, t)) continue;
                list.Add(t);
            }
            return list;
        }

        /// <summary>已经到点、最新的一班小提醒；没有则返回 TimeSpan.MinValue</summary>
        public static TimeSpan LatestSmallSlotDue(Settings s, TimeSpan now)
        {
            TimeSpan best = TimeSpan.MinValue;
            bool found = false;
            foreach (TimeSpan t in GetSmallSlots(s))
            {
                if (t <= now) { best = t; found = true; }
                else break;
            }
            return found ? best : TimeSpan.MinValue;
        }
    }

    /// <summary>某一次提醒的饮水建议</summary>
    public class PaceAdvice
    {
        public int SuggestedMl;   // 本次建议喝多少
        public int RemainingMl;   // 距离今日目标还差多少
        public int SlotsLeft;     // 包含当前这一班在内，今天还剩几次提醒
        public int MaxSingleMl;   // 单次建议上限（防止一次猛喝）
        public bool CatchUp;      // 本次建议量大于常规杯量（落下的量正在被平摊）
        public bool CanFinish;    // 按单次上限平摊，今天剩余提醒次数内是否还喝得完
    }

    /// <summary>
    /// 弹性补水节奏：
    /// - 每次提醒按「剩余水量 ÷ 剩余提醒次数」给出建议量，忘记喝时自动把落下的量平摊到后面的提醒；
    /// - 单次建议不超过上限（默认杯量 250ml 时上限 350ml），不把落下的量合并成一次猛喝；
    /// - 如果时间已经不够，不再加量硬凑，提示喝多少算多少、没喝完的不用补。
    /// </summary>
    public static class Pace
    {
        public static int RoundUp50(double ml)
        {
            return (int)(Math.Ceiling(ml / 50.0) * 50.0);
        }

        public static int MaxSingleMl(Settings s)
        {
            int cup = Math.Max(1, s.CupMl);
            int relaxed = RoundUp50(cup * 1.4);
            return Math.Max(cup, Math.Min(400, relaxed));
        }

        /// <summary>fromTime 为当前这一班提醒的时间（或当前时刻）</summary>
        public static PaceAdvice Advise(Settings s, int drunkMl, TimeSpan fromTime)
        {
            int goal = Math.Max(1, s.DailyGoalMl);
            int cup = Math.Max(1, s.CupMl);
            int maxSingle = MaxSingleMl(s);
            int remaining = Math.Max(0, goal - drunkMl);

            List<TimeSpan> slots = Schedule.GetSlots(s);
            TimeSpan from = TimeSpan.FromMinutes(Math.Floor(fromTime.TotalMinutes));
            int left = 0;
            foreach (TimeSpan t in slots)
            {
                if (t >= from) left++;
            }

            PaceAdvice a = new PaceAdvice();
            a.RemainingMl = remaining;
            a.SlotsLeft = left;
            a.MaxSingleMl = maxSingle;
            if (remaining <= 0)
            {
                a.SuggestedMl = 0;
                a.CanFinish = true;
                return a;
            }
            if (left <= 0) left = 1;

            int suggest;
            int cap;
            if (s.SmartPacing)
            {
                double ideal = remaining / (double)left;
                suggest = ideal <= cup ? cup : RoundUp50(ideal);
                suggest = Math.Min(suggest, maxSingle);
                cap = maxSingle;
            }
            else
            {
                suggest = cup;
                cap = cup;
            }
            suggest = Math.Max(1, Math.Min(suggest, remaining));

            a.SuggestedMl = suggest;
            a.CatchUp = suggest > cup;
            a.CanFinish = remaining <= left * cap;
            return a;
        }
    }
}