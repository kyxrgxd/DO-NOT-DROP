using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    internal sealed partial class SoundBank
    {
        internal readonly struct Cue
        {
            public readonly float time, gain;
            public readonly AudioClip sound;

            public Cue(float time, AudioClip sound, float gain)
            {
                this.time = time;
                this.sound = sound;
                this.gain = gain;
            }
        }

        internal readonly struct Voice
        {
            public readonly AudioClip distant, contact;
            public Voice(AudioClip distant, AudioClip contact)
            {
                this.distant = distant;
                this.contact = contact;
            }
        }

        // Same contract and visitor indices as the simulation. Each scene introduces
        // a motif that later returns from the actual position of the moving visitor.
        static readonly int RouteCount = System.Enum.GetValues(typeof(Contract)).Length;
        public readonly Cue[][] arrival = new Cue[RouteCount][];
        public readonly Voice[,] visitors = new Voice[RouteCount, 2];

        void CreateSceneSounds()
        {
            var clock = Clockmaker();
            var operatorVoice = Operator();
            var orderly = Orderly();
            var listener = new Voice(howl, rasp);
            visitors[(int)Contract.Baggage, 0] = listener;
            visitors[(int)Contract.Baggage, 1] = clock;
            visitors[(int)Contract.Call, 0] = operatorVoice;
            visitors[(int)Contract.Call, 1] = new Voice(hiss, punch);
            visitors[(int)Contract.Living, 0] = listener;
            visitors[(int)Contract.Living, 1] = orderly;

            // A single pressure release at the locomotive, no running motor.
            var pipe = new Resonance(513, 105);
            var valve = Clip("Pressure valve", 2.51f, (t, n) =>
            {
                float seal = Strike(t - .042f, 19) + .43f * Strike(t - .147f, 27);
                float fall = Clamp01((t - .175f) * 5) * Exp(-1.85f * Abs(t - .39f));
                float air = .49f * pipe.Filter(n) + .61f * n;
                float rumble = Tone(96 - 12 * t, t) + .41f * Tone(143 - 19 * t, t);
                return seal * (.45f * Tone(194, t) + .52f * n) +
                    fall * (.56f * air + .19f * rumble) + .4f * Chink(t - 1.33f, 316);
            }, .34f);

            // Cuts at 0, 2.7 and 6 seconds. Leave a breath before handing control back.
            arrival[(int)Contract.Baggage] = new[]
            {
                new Cue(.17f, clock.distant, .89f), new Cue(2.19f, key, .26f),
                new Cue(2.85f, valve, .85f),
                new Cue(6.23f, walk, .56f), new Cue(6.90f, walk, .78f),
                new Cue(7.67f, metal, .40f)
            };
            arrival[(int)Contract.Call] = new[]
            {
                new Cue(.18f, latch, .74f),
                new Cue(2.99f, phone, .43f), new Cue(4.65f, phone, .32f),
                new Cue(6.09f, upstairs, .48f), new Cue(7.19f, pickup, .55f),
                new Cue(7.48f, operatorVoice.distant, .70f)
            };
            arrival[(int)Contract.Living] = new[]
            {
                new Cue(.17f, drip, .62f),
                new Cue(2.96f, stir, .61f), new Cue(4.31f, stir, .84f),
                new Cue(5.17f, heartbeat, .55f), new Cue(6.14f, orderly.contact, .80f)
            };
            CreateDepotSounds(listener, valve);
            AcrossRiver(listener);
            for (int i = 0; i < RouteCount; i++)
            {
                if (arrival[i] == null || arrival[i].Length == 0) throw new System.InvalidOperationException("Missing score " + i);
                for (int k = 0; k < 2; k++)
                    if (visitors[i,k].distant == null || visitors[i,k].contact == null)
                        throw new System.InvalidOperationException("Missing visitor sound " + i + "/" + k);
            }
        }

        static float TickTooth(float t, float pitch, float air)
        {
            if (t <= 0 || t >= .32f) return 0;
            float click = Strike(t, 94) * (.63f * air + .42f * Tone(319, t));
            float pin = Strike(t - .024f, 43) * (.19f * Tone(pitch, t) + .14f * Tone(2.36f * pitch, t));
            return click + pin;
        }

        Voice Clockmaker()
        {
            // Two pawls and a displaced third tooth. The ratchet accelerates on contact.
            var trace = Clip("Escapement", 1.69f, (t, n) =>
                TickTooth(t - .03f, 811, n) + TickTooth(t - .61f, 613, n) +
                .75f * TickTooth(t - 1.19f, 811, n) + .46f * TickTooth(t - 1.27f, 613, n), .28f);
            var axle = new Resonance(252, 45);
            var grasp = Clip("Broken hour", 2.03f, (t, n) =>
            {
                float phase = 2.8f * t + 5.3f * t * t;
                float pawl = TickTooth(Repeat(phase, 1) / (2.8f + 10.6f * t), 732, n);
                float shaft = axle.Filter(n) * .44f + Tone(72 + 28 * t, t) * .29f;
                float winding = Clamp01(12 * t) * Clamp01(12 * (.76f - t));
                float gong = Chink(t - .74f, 216) + .58f * Chink(t - .763f, 222);
                return winding * (.71f * pawl + shaft * (.26f + .44f * t)) +
                    .68f * gong + .46f * Strike(t - .743f, 20) * n;
            }, .29f);
            return new Voice(trace, grasp);
        }

        Voice Operator()
        {
            // Rotary return, followed by two clipped vowels as if a call almost connected.
            var line = new Resonance(806, 113);
            var dial = Clip("Return spring", 1.32f, (t, n) =>
            {
                float returnPath = Clamp01((t - .047f) * 17) * Clamp01((.69f - t) * 28);
                float contacts = Strike(Repeat(t, .096f) - .012f, 81);
                float chatter = (.32f * line.Filter(n) + .48f * n) * (.15f + contacts);
                return returnPath * (chatter + contacts * .26f * Tone(293, t)) +
                    Strike(t - .70f, 23) * (.58f * n + .28f * Tone(194, t)) +
                    .115f * Tone(378 - 26 * t, t) * Exp(-9 * Abs(t - .91f));
            }, .17f);
            var jaw = new Resonance(604, 88);
            var mouth = new Resonance(1303, 145);
            var wire = new Resonance(2476, 250);
            var answer = Clip("Wrong connection", 1.83f, (t, n) =>
            {
                float open = Strike(t - .049f, 37) + .54f * Strike(t - .115f, 59);
                float breath = Exp(-8 * Abs(t - .346f)) + .81f * Exp(-5 * Abs(t - .817f));
                float phi = t * (176 - 31 * t) + .04f * Sin(39 * t) + .022f * Sin(83 * t);
                float source = .58f * n + .51f * (Pow(.5f + .5f * Tone(1, phi), 13) - .15f);
                float throat = jaw.Filter(source) + .55f * mouth.Filter(source);
                float sputter = .53f * wire.Filter(n) + n * .28f;
                return open * (.73f * n + .41f * Tone(298, t)) +
                    breath * (.35f * throat + .25f * sputter) + .28f * Chink(t - 1.03f, 693);
            }, .28f);
            return new Voice(dial, answer);
        }

        Voice Orderly()
        {
            var weave = new Resonance(1563, 369);
            var gauze = Clip("Bandage", 1.38f, (t, n) =>
            {
                float peel = Exp(-5 * Abs(t - .35f)) * (.63f + .34f * Sin(108 * t));
                float pull = Strike(t - .65f, 31) + .54f * Strike(t - .776f, 15);
                return peel * (.46f * weave.Filter(n) + .39f * n) +
                    pull * (.36f * Tone(144, t) + .20f * Tone(231, t) + .50f * n);
            }, .22f);
            var mask = new Resonance(410, 77);
            var leak = new Resonance(1170, 180);
            var draw = Clip("Behind the mask", 2.31f, (t, n) =>
            {
                float ribs = Strike(t - .071f, 19) + .61f * Strike(t - .208f, 34) +
                    .42f * Strike(t - .267f, 33);
                float inhale = Clamp01(t * 19) * Exp(-4.3f * Abs(t - .54f));
                float exhale = Clamp01((t - .79f) * 17) * Exp(-2.87f * Abs(t - 1.12f));
                float air = .52f * mask.Filter(n) + .25f * leak.Filter(n) + n * .17f;
                float flutter = .79f + .17f * Sin(61 * t) + .04f * Sin(144 * t);
                return ribs * (.34f * Tone(176, t) + .19f * Tone(498, t) + .51f * n) +
                    inhale * (.58f * air + .073f * Tone(626 + 136 * t, t)) +
                    exhale * (.60f * air + .21f * Tone(113 - 17 * t, t)) * flutter;
            }, .23f);
            return new Voice(gauze, draw);
        }
    }
}
