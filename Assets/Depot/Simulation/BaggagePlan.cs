using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Candidate rooms are shuffled once. Search has a fixed order and never consumes
    // extra random numbers on a rejected branch. Editor and host use this same plan.
    internal static class BaggagePlan
    {
        internal static void Place(ShiftState state, System.Random rng)
        {
            if (state.contract == Contract.Harbour || state.contract == Contract.Cinema)
            {
                state.target = 2;
                state.bags = new Bag[BagCount];
                state.bags[0] = new Bag { pos = Center(4) - Vector3.forward };
                for (int i = 1; i < BagCount; ++i) state.bags[i] = new Bag { owner = -2 };
                if (state.contract == Contract.Harbour)
                {
                    state.tide = Ferry.Quiet;
                    state.destinations = new[] { -1, -1 };
                    int pier = rng.Next(2) == 0 ? 11 : 14;
                    state.bags[1] = new Bag { pos = Center(pier) };
                    state.sluice = pier == 11 ? 12 : 3;
                }
                else
                {
                    int[] candidates = { 3, 6, 9, 12 };
                    int first = rng.Next(candidates.Length);
                    int second = (first + rng.Next(1, candidates.Length)) % candidates.Length;
                    state.screens = new[] { candidates[first], candidates[second] };
                    state.development = new float[2];
                }
                return;
            }
            if (state.contract == Contract.Return)
            {
                state.target = 1;
                state.junction = ReturnRoute.Junction(state.doors);
                state.bags = new Bag[BagCount];
                state.bags[0] = new Bag { pos = Center(15) };
                for (int i = 1; i < BagCount; ++i) state.bags[i] = new Bag { owner = -2 };
                return;
            }
            int[] rooms = { 2, 3, 6, 7, 9, 10, 11, 12, 13, 14, 15 };
            for (int i = rooms.Length - 1; i > 0; --i)
            {
                int j = rng.Next(i + 1);
                (rooms[i], rooms[j]) = (rooms[j], rooms[i]);
            }
            var plan = new int[BagCount];
            plan[0] = 4;
            if (!Choose(rooms, plan, 1, state.receiverRoom))
                throw new System.InvalidOperationException("Cannot space luggage on this floor");

            state.bags = new Bag[BagCount];
            state.bags[0] = new Bag { pos = Center(4) - Vector3.forward };
            for (int i = 1; i < BagCount; ++i)
            {
                var offset = new Vector3(rng.Next(-8, 9) * .1f, 0, rng.Next(-8, 9) * .1f);
                state.bags[i] = new Bag { pos = Center(plan[i]) + offset };
            }
            if (state.contract == Contract.Living) state.livingOrigin = state.bags[LivingBag].pos;
        }

        static bool Choose(int[] rooms, int[] plan, int index, int phone)
        {
            if (index == BagCount) return true;
            foreach (int candidate in rooms)
            {
                if (candidate == phone) continue;
                int distance = candidate % Width + candidate / Width;
                if (index == GlassBag && distance > 3 || index == LivingBag && distance < 4) continue;
                if (!Separated(plan, index, candidate)) continue;
                plan[index] = candidate;
                if (Choose(rooms, plan, index + 1, phone)) return true;
            }
            return false;
        }

        static bool Separated(int[] rooms, int count, int room)
        {
            for (int i = 0; i < count; ++i)
                if (Mathf.Abs(rooms[i] % Width - room % Width) + Mathf.Abs(rooms[i] / Width - room / Width) < 2)
                    return false;
            return true;
        }
    }
}
