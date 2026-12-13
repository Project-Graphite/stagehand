using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Stagehand
{
    sealed class LyricWord
    {
        public string Text;
        public double Start;
        public double End;
    }

    sealed class LyricLine
    {
        public double Start;
        public double End;
        public bool IsGap;
        public bool WordTimed;
        public bool Opposite;
        public List<LyricWord> Words = new List<LyricWord>();
        public List<LyricWord> Backing = new List<LyricWord>();
    }

    enum LyricsKind { Words, Lines, Unsynced, None }

    sealed class LyricsResult
    {
        public List<LyricLine> Lines = new List<LyricLine>();
        public LyricsKind Kind = LyricsKind.None;
    }

    static class LyricsParser
    {
        const double InterludeSeconds = 3;

        public static LyricsResult Parse(Dictionary<string, object> lyrics, double duration)
        {
            var type = (string)lyrics["Type"];
            if (type == "Static")
            {
                var texts = Items(lyrics, "Lines").Select(line => Clean((string)line["Text"])).Where(text => text.Length > 0).ToList();
                var step = (duration > 30 ? duration - 10 : texts.Count * 4.0) / texts.Count;
                return new LyricsResult { Kind = texts.Count > 0 ? LyricsKind.Unsynced : LyricsKind.None, Lines = texts.Select((text, i) => Spread(text, 5 + i * step, 5 + (i + 1) * step)).ToList() };
            }

            var lines = new List<LyricLine>();
            var sungUntil = 0.0;
            foreach (var vocal in Items(lyrics, "Content"))
            {
                LyricLine line;
                if (type == "Line") line = Spread(Clean((string)vocal["Text"]), Seconds(vocal, "StartTime"), Seconds(vocal, "EndTime"));
                else
                {
                    var lead = (Dictionary<string, object>)vocal["Lead"];
                    line = new LyricLine { Start = Seconds(lead, "StartTime"), End = Seconds(lead, "EndTime"), WordTimed = true, Words = Words(lead), Backing = Items(vocal, "Background").SelectMany(Words).ToList() };
                }
                if (line.Words.Count == 0) continue;
                line.Opposite = (bool)vocal["OppositeAligned"];
                if (line.Start - sungUntil >= InterludeSeconds) lines.Add(new LyricLine { Start = sungUntil, End = line.Start, IsGap = true });
                lines.Add(line);
                sungUntil = Math.Max(sungUntil, line.End);
            }
            return new LyricsResult { Kind = lines.Count == 0 ? LyricsKind.None : type == "Line" ? LyricsKind.Lines : LyricsKind.Words, Lines = lines };
        }

        static IEnumerable<Dictionary<string, object>> Items(Dictionary<string, object> parent, string key) =>
            parent.TryGetValue(key, out var list) && list is IEnumerable items ? items.Cast<Dictionary<string, object>>() : Enumerable.Empty<Dictionary<string, object>>();

        static double Seconds(Dictionary<string, object> item, string key) => Convert.ToDouble(item[key], CultureInfo.InvariantCulture);

        static string Clean(string text) => text.Replace("​", "").Replace("﻿", "").Trim();

        static List<LyricWord> Words(Dictionary<string, object> group) => Items(group, "Syllables")
            .Select(syllable => new LyricWord { Text = Clean((string)syllable["Text"]) + ((bool)syllable["IsPartOfWord"] ? "" : " "), Start = Seconds(syllable, "StartTime"), End = Seconds(syllable, "EndTime") })
            .Where(word => word.Text.Trim().Length > 0).ToList();

        public static LyricLine Spread(string text, double start, double end)
        {
            var line = new LyricLine { Start = start, End = end };
            var tokens = Tokenize(text);
            var total = (double)tokens.Sum(token => token.Trim().Length);
            var cursor = start;
            foreach (var token in tokens)
            {
                var length = (end - start) * token.Trim().Length / total;
                line.Words.Add(new LyricWord { Text = token, Start = cursor, End = cursor + length });
                cursor += length;
            }
            return line;
        }

        static List<string> Tokenize(string text)
        {
            var tokens = new List<string>();
            var current = new StringBuilder();
            foreach (var ch in text)
            {
                if (IsCjk(ch))
                {
                    if (current.Length > 0) { tokens.Add(current.ToString()); current.Clear(); }
                    tokens.Add(ch.ToString());
                }
                else if (ch == ' ')
                {
                    current.Append(' ');
                    tokens.Add(current.ToString());
                    current.Clear();
                }
                else current.Append(ch);
            }
            if (current.Length > 0) tokens.Add(current.ToString());
            return tokens.Where(t => t.Length > 0).ToList();
        }

        static bool IsCjk(char c) => (c >= 0x3040 && c <= 0x30FF) || (c >= 0x3400 && c <= 0x9FFF) || (c >= 0xAC00 && c <= 0xD7AF) || (c >= 0xFF00 && c <= 0xFFEF);
    }

    static class Log
    {
        public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Stagehand");
        static readonly string FilePath = Path.Combine(DataDir, "log.txt");
        static readonly string PreviousPath = Path.Combine(DataDir, "log.previous.txt");
        static readonly object Gate = new object();

        public static string[] Tail(int bytes)
        {
            lock (Gate)
            {
                if (!File.Exists(FilePath)) return new string[0];
                using (var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    var start = Math.Max(0, stream.Length - bytes);
                    stream.Seek(start, SeekOrigin.Begin);
                    var lines = new StreamReader(stream, Encoding.UTF8).ReadToEnd().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                    return start > 0 ? lines.Skip(1).ToArray() : lines;
                }
            }
        }

        public static void Write(string message)
        {
            lock (Gate)
            {
                Directory.CreateDirectory(DataDir);
                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > 1 << 20)
                {
                    File.Delete(PreviousPath);
                    file.MoveTo(PreviousPath);
                }
                File.AppendAllText(FilePath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + message + Environment.NewLine);
            }
        }
    }
}
