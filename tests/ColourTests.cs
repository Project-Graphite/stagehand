using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace Stagehand.Tests
{
    static class ColourTests
    {
        static readonly Color Orange = Color.FromRgb(200, 100, 50);

        static int Peak(Color colour) => System.Math.Max(colour.R, System.Math.Max(colour.G, colour.B));

        static void Add(string name, System.Action body) => Runner.Add("colour: " + name, body);

        public static void Register()
        {
            Add("correct keeps black", () => Check.Equal(Colors.Black, LightLoop.Correct(null, Colors.Black, 40), "black"));
            Add("correct without gains or warmth keeps the colour", () => Check.Colour(Orange, LightLoop.Correct(null, Orange, 0), 1, "orange"));
            Add("correct applies channel gains", () =>
            {
                var corrected = LightLoop.Correct(new DeviceLighting { Red = 50, Green = 100, Blue = 100 }, Colors.White, 0);
                Check.Colour(Color.FromRgb(128, 255, 255), corrected, 1, "half red");
            });
            Add("warm warmth raises red and lowers blue", () =>
            {
                var warm = LightLoop.Correct(null, Color.FromRgb(200, 200, 200), 100);
                Check.True(warm.R >= warm.G && warm.G > warm.B, "warm should go red >= green > blue, got " + warm);
            });
            Add("cool warmth raises blue and lowers red", () =>
            {
                var cool = LightLoop.Correct(null, Color.FromRgb(200, 200, 200), -100);
                Check.True(cool.B > cool.G && cool.G > cool.R, "cool should go blue > green > red, got " + cool);
            });
            Add("correct never brightens past the input peak on a gain above 100", () =>
            {
                var corrected = LightLoop.Correct(new DeviceLighting { Red = 200, Green = 200, Blue = 200 }, Orange, 0);
                Check.True(Peak(corrected) <= Peak(Orange) + 1, "peak grew to " + Peak(corrected));
            });
            Add("white balance keeps black", () => Check.Equal(Colors.Black, new WhiteBalance(new DeviceLighting { Green = 50 }, 0).Apply(Colors.Black), "black"));
            Add("white balance pulls white towards the correction", () =>
            {
                var balanced = new WhiteBalance(new DeviceLighting { Red = 100, Green = 50, Blue = 100 }, 0).Apply(Colors.White);
                Check.Colour(Color.FromRgb(255, 128, 255), balanced, 1, "white");
            });
            Add("white balance keeps the peak of the input", () =>
            {
                var balanced = new WhiteBalance(new DeviceLighting { Red = 60, Green = 100, Blue = 150 }, -20).Apply(Color.FromRgb(120, 120, 120));
                Check.Near(120, Peak(balanced), 1, "peak");
            });
            Add("white balance leaves a neutral correction alone", () => Check.Colour(Orange, new WhiteBalance(new DeviceLighting(), 0).Apply(Orange), 1, "orange"));
            Add("white correction passes colours through without a calibration", () => Check.Equal(Orange, WhiteCorrection.Correct(null, Orange), "orange"));
            Add("white correction uses the stored balance", () =>
            {
                var white = new DeviceWhite { Red = 100, Green = 50, Blue = 100 };
                Check.Colour(Color.FromRgb(255, 128, 255), WhiteCorrection.Correct(white, Colors.White), 1, "white");
            });
            Add("calibration for a fan is fixed", () =>
            {
                var white = WhiteCorrection.Calibration("hub:1", null);
                Check.Equal(5, white.Warmth, "warmth");
                Check.Equal(85, white.Green, "green");
                Check.Equal(90, white.Blue, "blue");
            });
            Add("calibration for DRAM and GPU is cool", () =>
            {
                Check.Equal(-40, WhiteCorrection.Calibration("1", new Dictionary<string, object> { ["Type"] = 1, ["Name"] = "RAM" }).Warmth, "dram");
                Check.Equal(-75, WhiteCorrection.Calibration("2", new Dictionary<string, object> { ["Type"] = 2, ["Name"] = "GPU" }).Warmth, "gpu");
            });
            Add("calibration is skipped for unknown OpenRGB devices", () =>
            {
                Check.True(WhiteCorrection.Calibration("3", new Dictionary<string, object> { ["Type"] = 0, ["Name"] = "Other" }) == null, "expected no calibration");
                Check.True(WhiteCorrection.Calibration("3", null) == null, "expected no calibration without OpenRGB info");
            });
            Add("warmth round-trips through a neutral white", () => Check.Equal(0, WhiteCorrection.Warmth(null, 0), "warmth"));

            Add("follower scale", () =>
            {
                Check.Colour(Color.FromRgb(100, 50, 25), CaseFollower.Scale(Orange, 0.5), 0, "half");
                Check.Equal(Colors.Black, CaseFollower.Scale(Orange, 0), "zero");
                Check.Equal(Orange, CaseFollower.Scale(Orange, 1), "one");
            });
            Add("follower solid", () =>
            {
                var colours = CaseFollower.Solid(Orange, 5);
                Check.Equal(5, colours.Length, "length");
                foreach (var colour in colours) Check.Equal(Orange, colour, "colour");
            });
            Add("follower mix", () =>
            {
                Check.Equal(Colors.Black, CaseFollower.Mix(Colors.Black, Colors.White, 0), "start");
                Check.Equal(Colors.White, CaseFollower.Mix(Colors.Black, Colors.White, 1), "end");
                Check.Colour(Color.FromRgb(128, 128, 128), CaseFollower.Mix(Colors.Black, Colors.White, 0.5), 0, "middle");
            });
            Add("follower blend wraps around the palette", () =>
            {
                var palette = new[] { Colors.Red, Colors.Blue };
                Check.Equal(Colors.Red, CaseFollower.Blend(palette, 0), "start");
                Check.Equal(Colors.Blue, CaseFollower.Blend(palette, 0.5), "second stop");
                Check.Equal(Colors.Red, CaseFollower.Blend(palette, 1), "wrapped");
                Check.Colour(Color.FromRgb(128, 0, 128), CaseFollower.Blend(palette, 0.25), 0, "between");
            });
            Add("follower hue walks the wheel", () =>
            {
                Check.Equal(Colors.Red, CaseFollower.Hue(0), "red");
                Check.Equal(Color.FromRgb(0, 255, 0), CaseFollower.Hue(1.0 / 3), "green");
                Check.Equal(Colors.Blue, CaseFollower.Hue(2.0 / 3), "blue");
                Check.Equal(CaseFollower.Hue(0), CaseFollower.Hue(1), "wrap");
            });

            Add("keyboard brightness curve", () =>
            {
                Check.Equal((byte)255, KeyboardLights.BrightnessCurve(1), "full");
                Check.Equal((byte)58, KeyboardLights.BrightnessCurve(0.5), "half");
                Check.Equal((byte)3, KeyboardLights.BrightnessCurve(0), "floor");
                var last = 0;
                for (var level = 0.05; level <= 1; level += 0.05)
                {
                    var value = KeyboardLights.BrightnessCurve(level);
                    Check.True(value >= last, "curve dropped at " + level);
                    last = value;
                }
            });
            Add("profile brightness steps map to the L-Connect brightness types", () =>
            {
                var expected = new[] { 0, 64, 128, 192, 255 };
                for (var step = 1; step <= 5; step++)
                {
                    var call = LightingPayload.Call(new List<DeviceLighting> { new DeviceLighting { Id = "a" } }, new EffectSetting { Effect = 3, Colors = new List<string> { "#FF0000" }, Brightness = step }, device => true);
                    var body = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(call);
                    var effect = (Dictionary<string, object>)body["LightEffectSet"];
                    Check.Equal(expected[step - 1], (int)effect["BrightnessType"], "brightness " + step);
                }
            });
        }
    }
}
