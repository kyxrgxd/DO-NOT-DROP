using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        // Four recessed escapements and the stopped clock on the floor are baked into hall 15.
        // A watchmaker's bench. The same offset pupil later fills a clock tower.
        static void Escapement(StationMesh m)
        {
            m.Box(Walnut, 0, .825f, .08f, .98f, .09f, .408f);
            m.Box(Brass, 0, .88f, .08f, .91f, .026f, .37f);
            m.Disc(Iron, -.08f, 1.21f, .14f, .365f, .158f, 40);
            for (int j = 0; j < 20; j++)
            {
                float a = j * 18 * Mathf.Deg2Rad;
                float x = -Mathf.Sin(a), y = Mathf.Cos(a);
                m.Box(Brass, -.08f + .354f * x, 1.21f + .354f * y, .056f, .043f, .087f, .061f, j * 18);
                if (j % 4 == 0) m.Box(Brass, -.08f + .19f * x, 1.21f + .19f * y, .024f, .035f, .29f, .042f, j * 18);
            }
            m.Disc(Brass, -.08f, 1.21f, 0, .18f, .051f);
            ClockEye(m, -.08f, 1.21f, -.028f);
            m.Disc(Brass, .308f, 1.018f, .024f, .151f, .062f);
            m.Disc(Iron, .308f, 1.018f, -.011f, .126f, .011f);
            m.Disc(Brass, .308f, 1.018f, -.018f, .036f, .013f);
            for (int j = 0; j < 3; j++) m.Box(Brass, .308f, 1.018f, -.022f, .018f, .26f, .008f, j * 60);
        }

        static void ClockEye(StationMesh m, float x, float y, float z)
        {
            m.Disc(Black, x, y, z, .158f, .031f);
            m.Oval(Amber, x, y, z - .017f, .134f, .096f, 24);
            m.Oval(0x854220, x + .012f, y, z - .019f, .09f, .09f, 20);
            m.Oval(Black, x + .012f, y, z - .021f, .039f, .083f, 16);
            m.Oval(Lamp, x - .027f, y + .043f, z - .023f, .021f, .019f, 10);
        }

        static void ClockHall(StationMesh m)
        {
            var plan = StationMap.Halls[15];
            Paint dark = new Paint(0x192f35, 1);
            Paint copper = new Paint(0x995632, 1);
            Paint glass = Paint.Neon(0xf38534, .94f);
            m.origin = Vector3.zero;
            for (int i = 0; i < 60; i++)
            {
                m.frame = Quaternion.AngleAxis(i * 6, Vector3.up);
                bool hour = i % 5 == 0;
                m.Box(hour ? Brass : dark, 0, .002f, 2.40f, hour ? .125f : .042f, .004f, hour ? .41f : .17f);
                m.Box(dark, 0, .002f, 2.81f, .296f, .004f, .114f);
                m.Box(Brass, 0, .002f, 2.94f, .308f, .004f, .038f);
                if (hour) m.Box(copper, 0, .002f, 2f, .065f, .004f, .11f);
            }
            m.frame = Quaternion.AngleAxis(-62, Vector3.up);
            m.Box(dark, 0, .002f, .81f, .13f, .004f, 1.62f);
            m.frame = Quaternion.AngleAxis(-7, Vector3.up);
            m.Box(copper, 0, .002f, .98f, .065f, .004f, 1.96f);
            m.Cylinder(Brass, Vector3.up * .004f, Vector3.up * .007f, .16f, .16f, 32);

            for (int side = 0; side < 4; side++)
            {
                m.frame = Quaternion.AngleAxis(side * 90 + 45, Vector3.up);
                float forward = plan.depth[side], right = plan.depth[(side + 1) % 4];
                float z = (forward + right - plan.cut[side]) * .70710678f;
                m.origin = m.frame * new Vector3((right - forward) * .70710678f, 0, z);
                m.Box(dark, 0, 2.54f, -.024f, 2.63f, 5.08f, .048f);
                m.Box(Black, 0, 2.32f, -.056f, 2.30f, 4.22f, .024f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    m.Box(copper, sign * 1.22f, 2.50f, -.075f, .066f, 4.91f, .055f);
                    m.Box(Brass, sign * 1.032f, 1.32f, -.10f, .052f, 2.24f, .049f);
                    m.Box(glass, sign * .85f, 1.23f, -.082f, .055f, 1.99f, .025f);
                }
                for (int i = 0; i < 12; i++)
                    m.Box(i % 3 == 0 ? copper : Iron, 0, .31f + i * .15f, -.125f, 1.43f, .074f, .09f, 0, -22);
                m.Disc(copper, 0, 3.17f, -.118f, 1.102f, .098f, 48);
                m.Disc(dark, 0, 3.17f, -.18f, 1.035f, .072f, 48);
                m.Disc(glass, 0, 3.17f, -.224f, .927f, .024f, 48);
                m.Disc(Black, 0, 3.17f, -.249f, .789f, .022f, 40);
                for (int k = 0; k < 18; k++)
                {
                    float roll = k * 20 + side * 4;
                    float angle = roll * Mathf.Deg2Rad;
                    float sx = -Mathf.Sin(angle), sy = Mathf.Cos(angle);
                    m.Box(dark, sx * .875f, 3.17f + sy * .875f, -.274f, .084f, .30f, .034f, roll);
                    if (k % 3 == 0)
                        m.Box(copper, sx * .50f, 3.17f + sy * .50f, -.288f, .103f, .65f, .05f, roll);
                }
                m.Disc(Brass, 0, 3.17f, -.302f, .252f, .086f, 24);
                m.Disc(Black, 0, 3.17f, -.356f, .178f, .044f, 24);
                if (side == 0) ClockEye(m, 0, 3.17f, -.381f);
            }
            m.origin = Vector3.zero;
            m.frame = Quaternion.identity;
        }

        // The original resting place stays marked even if the player joins mid-shift.
        static void ScatteredTickets(StationMesh m, int room, Vector3 origin)
        {
            var plan = StationMap.Halls[room];
            var rng = new System.Random(140 + room);
            Paint stub = new Paint(0xe4c289);
            Paint seal = new Paint(0xa32f20);
            for (int i = 0; i < 26; i++)
            {
                float distance = .31f + i * .071f;
                float angle = i * 2.4f + (float)rng.NextDouble() * .23f;
                Vector3 p = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                if (p.z > plan.depth[0] - .2f || p.z < .2f - plan.depth[2] ||
                    p.x > plan.depth[1] - .2f || p.x < .2f - plan.depth[3]) continue;
                if (Mathf.Abs(p.z) > .9f && Mathf.Abs(p.x) > .9f && room != 15) continue;
                m.origin = p + Vector3.up * (.009f + (i % 7) * .0007f);
                m.frame = Quaternion.Euler(90, rng.Next(360), 0);
                m.Panel(i % 4 == 0 ? Bone : stub, 0, 0, 0, .20f, .098f);
                m.Panel(i % 3 == 0 ? Iron : seal, -.074f, 0, -.00025f, .025f, .098f);
                m.Panel(Iron, .01f, .016f, -.00025f, .10f, .012f);
                m.Panel(Iron, -.007f, -.013f, -.00025f, .066f, .006f);
                m.Panel(seal, .067f, -.015f, -.00025f, .026f, .029f, -15);
            }
            m.origin = Vector3.zero;
            m.frame = Quaternion.identity;
        }
    }
}
