using System;
using NAudio.Wave;

namespace RezaVoiceMixer
{
    // Small hand-written DSP blocks. Everything runs at 48 kHz stereo float.
    internal sealed class Biquad
    {
        private double b0, b1, b2, a1, a2;
        private double x1, x2, y1, y2;

        public void SetLowShelf(double sampleRate, double freq, double gainDb)
        {
            double a = Math.Pow(10, gainDb / 40.0);
            double w = 2 * Math.PI * freq / sampleRate;
            double cos = Math.Cos(w), sin = Math.Sin(w);
            double alpha = sin / 2 * Math.Sqrt(2);
            double sq = 2 * Math.Sqrt(a) * alpha;
            double norm = (a + 1) + (a - 1) * cos + sq;
            b0 = a * ((a + 1) - (a - 1) * cos + sq) / norm;
            b1 = 2 * a * ((a - 1) - (a + 1) * cos) / norm;
            b2 = a * ((a + 1) - (a - 1) * cos - sq) / norm;
            a1 = -2 * ((a - 1) + (a + 1) * cos) / norm;
            a2 = ((a + 1) + (a - 1) * cos - sq) / norm;
        }

        public void SetHighShelf(double sampleRate, double freq, double gainDb)
        {
            double a = Math.Pow(10, gainDb / 40.0);
            double w = 2 * Math.PI * freq / sampleRate;
            double cos = Math.Cos(w), sin = Math.Sin(w);
            double alpha = sin / 2 * Math.Sqrt(2);
            double sq = 2 * Math.Sqrt(a) * alpha;
            double norm = (a + 1) - (a - 1) * cos + sq;
            b0 = a * ((a + 1) + (a - 1) * cos + sq) / norm;
            b1 = -2 * a * ((a - 1) + (a + 1) * cos) / norm;
            b2 = a * ((a + 1) + (a - 1) * cos - sq) / norm;
            a1 = 2 * ((a - 1) - (a + 1) * cos) / norm;
            a2 = ((a + 1) - (a - 1) * cos - sq) / norm;
        }

        public void SetPeaking(double sampleRate, double freq, double q, double gainDb)
        {
            double a = Math.Pow(10, gainDb / 40.0);
            double w = 2 * Math.PI * freq / sampleRate;
            double cos = Math.Cos(w), sin = Math.Sin(w);
            double alpha = sin / (2 * q);
            double norm = 1 + alpha / a;
            b0 = (1 + alpha * a) / norm;
            b1 = -2 * cos / norm;
            b2 = (1 - alpha * a) / norm;
            a1 = -2 * cos / norm;
            a2 = (1 - alpha / a) / norm;
        }

        public float Process(float x)
        {
            double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x;
            y2 = y1; y1 = y;
            return (float)y;
        }
    }

    internal sealed class ThreeBandEq
    {
        private readonly Biquad[] low = { new Biquad(), new Biquad() };
        private readonly Biquad[] mid = { new Biquad(), new Biquad() };
        private readonly Biquad[] high = { new Biquad(), new Biquad() };
        private float bassDb, midDb, trebleDb;
        private bool dirty = true;

        public void Set(float bass, float midGain, float treble)
        {
            bassDb = bass; midDb = midGain; trebleDb = treble;
            dirty = true;
        }

        public void Process(float[] buffer, int offset, int count)
        {
            if (dirty)
            {
                for (int ch = 0; ch < 2; ch++)
                {
                    low[ch].SetLowShelf(48000, 200, bassDb);
                    mid[ch].SetPeaking(48000, 1000, 0.9, midDb);
                    high[ch].SetHighShelf(48000, 4000, trebleDb);
                }
                dirty = false;
            }
            if (bassDb == 0 && midDb == 0 && trebleDb == 0) return;
            for (int i = offset; i < offset + count; i++)
            {
                int ch = i % 2;
                buffer[i] = high[ch].Process(mid[ch].Process(low[ch].Process(buffer[i])));
            }
        }
    }

    // One mixer strip: EQ, gate + compressor (hardware strips), pan,
    // mono, gain, mute/solo, meter, and routing to the five buses.
    // Bus order: 0=A1, 1=A2, 2=A3, 3=B1, 4=B2. This provider's own
    // output is the B1 feed; the other buses are fed through taps.
    internal sealed class StripProcessor : ISampleProvider
    {
        public const int BusCount = 8;
        public const int B1 = 5;

        private readonly ISampleProvider source;
        private readonly ThreeBandEq eq = new ThreeBandEq();
        private float envelope;
        private float gateGain = 1f;
        private float compGain = 1f;

        public WaveFormat WaveFormat => source.WaveFormat;
        public float Volume = 1f;
        public bool Muted;
        public bool SoloMuted;
        public bool Mono;
        public float Pan; // -1 left .. +1 right
        public float GateThresholdDb = -60f; // -60 = gate effectively off
        public float CompAmount; // 0 = off .. 1 = strong
        public readonly bool[] Route = new bool[BusCount];
        public float Peak { get; private set; }
        public BufferedWaveProvider[] Taps { get; }

        public StripProcessor(ISampleProvider source)
        {
            this.source = source;
            Taps = new BufferedWaveProvider[BusCount];
            for (int i = 0; i < BusCount; i++)
            {
                Taps[i] = new BufferedWaveProvider(
                    WaveFormat.CreateIeeeFloatWaveFormat(48000, 2))
                {
                    BufferDuration = TimeSpan.FromMilliseconds(300),
                    DiscardOnBufferOverflow = true,
                    ReadFully = true
                };
            }
            Route[B1] = true;
        }

        public void SetEq(float bass, float mid, float treble) => eq.Set(bass, mid, treble);

        public int Read(float[] buffer, int offset, int count)
        {
            int read = source.Read(buffer, offset, count);
            if (read <= 0) { Peak = 0; return read; }

            eq.Process(buffer, offset, read);

            float peak = 0f;
            for (int i = offset; i < offset + read; i += 2)
            {
                float left = buffer[i];
                float right = i + 1 < offset + read ? buffer[i + 1] : left;
                float level = Math.Max(Math.Abs(left), Math.Abs(right));

                // envelope follower, fast attack, slower release
                envelope = level > envelope
                    ? envelope + (level - envelope) * 0.05f
                    : envelope + (level - envelope) * 0.0005f;

                float gain = Volume;
                if (GateThresholdDb > -59f)
                {
                    float threshold = (float)Math.Pow(10, GateThresholdDb / 20.0);
                    float target = envelope > threshold ? 1f : 0f;
                    gateGain += (target - gateGain) * (target > gateGain ? 0.02f : 0.001f);
                    gain *= gateGain;
                }
                if (CompAmount > 0.01f)
                {
                    const float threshold = 0.13f; // about -18 dB
                    float ratio = 1f + CompAmount * 3f;
                    float target = envelope > threshold
                        ? (threshold + (envelope - threshold) / ratio) / envelope
                        : 1f;
                    compGain += (target - compGain) * 0.01f;
                    gain *= compGain * (1f + CompAmount * 0.4f); // make-up gain
                }
                if (Muted || SoloMuted) gain = 0f;

                if (Mono)
                {
                    float mono = (left + right) * 0.5f;
                    left = mono;
                    right = mono;
                }
                float leftGain = gain * (Pan <= 0 ? 1f : 1f - Pan);
                float rightGain = gain * (Pan >= 0 ? 1f : 1f + Pan);
                buffer[i] = left * leftGain;
                if (i + 1 < offset + read) buffer[i + 1] = right * rightGain;
                float outLevel = Math.Max(Math.Abs(buffer[i]),
                    i + 1 < offset + read ? Math.Abs(buffer[i + 1]) : 0f);
                if (outLevel > peak) peak = outLevel;
            }
            Peak = peak;

            // Bus taps get the processed strip before the B1 routing
            // decision silences this provider's own output.
            byte[] bytes = null;
            for (int bus = 0; bus < BusCount; bus++)
            {
                if (bus == B1 || !Route[bus]) continue;
                if (bytes == null)
                {
                    bytes = new byte[read * 4];
                    Buffer.BlockCopy(buffer, offset * 4, bytes, 0, read * 4);
                }
                Taps[bus].AddSamples(bytes, 0, bytes.Length);
            }
            if (!Route[B1])
                Array.Clear(buffer, offset, read);
            return read;
        }
    }

    // Bus chain (A1 headset and B1 Discord): EQ, gain, mute, limiter,
    // meter, and optional WAV recording of the bus.
    internal sealed class MasterProcessor : ISampleProvider
    {
        private readonly ISampleProvider source;
        private readonly ThreeBandEq eq = new ThreeBandEq();
        private float limiterGain = 1f;
        private WaveFileWriter recorder;
        private readonly object recorderLock = new object();

        public WaveFormat WaveFormat => source.WaveFormat;
        public float Volume = 1f;
        public bool Muted;
        public float Peak { get; private set; }
        public bool Recording { get { lock (recorderLock) return recorder != null; } }

        public MasterProcessor(ISampleProvider source)
        {
            this.source = source;
        }

        public void SetEq(float bass, float mid, float treble) => eq.Set(bass, mid, treble);

        public void StartRecording(string path)
        {
            lock (recorderLock)
            {
                StopRecordingLocked();
                recorder = new WaveFileWriter(path, new WaveFormat(48000, 16, 2));
            }
        }

        public void StopRecording()
        {
            lock (recorderLock) StopRecordingLocked();
        }

        private void StopRecordingLocked()
        {
            if (recorder != null)
            {
                recorder.Dispose();
                recorder = null;
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int read = source.Read(buffer, offset, count);
            if (read <= 0) { Peak = 0; return read; }

            eq.Process(buffer, offset, read);

            float peak = 0f;
            for (int i = offset; i < offset + read; i++)
            {
                float sample = Muted ? 0f : buffer[i] * Volume;

                // limiter: pull the gain down when the mix gets hot,
                // let it creep back up, hard ceiling as a last resort
                float level = Math.Abs(sample);
                if (level * limiterGain > 0.95f)
                    limiterGain = 0.95f / level;
                else
                    limiterGain += (1f - limiterGain) * 0.0002f;
                sample *= limiterGain;
                if (sample > 0.99f) sample = 0.99f;
                if (sample < -0.99f) sample = -0.99f;

                buffer[i] = sample;
                if (level > peak) peak = Math.Abs(sample);
            }
            Peak = peak;

            lock (recorderLock)
            {
                if (recorder != null)
                {
                    var pcm = new byte[read * 2];
                    for (int i = 0; i < read; i++)
                    {
                        short v = (short)(buffer[offset + i] * 32767f);
                        pcm[i * 2] = (byte)(v & 0xFF);
                        pcm[i * 2 + 1] = (byte)(v >> 8);
                    }
                    recorder.Write(pcm, 0, pcm.Length);
                }
            }
            return read;
        }
    }

    // Soundboard slot: plays a chosen file into the mix, silence otherwise.
    internal sealed class PlayerSlot : ISampleProvider
    {
        private ISampleProvider current;
        private AudioFileReader reader;

        public WaveFormat WaveFormat => WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
        public bool Loop;
        public bool Playing => current != null;
        public event Action Finished;

        public void Play(string path)
        {
            Stop();
            reader = new AudioFileReader(path);
            ISampleProvider provider = reader;
            if (provider.WaveFormat.Channels == 1)
                provider = new NAudio.Wave.SampleProviders.MonoToStereoSampleProvider(provider);
            if (provider.WaveFormat.SampleRate != 48000)
                provider = new NAudio.Wave.SampleProviders.WdlResamplingSampleProvider(provider, 48000);
            current = provider;
        }

        public void Stop()
        {
            current = null;
            if (reader != null)
            {
                reader.Dispose();
                reader = null;
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            if (current == null)
            {
                Array.Clear(buffer, offset, count);
                return count;
            }
            int read = current.Read(buffer, offset, count);
            if (read < count)
            {
                if (Loop && reader != null)
                {
                    reader.Position = 0;
                    int more = current.Read(buffer, offset + read, count - read);
                    read += more;
                }
                if (read < count)
                {
                    Array.Clear(buffer, offset + read, count - read);
                    Stop();
                    Finished?.Invoke();
                }
            }
            return count;
        }
    }
}
