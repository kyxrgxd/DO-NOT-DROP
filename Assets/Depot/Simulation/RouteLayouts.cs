using System;
using static Depot.ShiftState;

namespace Depot
{
    internal static class RouteLayouts
    {
        static void Link(int[] doors, int a, int b)
        {
            int side = b - a == Width ? 0 : 1;
            doors[a] |= 1 << side;
            doors[b] |= 4 << side;
        }

        // Four parallel waterways. The two fixed western channels let a
        // porter relay a boat from either remote pier through 09 to 00.
        internal static void Harbour(int[] doors, Random rng)
        {
            for (int row = 0; row < 16; row += Width)
                for (int i = row; i < row + 3; i++) Link(doors, i, i + 1);
            Link(doors, 0, 4);
            Link(doors, 1, 5);
            Link(doors, 3, 7);
            Link(doors, 4, 8);
            Link(doors, 5, 9);
            Link(doors, 8, 12);
            Link(doors, 10, 14);

            int[] crossings = { 2, 6, 7, 9, 11 };
            int count = rng.Next(1, 4);
            for (int i = 0; i < count; ++i)
            {
                int j = rng.Next(i, crossings.Length);
                (crossings[i], crossings[j]) = (crossings[j], crossings[i]);
                Link(doors, crossings[i], crossings[i] + Width);
            }
        }

        // A continuous outer aisle passes both corner screens. The central
        // auditoriums need the south wall of 06 and north wall of 09 intact.
        internal static void Cinema(int[] doors, Random rng)
        {
            for (int i = 0; i < 3; ++i)
            {
                Link(doors, i, i + 1);
                Link(doors, 8 + i, 9 + i);
                Link(doors, 12 + i, 13 + i);
                Link(doors, i * Width, (i + 1) * Width);
                Link(doors, i * Width + 3, (i + 1) * Width + 3);
            }
            Link(doors, 5, 6);
            Link(doors, 6, 7);
            int closed = rng.Next(3);
            if (closed != 0) Link(doors, 1, 5);
            if (closed != 1) Link(doors, 4, 5);
            if (closed != 2) Link(doors, 5, 9);
            int gallery = rng.Next(1, 4);
            if ((gallery & 1) != 0) Link(doors, 6, 10);
            if ((gallery & 2) != 0) Link(doors, 10, 14);
        }
    }
}
