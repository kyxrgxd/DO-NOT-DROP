using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public static partial class SimulationChecks
    {
        static Shift NewContract(Contract contract, int seed = 7)
        {
            var shift = new Shift(seed, quota: 2, contract: contract);
            shift.Join(0);
            return shift;
        }

        static Vector3 Approach(int room) =>
            LinePhones.Position(room) + Shift.Facing(LinePhones.Yaw(room)) * 1.2f;

        static void DialCode(Shift shift)
        {
            var input = new Intent[4];
            for (int factor = 100; factor > 0; factor /= 10)
            {
                input[0].digit = shift.State.code / factor % 10;
                shift.Tick(Frame, input);
            }
            Check(shift.State.connected && shift.State.entered == shift.State.code, "code accepted");
        }

        static void CheckContracts()
        {
            CheckPhones();
            CheckCall();
            CheckLiving();
            CheckBurst();
            CheckDeliveries();
            CheckWin(9, Contract.Call);
            CheckWin(9, Contract.Living);
        }

        static void CheckPhones()
        {
            int seen = 0;
            for (int seed = 0; seed < 256; ++seed)
            {
                var s = NewContract(Contract.Call, seed).State;
                var repeat = NewContract(Contract.Call, seed).State;
                var map = new StationMap(new int[16], new System.Random(seed), Contract.Call);
                Check(s.receiverRoom == repeat.receiverRoom && s.code == repeat.code, "call seed");
                Check(s.receiverRoom == 3 || s.receiverRoom == 12 || s.receiverRoom == 15, "receiver room");
                seen |= 1 << s.receiverRoom;
                for (int factor = 100; factor > 0; factor /= 10)
                {
                    int digit = s.code / factor % 10;
                    Check(digit >= 1 && digit <= 4, "phone digit range");
                }
                foreach (int room in new[] { LinePhones.CallerRoom, s.receiverRoom })
                {
                    Vector3 point = Approach(room);
                    Check(Room(point) == room && LinePhones.Near(point, room), "phone facing");
                    Check(!LinePhones.Near(Center(room), room), "phone reach");
                    Check(map.Clear(Center(room), point, .34f) && map.Walk(Center(room), point - Center(room)) == point &&
                        map.Clear(point, LinePhones.Position(room)), "phone approach");
                }
            }
            Check(seen == ((1 << 3) | (1 << 12) | (1 << 15)), "all receivers used");
        }

        static void CheckCall()
        {
            Shift shift = NewContract(Contract.Call);
            shift.Join(1);
            var s = shift.State;
            var p = s.crew[0];
            var mate = s.crew[1];
            var keys = new Intent[4];
            p.pos = Approach(s.receiverRoom);
            keys[0].digit = s.code / 100;
            shift.Tick(Frame, keys);
            Check(!s.answered && s.digits == 0, "cannot guess before answering");
            p.pos = mate.pos = Approach(LinePhones.CallerRoom);
            mate.down = 10;
            keys[0] = new Intent { use = true };
            shift.Tick(Frame, keys);
            Check(!s.answered && mate.down == 0, "revive before answering");
            s.bags[0].pos = p.pos;
            keys[1].use = true;
            shift.Tick(Frame, keys);
            Check(s.answered && !s.connected && s.bags[0].owner == -1, "answer before either pickup");
            keys[1] = default;
            keys[0] = new Intent { digit = s.code / 100 };
            shift.Tick(Frame, keys);
            Check(s.digits == 0, "wrong phone");
            p.pos = mate.pos = Approach(s.receiverRoom);
            keys[1] = keys[0];
            shift.Tick(.1f, keys);
            Check(s.digits == 1 && s.entered == keys[0].digit, "single shared key per tick");
            keys[1] = default;
            keys[0].digit = 5;
            shift.Tick(Frame, keys);
            Check(s.digits == 1 && s.alarm == 0, "invalid input ignored");
            s.monsters[0].pos = Center(s.receiverRoom);
            keys[0].digit = s.code / 10 % 10 % 4 + 1;
            shift.Tick(Frame, keys);
            Check(s.digits == 0 && s.entered == 0 && s.alarm > 2.9f && s.monsters[0].hunting, "wrong code rings");
            DialCode(shift);
            Check(!s.ReadyToLeave, "call still requires baggage");
            shift.Tick(Frame, keys);
            Check(s.digits == 3 && s.entered == s.code, "connection persists");
            p.pos = mate.pos = Center(0);
            shift.Tick(3.1f, new Intent[4]);
            Check(s.alarm == 0, "temporary alarm");
        }

        static Shift PickLiving()
        {
            Shift shift = NewContract(Contract.Living);
            var s = shift.State;
            s.bags[LivingBag].pos = Center(0);
            UseAt(shift, Center(0));
            Check(s.crew[0].carrying == LivingBag, "living pickup");
            return shift;
        }

        static void CheckLiving()
        {
            Shift shift = PickLiving();
            var s = shift.State;
            var p = s.crew[0];
            var input = new Intent[4];
            shift.Tick(4, input);
            Check(Mathf.Abs(s.temper - .4f) < .001f, "ten second timer");
            input[0] = new Intent { soothe = true, forward = 1 };
            shift.Tick(.7f, input);
            Check(Mathf.Abs(s.calming - .5f) < .001f && p.pos.z > .8f && p.pos.z < 1, "soothe while moving slowly");
            input[0].run = true;
            float start = s.temper;
            shift.Tick(.25f, input);
            Check(s.calming == 0 && s.temper - start > .05f, "running disturbs box");
            input[0] = new Intent { soothe = true };
            shift.Tick(1.4f, input);
            Check(s.temper < .001f && s.calming < .001f && p.carrying == LivingBag, "calm in place");
            shift.Tick(.5f, input);
            shift.Join(1);
            var mate = s.crew[1];
            mate.pos = p.pos + Vector3.forward;
            input[0] = input[1] = new Intent { use = true };
            shift.Tick(Frame, input);
            Check(mate.carrying == LivingBag && p.carrying == -1 && s.temper == 0 &&
                s.calming == 0 && s.lastCarrier == 1, "handoff settles box once");
            input[0] = default;
            input[1] = new Intent { soothe = true };
            shift.Tick(.3f, input);
            shift.Leave(1);
            Check(s.bags[LivingBag].owner == -1 && s.calming == 0 && s.temper > 0, "leave interrupts calming");
            UseAt(shift, p.pos);
            Check(p.carrying == LivingBag && s.temper > 0, "picking up again does not settle");
            p.stamina = .001f;
            input[0] = new Intent { run = true, forward = 1 };
            shift.Tick(Frame, input);
            Check(p.carrying == -1 && s.bags[LivingBag].ring > 0 && s.bursts == 0, "ordinary exhaustion");
        }

        static void CheckBurst()
        {
            Shift shift = PickLiving();
            var s = shift.State;
            var input = new Intent[4];
            shift.Tick(9.98f, input);
            Check(s.temper > .99f && s.bursts == 0, "near burst");
            s.monsters[0].pos = Center(8);
            shift.Join(1);
            s.crew[0].pos = s.crew[1].pos = Center(4);
            input[0].use = input[1].use = true;
            shift.Tick(Frame, input);
            var box = s.bags[LivingBag];
            Check(s.bursts == 1 && s.temper == 0 && s.calming == 0 && s.alarm > 2.9f, "burst resets");
            Check(s.crew[0].carrying == -1 && box.owner == -1 && box.ring > 0 && s.monsters[0].hunting, "burst heard");
        }

        static void UseAt(Shift shift, Vector3 pos)
        {
            var input = new Intent[4];
            shift.State.crew[0].pos = pos;
            input[0].use = true;
            shift.Tick(Frame, input);
        }

        static void CheckDeliveries()
        {
            var desk = Desk + Vector3.forward * 1.5f;
            Shift shift = NewContract(Contract.Living);
            var s = shift.State;
            UseAt(shift, s.bags[0].pos);
            UseAt(shift, desk);
            UseAt(shift, s.bags[1].pos);
            UseAt(shift, desk);
            Check(s.delivered == 1 && !s.ReadyToLeave && s.crew[0].carrying == 1, "reserved slot");

            shift = PickLiving();
            s = shift.State;
            UseAt(shift, desk);
            Check(!s.ReadyToLeave && s.temper == 0 && s.bags[LivingBag].owner == -2, "box accepted first");
            UseAt(shift, s.bags[0].pos);
            UseAt(shift, desk);
            Check(s.ReadyToLeave && s.phase == Phase.Playing, "ordinary bag accepted after box");
            UseAt(shift, desk);
            Check(s.phase == Phase.Won, "living departure");

            shift = NewContract(Contract.Call);
            s = shift.State;
            for (int i = 0; i < s.target; ++i)
            {
                UseAt(shift, s.bags[i].pos);
                UseAt(shift, desk);
            }
            UseAt(shift, desk);
            Check(s.delivered == s.target && !s.ReadyToLeave && s.phase == Phase.Playing, "cannot depart without call");
        }
    }
}
