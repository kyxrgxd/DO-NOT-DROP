using System;
using System.Threading;
using UnityEngine;

namespace Depot
{
    // One 20 ms, signed 16-bit mono frame. At LAN speeds uncompressed PCM
    // costs 48 KB/s while speaking and needs no codec, disk or base64 strings.
    internal sealed class VoicePcm
    {
        public const int Rate = 24000, Frames = Rate / 50, Bytes = Frames * 2;
        public const float Range = 16;
        public readonly byte[] data = new byte[Bytes];
        float previous, filtered;
        int tail;

        public void Reset()
        {
            previous = filtered = 0;
            tail = 0;
            Array.Clear(data, 0, data.Length);
        }

        public float Encode(float[] input, int channels)
        {
            int crossings = 0;
            for (int i = 0; i < Frames; i++)
            {
                float x = 0;
                for (int c = 0; c < channels; c++) x += input[i * channels + c];
                x /= channels;
                // High-pass below ~80 Hz. Count zero crossings to reject DC and hiss.
                float y = x - previous + .979f * filtered;
                previous = x;
                if ((y < 0) != (filtered < 0)) crossings++;
                filtered = y;
                int sample = (int)(Mathf.Clamp(y, -1, 1) * 32767);
                data[2 * i] = (byte)sample;
                data[2 * i + 1] = (byte)(sample >> 8);
            }
            float level = Level(data, 0);
            // Lower release threshold keeps consonants at the ends of words.
            if (level >= .21f && crossings >= 3 && crossings <= 170) tail = 6;
            else if (tail > 0) tail--;
            else return 0;
            return level;
        }

        internal static float Sample(byte[] pcm, int at) =>
            (short)(pcm[at] | pcm[at + 1] << 8) * (1f / 32768);

        public static float Level(byte[] pcm, int start)
        {
            float energy = 0;
            for (int i = start; i < start + Bytes; i += 2)
            {
                float sample = Sample(pcm, i);
                energy += sample * sample;
            }
            float rms = Mathf.Sqrt(energy / Frames);
            return rms < .0015f ? 0 : Mathf.Min(1, Mathf.Sqrt(rms * 7));
        }
    }

    // One producer on the game thread, one consumer on Unity's audio thread.
    // Publish a whole frame at once. The mixer never waits on the game thread.
    internal sealed class VoiceBuffer
    {
        const int Capacity = 8192, Mask = Capacity - 1;
        readonly float[] samples = new float[Capacity];
        int write, read, waiting;
        bool playing;
        float gain = 1;

        public void Push(byte[] pcm, int offset)
        {
            int cursor = write;
            int count = (cursor - Volatile.Read(ref read)) & Mask;
            if (count + VoicePcm.Frames >= Capacity) return;
            float peak = .001f;
            for (int i = 0; i < VoicePcm.Frames; i++)
            {
                float x = VoicePcm.Sample(pcm, offset + 2 * i);
                samples[(cursor + i) & Mask] = x;
                peak = Math.Max(peak, Math.Abs(x));
            }
            // Lift quiet talkers gently. Ease back quickly on stronger peaks.
            float target = Math.Min(6, .65f / peak);
            float step = (target - gain) * (target < gain ? .85f : .07f) / VoicePcm.Frames;
            for (int i = 0; i < VoicePcm.Frames; i++)
            {
                gain += step;
                int at = (cursor + i) & Mask;
                samples[at] = Mathf.Clamp(samples[at] * gain, -1, 1);
            }
            Volatile.Write(ref write, (cursor + VoicePcm.Frames) & Mask);
        }

        public void Read(float[] output)
        {
            int cursor = read;
            int count = (Volatile.Read(ref write) - cursor) & Mask;
            Array.Clear(output, 0, output.Length);
            // Buffer ~40 ms of jitter at the start of each phrase. A one-frame
            // syllable must also play if the sender immediately releases V.
            if (!playing && count < output.Length + 2 * VoicePcm.Frames && waiting < 2 * VoicePcm.Frames)
            {
                if (count > 0) waiting += output.Length;
                return;
            }
            waiting = 0;
            int n = Math.Min(count, output.Length);
            for (int i = 0; i < n; i++) output[i] = samples[(cursor + i) & Mask];
            // Smooth starts and gaps without changing the continuous waveform.
            for (int i = 0; i < Math.Min(48, n); i++)
            {
                if (!playing) output[i] *= i / 48f;
                if (n < output.Length) output[n - 1 - i] *= i / 48f;
            }
            playing = n == output.Length;
            Volatile.Write(ref read, (cursor + n) & Mask);
        }
    }
}
