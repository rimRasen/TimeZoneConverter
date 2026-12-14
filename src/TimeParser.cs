using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace TimeZoneConverter
{
    /// <summary>A timezone word the parser knows, e.g. "pt" -> Pacific Standard Time.</summary>
    public class ZoneAlias
    {
        public string Key;          // lower-case text as it appears in input
        public string WindowsId;    // TimeZoneInfo id
        public string Label;        // friendly name shown to the user
        public bool? ExpectDst;     // true for "PDT", false for "PST", null for "PT"
    }

    public class ParseResult
    {
        public bool Success;
        public string Error;

        public DateTime SourceLocal;       // wall-clock time in the source zone
        public TimeZoneInfo SourceZone;
        public string SourceLabel;         // "Pacific Time", "UTC+05:30", ...
        public bool ZoneFromText;          // false = fallback zone was used
        public bool DateFromText;          // false = "today" was assumed
        public DateTime TargetLocal;       // wall-clock time in the target zone
        public DateTime Utc;
        public List<string> Notes = new List<string>();
    }

    /// <summary>
    /// Turns free text like "11am PT", "3:30 pm EST tomorrow" or "Dec 20 14:00 CET"
    /// into a moment in time, and converts it to a target zone.
    /// </summary>
    public static class TimeParser
    {
        static readonly List<ZoneAlias> Aliases = new List<ZoneAlias>();
        static Regex aliasRegex;

        static readonly string[] Months = { "jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec" };
        const string MonthPattern = @"(jan|feb|mar|apr|may|jun|jul|aug|sep|sept|oct|nov|dec)(?:uary|ruary|ch|il|e|y|ust|tember|ober|ember)?\.?";

        static readonly HashSet<string> MonthFirstZones = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Pacific Standard Time", "Mountain Standard Time", "US Mountain Standard Time", "Central Standard Time",
            "Eastern Standard Time", "Alaskan Standard Time", "Hawaiian Standard Time"
        };

        static TimeParser()
        {
            // Abbreviations. ExpectDst lets us warn when "PST" is written during daylight saving time.
            AddAbbr("Pacific Standard Time", "Pacific Time", "pt", "pst", "pdt");
            AddAbbr("Mountain Standard Time", "Mountain Time", "mt", "mst", "mdt");
            AddAbbr("Central Standard Time", "Central Time (US)", "ct", "cst", "cdt");
            AddAbbr("Eastern Standard Time", "Eastern Time", "et", "est", "edt");
            AddAbbr("Alaskan Standard Time", "Alaska Time", "akt", "akst", "akdt");
            AddAbbr("Hawaiian Standard Time", "Hawaii Time", null, "hst", null);
            AddAbbr("Atlantic Standard Time", "Atlantic Time", null, "ast", "adt");
            AddAbbr("Newfoundland Standard Time", "Newfoundland Time", null, "nst", "ndt");
            AddAbbr("GMT Standard Time", "UK Time", null, null, "bst");
            AddAbbr("W. Europe Standard Time", "Central European Time", null, "cet", "cest");
            AddAbbr("GTB Standard Time", "Eastern European Time", null, "eet", "eest");
            AddAbbr("W. Central Africa Standard Time", "West Africa Time", null, "wat", null);
            AddAbbr("South Africa Standard Time", "South Africa Time", null, "sast", null);
            AddAbbr("Russian Standard Time", "Moscow Time", null, "msk", null);
            AddAbbr("Turkey Standard Time", "Turkey Time", null, "trt", null);
            AddAbbr("Israel Standard Time", "Israel Time", null, null, "idt");
            AddAbbr("Arabian Standard Time", "Gulf Time", null, "gst", null);
            AddAbbr("Pakistan Standard Time", "Pakistan Time", null, "pkt", null);
            AddAbbr("India Standard Time", "India Time", null, "ist", null);
            AddAbbr("SE Asia Standard Time", "Indochina Time", null, "ict", null);
            AddAbbr("Singapore Standard Time", "Singapore Time", null, "sgt", null);
            AddAbbr("Singapore Standard Time", "Philippine Time", null, "pht", null);
            AddAbbr("China Standard Time", "Hong Kong Time", null, "hkt", null);
            AddAbbr("Tokyo Standard Time", "Japan Time", null, "jst", null);
            AddAbbr("Korea Standard Time", "Korea Time", null, "kst", null);
            AddAbbr("W. Australia Standard Time", "Australian Western Time", null, "awst", null);
            AddAbbr("Cen. Australia Standard Time", "Australian Central Time", null, "acst", "acdt");
            AddAbbr("AUS Eastern Standard Time", "Australian Eastern Time", "aet", "aest", "aedt");
            AddAbbr("New Zealand Standard Time", "New Zealand Time", "nzt", "nzst", "nzdt");
            AddAbbr("E. South America Standard Time", "Brasilia Time", null, "brt", null);
            AddAbbr("UTC", "UTC", "utc", null, null);
            AddAbbr("UTC", "UTC", "gmt", null, null);
            AddAbbr("UTC", "UTC", "zulu", null, null);

            // Spelled-out names ("pacific", "pacific time", "pacific standard time", ...)
            AddName("Pacific Standard Time", "Pacific Time", "pacific");
            AddName("Mountain Standard Time", "Mountain Time", "mountain");
            AddName("Central Standard Time", "Central Time (US)", "central");
            AddName("Eastern Standard Time", "Eastern Time", "eastern");
            AddName("W. Europe Standard Time", "Central European Time", "central european", "central europe");
            AddName("GTB Standard Time", "Eastern European Time", "eastern european", "eastern europe");
            AddName("GMT Standard Time", "UK Time", "british", "uk");
            AddName("India Standard Time", "India Time", "india", "indian");
            AddName("Tokyo Standard Time", "Japan Time", "japan");
            AddName("UTC", "UTC", "universal", "coordinated universal");

            // Cities
            AddCity("GMT Standard Time", "london", "dublin", "lisbon");
            AddCity("W. Europe Standard Time", "berlin", "rome", "amsterdam", "vienna", "stockholm", "oslo", "zurich");
            AddCity("Romance Standard Time", "paris", "madrid", "brussels", "copenhagen");
            AddCity("Central European Standard Time", "warsaw");
            AddCity("W. Central Africa Standard Time", "lagos");
            AddCity("Egypt Standard Time", "cairo");
            AddCity("South Africa Standard Time", "johannesburg");
            AddCity("FLE Standard Time", "kyiv", "kiev", "helsinki");
            AddCity("GTB Standard Time", "athens", "bucharest");
            AddCity("Turkey Standard Time", "istanbul");
            AddCity("Russian Standard Time", "moscow");
            AddCity("Arabian Standard Time", "dubai", "abu dhabi");
            AddCity("Arab Standard Time", "riyadh");
            AddCity("Pakistan Standard Time", "karachi");
            AddCity("India Standard Time", "mumbai", "delhi", "new delhi", "bangalore", "kolkata");
            AddCity("SE Asia Standard Time", "bangkok", "jakarta");
            AddCity("Singapore Standard Time", "singapore", "manila", "kuala lumpur");
            AddCity("China Standard Time", "hong kong", "beijing", "shanghai");
            AddCity("Taipei Standard Time", "taipei");
            AddCity("Tokyo Standard Time", "tokyo");
            AddCity("Korea Standard Time", "seoul");
            AddCity("AUS Eastern Standard Time", "sydney", "melbourne", "canberra");
            AddCity("E. Australia Standard Time", "brisbane");
            AddCity("Cen. Australia Standard Time", "adelaide");
            AddCity("W. Australia Standard Time", "perth");
            AddCity("New Zealand Standard Time", "auckland", "wellington");
            AddCity("Eastern Standard Time", "new york", "nyc", "toronto", "miami", "boston", "washington");
            AddCity("Central Standard Time", "chicago", "dallas", "houston");
            AddCity("Mountain Standard Time", "denver");
            AddCity("US Mountain Standard Time", "phoenix", "arizona");
            AddCity("Pacific Standard Time", "los angeles", "san francisco", "seattle", "vancouver", "california");
            AddCity("Alaskan Standard Time", "anchorage", "alaska");
            AddCity("Hawaiian Standard Time", "honolulu", "hawaii");
            AddCity("Central Standard Time (Mexico)", "mexico city");
            AddCity("E. South America Standard Time", "sao paulo", "rio");
            AddCity("Argentina Standard Time", "buenos aires");

            // Drop entries whose Windows zone is missing on this PC, then build one regex, longest first.
            Aliases.RemoveAll(a => FindZone(a.WindowsId) == null);
            var keys = Aliases.Select(a => a.Key).Distinct().OrderByDescending(k => k.Length)
                              .Select(k => Regex.Escape(k).Replace(@"\ ", @"\s+"));
            aliasRegex = new Regex(@"(?<![\w/])(" + string.Join("|", keys) + @")(?:\s+time)?(?![\w/])",
                                   RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }

        static void AddAbbr(string id, string label, string generic, string std, string dst)
        {
            if (generic != null) Aliases.Add(new ZoneAlias { Key = generic, WindowsId = id, Label = label, ExpectDst = null });
            if (std != null) Aliases.Add(new ZoneAlias { Key = std, WindowsId = id, Label = label, ExpectDst = false });
            if (dst != null) Aliases.Add(new ZoneAlias { Key = dst, WindowsId = id, Label = label, ExpectDst = true });
        }

        static void AddName(string id, string label, params string[] names)
        {
            foreach (var n in names)
            {
                Aliases.Add(new ZoneAlias { Key = n, WindowsId = id, Label = label });
                Aliases.Add(new ZoneAlias { Key = n + " standard", WindowsId = id, Label = label, ExpectDst = false });
                Aliases.Add(new ZoneAlias { Key = n + " daylight", WindowsId = id, Label = label, ExpectDst = true });
                Aliases.Add(new ZoneAlias { Key = n + " summer", WindowsId = id, Label = label, ExpectDst = true });
            }
        }

        static void AddCity(string id, params string[] cities)
        {
            foreach (var c in cities)
            {
                var label = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(c) + " time";
                if (c == "nyc") label = "New York time";
                Aliases.Add(new ZoneAlias { Key = c, WindowsId = id, Label = label });
            }
        }

        public static TimeZoneInfo FindZone(string id)
        {
            if (id == "UTC") return TimeZoneInfo.Utc;
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception) { return null; }
        }

        public static string FormatOffset(TimeSpan off)
        {
            return "UTC" + (off < TimeSpan.Zero ? "−" : "+") + off.Duration().ToString(@"hh\:mm");
        }

        /// <param name="input">What the user typed.</param>
        /// <param name="fallbackZone">Zone to assume when the text names none.</param>
        /// <param name="targetZone">The user's own zone.</param>
        /// <param name="utcNow">Current time (injectable for tests).</param>
        public static ParseResult Parse(string input, TimeZoneInfo fallbackZone, TimeZoneInfo targetZone, DateTime utcNow)
        {
            var r = new ParseResult();
            string s = " " + (input ?? "").ToLowerInvariant().Trim() + " ";
            if (s.Trim().Length == 0) { r.Error = "Type a time, for example: 11am PT"; return r; }

            // ISO 8601 "2026-12-20T14:00Z" / "...T14:00+02:00"
            s = Regex.Replace(s, @"(\d{4}-\d{1,2}-\d{1,2})t(\d)", "$1 $2");
            s = Regex.Replace(s, @"(\d{1,2}:\d{2}(?::\d{2})?(?:\.\d+)?)z\b", "$1 utc");
            s = Regex.Replace(s, @"(\d{1,2}:\d{2}(?::\d{2})?(?:\.\d+)?)([+-]\d{2}:?\d{2})\b", "$1 utc$2");
            s = Regex.Replace(s, @"(\d)\s*(?:o'?clock)", "$1");

            // ---------- 1. timezone ----------
            ZoneAlias alias = null; string aliasText = null;
            var off = Regex.Match(s, @"\b(?:utc|gmt)\s*([+\-−])\s*(\d{1,2})(?::?(\d{2}))?\b");
            if (off.Success)
            {
                int h = int.Parse(off.Groups[2].Value);
                int m = off.Groups[3].Success ? int.Parse(off.Groups[3].Value) : 0;
                var span = new TimeSpan(h, m, 0);
                if (off.Groups[1].Value != "+") span = -span;
                if (h > 14 || m >= 60) { r.Error = "That UTC offset doesn't look right."; return r; }
                string name = FormatOffset(span);
                r.SourceZone = TimeZoneInfo.CreateCustomTimeZone(name, span, name, name);
                r.SourceLabel = name;
                r.ZoneFromText = true;
                s = s.Remove(off.Index, off.Length).Insert(off.Index, " ");
            }
            else
            {
                var am = aliasRegex.Match(s);
                if (am.Success)
                {
                    string key = Regex.Replace(am.Groups[1].Value, @"\s+", " ");
                    aliasText = key.Length <= 5 ? key.ToUpperInvariant() : "\"" + key + "\"";
                    alias = Aliases.First(a => a.Key == key);
                    r.SourceZone = FindZone(alias.WindowsId);
                    r.SourceLabel = alias.Label;
                    r.ZoneFromText = true;
                    s = s.Remove(am.Index, am.Length).Insert(am.Index, " ");
                }
            }
            if (r.SourceZone == null)
            {
                r.SourceZone = fallbackZone;
                r.SourceLabel = fallbackZone.Id == "UTC" ? "UTC" : StripOffset(fallbackZone.DisplayName);
            }

            DateTime srcNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, r.SourceZone);
            DateTime today = DateTime.SpecifyKind(srcNow.Date, DateTimeKind.Unspecified);

            // ---------- 2. date ----------
            DateTime? date = null;
            int? year = null, month = null, day = null;
            Match dm;

            if ((dm = Regex.Match(s, @"\b(\d{4})[-/.](\d{1,2})[-/.](\d{1,2})\b")).Success)
            {
                year = int.Parse(dm.Groups[1].Value); month = int.Parse(dm.Groups[2].Value); day = int.Parse(dm.Groups[3].Value);
            }
            else if ((dm = Regex.Match(s, @"\b" + MonthPattern + @"\s+(\d{1,2})(?:st|nd|rd|th)?\b(?:,?\s+(\d{4})\b)?")).Success)
            {
                month = MonthIndex(dm.Groups[1].Value); day = int.Parse(dm.Groups[2].Value);
                if (dm.Groups[3].Success) year = int.Parse(dm.Groups[3].Value);
            }
            else if ((dm = Regex.Match(s, @"\b(\d{1,2})(?:st|nd|rd|th)?\s+(?:of\s+)?" + MonthPattern + @"(?:,?\s+(\d{4})\b)?")).Success)
            {
                day = int.Parse(dm.Groups[1].Value); month = MonthIndex(dm.Groups[2].Value);
                if (dm.Groups[3].Success) year = int.Parse(dm.Groups[3].Value);
            }
            else if ((dm = Regex.Match(s, @"(?<![\d:])(\d{1,2})([/.])(\d{1,2})(?:\2(\d{2}|\d{4}))?(?![\d:])")).Success
                     && (dm.Groups[2].Value == "/" || dm.Groups[4].Success))
            {
                int a = int.Parse(dm.Groups[1].Value), b = int.Parse(dm.Groups[3].Value);
                bool monthFirst = dm.Groups[2].Value == "/" && MonthFirstZones.Contains(r.SourceZone.Id);
                if (a > 12) monthFirst = false; else if (b > 12) monthFirst = true;
                month = monthFirst ? a : b; day = monthFirst ? b : a;
                if (dm.Groups[4].Success)
                {
                    year = int.Parse(dm.Groups[4].Value);
                    if (year < 100) year += 2000;
                }
                if (a <= 12 && b <= 12 && a != b)
                    r.Notes.Add("Read " + dm.Value.Trim() + " as " + (monthFirst ? "month/day" : "day/month") + ".");
            }
            else dm = null;

            if (dm != null)
            {
                s = s.Remove(dm.Index, dm.Length).Insert(dm.Index, " ");
                if (month < 1 || month > 12 || day < 1 || day > 31) { r.Error = "That date doesn't look right."; return r; }
                if (year.HasValue)
                {
                    if (day > DateTime.DaysInMonth(year.Value, month.Value)) { r.Error = "That date doesn't exist."; return r; }
                    date = new DateTime(year.Value, month.Value, day.Value);
                }
                else
                {
                    // No year: pick whichever of last/this/next year is closest to today.
                    DateTime best = DateTime.MinValue; double bestDist = double.MaxValue;
                    for (int y = today.Year - 1; y <= today.Year + 1; y++)
                    {
                        if (day > DateTime.DaysInMonth(y, month.Value)) continue;
                        var c = new DateTime(y, month.Value, day.Value);
                        double d = Math.Abs((c - today).TotalDays);
                        if (d < bestDist) { bestDist = d; best = c; }
                    }
                    if (bestDist == double.MaxValue) { r.Error = "That date doesn't exist."; return r; }
                    date = best;
                }
            }

            var rel = Regex.Match(s, @"\b(today|tonight|this\s+(?:morning|afternoon|evening)|tomorrow|tmrw|tmr|yesterday)\b");
            if (rel.Success)
            {
                if (date == null)
                {
                    string w = rel.Groups[1].Value;
                    date = w.StartsWith("tom") || w.StartsWith("tm") ? today.AddDays(1)
                         : w == "yesterday" ? today.AddDays(-1) : today;
                }
                s = s.Remove(rel.Index, rel.Length).Insert(rel.Index, " ");
            }

            var wd = Regex.Match(s, @"\b(next\s+|this\s+)?(mon|tue|wed|thu|fri|sat|sun)(?:day|sday|nesday|rsday|urday|s|r|rs)?\b\.?,?");
            if (wd.Success)
            {
                if (date == null)
                {
                    int want = Array.IndexOf(new[] { "sun", "mon", "tue", "wed", "thu", "fri", "sat" }, wd.Groups[2].Value);
                    int diff = (want - (int)today.DayOfWeek + 7) % 7;
                    if (wd.Groups[1].Value.Trim() == "next" && diff == 0) diff = 7;
                    date = today.AddDays(diff);
                }
                else if ((int)date.Value.DayOfWeek != Array.IndexOf(new[] { "sun", "mon", "tue", "wed", "thu", "fri", "sat" }, wd.Groups[2].Value))
                {
                    r.Notes.Add("Heads up: " + date.Value.ToString("MMM d", CultureInfo.InvariantCulture) + " is a " + date.Value.DayOfWeek + ", not the weekday written.");
                }
                s = s.Remove(wd.Index, wd.Length).Insert(wd.Index, " ");
            }

            // ---------- 3. time ----------
            int hour = -1, minute = 0;
            var special = Regex.Match(s, @"\b(noon|midday|midnight)\b");
            if (special.Success)
            {
                hour = special.Groups[1].Value == "midnight" ? 0 : 12;
                s = s.Remove(special.Index, special.Length);
            }
            else
            {
                Match best = null; int bestScore = -1;
                foreach (Match m in Regex.Matches(s, @"(?<![\w:.])(\d{1,2})(?:[:.h](\d{2}))?(?::\d{2}(?:\.\d+)?)?(?:\s*(a\.?\s?m\.?|p\.?\s?m\.?)|(a|p))?(?![\w:])"))
                {
                    int score = (m.Groups[3].Success || m.Groups[4].Success ? 2 : 0) + (m.Groups[2].Success ? 1 : 0);
                    if (score > bestScore) { best = m; bestScore = score; }
                }
                if (best != null)
                {
                    hour = int.Parse(best.Groups[1].Value);
                    minute = best.Groups[2].Success ? int.Parse(best.Groups[2].Value) : 0;
                    string ap = best.Groups[3].Success ? best.Groups[3].Value : best.Groups[4].Value;
                    if (ap.Length > 0)
                    {
                        if (hour < 1 || hour > 12) { r.Error = "With am/pm the hour must be 1-12."; return r; }
                        bool pm = ap[0] == 'p';
                        if (hour == 12) hour = pm ? 12 : 0; else if (pm) hour += 12;
                    }
                    if (hour > 23 && !(hour == 24 && minute == 0)) { r.Error = "That time doesn't look right."; return r; }
                    if (minute > 59) { r.Error = "That time doesn't look right."; return r; }
                }
            }
            if (hour < 0)
            {
                r.Error = r.ZoneFromText ? "Found the timezone (" + r.SourceLabel + ") but no time. Try e.g. 11am or 14:30."
                                         : "Couldn't find a time. Try e.g. 11am PT or 14:30 CET.";
                return r;
            }

            r.DateFromText = date.HasValue;
            DateTime local = (date ?? today).AddHours(hour).AddMinutes(minute);

            // ---------- 4. convert ----------
            if (r.SourceZone.IsInvalidTime(local))
            {
                r.Notes.Add(local.ToString("t", CultureInfo.CurrentCulture) + " doesn't exist on that day in " + r.SourceLabel + " (clocks jump forward); shifted by one hour.");
                local = local.AddHours(1);
            }
            if (r.SourceZone.IsAmbiguousTime(local))
                r.Notes.Add("That time happens twice that day in " + r.SourceLabel + " (clocks go back); using the first one.");

            r.SourceLocal = local;
            DateTime utc;
            if (r.SourceZone.IsAmbiguousTime(local))
            {
                var offsets = r.SourceZone.GetAmbiguousTimeOffsets(local);
                var maxOff = offsets.Max();
                utc = DateTime.SpecifyKind(local - maxOff, DateTimeKind.Utc);
            }
            else
            {
                utc = TimeZoneInfo.ConvertTimeToUtc(local, r.SourceZone);
            }
            r.Utc = utc;
            r.TargetLocal = TimeZoneInfo.ConvertTimeFromUtc(utc, targetZone);

            if (alias != null && alias.ExpectDst.HasValue && r.SourceZone.SupportsDaylightSavingTime)
            {
                bool isDst = r.SourceZone.IsDaylightSavingTime(local);
                if (isDst != alias.ExpectDst.Value)
                {
                    r.Notes.Add(aliasText + " was written, but on that date " + alias.Label + " is on "
                        + (isDst ? "daylight" : "standard") + " time (" + FormatOffset(r.SourceZone.GetUtcOffset(local))
                        + "). People usually mean the local time there, so that's what's shown.");
                }
            }

            r.Success = true;
            return r;
        }

        static int MonthIndex(string m)
        {
            return Array.IndexOf(Months, m.Substring(0, 3)) + 1;
        }

        public static string StripOffset(string displayName)
        {
            return Regex.Replace(displayName, @"^\(UTC[^)]*\)\s*", "");
        }
    }
}
