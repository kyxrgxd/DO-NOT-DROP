using UnityEngine;
using Paint = Depot.StationMesh.Paint;
using static Depot.StationMap;

namespace Depot
{
    public sealed partial class Station
    {
        static readonly Paint Chalk = new Paint(0x929889, 4);
        static readonly Paint Graphite = new Paint(0x3d4748, 4);
        static readonly Paint Tube = Paint.Neon(0xbde2de, 2.4f);
        static bool Utility(int i) => i == 2 || i == 5 || i == 7 || i == 11 || i == 12 || i == 13 || i == 14;

        void Shell(StationMesh m, Transform hall, int i, int palette)
        {
            var plan = Halls[i];
            float h = plan.height;
            bool works = Utility(i);
            Paint floor = works ? new Paint(0x74776c, 4) : new Paint(i == 0 ? 0xaaa090 : 0x777e78, 2);
            m.Box(floor, 0, -.055f, 0, ShiftState.Size, .11f, ShiftState.Size);
            m.Box(Graphite, 0, h + .04f, 0, ShiftState.Size, .08f, ShiftState.Size);

            // The platform has a continuous pair of floor inlays and a succession
            // of curved iron trusses. The connecting bay can be open or bricked up.
            bool platform = i == 4 || i == 8;
            bool transfer = i == 9 || i == 10;
            bool across = plan.depth[1] + plan.depth[3] > plan.depth[0] + plan.depth[2];
            if (platform || transfer || works)
            {
                m.frame = across ? Quaternion.AngleAxis(90, Vector3.up) : Quaternion.identity;
                float high = plan.depth[across ? 1 : 0], low = -plan.depth[across ? 3 : 2];
                float length = high - low, z = (high + low) * .5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (platform ? 1.33f : transfer ? 1.08f : .89f);
                    m.Box(works ? Iron : new Paint(Livery[palette]), x, .001f, z, .13f, .002f, length);
                    m.Box(works ? Steel : Brass, x - side * .05f, .0025f, z, .016f, .001f, length);
                    if (works)
                    {
                        x = side * .81f;
                        m.Cylinder(Iron, new Vector3(x, h - .16f, low), new Vector3(x, h - .16f, high), .086f, .086f);
                        for (int k = -2; k <= 2; k++)
                            m.Cylinder(Steel, new Vector3(x, h - .16f, z + k - .03f), new Vector3(x, h - .16f, z + k + .03f), .10f, .10f);
                    }
                }
                if (platform || transfer)
                {
                    for (int k = -1; k <= 1; k += 2)
                    {
                        float at = z + k * 2.03f;
                        if (platform)
                        {
                            m.Arch(Iron, 2.97f, 1.63f, .16f, at - .075f, .15f, rear: true);
                            // Extend the lip of each arch to the expanded platform walls.
                            float left = plan.depth[3], right = plan.depth[1];
                            m.Box(Iron, -(left + 1.63f) * .5f, 3.06f, at, left - 1.63f, .18f, .15f);
                            m.Box(Iron, (right + 1.63f) * .5f, 3.06f, at, right - 1.63f, .18f, .15f);
                        }
                        else
                        {
                            float span = plan.depth[0] + plan.depth[2];
                            float middle = (plan.depth[2] - plan.depth[0]) * .5f;
                            m.Box(Iron, middle, h - .14f, at, span, .28f, .17f);
                            m.Box(Brass, middle, h - .29f, at, span, .02f, .19f);
                        }
                    }
                }
            }

            m.frame = Quaternion.identity;
            bool cold = palette == 1 || palette == 3 || works && i != 12;
            // Shift the pool of light off the junction, leaving one side in shade.
            float ox = i == 0 ? 0 : (plan.depth[1] - plan.depth[3]) * .32f;
            float oz = i == 0 ? 0 : (plan.depth[0] - plan.depth[2]) * .32f;
            float drop = works ? .23f : i == 0 ? .83f : Mathf.Max(.48f, h - 3.68f);
            float y = h - drop;
            m.origin = new Vector3(ox, y, oz);
            if (works || transfer)
            {
                if (across) m.frame = Quaternion.AngleAxis(90, Vector3.up);
                for (int sign = -1; sign <= 1; sign += 2)
                    m.Box(Iron, 0, (drop + .14f) * .5f, sign * .52f, .035f, drop - .14f, .035f);
                m.Box(Iron, 0, .104f, 0, .39f, .09f, 1.41f);
                m.Box(Bone, 0, .056f, 0, .31f, .01f, 1.35f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float x = sign * .084f;
                    m.Cylinder(sign > 0 && i % 3 == 2 ? Stone : cold ? Tube : Lamp,
                        new Vector3(x, .02f, -.625f), new Vector3(x, .02f, .625f), .031f, .031f);
                    m.Box(Iron, 0, .02f, sign * .642f, .33f, .081f, .034f);
                }
            }
            else
            {
                // Tarred, stepped ceiling roses above hanging opaline bowls.
                float r = i == 0 || i == 15 ? .78f : .50f;
                m.Cylinder(Iron, Vector3.up * (drop - .12f), Vector3.up * drop, r, r + .16f, 32);
                m.Cylinder(Brass, Vector3.up * (drop - .14f), Vector3.up * (drop - .12f), r * .9f, r * .9f, 32);
                for (int j = 0; j < 4; j++)
                {
                    var arm = Quaternion.AngleAxis(j * 90, Vector3.up) * Vector3.right * r;
                    m.Cylinder(Iron, arm * .72f + Vector3.up * (drop - .14f), arm * .56f + Vector3.up * .29f, .015f, .015f, 6);
                }
                m.Cylinder(Iron, Vector3.up * .16f, Vector3.up * .295f, r, r * .60f, 32);
                m.Cylinder(Brass, Vector3.up * .13f, Vector3.up * .16f, r * .98f, r, 32);
                m.Cylinder(cold ? Tube : Lamp, Vector3.zero, Vector3.up * .13f, .65f * r, .88f * r, 32);
                m.Cylinder(Iron, Vector3.down * .038f, Vector3.zero, .20f * r, .32f * r, 20);
            }
            m.frame = Quaternion.identity;
            m.origin = Vector3.zero;
            int colour = cold ? 0x98cfdd : i == 0 ? 0xffddaa : 0xffaf73;
            intensity[i] = i == 0 ? 19 : works ? (i == 12 ? 13 : 4.6f) : (i % 3 == 0 ? 6.8f : 9.5f);
            if (style) intensity[i] *= style.pendants;
            pendants[i] = Bulb(hall, new Vector3(ox, y - .12f, oz), colour, intensity[i], y + 2.25f, true);
            if (i == 0 || platform) Bulb(hall, new Vector3(ox, y, oz), colour, i == 0 ? 1.86f : .70f, 4.1f);
        }

        // All finishes share edges. No overlapping trim in door reveals or
        // opposing corner pilasters. From the room the vertex order faces inward.
        static void Band(StationMesh m, Paint paint, Vector3 a, Vector3 b, float bottom, float top)
        {
            m.Face(paint, a + Vector3.up * bottom, a + Vector3.up * top, b + Vector3.up * top, b + Vector3.up * bottom);
        }

        void Panels(StationMesh m, int i, int palette, Vector3 a, Vector3 b)
        {
            float h = Halls[i].height;
            bool works = Utility(i);
            float dado = works ? 1.03f : 1.29f;
            var shade = new Paint(Livery[palette], works ? 4 : 3);
            Band(m, Iron, a, b, 0, .135f);
            Band(m, shade, a, b, .135f, dado);
            Band(m, works ? Steel : Brass, a, b, dado, dado + .036f);
            Band(m, Iron, a, b, dado + .036f, dado + .065f);
            Band(m, works ? Chalk : Tile, a, b, dado + .065f, 2.46f);
            Band(m, works ? Graphite : Stone, a, b, 2.46f, h - .145f);
            Band(m, Iron, a, b, h - .145f, h);
        }

        void Wall(StationMesh m, Transform hall, int i, int palette, int s, bool open, bool home, bool toInterior)
        {
            var plan = Halls[i];
            int prev = (s + 3) % 4, next = (s + 1) % 4;
            float z = plan.depth[s], cut = plan.cut[s];
            float left = plan.cut[prev] - plan.depth[prev], right = plan.depth[next] - cut;
            var a = new Vector3(left, 0, z);
            var b = new Vector3(right, 0, z);
            if (i == 0 && s == 3)
            {
                Platform(m, hall, i);
                return;
            }
            if (cut > 0) Panels(m, i, palette, b, b + new Vector3(cut, 0, -cut));
            if (open)
            {
                float half = HalfDoor(i, s);
                Panels(m, i, palette, a, new Vector3(-half, 0, z));
                Panels(m, i, palette, new Vector3(half, 0, z), b);
                Portal(m, hall, i, s, z, half, home, toInterior);
            }
            else
            {
                Panels(m, i, palette, a, b);
                if (i == 1 && s == 2 || i == 15 && s == 0)
                {
                    m.origin = m.frame * new Vector3(0, 0, z - 3.91f);
                    Clock(m, 0, 1.99f, .58f);
                    m.origin = Vector3.zero;
                }
            }
        }

        static void Portal(StationMesh m, Transform hall, int i, int s, float z, float half, bool home, bool toInterior)
        {
            float h = Halls[i].height;
            bool merged = half > 1;
            int next = i + Offset[s];
            bool arch = !toInterior && !merged && !Utility(i) && !Utility(next) && Mathf.Min(h, Halls[next].height) > 3.4f;
            float top = merged ? h - .34f : arch ? 2.12f : 2.50f;
            const float edge = ShiftState.Size * .5f;
            const float rail = .14f;

            // Both sides use the same section at the seam, regardless of room height.
            if (arch)
            {
                m.Arch(Stone, top, half, 0, z, edge - z, true, h);
                m.Arch(Iron, top, half, rail, z - .09f, .09f);
                m.Arch(Brass, top, half + .033f, .021f, z - .102f, .012f);
            }
            else
            {
                m.Panel(merged ? Iron : Stone, 0, (h + top) * .5f, z, half * 2, h - top);
                m.Face(Graphite, new Vector3(-half, top, z), new Vector3(half, top, z),
                    new Vector3(half, top, edge), new Vector3(-half, top, edge));
                m.Box(Iron, 0, top + .07f, z - .045f, 2 * (half + rail), rail, .09f);
                m.Box(Brass, 0, top + .0435f, z - .096f, 2 * (half + .054f), .021f, .012f);
            }

            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign * half;
                Band(m, Graphite, new Vector3(x, 0, sign > 0 ? edge : z), new Vector3(x, 0, sign > 0 ? z : edge), 0, top);
                m.Box(Iron, x + sign * .07f, top * .5f, z - .045f, rail, top, .09f);
                m.Box(Brass, x + sign * .0435f, top * .5f, z - .096f, .021f, top, .012f);
                m.Box(home ? Mint : Brass, x + sign * .095f, 1.67f, z - .098f, .033f, .24f, .016f);
                if (edge - z > 1)
                {
                    float mid = (edge + z) * .5f;
                    m.Box(Iron, x + sign * .017f, top * .5f, mid, .05f, top, .10f);
                    m.Box(Brass, x - sign * .009f, 1.12f, mid, .003f, .13f, .10f);
                }
            }
            if (!home) return;

            // The only wayfinding sign: a small mint arrow pointing back to the desk.
            float y = merged ? 2.82f : arch ? top + .63f : top + .14f;
            if (merged || arch)
                for (int sign = -1; sign <= 1; sign += 2)
                    m.Box(Iron, .18f * sign, (y + .15f + h) * .5f, z - .155f, .018f, h - y - .15f, .018f);
            HomeArrow(m, hall, y, z);
        }

        static void HomeArrow(StationMesh m, Transform hall, float y, float z)
        {
            m.Box(Iron, 0, y, z - .155f, .53f, .31f, .08f);
            m.Panel(Black, 0, y, z - .198f, .48f, .265f);
            m.Panel(Mint, -.056f, y + .014f, z - .201f, .04f, .16f, -45);
            m.Panel(Mint, .056f, y + .014f, z - .201f, .04f, .16f, 45);
            m.Panel(Mint, 0, y - .028f, z - .202f, .04f, .128f);
            Bulb(hall, m.frame * new Vector3(0, 2.10f, z - .30f), 0x51ffaf, .62f, 2.27f);
        }
    }
}
