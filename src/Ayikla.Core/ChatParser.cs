using System.Text;
using System.Text.RegularExpressions;

namespace Ayikla.Core;

public enum DateOrder { DayMonthYear, MonthDayYear, YearMonthDay }

public readonly record struct MessageTime(int Year, int Month, int Day, int Hour, int Minute, int Second)
{
    public DateOnly Date => new(Year, Month, Day);
    public DayOfWeek Weekday => Date.DayOfWeek;
    public DateTime Local => new(Year, Month, Day, Hour, Minute, Second, DateTimeKind.Local);
}

public sealed record MediaItem(string Name, IMediaEntry Entry, MessageTime When, bool IsVideo);

public sealed record OmittedMedia(MessageTime When, bool IsVideo);

public sealed class ParsedChat
{
    public required IReadOnlyList<MediaItem> Items { get; init; }
    public required IReadOnlyList<OmittedMedia> Omitted { get; init; }
    public required int MessageCount { get; init; }
    public DateOrder Order { get; init; }
    public DateOnly? FirstDate { get; init; }
    public DateOnly? LastDate { get; init; }
}

public static class ChatParser
{
    // WhatsApp wraps names and some lines in bidi marks; they break the header match.
    static readonly Regex Bidi = new("[‎‏‪-‮⁦-⁩﻿]", RegexOptions.Compiled);

    // Covers Android "20.11.2024 10:30 - ", iOS "[20.11.2024 10:30:15] ", US "11/20/24, 10:30 AM - ",
    // ISO "2024-11-20 10:30 - " and Turkish ÖÖ/ÖS clocks.
    static readonly Regex Head = new(
        @"^\[?([0-9]{1,4})[./-]([0-9]{1,2})[./-]([0-9]{1,4})\.?,?\s+([0-9]{1,2})[:.]([0-9]{2})(?:[:.]([0-9]{2}))?\s*([AaPp]\.?\s?[Mm]\.?|ÖÖ|ÖS|öö|ös)?\s*\]?\s*(?:[-–]\s)?",
        RegexOptions.Compiled);

    static readonly Regex MediaName = new(
        @"[A-Za-z0-9_\-.]+\.(?:jpe?g|png|webp|heic|heif|gif|mp4|3gp|mov|m4v|mkv|avi)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    static readonly Regex VideoExt = new(@"\.(?:mp4|3gp|mov|m4v|mkv|avi)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    static readonly Regex Sticker = new(@"^STK-|-STICKER-", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    static readonly Regex OmittedText = new(
        "(medya dahil edilmedi|media omitted|görüntü dahil edilmedi|image omitted|resim dahil edilmedi|fotoğraf dahil edilmedi|video dahil edilmedi|video omitted)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    static readonly Regex AndroidFileDate = new(@"-(\d{4})(\d{2})(\d{2})-WA", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    static readonly Regex IosFileDate = new(@"-(\d{4})-(\d{2})-(\d{2})-\d{2}-\d{2}-\d{2}", RegexOptions.Compiled);

    sealed class RawMessage
    {
        public required string A;
        public int B;
        public required string C;
        public int Hour, Minute, Second;
        public string AmPm = "";
        public readonly StringBuilder Text = new();
    }

    public static bool IsVideo(string name) => VideoExt.IsMatch(name);

    public static bool IsSticker(string name) => Sticker.IsMatch(name);

    public static ParsedChat Parse(string text, IReadOnlyDictionary<string, IMediaEntry> media)
    {
        var raws = new List<RawMessage>();
        RawMessage? cur = null;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = Bidi.Replace(rawLine.TrimEnd('\r'), "");
            var m = Head.Match(line);
            if (m.Success)
            {
                cur = new RawMessage
                {
                    A = m.Groups[1].Value,
                    B = int.Parse(m.Groups[2].Value),
                    C = m.Groups[3].Value,
                    Hour = int.Parse(m.Groups[4].Value),
                    Minute = int.Parse(m.Groups[5].Value),
                    Second = m.Groups[6].Success ? int.Parse(m.Groups[6].Value) : 0,
                    AmPm = m.Groups[7].Value,
                };
                cur.Text.Append(line, m.Length, line.Length - m.Length);
                raws.Add(cur);
            }
            else
            {
                cur?.Text.Append('\n').Append(line);
            }
        }

        if (raws.Count == 0)
            return new ParsedChat { Items = [], Omitted = [], MessageCount = 0 };

        var order = DetectOrder(raws);
        var items = new List<MediaItem>();
        var omitted = new List<OmittedMedia>();
        DateOnly? first = null, last = null;

        foreach (var r in raws)
        {
            if (ToTime(r, order) is not { } when) continue;
            var date = when.Date;
            if (first is null || date < first) first = date;
            if (last is null || date > last) last = date;

            var body = r.Text.ToString();
            var seen = new HashSet<IMediaEntry>();
            foreach (Match nm in MediaName.Matches(body))
            {
                var name = nm.Value;
                if (IsSticker(name)) continue;
                if (media.TryGetValue(name.ToLowerInvariant(), out var entry) && seen.Add(entry))
                    items.Add(new MediaItem(name, entry, when, IsVideo(name)));
            }
            if (OmittedText.IsMatch(body))
                omitted.Add(new OmittedMedia(when, body.Contains("video", StringComparison.OrdinalIgnoreCase)));
        }

        return new ParsedChat
        {
            Items = items,
            Omitted = omitted,
            MessageCount = raws.Count,
            Order = order,
            FirstDate = first,
            LastDate = last,
        };
    }

    static DateOrder DetectOrder(List<RawMessage> raws)
    {
        if (raws[0].A.Length == 4) return DateOrder.YearMonthDay;
        if (raws.Any(r => int.Parse(r.A) > 12)) return DateOrder.DayMonthYear;
        if (raws.Any(r => r.B > 12)) return DateOrder.MonthDayYear;

        // Every day number is ≤ 12, so the header alone can't tell 05.06 from 06.05.
        // Media file names carry the real date; whichever reading lands within three days of it wins.
        int dmyVotes = 0, mdyVotes = 0;
        foreach (var r in raws)
        {
            foreach (Match nm in MediaName.Matches(r.Text.ToString()))
            {
                if (FileDate(nm.Value) is not { } fileDate) continue;
                var year = FullYear(r.C);
                if (TryDate(year, r.B, int.Parse(r.A)) is { } asDmy && WithinDays(asDmy, fileDate)) dmyVotes++;
                if (TryDate(year, int.Parse(r.A), r.B) is { } asMdy && WithinDays(asMdy, fileDate)) mdyVotes++;
            }
        }
        if (mdyVotes > dmyVotes) return DateOrder.MonthDayYear;
        if (dmyVotes > mdyVotes) return DateOrder.DayMonthYear;
        return raws.Any(r => r.AmPm.Length > 0 && char.ToLowerInvariant(r.AmPm[0]) is 'a' or 'p')
            ? DateOrder.MonthDayYear
            : DateOrder.DayMonthYear;
    }

    static bool WithinDays(DateOnly messageDate, DateOnly fileDate)
    {
        var diff = fileDate.DayNumber - messageDate.DayNumber;
        return diff is >= 0 and <= 3;
    }

    static int FullYear(string s)
    {
        var y = int.Parse(s);
        return y < 100 ? 2000 + y : y;
    }

    static DateOnly? TryDate(int y, int mo, int d)
    {
        if (y < 1980 || y > 2107 || mo < 1 || mo > 12 || d < 1 || d > DateTime.DaysInMonth(y, mo)) return null;
        return new DateOnly(y, mo, d);
    }

    public static DateOnly? FileDate(string name)
    {
        var m = AndroidFileDate.Match(name);
        if (!m.Success) m = IosFileDate.Match(name);
        if (!m.Success) return null;
        return TryDate(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value));
    }

    static MessageTime? ToTime(RawMessage r, DateOrder order)
    {
        int y, mo, d;
        switch (order)
        {
            case DateOrder.YearMonthDay:
                y = int.Parse(r.A); mo = r.B; d = int.Parse(r.C);
                break;
            case DateOrder.MonthDayYear:
                y = FullYear(r.C); mo = int.Parse(r.A); d = r.B;
                break;
            default:
                y = FullYear(r.C); d = int.Parse(r.A); mo = r.B;
                break;
        }
        if (TryDate(y, mo, d) is null) return null;

        var h = r.Hour;
        var ap = r.AmPm.ToLowerInvariant();
        if ((ap.StartsWith('p') || ap == "ös") && h < 12) h += 12;
        if ((ap.StartsWith('a') || ap == "öö") && h == 12) h = 0;
        if (h > 23 || r.Minute > 59 || r.Second > 59) return null;

        return new MessageTime(y, mo, d, h, r.Minute, r.Second);
    }

    public static (List<MediaItem> Items, List<OmittedMedia> Omitted) Filter(
        ParsedChat chat, DateOnly from, DateOnly to, IReadOnlySet<DayOfWeek> days, bool includeVideo)
    {
        bool Match(MessageTime w) => w.Date >= from && w.Date <= to && days.Contains(w.Weekday);
        var items = chat.Items.Where(i => Match(i.When) && (includeVideo || !i.IsVideo)).ToList();
        var omitted = chat.Omitted.Where(o => Match(o.When) && (includeVideo || !o.IsVideo)).ToList();
        return (items, omitted);
    }
}
