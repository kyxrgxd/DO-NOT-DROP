using UnityEngine;
using Paint = Depot.StationMesh.Paint;
using static Depot.StationMap;

namespace Depot
{
    public sealed partial class Station
    {
        static readonly Paint Walnut = new Paint(0x71412d, 5);
        static readonly Paint Oak = new Paint(0xaf6b39, 5);
        static readonly Paint Teal = new Paint(0x357777, 1);
        static readonly Paint White = new Paint(0xe4ebe2);
        static readonly Paint Frost = Paint.Neon(0xbafffb, 3.2f);

        static float Ceiling(int i, bool clinic) =>
            Mathf.Min(Halls[i].height, i == 15 || i == 12 ? 3.87f : clinic ? 3.28f : i == 4 ? 3.26f : 2.92f);

        void Interior(StationMesh m, Transform hall, int i, bool clinic)
        {
            var plan = Halls[i];
            float h = Ceiling(i, clinic);
            float x = (plan.depth[1] - plan.depth[3]) * .5f;
            float z = (plan.depth[0] - plan.depth[2]) * .5f;
            bool across = plan.depth[1] + plan.depth[3] > plan.depth[0] + plan.depth[2];
            Paint floor = clinic ? new Paint(0x96a6a2, 8) : new Paint(i % 3 == 2 ? 0x865037 : 0x995d3a, 5);
            m.Box(floor, 0, -.055f, 0, ShiftState.Size, .11f, ShiftState.Size);
            m.Box(new Paint(clinic ? 0xc4d1ce : 0xc6ac90, 4), 0, h + .04f, 0, ShiftState.Size, .08f, ShiftState.Size);
            m.origin = new Vector3(x, 0, z);
            if (across) m.frame = Quaternion.AngleAxis(90, Vector3.up);
            float span = plan.depth[across ? 0 : 1] + plan.depth[across ? 2 : 3];
            float length = plan.depth[across ? 1 : 0] + plan.depth[across ? 3 : 2];
            float y = Mathf.Min(h - (clinic ? .22f : .45f), clinic ? 3 : 2.62f);
            if (clinic) WardCeiling(m, i, h, y, span, length);
            else Apartment(m, i, h, y, span, length);
            m.frame = Quaternion.identity;
            m.origin = Vector3.zero;
            int rgb = clinic ? (i == 9 || i == 14 ? 0xff825b : 0xafffee) : (i == 7 || i == 11 ? 0x9cadcf : 0xffb16c);
            intensity[i] = (clinic ? 12 : 8) * (style ? style.pendants : 1);
            pendants[i] = Bulb(hall, new Vector3(x, y - .10f, z), rgb, intensity[i], y + 2.6f, true);
            Bulb(hall, new Vector3(x, y, z), rgb, clinic ? .86f : 1.08f, 4.5f);
        }

        void InteriorWall(StationMesh m, Transform hall, int i, int s, bool open, bool home, bool phone,
            bool clinic, ref bool litWindow)
        {
            var plan = Halls[i];
            int prev = (s + 3) % 4, next = (s + 1) % 4;
            float z = plan.depth[s], cut = plan.cut[s], h = Ceiling(i, clinic);
            float left = plan.cut[prev] - plan.depth[prev], right = plan.depth[next] - cut;
            var frame = m.frame;
            if (cut > 0)
            {
                m.origin = frame * new Vector3(right + cut * .5f, 0, z - cut * .5f);
                m.frame = frame * Quaternion.AngleAxis(45, Vector3.up);
                Section(m, hall, i, s + 4, h, cut * 1.414214f, clinic, false, ref litWindow);
                m.frame = frame;
            }
            if (open)
            {
                float half = HalfDoor(i, s);
                m.origin = frame * new Vector3((left - half) * .5f, 0, z);
                Section(m, hall, i, s, h, -half - left, clinic, false, ref litWindow);
                m.origin = frame * new Vector3((right + half) * .5f, 0, z);
                Section(m, hall, i, s, h, right - half, clinic, false, ref litWindow);
                m.origin = Vector3.zero;
                Passage(m, hall, i + Offset[s] == 0, z, h, half, home, clinic);
                if (clinic && i == 4 && s == 0)
                {
                    m.Box(White, 0, 2.78f, z - .094f, 1.36f, .39f, .12f);
                    m.Panel(Teal, 0, 2.78f, z - .156f, 1.28f, .32f);
                    m.Panel(Frost, -.458f, 2.78f, z - .16f, .079f, .245f);
                    m.Panel(Frost, -.458f, 2.78f, z - .161f, .245f, .079f);
                    m.Label(Paper, "ПРИЁМ", .122f, 2.78f, z - .16f, .189f);
                }
            }
            else
            {
                bool wiring = phone && (LinePhones.Yaw(i) + 180) % 360 == s * 90;
                m.origin = frame * new Vector3((left + right) * .5f, 0, z);
                Section(m, hall, i, s, h, right - left, clinic, wiring, ref litWindow);
            }
            m.origin = Vector3.zero;
        }

        static void Section(StationMesh m, Transform hall, int i, int s, float h, float w, bool clinic,
            bool wiring, ref bool litWindow)
        {
            if (w <= .001f) return;
            Paint trim = clinic ? Teal : Walnut;
            Paint paper = new Paint(i switch
            {
                2 or 5 or 6 => 0xc4bc89,
                4 or 8 or 10 => 0x985452,
                12 or 15 => 0x824453,
                _ => 0x92967a
            }, 6);
            const float dado = .87f;
            m.Panel(clinic ? new Paint(0xc8d4c3, 4) : paper, 0, (h + dado) * .5f, 0, w, h - dado);
            m.Panel(clinic ? new Paint(i % 3 == 2 ? 0x587976 : 0x638d79, 4) : Walnut, 0, dado * .5f, 0, w, dado);
            m.Box(trim, 0, .068f, -.017f, w, .136f, .034f);
            m.Box(trim, 0, h - .087f, -.026f, w, .174f, .052f);
            m.Box(trim, 0, dado, -.031f, w, .095f, .062f);
            m.Panel(clinic ? White : Oak, 0, dado + .025f, -.064f, w, .024f);
            if (!clinic)
            {
                int n = Mathf.CeilToInt(w / .58f);
                for (int j = 0; j < n; j++)
                    m.Box(0x492d26, (j + .5f) * w / n - w * .5f, .48f, -.016f, .044f, .68f, .032f);
            }
            if (wiring || w < .98f) return;

            // Reserve the entire projection of nearby movable furniture before hanging anything.
            float a = -.5f * w + .18f, b = .5f * w - .18f;
            Vector3 axis = m.frame * Vector3.right, forward = m.frame * Vector3.forward;
            foreach (var item in Halls[i].fixtures)
            {
                Vector3 p = new Vector3(item.x, 0, item.z) - m.origin;
                float reach = item.halfX * Mathf.Abs(forward.x) + item.halfZ * Mathf.Abs(forward.z);
                if (Vector3.Dot(p, forward) + reach < -.25f) continue;
                float x = Vector3.Dot(p, axis);
                float r = item.halfX * Mathf.Abs(axis.x) + item.halfZ * Mathf.Abs(axis.z) + .05f;
                if (x + r <= a || x - r >= b) continue;
                if (x < (a + b) * .5f) a = x + r;
                else b = x - r;
            }
            if (b - a < .62f) return;
            m.origin += axis * ((a + b) * .5f);
            if (clinic) ClinicWall(m, hall, i, s, b - a, ref litWindow);
            else HomeWall(m, hall, i, s, b - a, ref litWindow);
        }

        static void Passage(StationMesh m, Transform hall, bool terminal, float z, float h, float half, bool home, bool clinic)
        {
            float top = terminal ? 2.50f : clinic ? 2.43f : 2.21f;
            const float edge = ShiftState.Size * .5f;
            Paint trim = clinic ? Teal : Walnut;
            Paint stripe = clinic ? White : Oak;
            m.Panel(trim, 0, (h + top) * .5f, z, 2 * half, h - top);
            m.Box(trim, 0, top + .066f, z - .047f, 2 * half + .26f, .132f, .094f);
            m.Box(stripe, 0, top + .13f, z - .057f, 2 * half + .30f, .028f, .114f);
            m.Face(trim, new Vector3(-half, top, z), new Vector3(half, top, z),
                new Vector3(half, top, edge), new Vector3(-half, top, edge));
            for (int k = -1; k <= 1; k += 2)
            {
                float x = k * half;
                var a = new Vector3(x, 0, k > 0 ? edge : z);
                var b = new Vector3(x, 0, k > 0 ? z : edge);
                Band(m, trim, a, b, 0, .9f);
                Band(m, clinic ? White : Oak, a, b, .9f, top);
                m.Box(trim, x + k * .064f, top * .5f, z - .044f, .128f, top, .088f);
                m.Box(stripe, x + k * .11f, top * .5f, z - .09f, .024f, top, .024f);
                m.Box(home ? Mint : stripe, x + k * .05f, 1.67f, z - .094f, .03f, .21f, .02f);
            }
            if (home) HomeArrow(m, hall, top + .15f, z);
        }
    }
}
