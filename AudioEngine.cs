using System;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace RezaVoiceMixer
{
    // Console engine, Potato-style: eight input strips (five hardware
    // captures, game/music loopback, soundboard player, second loopback)
    // routed to eight buses (A1-A5 physical outputs, B1 Discord cable,
    // B2 recorder mix, B3 second cable / alt mix). Every strip's
    // A1..B3 buttons really route.
    internal sealed class AudioEngine : IDisposable
    {
        public const int StripCount = 8;
        public const int BusCount = 8;
        public const int B1 = 5;
        public const int B2 = 6;
        public const int B3 = 7;

        private readonly WasapiCapture[] captures = new WasapiCapture[5];
        private readonly WasapiLoopbackCapture[] loopbacks = new WasapiLoopbackCapture[2];
        private readonly WasapiOut[] busOutputs = new WasapiOut[BusCount];
        private readonly Thread[] pumps = new Thread[BusCount];
        private readonly bool[] pumpRunning = new bool[BusCount];

        public StripProcessor[] Strips { get; private set; }
        public MasterProcessor[] Buses { get; private set; }
        public PlayerSlot Player { get; } = new PlayerSlot();

        public event Action<string> Failed;
        public bool Running { get; private set; }

        // hardware: 5 capture devices, any may be null (silent strip).
        // buses: 8 output devices; B1 (index 5) must be the cable,
        // the others may be null (bus still mixes, just no output).
        public void Start(MMDevice[] hardware, MMDevice gameLoopback,
            MMDevice secondLoopback, MMDevice[] buses)
        {
            Stop();

            Strips = new StripProcessor[StripCount];
            for (int i = 0; i < 5; i++)
            {
                if (hardware[i] != null)
                {
                    var capture = new WasapiCapture(hardware[i]);
                    var buffer = MakeBuffer(capture.WaveFormat);
                    capture.DataAvailable += (s, e) => buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
                    capture.RecordingStopped += OnStopped;
                    captures[i] = capture;
                    Strips[i] = new StripProcessor(ToMixFormat(buffer));
                }
                else
                {
                    Strips[i] = new StripProcessor(
                        new SilenceProvider(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)).ToSampleProvider());
                }
            }

            Strips[5] = LoopbackStrip(0, gameLoopback);
            Strips[6] = new StripProcessor(Player);
            Strips[7] = secondLoopback != null
                ? LoopbackStrip(1, secondLoopback)
                : new StripProcessor(new SilenceProvider(
                    WaveFormat.CreateIeeeFloatWaveFormat(48000, 2)).ToSampleProvider());

            Buses = new MasterProcessor[BusCount];
            for (int bus = 0; bus < BusCount; bus++)
            {
                var mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2));
                foreach (var strip in Strips)
                {
                    // B1 pulls the strips directly; every other bus is
                    // fed from the strip taps so routing stays independent.
                    mixer.AddMixerInput(bus == B1
                        ? (ISampleProvider)strip
                        : strip.Taps[bus].ToSampleProvider());
                }
                Buses[bus] = new MasterProcessor(mixer);
            }

            for (int bus = 0; bus < BusCount; bus++)
                if (buses[bus] != null)
                    OpenBusOutput(bus, buses[bus]);
            // B2/B3 may have no physical output; the recorder, meters
            // and alt mix still need those buses pulled.
            if (buses[B2] == null) StartPump(B2);
            if (buses[B3] == null) StartPump(B3);

            foreach (var capture in captures)
                capture?.StartRecording();
            foreach (var loopback in loopbacks)
                loopback?.StartRecording();
            Running = true;
        }

        private StripProcessor LoopbackStrip(int slot, MMDevice device)
        {
            var capture = new WasapiLoopbackCapture(device);
            var buffer = MakeBuffer(capture.WaveFormat);
            capture.DataAvailable += (s, e) => buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
            capture.RecordingStopped += OnStopped;
            loopbacks[slot] = capture;
            return new StripProcessor(ToMixFormat(buffer));
        }

        // Change one bus output device while running (null = no output).
        public void SetBusDevice(int bus, MMDevice device)
        {
            if (!Running) return;
            CloseBusOutput(bus);
            if (bus == B2 || bus == B3)
            {
                StopPump(bus);
                if (device == null) StartPump(bus);
            }
            if (device != null)
            {
                foreach (var strip in Strips)
                    strip.Taps[bus].ClearBuffer();
                OpenBusOutput(bus, device);
            }
        }

        private void OpenBusOutput(int bus, MMDevice device)
        {
            var output = new WasapiOut(device, AudioClientShareMode.Shared, false, 80);
            output.PlaybackStopped += OnStopped;
            output.Init(Buses[bus]);
            output.Play();
            busOutputs[bus] = output;
        }

        private void CloseBusOutput(int bus)
        {
            if (busOutputs[bus] != null)
            {
                busOutputs[bus].PlaybackStopped -= OnStopped;
                try { busOutputs[bus].Stop(); } catch { }
                busOutputs[bus].Dispose();
                busOutputs[bus] = null;
            }
        }

        private void StartPump(int bus)
        {
            pumpRunning[bus] = true;
            pumps[bus] = new Thread(() =>
            {
                var buffer = new float[4800];
                while (pumpRunning[bus])
                {
                    try { Buses[bus].Read(buffer, 0, buffer.Length); }
                    catch { break; }
                    Thread.Sleep(90);
                }
            })
            { IsBackground = true, Name = "Bus pump " + bus };
            pumps[bus].Start();
        }

        private void StopPump(int bus)
        {
            pumpRunning[bus] = false;
            pumps[bus]?.Join(300);
            pumps[bus] = null;
        }

        public void Stop()
        {
            Running = false;
            for (int bus = 0; bus < BusCount; bus++)
                StopPump(bus);
            if (Buses != null)
                foreach (var bus in Buses)
                    bus.StopRecording();
            Player.Stop();

            for (int i = 0; i < captures.Length; i++)
            {
                if (captures[i] != null)
                {
                    captures[i].RecordingStopped -= OnStopped;
                    try { captures[i].StopRecording(); } catch { }
                    captures[i].Dispose();
                    captures[i] = null;
                }
            }
            for (int i = 0; i < loopbacks.Length; i++)
            {
                if (loopbacks[i] != null)
                {
                    loopbacks[i].RecordingStopped -= OnStopped;
                    try { loopbacks[i].StopRecording(); } catch { }
                    loopbacks[i].Dispose();
                    loopbacks[i] = null;
                }
            }
            for (int bus = 0; bus < BusCount; bus++)
                CloseBusOutput(bus);
        }

        private static BufferedWaveProvider MakeBuffer(WaveFormat format)
        {
            return new BufferedWaveProvider(format)
            {
                BufferDuration = TimeSpan.FromMilliseconds(300),
                DiscardOnBufferOverflow = true,
                ReadFully = true
            };
        }

        private static ISampleProvider ToMixFormat(BufferedWaveProvider buffer)
        {
            ISampleProvider provider = buffer.ToSampleProvider();
            if (provider.WaveFormat.Channels == 1)
                provider = new MonoToStereoSampleProvider(provider);
            if (provider.WaveFormat.SampleRate != 48000)
                provider = new WdlResamplingSampleProvider(provider, 48000);
            return provider;
        }

        private void OnStopped(object sender, StoppedEventArgs e)
        {
            if (Running && e.Exception != null)
                Failed?.Invoke(e.Exception.Message);
        }

        public void Dispose() => Stop();
    }
}
