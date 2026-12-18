using UnityEngine;
using Paint = Depot.StationMesh.Paint;
using Random = System.Random;

namespace Depot
{
    public sealed partial class NightPlatform
    {
        // At the last tick the clock recognizes the new porter.
        Transform MakeClockEye()
        {
            var m = new StationMesh();
            m.Oval(Black, 0, 0, 0, .173f, .103f, 64);
            m.Oval(Red, 0, 0, -.002f, .161f, .086f, 64);
            m.Oval(Amber, 0, 0, -.004f, .142f, .075f, 64);
            m.Disc(Iron, 0, 0, -.008f, .072f, .004f, 48);
            m.Disc(Stop, 0, 0, -.012f, .059f, .002f, 48);
            m.Oval(Black, 0, 0, -.014f, .019f, .061f);
            m.Disc(Bulb, -.022f, .032f, -.016f, .009f, .002f);
            return Mount(m, "Не отводи взгляд", ClockCenter + V(0, 0, -.244f));
        }

        static void StationClock(StationMesh m)
        {
            m.Disc(Iron, 0, 0, 0, .59f, .178f, 64);
            m.Disc(Brass, 0, 0, -.091f, .568f, .062f, 64);
            m.Disc(Ink, 0, 0, -.121f, .542f, .038f, 64);
            m.Disc(Gold, 0, 0, -.14f, .497f, .018f, 64);
            m.Disc(Paint.Neon(0xFFE0A6, .89f), 0, 0, -.151f, .483f, .014f, 64);
            m.Disc(Paint.Neon(0xCFAB6D, .7f), 0, 0, -.16f, .372f, .011f, 64);
            m.Disc(Paint.Neon(0xFFE3AE, .9f), 0, 0, -.167f, .367f, .011f, 64);
            for (int j = 0; j < 60; j++)
            {
                float a = j * 6;
                var e = Quaternion.Euler(0, 0, a) * Vector3.up;
                float r = j % 5 == 0 ? .426f : .45f;
                m.Box(Black, e.x * r, e.y * r, -.164f, j % 5 == 0 ? .023f : .009f,
                    j % 5 == 0 ? .086f : .032f, .009f, a);
                if (j % 5 != 0) continue;
                m.Disc(Chrome, e.x * .552f, e.y * .552f, -.128f, .012f, .02f, 8);
                int number = 12 - j / 5;
                m.Label(Black, number.ToString(), e.x * .312f, e.y * .312f, -.175f, .067f);
            }
            m.Label(Black, "ДЕПО", 0, -.158f, -.178f, .031f);
            m.Box(Ink, 0, .113f, -.183f, .037f, .357f, .014f);
            m.Box(Ink, 0, .158f, -.192f, .018f, .49f, .011f);
            m.Box(Ink, 0, .247f, -.193f, .049f, .049f, .014f, 45);
            m.Disc(Ink, 0, 0, -.207f, .048f, .028f);
            m.Disc(Brass, 0, .655f, 0, .107f, .097f);
            m.Disc(Ink, 0, .655f, -.064f, .064f, .082f);
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * .19f;
                Pipe(m, Brass, V(x, .548f, 0), V(x, .868f, 0), .022f);
                Pipe(m, Brass, V(x, .76f, 0), V(x * 1.6f, .87f, 0), .018f);
            }
        }

        static void Quay(StationMesh m, Weather fog)
        {
            // Flush drainage grates and inlaid safety stripe at the edge of the stone.
            m.Box(0x18272A, 5, -.443f, 11, 6.1f, .77f, 42);
            m.Box(new Paint(0x627678, 2), 5, -.049f, 11, 6.1f, .097f, 42);
            m.Box(new Paint(0xFFBB47, 2), 2.185f, .002f, 11, .106f, .006f, 42);
            m.Box(new Paint(0xFFE5AB, 2), 2.28f, .002f, 11, .014f, .006f, 42);
            for (int i = -8; i < 30; i++)
            {
                m.Box(i % 2 == 0 ? 0x495455 : 0x516063, 1.96f, -.124f, i, .132f, .26f, .979f);
                m.Box(0x1C2729, 2.067f, .002f, i, .068f, .007f, .974f);
                for (int j = 0; j < 13; j++)
                    m.Box(Chrome, 2.066f, .007f, i - .452f + j * .076f, .069f, .009f, .023f);
                if (i % 2 == 0) m.Box(Amber, 1.885f, -.122f, i, .018f, .044f, .201f);
            }
            // Iron posts share the clock bracket and a glass canopy.
            for (int i = 0; i < 6; i++)
            {
                float z = ClockCenter.z + 5.25f * i;
                Pipe(m, Jade, V(4.038f, 0, z), V(4.038f, 4.52f, z), .132f, 12);
                m.Cylinder(Iron, V(4.038f, 0, z), V(4.038f, .776f, z), .261f, .172f);
                for (int j = 0; j < 3; j++)
                    Pipe(m, Brass, V(4.038f, .579f + j * .106f, z), V(4.038f, .632f + j * .106f, z), .196f);
                m.Box(Iron, 5.75f, 4.19f, z, 7.14f, .16f, .179f);
                Pipe(m, Iron, V(4, 3.187f, z), V(2.442f, 4.18f, z), .056f);
                Pipe(m, Iron, V(4, 3.187f, z), V(5.901f, 4.18f, z), .056f);
                m.Box(Ink, 2.5f, 4.282f, z, .166f, .304f, 5.25f);
                m.Box(Brass, 2.48f, 4.17f, z, .201f, .035f, 5.25f);
                m.Box(Iron, 5.63f, 4.471f, z, 6.419f, .18f, 5.25f);
                if (i == 0)
                {
                    m.Box(Jade, 3.384f, 3.822f, z, 1.589f, .139f, .139f);
                    m.Box(Brass, 3.384f, 3.87f, z, 1.605f, .027f, .153f);
                    m.Disc(Brass, 2.59f, 3.818f, z, .105f, .183f, 20);
                    continue;
                }
                Pipe(m, Brass, V(2.713f, 3.512f, z), V(2.713f, 4.2f, z), .026f);
                m.Cylinder(Ink, V(2.713f, 3.445f, z), V(2.713f, 3.68f, z), .343f, .104f, 16);
                Pipe(m, Bulb, V(2.713f, 3.297f, z), V(2.713f, 3.453f, z), .186f);
                fog.Lamp(V(2.713f, 3.258f, z), 2.5f, 0xFFC379);
                m.Box(Iron, 6.23f, .436f, z, 2.493f, .121f, .518f);
                m.Box(Jade, 6.23f, .779f, z + .213f, 2.493f, .478f, .091f);
                for (int j = -1; j <= 1; j += 2)
                    m.Box(Ink, 6.23f + j, .206f, z, .086f, .412f, .49f);
            }
            // Track and fasteners, including the return line.
            m.Box(new Paint(0x383C44, 3), -10, -.834f, 9, 24, .29f, 43);
            for (int i = -11; i < 30; i++)
                for (int line = 0; line < 2; line++)
                {
                    float x = -4.47f * line;
                    float z = .704f * i;
                    m.Box(0x382C24, x, -.642f, z, 2.784f, .137f, .279f);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        m.Box(Iron, x + j * .839f, -.555f, z, .353f, .052f, .216f);
                        m.Disc(Chrome, x + j * 1.003f, -.54f, z, .043f, .07f, 6);
                    }
                }
            for (int line = 0; line < 2; line++)
                for (int j = -1; j <= 1; j += 2)
                {
                    float x = -4.47f * line + j * .839f;
                    m.Box(Iron, x, -.508f, 10, .066f, .183f, 40);
                    m.Box(Chrome, x, -.427f, 10, .113f, .058f, 40);
                }
            // Enamel service plaques repeat into the fog.
            for (int i = 0; i < 3; i++)
            {
                float z = 2.56f + i * 8.6f;
                m.Box(Brass, 3.74f, 3.12f, z, 1.618f, .581f, .134f);
                m.Box(Ink, 3.74f, 3.12f, z - .062f, 1.566f, .535f, .069f);
                m.Label(Amber, "ПУТЬ 00", 3.74f, 3.12f, z - .103f, .234f);
                for (int side = -1; side <= 1; side += 2)
                    Pipe(m, Ink, V(3.74f + side * .61f, 3.33f, z), V(3.74f + side * .61f, 4.48f, z), .019f);
            }
        }

        static void Wire(StationMesh m, Vector3 start, Vector3 end, float sag, float thickness)
        {
            Vector3 a = start;
            for (int part = 1; part <= 12; part++)
            {
                float u = part / 12f;
                var b = Vector3.Lerp(start, end, u) - Vector3.up * (sag * 4 * u * (1 - u));
                Pipe(m, Black, a, b, thickness, 5);
                a = b;
            }
        }

        static void Landscape(StationMesh m, Weather fog)
        {
            // The sky is rendered inside a shell. The camera never sees its rear wall.
            var sky = new Paint(0xFFFFFF, 9);
            m.Face(sky, V(-86, -30, 78), V(-86, 61, 78), V(86, 61, 78), V(86, -30, 78));
            m.Face(sky, V(-86, -30, -66), V(-86, 61, -66), V(-86, 61, 78), V(-86, -30, 78));
            m.Face(sky, V(86, -30, 78), V(86, 61, 78), V(86, 61, -66), V(86, -30, -66));
            m.Face(sky, V(-86, 61, -66), V(86, 61, -66), V(86, 61, 78), V(-86, 61, 78));
            var random = new Random(2300);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 52; i++)
                {
                    float z = Range(16, 54), x = Range(-62, 19);
                    float y = Range(2, 7) * (.48f + z * .019f);
                    float w = Range(2.9f, 8.5f);
                    if (j == 0)
                    {
                        m.Box(0x14232B, x, y * .5f - 1, z, w, y + 2, 4.1f);
                        if (i % 3 == 0)
                        {
                            m.Cylinder(Ink, V(x, y - 1, z), V(x, y + 5, z), .473f, .311f);
                            Pipe(m, Red, V(x, y + 4.37f, z), V(x, y + 4.74f, z), .344f);
                            Pipe(m, Stop, V(x, y + 5, z), V(x, y + 5.14f, z), .127f);
                        }
                        for (int k = 0; k < 6; k++)
                            if (random.Next(4) == 0) m.Box(Amber, x + (k - 2.5f) * w * .14f, y - 1.11f, z - 2.07f, .336f, .455f, .103f);
                    }
                    else if (x < -4)
                    {
                        for (int k = 0; k < 4; k++)
                            m.Cylinder(Black, V(x, y * k * .191f, z), V(x, y * (.58f + k * .191f), z), y * (.27f - .038f * k), .031f, 7);
                    }
                }
            // Long catenaries lead back towards the quiet yard.
            for (int i = 0; i < 5; i++)
            {
                float z = 1.5f + i * 9.985f;
                Pipe(m, Iron, V(-5.77f, -1, z), V(-5.77f, 6.97f, z), .147f);
                m.Box(Iron, -5.77f, 6.536f, z, 2.71f, .128f, .079f);
                m.Box(Iron, -5.77f, 5.808f, z, 2.033f, .128f, .079f);
                for (int j = -1; j <= 1; j += 2)
                {
                    float x = -5.77f + j * 1.13f;
                    Pipe(m, Chrome, V(x, 6.524f, z), V(x, 6.779f, z), .068f);
                    Wire(m, V(x, 6.73f, z), V(x, 6.73f, z + 9.985f), .526f, .024f);
                }
                if (i < 2)
                {
                    Wire(m, V(-5.77f, 6.14f, z), V(5.13f, 5.27f, z + 2), 1.234f, .023f);
                    Wire(m, V(-5.77f, 6.41f, z), V(5.13f, 5.35f, z + 2), 1.197f, .014f);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float z = 1.7f + 9.55f * i;
                Pipe(m, Iron, V(-3.79f, -1, z), V(-3.79f, 3.98f, z), .086f);
                m.Box(Ink, -3.79f, 3.36f, z, .414f, 1.191f, .338f);
                for (int j = 0; j < 3; j++)
                {
                    float h = 3.03f + j * .337f;
                    m.Disc(j == 2 ? Stop : Black, -3.79f, h, z - .214f, .126f, .136f);
                    m.Box(Ink, -3.79f, h + .16f, z - .287f, .359f, .038f, .359f);
                }
                fog.Lamp(V(-3.79f, 3.7f, z - .32f), 1.79f, 0xFF3A1B);
            }
            for (int i = 0; i < 850; i++)
            {
                float r = Range(.005f, .023f);
                bool mist = i < 236;
                fog.Add(V(Range(-6.5f, 4.9f), Range(-.4f, 7.5f), Range(-6.3f, 8.8f)), mist ? r : .008f,
                    mist ? r : Range(.075f, .192f), mist ? 3 : 4, Range(0, 1), mist ? 0xFFEABC : 0xBCE5FA);
            }
        }
    }
}
