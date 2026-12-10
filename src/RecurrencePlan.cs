using System;
using System.Collections.Generic;
using System.Globalization;

namespace StickiesClone
{
    /// <summary>
    /// The rules behind the "Set recurrence" window. Keeping them here (rather
    /// than in the form) means they can be validated and tested without showing
    /// a dialog, and the dialog cannot save a half-understood schedule.
    /// </summary>
    public class RecurrencePlan
    {
        public static readonly string[] DayNames = { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
        public static readonly DayOfWeek[] DayValues =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };
        public static readonly string[] UnitNames = { "minute", "hour", "day", "week", "month", "year" };

        /// <summary>Repeat the alarm; when false a single alarm is set at Start.</summary>
        public bool Repeat = true;
        /// <summary>daily, weekly, monthly, yearly or every.</summary>
        public string Mode = "daily";
        /// <summary>The first day the schedule may fire, at midnight.</summary>
        public DateTime Start = DateTime.Now.Date;
        /// <summary>Optional last day (inclusive).</summary>
        public DateTime? End;
        /// <summary>Time of day the alarm should sound.</summary>
        public TimeSpan TimeOfDay = new TimeSpan(9, 0, 0);

        public List<DayOfWeek> Days = new List<DayOfWeek>();
        public int MonthDay = 1;
        /// <summary>0 = day of the month, 1..5 = first..fifth weekday, 5 = last.</summary>
        public int Nth = 0;
        public int Weekday = 1;
        public int YearMonth = 1;
        public int Every = 1;
        public string EveryUnit = "hour";

        public bool PlaySoundOnWake = true;
        public bool TriggerAlarmOnWake = true;
        public bool TopOnWake = false;

        public static RecurrencePlan FromNote(Note n, AppSettings defaults)
        {
            RecurrencePlan p = new RecurrencePlan();
            if (n == null) return p;

            string mode = n.AlarmRepeat == null ? "none" : n.AlarmRepeat;
            p.Repeat = n.RecurEnabled && mode != "none";
            if (mode == "weekly" || mode == "monthly" || mode == "yearly" || mode == "every")
                p.Mode = mode;
            // A note that has never had an alarm opens with Repeat ticked, the
            // way Stickies' Recur dialog does; a one-off alarm reads as one-off.
            if (!n.AlarmTime.HasValue && (n.AlarmRepeat == null || n.AlarmRepeat == "none"))
                p.Repeat = true;

            DateTime now = DateTime.Now;
            DateTime seed = n.AlarmTime.HasValue ? n.AlarmTime.Value : now.AddMinutes(10);
            p.Start = (seed > now ? seed : now.AddMinutes(10)).Date;
            p.TimeOfDay = seed.TimeOfDay;
            p.End = n.RecurEnd;

            p.MonthDay = Math.Max(1, Math.Min(31, n.RecurMonthDay));
            p.Nth = Math.Max(0, Math.Min(5, n.RecurNth));
            p.Weekday = Math.Max(0, Math.Min(6, n.RecurWeekday));
            p.YearMonth = Math.Max(1, Math.Min(12, n.RecurYearMonth));
            p.Every = Math.Max(1, Math.Min(999, n.RecurEvery));
            if (Array.IndexOf(UnitNames, n.RecurEveryUnit) >= 0) p.EveryUnit = n.RecurEveryUnit;

            string[] wanted = (n.RecurDays ?? "").Split(',');
            for (int i = 0; i < DayNames.Length; i++)
            {
                if (Array.IndexOf(wanted, DayNames[i]) >= 0) p.Days.Add(DayValues[i]);
            }
            if (p.Days.Count == 0 && p.Mode == "weekly")
                p.Days.Add(seed.DayOfWeek);

            // A note that has never been slept or woken follows the defaults
            // from Settings > Alerts instead of looking unconfigured.
            bool untouched = !n.SleepSoundOnWake && !n.SleepTriggerAlarm && !n.SleepTopOnWake;
            if (defaults != null && untouched)
            {
                p.PlaySoundOnWake = defaults.DefaultPlaySoundOnWake;
                p.TriggerAlarmOnWake = defaults.DefaultTriggerAlarmOnWake;
                p.TopOnWake = defaults.OnTopOnWakeMode == "on";
            }
            else
            {
                p.PlaySoundOnWake = n.SleepSoundOnWake;
                p.TriggerAlarmOnWake = n.SleepTriggerAlarm;
                p.TopOnWake = n.SleepTopOnWake;
            }
            return p;
        }

        /// <summary>Straight text for a menu or the manager: "Daily at 09:00".</summary>
        public string Describe()
        {
            string at = DateTime.Today.Add(TimeOfDay).ToString("HH:mm", CultureInfo.InvariantCulture);
            if (!Repeat) return "Once, " + Start.ToString("ddd d MMM", CultureInfo.InvariantCulture) + " " + at;
            if (Mode == "daily") return "Daily at " + at;
            if (Mode == "weekly")
            {
                string days = "";
                for (int i = 0; i < DayNames.Length; i++)
                {
                    if (!Days.Contains(DayValues[i])) continue;
                    if (days.Length > 0) days += ", ";
                    days += DayNames[i];
                }
                return "Weekly on " + (days.Length == 0 ? "(no days)" : days) + " at " + at;
            }
            if (Mode == "monthly")
            {
                if (Nth > 0)
                {
                    string[] ordinals = { "", "first", "second", "third", "fourth", "last" };
                    string nth = ordinals[Math.Max(1, Math.Min(5, Nth))];
                    string day = ((DayOfWeek)Math.Max(0, Math.Min(6, Weekday))).ToString();
                    return "Monthly on the " + nth + " " + day + " at " + at;
                }
                return "Monthly on day " + MonthDay + " at " + at;
            }
            if (Mode == "yearly")
                return "Yearly on " + MonthDay + " " +
                    new DateTime(2000, Math.Max(1, Math.Min(12, YearMonth)), 1).ToString("MMMM", CultureInfo.InvariantCulture) +
                    " at " + at;
            return "Every " + Every + " " + EveryUnit + (Every == 1 ? "" : "s");
        }

        public bool Validate(DateTime now, out string error)
        {
            error = null;
            DateTime first = Start.Date.Add(TimeOfDay);
            if (first <= now)
            {
                error = "The start time is in the past. Choose a later start time.";
                return false;
            }
            if (End.HasValue && End.Value.Date.Add(TimeOfDay) < first)
            {
                error = "The end time must be on or after the start time.";
                return false;
            }
            if (Repeat && Mode == "weekly" && Days.Count == 0)
            {
                error = "Choose at least one day of the week.";
                return false;
            }
            if (Repeat && Mode == "every" && (Every < 1 || Array.IndexOf(UnitNames, EveryUnit) < 0))
            {
                error = "Choose how often the note should repeat.";
                return false;
            }
            if (Repeat)
            {
                Note probe = new Note();
                probe.RecurEnabled = true;
                probe.AlarmRepeat = Mode;
                probe.AlarmTime = first;
                CopyTo(probe);
                DateTime? next = probe.NextAlarm(first.AddSeconds(-1));
                if (!next.HasValue)
                {
                    error = "Nothing fits between the start and end dates. Widen the dates or repeat more often.";
                    return false;
                }
            }
            return true;
        }

        /// <summary>Applies the plan to a note and points its alarm at the next occurrence.</summary>
        public void ApplyTo(Note n)
        {
            if (n == null) return;

            n.RecurEnabled = Repeat;
            n.SleepSoundOnWake = PlaySoundOnWake;
            n.SleepTriggerAlarm = TriggerAlarmOnWake;
            n.SleepTopOnWake = TopOnWake;
            n.RecurEnd = End;
            n.AlarmRepeat = Repeat ? Mode : "none";

            CopyTo(n);
            DateTime seed = Start.Date.Add(TimeOfDay);
            n.AlarmTime = seed;

            if (Repeat)
            {
                // First occurrence on or after the chosen start.
                DateTime? next = n.NextAlarm(seed.AddSeconds(-1));
                if (next.HasValue) n.AlarmTime = next.Value;
            }
            n.Touch();
        }

        private void CopyTo(Note n)
        {
            string days = "";
            for (int i = 0; i < DayNames.Length; i++)
            {
                if (!Days.Contains(DayValues[i])) continue;
                if (days.Length > 0) days += ",";
                days += DayNames[i];
            }
            if (days.Length > 0 || Mode == "weekly") n.RecurDays = days;
            n.RecurMonthDay = Math.Max(1, Math.Min(31, MonthDay));
            n.RecurNth = Math.Max(0, Math.Min(5, Nth));
            n.RecurWeekday = Math.Max(0, Math.Min(6, Weekday));
            n.RecurYearMonth = Math.Max(1, Math.Min(12, YearMonth));
            n.RecurEvery = Math.Max(1, Math.Min(999, Every));
            n.RecurEveryUnit = Array.IndexOf(UnitNames, EveryUnit) >= 0 ? EveryUnit : "hour";
        }

        /// <summary>Removes an alarm and its repeat rule, keeping the note itself.</summary>
        public static void ClearAlarm(Note n)
        {
            if (n == null) return;
            n.AlarmTime = null;
            n.AlarmRepeat = "none";
            n.RecurEnabled = false;
            n.RecurEnd = null;
            n.Touch();
        }
    }
}
