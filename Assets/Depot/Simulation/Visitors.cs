using UnityEngine;
using Depot.Hearing;
using static Depot.ShiftState;

namespace Depot
{
    // The listener remembers a sound's location. The stowaway instead needs sight,
    // but even a different player's beam can interrupt its chase and prevent hits.
    internal sealed partial class Visitors
    {
        sealed class Memory
        {
            public Vector3 goal;
            public float pursuit;
            public float retreat;
            public float exposure;
            public float chase;
            public bool frozen;
        }

        readonly ShiftState state;
        readonly StationMap map;
        readonly System.Random random;
        readonly Memory[] memory = { new Memory(), new Memory() };
        int ringingRooms;

        // Fixed, one-shot sources. Two teammates may open both signals on one tick.
        public void Ring(int room) => ringingRooms |= 1 << room;

        public Visitors(ShiftState state, StationMap map, System.Random rng)
        {
            this.state = state;
            this.map = map;
            random = rng;
            PlaceVisitors();
        }

        public void Tick(float dt)
        {
            DirectPatrols(dt);
            for (int i = 0; i < memory.Length; ++i)
            {
                var v = state.monsters[i];
                var mind = memory[i];
                mind.retreat = Mathf.Max(0, mind.retreat - dt);
                mind.pursuit = Mathf.Max(0, mind.pursuit - dt);
                mind.frozen = false;
                if (i == 0)
                {
                    if (state.contract == Contract.Call) TraceCall(mind, dt);
                    Listen(v, mind);
                    ringingRooms = 0;
                }
                else if (state.contract == Contract.Return) FollowLight(v, mind, dt);
                else if (state.contract == Contract.Harbour) FollowWake(v, mind, dt);
                else
                {
                    Look(v, mind, dt);
                    if (state.contract == Contract.Living) FollowPulse(v, mind, dt);
                    if (Winding(mind)) mind.frozen = true;
                }
                v.hunting = mind.pursuit > 0 && !mind.frozen;
                if (mind.frozen) continue;

                if (!v.hunting && (v.pos - mind.goal).sqrMagnitude <= .09f)
                {
                    if (opening > 0) continue;
                    PickHall(v, mind);
                }
                float speed = Speed(i, mind, v.hunting);
                Vector3 point = map.Waypoint(v.pos, mind.goal);
                Vector3 delta = Vector3.MoveTowards(v.pos, point, speed * dt) - v.pos;
                if (delta.sqrMagnitude < .000001f) continue;
                v.yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                v.pos = map.Walk(v.pos, delta);
            }
        }

        void Listen(Visitor v, Memory mind)
        {
            if (mind.retreat > 0 || !HearingWorld.Listen(state, map, v.pos, ringingRooms, out var goal)) return;
            mind.goal = goal;
            mind.pursuit = 3.4f;
        }

        void Look(Visitor v, Memory mind, float dt)
        {
            bool projector = state.contract == Contract.Cinema;
            float nearest = 14;
            foreach (var p in state.crew)
            {
                if (!p.active || p.down > 0) continue;
                Vector3 delta = v.pos - p.pos;
                float dist = delta.magnitude;
                if (dist > 14 || !map.Clear(p.pos, v.pos)) continue;
                // In the cinema a steady gaze, even without a torch, covers
                // a wider arc than the narrow beam that stops other visitors.
                if ((projector || p.lamp) && Vector3.Dot(delta, Shift.Facing(p.yaw)) *
                    Mathf.Cos(p.pitch * Mathf.Deg2Rad) >= (projector ? .70f : .9f) * dist)
                    mind.frozen = true;
                if (mind.retreat > 0 || Room(p.pos) == 0 || dist >= nearest) continue;
                nearest = dist;
                mind.goal = p.pos;
                mind.pursuit = 2;
            }

            // A sustained close beam buys enough time to pass and turn a corner.
            // A quick flash still protects only while it actually covers the visitor.
            if (mind.frozen) mind.exposure += dt;
            else mind.exposure = 0;
            mind.chase = mind.pursuit > 0 && !mind.frozen ? mind.chase + dt : 0;
            if (mind.chase > 4f || mind.exposure >= .65f && nearest < 5f)
            {
                mind.pursuit = 0;
                mind.retreat = 4;
                PickHall(v, mind);
            }
        }

        public int Attacker(Worker p)
        {
            if (p.hurt > 0 || p.down > 0 || Room(p.pos) == 0) return -1;
            for (int i = 0; i < memory.Length; ++i)
            {
                if (i == 1 && state.contract == Contract.Return && !p.lamp) continue;
                var mind = memory[i];
                if (i == 1 && state.contract == Contract.Harbour && (!p.moving || state.tide >= 0 || mind.chase < .45f)) continue;
                if (i == 1 && state.contract == Contract.Cinema && mind.chase < .65f) continue;
                var v = state.monsters[i];
                if (mind.retreat > 0 || mind.frozen || (p.pos - v.pos).sqrMagnitude > 1 || !map.Clear(p.pos, v.pos)) continue;
                mind.retreat = 2.4f;
                mind.pursuit = 0;
                if (state.contract == Contract.Return || state.contract == Contract.Harbour) mind.chase = 0;
                v.hunting = false;
                PickHall(v, mind);
                return i;
            }
            return -1;
        }
    }
}
