using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace CyberBarn
{
    public class HolidayInfo
    {
        public string Date;
        public string Name;
        public int DaysLeft;
    }

    public class HolidayCacheEntry
    {
        public string Key;
        public List<HolidayInfo> Items;
    }

    public static class HolidayService
    {
        public static HolidayInfo GetNextHoliday(string baseDir, string country, string subdivision)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            string cc = (country ?? "AU").Trim().ToUpperInvariant();
            string sub = (subdivision ?? "").Trim().ToUpperInvariant();
            int year = DateTime.Now.Year;
            string cacheKey = string.Format("{0}:{1}:{2}", cc, sub, year);
            string cachePath = Path.Combine(baseDir, "holidays-cache.json");

            List<HolidayInfo> items = LoadCache(cachePath, cacheKey);
            if (items == null || items.Count == 0)
            {
                items = FetchForYears(cc, sub, year);
                if (items != null && items.Count > 0)
                {
                    SaveCache(cachePath, cacheKey, items);
                }
            }
            if (items == null || items.Count == 0) return null;

            string todayStr = DateTime.Now.ToString("yyyy-MM-dd");
            DateTime todayDate = DateTime.Today;
            for (int i = 0; i < items.Count; i++)
            {
                if (string.CompareOrdinal(items[i].Date, todayStr) >= 0)
                {
                    DateTime target;
                    if (DateTime.TryParse(items[i].Date, out target))
                    {
                        HolidayInfo h = new HolidayInfo();
                        h.Date = items[i].Date;
                        h.Name = items[i].Name;
                        h.DaysLeft = Math.Max(0, (int)(target.Date - todayDate).TotalDays);
                        return h;
                    }
                }
            }
            return null;
        }

        private static List<HolidayInfo> LoadCache(string path, string key)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string raw = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                HolidayCacheEntry entry = ser.Deserialize<HolidayCacheEntry>(raw);
                if (entry != null && entry.Key == key && entry.Items != null) return entry.Items;
            }
            catch { }
            return null;
        }

        private static void SaveCache(string path, string key, List<HolidayInfo> items)
        {
            try
            {
                HolidayCacheEntry entry = new HolidayCacheEntry();
                entry.Key = key;
                entry.Items = items;
                JavaScriptSerializer ser = new JavaScriptSerializer();
                File.WriteAllText(path, ser.Serialize(entry), Encoding.UTF8);
            }
            catch { }
        }

        private static List<HolidayInfo> FetchForYears(string cc, string sub, int year)
        {
            List<HolidayInfo> all = new List<HolidayInfo>();
            int[] years = new int[] { year, year + 1 };
            for (int i = 0; i < years.Length; i++)
            {
                try
                {
                    List<HolidayInfo> list = (cc == "CN")
                        ? FetchChina(years[i])
                        : FetchNager(cc, years[i], sub);
                    if (list != null) all.AddRange(list);
                }
                catch { }
            }
            all.Sort(delegate(HolidayInfo a, HolidayInfo b) { return string.CompareOrdinal(a.Date, b.Date); });
            return all;
        }

        private static string HttpGet(string url)
        {
            using (WebClient wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers.Add("User-Agent", "CyberBarnPortable/1.0");
                return wc.DownloadString(url);
            }
        }

        private static List<HolidayInfo> FetchNager(string cc, int year, string sub)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            // Primary: Nager.Date v4
            try
            {
                string raw = HttpGet(string.Format("https://nagerholidays.com/api/v4/Holidays/{0}/{1}", cc, year));
                object[] rows = ser.DeserializeObject(raw) as object[];
                if (rows != null)
                {
                    List<HolidayInfo> res = new List<HolidayInfo>();
                    for (int i = 0; i < rows.Length; i++)
                    {
                        Dictionary<string, object> d = rows[i] as Dictionary<string, object>;
                        if (d == null) continue;
                        bool isNational = d.ContainsKey("nationalHoliday") && d["nationalHoliday"] is bool && (bool)d["nationalHoliday"];
                        object[] subs = d.ContainsKey("subdivisionCodes") ? d["subdivisionCodes"] as object[] : null;
                        if (!isNational && subs != null && subs.Length > 0 && !string.IsNullOrEmpty(sub))
                        {
                            bool match = false;
                            for (int j = 0; j < subs.Length; j++)
                            {
                                if (subs[j] != null && subs[j].ToString().ToUpperInvariant() == sub) { match = true; break; }
                            }
                            if (!match) continue;
                        }
                        string dt = d.ContainsKey("date") && d["date"] != null ? d["date"].ToString() : "";
                        if (dt.Length >= 10) dt = dt.Substring(0, 10);
                        string nm = d.ContainsKey("localName") && d["localName"] != null ? d["localName"].ToString()
                                  : (d.ContainsKey("name") && d["name"] != null ? d["name"].ToString() : "Holiday");
                        HolidayInfo h = new HolidayInfo();
                        h.Date = dt; h.Name = nm;
                        res.Add(h);
                    }
                    return res;
                }
            }
            catch { }

            // Fallback: Nager v3
            string raw3 = HttpGet(string.Format("https://date.nager.at/api/v3/PublicHolidays/{0}/{1}", year, cc));
            object[] rows3 = ser.DeserializeObject(raw3) as object[];
            List<HolidayInfo> res3 = new List<HolidayInfo>();
            if (rows3 != null)
            {
                for (int i = 0; i < rows3.Length; i++)
                {
                    Dictionary<string, object> d = rows3[i] as Dictionary<string, object>;
                    if (d == null) continue;
                    bool isGlobal = d.ContainsKey("global") && d["global"] is bool && (bool)d["global"];
                    object[] counties = d.ContainsKey("counties") ? d["counties"] as object[] : null;
                    if (!isGlobal && counties != null && counties.Length > 0 && !string.IsNullOrEmpty(sub))
                    {
                        bool match = false;
                        for (int j = 0; j < counties.Length; j++)
                        {
                            if (counties[j] != null && counties[j].ToString().ToUpperInvariant() == sub) { match = true; break; }
                        }
                        if (!match) continue;
                    }
                    string dt = d.ContainsKey("date") && d["date"] != null ? d["date"].ToString() : "";
                    if (dt.Length >= 10) dt = dt.Substring(0, 10);
                    string nm = d.ContainsKey("localName") && d["localName"] != null ? d["localName"].ToString() : "Holiday";
                    HolidayInfo h = new HolidayInfo();
                    h.Date = dt; h.Name = nm;
                    res3.Add(h);
                }
            }
            return res3;
        }

        private static List<HolidayInfo> FetchChina(int year)
        {
            string[] urls = new string[] {
                string.Format("https://fastly.jsdelivr.net/gh/NateScarlet/holiday-cn@master/{0}.json", year),
                string.Format("https://cdn.jsdelivr.net/gh/NateScarlet/holiday-cn@master/{0}.json", year)
            };
            JavaScriptSerializer ser = new JavaScriptSerializer();
            for (int u = 0; u < urls.Length; u++)
            {
                try
                {
                    string raw = HttpGet(urls[u]);
                    Dictionary<string, object> root = ser.DeserializeObject(raw) as Dictionary<string, object>;
                    if (root == null || !root.ContainsKey("days")) continue;
                    object[] days = root["days"] as object[];
                    if (days == null) continue;
                    List<HolidayInfo> res = new List<HolidayInfo>();
                    string lastName = "";
                    for (int i = 0; i < days.Length; i++)
                    {
                        Dictionary<string, object> d = days[i] as Dictionary<string, object>;
                        if (d == null) continue;
                        bool off = d.ContainsKey("isOffDay") && d["isOffDay"] is bool && (bool)d["isOffDay"];
                        if (!off) continue;
                        string nm = d.ContainsKey("name") && d["name"] != null ? d["name"].ToString() : "假期";
                        string dt = d.ContainsKey("date") && d["date"] != null ? d["date"].ToString() : "";
                        if (nm != lastName && dt.Length >= 10)
                        {
                            HolidayInfo h = new HolidayInfo();
                            h.Date = dt.Substring(0, 10);
                            h.Name = nm;
                            res.Add(h);
                            lastName = nm;
                        }
                    }
                    return res;
                }
                catch { }
            }
            return new List<HolidayInfo>();
        }
    }
}
