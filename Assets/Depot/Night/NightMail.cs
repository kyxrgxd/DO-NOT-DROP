using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class NightPlatform
    {
        static void Pipe(StationMesh m, Paint color, Vector3 start, Vector3 end, float r, int segments = 8)
            => m.Cylinder(color, start, end, r, r, segments);

        static void Engine(StationMesh m, Weather fog)
        {
            // Wrapping bands follow the barrel, the lower pipes taper into its end plate.
            m.Box(Ink, 0, .49f, 3.98f, 2.88f, .38f, 9.42f);
            m.Box(Jade, 0, .72f, 3.98f, 3.13f, .19f, 9.42f);
            m.Box(Brass, 0, .82f, 3.98f, 3.19f, .048f, 9.42f);
            Pipe(m, Jade, V(0, 1.94f, -.35f), V(0, 1.94f, 6.1f), 1.186f, 56);
            for (int i = 0; i < 6; i++)
            {
                float z = -.16f + i * 1.03f;
                m.Disc(Iron, 0, 1.94f, z, 1.211f, .131f, 56);
                m.Disc(Brass, 0, 1.94f, z, 1.218f, .03f, 56);
            }
            // Stack, flared crown and brass whistle.
            m.Cylinder(Ink, V(0, 2.94f, 1.04f), V(0, 3.45f, 1.04f), .49f, .31f, 28);
            m.Cylinder(Iron, V(0, 3.44f, 1.04f), V(0, 4.14f, 1.04f), .31f, .503f, 32);
            Pipe(m, Brass, V(0, 3.89f, 1.04f), V(0, 3.96f, 1.04f), .467f, 32);
            Pipe(m, Ink, V(0, 4.09f, 1.04f), V(0, 4.21f, 1.04f), .55f, 32);
            Pipe(m, Brass, V(0, 4.15f, 1.04f), V(0, 4.18f, 1.04f), .555f, 32);
            for (int i = 0; i < 20; i++) fog.Add(V(0, 4.12f, 1.04f), 1.15f, 1.11f, 1, i / 20f, 0x263336);
            for (int i = 0; i < 2; i++)
            {
                float z = 3.12f + 1.23f * i;
                Pipe(m, Ink, V(0, 3, z), V(0, 3.38f, z), .408f, 24);
                Pipe(m, Brass, V(0, 3.11f, z), V(0, 3.15f, z), .431f, 24);
                m.Cylinder(Jade, V(0, 3.38f, z), V(0, 3.59f, z), .431f, .28f, 24);
                Pipe(m, Gold, V(.54f, 2.94f, z), V(.54f, 3.64f, z), .075f);
                Pipe(m, Brass, V(.54f, 3.49f, z), V(.54f, 3.68f, z), .115f);
            }
            // Deep stepped iron and enamel door with the watchful seal of the bureau.
            m.Disc(Ink, 0, 1.94f, -.38f, 1.274f, .26f, 64);
            m.Disc(Brass, 0, 1.94f, -.52f, 1.24f, .061f, 64);
            m.Disc(Jade, 0, 1.94f, -.558f, 1.199f, .043f, 64);
            m.Disc(Ink, 0, 1.94f, -.607f, 1.079f, .111f, 64);
            m.Disc(Chrome, 0, 1.94f, -.666f, 1.044f, .017f, 64);
            m.Cylinder(Iron, V(0, 1.94f, -.66f), V(0, 1.94f, -.797f), 1.028f, .849f, 64);
            m.Disc(Brass, 0, 1.94f, -.8f, .745f, .02f, 56);
            m.Disc(Ink, 0, 1.94f, -.83f, .713f, .063f, 56);
            m.Disc(Red, 0, 1.94f, -.86f, .67f, .019f, 56);
            m.Disc(0x631F1C, 0, 1.94f, -.874f, .639f, .025f, 56);
            for (int i = 0; i < 36; i++)
            {
                float a = i * 10;
                var r = Quaternion.Euler(0, 0, a) * Vector3.up;
                m.Disc(i % 3 == 0 ? Gold : Chrome, 1.15f * r.x, 1.94f + 1.15f * r.y, -.595f, .031f, .033f, 8);
                if (i % 3 != 0) continue;
                m.Box(Ink, r.x * .97f, 1.94f + r.y * .97f, -.751f, .117f, .224f, .146f, a);
                m.Disc(Brass, r.x * .96f, 1.94f + r.y * .96f, -.836f, .041f, .039f, 8);
            }
            // The lid is inlaid in enamel, with a notched iris over a dark lens.
            for (int k = 0; k < 3; ++k)
            {
                float half = .60f - .045f * k;
                float z = -.898f - .011f * k;
                Paint enamel = k == 0 ? Black : k == 1 ? Gold : Ink;
                Vector3 Lid(int j, int sign)
                {
                    float curve = (j - 12) / 12f;
                    return V(half * curve, 1.94f + sign * half * .55f * (1 - curve * curve), z);
                }
                for (int j = 0; j < 24; ++j)
                    m.Face(enamel, Lid(j, 1), Lid(j + 1, 1), Lid(j + 1, -1), Lid(j, -1));
            }
            m.Disc(Brass, 0, 1.94f, -.934f, .269f, .022f, 48);
            m.Disc(Paint.Neon(0xFD731E, 1.3f), 0, 1.94f, -.95f, .241f, .021f, 48);
            for (int notch = 0; notch < 24; ++notch)
            {
                float a = notch * 15;
                var r = Quaternion.Euler(0, 0, a) * Vector3.up;
                m.Box(Brass, r.x * .224f, 1.94f + r.y * .224f, -.965f, .013f, .047f, .014f, a);
            }
            m.Disc(Black, 0, 1.94f, -.971f, .151f, .02f, 40);
            m.Disc(Bulb, -.077f, 2.035f, -.989f, .037f, .02f, 16);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                for (int j = 0; j < 3; j++)
                {
                    float w = .56f - .109f * j;
                    m.Box(Brass, sign * (.88f + w * .5f), 2.02f - j * .102f, -.689f, w, .064f, .121f, sign * 10);
                }
            }
            m.Label(Gold, "00", 0, 2.401f, -.893f, .118f);
            m.Box(Brass, 0, 1.49f, -.896f, .47f, .022f, .016f);
            m.Box(Gold, 0, 1.49f, -.906f, .076f, .076f, .018f, 45);
            m.Box(Red, 0, .438f, -.785f, 3.13f, .476f, .332f);
            m.Box(Brass, 0, .641f, -.955f, 3.107f, .037f, .024f);
            m.Box(Iron, 0, .153f, -.862f, 2.91f, .156f, .237f);
            m.Box(Ink, 0, .361f, -1.082f, .42f, .367f, .372f);
            m.Box(Chrome, 0, .427f, -1.23f, .27f, .207f, .311f);
            m.Box(Black, .074f, .437f, -1.364f, .127f, .09f, .056f);
            for (int j = -7; j <= 7; j++)
            {
                float x = j * .18f;
                m.Box(0x692523, x, -.083f, -1.013f, .115f, .51f, .124f, -x * 6, 33);
                m.Disc(Chrome, x, .529f, -.959f, .023f, .038f, 8);
            }
            m.Box(Ink, 0, -.309f, -1.173f, 2.957f, .091f, .123f);
            // The main lens sits just above the boiler, distinct from the marker lamps.
            m.Box(Ink, 0, 3.19f, -.435f, .53f, .619f, .628f);
            m.Disc(Iron, 0, 3.256f, -.682f, .385f, .526f, 40);
            m.Disc(Brass, 0, 3.256f, -.962f, .367f, .098f, 40);
            m.Disc(Ink, 0, 3.256f, -1.021f, .319f, .04f, 40);
            m.Disc(Amber, 0, 3.256f, -1.045f, .285f, .028f, 40);
            m.Disc(Bulb, 0, 3.256f, -1.065f, .247f, .029f, 40);
            fog.Lamp(V(0, 3.256f, -1.106f), 3.7f, 0xFFC364);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 1.332f * side;
                m.Disc(Ink, x * .75f, .399f, -1.089f, .174f, .367f);
                m.Disc(Chrome, x * .75f, .399f, -1.26f, .233f, .09f);
                m.Disc(Iron, x * .75f, .399f, -1.308f, .19f, .036f);
                m.Disc(Iron, x, .992f, -.647f, .21f, .377f);
                m.Disc(Brass, x, .992f, -.845f, .183f, .062f);
                m.Disc(Stop, x, .992f, -.887f, .131f, .045f);
                fog.Lamp(V(x, .992f, -.97f), 1.58f, 0xFF3D18);
                Pipe(m, Brass, V(x, 1.14f, -.415f), V(x, 2.93f, -.415f), .037f);
                Pipe(m, Brass, V(x, 2.93f, -.415f), V(x, 2.93f, 5.55f), .037f);
                Pipe(m, Iron, V(x, .82f, -.06f), V(x, 2.149f, -.06f), .083f);
                Pipe(m, Iron, V(x, 2.149f, -.06f), V(x, 2.149f, 5.55f), .083f);
                for (int j = 0; j < 7; j++)
                {
                    float z = .22f + j * 1.17f;
                    Pipe(m, Ink, V(0, .27f, z), V(x, .27f, z), .702f, 24);
                    Pipe(m, Red, V(x, .27f, z), V(x + side * .044f, .27f, z), .629f, 24);
                    Pipe(m, Iron, V(x + side * .044f, .27f, z), V(x + side * .075f, .27f, z), .498f, 24);
                    Pipe(m, Chrome, V(x + side * .075f, .27f, z), V(x + side * .125f, .27f, z), .184f, 16);
                    m.Box(Brass, x + side * .157f, .242f, z, .128f, .116f, 1.174f);
                    if (j < 5) Pipe(m, Brass, V(x, 1.128f, z), V(x, 2.947f, z), .019f);
                }
                for (int j = 0; j < 16; j++) fog.Add(V(side * 1.34f, .014f, -.42f), 1.9f, .89f, 2, j / 16f, 0xB4C7C4);
            }
            // Cab, curved roof, and a trail of occupied and dark compartments.
            m.Box(Jade, 0, 2.013f, 6.867f, 3.05f, 2.89f, 2.781f);
            m.Box(Ink, 0, 3.488f, 6.867f, 3.437f, .161f, 3.188f);
            Pipe(m, Iron, V(0, 3.43f, 5.314f), V(0, 3.43f, 8.43f), .556f, 24);
            for (int j = 0; j < 2; j++)
            {
                float z = 14.32f + j * 11.52f;
                m.Box(Jade, 0, 1.789f, z, 3.022f, 2.813f, 11.21f);
                m.Box(Iron, 0, 3.282f, z, 3.093f, .224f, 11.24f);
                m.Box(Brass, 0, 1.618f, z, 3.073f, .072f, 11.19f);
                for (int i = 0; i < 9; i++)
                {
                    float panel = z - 4.963f + i * 1.24f;
                    m.Box(Ink, 0, 2.33f, panel, 3.111f, 1.115f, 1.046f);
                    m.Box((i + 2 * j) % 5 == 0 ? Iron : Amber, 0, 2.33f, panel, 3.12f, .962f, .942f);
                    m.Box(Iron, 0, 2.485f, panel, 3.133f, .049f, .95f);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(Brass, side * 1.155f, 2.766f, 5.447f, .519f, 1.047f, .088f);
                m.Box(Amber, side * 1.155f, 2.766f, 5.38f, .423f, .937f, .071f);
                m.Box(Brass, side * 1.155f, 2.916f, 5.33f, .443f, .059f, .061f);
                for (int j = 0; j < 2; j++)
                {
                    float z = 6.17f + j * 1.253f;
                    m.Box(Ink, 1.53f * side, 2.616f, z, .056f, 1.305f, 1.144f);
                    m.Box(Amber, 1.569f * side, 2.616f, z, .057f, 1.144f, .992f);
                    m.Box(Iron, 1.604f * side, 2.716f, z, .028f, .042f, 1.013f);
                }
            }
        }
    }
}
