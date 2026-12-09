using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Stagehand
{
    sealed class AudioSpectrum
    {
        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioClient
        {
            void Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
            void GetBufferSize(out uint frames);
            void GetStreamLatency(out long latency);
            void GetCurrentPadding(out uint frames);
            void IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
            void GetMixFormat(out IntPtr format);
            void GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
            void Start();
            void Stop();
            void Reset();
            void SetEventHandle(IntPtr handle);
            void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
        }

        [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioCaptureClient
        {
            void GetBuffer(out IntPtr data, out int frames, out int flags, out long devicePosition, out long counterPosition);
            void ReleaseBuffer(int frames);
            void GetNextPacketSize(out int frames);
        }

        const int Size = 2048;
        const int Loopback = 0x20000, Silent = 2;
        static readonly double[] Window = Enumerable.Range(0, Size).Select(i => 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (Size - 1))).ToArray();
        static readonly double[] Cosines = Enumerable.Range(0, Size / 2).Select(k => Math.Cos(-2 * Math.PI * k / Size)).ToArray();
        static readonly double[] Sines = Enumerable.Range(0, Size / 2).Select(k => Math.Sin(-2 * Math.PI * k / Size)).ToArray();
        static readonly int[] Reversed = BitReversal();
        readonly float[] ring = new float[Size];
        readonly double[] real = new double[Size], imaginary = new double[Size];
        const double Range = 40;
        readonly double[] levels, decibels;
        double ceiling = -50, loudest;
        static readonly object Gate = new object();
        static readonly List<AudioSpectrum> Listeners = new List<AudioSpectrum>();
        static float[] packet = new float[0];
        static int channels, sampleRate;
        static string deviceId;
        static IAudioClient client;
        static IAudioCaptureClient capture;
        static DateTime retryAt = DateTime.MinValue, heardAt = DateTime.MinValue, checkedAt = DateTime.MinValue;
        int write;

        public AudioSpectrum(int bands)
        {
            levels = new double[bands];
            decibels = new double[bands];
            lock (Gate) Listeners.Add(this);
        }

        public double[] Decibels => decibels;

        public void Update()
        {
            Read();
            Analyse();
        }

        public double[] Levels(double dt)
        {
            Update();
            Smooth(dt);
            return levels;
        }

        public void Stop()
        {
            lock (Gate)
            {
                Listeners.Remove(this);
                if (Listeners.Count > 0) return;
                try
                {
                    client?.Stop();
                }
                catch (COMException error)
                {
                    Log.Write("visualizer stop: " + error.Message);
                }
                client = null;
                capture = null;
            }
        }

        static void Open()
        {
            deviceId = CoreAudio.SpeakersId();
            client = CoreAudio.ActivateOnSpeakers<IAudioClient>();
            client.GetMixFormat(out var format);
            try
            {
                channels = Marshal.ReadInt16(format, 2);
                sampleRate = Marshal.ReadInt32(format, 4);
                client.Initialize(0, Loopback, 2000000, 0, format, IntPtr.Zero);
            }
            finally
            {
                Marshal.FreeCoTaskMem(format);
            }
            var iid = typeof(IAudioCaptureClient).GUID;
            client.GetService(ref iid, out var service);
            capture = (IAudioCaptureClient)service;
            client.Start();
        }

        void Read()
        {
            lock (Gate)
            {
                Drain();
                if ((DateTime.UtcNow - heardAt).TotalSeconds > 0.2) Array.Clear(ring, 0, Size);
            }
        }

        void Push(float sample)
        {
            ring[write] = sample;
            write = (write + 1) % Size;
        }

        static void Drain()
        {
            if (DateTime.UtcNow < retryAt) return;
            try
            {
                if (client != null && (DateTime.UtcNow - checkedAt).TotalSeconds >= 1)
                {
                    checkedAt = DateTime.UtcNow;
                    if (CoreAudio.SpeakersId() != deviceId)
                    {
                        client.Stop();
                        client = null;
                        capture = null;
                    }
                }
                if (client == null) Open();
                capture.GetNextPacketSize(out var frames);
                while (frames > 0)
                {
                    capture.GetBuffer(out var data, out var count, out var flags, out _, out _);
                    var samples = count * channels;
                    if (packet.Length < samples) packet = new float[samples];
                    if ((flags & Silent) != 0) Array.Clear(packet, 0, samples);
                    else Marshal.Copy(data, packet, 0, samples);
                    capture.ReleaseBuffer(count);
                    for (var i = 0; i < count; i++)
                    {
                        float mono = 0;
                        for (var c = 0; c < channels; c++) mono += packet[i * channels + c];
                        foreach (var listener in Listeners) listener.Push(mono / channels);
                    }
                    heardAt = DateTime.UtcNow;
                    capture.GetNextPacketSize(out frames);
                }
            }
            catch (COMException error)
            {
                Log.Write("visualizer: " + error.Message);
                client = null;
                capture = null;
                retryAt = DateTime.UtcNow.AddSeconds(3);
            }
        }

        void Analyse()
        {
            if (sampleRate == 0) return;
            for (var i = 0; i < Size; i++)
            {
                real[Reversed[i]] = ring[(write + i) % Size] * Window[i];
                imaginary[i] = 0;
            }
            Transform();
            var binWidth = (double)sampleRate / Size;
            var low = (int)(50 / binWidth);
            loudest = double.MinValue;
            for (var band = 0; band < levels.Length; band++)
            {
                var high = Math.Min(Size / 2, Math.Max(low + 1, (int)(50 * Math.Pow(12000 / 50.0, (band + 1.0) / levels.Length) / binWidth)));
                double peak = 0;
                for (var bin = low; bin < high; bin++) peak = Math.Max(peak, real[bin] * real[bin] + imaginary[bin] * imaginary[bin]);
                decibels[band] = 20 * Math.Log10(Math.Sqrt(peak) / (Size / 4.0) + 1e-9) + 4 * Math.Log((low + high) / 2.0 * binWidth / 1000, 2);
                loudest = Math.Max(loudest, decibels[band]);
                low = high;
            }
        }

        void Smooth(double dt)
        {
            ceiling = Math.Max(loudest, Math.Max(-50, ceiling - dt * 4));
            for (var band = 0; band < levels.Length; band++)
            {
                var target = Math.Max(0, Math.Min(1, (decibels[band] - ceiling + Range) / Range));
                levels[band] += (target - levels[band]) * (1 - Math.Exp(-dt * (target > levels[band] ? 30 : 7)));
            }
        }

        static int[] BitReversal()
        {
            var reversed = new int[Size];
            for (int i = 1, j = 0; i < Size; i++)
            {
                var bit = Size >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                reversed[i] = j;
            }
            return reversed;
        }

        void Transform()
        {
            for (var length = 2; length <= Size; length <<= 1)
            {
                var stride = Size / length;
                for (var start = 0; start < Size; start += length)
                    for (var k = 0; k < length / 2; k++)
                    {
                        double wr = Cosines[k * stride], wi = Sines[k * stride];
                        int a = start + k, b = a + length / 2;
                        double xr = real[b] * wr - imaginary[b] * wi, xi = real[b] * wi + imaginary[b] * wr;
                        real[b] = real[a] - xr;
                        imaginary[b] = imaginary[a] - xi;
                        real[a] += xr;
                        imaginary[a] += xi;
                    }
            }
        }
    }
}
