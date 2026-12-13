using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace Stagehand.Tests
{
    static class LyricsTests
    {
        static void Add(string name, Action body) => Runner.Add("lyrics: " + name, body);

        static LyricsResult Parse(string json, double duration = 200) =>
            LyricsParser.Parse(new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json.Replace('\'', '"')), duration);

        const string Syllables = @"{'Type':'Syllable','StartTime':8.006,'Content':[
            {'Type':'Vocal','OppositeAligned':false,'Lead':{'Syllables':[
                {'Text':'Lost','IsPartOfWord':false,'StartTime':8.006,'EndTime':8.537},
                {'Text':'af','IsPartOfWord':true,'StartTime':8.537,'EndTime':9.0},
                {'Text':'ter','IsPartOfWord':false,'StartTime':9.0,'EndTime':9.5}],'StartTime':8.006,'EndTime':9.5},
             'Background':[{'Syllables':[{'Text':'(ooh)','IsPartOfWord':false,'StartTime':9.1,'EndTime':9.9}],'StartTime':9.1,'EndTime':9.9}]},
            {'Type':'Vocal','OppositeAligned':true,'Lead':{'Syllables':[
                {'Text':'noon','IsPartOfWord':false,'StartTime':15,'EndTime':16}],'StartTime':15,'EndTime':16}}]}";

        public static void Register()
        {
            Add("syllable lyrics keep every syllable's own timing", () =>
            {
                var result = Parse(Syllables);
                Check.Equal(LyricsKind.Words, result.Kind, "kind");
                var first = result.Lines.First(line => !line.IsGap);
                Check.True(first.WordTimed, "the line is word-timed");
                Check.Equal("Lost |af|ter ",string.Join("|", first.Words.Select(word => word.Text)), "syllables of one word join without a space");
                Check.Near(8.537, first.Words[1].Start, 0.0001, "second syllable start");
                Check.Near(9.5, first.Words[2].End, 0.0001, "last syllable end");
                Check.Equal("(ooh) ", first.Backing.Single().Text, "background vocal");
                Check.Near(9.9, first.Backing.Single().End, 0.0001, "background vocal end");
            });

            Add("the other singer's lines are marked opposite", () =>
            {
                var sung = Parse(Syllables).Lines.Where(line => !line.IsGap).ToList();
                Check.True(!sung[0].Opposite && sung[1].Opposite, "only the second line is opposite");
            });

            Add("silences of three seconds or more become interludes", () =>
            {
                var lines = Parse(Syllables).Lines;
                Check.Equal(4, lines.Count, "intro gap, line, gap, line");
                Check.True(lines[0].IsGap && lines[2].IsGap, "gaps sit before each line");
                Check.Near(0, lines[0].Start, 0.0001, "intro starts at zero");
                Check.Near(8.006, lines[0].End, 0.0001, "intro ends at the first word");
                Check.Near(9.5, lines[2].Start, 0.0001, "the gap starts when the lead stops");
                Check.Near(15, lines[2].End, 0.0001, "the gap ends at the next line");
            });

            Add("line lyrics sweep across the line's own duration", () =>
            {
                var result = Parse("{'Type':'Line','Content':[{'Type':'Vocal','OppositeAligned':false,'Text':'ab ​cdef','StartTime':1,'EndTime':4},{'Type':'Vocal','OppositeAligned':false,'Text':'next','StartTime':4,'EndTime':5}]}");
                Check.Equal(LyricsKind.Lines, result.Kind, "kind");
                Check.Equal(2, result.Lines.Count, "no gap between touching lines");
                var line = result.Lines[0];
                Check.True(!line.WordTimed, "the line is not word-timed");
                Check.Equal("ab |cdef", string.Join("|", line.Words.Select(word => word.Text)), "zero-width spaces are dropped");
                Check.Near(1, line.Words[0].Start, 0.0001, "sweep starts with the line");
                Check.Near(2, line.Words[0].End, 0.0001, "two of six letters take a third of the line");
                Check.Near(4, line.Words[1].End, 0.0001, "sweep ends with the line");
            });

            Add("static lyrics are unsynced and paced across the song", () =>
            {
                var result = Parse("{'Type':'Static','Lines':[{'Text':'one'},{'Text':'two'}]}", 110);
                Check.Equal(LyricsKind.Unsynced, result.Kind, "kind");
                Check.Near(5, result.Lines[0].Start, 0.0001, "first line start");
                Check.Near(55, result.Lines[1].Start, 0.0001, "second line start");
            });

            Add("a word's spring overshoots its goal, then rests exactly on it", () =>
            {
                var spring = new Spring(WordMotion.Rest, 0.88, 0.64) { Goal = 1 };
                var highest = 0.0;
                for (var frame = 0; frame < 600 && !spring.Resting; frame++)
                {
                    spring.Step(1.0 / 60);
                    highest = Math.Max(highest, spring.Value);
                }
                Check.True(highest > 1.001 && highest < 1.02, "overshoot of " + highest);
                Check.True(spring.Resting, "the spring comes to rest");
                spring.Snap();
                Check.Equal(1.0, spring.Value, "resting value");
            });

            Add("a sung word swells past full size and a held letter swells further", () =>
            {
                Check.Near(WordMotion.Rest, WordMotion.Word.ScaleAt(0), 0.0001, "unsung size");
                Check.Near(1.04, WordMotion.Word.ScaleAt(0.7), 0.0001, "word peak");
                Check.Near(1.175, WordMotion.Letter.ScaleAt(0.7), 0.0001, "letter peak");
                Check.Near(1, WordMotion.Word.ScaleAt(1), 0.0001, "sung size");
                Check.Near(-1.0 / 60, WordMotion.Word.RiseAt(0.9), 0.0001, "highest point");
                Check.Near(0, WordMotion.Word.RiseAt(1), 0.0001, "sung height");
                Check.Near(1, WordMotion.GlowAt(0.3), 0.0001, "glow while sung");
                Check.Near(0, WordMotion.GlowAt(1), 0.0001, "glow once sung");
            });

            Add("lyrics with nothing to sing count as none", () =>
            {
                Check.Equal(LyricsKind.None, Parse("{'Type':'Line','Content':[]}").Kind, "empty line lyrics");
                Check.Equal(LyricsKind.None, Parse("{'Type':'Static','Lines':[]}").Kind, "empty static lyrics");
            });
        }
    }
}
