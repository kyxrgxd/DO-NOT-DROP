using UnityEngine;
using static Depot.ShiftState;
using Kind = Depot.FurnitureKind;

namespace Depot
{
    public enum FurnitureKind { Bench, Lockers, Radio, Cart, Drum, Table, Chair, Counter }

    // Both collision and visibility use this floor plan, including on a headless host.
    internal sealed class StationMap
    {
        const int Count = Width * Width;
        const float Radius = .34f;
        readonly int[] doors;
        readonly int[,] distance = new int[Count, Count];
        readonly int[,] next = new int[Count, Count];
        static readonly int[] Offsets = { Width, 1, -Width, -1 };

        // The grid locates junctions, not walls. Each cell has a convex hall and
        // up to four straight approaches whose long sides end at the cell seam.
        internal readonly struct Fixture
        {
            public readonly Kind kind;
            public readonly float x, z, halfX, halfZ;
            public readonly int side;

            public Fixture(Kind kind, float x, float z, int side = 0)
            {
                this.kind = kind;
                this.x = x;
                this.z = z;
                this.side = side;
                (float w, float d) = kind switch
                {
                    Kind.Bench => (.67f, .35f),
                    Kind.Lockers => (.70f, .42f),
                    Kind.Radio => (.62f, .40f),
                    Kind.Cart => (.81f, .37f),
                    Kind.Drum => (.32f, .32f),
                    Kind.Table => (.76f, .40f),
                    Kind.Chair => (.24f, .27f),
                    Kind.Counter => (1.60f, .53f),
                    _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
                };
                halfX = (side & 1) == 0 ? w : d;
                halfZ = (side & 1) == 0 ? d : w;
            }
        }

        internal sealed class Hall
        {
            public readonly float[] depth, cut;
            public readonly float height;
            public readonly Fixture[] defaults;
            public Fixture[] fixtures { get; private set; }

            public Hall(float n, float e, float s, float w, float height,
                float ne, float se, float sw, float nw, params Fixture[] fixtures)
            {
                depth = new[] { n, e, s, w };
                cut = new[] { ne, se, sw, nw };
                this.height = height;
                defaults = this.fixtures = fixtures;
            }

            public void Reset() => fixtures = defaults;

            // Commit a whole hall at once, so multi-selection and swaps are
            // checked against the final positions, not intermediate transforms.
            public bool TryPlace(Fixture[] items)
            {
                if (items.Length != defaults.Length) return false;
                for (int j = 0; j < items.Length; j++)
                {
                    var item = items[j];
                    if (item.kind != defaults[j].kind) return false;
                    if (item.kind == Kind.Counter)
                    {
                        items[j] = defaults[j];
                        continue;
                    }

                    // Both axes remain clear for every seed, including the
                    // +/-0.8 m luggage scatter and the four workers in hall 00.
                    float x = Mathf.Abs(item.x), z = Mathf.Abs(item.z);
                    if (!(x - item.halfX >= 1.15f && z - item.halfZ >= 1.15f)) return false;
                    if (defaults[0].kind == Kind.Counter && item.z < 0 &&
                        x - item.halfX <= 2.30f && z - item.halfZ <= 1.50f) return false;
                    float dx = depth[item.x > 0 ? 1 : 3] - x - item.halfX;
                    float dz = depth[item.z > 0 ? 0 : 2] - z - item.halfZ;
                    int corner = item.x > 0 ? (item.z > 0 ? 0 : 1) : (item.z > 0 ? 3 : 2);
                    if (dx < .05f || dz < .05f || dx + dz < cut[corner] + .071f) return false;
                    for (int k = 0; k < j; k++)
                    {
                        var other = items[k];
                        if (Mathf.Abs(item.x - other.x) < item.halfX + other.halfX + .05f &&
                            Mathf.Abs(item.z - other.z) < item.halfZ + other.halfZ + .05f) return false;
                    }
                }
                fixtures = items;
                return true;
            }
        }

        // N,E,S,W from the junction, ceiling height and the four 45-degree cuts.
        // Keep both transport axes free, even when a door is absent in this seed.
        internal static readonly Hall[] Halls =
        {
            new Hall(3.78f,3.52f,3.90f,3.84f,4.58f, 0,.50f,0,0,
                new Fixture(Kind.Counter,0,Desk.z,2),
                new Fixture(Kind.Bench,2.52f,3.28f), new Fixture(Kind.Lockers,2.89f,-2.61f,1)),
            new Hall(2.45f,4.87f,3.55f,4.64f,4.15f,0.84f,0.12f,1.57f,0.38f,
                new Fixture(Kind.Bench,2.91f,-2.84f,2),
                new Fixture(Kind.Table,-2.67f,-2.61f,2), new Fixture(Kind.Chair,-2.43f,-1.69f,0)),
            new Hall(4.81f,2.98f,4.64f,2.59f,3.42f,1.56f,0,0.37f,0,
                new Fixture(Kind.Lockers,-1.86f,2.85f,3), new Fixture(Kind.Lockers,-1.86f,-2.03f,3),
                new Fixture(Kind.Bench,2.24f,2.71f,1)),
            new Hall(4.55f,4.80f,2.87f,3.36f,4.80f,2.71f,0.69f,1.37f,1.03f,
                new Fixture(Kind.Table,2.85f,-1.66f,2), new Fixture(Kind.Chair,-1.63f,2.66f),
                new Fixture(Kind.Chair,3.97f,-1.65f,1), new Fixture(Kind.Table,-1.99f,3.56f,0)),
            new Hall(4.96f,3.79f,3.47f,4.55f,5.13f,1.37f,1.02f,0.84f,1.48f,
                new Fixture(Kind.Cart,-2.18f,-2.77f,2),
                new Fixture(Kind.Table,2.64f,-2.22f,2), new Fixture(Kind.Chair,1.50f,-2.51f,3)),
            new Hall(2.51f,4.67f,4.60f,2.64f,3.55f,0,0.84f,1.10f,0.30f,
                new Fixture(Kind.Cart,2.78f,1.87f), new Fixture(Kind.Table,2.80f,-3.18f,2),
                new Fixture(Kind.Chair,3.10f,-2.27f),
                new Fixture(Kind.Drum,-1.99f,-3.07f,2)),
            new Hall(4.73f,4.60f,4.65f,4.38f,4.12f,0.84f,2.33f,0.95f,2.61f,
                new Fixture(Kind.Table,2.55f,3.28f), new Fixture(Kind.Chair,2.95f,2.30f,2),
                new Fixture(Kind.Table,-2.10f,-3.14f,2), new Fixture(Kind.Chair,-2.40f,-2.18f),
                new Fixture(Kind.Chair,2.03f,4.14f,0), new Fixture(Kind.Bench,-2.83f,2.22f,3)),
            new Hall(1.81f,4.90f,2.25f,4.90f,3.03f,0,0.84f,0.52f,0.45f,
                new Fixture(Kind.Bench,-2.46f,-1.74f,2)),
            new Hall(3.74f,3.79f,4.96f,4.55f,5.13f,0.61f,1.32f,1.48f,1.38f,
                new Fixture(Kind.Radio,-2.05f,2.77f), new Fixture(Kind.Drum,2.09f,2.93f),
                new Fixture(Kind.Bench,-3.74f,-2.06f,3), new Fixture(Kind.Cart,2.96f,-2.35f,1)),
            new Hall(3.04f,4.96f,2.94f,4.52f,4.15f,0.51f,0.46f,1.30f,1.16f,
                new Fixture(Kind.Bench,-2.84f,-1.80f,2),
                new Fixture(Kind.Chair,-2.29f,1.63f,2), new Fixture(Kind.Table,-2.61f,2.45f,0)),
            new Hall(3.04f,4.82f,2.94f,4.96f,4.15f,0.22f,1.50f,0.46f,0.51f,
                new Fixture(Kind.Cart,2.03f,1.59f),
                new Fixture(Kind.Radio,-2.29f,-2.24f,2)),
            new Hall(4.91f,2.12f,4.72f,1.69f,3.15f,0.56f,0.63f,0.36f,0,
                new Fixture(Kind.Chair,1.69f,-3.54f,1)),
            new Hall(4.65f,4.80f,4.61f,4.80f,5.94f,0.37f,1.41f,2.45f,1.21f,
                new Fixture(Kind.Drum,3.28f,3.25f), new Fixture(Kind.Drum,2.53f,3.20f),
                new Fixture(Kind.Drum,3.21f,2.49f), new Fixture(Kind.Cart,-2.76f,3.11f),
                new Fixture(Kind.Drum,3.07f,-2.73f),
                new Fixture(Kind.Drum,-2.24f,-3.41f,2)),
            new Hall(3.56f,4.72f,2.33f,4.74f,3.51f,0.64f,0.78f,0.74f,0.46f,
                new Fixture(Kind.Lockers,-2.81f,2.07f), new Fixture(Kind.Lockers,2.74f,2.07f),
                new Fixture(Kind.Bench,2.62f,-1.79f,2)),
            new Hall(4.74f,3.59f,2.12f,2.76f,3.30f,0.72f,0.54f,0.42f,1.52f,
                new Fixture(Kind.Table,2.00f,3.15f), new Fixture(Kind.Chair,2.29f,2.29f,2),
                new Fixture(Kind.Drum,-1.68f,2.56f,3)),
            new Hall(4.72f,4.76f,4.68f,4.80f,5.26f,2.95f,2.93f,2.94f,2.98f,
                new Fixture(Kind.Table,-2.41f,2.48f,0), new Fixture(Kind.Chair,-2.35f,1.57f,2), new Fixture(Kind.Cart,2.50f,-2.48f,2))
        };

        // Two pairs of adjoining bays can open directly into each other.
        internal static float HalfDoor(int room, int side)
        {
            if (room == 4 && side == 0 || room == 8 && side == 2) return 2.07f;
            if (room == 9 && side == 1 || room == 10 && side == 3) return 1.84f;
            return .95f;
        }

        public StationMap(int[] doors, System.Random rng, Contract contract = Contract.Baggage)
        {
            this.doors = doors;
            if (contract == Contract.Return) ReturnRoute.Carve(doors, rng);
            else if (contract == Contract.Harbour) RouteLayouts.Harbour(doors, rng);
            else if (contract == Contract.Cinema) RouteLayouts.Cinema(doors, rng);
            else Carve(rng, contract);
            FindPaths();
        }

        void Carve(System.Random rng, Contract contract)
        {
            // Carve a spanning tree outside the safe room first. Visitors must be able
            // to reach every hall even though they never cross the ticket office.
            var edges = new int[2 * Width * (Width - 1)];
            int n = 0;
            for (int room = 1; room < Count; ++room)
            {
                if (room + Width < Count) edges[n++] = room * 2;
                if (room % Width < Width - 1) edges[n++] = room * 2 + 1;
            }
            var groups = new int[Count];
            for (int i = 0; i < Count; ++i) groups[i] = i;
            int loops = rng.Next(3, 6);
            // Use the same draws as the original station, even if a destination closes a passage.
            // Loot and visitors retain independent, reproducible starting conditions.
            var order = new int[n];
            for (int i = 0; n > 0; i++)
            {
                int k = rng.Next(n);
                order[i] = edges[k];
                edges[k] = edges[--n];
            }
            if (contract == Contract.Call) loops -= 3;
            if (contract == Contract.Living) loops = 3;

            // Reserve the lobby and the ward's main through-corridor before carving side rooms.
            for (int pass = 0; pass <= 1; pass++)
            foreach (int edge in order)
            {
                int a = edge / 2, direction = edge % 2, b = a + Offsets[direction];
                if (contract == Contract.Call && (a == 4 && b == 8 || a == 9 && b == 10)) continue;
                bool priority = contract != Contract.Baggage && a == 4 && b == 5 ||
                    contract == Contract.Living && (a == 4 && b == 8 || a == 8 && b == 12 ||
                        a == 8 && b == 9 || a == 9 && b == 10 || a == 10 && b == 11);
                if ((pass == 0) != priority) continue;
                int from = groups[a], to = groups[b];
                if (from == to)
                {
                    if (loops == 0) continue;
                    --loops;
                }
                else
                {
                    for (int i = 1; i < Count; ++i)
                        if (groups[i] == from) groups[i] = to;
                }
                doors[a] |= 1 << direction;
                doors[b] |= 4 << direction;
            }
            doors[0] = 3;
            doors[Width] |= 4;
            doors[1] |= 8;
        }

        void FindPaths()
        {
            for (int a = 0; a < Count; ++a)
            {
                for (int b = 0; b < Count; ++b) distance[a, b] = a == b ? 0 : Count;
                for (int d = 0; d < 4; ++d)
                {
                    if ((doors[a] & (1 << d)) == 0) continue;
                    int b = a + Offsets[d];
                    distance[a, b] = 1;
                    next[a, b] = b;
                }
            }
            // All-pairs shortest paths. Hall zero is an endpoint, never a shortcut.
            for (int k = 1; k < Count; ++k)
                for (int a = 0; a < Count; ++a)
                    for (int b = 0; b < Count; ++b)
                    {
                        int via = distance[a, k] + distance[k, b];
                        if (via >= distance[a, b]) continue;
                        distance[a, b] = via;
                        next[a, b] = next[a, k];
                    }
        }

        public int Hops(int from, int to) => distance[from, to];
        public int NextRoom(int from, int to) => next[from, to];
        public bool CanStand(Vector3 point) => Open(point, Radius);

        bool Open(Vector3 p, float r, bool sight = false)
        {
            int room = Room(p);
            var local = p - Center(room);
            var hall = Halls[room];
            int sx = local.x >= 0 ? 1 : 3, sz = local.z >= 0 ? 0 : 2;
            float x = Mathf.Abs(local.x), z = Mathf.Abs(local.z);
            float dx = hall.depth[sx] - x, dz = hall.depth[sz] - z;
            if (dx <= r && ((doors[room] & (1 << sx)) == 0 || z + r >= HalfDoor(room, sx))) return false;
            if (dz <= r && ((doors[room] & (1 << sz)) == 0 || x + r >= HalfDoor(room, sz))) return false;
            int corner = sx == 1 ? sz / 2 : 3 - sz / 2;
            if (dx > r && dz > r && dx + dz <= hall.cut[corner] + 1.414214f * r) return false;
            foreach (var item in hall.fixtures)
            {
                if (sight && item.kind != Kind.Lockers) continue;
                if (Mathf.Abs(local.x - item.x) <= item.halfX + r &&
                    Mathf.Abs(local.z - item.z) <= item.halfZ + r) return false;
            }
            return true;
        }

        public Vector3 Slide(Vector3 pos, Vector3 step, float bounce, ref Vector3 velocity)
        {
            var test = pos;
            test.x += step.x;
            if (Open(test, Radius)) pos = test;
            else velocity.x *= -bounce;
            test = pos;
            test.z += step.z;
            if (Open(test, Radius)) pos = test;
            else velocity.z *= -bounce;
            return pos;
        }

        public Vector3 Walk(Vector3 pos, Vector3 step) => Slide(pos, step, 0, ref step);

        public bool Clear(Vector3 a, Vector3 b, float radius = .04f)
        {
            // The closed 04/08 seam is only 8 cm wide. With the sight radius
            // that leaves a 16 cm interval. Movement uses a much wider capsule.
            var delta = b - a;
            float step = radius < Radius ? .08f : .125f;
            int steps = Mathf.CeilToInt(delta.magnitude / step);
            for (int i = 1; i < steps; ++i)
                if (!Open(a + delta * ((float)i / steps), radius, radius < Radius)) return false;
            return true;
        }

        public Vector3 Waypoint(Vector3 pos, Vector3 goal)
        {
            int a = Room(pos), b = Room(goal);
            if (a == b) return Clear(pos, goal, Radius) ? goal : Center(a);
            var neighbor = Center(next[a, b]);
            if (Clear(pos, neighbor, Radius)) return neighbor;
            return Center(a);
        }
    }
}
