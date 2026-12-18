using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public static partial class SimulationChecks
    {
        static void CheckLastCall()
        {
            var shift = Solo(42);
            shift.Join(1);
            shift.Join(2);
            var s = shift.State;
            s.credited = s.target;
            s.crew[0].pos = s.crew[2].pos = Desk + Vector3.forward;
            s.crew[1].pos = Center(1);
            var both = new Intent[4];
            both[0].use = both[2].use = true;
            shift.Tick(Frame, both);
            Check(s.lastCall > 11 && s.phase == Phase.Playing, "one lever per tick");
            shift.Tick(Frame, both);
            Check(s.lastCall == 0 && s.phase == Phase.Playing, "recall train");
            shift.Tick(Frame, both);
            s.crew[1].pos = Center(0);
            shift.Tick(Frame, new Intent[4]);
            Check(s.Boarded(1) && s.leftBehind == 0, "last worker boards");

            foreach (bool empty in new[] { true, false })
            {
                shift = Solo(27);
                shift.Join(1);
                s = shift.State;
                s.credited = s.target;
                s.crew[1].pos = Center(1);
                s.crew[1].down = 15;
                shift.Tick(Frame, both);
                if (empty) s.crew[0].pos = Center(1);
                shift.Tick(12.1f, new Intent[4]);
                Check(!s.Boarded(1) && s.Boarded(0) != empty, "missed stamp");
                Check(s.phase == (empty ? Phase.Lost : Phase.Won), "empty departure");
                if (!empty) Check(s.leftBehind == 2, "left behind mask");
            }
        }

        static void CheckParcel()
        {
            foreach (bool receive in new[] { true, false })
            {
                var shift = Solo(27);
                shift.Join(1);
                var state = shift.State;
                var thrower = state.crew[0];
                var partner = state.crew[1];
                var glass = state.bags[GlassBag];
                thrower.pos = Center(0);
                partner.pos = Vector3.forward * 3.35f;
                thrower.carrying = GlassBag;
                glass.owner = 0;
                var input = new Intent[4];
                input[0].drop = true;
                input[1] = new Intent { catchHeld = receive, yaw = 180 };
                shift.Tick(Frame, input);
                input[0] = default;
                shift.Tick(.65f, input);
                Check((partner.carrying == GlassBag) == receive, "midair reception");
                Check(glass.cracked != receive && state.cracked == (receive ? 0 : 1), "glass condition");
                Check(state.caught == (receive ? 1 : 0), "catch counter");
                if (!receive)
                {
                    shift.Tick(.82f, input);
                    Check(state.cracked == 1, "one break per parcel");
                    UseAt(shift, glass.pos);
                }
                int holder = receive ? 1 : 0;
                state.crew[holder].pos = Desk + Vector3.forward * 1.5f;
                input[holder] = new Intent { use = true };
                shift.Tick(Frame, input);
                Check(state.delivered == 1 && state.Load == (receive ? 2 : 1), "parcel credit");
            }
        }

        static void CheckOperator()
        {
            var shift = NewContract(Contract.Call);
            shift.Join(1);
            shift.Join(2);
            var state = shift.State;
            var caller = state.crew[0];
            var receiver = state.crew[1];
            receiver.pos = Approach(state.receiverRoom);
            UseAt(shift, Approach(LinePhones.CallerRoom));
            Check(caller.knowsCode && !receiver.knowsCode && LinePhones.Linked(state, caller, receiver), "private note");
            var input = new Intent[4];
            input[1].use = true;
            shift.Tick(Frame, input);
            Check(!receiver.knowsCode, "receiver cannot reveal code");
            UseAt(shift, caller.pos);
            Check(receiver.knowsCode && !state.crew[2].knowsCode && caller.honk > 0, "noisy telegram");
            receiver.pos = Center(0);
            Check(!LinePhones.Linked(state, caller, receiver), "line ends on leaving phone");
            shift.Leave(0);
            state.crew[2].pos = Approach(LinePhones.CallerRoom);
            input[2].use = true;
            shift.Tick(Frame, input);
            Check(state.crew[2].knowsCode, "read the first phone after disconnect");
        }
    }
}
