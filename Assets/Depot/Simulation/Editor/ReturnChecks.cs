using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public static partial class SimulationChecks
    {
        static void CheckDepot(ShiftState s, ShiftState repeat, StationMap map)
        {
            Check(s.target == 1 && s.bags[0].owner == -1 && s.bags[0].pos == Center(15), "father's case");
            for (int i = 1; i < BagCount; ++i) Check(s.bags[i].owner == -2, "spare luggage in depot");
            Check(s.junction == repeat.junction && (s.junction == 6 || s.junction == 9), "junction seed");
            Check(s.doors[3] == 9 && s.doors[12] == 6 && s.doors[15] == 12, "escape at each corner");
            for (int i = 1; i < 16; ++i) Check(map.Hops(i, 15) < 16, "patrol path without office");
            Check(map.Hops(15, 0) == 6 && map.Hops(15, s.junction) + map.Hops(s.junction, 0) == 8,
                "two additional crossings to go home");
        }

        static void CheckReturn()
        {
            CheckLamplighter();
            CheckSwitch();
            CheckTune();
            CheckLateCase();
            CheckExpress();
            CheckJourney(9, false);
            CheckJourney(9, true);
            Debug.Log("DEPOT_RETURN_OK 256 layouts, two endings, crew, express, lamplighter");
        }

        static void CheckTune()
        {
            var shift = NewContract(Contract.Return);
            var s = shift.State;
            var p = s.crew[0];
            p.lamp = false;
            UseAt(shift, Center(3));
            UseAt(shift, Center(12));
            UseAt(shift, Center(15));
            Check(s.chimes == 1 && s.nextChime == Shift.TunePeriod, "melody starts on pickup");
            shift.Join(1);
            s.crew[1].pos = p.pos + Vector3.forward;
            s.nextChime = .01f;
            UseAt(shift, p.pos);
            Check(s.chimes == 1 && s.nextChime > 11 && s.bags[0].owner == 1, "handoff postpones tune");
            s.nextChime = .01f;
            s.monsters[0].pos = Center(15) + Vector3.right * 3;
            shift.Tick(Frame, new Intent[4]);
            Check(s.chimes == 2 && s.monsters[0].hunting, "melody provokes listener");
            s.nextChime = .01f;
            UseAt(shift, Center(s.junction));
            Check(s.homebound && s.chimes == 2, "points silence the melody");
        }

        static void CheckLateCase()
        {
            var shift = NewContract(Contract.Return);
            shift.Join(1);
            var s = shift.State;
            var p = s.crew[0];
            var b = s.crew[1];
            UseAt(shift, Center(12));
            UseAt(shift, Center(15));
            Check(p.carrying < 0 && !s.returning, "one signal cannot unlock the case");
            b.pos = Center(15);
            p.pos = Center(3);
            var pair = new Intent[4];
            pair[0].use = pair[1].use = true;
            shift.Tick(Frame, pair);
            Check(s.signals == 3 && !s.returning, "final switch cannot trigger a premature pickup");
            s.seconds = 37;
            p.pos = Center(15);
            shift.Tick(Frame, pair);
            Check(s.returning && s.seconds < 37 && p.carrying == 0 && b.carrying == -1, "late unique pickup");
            p.pos = Center(0);
            b.pos = Vector3.forward * 3.35f;
            pair[0] = new Intent { drop = true };
            pair[1] = new Intent { catchHeld = true, yaw = 180 };
            shift.Tick(.65f, pair);
            Check(s.caught == 1 && b.carrying == 0 && s.returning && s.seconds < 37, "intercept case in flight");
        }

        static void CheckLamplighter()
        {
            var shift = NewContract(Contract.Return);
            shift.Join(1);
            var s = shift.State;
            var lamp = s.monsters[1];
            var p = s.crew[0];
            lamp.pos = Center(15);
            p.pos = lamp.pos - Vector3.right * 2;
            s.crew[1].pos = lamp.pos - Vector3.forward * 3;
            var input = new Intent[4];
            shift.Tick(Frame, input);
            Check(lamp.hunting && lamp.pos.z < Center(15).z, "direct beam draws it off closer worker");
            input[1].flash = true;
            shift.Tick(Frame, input);
            Check(lamp.hunting && lamp.pos.x < Center(15).x, "remaining light draws it back");
            input[1] = default;
            input[0].flash = true;
            p.pos = lamp.pos;
            shift.Tick(Frame, input);
            Check(!lamp.hunting && p.hp == 3, "turning off a lamp avoids the hit");
            shift.Tick(Frame, input);
            Check(p.hp == 2, "relighting at arm's length");
        }

        static void CheckSwitch()
        {
            var shift = NewContract(Contract.Return);
            shift.Join(1);
            var s = shift.State;
            var a = s.crew[0];
            var b = s.crew[1];
            a.lamp = b.lamp = false;
            UseAt(shift, Center(15));
            UseAt(shift, Center(s.junction));
            UseAt(shift, Center(3) - Vector3.right * 2.1f);
            Check(!s.returning && !s.homebound && s.signals == 0, "locked case, junction, switch reach");
            s.monsters[0].pos = Center(12) + Vector3.right * 3;
            a.pos = Center(3);
            b.pos = Center(12);
            var pair = new Intent[4];
            pair[0].use = pair[1].use = true;
            shift.Tick(Frame, pair);
            Check(s.signals == 3 && s.monsters[0].hunting, "simultaneous signals audible");
            a.pos = Center(15);
            b.pos = Center(s.junction);
            shift.Tick(Frame, pair);
            Check(a.carrying == 0 && s.returning && !s.homebound && s.seconds == 85, "crew countdown");
            b.pos = a.pos + Vector3.forward;
            shift.Tick(Frame, pair);
            Check(b.carrying == 0 && a.carrying == -1, "handoff on return");
            b.pos = Center(s.junction);
            shift.Leave(1);
            UseAt(shift, Center(s.junction));
            Check(!s.homebound && a.carrying == 0 && s.seconds < 85, "recovery before switch, no timer reset");
            shift.Join(1);
            s.crew[1].pos = Center(s.junction);
            UseAt(shift, Desk + Vector3.forward);
            Check(s.ReadyToLeave && !s.homebound, "ordinary ending available");
            UseAt(shift, a.pos);
            var mate = new Intent[4];
            mate[1].use = true;
            shift.Tick(Frame, mate);
            Check(!s.homebound && s.lastCall > 0, "no rerouting after horn");
            shift.Tick(Frame, pair);
            Check(!s.homebound && s.lastCall == 0, "wait for recall");
            shift.Tick(Frame, mate);
            Check(s.homebound, "remote teammate changes destination after delivery");
            s.crew[1].pos = Center(0);
            UseAt(shift, a.pos);
            Check(s.Boarded(0) && s.Boarded(1) && s.homebound, "crew arrives home");
        }

        static void CheckExpress()
        {
            var shift = new Shift(9, contract: Contract.Return, express: true);
            shift.Join(0);
            shift.Join(1);
            var s = shift.State;
            var p = s.crew[0];
            Check(s.express && p.hp == 2 && s.crew[1].hp == 2, "express entry");
            p.hp = 1;
            p.pos = s.monsters[0].pos;
            shift.Tick(Frame, new Intent[4]);
            Check(p.down == 30, "extended knockdown");
            s.crew[1].pos = p.pos;
            var aid = new Intent[4];
            aid[1].use = true;
            shift.Tick(Frame, aid);
            Check(p.hp == 2 && p.down == 0, "express revival");
            UseAt(shift, Center(12));
            UseAt(shift, Center(3));
            UseAt(shift, Center(15));
            Check(s.seconds == 60, "express return");
        }

        // Full walking routes with visitors active. Use only inputs, including F.
        static void CheckJourney(int seed, bool home)
        {
            var shift = NewContract(Contract.Return, seed);
            var s = shift.State;
            var p = s.crew[0];
            var keys = new Intent[4];
            keys[0].flash = true;
            shift.Tick(Frame, keys);
            keys[0] = new Intent { use = true };
            void Travel(int destination)
            {
                foreach (int i in Route(s, Room(p.pos), destination)) Walk(shift, Center(i));
                if (destination != 0) shift.Tick(Frame, keys);
            }
            Walk(shift, Center(0));
            Travel(3);
            Travel(12);
            Travel(15);
            Check(s.returning && s.seconds == 105, "solo countdown");
            if (home) Travel(s.junction);
            Travel(0);
            Walk(shift, Desk + Vector3.forward * 1.5f);
            shift.Tick(Frame, keys);
            shift.Tick(Frame, keys);
            Check(s.Boarded(0) && s.homebound == home, "return route ending");
        }
    }
}
