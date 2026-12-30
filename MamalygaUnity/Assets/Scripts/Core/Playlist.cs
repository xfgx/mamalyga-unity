using System.Collections.Generic;

namespace Mamalyga.Core
{
    public sealed class SongDef { public readonly string Id, Title, Author, Page; public readonly int Bpm; public SongDef(string id, string title, string author, int bpm, string page) { Id = id; Title = title; Author = author; Bpm = bpm; Page = page; } }

    /// <summary>Свободная музыка в телефоне героя: всё под CC0, взято с OpenGameArt и нарезано ровно по тактам. Темп нужен, чтобы мир качался в ритм выбранной песни.</summary>
    public static class Playlist
    {
        public const string Radio = "", Other = "off", Own = "own:";
        public static readonly SongDef[] All =
        {
            new SongDef("tr_house", "Funky House", "Of Far Different Nature", 128, "funky-house"), new SongDef("tr_funk", "Funked Up", "Joth", 116, "funked-up"), new SongDef("tr_accordion", "The Accordion Sample", "Spring Spring", 139, "the-accordion-sample"), new SongDef("tr_bossa", "Bossa Nova", "Joth", 129, "bossa-nova"),
            new SongDef("tr_reggae", "Reggae", "Pro Sensory", 79, "reggae"), new SongDef("tr_pirate", "Pirate's Orchestra", "Dizzy Crow", 120, "pirates-orchestra-208"), new SongDef("tr_dnb", "Drum and Bass", "bertsz", 160, "drum-and-bass"), new SongDef("tr_tea", "A Cup of Tea", "TAD", 70, "lofi-compilation"),
            new SongDef("tr_cruiser", "Midnight Cruiser", "Zane Little Music", 101, "midnight-cruiser"), new SongDef("tr_tango", "Tango", "Umplix", 121, "tango"), new SongDef("tr_sewer", "Sewer Nightclub", "section31", 110, "sewer-nightclub"),
        };
        public static SongDef Find(string id) { foreach (var s in All) if (s.Id == id) return s; return null; }
        /// <summary>Доля в секундах: у своих песен темп неизвестен, мир танцует как умеет.</summary>
        public static float Beat(string id) { var s = Find(id); return s != null ? 60f / s.Bpm : id == "dance" ? 0.4f : 0.5f; }
        public static bool Valid(string id) => id == Radio || id == Other || id.StartsWith(Own, System.StringComparison.Ordinal) && id.Length > Own.Length || Find(id) != null;
        /// <summary>Название из чужого файла: без переводов строк, битых символов и километровой длины.</summary>
        public static string Clean(string s)
        {
            var b = new System.Text.StringBuilder(); for (int i = 0; s != null && i < s.Length && b.Length < 44; i++) { char c = s[i]; if (char.IsControl(c)) b.Append(' '); else if (char.IsHighSurrogate(c)) { if (i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) b.Append(c).Append(s[++i]); } else if (!char.IsLowSurrogate(c)) b.Append(c); }
            string r = b.ToString().Trim(); return r.Length >= 44 ? r + "…" : r;
        }
        /// <summary>Не знаем темпа — любой тап считается попаданием.</summary>
        public static bool FreeBeat(string id) => id == Other || id.StartsWith(Own, System.StringComparison.Ordinal);
    }
}
