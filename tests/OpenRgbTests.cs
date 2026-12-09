using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Stagehand.Tests
{
    static class OpenRgbTests
    {
        const uint UpdateLeds = 1050;

        static void Add(string name, Action body) => Runner.Add("openrgb: " + name, body);

        static byte[] DeviceData(int type, params int[] zones)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream);
            void Text(string value)
            {
                writer.Write((ushort)(value.Length + 1));
                writer.Write(Encoding.ASCII.GetBytes(value + "\0"));
            }
            writer.Write(0);
            writer.Write(type);
            foreach (var field in new[] { "name", "description", "version", "serial", "location" }) Text(field);
            writer.Write((ushort)2);
            writer.Write(0);
            foreach (var mode in new[] { "Direct", "Static" })
            {
                Text(mode);
                writer.Write(new byte[36]);
                writer.Write((ushort)2);
                writer.Write(new byte[8]);
            }
            writer.Write((ushort)zones.Length);
            foreach (var leds in zones)
            {
                Text("zone");
                writer.Write(new byte[12]);
                writer.Write(leds);
                writer.Write((ushort)0);
            }
            writer.Write((ushort)0);
            writer.Write(0);
            return stream.ToArray();
        }

        public static void Register()
        {
            Add("header carries the magic, device, packet id and size", () =>
            {
                var header = OpenRgbClient.Header(3, UpdateLeds, 10);
                Check.Equal(26, header.Length, "length");
                Check.Equal("ORGB", Encoding.ASCII.GetString(header, 0, 4), "magic");
                Check.Equal(3u, BitConverter.ToUInt32(header, 4), "device");
                Check.Equal(UpdateLeds, BitConverter.ToUInt32(header, 8), "packet id");
                Check.Equal(10u, BitConverter.ToUInt32(header, 12), "size");
            });
            Add("parse reads the zones of a device", () =>
            {
                var device = OpenRgbClient.Parse(2, DeviceData(0, 8, 24, 1));
                Check.Equal(2u, device.Index, "index");
                Check.Equal(0, device.Type, "type");
                Check.Equal(3, device.Zones.Count, "zones");
                Check.Equal(8, device.Zones[0], "first zone");
                Check.Equal(24, device.Zones[1], "second zone");
                Check.Equal(1, device.Zones[2], "third zone");
            });
            Add("parse marks DRAM and GPU as slow", () =>
            {
                Check.True(OpenRgbClient.Parse(0, DeviceData(1, 5)).Slow, "DRAM");
                Check.True(OpenRgbClient.Parse(0, DeviceData(2, 5)).Slow, "GPU");
                Check.True(!OpenRgbClient.Parse(0, DeviceData(0, 5)).Slow, "motherboard");
                Check.True(!OpenRgbClient.Parse(0, DeviceData(3, 5)).Slow, "cooler");
            });
            Add("parse builds the update packet for every LED", () =>
            {
                var device = OpenRgbClient.Parse(4, DeviceData(4, 8, 24, 1));
                var packet = device.Packet;
                Check.Equal(16 + 6 + 33 * 4, packet.Length, "packet length");
                Check.Equal("ORGB", Encoding.ASCII.GetString(packet, 0, 4), "magic");
                Check.Equal(4u, BitConverter.ToUInt32(packet, 4), "device");
                Check.Equal(UpdateLeds, BitConverter.ToUInt32(packet, 8), "packet id");
                Check.Equal((uint)(6 + 33 * 4), BitConverter.ToUInt32(packet, 12), "header size");
                Check.Equal((uint)(6 + 33 * 4), BitConverter.ToUInt32(packet, 16), "data size");
                Check.Equal((ushort)33, BitConverter.ToUInt16(packet, 20), "LED count");
                for (var index = 22; index < packet.Length; index++) Check.Equal((byte)0, packet[index], "colour byte " + index);
            });
            Add("parse of a device with no LEDs has no zones to light", () => Check.Equal(0, OpenRgbClient.Parse(0, DeviceData(0, 0)).Zones[0], "zone size"));
            Add("an unchanged packet is only resent after a second", () =>
            {
                var device = OpenRgbClient.Parse(0, DeviceData(0, 2));
                Check.True(device.Due(0), "first frame");
                Check.True(!device.Due(0.5), "unchanged inside a second");
                device.Packet[22] = 9;
                Check.True(device.Due(0.6), "changed");
                Check.True(!device.Due(1.0), "unchanged again");
                Check.True(device.Due(1.7), "unchanged for over a second");
            });
        }
    }
}
