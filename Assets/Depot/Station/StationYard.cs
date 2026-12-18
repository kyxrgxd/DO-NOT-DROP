using UnityEngine;
using Paint = Depot.StationMesh.Paint;
using static Depot.StationMap;

namespace Depot
{
    // At the end of the line the tracks share the walkable plane. Every visible
    // branch leads through a real opening, including on a different host seed.
    public sealed partial class Station
    {
        static readonly Paint Oxide = new Paint(0xac4826, 1);
        static readonly Paint Soot = new Paint(0x282c33, 4);
        static readonly Paint Rivet = new Paint(0xb39973, 1);
        static readonly Paint StopGlass = Paint.Neon(0xff3722, 4.2f);
        static readonly Paint TrackGold = Paint.Neon(0xffac41, 1.5f);

        void YardFloor(StationMesh m, Transform hall, int i, ShiftState state)
        {
            var plan = Halls[i];
            float h = plan.height;
            bool high = h > 4.5f;
            bool signal = i == 3 || i == 12 || i == state.junction;
            bool warm = i is 1 or 5 or 7 or 8 or 10 or 14;
            m.Box(new Paint(0x62615b, 4), 0, -.05f, 0, ShiftState.Size, .10f, ShiftState.Size);
            m.Box(Soot, 0, h + .04f, 0, ShiftState.Size, .08f, ShiftState.Size);
            for (int s = 0; s < 4; ++s)
            {
                if ((state.doors[i] & 1 << s) == 0) continue;
                m.frame = Quaternion.AngleAxis(90 * s, Vector3.up);
                float start = signal || i == 15 ? 1.51f : .89f;
                float length = ShiftState.Size * .5f - start;
                float middle = start + length * .5f;
                m.Box(Soot, 0, .001f, middle, 1.77f, .002f, length);
                for (int k = 0; k < 7; ++k)
                    m.Box(k % 2 == 0 ? Walnut : new Paint(0x654332, 5),
                        0, .005f, start + (k + .5f) * length / 7, 1.63f, .007f, .19f);
                for (int side = -1; side <= 1; side += 2)
                {
                    m.Box(Iron, side * .61f, .012f, middle, .14f, .01f, length);
                    m.Box(Steel, side * .61f, .022f, middle, .072f, .011f, length);
                    m.Box(Brass, side * .85f, .004f, middle, .037f, .005f, length);
                }
            }

            // Turntables use a raised lip with a level walk-through centre.
            m.frame = Quaternion.identity;
            float radius = signal || i == 15 ? 1.59f : 1.07f;
            m.Cylinder(Iron, Vector3.zero, .031f * Vector3.up, radius, radius, 48);
            m.Cylinder(Rivet, .031f * Vector3.up, .035f * Vector3.up, radius - .04f, radius - .04f, 48);
            m.Cylinder(Graphite, .035f * Vector3.up, .038f * Vector3.up, radius - .07f, radius - .07f, 48);
            for (int j = 0; j < 20; ++j)
            {
                m.frame = Quaternion.AngleAxis(j * 18, Vector3.up);
                m.Box(j % 5 == 0 ? Brass : Iron, 0, .04f, radius - .20f, .044f, .005f, .19f);
            }

            // Different roof spans over the two sheds, interlocking side galleries and roundhouse.
            bool across = plan.depth[1] + plan.depth[3] > plan.depth[0] + plan.depth[2];
            m.frame = across ? Quaternion.AngleAxis(90, Vector3.up) : Quaternion.identity;
            float span = plan.depth[across ? 0 : 1] + plan.depth[across ? 2 : 3];
            float lengthwise = plan.depth[across ? 1 : 0] + plan.depth[across ? 3 : 2];
            float x = span * .5f - plan.depth[across ? 0 : 3];
            float z = lengthwise * .5f - plan.depth[across ? 3 : 2];
            float reach = Mathf.Min(1.54f, span * .31f);
            float drop = high ? .70f : .31f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float pipe = x + sign * reach;
                m.Cylinder(sign == 1 ? Oxide : Steel, new Vector3(pipe, h - .18f, z - lengthwise * .5f),
                    new Vector3(pipe, h - .18f, z + lengthwise * .5f), .129f, .129f);
                for (int j = -2; j <= 2; ++j)
                    m.Disc(Iron, pipe, h - .18f, z + lengthwise * j * .20f, .17f, .069f, 12);
                float at = z + lengthwise * sign * .28f;
                m.Box(Iron, x, h - drop, at, span, .15f, .23f);
                m.Box(Oxide, x, h - drop - .08f, at, span, .048f, .29f);
                if (high)
                    for (int j = 0; j < 10; j++)
                    {
                        float a = x + span * (j * .1f - .5f);
                        var start = new Vector3(a, h - drop, at);
                        var end = new Vector3(a + .1f * span, h, at);
                        if ((j & 1) != 0) (start.y, end.y) = (end.y, start.y);
                        m.Cylinder(Rivet, start, end, .057f, .057f, 6);
                    }
            }

            m.frame = Quaternion.identity;
            float y = Mathf.Min(h - .35f, 3.78f);
            float offset = signal ? 1.55f : i == 15 ? -1.02f : 0;
            var atLamp = new Vector3(offset, y, i == 15 ? .35f : 0);
            m.Cylinder(Iron, atLamp, atLamp + Vector3.up * (h - y), .026f, .026f);
            m.Cylinder(Oxide, atLamp, atLamp + Vector3.up * .21f, .44f, .123f, 24);
            m.Cylinder(warm ? Lamp : Tube, atLamp - .081f * Vector3.up, atLamp, .19f, .32f, 24);
            int colour = warm ? 0xff9557 : 0x92d8ea;
            intensity[i] = (high || signal ? 13 : 7.5f) * (style ? style.pendants : 1);
            pendants[i] = Bulb(hall, atLamp - Vector3.up * .15f, colour, intensity[i], y + 3.3f, true);
            Bulb(hall, atLamp - Vector3.up * .24f, colour, 1.22f, 5.2f);
        }

        void YardWall(StationMesh m, Transform hall, int i, int s, bool open, bool home)
        {
            var plan = Halls[i];
            int prev = (s + 3) % 4;
            float z = plan.depth[s], cut = plan.cut[s];
            float left = plan.cut[prev] - plan.depth[prev], right = plan.depth[(s+1)%4] - cut;
            var frame = m.frame;
            if (cut > 0)
            {
                m.origin = frame * new Vector3(right + cut * .5f, 0, z - cut * .5f);
                m.frame = frame * Quaternion.AngleAxis(45, Vector3.up);
                if (i == 15 && s == 0) Engine(m, hall, cut * 1.414214f, plan.height);
                else Cladding(m, i, cut * 1.414214f, false);
                m.frame = frame;
            }

            if (open)
            {
                float half = HalfDoor(i, s);
                m.origin = frame * new Vector3((left - half) * .5f, 0, z);
                Cladding(m, i, -half - left, false);
                m.origin = frame * new Vector3((right + half) * .5f, 0, z);
                Cladding(m, i, right - half, false);
                m.origin = Vector3.zero;
                Portal(m, hall, i, s, z, half, home, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (half + .069f);
                    for (int k = 0; k < 4; k++)
                        m.Panel(Brass, x, .36f + k * .19f, z - .107f, .111f, .069f, 30 * side);
                }
            }
            else
            {
                m.origin = frame * new Vector3((left + right) * .5f, 0, z);
                Cladding(m, i, right - left, true);
            }
            m.origin = Vector3.zero;
        }

        static void Cladding(StationMesh m, int i, float width, bool closed)
        {
            if (width <= .001f) return;
            float h = Halls[i].height;
            Paint lower = i is 3 or 12 or 15 ? Oxide : i is 1 or 4 or 8 or 13 ? Teal : Iron;
            m.Panel(Soot, 0, h * .5f, 0, width, h);
            m.Panel(lower, 0, .62f, -.004f, width, 1.24f);
            m.Panel(new Paint(0x88928f,4), 0, 1.94f, -.004f, width, 1.40f);
            m.Box(Black, 0, .11f, -.021f, width, .22f, .042f);
            m.Box(Rivet, 0, 1.19f, -.015f, width, .048f, .03f);
            m.Box(Iron, 0, 2.67f, -.053f, width, .18f, .106f);
            if (width < .6f) return;
            int panels = Mathf.Max(1, Mathf.RoundToInt(width / 1.34f));
            for (int j = 0; j < panels; j++)
            {
                float at = width * ((j + .5f) / panels - .5f);
                if (j > 0) m.Box(Iron, at - width / panels * .5f, h * .5f, -.023f, .073f, h, .046f);
                if (h > 4.2f)
                {
                    m.Panel(Iron, at, h - .84f, -.014f, width / panels - .12f, 1.08f);
                    m.Panel((i + j) % 4 == 2 ? Paint.Neon(0x7aaab8, .6f) : Black, at, h - .84f, -.02f, width / panels - .21f, .93f);
                    m.Panel(Iron, at, h - .84f, -.025f, .046f, .95f);
                    m.Panel(Iron, at, h - .75f, -.025f, width / panels - .20f, .047f);
                }
                if (!closed) continue;
                if (i is 1 or 4 or 8 or 13)
                    CoachWindow(m, at, width / panels - .14f, i + j);
                else if (j == panels / 2)
                {
                    m.Panel(Iron, at, 1.94f, -.018f, .78f, .72f);
                    m.Label(Paper, i.ToString("00"), at, 1.94f, -.024f, .41f);
                }
                else
                    for (int k = 0; k < 9; k++)
                        m.Box(Iron, at, 1.59f + k * .075f, -.026f, width/panels - .26f, .044f, .04f, 0, -16);
            }
        }

        // Silhouettes in the dark glass turn towards the inspection pit.
        static void CoachWindow(StationMesh m, float x, float width, int index)
        {
            m.Panel(Iron, x, 1.91f, -.018f, width, 1.20f);
            m.Panel(Black, x, 1.91f, -.021f, width - .075f, 1.11f);
            bool lit = index % 4 != 3;
            m.Panel(lit ? Paint.Neon(0xff9c53, .78f) : Soot, x, 1.91f, -.024f, width - .14f, .98f);
            m.Panel(Iron, x, 2.22f, -.026f, width - .10f, .051f);
            if (index % 5 == 0) return;
            x += Mathf.Sin(index * 17) * .093f;
            float y = 1.96f + Mathf.Cos(index * 7) * .12f;
            m.Oval(Black, x, y, -.029f, .118f, .178f);
            m.Panel(Black, x, .5f * (y + 1.46f), -.030f, .11f, y - 1.46f);
            m.Oval(Black, x, 1.48f, -.031f, .29f, .14f);
            if (index % 2 == 0)
                for (int side = -1; side <= 1; side += 2)
                    m.Oval(Lamp, x + .054f * side, y + .021f, -.033f, .013f, .017f, 8);
        }
    }
}
