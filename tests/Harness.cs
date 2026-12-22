using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace Stagehand.Tests
{
    static class Check
    {
        public static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Equal<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception(what + ": expected " + expected + " but got " + actual);
        }

        public static void Near(double expected, double actual, double tolerance, string what)
        {
            if (Math.Abs(expected - actual) > tolerance) throw new Exception(what + ": expected " + expected + " +/- " + tolerance + " but got " + actual);
        }

        public static void Colour(Color expected, Color actual, int tolerance, string what)
        {
            if (Math.Abs(expected.R - actual.R) > tolerance || Math.Abs(expected.G - actual.G) > tolerance || Math.Abs(expected.B - actual.B) > tolerance)
                throw new Exception(what + ": expected " + expected + " +/- " + tolerance + " but got " + actual);
        }
    }

    static class Runner
    {
        static readonly List<KeyValuePair<string, Action>> Cases = new List<KeyValuePair<string, Action>>();

        public static void Add(string name, Action body) => Cases.Add(new KeyValuePair<string, Action>(name, body));

        static int Main()
        {
            ColourTests.Register();
            AmbientTests.Register();
            OpenRgbTests.Register();
            LyricsTests.Register();
            AgentTests.Register();
            FrameTests.Register();
            RemoteTests.Register();
            var failed = 0;
            foreach (var test in Cases)
            {
                try
                {
                    test.Value();
                    Console.WriteLine("ok    " + test.Key);
                }
                catch (Exception error)
                {
                    failed++;
                    Console.WriteLine("FAIL  " + test.Key + ": " + error.Message);
                }
            }
            Console.WriteLine((Cases.Count - failed) + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }
    }
}
