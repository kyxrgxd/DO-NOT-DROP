using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    internal static class ReturnRoute
    {
        // The two outside platforms lead all the way from 00 to 15. Inside,
        // one branch bends back on itself, with the switch at the bend.
        // Keeping both approaches on the same side costs two extra crossings.
        internal static void Carve(int[] doors, System.Random rng)
        {
            void Link(int a, int b)
            {
                if (b < a) (a, b) = (b, a);
                int side = b - a == Width ? 0 : 1;
                doors[a] |= 1 << side;
                doors[b] |= 4 << side;
            }

            for (int i = 0; i < 3; i++)
            {
                Link(i, i + 1);
                Link(12 + i, 13 + i);
                Link(i * Width, (i + 1) * Width);
                Link(i * Width + 3, (i + 1) * Width + 3);
            }

            int bend = rng.Next(2) == 0 ? 6 : 9;
            bool outward = rng.Next(2) == 0;
            Link(bend, outward ? 10 : 5);
            Link(bend, bend == 6 ? (outward ? 7 : 2) : (outward ? 13 : 8));

            int through = 15 - bend;
            Link(5, through);
            Link(10, through);
            Link(5, rng.Next(2) == 0 ? 1 : 4);
            Link(10, rng.Next(2) == 0 ? 11 : 14);
            int exits = rng.Next(1, 4);
            if ((exits & 1) != 0) Link(through, through == 6 ? 2 : 8);
            if ((exits & 2) != 0) Link(through, through == 6 ? 7 : 13);
        }

        // Hall 06 links to both 05 and 10 only when it is the through line.
        internal static int Junction(int[] doors) => (doors[6] & 9) == 9 ? 9 : 6;
    }

    public sealed partial class Shift
    {
        // Resolve simultaneous presses against the same set of available actions.
        bool caseUnlocked, switchAvailable;

        string ReturnAction(Worker p, bool execute)
        {
            int room = Room(p.pos);
            if (room != 3 && room != 12 && room != 15 && room != State.junction) return null;
            var center = Center(room);
            if ((p.pos - center).sqrMagnitude > 4 || !map.Clear(p.pos, center)) return null;
            int bit = room == 3 ? 1 : room == 12 ? 2 : 0;
            if (bit != 0 && (State.signals & bit) == 0)
            {
                if (execute)
                {
                    State.signals |= bit;
                    visitors.Ring(room);
                    Announce(State.signals == 3 ? "Замки открыты. Чемодан отца в 15" :
                        room == 3 ? "Остался семафор 12" : "Остался семафор 03");
                }
                return "E  Открыть семафор";
            }
            if (room == 15 && !(execute ? caseUnlocked : State.signals == 3))
            {
                if (execute && State.signals != 3) Tell(p, State.signals == 0 ? "Открой семафоры 03 и 12" :
                    State.signals == 1 ? "Открой семафор 12" : "Открой семафор 03");
                return "E  Проверить замки";
            }
            if (room != State.junction || State.homebound) return null;
            if (!(execute ? switchAvailable : State.returning && State.lastCall <= 0))
            {
                if (execute && !State.returning) Tell(p, "Сначала заберите чемодан из 15");
                else if (execute && State.lastCall > 0) Tell(p, "Сначала задержите поезд в 00");
                return "E  Проверить стрелку";
            }
            if (execute)
            {
                State.homebound = true;
                visitors.Ring(room);
                Announce("Путь домой открыт! Все на перрон 00");
            }
            return "E  Перевести стрелку домой";
        }

        // The melody in Lida's letter is a real sound for the listener. It
        // marks a room once, never a continuously tracked carrier position.
        internal const float TunePeriod = 12f;

        void CaseTune(float dt)
        {
            if (!State.returning || State.homebound || State.bags[0].owner < 0) return;
            int room = Room(State.crew[State.bags[0].owner].pos);
            if (room == 0) return;
            State.nextChime = Mathf.Max(0, State.nextChime - dt);
            if (State.nextChime > 0) return;
            State.nextChime = TunePeriod;
            State.chimes++;
            visitors.Ring(room);
        }

        void TakeCase()
        {
            State.returning = true;
            State.nextChime = 0;
            int team = 0;
            foreach (var mate in State.crew) if (mate.active) team++;
            State.seconds = Mathf.Min(State.seconds, State.express ? 60 : team == 1 ? 105 : 85);
            Announce($"Поезд уходит! В 00 или через стрелку {State.junction:00} домой");
        }
    }
}
