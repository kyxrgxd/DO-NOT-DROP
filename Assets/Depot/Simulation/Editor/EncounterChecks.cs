using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public static partial class SimulationChecks
    {
        // FieldNotes' projection for these level, walking views: 72° vertical,
        // 16:9, 2.5% safe border, 1.62 m eye. No camera or renderer in the host.
        static bool InFrame(StationMap map, Worker p, Visitor visitor, int id)
        {
            Vector3 delta = visitor.pos - p.pos;
            Vector3 forward = Shift.Facing(p.yaw);
            float depth = Vector3.Dot(delta, forward);
            if (depth <= 0 || depth >= (p.lamp ? 12 : 7)) return false;
            float halfHeight = depth * Mathf.Tan(36 * Mathf.Deg2Rad) * .95f;
            return Mathf.Abs(PassengerRules.Height(id) - 1.62f) < halfHeight &&
                Mathf.Abs(delta.x * forward.z - delta.z * forward.x) < halfHeight * (16f / 9) &&
                map.Clear(p.pos, visitor.pos);
        }

        sealed class Observation
        {
            readonly float[] exposure = new float[2];
            public int seen;

            public void Sample(StationMap map, ShiftState state, Worker p)
            {
                for (int i = 0; i < exposure.Length; ++i)
                {
                    if ((seen & 1 << i) != 0) continue;
                    exposure[i] = InFrame(map, p, state.monsters[i], PassengerRules.Identity(state.contract, i)) ? exposure[i] + Frame : 0;
                    if (exposure[i] >= .12f) seen |= 1 << i;
                }
            }
        }

        static void CheckEncounters()
        {
            CheckVisitorResponses();
            CheckResidents();
            const int trials = 256;
            foreach (var job in new[] { Contract.Baggage, Contract.Call, Contract.Living })
            {
                int first = 0, later = 0, both = 0;
                for (int seed = 0; seed < trials; ++seed)
                {
                    var map = new StationMap(new int[16], new System.Random(seed), job);
                    int shared = CheckFirstView(seed, job, map);
                    if (shared != 0) ++first;
                    int second = SecondTrip(seed, job, map);
                    if (second != 0) ++later;
                    if ((shared | second) == 3) ++both;
                }
                Debug.Log($"ENCOUNTERS {job} / {trials} seeds: all four walking forward at 2.4–2.9s {first}, " +
                    $"solo second trip {later}, both identities across the two tests {both}");
                Check(first == trials, "opening visitor missing from a worker's view");
                Check(later >= trials / 2 && both > 0, "missing patrols after the first delivery");
            }
        }

        static int CheckFirstView(int seed, Contract job, StationMap map)
        {
            var shift = new Shift(seed, contract: job);
            var s = shift.State;
            var inputs = new Intent[4];
            var views = new Observation[4];
            for (int i = 0; i < inputs.Length; ++i)
            {
                shift.Join(i);
                views[i] = new Observation();
                inputs[i].forward = 1;
            }
            for (int tick = 1; tick <= 87; ++tick)
            {
                shift.Tick(Frame, inputs);
                if (tick < 72) continue;
                for (int i = 0; i < views.Length; ++i) views[i].Sample(map, s, s.crew[i]);
            }
            int shared = 3;
            for (int i = 0; i < views.Length; ++i)
            {
                Check(Room(s.crew[i].pos) == 4 && s.crew[i].hp == 3, "unsafe or blocked first passage");
                shared &= views[i].seen;
            }
            return shared;
        }

        static int SecondTrip(int seed, Contract job, StationMap map)
        {
            var shift = NewContract(job, seed);
            var s = shift.State;
            var p = s.crew[0];
            var press = new Intent[4];
            press[0].use = true;
            Walk(shift, Center(0));
            Walk(shift, Center(4));
            shift.Tick(Frame, press);
            if (job == Contract.Call)
            {
                Walk(shift, Approach(LinePhones.CallerRoom));
                shift.Tick(Frame, press);
                Walk(shift, Center(4));
            }
            Walk(shift, Center(0));
            Walk(shift, Desk + Vector3.forward * 1.5f);
            shift.Tick(Frame, press);
            Check(s.delivered == 1 && p.hp == 3, $"first quiet delivery interrupted {job}/{seed} hp={p.hp} delivered={s.delivered} pos={p.pos}");

            var sight = new Observation();
            var input = new Intent[4];
            void Travel(int room)
            {
                for (int tick = 0; tick < 180 && s.phase == Phase.Playing; ++tick)
                {
                    Vector3 delta = Center(room) - p.pos;
                    if (delta.magnitude < .12f) return;
                    input[0] = new Intent { forward = 1, yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg,
                        soothe = p.carrying == LivingBag && s.temper >= .62f };
                    shift.Tick(Frame, input);
                    if (s.phase == Phase.Playing) sight.Sample(map, s, p);
                }
                Check(s.phase != Phase.Playing, "blocked on quiet trip");
            }

            int target = Room(s.bags[job == Contract.Living ? LivingBag : 1].pos);
            Travel(0);
            foreach (int i in Route(s, 0, target)) Travel(i);
            shift.Tick(Frame, press);
            foreach (int i in Route(s, target, 0)) Travel(i);
            return sight.seen;
        }

        static void CheckResidents()
        {
            var empty = new Intent[4];
            var shift = NewContract(Contract.Baggage);
            var s = shift.State;
            s.crew[0].lamp = false;
            s.crew[0].pos = Center(4) - Vector3.forward * 3;
            s.monsters[1].pos = Center(4) + Vector3.forward * 3.5f;
            shift.Tick(1.33f, empty);
            Check(s.monsters[1].hunting, "missing clock lunge");
            shift.Tick(.28f, empty);
            var position = s.monsters[1].pos;
            shift.Tick(.17f, empty);
            Check(!s.monsters[1].hunting && s.monsters[1].pos == position, "missing clock pause");
            shift.Tick(.38f, empty);
            Check(s.monsters[1].hunting, "clock did not resume");

            shift = NewContract(Contract.Call);
            s = shift.State;
            UseAt(shift, Approach(LinePhones.CallerRoom));
            s.crew[0].pos = Center(0);
            shift.Tick(2, empty);
            Check(!s.monsters[0].hunting, "no delay before tracing a call");
            shift.Tick(1, empty);
            Check(s.monsters[0].hunting, "empty handset should be traced");

            shift = NewContract(Contract.Living);
            s = shift.State;
            s.bags[LivingBag].owner = 0;
            s.crew[0].carrying = LivingBag;
            s.crew[0].pos = Center(5);
            s.monsters[1].pos = Center(8);
            s.temper = .58f;
            shift.Tick(.5f, empty);
            Check(s.monsters[1].hunting, "orderly missed pulse beyond corner");
            shift = NewContract(Contract.Living);
            s = shift.State;
            s.bags[LivingBag].owner = 0;
            s.crew[0].carrying = LivingBag;
            s.crew[0].pos = Center(5);
            s.monsters[1].pos = Center(8);
            s.temper = .58f;
            empty[0].soothe = true;
            shift.Tick(.5f, empty);
            Check(!s.monsters[1].hunting, "rocking did not suppress pulse");
        }

        static void CheckVisitorResponses()
        {
            var shift = NewContract(Contract.Call);
            var s = shift.State;
            var p = s.crew[0];
            var keys = new Intent[4];
            var map = new StationMap(new int[16], new System.Random(s.seed), s.contract);
            p.pos = Center(4);
            s.monsters[1].pos = Center(8);
            shift.Tick(Frame, keys);
            Check(!s.monsters[1].hunting && !InFrame(map, p, s.monsters[1], 1), "visitor through a closed door");
            Check(!s.monsters[0].hunting, "patrol treated silence as a sound");
            keys[0].honk = true;
            shift.Tick(Frame, keys);
            Check(s.monsters[0].hunting, "opening patrol ignored a horn");
            keys[0] = new Intent { forward = -1, flash = true };
            shift.Tick(2, keys);
            keys[0] = default;
            for (int tick = 0; tick < 600; ++tick)
            {
                Vector3 a = s.monsters[0].pos, b = s.monsters[1].pos;
                shift.Tick(Frame, keys);
                Check((a - s.monsters[0].pos).magnitude <= 4.11f * Frame &&
                    (b - s.monsters[1].pos).magnitude <= 3.66f * Frame, "patrol teleported");
                foreach (var visitor in s.monsters)
                    Check(Room(visitor.pos) != 0, "visitor entered the safe room");
            }
            Check(p.hp == 3 && Room(p.pos) == 0, "unsafe return");

            shift = NewContract(Contract.Living);
            s = shift.State;
            shift.Join(1);
            s.crew[0].pos = s.crew[1].pos = Center(4);
            keys[0].flash = true;
            var start = s.monsters[1].pos;
            shift.Tick(.9f, keys);
            Check(s.monsters[1].pos == start && !s.monsters[1].hunting, "teammate beam failed");
            keys[0] = default;
            keys[1].flash = true;
            shift.Tick(1, keys);
            Check(!s.monsters[1].hunting && s.monsters[1].pos != start, "no respite after sustained light");
            shift = NewContract(Contract.Living);
            shift.State.crew[0].pos = Center(4);
            keys[0].flash = true;
            shift.Tick(1.5f, keys);
            Check(shift.State.crew[0].hp == 2, "stowaway harmless in darkness");
        }
    }
}
