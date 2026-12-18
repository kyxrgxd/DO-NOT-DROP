using System.Collections.Generic;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Only the host needs the actual paths. The snapshot carries boat positions,
    // current destination halls and a bit for each boat still in motion.
    internal sealed class Ferry
    {
        internal const float Quiet = 18, Surge = 6;
        const float Speed = 3.8f;
        readonly ShiftState state;
        readonly StationMap map;
        readonly Queue<Vector3>[] routes = { new Queue<Vector3>(6), new Queue<Vector3>(6) };
        int horns;

        internal Ferry(ShiftState state, StationMap map)
        {
            this.state = state;
            this.map = map;
        }

        internal bool Call(int slot)
        {
            int room = Room(state.crew[slot].pos);
            for (int i = 0; i < routes.Length; ++i)
                if (state.bags[i].owner == -1 && map.Hops(Room(state.bags[i].pos), room) <= 2)
                {
                    horns |= 1 << slot;
                    return true;
                }
            return false;
        }

        // A later call can redirect a moving boat. If two people call on the
        // same step, the closest signal wins separately for each boat.
        int Caller(Vector3 from)
        {
            int chosen = -1;
            float best = float.PositiveInfinity;
            for (int slot = 0; slot < state.crew.Length; ++slot)
            {
                if ((horns & 1 << slot) == 0) continue;
                var pos = state.crew[slot].pos;
                int hops = map.Hops(Room(from), Room(pos));
                if (hops > 2) continue;
                float cost = hops * Size + Vector3.Distance(pos, from);
                if (cost >= best) continue;
                best = cost;
                chosen = slot;
            }
            return chosen;
        }

        internal void Tick(float dt)
        {
            if (state.tide > 0)
            {
                state.tide -= dt;
                if (state.tide <= 0) state.tide = -Surge - state.tide;
            }
            else
            {
                state.tide += dt;
                if (state.tide >= 0) state.tide = Quiet - state.tide;
            }
            for (int i = 0; i < routes.Length; ++i)
            {
                var bag = state.bags[i];
                if (bag.owner != -1) continue;
                int slot = horns == 0 ? -1 : Caller(bag.pos);
                if (slot != -1) Plot(i, bag.pos, state.crew[slot].pos);
                if ((state.sailing & 1 << i) == 0) continue;
                var route = routes[i];
                Vector3 goal = route.Peek();
                bag.pos = Vector3.MoveTowards(bag.pos, goal, Speed * dt);
                if (bag.pos == goal) route.Dequeue();
                if (state.destinations[i] == 0 && Room(bag.pos) == 0)
                {
                    route.Clear();
                    bag.owner = -2;
                    state.delivered++;
                }
                if (route.Count > 0) continue;
                state.sailing &= ~(1 << i);
                state.destinations[i] = -1;
            }
            horns = 0;
        }

        void Plot(int index, Vector3 start, Vector3 horn)
        {
            var route = routes[index];
            route.Clear();
            int room = Room(start), target = Room(horn);
            // The closed lock cuts this order short. Opening it does not
            // revive an old whistle, even if the boat is still approaching.
            if (index == 1 && target == 0 && !state.sluiceOpen)
            {
                target = map.Hops(room, 0) == 1 ? room : map.NextRoom(room, 0);
                horn = Center(target);
            }
            state.destinations[index] = target;
            state.sailing |= 1 << index;
            if (room == target && map.Clear(start, horn, .34f))
            {
                route.Enqueue(horn);
                return;
            }

            // Every hall has two clear axes. Reverse the last approach when
            // called from behind a locker, then follow the shortest open route.
            if (Approach(start, out var bend)) route.Enqueue(bend);
            route.Enqueue(Center(room));
            while (room != target)
            {
                room = map.NextRoom(room, target);
                route.Enqueue(Center(room));
            }
            // When the caller is squeezed behind several props, wait at the
            // first clear landing instead of pushing forever against furniture.
            if (map.Clear(Center(target), horn, .34f)) route.Enqueue(horn);
            else if (Approach(horn, out bend))
            {
                route.Enqueue(bend);
                route.Enqueue(horn);
            }
        }

        bool Approach(Vector3 point, out Vector3 bend)
        {
            int room = Room(point);
            var center = Center(room);
            bool Clear(Vector3 corner) => Room(corner) == room && map.CanStand(corner) &&
                map.Clear(center, corner, .34f) && map.Clear(corner, point, .34f);
            bend = default;
            if (map.Clear(center, point, .34f)) return false;
            bend = new Vector3(center.x, 0, point.z);
            if (Clear(bend)) return true;
            bend = new Vector3(point.x, 0, center.z);
            if (Clear(bend)) return true;
            foreach (var item in StationMap.Halls[room].fixtures)
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        bend = center + new Vector3(item.x + x * (item.halfX + .4f), 0,
                            item.z + z * (item.halfZ + .4f));
                        if (Clear(bend)) return true;
                    }
            return false;
        }
    }

    public sealed partial class Shift
    {
        readonly Ferry ferry;

        string Sluice(Worker p, bool execute)
        {
            var wheel = Center(State.sluice);
            if (State.sluiceOpen || (p.pos - wheel).sqrMagnitude > 4 || !map.Clear(p.pos, wheel)) return "";
            if (execute)
            {
                State.sluiceOpen = true;
                if (State.tide > 0) State.tide = 3;
                Announce("Шлюз открыт! Мятного можно звать в 00");
            }
            return "E  Открыть шлюз";
        }

        void CallBoats(int slot, Worker p)
        {
            if (State.ReadyToLeave) return;
            if (!ferry.Call(slot)) Tell(p, "Утята дальше двух переходов");
            else if (!State.sluiceOpen && Room(p.pos) == 0 && map.Hops(Room(State.bags[1].pos), 0) <= 2)
                Tell(p, $"Мятный ждёт. Открой шлюз в {State.sluice:00} и позови снова");
        }

        void Sail(float dt)
        {
            int before = State.delivered;
            ferry.Tick(dt);
            if (before == State.delivered) return;
            Announce(State.ReadyToLeave ? "Оба у стойки! Отправьте поезд" : "Утёнок у стойки. Остался второй");
        }
    }
}
