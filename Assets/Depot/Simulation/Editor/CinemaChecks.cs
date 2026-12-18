using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public static partial class SimulationChecks
    {
        static void CheckCinemaLayout(ShiftState s, ShiftState repeat, StationMap map)
        {
            Check(s.destinations == null && s.target == 2 && s.screens.Length == 2 &&
                s.development.Length == 2 && s.screens[0] != s.screens[1], "cinema fields");
            Check(s.bags[0].owner == -1 && Room(s.bags[0].pos) == 4, "film at entrance");
            for (int i = 1; i < BagCount; ++i) Check(s.bags[i].owner == -2, "one reel only");
            for (int i = 0; i < 2; ++i)
            {
                int room = s.screens[i];
                Check(room == repeat.screens[i] && (room == 3 || room == 6 || room == 9 || room == 12),
                    "seeded cinema screen");
                Check(map.CanStand(Center(room)) && map.Hops(15, room) < 16, "accessible screen");
            }
            Check(map.Hops(4, 15) == 5 && map.Hops(4, 8) == 1 && map.Hops(9, 10) == 1,
                "projection route through wide halls");
            Check(map.Hops(2, 6) > 1 && map.Hops(9, 13) > 1, "walls behind screens");
        }

        static void CheckCinema()
        {
            CheckCrosslight();
            CheckReel();
            CheckFrames();
            CheckProjectionist();
            CinemaJourney(8, false);
            CinemaJourney(6, true);
            Debug.Log("DEPOT_CINEMA_OK 256 layouts, film, two exposures, gaze, solo, express");
        }

        static void CheckCrosslight()
        {
            var shift = NewContract(Contract.Cinema);
            var s = shift.State;
            var a = s.crew[0];
            a.lamp = false;
            UseAt(shift, Center(4));
            shift.Join(1);
            var b = s.crew[1];
            a.pos = Center(6);
            b.pos = Center(2);
            var input = new Intent[4];
            shift.Tick(.2f, input);
            Check(s.exposure == 0, "film protected by screen wall");
            b.pos = Center(7);
            shift.Tick(.2f, input);
            Check(s.exposure == 0, "film outside the beam");
            input[1].yaw = -90;
            shift.Tick(1, input);
            Check(Mathf.Abs(s.exposure - .2f) < .001f, "another worker's lamp exposes film");
            b.pos = a.pos + Vector3.forward;
            input[0].use = input[1].use = true;
            shift.Tick(Frame, input);
            Check(b.carrying == 0 && s.exposure > .2f, "warm film passed once");
            shift.Leave(1);
            Check(s.bags[0].owner == -1 && s.bags[0].ring > 0, "film drops on disconnect");
            UseAt(shift, a.pos);
            Check(a.carrying == 0 && s.exposure > 0, "recover warm film");
            shift.Tick(.7f, new Intent[4]);
            Check(s.exposure == 0, "film cools in the dark");
        }

        static void CheckReel()
        {
            var shift = NewContract(Contract.Cinema);
            var s = shift.State;
            var p = s.crew[0];
            p.lamp = false;
            UseAt(shift, Center(4));
            UseAt(shift, Desk + Vector3.forward);
            Check(p.carrying == 0 && s.delivered == 0 && !s.projecting, "wrong desk refuses film");
            var keys = new Intent[4];
            keys[0].flash = true;
            shift.Tick(4.98f, keys);
            Check(p.carrying == 0 && s.exposure > .99f && s.bursts == 0, "film survives briefly");
            shift.Tick(Frame, new Intent[4]);
            Check(s.bursts == 1 && p.carrying == -1 && s.bags[0].owner == -1 && s.bags[0].ring > 0,
                "exposed reel falls and rings");
            keys[0].use = true;
            shift.Tick(Frame, keys);
            Check(p.carrying == 0 && !p.lamp, "recover with F and E");
            UseAt(shift, Center(15));
            Check(s.projecting && s.exposure == 0 && s.bags[0].owner == -2 && p.carrying == -1 &&
                s.delivered == 0 && !s.ReadyToLeave, "projector still needs both images");
        }

        static void CheckFrames()
        {
            var shift = NewContract(Contract.Cinema, 8);
            var s = shift.State;
            var p = s.crew[0];
            var idle = new Intent[4];
            s.monsters[0].pos = Center(15);
            p.pos = Center(s.screens[0]);
            shift.Tick(.6f, idle);
            Check(s.development[0] == 0, "no early image");
            UseAt(shift, Center(4));
            UseAt(shift, Center(15));
            shift.Join(1);
            var b = s.crew[1];
            p.pos = b.pos = Center(s.screens[0]);
            shift.Tick(.75f, idle);
            Check(Mathf.Abs(s.development[0] - .5f) < .001f, "two lamps at one screen");
            p.lamp = b.lamp = false;
            shift.Tick(Frame, idle);
            Check(s.development[0] == 0, "interrupted image");
            p.lamp = b.lamp = true;
            p.pos = b.pos = Center(s.screens[0]) + Vector3.right * 2.1f;
            shift.Tick(Frame, idle);
            Check(s.development[0] == 0, "out of development range");
            p.pos = Center(s.screens[0]);
            b.pos = Center(s.screens[1]);
            shift.Tick(1.48f, idle);
            Check(s.delivered == 0, "hold light for 1.5 seconds");
            shift.Tick(Frame, idle);
            Check(s.ReadyToLeave && s.delivered == 2 && s.development[0] == 1 && s.development[1] == 1,
                "two images developed in parallel");
            shift.Tick(.1f, idle);
            Check(s.delivered == 2, "do not duplicate developed images");
        }

        static void CheckProjectionist()
        {
            var shift = NewContract(Contract.Cinema);
            var s = shift.State;
            var p = s.crew[0];
            var visitor = s.monsters[1];
            var start = visitor.pos;
            var keys = new Intent[4];
            p.pos = Center(4);
            p.lamp = false;
            shift.Tick(.3f, keys);
            Check(!visitor.hunting && visitor.pos == start, "gaze without light");
            keys[0].yaw = 180;
            shift.Tick(.25f, keys);
            Check(visitor.hunting && visitor.pos != start, "projectionist sees a turned back");
            shift.Join(1);
            s.crew[1].pos = p.pos;
            s.crew[1].lamp = false;
            start = visitor.pos;
            shift.Tick(.3f, keys);
            Check(!visitor.hunting && visitor.pos == start && p.hp == 3, "escort's gaze stops the attack");
        }

        static void CinemaJourney(int seed, bool express)
        {
            var shift = new Shift(seed, contract: Contract.Cinema, express: express);
            shift.Join(0);
            var s = shift.State;
            var p = s.crew[0];
            var use = new Intent[4];
            use[0].use = true;
            var idle = new Intent[4];
            void Travel(int destination)
            {
                foreach (int i in Route(s, Room(p.pos), destination)) Walk(shift, Center(i));
            }
            Walk(shift, Center(0));
            Travel(4);
            use[0].flash = true;
            shift.Tick(Frame, use);
            Travel(15);
            use[0].flash = false;
            shift.Tick(Frame, use);
            Check(s.projecting && s.bursts == 0, "delivered dark reel");
            var lamp = new Intent[4];
            lamp[0].flash = true;
            shift.Tick(Frame, lamp);
            foreach (int screen in s.screens)
            {
                Travel(screen);
                shift.Tick(1.6f, idle);
            }
            Travel(0);
            Walk(shift, Desk + 1.5f * Vector3.forward);
            shift.Tick(Frame, use);
            Check(s.Boarded(0) && s.delivered == 2, "cinema route");
        }
    }
}
