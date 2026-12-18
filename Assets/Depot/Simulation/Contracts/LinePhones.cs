using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public static class LinePhones
    {
        public const int CallerRoom = 4;
        static readonly int[] Receivers = { 3, 12, 15 };

        internal static void Configure(ShiftState state)
        {
            // Don't advance the random stream shared by layout, baggage and visitors.
            var rng = new System.Random(state.seed);
            state.receiverRoom = Receivers[rng.Next(Receivers.Length)];
            state.code = rng.Next(1, 5) * 100 + rng.Next(1, 5) * 10 + rng.Next(1, 5);
        }

        public static Vector3 Position(int room)
        {
            int side = room switch
            {
                CallerRoom or 12 => 3,
                3 => 1,
                15 => 0,
                _ => throw new System.ArgumentOutOfRangeException(nameof(room))
            };
            var towards = side == 3 ? Vector3.left : side == 1 ? Vector3.right : Vector3.forward;
            return Center(room) + towards * StationMap.Halls[room].depth[side];
        }

        public static float Yaw(int room) => room switch
        {
            CallerRoom => 90,
            3 => -90,
            12 => 90,
            15 => 180,
            _ => throw new System.ArgumentOutOfRangeException(nameof(room))
        };

        public static bool Linked(ShiftState state, Worker a, Worker b)
        {
            if (state.contract != Contract.Call || !state.answered || state.connected ||
                !a.active || !b.active || a.down > 0 || b.down > 0) return false;
            return Near(a.pos, CallerRoom) && Near(b.pos, state.receiverRoom) ||
                   Near(b.pos, CallerRoom) && Near(a.pos, state.receiverRoom);
        }

        public static bool AtPhone(ShiftState state, Worker p) =>
            state.contract == Contract.Call && state.answered && !state.connected &&
            (Near(p.pos, CallerRoom) || Near(p.pos, state.receiverRoom));

        public static bool Near(Vector3 player, int room)
        {
            player.y = 0;
            return (room == CallerRoom || room == 3 || room == 12 || room == 15) &&
                Room(player) == room && (player - Position(room)).sqrMagnitude <= 2.15f * 2.15f;
        }
    }
}
