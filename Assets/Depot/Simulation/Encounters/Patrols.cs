using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    internal sealed partial class Visitors
    {
        const float Arrival = 3.6f;
        float opening = Arrival;
        bool started;
        float interval;
        int nextPatrol;

        void PlaceVisitors()
        {
            // Both start beyond the first pickup, never in the door. No random
            // draws here: the shift still has to place its seeded luggage.
            int first = state.contract == Contract.Living || state.contract == Contract.Cinema ||
                state.contract == Contract.Baggage && map.Hops(1, 2) != 1 ? 1 : 0;
            var north = state.monsters[first];
            var other = state.monsters[1 - first];
            north.pos = memory[first].goal = Center(4) + Vector3.forward * 2.6f;
            other.pos = memory[1 - first].goal = Center(9);
            north.yaw = 180;
            other.yaw = -90;
            nextPatrol = 1 - first;
        }

        void DirectPatrols(float dt)
        {
            bool outside = false;
            foreach (var p in state.crew)
                if (p.active && p.down <= 0 && Room(p.pos) != 0) outside = true;

            if (opening > 0)
            {
                // The listener crosses the far side of the hall. A noise or
                // sighting can override this movement on the very same tick.
                if (!started)
                {
                    if (!outside) return;
                    started = true;
                    // In the house a quiet carrier must cross the foyer to the phone
                    // and back. Answering it starts a separate trace, even during arrival.
                    if (state.contract == Contract.Call) opening += 3.2f;
                    if (nextPatrol == 1) memory[0].goal += Vector3.right * 1.8f;
                }
                opening -= dt;
                if (opening > 0) return;
            }

            interval -= dt;
            if (interval > 0) return;
            if (memory[0].pursuit > 0 || memory[1].pursuit > 0) return;

            // Send only one patrol to a junction along the current job's route.
            // The other wanders deeper. Neither gets a silent worker's coordinates.
            int room = Destination();
            if (room == 0) return;
            int patrol = nextPatrol;
            var mind = memory[patrol];
            if (mind.retreat > 0 || mind.frozen) return;
            int origin = Room(state.monsters[patrol].pos);
            int goal = 0;
            for (int i = 1; i < state.doors.Length; ++i)
                if (map.Hops(0, i) == 2 && map.Hops(i, room) + 2 == map.Hops(0, room) &&
                    (goal == 0 || map.Hops(origin, i) < map.Hops(origin, goal))) goal = i;
            mind.goal = Center(goal == 0 ? room : goal);
            nextPatrol = 1 - patrol;
            interval = 9 + random.Next(5);
        }

        int Destination()
        {
            if (state.contract == Contract.Harbour)
            {
                for (int i = 1; i >= 0; --i)
                    if (state.bags[i].owner == -1) return Room(state.bags[i].pos);
                return 0;
            }
            if (state.contract == Contract.Cinema)
            {
                if (!state.projecting) return 15;
                if (state.ReadyToLeave) return 0;
                return state.screens[state.development[nextPatrol] < 1 ? nextPatrol : 1 - nextPatrol];
            }
            if (state.contract == Contract.Return)
            {
                if (state.signals == 0) return nextPatrol == 0 ? 3 : 12;
                if (state.signals != 3) return state.signals == 1 ? 12 : 3;
                if (!state.returning) return 15;
                return state.homebound ? 15 : state.junction;
            }
            if (state.contract == Contract.Call && state.answered && !state.connected)
                return state.receiverRoom;
            if (state.contract == Contract.Living && state.bags[LivingBag].owner == -1)
                return Room(state.bags[LivingBag].pos);
            for (int i = 1; i < state.bags.Length; ++i)
                if (state.bags[i].owner == -1) return Room(state.bags[i].pos);
            return 0;
        }

        void PickHall(Visitor v, Memory mind)
        {
            int current = Room(v.pos);
            int next = current, choices = 0;
            for (int i = 1; i < state.doors.Length; ++i)
            {
                if (map.Hops(current, i) != 1 || map.Hops(0, i) < 2) continue;
                if (random.Next(++choices) == 0) next = i;
            }
            if (choices == 0)
                for (int i = 1; i < state.doors.Length; ++i)
                    if (map.Hops(current, i) == 1) next = i;
            mind.goal = Center(next);
        }
    }
}
