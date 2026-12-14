using System;
using System.Linq;
using TimeZoneConverter;

// Run with:  powershell -ExecutionPolicy Bypass -File build.ps1 -Test
static class ParserTests
{
    // "Now" is fixed to Monday 14 Dec 2026, 10:00 UTC. Target zone is West Central Africa (UTC+1, no DST).
    static readonly DateTime Now = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);
    static readonly TimeZoneInfo Target = TimeZoneInfo.FindSystemTimeZoneById("W. Central Africa Standard Time");
    static int failed, passed;

    static int Main()
    {
        Ok("11am PT", "2026-12-14 20:00");
        Ok("11 am pt", "2026-12-14 20:00");
        Ok("11am PDT", "2026-12-14 20:00", note: "standard time");
        Ok("3:30 pm EST tomorrow", "2026-12-15 21:30");
        Ok("Dec 20 14:00 CET", "2026-12-20 14:00");
        Ok("20 December 2026, 2pm CET", "2026-12-20 14:00");
        Ok("9:00 UTC+5:30", "2026-12-14 04:30");
        Ok("9:00 GMT-3", "2026-12-14 13:00");
        Ok("2026-07-04 12:00 ET", "2026-07-04 17:00");
        Ok("July 4 noon pacific", "2026-07-04 20:00");
        Ok("Friday 6pm London", "2026-12-18 19:00");
        Ok("next mon 9am est", "2026-12-21 15:00");
        Ok("12/20 9am ET", "2026-12-20 15:00");
        Ok("12/11 9am ET", "2026-12-11 15:00", note: "month/day");
        Ok("11/12 9am CET", "2026-12-11 09:00", note: "day/month");
        Ok("20/12/2026 21:00 IST", "2026-12-20 16:30");
        Ok("11pm PT", "2026-12-15 08:00");
        Ok("2026-12-20T14:00Z", "2026-12-20 15:00");
        Ok("2026-12-20T14:00+02:00", "2026-12-20 13:00");
        Ok("10 a.m. Eastern Time", "2026-12-14 16:00");
        Ok("midnight JST", "2026-12-13 16:00");
        Ok("noon", "2026-12-14 13:00");                 // fallback zone = UTC
        Ok("5p ct", "2026-12-15 00:00");
        Ok("6pm Sydney", "2026-12-14 08:00");
        Ok("Mar 8 2026 2:30am PT", "2026-03-08 11:30", note: "doesn't exist");
        Ok("Tue, Dec 15 at 8 PM ET", "2026-12-16 02:00");
        Ok("14h30 New York", "2026-12-14 20:30");
        Ok("Jan 5 10am pst", "2027-01-05 19:00");       // no year -> nearest Jan 5
        Fail("hello");
        Fail("PT");
        Fail("13pm PT");
        Fail("");

        Console.WriteLine();
        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }

    static void Ok(string input, string expected, string note = null)
    {
        var r = TimeParser.Parse(input, TimeZoneInfo.Utc, Target, Now);
        string got = r.Success ? r.TargetLocal.ToString("yyyy-MM-dd HH:mm") : "ERROR: " + r.Error;
        bool good = got == expected && (note == null || r.Notes.Any(n => n.Contains(note)));
        Report(good, input, expected + (note != null ? " [note: " + note + "]" : ""), got + (r.Notes.Count > 0 ? " | " + string.Join(" / ", r.Notes) : ""));
    }

    static void Fail(string input)
    {
        var r = TimeParser.Parse(input, TimeZoneInfo.Utc, Target, Now);
        Report(!r.Success, input, "(error)", r.Success ? r.TargetLocal.ToString("yyyy-MM-dd HH:mm") : r.Error);
    }

    static void Report(bool good, string input, string expected, string got)
    {
        if (good) { passed++; Console.WriteLine("PASS  " + input.PadRight(28) + " -> " + got); }
        else { failed++; Console.WriteLine("FAIL  " + input.PadRight(28) + " expected " + expected + ", got " + got); }
    }
}
