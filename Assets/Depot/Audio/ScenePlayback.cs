using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    internal sealed partial class DepotSound
    {
        Contract? reel;
        int nextCue;
        bool onTitle;
        float menuWait;

        void StopProjection()
        {
            if (!onTitle && !reel.HasValue) return;
            projection.Stop();
            onTitle = false;
            reel = null;
        }

        void TickTitle(float dt)
        {
            if (!onTitle)
            {
                StopProjection();
                onTitle = true;
                menuWait = 23 + random.Next(17);
            }
            if (!Application.isFocused || (menuWait -= dt) > 0) return;
            projection.PlayOneShot(bank.relay, .26f);
            menuWait = 42 + random.Next(35);
        }

        void TickArrival(ShiftState state)
        {
            if (reel != state.contract)
            {
                StopProjection();
                reel = state.contract;
                nextCue = 0;
            }
            // Use the host clock. A late join or snapshot correction must not
            // replay every prior sound at once, nor restart a cue already heard.
            float elapsed = DepotGame.IntroLength - state.intro;
            var cues = bank.arrival[(int)state.contract];
            while (nextCue < cues.Length && cues[nextCue].time <= elapsed)
            {
                var cue = cues[nextCue++];
                if (elapsed - cue.time < .28f) projection.PlayOneShot(cue.sound, cue.gain);
            }
        }

        float TickVisitors(float dt, ShiftState state, Worker me)
        {
            contactGap -= dt;
            warningGap -= dt;
            float threat = 0;
            bool atDesk = ShiftState.Room(me.pos) == 0;
            for (int i = 0; i < creatures.Length; ++i)
            {
                var visitor = state.monsters[i];
                var src = creatures[i];
                var voice = bank.visitors[(int)state.contract, i];
                float dist = Vector3.Distance(me.pos, visitor.pos);
                src.transform.position = visitor.pos + Vector3.up * (i == 0 ? 1.17f : 1.85f);
                if (!atDesk) threat = Max(threat, InverseLerp(visitor.hunting ? 13 : 8, 1, dist));
                bool alerted = visitor.hunting && !pursuing[i];
                pursuing[i] = visitor.hunting;
                stalk[i] -= dt;

                // Crossing the threshold or flashing the lamp cannot repeatedly
                // trigger the close cue. The platform is a place to listen safely.
                if (dist > 10) near[i] = false;
                if (atDesk || me.down > 0 || dist > 14) continue;
                if (!near[i] && dist < (visitor.hunting ? 8.8f : 6.4f))
                {
                    near[i] = true;
                    if (contactGap <= 0)
                    {
                        src.Stop();
                        src.pitch = .92f + (float)random.NextDouble() * .13f;
                        src.PlayOneShot(voice.contact, .86f);
                        contactGap = 9;
                        warningGap = 2.8f;
                        stalk[i] = 4;
                        continue;
                    }
                }
                if (warningGap > 0 || (stalk[i] > 0 && !alerted)) continue;
                src.pitch = .90f + (float)random.NextDouble() * .19f;
                src.PlayOneShot(voice.distant, visitor.hunting ? .55f : .31f);
                warningGap = 2.6f;
                stalk[i] = (visitor.hunting ? 3.3f : 8.4f) +
                    (float)random.NextDouble() * (visitor.hunting ? 2 : 5);
            }
            return threat;
        }
    }
}
