using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Stable record IDs are shared with the notebook. Simulation slots still identify
    // the two active visitors on one floor, independently of saved discoveries.
    internal static class PassengerRules
    {
        public const int Listener = 0, Stowaway = 1, Watchmaker = 2, Operator = 3, Orderly = 4, Lamplighter = 5;
        public const int Diver = 6, Projectionist = 7;
        public const int Count = 8;

        public static int Identity(Contract job, int slot) => job switch
        {
            Contract.Call => slot == 0 ? Operator : Stowaway,
            Contract.Living => slot == 0 ? Listener : Orderly,
            Contract.Return => slot == 0 ? Listener : Lamplighter,
            Contract.Harbour => slot == 0 ? Listener : Diver,
            Contract.Cinema => slot == 0 ? Listener : Projectionist,
            _ => slot == 0 ? Listener : Watchmaker
        };

        public static float Height(int identity) => identity switch
        {
            Listener => 1.05f, Stowaway => 1.72f, Watchmaker => 2.05f, Operator => 1.46f, Lamplighter => 2f,
            Diver => 1.45f, Projectionist => 2.12f, _ => 1.8f
        };
    }

    internal sealed partial class Visitors
    {
        bool answered;
        float traceDelay, pulseDelay;
        int previousCarrier = -1;

        // Floodwater carries footsteps around corners, not through closed
        // doors. The diver loses the trail when everyone stops moving.
        void FollowWake(Visitor v, Memory mind, float dt)
        {
            if (mind.retreat > 0) return;
            float best = float.PositiveInfinity;
            if (state.tide < 0)
                foreach (var p in state.crew)
                {
                    if (!p.active || p.down > 0 || !p.moving || Room(p.pos) == 0) continue;
                    int hops = map.Hops(Room(v.pos), Room(p.pos));
                    float cost = hops * Size + Vector3.Distance(v.pos, p.pos);
                    if (hops > 3 || cost >= best) continue;
                    best = cost;
                    mind.goal = p.pos;
                }
            if (float.IsPositiveInfinity(best))
            {
                if (mind.pursuit > 0) PickHall(v, mind);
                mind.pursuit = mind.chase = 0;
                return;
            }
            mind.pursuit = .2f;
            mind.chase += dt;
        }

        // A visible lamp is bait even if it points away. A beam aimed at his
        // face wins over a closer light, so an escort can lure him off the case.
        void FollowLight(Visitor v, Memory mind, float dt)
        {
            if (mind.retreat > 0) return;
            float best = float.PositiveInfinity;
            foreach (var p in state.crew)
            {
                if (!p.active || !p.lamp || p.down > 0 || Room(p.pos) == 0) continue;
                var delta = v.pos - p.pos;
                float dist = delta.magnitude;
                if (dist > 16 || !map.Clear(p.pos, v.pos)) continue;
                bool direct = Vector3.Dot(delta, Shift.Facing(p.yaw)) * Mathf.Cos(p.pitch * Mathf.Deg2Rad) >= .9f * dist;
                float score = direct ? dist - 16 : dist;
                if (score >= best) continue;
                best = score;
                mind.goal = p.pos;
            }
            if (float.IsPositiveInfinity(best))
            {
                if (mind.pursuit > 0) PickHall(v, mind);
                mind.pursuit = mind.chase = 0;
                return;
            }
            mind.pursuit = .2f;
            mind.chase += dt;
            if (mind.chase < 5f) return;
            mind.pursuit = mind.chase = 0;
            mind.retreat = 3;
            PickHall(v, mind);
        }

        // A dial returns to zero after the first answer. The operator visits the
        // fixed handset even if the caller left. Fresh noise can draw her away.
        void TraceCall(Memory mind, float dt)
        {
            if (state.connected) return;
            if (state.answered && !answered)
            {
                answered = true;
                traceDelay = 2.65f;
            }
            if (traceDelay <= 0) return;
            traceDelay -= dt;
            if (traceDelay > 0 || mind.retreat > 0 || mind.pursuit > 0) return;
            mind.goal = LinePhones.Position(LinePhones.CallerRoom) + Vector3.right * 1.35f;
            mind.pursuit = 3.2f;
        }

        // A distressed box gives away one position on a pulse, even round a corner.
        // Rocking it or handing it over breaks the trail before another pulse.
        void FollowPulse(Visitor v, Memory mind, float dt)
        {
            int carrier = state.bags[LivingBag].owner;
            if (carrier != previousCarrier || carrier < 0 || state.temper < .58f || state.calming > 0)
            {
                previousCarrier = carrier;
                pulseDelay = .32f;
                return;
            }
            pulseDelay -= dt;
            if (pulseDelay > 0 || mind.retreat > 0 || mind.frozen) return;
            var at = state.crew[carrier].pos;
            int destination = Room(at);
            if (destination == 0 || map.Hops(Room(v.pos), destination) > 3) return;
            pulseDelay = 2.2f;
            mind.goal = at;
            mind.pursuit = 2.05f;
        }

        // Wind, lunge, stop. During the mechanical pause a worker can cross the arc.
        bool Winding(Memory mind) => state.contract == Contract.Baggage && mind.chase > .65f &&
            Mathf.Repeat(mind.chase - .65f, 1.45f) >= .9f;

        float Speed(int slot, Memory mind, bool chase)
        {
            if (!chase) return slot == 0 ? 1.6f : 1.35f;
            if (slot == 0) return state.contract == Contract.Call ? 3.9f : 4.1f;
            if (state.contract == Contract.Harbour) return mind.chase < .45f ? .8f : 4.25f;
            if (mind.chase < .65f) return .8f;
            if (state.contract == Contract.Cinema) return 3.45f;
            return state.contract == Contract.Baggage ? 4.8f : 3.65f;
        }
    }
}
