using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        static void Apartment(StationMesh m, int i, float h, float y, float span, float length)
        {
            // A woven runner between the doorways. A wide salon has a full carpet instead.
            float w = Mathf.Min(span - 1.4f, i == 4 || i == 15 ? 3.25f : 1.85f);
            float d = length - 1.6f;
            m.Box(new Paint(0x762832, 7), 0, .003f, 0, w, .006f, d);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(0xd79c59, k * (w * .5f - .06f), .0065f, 0, .046f, .001f, d);
                m.Box(0xd79c59, 0, .0065f, k * (d * .5f - .06f), w - .168f, .001f, .046f);
                m.Box(0x59212a, k * (w * .5f - .125f), .0065f, 0, .079f, .001f, d - .17f);
            }
            if (i is 4 or 8 or 12 or 15) SwitchboardLines(m, h, span, length);
            int arms = i == 4 || i == 12 || i == 15 ? 5 : 1;
            m.Cylinder(Walnut, Vector3.up * (h - .066f), Vector3.up * h, .22f, .3f, 20);
            m.Cylinder(Brass, Vector3.up * y, Vector3.up * h, .02f, .019f, 8);
            for (int j = 0; j < arms; j++)
            {
                float t = Mathf.PI * 2 * j / arms;
                var p = Vector3.up * y;
                if (arms > 1)
                {
                    var q = p + new Vector3(Mathf.Cos(t) * .55f, .06f, Mathf.Sin(t) * .55f);
                    m.Cylinder(Brass, p, q, .017f, .014f, 8);
                    p = q;
                }
                float r = arms == 1 ? .32f : .158f;
                m.Cylinder(Paint.Neon(0xffac5b, .93f), p, p + Vector3.up * .235f, r, r * .52f, 16);
                m.Cylinder(Brass, p, p + Vector3.up * .024f, r + .004f, r, 16);
                m.Cylinder(Lamp, p - Vector3.up * .022f, p, r * .75f, r * .75f, 16);
            }
        }

        // Telephone lines pulled through the ceiling roses of the old flats.
        static void SwitchboardLines(StationMesh m, float h, float span, float length)
        {
            float reach = .36f * length;
            float offset = .25f * span;
            for (int end = -1; end <= 1; end += 2)
            {
                var socket = new Vector3(offset, h, end * reach);
                m.Cylinder(Walnut, socket, socket + Vector3.down * .09f, .20f, .15f);
            }
            for (int line = -1; line <= 1; line++)
            {
                float sag = Mathf.Max(.12f, h - 2.56f - line * .23f);
                var prev = new Vector3(offset + .065f * line, h, -reach);
                for (int j = 1; j <= 14; j++)
                {
                    float t = (j - 7) / 7f;
                    var p = new Vector3(offset + .065f * line + .18f * line * (1 - t * t),
                        h - sag * (1 - t * t), t * reach);
                    m.Cylinder(line == 0 ? 0x7d1d2c : Black, prev, p, .022f, .022f, 7);
                    prev = p;
                }
            }
        }

        static void RotaryDial(StationMesh m)
        {
            m.Box(Walnut, 0, 1.77f, -.046f, .754f, 1.024f, .092f);
            m.Disc(0x6a222b, 0, 1.83f, -.126f, .344f, .088f, 36);
            m.Disc(Brass, 0, 1.83f, -.178f, .304f, .024f, 36);
            m.Disc(Black, 0, 1.83f, -.194f, .158f, .016f);
            m.Disc(Bone, 0, 1.83f, -.204f, .127f, .009f);
            for (int j = 0; j < 10; j++)
            {
                float a = (j * 30 + 24) * Mathf.Deg2Rad;
                m.Oval(Black, .231f * Mathf.Cos(a), 1.83f + .231f * Mathf.Sin(a), -.193f, .043f, .043f, 12);
            }
            m.Box(Steel, .209f, 1.673f, -.209f, .193f, .043f, .037f, -39);
            var p = new Vector3(-.14f, 1.297f, -.074f);
            for (int j = 1; j <= 19; j++)
            {
                float a = j * Mathf.PI / 19;
                var q = new Vector3(-.14f * Mathf.Cos(a), 1.297f - .77f * Mathf.Sin(a), -.107f);
                m.Cylinder(Black, p, q, .019f, .019f, 6);
                p = q;
            }
        }

        static void HomeWall(StationMesh m, Transform hall, int i, int s, float width, ref bool lit)
        {
            if (width > 1.76f && !lit && (s < 4 || i is 12 or 15))
            {
                float w = Mathf.Min(width - .12f, 2.64f);
                float r = w * .5f;
                m.Box(Walnut, 0, 1.79f, -.032f, w, 1.67f, .064f);
                m.Panel(Paint.Neon(0x5482a7, .75f), 0, 1.79f, -.066f, w - .12f, 1.55f);
                if (!lit) m.Oval(Paint.Neon(0xbde4ec, 1.12f), r * .41f, 2.31f, -.069f, .153f, .153f);
                // Across the courtyard only a few flats still have lights on.
                for (int j = -2; j <= 2; j++)
                {
                    float x = w * j * .18f;
                    float roof = 1.55f + ((j + 5) * 3 + i) % 5 * .083f;
                    m.Panel(0x1e3249, x, (roof + 1) * .5f, -.071f, w * .18f, roof - 1);
                    for (int k = 0; k < 4; k++)
                        m.Panel((k + j + i) % 5 == 0 ? Paint.Neon(0xffb762, .87f) : Black, x, roof - .10f - k * .134f,
                            -.073f, .064f, .082f);
                }
                if (i is 12 or 15)
                {
                    // This window is one storey up.
                    float x = -r * .37f;
                    m.Oval(Black, x, 1.447f, -.075f, .286f, .395f, 18);
                    m.Oval(Black, x, 1.897f, -.076f, .149f, .236f, 18);
                    m.Panel(Black, x, 1.21f, -.077f, .426f, .347f);
                    m.Panel(Black, x + .312f, 1.713f, -.077f, .087f, .55f, -23);
                    m.Oval(Black, x + .429f, 1.962f, -.078f, .057f, .081f, 14);
                    for (int j = 0; j < 4; j++) m.Panel(Black, x + .391f + j * .024f, 2.053f, -.079f, .014f, .157f, 10 - 8 * j);
                }
                m.Box(0xe4c598, 0, 1.79f, -.101f, .069f, 1.55f, .034f);
                m.Box(0xe4c598, 0, 2.073f, -.124f, w - .12f, .063f, .035f);
                m.Box(Walnut, 0, .96f, -.108f, w + .10f, .067f, .216f);
                m.Box(Brass, 0, 2.65f, -.157f, w + .12f, .033f, .038f);
                for (int k = -1; k <= 1; k += 2)
                {
                    for (int j = 0; j < 8; j++)
                    {
                        float x = k * (r - .05f - j * .046f);
                        float z = j % 2 == 0 ? -.174f : -.228f;
                        float z2 = j % 2 == 0 ? -.228f : -.174f;
                        float left = k > 0 ? x - .046f : x;
                        float right = left + .046f;
                        float za = k > 0 ? z2 : z, zb = k > 0 ? z : z2;
                        Paint cloth = i is 4 or 12 or 15 ? 0x661c2d : 0x784739;
                        Band(m, cloth, new Vector3(left, 0, za), new Vector3(right, 0, zb), 1.35f, 2.64f);
                        m.Face(cloth, new Vector3(left * .92f, .26f, za), new Vector3(left, 1.35f, za),
                            new Vector3(right, 1.35f, zb), new Vector3(right * .92f, .26f, zb));
                    }
                }
                if (!lit) Bulb(hall, m.origin + m.frame * new Vector3(0, 1.88f, -.5f), 0x86c7ff, 1.34f, 3.8f);
                lit = true;
                return;
            }

            if (i is 4 or 8 or 12 or 15 && s == 6 && width > .84f)
            {
                RotaryDial(m);
                return;
            }
            if (i == 5 || i == 6)
            {
                if (s != 2 || width < 1.04f) return;
                m.Box(Oak, 0, 1.841f, -.101f, 1.028f, .778f, .202f);
                for (int k = -1; k <= 1; k += 2)
                {
                    m.Box(0xced0aa, k * .245f, 1.841f, -.207f, .476f, .702f, .032f);
                    m.Panel(Walnut, k * .245f, 1.911f, -.227f, .374f, .44f);
                    m.Disc(Brass, k * .071f, 1.584f, -.24f, .027f, .025f, 8);
                }
                return;
            }
            if (s != 1 + i % 3 || width < .82f) return;
            // The family portraits disappear one at a time as the rooms get deeper.
            int n = width > 1.55f ? 3 : 1;
            for (int j = 0; j < n; j++)
            {
                float x = (j - (n - 1) * .5f) * .48f;
                float y = 1.72f + ((i + j) % 3) * .10f;
                float tilt = (i + j) % 4 == 0 ? -8 : 0;
                m.Box(Walnut, x, y, -.023f, .43f, .59f, .046f, tilt);
                m.Panel(Brass, x, y, -.048f, .395f, .55f, tilt);
                m.Panel(0xd4ac7d, x, y, -.05f, .35f, .50f, tilt);
                m.Oval(0x624239, x, y, -.052f, .14f, .22f, 20);
                if (i + j >= 15) continue;
                bool child = j == 1;
                Paint coat = j == 0 ? 0x713226 : child ? 0xa59a76 : 0x24272e;
                m.Oval(coat, x, y - .103f, -.054f, child ? .083f : .117f, .084f, 16);
                float eye = y + (child ? -.026f : .067f);
                m.Oval(Black, x, eye - .019f, -.054f, child ? .062f : .078f, child ? .076f : .114f, 16);
                m.Oval(0xc39570, x + .008f, eye - .025f, -.056f, child ? .05f : .062f, child ? .069f : .086f, 16);
                m.Panel(0x351e21, x + .010f, eye, -.058f, .152f, .029f, -8);
                if (j == 2) m.Panel(Black, x, eye + .051f, -.058f, .177f, .047f);
            }
        }

        static void DomesticFurniture(StationMesh m, int i, FurnitureKind kind)
        {
            switch (kind)
            {
                case FurnitureKind.Lockers:
                    if (i == 13)
                    {
                        Bookcase(m);
                        break;
                    }
                    m.Box(Walnut, 0, 1.18f, .025f, 1.34f, 2.36f, .762f);
                    m.Box(Oak, 0, 2.385f, 0, 1.4f, .069f, .84f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        m.Box(Oak, k * .32f, 1.23f, -.365f, .62f, 2.14f, .044f);
                        m.Panel(Walnut, k * .32f, 1.23f, -.39f, .55f, 2.06f);
                        m.Panel(0x84472d, k * .32f, 1.37f, -.392f, .444f, 1.46f);
                        m.Disc(Brass, k * .08f, 1.13f, -.403f, .033f, .029f, 12);
                    }
                    break;
                case FurnitureKind.Cart:
                case FurnitureKind.Bench:
                    if (i == 5) { Kitchen(m); break; }
                    if (i == 10 || i == 12) { Bed(m, i == 12); break; }
                    float r = kind == FurnitureKind.Bench ? .67f : .81f;
                    Paint velvet = i is 4 or 8 or 12 or 15 ? 0x8c3444 : 0x52726d;
                    m.Box(Walnut, 0, .235f, 0, r * 2, .24f, .65f);
                    m.Box(velvet, 0, .698f, .212f, r * 2, .72f, .195f, 0, 5);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        m.Box(velvet, k * (r - .084f), .51f, 0, .168f, .443f, .69f);
                        m.Box(velvet, k * (r - .156f) * .5f, .415f, -.11f, r - .175f, .154f, .474f);
                        m.Box(Walnut, k * (r - .12f), .08f, 0, .127f, .16f, .56f);
                        for (int j = 0; j < 3; j++) m.Disc(Brass, k * (.11f + j * .183f), .817f, .12f, .016f, .03f, 8);
                    }
                    m.Box(0xeac690, .30f, .675f, -.069f, .415f, .398f, .144f, -15, 14);
                    break;
                case FurnitureKind.Drum:
                    m.Box(Walnut, 0, .441f, 0, .61f, .882f, .59f);
                    for (int j = 0; j < 3; j++)
                    {
                        float y = .18f + j * .256f;
                        m.Box(Oak, 0, y, -.299f, .535f, .243f, .024f);
                        m.Panel(Brass, 0, y, -.313f, .172f, .037f);
                    }
                    break;
                case FurnitureKind.Table: Table(m, i != 3 && i != 14); break;
                case FurnitureKind.Radio: Radio(m); break;
                case FurnitureKind.Chair: Chair(m); break;
            }
        }

        static void Kitchen(StationMesh m)
        {
            m.Box(0xbbbea0, 0, .446f, 0, 1.611f, .892f, .713f);
            m.Box(Bone, 0, .922f, 0, 1.62f, .063f, .734f);
            m.Panel(Iron, -.399f, .413f, -.358f, .716f, .56f);
            m.Panel(Black, -.399f, .411f, -.36f, .61f, .418f);
            m.Box(Steel, -.399f, .618f, -.363f, .49f, .048f, .014f);
            for (int j = 0; j < 4; j++)
            {
                m.Disc(Iron, -.693f + .191f * j, .806f, -.363f, .047f, .014f, 10);
                var p = new Vector3(-.564f + (j % 2) * .34f, .953f, -.166f + j / 2 * .333f);
                m.Cylinder(Iron, p, p + Vector3.up * .016f, .134f, .134f, 16);
                if (j == 2)
                {
                    m.Cylinder(Red, p + Vector3.up * .016f, p + Vector3.up * .193f, .116f, .132f, 16);
                    m.Cylinder(Black, p + Vector3.up * .194f, p + Vector3.up * .209f, .138f, .12f, 16);
                    m.Box(Black, p.x, 1.184f, p.z, .084f, .054f, .034f);
                }
            }
            m.Box(Steel, .416f, .963f, 0, .667f, .021f, .464f);
            m.Box(Iron, .416f, .976f, 0, .585f, .008f, .39f);
            m.Box(Steel, .392f, 1.073f, .284f, .044f, .257f, .037f);
            m.Box(Steel, .392f, 1.191f, .18f, .044f, .031f, .238f);
            m.Box(Steel, .392f, 1.153f, .061f, .037f, .084f, .033f);
            m.Panel(Walnut, .392f, .449f, -.358f, .698f, .822f);
            m.Panel(0x90a692, .392f, .456f, -.36f, .654f, .781f);
            m.Panel(Steel, .392f, .739f, -.362f, .21f, .04f);
        }

        static void Bed(StationMesh m, bool child)
        {
            m.Box(Walnut, 0, .308f, 0, 1.61f, .143f, .714f);
            m.Box(Bone, 0, .444f, 0, 1.528f, .144f, .623f);
            m.Box(child ? 0x819ea8 : 0x92383a, .204f, .536f, 0, 1.13f, .069f, .641f);
            m.Box(Bone, -.533f, .57f, 0, .32f, .127f, .51f, -12);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(Oak, k * .77f, .474f, 0, .071f, .948f, .736f);
                if (!child) continue;
                m.Box(Oak, 0, .944f, k * .341f, 1.55f, .054f, .047f);
                for (int j = -7; j <= 7; j++)
                    if (j != 2 || k > 0) m.Box(Oak, j * .095f, .63f, k * .341f, .026f, .62f, .025f);
            }
            if (!child) return;
            // A bear propped up against the pillow.
            m.Disc(0xa56534, -.279f, .672f, 0, .115f, .141f, 14);
            for (int k = -1; k <= 1; k += 2)
                m.Disc(0xa56534, -.279f + .102f * k, .939f, 0, .055f, .079f, 10);
            m.Disc(0xbf8048, -.279f, .866f, 0, .131f, .158f, 16);
            m.Oval(Bone, -.279f, .821f, -.081f, .077f, .052f, 12);
            m.Oval(Black, -.279f, .838f, -.083f, .028f, .018f, 8);
            m.Disc(Black, -.227f, .899f, -.082f, .017f, .012f, 8);
        }

        static void Bookcase(StationMesh m)
        {
            m.Box(Walnut, 0, 1.2f, .19f, 1.39f, 2.4f, .457f);
            for (int k = -1; k <= 1; k += 2) m.Box(Walnut, k * .662f, 1.2f, 0, .074f, 2.4f, .82f);
            for (int row = 0; row < 6; row++)
            {
                float y = .123f + row * .379f;
                m.Box(Oak, 0, y, 0, 1.28f, .046f, .839f);
                for (int j = 0; j < 16; j++)
                {
                    if (row == 3 && j >= 7) break;
                    float x = j * .075f - .563f;
                    float height = .205f + .027f * ((j * 3 + row) % 6);
                    Paint binding = ((j * 7 + row) % 5) switch
                    {
                        0 => 0x662830,
                        1 => 0x456866,
                        2 => 0xb18136,
                        3 => 0x966145,
                        _ => 0x354158
                    };
                    m.Box(binding, x, y + .023f + height * .5f, -.194f, .071f, height, .316f);
                    m.Panel(Brass, x, y + .154f, -.354f, .051f, .018f);
                }
            }
        }
    }
}
