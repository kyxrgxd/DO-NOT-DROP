using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Depot
{
    internal sealed class DepotVoice : IDisposable
    {
        sealed class Speaker : IDisposable
        {
            public readonly VoiceBuffer buffer = new VoiceBuffer();
            readonly AudioSource source;
            readonly AudioClip clip;

            public Speaker(Transform root, int slot)
            {
                string label = "Голос   /   " + (slot + 1);
                source = new GameObject(label).AddComponent<AudioSource>();
                source.transform.SetParent(root, false);
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.dopplerLevel = 0;
                source.minDistance = 2.5f;
                source.maxDistance = VoicePcm.Range;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.clip = clip = AudioClip.Create(label, VoicePcm.Rate, 1, VoicePcm.Rate, true, buffer.Read);
                source.loop = true;
                source.Play();
            }

            public void Update(Vector3 pos, float gain)
            {
                source.transform.position = pos + Vector3.up * 1.6f;
                source.volume = gain;
            }

            public void Dispose()
            {
                if (source)
                {
                    source.Stop();
                    Object.Destroy(source.gameObject);
                }
                if (clip) Object.Destroy(clip);
            }
        }

        readonly Transform root;
        readonly Speaker[] speakers = new Speaker[4];
        LanRoom room;
        public string Status { get; private set; } = "";
        public bool Transmitting { get; private set; }

        public DepotVoice(Transform root) => this.root = root;

        public float Tick(LanRoom link, ShiftState world, int slot, bool canTalk, int mode, bool vHeld, float gain)
        {
            if (room != link) Stop();
            if (!canTalk || !Application.isFocused || world?.phase != Phase.Playing || world.intro > 0 ||
                slot < 0 || slot >= 4 || !world.crew[slot].active || world.crew[slot].down > 0)
            {
                Stop();
                return 0;
            }
            if (link != null)
            {
                if (room == null)
                {
                    room = link;
                    room.VoiceReceived += Receive;
                }
                for (int i = 0; i < 4; i++)
                {
                    if (i == slot || !world.crew[i].active || gain <= 0)
                    {
                        speakers[i]?.Dispose();
                        speakers[i] = null;
                        continue;
                    }
                    speakers[i] ??= new Speaker(root, i);
                    var me = world.crew[slot];
                    var other = world.crew[i];
                    speakers[i].Update(LinePhones.Linked(world, me, other) ? me.pos : other.pos, Mathf.Clamp01(gain));
                }
            }
            Status = mode == 2 ? "Микрофон открыт" : mode == 1 ? "V   Говорить" : "Микрофон выкл.";
#if !DEPOT_TEST
            if (mode == 2 || (mode == 1 && vHeld))
            {
                float level = Capture(world, vHeld);
                Transmitting = level > 0;
                if (Transmitting) Status = "Говорите";
                return level;
            }
            StopCapture();
#endif
            Transmitting = false;
            return 0;
        }

        void Receive(int from, byte[] pcm, int offset) => speakers[from]?.buffer.Push(pcm, offset);

#if !DEPOT_TEST
        readonly VoicePcm encoder = new VoicePcm();
        AudioClip capture;
        float[] input;
        int cursor;
        float lastRead, levelUntil, loudness;
        bool failed;

        float Capture(ShiftState world, bool useLine)
        {
            float now = Time.realtimeSinceStartup;
            if (!failed)
            {
                try
                {
                    if (!capture)
                    {
                        if (Microphone.devices.Length != 0)
                            capture = Microphone.Start(null, true, 1, VoicePcm.Rate);
                        if (!capture || capture.frequency != VoicePcm.Rate) return Unavailable();
                        if (input == null || input.Length != capture.channels * VoicePcm.Frames)
                            input = new float[capture.channels * VoicePcm.Frames];
                        cursor = 0;
                        lastRead = now;
                    }
                    int end = Microphone.GetPosition(null);
                    if (end < 0 || now - lastRead > 2) return Unavailable();
                    int available = (end - cursor + capture.samples) % capture.samples;
                    // Skip stale input after a hitch. Never replay a second of history.
                    const int limit = 6 * VoicePcm.Frames;
                    if (available > limit)
                    {
                        cursor = (end + capture.samples - limit) % capture.samples;
                        available = limit;
                    }
                    while (available >= VoicePcm.Frames)
                    {
                        if (!capture.GetData(input, cursor)) return Unavailable();
                        cursor = (cursor + VoicePcm.Frames) % capture.samples;
                        available -= VoicePcm.Frames;
                        lastRead = now;
                        float level = encoder.Encode(input, capture.channels);
                        if (level <= 0) continue;
                        room?.SendVoice(world, encoder.data, useLine);
                        loudness = level;
                        levelUntil = now + .09f;
                    }
                    Status = "Микрофон открыт";
                    return now < levelUntil ? loudness : 0;
                }
                catch (Exception) { return Unavailable(); }
            }
            Status = "Нет микрофона";
            return 0;
        }

        float Unavailable()
        {
            StopCapture();
            failed = true;
            Status = "Нет микрофона";
            return 0;
        }

        void StopCapture()
        {
            failed = false;
            if (!capture) return;
            try { Microphone.End(null); }
            catch (Exception) { /* device removed */ }
            Object.Destroy(capture);
            capture = null;
            encoder.Reset();
            if (input != null) Array.Clear(input, 0, input.Length);
            levelUntil = loudness = 0;
        }
#endif

        public void Stop()
        {
#if !DEPOT_TEST
            StopCapture();
#endif
            Transmitting = false;
            Status = "";
            if (room == null) return;
            room.VoiceReceived -= Receive;
            room = null;
            for (int i = 0; i < 4; i++)
            {
                speakers[i]?.Dispose();
                speakers[i] = null;
            }
        }

        public void Dispose() => Stop();
    }
}
