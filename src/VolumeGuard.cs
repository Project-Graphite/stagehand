using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Stagehand
{
    sealed class VolumeGuard
    {
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            void RegisterControlChangeNotify(IntPtr client);
            void UnregisterControlChangeNotify(IntPtr client);
            void GetChannelCount(out int count);
            void SetMasterVolumeLevel(float decibels, ref Guid context);
            void SetMasterVolumeLevelScalar(float level, ref Guid context);
            void GetMasterVolumeLevel(out float decibels);
            void GetMasterVolumeLevelScalar(out float level);
        }

        readonly Settings settings;
        string lastError;

        public VolumeGuard(Settings settings)
        {
            this.settings = settings;
            new Thread(Run) { IsBackground = true, Name = "volume guard" }.Start();
        }

        void Run()
        {
            while (true)
            {
                try
                {
                    AppVolume.Silence(settings.SilencedApps, settings.SilencedOutputs);
                    var level = settings.MicHoldPercent / 100f;
                    var microphones = CoreAudio.Activate<IAudioEndpointVolume>(CoreAudio.Microphones, settings.MicHoldDevices);
                    var context = Guid.Empty;
                    var step = microphones.Count == 0 ? 3000 : 100;
                    for (var elapsed = 0; elapsed < 3000; elapsed += step)
                    {
                        foreach (var microphone in microphones)
                        {
                            microphone.GetMasterVolumeLevelScalar(out var current);
                            if (Math.Abs(current - level) >= 0.005f) microphone.SetMasterVolumeLevelScalar(level, ref context);
                        }
                        Thread.Sleep(step);
                    }
                    lastError = null;
                }
                catch (Exception error)
                {
                    if (error.Message != lastError) Log.Write("volume guard: " + error.Message);
                    lastError = error.Message;
                    Thread.Sleep(3000);
                }
            }
        }
    }
}
