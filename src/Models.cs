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

        public static bool InLunch(Settings s, TimeSpan t)
        {
            if (!s.LunchEnabled) return false;
            return t >= TimeSpan.FromMinutes(s.LunchStartMinutes) && t < TimeSpan.FromMinutes(s.LunchEndMinutes);
        }

        /// <summary>今天所有提醒时间点（从工作开始时间起，每 interval 分钟一个，跳过午休）</summary>
        public static List<TimeSpan> GetSlots(Settings s)
        {
            List<TimeSpan> list = new List<TimeSpan>();
            int start = Math.Max(0, Math.Min(1439, s.WorkStartMinutes));
            int end = Math.Max(start, Math.Min(1439, s.WorkEndMinutes));
            int step = Math.Max(1, s.IntervalMinutes);
            for (int m = start; m <= end; m += step)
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
    }
}
