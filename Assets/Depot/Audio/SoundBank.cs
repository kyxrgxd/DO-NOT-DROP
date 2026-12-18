using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    // Procedural Foley library. Synthesis is run once when the scene loads.
    internal sealed partial class SoundBank : IDisposable
    {
        const int Hz = 24000;
        readonly List<AudioClip> bank = new List<AudioClip>();
        public readonly AudioClip paper, key, bell, walk, reed, metal, thud, howl, hiss, heartbeat, win, lose;
        public readonly AudioClip knock, wheels, shuffle, giggle, relay;
        public readonly AudioClip phone, pickup, busy, connected, stir, escape, sigh;
        public readonly AudioClip shatter, catchBag, rasp, punch, upstairs, latch, gurney, drip;
        public readonly AudioClip[] keypad = new AudioClip[4];
        readonly System.Random random = new System.Random(611);
        float noise;

        public SoundBank()
        {
            key = Clip("Key", .16f, (t, n) => Exp(-55 * t) * (.32f * Tone(640, t) + n * .7f));
            paper = Clip("Latch", .31f, (t, n) => Exp(-24 * t) * (.5f * n + .55f * Tone(166, t) + .3f * Tone(412, t)));
            walk = Clip("Sole", .45f, (t, n) => Exp(-22 * t) * (.6f * Tone(96 - 99 * t, t) + n * .48f) + .21f * n * Exp(-34 * Abs(t - .1f)));
            thud = Clip("Impact", 1.3f, (t, n) => Exp(-6 * t) * (.56f * Tone(64 - 19 * t, t) + .32f * n) + .19f * Exp(-2 * t) * Tone(39, t));
            reed = Clip("Duck", .62f, (t, n) =>
            {
                float phi = 400 * t - 142 * t * t + .48f * Sin(t * 21);
                return (.29f * Tone(1, phi) + .18f * Tone(2, phi) + .15f * Tone(3, phi) + .14f * Tone(1.017f, phi))
                    * Clamp01(6 * (.57f - t)) * Clamp01(32 * t);
            });
            bell = Clip("Departures", 2.4f, (t, n) => Chink(t, 554) + Chink(t - .27f, 415) + Chink(t - .61f, 659));
            win = Clip("Tickets", 3.7f, (t, n) => Chink(t, 330) + Chink(t - .28f, 415) + Chink(t - .53f, 494) + Chink(t - .99f, 830) + Chink(t - 1.42f, 494));
            lose = Clip("Closed", 3.95f, (t, n) => Exp(-.86f * t) * (.36f * Tone(94 - t * 6, t) + .28f * Tone(89 - t * 5, t)) + Chink(t - .8f, 165));
            metal = Clip("Buckle", 1.06f, (t, n) => .83f * Chink(t, 1432) + .84f * Chink(t - .127f, 1170) + .38f * n * Exp(-21 * t));
            knock = Clip("Behind the glass", 3.9f, (t, n) =>
            {
                float a = Abs(t - .65f), b = Abs(t - .94f), c = Abs(t - 1.23f), d = Abs(t - 2.85f);
                float strike = Exp(-22 * Min(Min(a, b), c)) + Exp(-14 * d);
                return strike * (.53f * Tone(99, t) + .23f * Tone(387, t) + .41f * n);
            });
            wheels = Clip("Last train", 5.5f, (t, n) =>
            {
                float motion = Sin(PI * Clamp01(t / 4.32f));
                float rail = Pow(.5f + .5f * Cos(2 * PI * (1.9f * t + 1.12f * t * t)), 8);
                float steel = .22f * Tone(42 + 4 * t, t) + .12f * Tone(83 + 8 * t, t) + .13f * Tone(487 + 24 * t, t);
                return motion * (steel + n * (.28f + .47f * rail) + rail * .32f * Tone(117, t)) +
                    Chink(t - 4.45f, 912) + Chink(t - 4.63f, 903);
            });
            howl = Clip("Grinding", 1.54f, (t, n) => Sin(PI * t / 1.54f) * (.38f * Tone(91 - 10 * t, t + .003f * Sin(t * 32)) +
                .18f * Tone(182 - 20 * t, t) + .55f * n) * (.7f + .29f * Sin(t * 67)));
            hiss = Clip("Intake", 1.3f, (t, n) => Sin(PI * t / 1.3f) * (.5f * n + .18f * Tone(633 - 42 * t, t + .0004f * Sin(84 * t)) + .17f * Tone(109, t)));
            heartbeat = Clip("Double", .57f, (t, n) => .7f * Tone(62, t) * (Exp(-18 * t) + .85f * Exp(-35 * Abs(t - .22f))));
            relay = Clip("Relay", .79f, (t, n) =>
                (.61f * n + .2f * Tone(900, t)) * (Exp(-95 * t) + .56f * Exp(-74 * Abs(t - .19f))) + Chink(t - .17f, 193) * .28f);
            shuffle = Clip("Dust", 1.33f, (t, n) => n * (.5f * Exp(-8 * Abs(t - .39f)) + .3f * Exp(-7 * Abs(t - .82f))));
            giggle = Clip("Platform echo", 1.77f, (t, n) =>
            {
                var breath = Exp(-19 * Abs(t - .34f)) + .64f * Exp(-20 * Abs(t - .54f)) + .31f * Exp(-11 * Abs(t - .99f));
                return breath * (.34f * Tone(432 - 43 * t, t + .0009f * Sin(35 * t)) + .16f * Tone(870 - 90 * t, t) + n * .32f);
            });

            phone = Clip("Double ring", 1.13f, (t, n) => Clapper(t, n) + Clapper(t - .41f, n));
            pickup = Clip("Off hook", .46f, (t, n) =>
                (.68f * n + .4f * Tone(239, t)) * (Exp(-52 * t) + .64f * Exp(-59 * Abs(t - .082f))) +
                .17f * Tone(423, t) * Clamp01((t - .09f) * 55) * Exp(-6 * Abs(t - .14f)));
            for (int i = 0; i < keypad.Length; i++)
            {
                int low = i == 3 ? 770 : 697;
                int high = i == 1 ? 1336 : i == 2 ? 1477 : 1209;
                keypad[i] = Clip("Key " + (i + 1), .119f, (t, n) =>
                    .29f * (Tone(low, t) + Tone(high, t)) + .5f * n * Exp(-113 * t));
            }
            busy = Clip("Busy line", .73f, (t, n) =>
            {
                float beep = Clamp01((.1f - Abs(t - .17f)) * 100) + Clamp01((.1f - Abs(t - .49f)) * 100);
                return .55f * n * Exp(-53 * t) + beep * (.31f * Tone(480, t) + .3f * Tone(620, t));
            });
            connected = Clip("Switch closed", 1.23f, (t, n) => Chink(t - .13f, 660) + Chink(t - .29f, 990));

            stir = Clip("Under the lid", .83f, (t, n) =>
            {
                float breath = Sin(PI * t / .83f);
                float latch = Exp(-57 * Abs(t - .43f)) + .72f * Exp(-73 * Abs(t - .546f));
                return breath * (.37f * n + .20f * Tone(94 + 21 * t, t + .0007f * Sin(t * 48))) +
                    latch * (.33f * Tone(238, t) + .19f * Tone(1377, t) + .42f * n);
            });
            escape = Clip("Broken latch", 1.23f, (t, n) =>
            {
                float snarl = t + .0013f * Sin(t * 76);
                return Exp(-3.3f * t) * (.47f * Tone(155 - 66 * t, snarl) + n * .66f) +
                    .45f * Chink(t - .052f, 1127) + .60f * Chink(t - .107f, 863) +
                    .39f * Tone(73, t) * Exp(-11 * Abs(t - .23f));
            });
            sigh = Clip("Asleep", 1.01f, (t, n) =>
                Sin(PI * t / 1.01f) * (.47f * n + .29f * Tone(151 - 41 * t, t)) +
                .62f * Chink(t - .024f, 587) + .51f * Chink(t - .156f, 440));

            shatter = Clip("Glass in the cradle", 1.12f, (t,n) =>
            {
                float impact = Exp(-24*t) * (.55f*Tone(174-88*t,t) + .64f*n);
                float shower = Exp(-7*t) * (.7f*n + .22f*Tone(1789,t) + .2f*Tone(2391,t));
                return impact + shower + Shard(t-.032f,3182) + Shard(t-.085f,2113) +
                    Shard(t-.101f,3963) + .81f*Shard(t-.192f,1557) + .42f*Shard(t-.236f,3709) +
                    .6f*Shard(t-.311f,2790) + .34f*Shard(t-.359f,3157) + .31f*Shard(t-.414f,1582) +
                    .42f*Shard(t-.48f,2473) + .21f*Shard(t-.519f,1847) + .24f*Shard(t-.63f,2816);
            }, .24f);
            catchBag = Clip("Catch", .49f, (t,n) =>
                (.68f*n + .31f*Tone(241,t))*Exp(-54*t) +
                (.62f*Tone(119-119*t,t)+.38f*n)*Exp(-23*Abs(t-.034f)) +
                (.37f*n+.18f*Tone(638,t))*Exp(-67*Abs(t-.105f)));

            // Excite two different vocal tracts. Noise through the narrow bands
            // produces breath; the larynx catches briefly before a hard exhale.
            var chest = new Resonance(382, 86);
            var throat = new Resonance(961, 162);
            rasp = Clip("Teeth in the trumpet", 2.19f, (t,n) =>
            {
                float jaw = Strike(t-.101f,46) + .7f*Strike(t-.172f,59) +
                    .79f*Strike(t-.314f,43) + .43f*Strike(t-1.42f,47);
                float growl = Clamp01((t-.203f)*16) * Exp(-1.9f*Abs(t-.44f));
                float phase = t*(96-18*t)+.18f*Sin(46*t)+.039f*Sin(97*t);
                float voice = Tone(1,phase) + .5f*Tone(2,phase) + .23f*Tone(3,phase);
                float air = .81f*n + 1.24f*chest.Filter(n) + .88f*throat.Filter(n);
                return jaw * (.75f*n + .38f*Tone(1220,t) + .22f*Tone(2075,t)) +
                    growl * (.32f*voice + .35f*air) * (.79f+.19f*Sin(t*59)) +
                    .20f*air*Exp(-5*Abs(t-1.22f));
            }, .28f);
            var teeth = new Resonance(2320, 331);
            var lips = new Resonance(865, 170);
            punch = Clip("One way only", 2.04f, (t,n) =>
            {
                float shears = Strike(t-.044f,44) + .85f*Strike(t-.221f,31);
                float whisper = 1.65f*teeth.Filter(n) + 1.21f*lips.Filter(n) + n*.34f;
                float breath = Exp(-4*Abs(t-.539f)) * Clamp01((t-.249f)*17) +
                    .34f*Exp(-9*Abs(t-1.02f));
                return shears * (.59f*Tone(305,t)+.94f*n+.26f*Tone(1304,t)) +
                    .17f*Tone(2077,t)*Exp(-7*Abs(t-.233f)) + .44f*breath*whisper +
                    .33f*Tone(61-16*t,t)*Exp(-3*Abs(t-.316f));
            }, .35f);

            // One-shots in the stairwell above the caller and the empty ward.
            upstairs = Clip("Upstairs", 3.24f, (t,n) =>
            {
                float step = Strike(t-.13f,9) + .73f*Strike(t-.582f,11) +
                    .56f*Strike(t-1.13f,8) + .98f*Strike(t-2.31f,12);
                float wood = Tone(219-31*t,t + .001f*Sin(52*t));
                return step*(.58f*Tone(77,t)+.28f*Tone(132,t)+.32f*n) +
                    .24f*wood*Exp(-9*Abs(t-.9f))*(.6f+.35f*Sin(127*t));
            }, .25f);
            latch = Clip("Chain on the door", 2.21f, (t,n) =>
            {
                float drag = Clamp01((t-.16f)*8) * Clamp01((.69f-t)*18);
                float rattle = Strike(t-.742f,41) + .62f*Strike(t-.815f,56);
                return drag * (.41f*n + .12f*Tone(738+34*t,t)) * (.67f+.32f*Sin(t*116)) +
                    rattle*(.62f*n+.4f*Tone(532,t)) + .53f*Shard(t-.82f,2192) +
                    Strike(t-1.48f,12)*(.48f*n+.49f*Tone(113,t));
            }, .27f);
            var steel = new Resonance(1023,57);
            gurney = Clip("Empty trolley", 3.09f, (t,n) =>
            {
                float wheel = 3.51f*t-.61f*t*t;
                float roll = Sin(PI*Clamp01(t/2.5f));
                float seam = Strike(Repeat(wheel,1)-.42f,18);
                float squeak = Exp(-8*Abs(t-1.274f)) + .67f*Exp(-5*Abs(t-2.146f));
                return roll * ((.27f + seam)*n + seam*.43f*Tone(143,t)) +
                    squeak*(.52f*steel.Filter(n)+.14f*Tone(591-73*t,t+.00062f*Sin(93*t))) +
                    .33f*Shard(t-2.312f,1278);
            }, .38f);
            drip = Clip("Steel basin", 2.61f, (t,n) =>
                Drop(t-.039f) + .56f*Drop(t-.429f) + .87f*Drop(t-1.72f), .45f);
            CreateSceneSounds();
        }

        sealed class Resonance
        {
            readonly float a, b, gain;
            float previous, older;

            public Resonance(float frequency, float width)
            {
                float radius = Exp(-PI*width/Hz);
                float phase = 2*PI*frequency/Hz;
                a = 2*radius*Cos(phase);
                b = radius*radius;
                gain = 2*Sin(phase)*Sqrt(1-radius);
            }

            public float Filter(float noiseSample)
            {
                float sample = gain*noiseSample + a*previous - b*older;
                older = previous;
                previous = sample;
                return sample;
            }
        }

        static float Strike(float t, float decay) => t < 0 ? 0 : Clamp01(t*730)*Exp(-t*decay);

        static float Shard(float t, float pitch) => t < 0 || t > .47f ? 0 :
            Exp(-15*t) * (.34f*Tone(pitch,t) + .14f*Tone(pitch*1.632f,t));

        static float Drop(float t) => t < 0 || t > .91f ? 0 :
            .46f*Exp(-69*t)*Tone(513+2300*t,t) + .31f*Exp(-11*t)*Tone(484,t) + .58f*Shard(t,1302);

        static float Clapper(float t, float n)
        {
            if (t < 0 || t >= .72f) return 0;
            float tap = Repeat(Min(t, .21f), .052f);
            float brass = .27f * Tone(879, t) + .24f * Tone(1143, t) + .13f * Tone(2301, t);
            return (brass + n * .19f) * Exp(-29 * tap) * Exp(-11 * Max(0, t - .21f));
        }

        static float Tone(float f, float t) => Sin(2 * PI * f * t);
        static float Chink(float t, float f) => t < 0 ? 0 : Clamp01(t * 600) * Exp(-3.3f * t) *
            (.34f * Tone(f, t) + .12f * Tone(f * 2.016f, t) + .064f * Tone(f * 4.34f, t));

        AudioClip Clip(string name, float seconds, Func<float, float, float> synth, float echo = 0)
        {
            var samples = new float[(int)(Hz * seconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / Hz;
                noise += .24f * ((float)random.NextDouble() * 2 - 1 - noise);
                float sample = synth(t, noise);
                if (echo > 0)
                {
                    if (i >= 1337) sample += echo * samples[i-1337];
                    if (i >= 2239) sample += echo * .68f * samples[i-2239];
                    if (i >= 3581) sample -= echo * .39f * samples[i-3581];
                    // Soft knee for peaks from coincident room reflections.
                    float over = Abs(sample)-.62f;
                    if (over > 0) sample = (sample < 0 ? -1 : 1) * (.62f + .32f*over/(.32f+over));
                }
                samples[i] = Clamp(sample, -.94f, .94f) * Clamp01(300 * t) * Clamp01(55 * (seconds - t));
            }
            var clip = AudioClip.Create(name, samples.Length, 1, Hz, false);
            clip.SetData(samples, 0);
            bank.Add(clip);
            return clip;
        }

        public void Dispose()
        {
            foreach (var clip in bank) if (clip) UnityEngine.Object.Destroy(clip);
        }
    }
}
