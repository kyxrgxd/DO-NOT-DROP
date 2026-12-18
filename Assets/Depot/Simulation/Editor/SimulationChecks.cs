using System;
using System.Collections.Generic;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Host simulation with ECS hearing. No game scene, wall clock or network required.
    public static partial class SimulationChecks
    {
        const float Frame = 1f / 30;
        static readonly int[] Delta = { 4, 1, -4, -1 };

        static void Check(bool success, string reason)
        {
            if (!success) throw new InvalidOperationException("Shift check failed: " + reason);
        }

        static Shift Solo(int seed)
        {
            var shift = new Shift(seed);
            shift.Join(0);
            return shift;
        }

        public static void Run()
        {
            for (int seed = 0; seed < 256; ++seed)
            {
                CheckLayout(seed, Contract.Baggage);
                CheckLayout(seed, Contract.Call);
                CheckLayout(seed, Contract.Living);
                CheckLayout(seed, Contract.Return);
                CheckLayout(seed, Contract.Harbour);
                CheckLayout(seed, Contract.Cinema);
            }
            CheckHarbour();
            CheckCinema();
            CheckElapsed();
            CheckReturn();
            CheckEncounters();
            CheckParcel();
            CheckOperator();
            CheckContracts();
            CheckTransfer();
            CheckRules();
            CheckStamina();
            CheckGroupDeparture();
            CheckLastCall();
            CheckWin(7);
            CheckWin(19);
            CheckWin(40);
        }

        static void CheckLayout(int seed, Contract job)
        {
            var s = new Shift(seed, contract: job).State;
            var repeat = new Shift(seed, contract: job).State;
            var collision = new StationMap(new int[16], new System.Random(seed), job);
            Check(s.doors[0] == 3, "two platform exits");
            if (job == Contract.Return) CheckDepot(s, repeat, collision);
            else if (job == Contract.Harbour) CheckHarbourLayout(s, repeat, collision);
            else if (job == Contract.Cinema) CheckCinemaLayout(s, repeat, collision);
            else CheckBags(s, repeat, collision);
            int edges = 0;
            for (int room = 0; room < 16; ++room)
            {
                Check(s.doors[room] == repeat.doors[room], "layout seed");
                Route(s, 0, room);
                for (int d = 0; d < 4; ++d)
                {
                    if ((s.doors[room] & (1 << d)) == 0) continue;
                    int to = room + Delta[d];
                    Check(to >= 0 && to < 16 && (Center(room) - Center(to)).magnitude == Size, "outside grid");
                    Check((s.doors[to] & (1 << ((d + 2) % 4))) != 0, "one-way door");
                    Check(collision.Clear(Center(room), Center(to), .34f), "blocked door");
                    ++edges;
                }
            }
            Check(edges / 2 >= (job == Contract.Call ? 16 : 19), "not enough loops");
            if (job == Contract.Call) Check((s.doors[4] & 3) == 2, "apartment foyer");
            if (job == Contract.Living) Check((s.doors[4] & 3) == 3 && (s.doors[8] & 3) == 3, "ward spine");
        }

        static void CheckElapsed()
        {
            var shift = NewContract(Contract.Return);
            var s = shift.State;
            Check(s.elapsed == 0, "fresh clock");
            UseAt(shift, Center(3));
            UseAt(shift, Center(12));
            UseAt(shift, Center(15));
            Check(s.seconds == 105 && Mathf.Abs(s.elapsed - Frame * 3) < .00001f, "clock ignores timer cut");
            s.seconds = .02f;
            var idle = new Intent[4];
            shift.Tick(.5f, idle);
            shift.Tick(.5f, idle);
            Check(s.phase == Phase.Lost && Mathf.Abs(s.elapsed - Frame * 3 - .02f) < .00001f,
                "count only time before deadline");
        }

        static void CheckBags(ShiftState s, ShiftState repeat, StationMap collision)
        {
            var occupied = new HashSet<int>();
            Check(Room(s.bags[0].pos) == 4, "training route");
            for (int i = 0; i < s.bags.Length; ++i)
            {
                Check(s.bags[i].pos == repeat.bags[i].pos, "bag seed");
                int room = Room(s.bags[i].pos);
                Check(room != s.receiverRoom, "luggage beside the receiver");
                for (int j = 0; j < i; ++j)
                {
                    int other = Room(s.bags[j].pos);
                    int gap = Mathf.Abs(room % Width - other % Width) + Mathf.Abs(room / Width - other / Width);
                    Check(gap >= 2 && Vector3.Distance(s.bags[i].pos, s.bags[j].pos) > 11.6f,
                        "luggage too close");
                }
                Check(occupied.Add(room), "duplicate bag room");
                Check(collision.Clear(Center(Room(s.bags[i].pos)), s.bags[i].pos, .34f), "blocked luggage");
            }
        }

        static Stack<int> Route(ShiftState s, int start, int end)
        {
            var queue = new Queue<int>();
            var prev = new Dictionary<int, int> { { start, -1 } };
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                if (room == end)
                {
                    var result = new Stack<int>();
                    for (int x = end; x != start; x = prev[x]) result.Push(x);
                    return result;
                }
                for (int d = 0; d < 4; ++d)
                {
                    int to = room + Delta[d];
                    if ((s.doors[room] & (1 << d)) == 0 || prev.ContainsKey(to)) continue;
                    prev.Add(to, room);
                    queue.Enqueue(to);
                }
            }
            throw new InvalidOperationException("Unreachable room " + end + " seed " + s.seed);
        }

        static void Walk(Shift shift, Vector3 goal)
        {
            var inputs = new Intent[4];
            var player = shift.State.crew[0];
            int bag = player.carrying;
            for (int tick = 0; tick < 200; ++tick)
            {
                if (bag >= 0 && player.carrying == -1 && shift.State.bags[bag].owner == -1)
                {
                    inputs[0] = new Intent { use = true };
                    shift.Tick(Frame, inputs);
                    continue;
                }
                Vector3 dir = goal - player.pos;
                if (dir.magnitude < .12f) return;
                inputs[0] = new Intent
                {
                    forward = 1,
                    yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg,
                    soothe = player.carrying == LivingBag && shift.State.temper >= .62f
                };
                shift.Tick(Frame, inputs);
            }
            throw new InvalidOperationException("Walk blocked or shift lost. Seed " + shift.State.seed);
        }

        static void CheckWin(int seed, Contract contract = Contract.Baggage)
        {
            // End-to-end, including visitors. Only inputs, no direct state mutations.
            Shift shift = contract == Contract.Baggage ? Solo(seed) : NewContract(contract, seed);
            var s = shift.State;
            var use = new Intent[4];
            use[0].use = true;
            for (int delivery = 0; delivery < (contract == Contract.Baggage ? 3 : s.target); ++delivery)
            {
                int index = contract == Contract.Living && delivery == 1 ? LivingBag : delivery;
                int room = Room(s.bags[index].pos);
                Walk(shift, Center(0));
                foreach (int i in Route(s, 0, room)) Walk(shift, Center(i));
                shift.Tick(Frame, use);
                Check(s.crew[0].carrying == index, $"pickup on route {contract} {seed} #{delivery}");
                if (contract == Contract.Call && delivery == 0)
                {
                    Walk(shift, Approach(LinePhones.CallerRoom));
                    shift.Tick(Frame, use);
                    Check(s.answered && s.crew[0].carrying == 0, "answer while carrying");
                    Walk(shift, Center(room));
                }
                foreach (int i in Route(s, room, 0)) Walk(shift, Center(i));
                Walk(shift, Desk + Vector3.forward * 1.5f);
                shift.Tick(Frame, use);
                Check(s.delivered == delivery + 1 && s.bags[index].owner == -2, $"delivery on route {contract} {seed} #{delivery}, carrier {s.crew[0].carrying}, HP {s.crew[0].hp}");
            }
            if (contract == Contract.Call)
            {
                Check(!s.ReadyToLeave, "phone required");
                Walk(shift, Center(0));
                foreach (int i in Route(s, 0, s.receiverRoom)) Walk(shift, Center(i));
                Walk(shift, Approach(s.receiverRoom));
                DialCode(shift);
                Walk(shift, Center(s.receiverRoom));
                foreach (int i in Route(s, s.receiverRoom, 0)) Walk(shift, Center(i));
                Walk(shift, Desk + Vector3.forward * 1.5f);
            }
            Check(s.ReadyToLeave && s.bursts == 0, "delivery objectives");
            Check(s.phase == Phase.Playing, "departure needs one more press");
            shift.Tick(Frame, use);
            Check(s.phase == Phase.Won, "departure");
        }

        static void CheckTransfer()
        {
            Shift shift = Solo(42);
            shift.Join(1);
            var s = shift.State;
            Worker a = s.crew[0], b = s.crew[1];
            a.pos = Center(4);
            b.pos = a.pos + Vector3.forward;
            var input = new Intent[4];
            input[0].use = input[1].use = true;
            shift.Tick(Frame, input);
            Check(a.carrying == 0 && b.carrying == -1, "unique pickup");
            shift.Tick(Frame, input);
            Check(a.carrying == -1 && b.carrying == 0 && s.bags[0].owner == 1, "pass once");
            shift.Leave(1);
            Check(s.bags[0].owner == -1 && s.bags[0].ring > 0, "disconnect releases bag");
            shift.Tick(Frame, input);
            Check(a.carrying == 0 && s.bags[0].ring == 0, "recovery");
            input[0] = new Intent { drop = true };
            shift.Tick(Frame, input);
            input[0] = default;
            shift.Tick(1.5f, input);
            Check(s.bags[0].owner == -1 && s.bags[0].pos.y == 0 && s.bags[0].ring > 0, "toss settles");
            shift.Join(1);
            a.pos = Center(0);
            b = s.crew[1];
            b.pos = a.pos;
            b.down = 10;
            b.hp = 0;
            input[0].use = true;
            shift.Tick(Frame, input);
            Check(b.down == 0 && b.hp > 0, "revive");
        }

        static void CheckRules()
        {
            Shift shift = Solo(36);
            var s = shift.State;
            var p = s.crew[0];
            var input = new Intent[4];
            input[0].forward = -1;
            shift.Tick(2, input);
            Check(p.pos.z > -2.3f && p.pos.z < -1.8f, "desk collision");
            p.pos = Center(4);
            s.monsters[1].pos = p.pos + Vector3.forward * .9f;
            s.monsters[0].pos = Center(12);
            Vector3 start = s.monsters[1].pos;
            input[0] = new Intent { honk = true };
            shift.Tick(.3f, input);
            Check(s.monsters[1].pos == start && p.hp == 3, "lamp stops attack");
            Check(s.monsters[0].hunting, "horn attracts listener");
            input[0] = new Intent { flash = true };
            shift.Tick(Frame, input);
            Check(p.hp == 2 && !p.lamp, "hit in dark");
            shift.Tick(.5f, new Intent[4]);
            Check(p.hp == 2, "invulnerability");
            s.seconds = .01f;
            shift.Tick(Frame, input);
            Check(s.phase == Phase.Lost, "timeout");

            shift = Solo(5);
            s = shift.State;
            p = s.crew[0];
            p.pos = Center(4);
            p.hp = 1;
            s.monsters[0].pos = p.pos;
            shift.Tick(Frame, new Intent[4]);
            Check(s.phase == Phase.Lost, "no surviving crew");
        }

        static void CheckStamina()
        {
            var shift = Solo(42);
            var s = shift.State;
            Worker p = s.crew[0];
            p.pos = Center(4);
            var input = new Intent[4];
            input[0].use = true;
            shift.Tick(Frame, input);
            p.stamina = .001f;
            input[0] = new Intent { run = true, forward = 1 };
            shift.Tick(Frame, input);
            Check(p.carrying == -1 && s.bags[0].ring > 0 && p.stamina == 0, "drop from exhaustion");
        }

        static void CheckGroupDeparture()
        {
            var shift = Solo(42);
            var input = new Intent[4];
            var s = shift.State;
            for (int i = 0; i < 4; ++i)
            {
                shift.Join(i);
                s.crew[i].pos = Desk + Vector3.forward * 1.5f;
                input[i].use = true;
                if (i == 3) continue;
                s.crew[i].carrying = i;
                s.bags[i].owner = i;
            }
            shift.Tick(Frame, input);
            Check(s.delivered == 3 && s.phase == Phase.Playing, "simultaneous deliveries");
            shift.Tick(Frame, input);
            Check(s.phase == Phase.Won, "team departure");
        }
    }
}
