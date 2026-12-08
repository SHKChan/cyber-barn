using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace CyberBarn
{
    public class DeviceBattery
    {
        public string Id;
        public string Name;
        public string Kind;
        public int? Percent;
        public bool? Charging;
        public bool Online;
        public string Transport;
        public string Provider;          // engine provider name ("logitech", "families", "native-bt" ...)
        public bool Stale;               // percent is a remembered (cached) reading, not a live one
        public string ConfirmedAtUtc;    // when the percent was last confirmed
        public string Verification;      // engine verification label (A/B/C...)
    }

    public class UnadaptedDevice
    {
        public int VendorId;
        public int ProductId;
        public string Product;
    }

    public class NoteItem
    {
        public string Id;
        public string Text;
        public bool Done;
        public bool Pinned;
        public string Color;      // "amber" | "mint" | "sky" | "rose" | "lilac"
        public long CreatedTicks;

        public static NoteItem Create(string text)
        {
            NoteItem n = new NoteItem();
            n.Id = Guid.NewGuid().ToString("N").Substring(0, 12);
            n.Text = text ?? "";
            n.Done = false;
            n.Pinned = false;
            n.Color = "amber";
            n.CreatedTicks = DateTime.Now.Ticks;
            return n;
        }
    }

    public class BatterySnapshot
    {
        public List<DeviceBattery> Devices;
        public List<UnadaptedDevice> Unadapted;
        public bool DemoMode;
        public bool EngineRunning;
        public string EngineStatus;
        public string CheckedAtUtc;

        public BatterySnapshot()
        {
            Devices = new List<DeviceBattery>();
            Unadapted = new List<UnadaptedDevice>();
            EngineStatus = "";
        }
    }

    public class WorkStatusSnapshot
    {
        public bool IsWorkDay;
        public bool IsLunchBreak;
        public bool IsOvertime;
        public bool IsBeforeWork;
        public bool IsAfterWork;
        public double DailyPaidSeconds;
        public double RegularWorkedSeconds;
        public double OvertimeWorkedSeconds;
        public double TotalWorkedSeconds;
        public double EarnedAmount;
        public double WorkProgress;
        public int SecondsUntilOffWork;
    }

    public class WidgetConfig
    {
        // Window
        public double PosX;
        public double PosY;
        public bool HasSavedPos;
        public double Scale;
        public double Opacity;
        public string Background; // "cream" | "dark" | "ghost" | "solid"
        public string PinMode;    // "top" | "desktop" | "normal"
        public bool ClickThrough;

        // Salary & Work Schedule
        public string SalaryMode;         // "monthly" | "daily" | "hourly"
        public double SalaryAmount;       // value in current SalaryMode
        public double MonthlySalary;      // legacy compatibility field
        public string CurrencySymbol;     // default "¥"
        public double WorkDaysPerMonth;   // default 21.75
        public string StartTime;          // "09:00"
        public string EndTime;            // "18:00"
        public bool DeductLunch;          // 扣除午休（午休不计薪）
        public string LunchStart;         // "12:00"
        public string LunchEnd;           // "13:00"
        public bool[] WorkDays;           // [Mon, Tue, Wed, Thu, Fri, Sat, Sun]
        public string TodayOverrideDate;  // "yyyy-MM-dd"
        public string TodayOverrideMode;  // "" | "work" | "off"
        public bool OvertimeEnabled;      // 下班后继续计薪（加班）
        public double OvertimeMultiplier; // default 1.5
        public int Payday;
        public string HolidayCountry;
        public string HolidaySubdivision;

        // Display
        public bool ShowExactNumbers;     // false = privacy desensitized, true = exact work duration & earnings
        public int DecimalPlaces;         // 0..4, default 2
        public bool RollingDigits;        // 滚轮翻牌效果

        // Modules
        public bool ShowBattery;
        public bool ShowAudio;
        public bool ShowWorkProgress;
        public bool ShowSlackTimer;
        public bool HealthEnabled;
        public int HealthIntervalMinutes;
        public bool MealEnabled;
        public bool MealAlwaysShow;
        public string MealOptionsCsv;

        // Soundscape & Pomodoro
        public bool SoundEnabled;
        public int FocusMinutes;
        public string SoundTheme;
        public string PlayMode; // "single" | "list" | "shuffle"
        public double SoundVolume;
        public int ChapterMinutes;

        // Persistent state
        public int WeeklySlackSeconds;
        public string WeeklySlackWeekKey;
        public string Scratchpad;          // legacy single-line note (migrated into Notes)
        public List<NoteItem> Notes;
        public int NotesShownOnCard;       // how many notes the main card previews (0..5)

        // Battery engine
        public bool EngineBluetooth;       // also let the engine query Windows Bluetooth via PowerShell (off: native SetupAPI only)
        public bool ProbeFamilies;         // whole-vendor protocol probing for unknown receivers
        public int BatteryPollSeconds;     // 10..120

        // Bongo Cat
        public bool BongoEnabled;
        public string BongoModel;          // "standard" | "keyboard"
        public string BongoSkin;           // "classic" | a folder under assets/bongo/skins (e.g. "silver")
        public double BongoScale;          // 0.3..1.5 (1.0 = 612x354)
        public double BongoOpacity;        // 0.3..1.0
        public double BongoX;
        public double BongoY;
        public bool BongoHasPos;
        public bool BongoTopmost;
        public bool BongoClickThrough;
        public bool BongoMirror;
        public bool BongoShowBackground;

        public const string DefaultMeals =
            "隆江猪脚饭,黄焖鸡米饭,沙县小吃,兰州拉面,杨国福麻辣烫,柳州螺蛳粉,烤肉拌饭,酸菜鱼米饭," +
            "海南鸡饭,潮汕牛肉粿条,广式煲仔饭,烧腊双拼饭,江西小炒,湘菜盖码饭,木桶饭,轻食减脂沙拉," +
            "麦当劳穷鬼套餐,肯德基,塔斯汀中式汉堡,汉堡王,萨莉亚,米村拌饭,老乡鸡,袁记云饺," +
            "云南过桥米线,重庆小面,陕西油泼面,咖喱猪排饭,日式肥牛饭,照烧鸡腿饭,煎饼果子配豆浆," +
            "铁板炒饭,广式肠粉配粥,重庆酸辣粉,冒菜/麻辣香锅,新疆大盘鸡拌面";

        public static WidgetConfig CreateDefault()
        {
            WidgetConfig c = new WidgetConfig();
            c.PosX = 60;
            c.PosY = 60;
            c.HasSavedPos = false;
            c.Scale = 1.0;
            c.Opacity = 0.94;
            c.Background = "cream";
            c.PinMode = "top";
            c.ClickThrough = false;

            c.SalaryMode = "monthly";
            c.SalaryAmount = 12000;
            c.MonthlySalary = 12000;
            c.CurrencySymbol = "¥";
            c.WorkDaysPerMonth = 21.75;
            c.StartTime = "09:00";
            c.EndTime = "18:00";
            c.DeductLunch = false;
            c.LunchStart = "12:00";
            c.LunchEnd = "13:00";
            c.WorkDays = new bool[] { true, true, true, true, true, false, false };
            c.TodayOverrideDate = "";
            c.TodayOverrideMode = "";
            c.OvertimeEnabled = false;
            c.OvertimeMultiplier = 1.5;
            c.Payday = 15;
            c.HolidayCountry = "CN";
            c.HolidaySubdivision = "";

            c.ShowExactNumbers = false;
            c.DecimalPlaces = 2;
            c.RollingDigits = true;

            c.ShowBattery = true;
            c.ShowAudio = true;
            c.ShowWorkProgress = true;
            c.ShowSlackTimer = true;
            c.HealthEnabled = true;
            c.HealthIntervalMinutes = 50;
            c.MealEnabled = true;
            c.MealAlwaysShow = false;
            c.MealOptionsCsv = DefaultMeals;

            c.SoundEnabled = true;
            c.FocusMinutes = 25;
            c.SoundTheme = "rain-tin";
            c.PlayMode = "list";
            c.SoundVolume = 0.35;
            c.ChapterMinutes = 7;

            c.WeeklySlackSeconds = 0;
            c.WeeklySlackWeekKey = GetIsoWeekKey(DateTime.Now);
            c.Scratchpad = "";
            c.Notes = new List<NoteItem>();
            c.NotesShownOnCard = 3;

            c.EngineBluetooth = false;
            c.ProbeFamilies = true;
            c.BatteryPollSeconds = 20;

            c.BongoEnabled = false;
            c.BongoModel = "keyboard";
            c.BongoSkin = "classic";
            c.BongoScale = 0.5;
            c.BongoOpacity = 1.0;
            c.BongoHasPos = false;
            c.BongoTopmost = true;
            c.BongoClickThrough = false;
            c.BongoMirror = false;
            c.BongoShowBackground = true;
            return c;
        }

        public static string GetIsoWeekKey(DateTime dt)
        {
            Calendar cal = CultureInfo.InvariantCulture.Calendar;
            int week = cal.GetWeekOfYear(dt, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return string.Format("{0}-W{1:00}", dt.Year, week);
        }

        public static WidgetConfig Load(string path)
        {
            WidgetConfig def = CreateDefault();
            try
            {
                if (!File.Exists(path)) return def;
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                WidgetConfig loaded = ser.Deserialize<WidgetConfig>(json);
                if (loaded == null) return def;

                if (loaded.Scale < 0.7 || loaded.Scale > 1.5) loaded.Scale = 1.0;
                if (loaded.Opacity < 0.25 || loaded.Opacity > 1.0) loaded.Opacity = 0.94;
                if (string.IsNullOrEmpty(loaded.Background)) loaded.Background = "cream";
                if (string.IsNullOrEmpty(loaded.PinMode)) loaded.PinMode = "top";
                if (string.IsNullOrEmpty(loaded.StartTime)) loaded.StartTime = "09:00";
                if (string.IsNullOrEmpty(loaded.EndTime)) loaded.EndTime = "18:00";
                if (string.IsNullOrEmpty(loaded.LunchStart)) loaded.LunchStart = "12:00";
                if (string.IsNullOrEmpty(loaded.LunchEnd)) loaded.LunchEnd = "13:00";
                if (string.IsNullOrEmpty(loaded.SalaryMode)) loaded.SalaryMode = "monthly";
                if (loaded.MonthlySalary <= 0) loaded.MonthlySalary = 12000;
                if (loaded.SalaryAmount <= 0) loaded.SalaryAmount = loaded.MonthlySalary;
                if (string.IsNullOrEmpty(loaded.CurrencySymbol)) loaded.CurrencySymbol = "¥";
                if (loaded.WorkDaysPerMonth <= 0) loaded.WorkDaysPerMonth = 21.75;
                if (loaded.WorkDays == null || loaded.WorkDays.Length != 7)
                    loaded.WorkDays = new bool[] { true, true, true, true, true, false, false };
                if (loaded.OvertimeMultiplier <= 0 || loaded.OvertimeMultiplier > 10) loaded.OvertimeMultiplier = 1.5;
                if (loaded.Payday < 1 || loaded.Payday > 31) loaded.Payday = 15;
                if (string.IsNullOrEmpty(loaded.HolidayCountry)) loaded.HolidayCountry = "CN";
                if (loaded.DecimalPlaces < 0 || loaded.DecimalPlaces > 4) loaded.DecimalPlaces = 2;
                if (!json.Contains("RollingDigits")) loaded.RollingDigits = true;

                if (loaded.HealthIntervalMinutes < 5) loaded.HealthIntervalMinutes = 50;
                if (loaded.FocusMinutes < 5) loaded.FocusMinutes = 25;
                if (loaded.ChapterMinutes < 5 || loaded.ChapterMinutes > 10) loaded.ChapterMinutes = 7;
                if (string.IsNullOrEmpty(loaded.SoundTheme)) loaded.SoundTheme = "rain-tin";
                if (string.IsNullOrEmpty(loaded.PlayMode)) loaded.PlayMode = "list";
                if (string.IsNullOrEmpty(loaded.MealOptionsCsv)) loaded.MealOptionsCsv = DefaultMeals;
                if (loaded.Notes == null) loaded.Notes = new List<NoteItem>();
                if (!string.IsNullOrEmpty(loaded.Scratchpad))
                {
                    // migrate the old single-line scratchpad into the multi-note list
                    loaded.Notes.Insert(0, NoteItem.Create(loaded.Scratchpad));
                    loaded.Scratchpad = "";
                }
                for (int i = loaded.Notes.Count - 1; i >= 0; i--)
                {
                    NoteItem n = loaded.Notes[i];
                    if (n == null || string.IsNullOrEmpty(n.Text)) { loaded.Notes.RemoveAt(i); continue; }
                    if (string.IsNullOrEmpty(n.Id)) n.Id = Guid.NewGuid().ToString("N").Substring(0, 12);
                    if (string.IsNullOrEmpty(n.Color)) n.Color = "amber";
                }
                if (!json.Contains("NotesShownOnCard")) loaded.NotesShownOnCard = 3;
                if (loaded.NotesShownOnCard < 0 || loaded.NotesShownOnCard > 5) loaded.NotesShownOnCard = 3;

                if (!json.Contains("ProbeFamilies")) loaded.ProbeFamilies = true;
                if (loaded.BatteryPollSeconds < 10 || loaded.BatteryPollSeconds > 120) loaded.BatteryPollSeconds = 20;

                if (loaded.BongoModel != "standard" && loaded.BongoModel != "keyboard") loaded.BongoModel = "keyboard";
                if (string.IsNullOrEmpty(loaded.BongoSkin)) loaded.BongoSkin = "classic";
                if (loaded.BongoScale < 0.25 || loaded.BongoScale > 1.5) loaded.BongoScale = 0.5;
                if (loaded.BongoOpacity < 0.3 || loaded.BongoOpacity > 1.0) loaded.BongoOpacity = 1.0;
                if (!json.Contains("BongoTopmost")) loaded.BongoTopmost = true;
                if (!json.Contains("BongoShowBackground")) loaded.BongoShowBackground = true;

                string wk = GetIsoWeekKey(DateTime.Now);
                if (loaded.WeeklySlackWeekKey != wk)
                {
                    loaded.WeeklySlackWeekKey = wk;
                    loaded.WeeklySlackSeconds = 0;
                }
                return loaded;
            }
            catch
            {
                return def;
            }
        }

        public void Save(string path)
        {
            try
            {
                if (SalaryMode == "monthly" && SalaryAmount > 0) MonthlySalary = SalaryAmount;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                string json = ser.Serialize(this);
                // write-then-replace so a crash mid-save never leaves a truncated config
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json, Encoding.UTF8);
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch
            {
                try { File.WriteAllText(path, new JavaScriptSerializer().Serialize(this), Encoding.UTF8); } catch { }
            }
        }
    }

    public static class SalaryCalculator
    {
        public static int ParseHHMMMinutes(string s, int defMin)
        {
            if (string.IsNullOrEmpty(s)) return defMin;
            string[] parts = s.Trim().Split(':');
            int h, m;
            if (parts.Length == 2 && int.TryParse(parts[0], out h) && int.TryParse(parts[1], out m))
            {
                if (h >= 0 && h <= 23 && m >= 0 && m <= 59) return h * 60 + m;
            }
            return defMin;
        }

        public static bool TryValidateHHMM(string s, out string normalized)
        {
            normalized = null;
            if (string.IsNullOrEmpty(s)) return false;
            string[] parts = s.Trim().Split(':');
            int h, m;
            if (parts.Length == 2 && int.TryParse(parts[0], out h) && int.TryParse(parts[1], out m))
            {
                if (h >= 0 && h <= 23 && m >= 0 && m <= 59)
                {
                    normalized = string.Format("{0:00}:{1:00}", h, m);
                    return true;
                }
            }
            return false;
        }

        public static double GetDailyPaidSeconds(WidgetConfig cfg)
        {
            int startSec = ParseHHMMMinutes(cfg.StartTime, 540) * 60;
            int endSec = ParseHHMMMinutes(cfg.EndTime, 1080) * 60;
            int total = endSec - startSec;
            if (total < 60) total = 3600;

            if (cfg.DeductLunch)
            {
                int lStart = ParseHHMMMinutes(cfg.LunchStart, 720) * 60;
                int lEnd = ParseHHMMMinutes(cfg.LunchEnd, 780) * 60;
                if (lEnd > lStart)
                {
                    int ovStart = Math.Max(startSec, lStart);
                    int ovEnd = Math.Min(endSec, lEnd);
                    if (ovEnd > ovStart) total -= (ovEnd - ovStart);
                }
            }
            return Math.Max(60.0, (double)total);
        }

        public static double GetDailySalary(WidgetConfig cfg)
        {
            double amt = cfg.SalaryAmount > 0 ? cfg.SalaryAmount : cfg.MonthlySalary;
            if (amt <= 0) amt = 12000;
            string mode = cfg.SalaryMode ?? "monthly";
            if (mode == "daily") return amt;
            if (mode == "hourly") return amt * (GetDailyPaidSeconds(cfg) / 3600.0);
            double days = cfg.WorkDaysPerMonth > 0 ? cfg.WorkDaysPerMonth : 21.75;
            return amt / days;
        }

        public static double GetHourlySalary(WidgetConfig cfg)
        {
            double hrs = GetDailyPaidSeconds(cfg) / 3600.0;
            return GetDailySalary(cfg) / Math.Max(0.01, hrs);
        }

        public static double GetPerSecondSalary(WidgetConfig cfg)
        {
            return GetDailySalary(cfg) / GetDailyPaidSeconds(cfg);
        }

        public static bool IsWorkingToday(WidgetConfig cfg, DateTime now)
        {
            string todayKey = now.ToString("yyyy-MM-dd");
            if (cfg.TodayOverrideDate == todayKey)
            {
                if (cfg.TodayOverrideMode == "work") return true;
                if (cfg.TodayOverrideMode == "off") return false;
            }
            if (cfg.WorkDays == null || cfg.WorkDays.Length != 7) return true;
            // DayOfWeek: Sun=0, Mon=1..Sat=6 -> Index: Mon=0..Sat=5, Sun=6
            int idx = (now.DayOfWeek == DayOfWeek.Sunday) ? 6 : ((int)now.DayOfWeek - 1);
            return cfg.WorkDays[idx];
        }

        public static WorkStatusSnapshot ComputeToday(WidgetConfig cfg, DateTime now)
        {
            WorkStatusSnapshot st = new WorkStatusSnapshot();
            st.DailyPaidSeconds = GetDailyPaidSeconds(cfg);
            st.IsWorkDay = IsWorkingToday(cfg, now);

            if (!st.IsWorkDay)
            {
                return st;
            }

            int startSec = ParseHHMMMinutes(cfg.StartTime, 540) * 60;
            int endSec = ParseHHMMMinutes(cfg.EndTime, 1080) * 60;
            if (endSec <= startSec) endSec = startSec + 3600;

            int nowSec = now.Hour * 3600 + now.Minute * 60 + now.Second;
            st.SecondsUntilOffWork = Math.Max(0, endSec - nowSec);

            if (nowSec < startSec)
            {
                st.IsBeforeWork = true;
                return st;
            }

            int clampedEnd = Math.Min(nowSec, endSec);
            double regSec = clampedEnd - startSec;

            if (cfg.DeductLunch)
            {
                int lStart = ParseHHMMMinutes(cfg.LunchStart, 720) * 60;
                int lEnd = ParseHHMMMinutes(cfg.LunchEnd, 780) * 60;
                if (lEnd > lStart)
                {
                    if (nowSec >= lStart && nowSec < lEnd && nowSec >= startSec && nowSec < endSec)
                        st.IsLunchBreak = true;

                    int ovStart = Math.Max(startSec, lStart);
                    int ovEnd = Math.Min(clampedEnd, lEnd);
                    if (ovEnd > ovStart) regSec -= (ovEnd - ovStart);
                }
            }

            if (regSec < 0) regSec = 0;
            if (regSec > st.DailyPaidSeconds) regSec = st.DailyPaidSeconds;
            st.RegularWorkedSeconds = regSec;

            if (nowSec >= endSec)
            {
                st.IsAfterWork = true;
                if (cfg.OvertimeEnabled)
                {
                    st.IsOvertime = true;
                    st.OvertimeWorkedSeconds = nowSec - endSec;
                }
            }

            double perSec = GetPerSecondSalary(cfg);
            double mult = cfg.OvertimeMultiplier > 0 ? cfg.OvertimeMultiplier : 1.5;
            st.TotalWorkedSeconds = st.RegularWorkedSeconds + st.OvertimeWorkedSeconds;
            st.EarnedAmount = st.RegularWorkedSeconds * perSec + st.OvertimeWorkedSeconds * perSec * mult;
            st.WorkProgress = Math.Max(0.0, Math.Min(1.0, st.RegularWorkedSeconds / st.DailyPaidSeconds));
            return st;
        }

        public static string FormatMoney(WidgetConfig cfg, double amount)
        {
            string sym = string.IsNullOrEmpty(cfg.CurrencySymbol) ? "¥" : cfg.CurrencySymbol;
            int dec = Math.Max(0, Math.Min(4, cfg.DecimalPlaces));
            return sym + amount.ToString("F" + dec, CultureInfo.InvariantCulture);
        }

        public static string FormatConversionSummary(WidgetConfig cfg)
        {
            string sym = string.IsNullOrEmpty(cfg.CurrencySymbol) ? "¥" : cfg.CurrencySymbol;
            double daily = GetDailySalary(cfg);
            double hrs = GetDailyPaidSeconds(cfg) / 3600.0;
            double hourly = GetHourlySalary(cfg);
            double perSec = GetPerSecondSalary(cfg);
            string hrsText = Math.Abs(hrs - Math.Round(hrs)) < 0.01
                ? Math.Round(hrs).ToString("0", CultureInfo.InvariantCulture)
                : hrs.ToString("0.##", CultureInfo.InvariantCulture);
            return string.Format(CultureInfo.InvariantCulture,
                "日薪 {0}{1:0.00} · 每天计薪 {2} 小时 · 时薪 {0}{3:0.00}\n每秒 {0}{4:0.000000}",
                sym, daily, hrsText, hourly, perSec);
        }
    }

    public class DesensitizedResult
    {
        public string Icon;
        public string Label;
        public string RatioText;
        public double Progress;
        public string DetailedTooltip;
    }

    public static class Desensitizer
    {
        // Lifestyle + entertainment + gear + food milestones (privacy-safe: zero currency shown)
        private static readonly string[] Icons = new string[] {
            "🚇", "☕", "🧋", "🍱", "🎬", "🎁", "💆", "🎮", "⌨️", "🎧", "🏕️", "✈️"
        };
        private static readonly double[] Units = new double[] {
            6.0, 15.0, 28.0, 45.0, 68.0, 99.0, 168.0, 298.0, 499.0, 899.0, 1500.0, 3000.0
        };
        private static readonly string[] Labels = new string[] {
            "通勤地铁票", "续命冰美式", "奶茶自由", "豪华外卖", "IMAX 电影票",
            "潮玩盲盒", "肩颈推拿回血", "Steam 3A大作", "客制化机械键盘", "降噪蓝牙耳机",
            "周末短途露营", "逃离工位机票"
        };

        public static DesensitizedResult Format(double amount)
        {
            int idx = 0;
            for (int i = 0; i < Units.Length; i++)
            {
                if (amount >= Units[i]) idx = i;
            }
            double ratio = Math.Max(0.0, amount / Units[idx]);
            double prog;
            string nextHint;
            if (idx + 1 < Units.Length)
            {
                prog = (amount - Units[idx]) / (Units[idx + 1] - Units[idx]);
                if (prog < 0.0) prog = 0.0;
                if (prog > 1.0) prog = 1.0;
                int remainPct = Math.Max(0, (int)Math.Round((1.0 - prog) * 100.0));
                nextHint = string.Format("下一目标：{0} {1}（还差 {2}%）", Icons[idx + 1], Labels[idx + 1], remainPct);
            }
            else
            {
                prog = ratio - Math.Floor(ratio);
                nextHint = "已达最高档位，继续积累逃离基金！";
            }

            DesensitizedResult r = new DesensitizedResult();
            r.Icon = Icons[idx];
            r.Label = Labels[idx];
            r.RatioText = string.Format("{0}×{1:0.0}", Icons[idx], ratio);
            r.Progress = prog;
            r.DetailedTooltip = string.Format(
                "【防窥脱敏搬砖进度】\n当前等效成果：{0} {1} × {2:0.0}\n{3}\n（点击此处或右上角眼睛图标可切换精确金额显示）",
                Icons[idx], Labels[idx], ratio, nextHint);
            return r;
        }
    }
}
