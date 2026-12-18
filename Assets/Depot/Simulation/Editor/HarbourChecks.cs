using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public static partial class SimulationChecks
    {
        static void CheckHarbourLayout(ShiftState s, ShiftState repeat, StationMap map)
        {
            int pier = Room(s.bags[1].pos);
            Check(s.screens == null && s.development == null && s.target == 2 &&
                s.destinations.Length == 2 && s.destinations[0] == -1 && s.destinations[1] == -1, "harbour fields");
            Check(s.bags[0].owner == -1 && Room(s.bags[0].pos) == 4 && s.bags[1].owner == -1 &&
                s.bags[1].pos == repeat.bags[1].pos && s.sluice == repeat.sluice, "seeded piers");
            Check((pier == 11 && s.sluice == 12) || (pier == 14 && s.sluice == 3), "opposite shore");
            for (int i = 2; i < BagCount; ++i) Check(s.bags[i].owner == -2, "two boats only");
            Check(map.Hops(0, s.sluice) == 3 && map.CanStand(Center(s.sluice)) &&
                map.Hops(4, 8) == 1 && map.Hops(9, 10) == 1, "pier crossings");
            Check(map.Hops(pier, 9) == 2 && map.Hops(9, 5) == 1 && map.Hops(5, 0) == 2, "whistle relay");

            // Exercise the real path planner on every seed, independent of AI.
            var ferry = new Ferry(s, map);
            s.sluiceOpen = true;
            foreach (int hall in new[] { 0, 9, 5, 0 })
            {
                s.crew[0].pos = Center(hall);
                Check(ferry.Call(0), "unanswered ferry signal");
                SailUntilStill(ferry, s, map);
            }
            Check(s.delivered == 2 && s.ReadyToLeave, "both boats reach 00");
        }

        static void SailUntilStill(Ferry ferry, ShiftState s, StationMap map)
        {
            for (int step = 0; step < 100; ++step)
            {
                Vector3 first = s.bags[0].pos, second = s.bags[1].pos;
                ferry.Tick(.1f);
                Check(Vector3.Distance(first, s.bags[0].pos) <= .381f &&
                    Vector3.Distance(second, s.bags[1].pos) <= .381f, "continuous movement");
                Check(map.CanStand(s.bags[0].pos) && map.CanStand(s.bags[1].pos), "boat against wall");
                if (s.sailing == 0) return;
            }
            Check(false, "boat stuck");
        }

        static void CheckHarbour()
        {
            CheckSluice();
            CheckRecall();
            CheckMooring();
            CheckTide();
            CheckDiver();
            HarbourJourney(6, false);
            HarbourJourney(13, true);
            Debug.Log("DEPOT_HARBOUR_OK 256 layouts and relays, sluice, recall, tide, diver, solo, express");
        }

        static void CheckSluice()
        {
            var shift = NewContract(Contract.Harbour, 6);
            shift.Join(1);
            var s = shift.State;
            var mate = s.crew[1];
            var keys = new Intent[4];
            keys[0].honk = true;
            s.bags[1].pos = Center(5);
            shift.Tick(Frame, keys);
            Check(s.sailing == 3 && s.destinations[0] == 0 && s.destinations[1] != 0, "locked mint boat");
            shift.Tick(3.5f, new Intent[4]);
            Check(s.delivered == 1 && !s.ReadyToLeave && s.sailing == 0 && s.bags[0].owner == -2 &&
                s.bags[1].owner == -1 && Room(s.bags[1].pos) != 0, "only yellow docked");
            mate.pos = Center(s.sluice) - Vector3.right * 2.1f;
            keys[0] = default;
            keys[1].use = true;
            shift.Tick(Frame, keys);
            Check(!s.sluiceOpen, "wheel reach");
            mate.pos = Center(s.sluice);
            shift.Tick(Frame, keys);
            Check(s.sluiceOpen && s.tide > 2.9f && s.tide <= 3 && s.sailing == 0,
                "teammate opens sluice, new horn required");
            shift.Tick(.5f, keys);
            Check(s.tide < 2.5f, "wheel cannot restart warning");
            keys[0].honk = true;
            keys[1] = default;
            shift.Tick(2, keys);
            Check(s.delivered == 2 && s.sailing == 0 && s.destinations[1] == -1, "mint boat docked");
            mate.pos = Center(0);
            UseAt(shift, Desk + Vector3.forward);
            Check(s.Boarded(0) && s.Boarded(1), "team on board");
        }

        static void CheckRecall()
        {
            var shift = NewContract(Contract.Harbour, 6);
            shift.Join(1);
            var s = shift.State;
            var p = s.crew[0];
            var b = s.crew[1];
            UseAt(shift, s.bags[0].pos);
            Check(p.carrying == -1 && s.bags[0].owner == -1, "no lifting a boat");
            p.pos = Center(9);
            b.pos = Center(10);
            var keys = new Intent[4];
            keys[0].honk = true;
            shift.Tick(Frame, keys);
            Check(s.sailing == 3 && s.destinations[0] == 9 && s.destinations[1] == 9 &&
                s.monsters[0].hunting, "horn reaches both boats and listener");
            p.pos = Center(0);
            keys[1].honk = true;
            shift.Tick(Frame, keys);
            Check(s.destinations[0] == 9 && s.destinations[1] == 10, "new caller and horn cooldown");
            shift.Leave(1);
            shift.Tick(6, new Intent[4]);
            Check(s.sailing == 0 && s.bags[0].pos == Center(9) && s.bags[1].pos == Center(10),
                "boat remembers position after disconnect");

            shift.Join(1);
            p.pos = Center(5);
            s.crew[1].pos = Center(11);
            shift.Tick(Frame, keys);
            Check(s.destinations[0] == 5 && s.destinations[1] == 11, "simultaneous nearby callers");
        }

        static void CheckMooring()
        {
            var s = NewContract(Contract.Harbour, 6).State;
            var map = new StationMap(new int[16], new System.Random(s.seed), s.contract);
            var ferry = new Ferry(s, map);
            // Find an actual blind corner within calling range of both the
            // yellow boat and the platform. Either side may have been edited.
            foreach (int i in new[] { 4, 5, 8, 1 })
            for (int axis = 0; axis < 2; axis++)
            for (float x = -4; x < 4; x += .125f)
            for (float z = -4; z < 4; z += .125f)
            {
                if (map.Hops(4,i) > 2 || map.Hops(i,0) > 2) continue;
                var center = Center(i);
                var horn = center + new Vector3(x, 0, z);
                var bend = center + (axis == 0 ? Vector3.forward*z : Vector3.right*x);
                if (!map.CanStand(horn) || map.Clear(center, horn, .34f) ||
                    !map.CanStand(bend) || !map.Clear(center, bend, .34f) || !map.Clear(bend, horn, .34f)) continue;
                s.crew[0].pos = horn;
                Check(ferry.Call(0), "moor at corner");
                SailUntilStill(ferry, s, map);
                Check(s.bags[0].pos == horn, "approach around furniture");
                s.crew[0].pos = Center(0);
                Check(ferry.Call(0), "recall around furniture");
                SailUntilStill(ferry, s, map);
                Check(s.delivered == 1, "dock after detour");
                return;
            }
            Check(false, "missing furniture test point");
        }

        static void CheckTide()
        {
            var shift = NewContract(Contract.Harbour, 6);
            var s = shift.State;
            var idle = new Intent[4];
            Check(s.tide == 18, "low tide");
            shift.Tick(15.1f, idle);
            Check(s.tide > 2.8f && s.tide <= 3, "three-second warning");
            shift.Tick(3, idle);
            Check(s.tide > -6 && s.tide < -5.8f, "six seconds of high tide");
            UseAt(shift, Center(s.sluice));
            Check(s.sluiceOpen && s.tide < -5.8f, "opening during flood does not cancel it");
            s.crew[0].pos = Center(0);
            shift.Tick(6, idle);
            Check(s.tide > 17.8f && s.tide < 18, "tide repeats every 24 seconds");
        }

        static void CheckDiver()
        {
            var shift = NewContract(Contract.Harbour);
            shift.Join(1);
            var s = shift.State;
            var p = s.crew[0];
            var b = s.crew[1];
            var diver = s.monsters[1];
            p.pos = diver.pos;
            s.monsters[0].pos = Center(15);
            var keys = new Intent[4];
            keys[0].forward = 1;
            shift.Tick(.6f, keys);
            Check(!diver.hunting && p.hp == 3, "safe at low tide");
            s.tide = -5;
            shift.Tick(.15f, keys);
            Check(diver.hunting, "moving in water");
            keys[0] = new Intent { honk = true };
            p.pos = diver.pos;
            shift.Tick(.2f, keys);
            Check(!diver.hunting && p.hp == 3, "stationary horn makes no wake");
            b.pos = diver.pos - Vector3.forward * 2;
            keys[0] = default;
            keys[1].forward = 1;
            shift.Tick(.55f, keys);
            Check(p.hp == 3 && b.hp == 2, "only moving worker at risk");
        }

        // No shortcuts or teleports. The express run waits out the surge,
        // the regular run crosses it while the diver is on the other bank.
        static void HarbourJourney(int seed, bool express)
        {
            var shift = new Shift(seed, contract: Contract.Harbour, express: express);
            shift.Join(0);
            var s = shift.State;
            var p = s.crew[0];
            var horn = new Intent[4];
            horn[0].honk = true;
            var use = new Intent[4];
            use[0].use = true;
            var idle = new Intent[4];
            shift.Tick(Frame, horn);
            Walk(shift, Center(0));
            foreach (int i in Route(s, 0, s.sluice)) Walk(shift, Center(i));
            shift.Tick(Frame, use);
            if (express) shift.Tick(9.1f, idle);
            foreach (int i in Route(s, s.sluice, 9)) Walk(shift, Center(i));
            shift.Tick(Frame, horn);
            Walk(shift, Center(5));
            shift.Tick(Frame, horn);
            Walk(shift, Center(1));
            Walk(shift, Center(0));
            shift.Tick(Frame, horn);
            Walk(shift, Desk + 1.5f * Vector3.forward);
            for (int step = 0; step < 240 && !s.ReadyToLeave; ++step) shift.Tick(Frame, idle);
            shift.Tick(Frame, use);
            Check(s.Boarded(0) && s.delivered == 2 && p.carrying == -1, "harbour route");
        }
    }
}
