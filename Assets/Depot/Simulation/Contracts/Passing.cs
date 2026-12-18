using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class Shift
    {
        // Only a deliberate throw can be intercepted in flight. Once it hits a surface
        // it's ordinary dropped luggage, accessible through the normal interact action.
        readonly int[] thrower = { -1, -1, -1, -1, -1, -1 };

        bool IsGlass(int index) => State.contract == Contract.Baggage && index == GlassBag;

        void BreakGlass(int index, Vector3 at)
        {
            if (!IsGlass(index) || State.bags[index].cracked) return;
            State.bags[index].cracked = true;
            State.bags[index].ring = 6;
            State.impact = at;
            State.cracked++;
            Announce("Стекло вдребезги! Теперь колба стоит одно место");
        }

        bool TryCatch(int index, Vector3 at, Intent[] inputs)
        {
            var bag = State.bags[index];
            for (int i = 0; i < State.crew.Length; i++)
            {
                Worker mate = State.crew[i];
                if (i == thrower[index] || !inputs[i].catchHeld || !mate.active ||
                    mate.carrying >= 0 || mate.down > 0 || received[i]) continue;
                var relative = at - mate.pos;
                relative.y = 0;
                if (relative.sqrMagnitude > 1.05f || Vector3.Dot(Facing(inputs[i].yaw), relative) < -.12f ||
                    !map.Clear(mate.pos, at, .23f)) continue;
                thrower[index] = -1;
                velocities[index] = Vector3.zero;
                mate.carrying = index;
                bag.owner = i;
                bag.pos = mate.pos;
                bag.ring = 0;
                received[i] = true;
                if (IsLiving(index)) Settle(i);
                if (State.contract == Contract.Return) State.nextChime = TunePeriod;
                State.impact = at;
                State.caught++;
                Announce($"Носильщик 0{i + 1} поймал на лету!");
                return true;
            }
            return false;
        }
    }
}
