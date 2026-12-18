using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    internal sealed partial class DepotSound
    {
        readonly AudioSource signal03, signal12, junction, ending;
        int signals, chimes;
        bool homebound;
        SoundBank.Cue[] coda;
        int nextNote;
        float elapsed;

        // Snapshot edges only. Changing a switch has a local mechanical sound,
        // followed by a short acknowledgement heard by the whole team.
        void TickDepot(ShiftState state)
        {
            if (observed)
            {
                int opened = state.signals & ~signals;
                if ((opened & 1) != 0) signal03.PlayOneShot(bank.lever, .79f);
                if ((opened & 2) != 0) signal12.PlayOneShot(bank.lever, .79f);
                if (opened != 0 && state.signals == 3) desk.PlayOneShot(bank.metal, .51f);
                if (chimes < state.chimes) desk.PlayOneShot(bank.tune, .58f);
                if (!homebound && state.homebound)
                {
                    junction.transform.position = ShiftState.Center(state.junction) + Vector3.up;
                    junction.PlayOneShot(bank.lever, .87f);
                    desk.PlayOneShot(bank.reply, .57f);
                }
            }
            observed = true;
            signals = state.signals;
            chimes = state.chimes;
            homebound = state.homebound;
        }

        void TickEnding(float dt)
        {
            elapsed += dt;
            while (nextNote < coda.Length && elapsed >= coda[nextNote].time)
            {
                var cue = coda[nextNote++];
                ending.PlayOneShot(cue.sound, cue.gain);
            }
            if (nextNote == coda.Length) coda = null;
        }

        public void SkipEnding()
        {
            coda = null;
            ending.Stop();
        }
    }

    internal sealed partial class SoundBank
    {
        internal AudioClip lever, tune, reply;
        internal Cue[] home, loop;

        void CreateDepotSounds(Voice listener, AudioClip valve)
        {
            var lamp = Lamplighter();
            visitors[(int)Contract.Return,0] = listener;
            visitors[(int)Contract.Return,1] = lamp;

            var housing = new Resonance(414,83);
            lever = Clip("Signal lever",1.56f,(t,n) =>
            {
                float clack = Strike(t-.02f,32) + .82f*Strike(t-.266f,25);
                float slide = Clamp01((t-.05f)*16)*Clamp01((.27f-t)*18);
                float scrape = .52f*housing.Filter(n)+.31f*Tone(273+318*t,t);
                return clack*(.71f*n+.43f*Tone(124,t)) + .44f*slide*scrape +
                    .67f*Chink(t-.29f,416) + .47f*Chink(t-.46f,833);
            },.24f);

            // The father's three notes cross the cut. Only on the way home
            // does the second voice complete the little tune from the letter.
            tune = Clip("Lida's case",1.99f,(t,n) =>
                Chink(t-.06f,659.26f) + Chink(t-.34f,783.99f) + Chink(t-.84f,493.88f) +
                .38f*Chink(t-.86f,246.94f), .19f);
            reply = Clip("Breakfast",2.51f,(t,n) =>
                Chink(t-.19f,587.33f) + Chink(t-.47f,493.88f) + Chink(t-1.04f,523.25f) +
                .48f*Chink(t-1.07f,261.63f) + .27f*Chink(t-1.14f,659.26f), .19f);
            home = new[] { new Cue(4.47f,tune,.90f), new Cue(6.39f,reply,.90f), new Cue(8.76f,paper,.38f) };
            loop = new[] { new Cue(4.47f,tune,.90f), new Cue(6.04f,knock,.62f), new Cue(9.64f,relay,.47f) };
            arrival[(int)Contract.Return] = new[]
            {
                new Cue(.17f,valve,.72f), new Cue(4.12f,lever,.69f),
                new Cue(5.96f,tune,.52f), new Cue(7.32f,lamp.contact,.72f)
            };
        }

        Voice Lamplighter()
        {
            // Strike the flint, then let an unsteady flame catch inside the tank.
            var wick = new Resonance(1413,220);
            var trace = Clip("Unlit wick",1.67f,(t,n) =>
            {
                float sparks = Strike(t-.025f,52)+.71f*Strike(t-.223f,62)+Strike(t-.65f,48);
                float flame = Clamp01(11*(t-.68f))*Exp(-3.2f*Abs(t-.78f));
                return sparks*(.74f*n+.44f*Tone(729,t)) +
                    flame*(.41f*wick.Filter(n)+.34f*n+.25f*Tone(78,t));
            },.22f);
            var burner = new Resonance(318,75);
            var pipe = new Resonance(1271,161);
            var contact = Clip("Flare",1.62f,(t,n) =>
            {
                float spark = Strike(t-.04f,42)+.72f*Strike(t-.142f,67);
                float flare = Clamp01(12*(t-.16f))*Exp(-2.44f*Abs(t-.41f));
                float gas = .56f*burner.Filter(n)+.31f*pipe.Filter(n)+.39f*n;
                float phi = t*(118-33*t)+.21f*Sin(36*t)+.05f*Sin(109*t);
                float growl = .31f*Tone(1,phi)+.16f*Tone(2,phi)+.09f*Tone(3,phi);
                return spark*(.59f*n+.34f*Tone(729,t)) + .52f*Chink(t-.18f,242) +
                    flare*(gas+growl)*(.61f+.15f*Sin(174*t)) + .33f*Shard(t-.93f,1815);
            },.29f);
            return new Voice(trace,contact);
        }
    }
}
