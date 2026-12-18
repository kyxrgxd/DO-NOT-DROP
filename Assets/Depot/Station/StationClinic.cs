using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        static void WardCeiling(StationMesh m, int i, float h, float y, float span, float length)
        {
            if (i == 4 || i == 9 || i == 12 || i == 15) Footprints(m);
            // Suspended acoustic tiles, lights and dropped rails follow the long axis.
            for (float x = -span * .5f + .6f; x < span * .5f; x += .6f)
                m.Box(Steel, x, h - .019f, 0, .027f, .038f, length);
            for (float z = -length * .5f + 1.2f; z < length * .5f; z += 1.2f)
                m.Box(Steel, 0, h - .012f, z, span, .024f, .033f);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(Teal, k * .82f, .002f, 0, .11f, .004f, length);
                m.Box(White, k * .73f, .002f, 0, .033f, .004f, length);
            }
            if (i == 5 || i == 12 || i == 15)
            {
                var joint = Vector3.up * (y + .17f);
                m.Cylinder(Steel, joint, Vector3.up * h, .079f, .079f);
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 p = new Vector3(k * .65f, y - .18f, .14f * k);
                    m.Cylinder(White, joint, p, .036f, .036f);
                    var frame = m.frame;
                    var origin = m.origin;
                    m.origin += frame * p;
                    m.frame *= Quaternion.Euler(16 * k, 0, 31 * k);
                    m.Cylinder(White, Vector3.zero, Vector3.up * .21f, .453f, .24f, 24);
                    m.Cylinder(Teal, Vector3.down * .038f, Vector3.zero, .443f, .453f, 24);
                    for (int j = 0; j < 8; j++)
                    {
                        float a = j * Mathf.PI * .25f;
                        var lens = new Vector3(Mathf.Cos(a) * .292f, -.072f, Mathf.Sin(a) * .292f);
                        m.Cylinder(j == 2 && k > 0 ? Black : Frost, lens, lens + Vector3.up * .036f, .091f, .081f);
                    }
                    if (k < 0)
                    {
                        // A head mirror with a dark sight hole, like the orderly's.
                        m.Cylinder(Steel, Vector3.down * .08f, Vector3.zero, .188f, .161f, 24);
                        m.Cylinder(Bone, Vector3.down * .09f, Vector3.down * .08f, .151f, .151f, 24);
                        m.Cylinder(Black, Vector3.down * .096f, Vector3.down * .09f, .069f, .069f, 16);
                    }
                    else m.Cylinder(White, Vector3.down * .16f, Vector3.zero, .036f, .041f);
                    m.frame = frame;
                    m.origin = origin;
                }
                return;
            }
            for (int j = -1; j <= 1; j++)
            {
                float z = j * length * .29f;
                m.Box(Steel, 0, (h + y + .112f) * .5f, z, .18f, h - y - .112f, .49f);
                m.Box(White, 0, y + .078f, z, .45f, .085f, 1.34f);
                for (int k = -1; k <= 1; k += 2)
                {
                    m.Cylinder(j != 0 && (k + j == 0 || i == 9) ? Steel : Frost,
                        new Vector3(k * .102f, y, z - .62f), new Vector3(k * .102f, y, z + .62f), .04f, .04f, 8);
                    m.Box(Teal, 0, y + .012f, z + k * .64f, .41f, .112f, .041f);
                }
            }
        }

        static void Footprints(StationMesh m)
        {
            var origin = m.origin;
            var frame = m.frame;
            // The trail narrows to a single bare footprint and stops.
            for (int j = 0; j < 8; j++)
            {
                int k = j % 2 == 0 ? 1 : -1;
                m.origin = origin + frame * new Vector3(k * .10f + j * .049f, .005f, -1.85f + j * .49f);
                m.frame = frame * Quaternion.Euler(90, 8 + k * 7, 0);
                Paint mud = j < 5 ? 0x583f35 : 0x79564b;
                m.Oval(mud, 0, -.076f, 0, .036f, .046f, 9);
                m.Oval(mud, k * .015f, .023f, 0, .047f, .063f, 11);
                for (int toe = 0; toe < 5; toe++)
                    m.Oval(mud, k * (.016f * toe - .02f), .106f - toe * .005f, 0, .008f, .014f, 7);
            }
            m.origin = origin;
            m.frame = frame;
        }

        static void ClinicWall(StationMesh m, Transform hall, int i, int s, float width, ref bool lit)
        {
            if (i == 15 && s >= 4 && width >= 2.36f)
            {
                // Mortuary refrigerator doors with one empty name slot.
                for (int k = -1; k <= 1; k += 2)
                    for (int row = 0; row < 3; row++)
                    {
                        float x = k * .59f, y = .57f + .85f * row;
                        m.Box(Iron, x, y, -.069f, 1.17f, .845f, .138f);
                        if (row == 1 && s == 4 && k > 0)
                        {
                            m.Panel(0x020609, x, y, -.14f, 1.12f, .795f);
                            m.Box(Steel, x, y - .34f, -.187f, 1.07f, .041f, .157f);
                            continue;
                        }
                        m.Box(Steel, x, y, -.155f, 1.12f, .795f, .04f);
                        m.Box(Iron, x - .39f, y, -.196f, .055f, .32f, .043f);
                        m.Panel(Black, x + .14f, y, -.18f, .31f, .172f);
                        if (row != 1 || s != 4) m.Panel(Bone, x + .14f, y, -.182f, .281f, .128f);
                    }
                return;
            }
            if (i is 8 or 12 && s == 7 && width > 1.13f)
            {
                Watcher(m, i);
                return;
            }

            if (width > 1.65f && s == 2 && i is 2 or 4 or 5 or 10 or 12)
            {
                // A folded privacy screen against the wall, clear of the actual floor plan.
                float w = Mathf.Min(width - .14f, 2.4f);
                for (int k = -1; k <= 1; k += 2)
                {
                    m.Box(Steel, k * w * .5f, 1.039f, -.131f, .036f, 2.078f, .043f);
                    m.Box(Steel, k * w * .5f, .044f, -.131f, .11f, .088f, .232f);
                }
                m.Box(Steel, 0, 2.054f, -.131f, w, .034f, .037f);
                int folds = Mathf.CeilToInt(w * 13);
                for (int j = 0; j < folds; j++)
                {
                    var a = new Vector3((j / (float)folds - .5f) * w, 0, j % 2 == 0 ? -.086f : -.179f);
                    var b = new Vector3(((j + 1f) / folds - .5f) * w, 0, j % 2 == 1 ? -.086f : -.179f);
                    Band(m, 0x79a79f, a, b, .26f, 1.71f);
                    Band(m, White, a, b, 1.71f, 1.76f);
                    Band(m, 0xa1c5be, a, b, 1.76f, 2.05f);
                }
                return;
            }
            if (width > 1.09f && !lit && i is 2 or 4 or 6 or 8 or 9 or 12)
            {
                // Chest films. One film shows a foreign object instead of a heart.
                Paint film = Paint.Neon(0x263e50, .58f);
                Paint bone = Paint.Neon(0x8bc4ce, .75f);
                m.Box(Steel, 0, 1.67f, -.056f, 1.05f, 1.05f, .112f);
                m.Panel(Frost, 0, 1.67f, -.114f, .95f, .95f);
                m.Panel(film, 0, 1.67f, -.117f, .806f, .882f);
                m.Panel(bone, 0, 1.66f, -.12f, .057f, .738f);
                for (int k = -1; k <= 1; k += 2)
                {
                    m.Oval(Black, k * .168f, 1.67f, -.122f, .132f, .31f, 16);
                    m.Panel(bone, k * .173f, 1.96f, -.124f, .327f, .039f, k * 11);
                    for (int j = 0; j < 7; j++)
                    {
                        float w = .265f - Mathf.Abs(j - 3) * .018f;
                        float y = 1.891f - j * .069f;
                        m.Panel(bone, k * (w * .5f + .018f), y, -.127f, w, .019f, -k * 12);
                        m.Panel(bone, k * (w + .021f), y - .051f, -.128f, .063f, .018f, -k * 46);
                    }
                }
                if (i % 3 == 2 || i == 4)
                {
                    m.Oval(Paint.Neon(0xe66147, .76f), .09f, 1.6f, -.13f, .106f, .062f, 16);
                    m.Oval(Black, .09f, 1.6f, -.132f, .023f, .057f, 10);
                }
                if (!lit) Bulb(hall, m.origin + m.frame * new Vector3(0, 1.68f, -.46f), 0x92dafd, .73f, 2.84f);
                lit = true;
                return;
            }
            if (s != 1 || width < 1.3f || i == 15) return;
            if ((i + s) % 3 == 0)
            {
                m.Box(White, 0, 1.74f, -.045f, .51f, .51f, .09f);
                m.Panel(Teal, 0, 1.74f, -.091f, .43f, .43f);
                m.Panel(White, 0, 1.74f, -.094f, .12f, .33f);
                m.Panel(White, 0, 1.74f, -.095f, .33f, .12f);
            }
            else if ((i + s) % 3 == 1)
            {
                // Patient chart with torn ECG paper.
                m.Box(Iron, 0, 1.62f, -.018f, .35f, .48f, .036f);
                m.Panel(Bone, 0, 1.61f, -.038f, .308f, .41f, -4);
                m.Box(Steel, 0, 1.82f, -.05f, .19f, .067f, .028f);
                for (int line = 0; line < 8; line++)
                    m.Panel(line == 2 ? Red : Teal, -.021f, 1.744f - line * .033f, -.04f, line % 3 == 0 ? .113f : .19f, .009f, -4);
            }
        }

        static void MedicalFurniture(StationMesh m, int i, FurnitureKind kind, int slot)
        {
            switch (kind)
            {
                case FurnitureKind.Cart:
                case FurnitureKind.Bench:
                    Gurney(m, kind == FurnitureKind.Cart ? .81f : .67f, i);
                    break;
                case FurnitureKind.Lockers:
                    m.Box(Teal, 0, 1.19f, .04f, 1.39f, 2.38f, .76f);
                    m.Box(White, 0, 2.398f, 0, 1.4f, .061f, .84f);
                    for (int k = -1; k <= 1; k += 2)
                        for (int j = 0; j < 7; j++)
                        {
                            float x = k * .335f, y = .245f + j * .32f;
                            m.Box(White, x, y, -.358f, .658f, .303f, .036f);
                            m.Box(Steel, x, y - .057f, -.396f, .243f, .033f, .042f);
                            m.Panel(j == 3 ? Red : Teal, x, y + .054f, -.379f, .133f, .055f);
                        }
                    break;
                case FurnitureKind.Radio:
                    m.Box(Teal, 0, .634f, 0, 1.22f, 1.268f, .76f);
                    m.Panel(White, 0, .86f, -.384f, 1.13f, .655f);
                    Monitor(m, 0, .87f, -.39f);
                    break;
                case FurnitureKind.Drum:
                    if (i == 12 && slot == 0)
                    {
                        // A trolley of oxygen cylinders in the theatre.
                        m.Box(Teal, 0, .146f, 0, .64f, .292f, .64f);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            var foot = new Vector3(k * .154f, .292f, 0);
                            var neck = foot + Vector3.up * .734f;
                            m.Cylinder(k == 1 ? Steel : White, foot, neck, .143f, .143f, 16);
                            m.Cylinder(Teal, neck, neck + Vector3.up * .086f, .143f, .054f, 16);
                            m.Box(Brass, neck.x, 1.174f, 0, .048f, .124f, .043f);
                            m.Disc(Iron, neck.x, 1.196f, -.053f, .089f, .072f, 14);
                            m.Disc(White, neck.x, 1.196f, -.091f, .073f, .01f, 14);
                            m.Panel(Red, neck.x, 1.208f, -.099f, .012f, .083f, k * 38);
                        }
                        break;
                    }
                    m.Box(Teal, 0, .474f, 0, .62f, .853f, .624f);
                    for (int j = 0; j < 3; j++)
                    {
                        m.Box(White, 0, .217f + j * .26f, -.315f, .56f, .241f, .009f);
                        m.Panel(Iron, 0, .217f + j * .26f, -.32f, .145f, .036f);
                    }
                    break;
                case FurnitureKind.Table:
                    m.Box(White, 0, .745f, 0, 1.52f, .074f, .8f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        m.Box(Teal, k * .587f, .358f, 0, .2f, .716f, .679f);
                        m.Box(0x98c6ba, k * .485f, .795f, -.18f, .32f, .024f, .221f);
                    }
                    if (i is 1 or 5 or 9 or 14 || i == 6 && slot > 0)
                    {
                        // Unrolled gauze and a lightly stained kidney dish.
                        m.Box(Bone, 0, .786f, -.06f, .147f, .008f, .58f);
                        m.Cylinder(Bone, new Vector3(-.074f, .868f, .212f), new Vector3(.074f, .868f, .212f), .082f, .082f);
                        m.Cylinder(Walnut, new Vector3(-.075f, .868f, .212f), new Vector3(.075f, .868f, .212f), .024f, .024f);
                        Vector3 tray = new Vector3(.389f, .782f, .167f);
                        m.Cylinder(Steel, tray, tray + Vector3.up * .062f, .117f, .163f, 24);
                        m.Cylinder(0x875546, tray + Vector3.up * .062f, tray + Vector3.up * .063f, .144f, .144f, 24);
                        break;
                    }
                    m.Box(White, 0, 1.015f, .196f, .73f, .47f, .368f);
                    Monitor(m, 0, 1.015f, .01f);
                    break;
                case FurnitureKind.Chair:
                    for (int k = -1; k <= 1; k += 2)
                    {
                        m.Box(Steel, k * .20f, .22f, -.192f, .034f, .44f, .034f);
                        m.Box(Steel, k * .20f, .419f, .192f, .034f, .838f, .034f);
                    }
                    m.Box(Teal, 0, .44f, 0, .48f, .068f, .5f);
                    m.Box(Teal, 0, .765f, .174f, .48f, .261f, .083f);
                    break;
            }
        }

        static void Monitor(StationMesh m, float x, float y, float z)
        {
            m.Panel(Black, x, y, z, .616f, .371f);
            m.Panel(Mint, x - .198f, y, z - .002f, .148f, .012f);
            m.Panel(Mint, x - .098f, y + .062f, z - .003f, .149f, .012f, 70);
            m.Panel(Mint, x - .048f, y + .027f, z - .004f, .207f, .012f, -78);
            m.Panel(Mint, x, y - .034f, z - .005f, .09f, .012f, 53);
            m.Panel(Mint, x + .15f, y, z - .006f, .246f, .012f);
        }

        // Cross-sections of a sheet pulled taut over the head, ribs and feet.
        static readonly float[] ShroudProfile =
        {
            0, .13f, .24f, .245f, .14f, .24f, .29f, .26f, .19f, .162f, .15f,
            .18f, .16f, .12f, .095f, .089f, .154f, .143f, 0
        };

        static void Shroud(StationMesh m, float r)
        {
            Vector3 Fold(int j, int k)
            {
                float t = j / (ShroudProfile.Length - 1f);
                float z = k * .068f;
                float arch = Mathf.Sqrt(Mathf.Max(0, 1 - k * k / 16f));
                float fold = Mathf.Sin(2.6f * j + .77f * k) * .013f;
                float h = .788f + (ShroudProfile[j] + fold + .052f) * arch;
                return new Vector3((r - .089f) * (2 * t - 1), h, z);
            }

            for (int j = 0; j < ShroudProfile.Length - 1; j++)
            {
                Paint cloth = j is 4 or 7 or 13 ? 0xb9b599 : j % 3 == 0 ? 0xd7d1b3 : 0xe4ddc5;
                for (int k = -4; k < 4; k++)
                    m.Face(cloth, Fold(j, k), Fold(j, k + 1), Fold(j + 1, k + 1), Fold(j + 1, k));
            }
        }

        static void Gurney(StationMesh m, float r, int room)
        {
            m.Box(Steel, 0, .25f, 0, 2 * r - .17f, .067f, .51f);
            for (int k = -1; k <= 1; k += 2)
            {
                float x = k * (r - .112f);
                for (int j = -1; j <= 1; j += 2)
                {
                    m.Disc(Black, x, .093f, j * .24f, .093f, .071f, 12);
                    m.Disc(Steel, x, .093f, j * .24f, .047f, .082f, 10);
                    m.Box(Steel, x, .19f, j * .24f, .057f, .187f, .047f);
                    m.Cylinder(Teal, new Vector3(x, .26f, j * .202f), new Vector3(-x, .652f, j * .202f), .026f, .026f, 8);
                    m.Box(Steel, k * (r - .031f), .836f, j * .299f, .043f, .431f, .043f);
                }
                m.Box(Steel, k * (r - .031f), 1.045f, 0, .046f, .052f, .644f);
                m.Box(Teal, 0, .865f, k * .321f, 1.04f, .03f, .031f);
                for (int j = -2; j <= 2; j++) m.Box(Steel, j * .25f, .76f, k * .321f, .023f, .207f, .021f);
            }
            m.Box(Steel, 0, .632f, 0, 2 * r, .056f, .67f);
            m.Box(White, 0, .724f, 0, 2 * r - .104f, .128f, .588f);
            m.Box(0x709a95, .159f, .795f, 0, 2 * r - .51f, .045f, .617f);
            if (room is 2 or 4 or 12 or 15) Shroud(m, r);
            else m.Box(Bone, -r + .264f, .83f, 0, .326f, .106f, .491f, -8);
            if (room != 4 && room != 12) return;
            // Thin drip stand clamped to the foot rail. Leave the view over the mattress open.
            m.Box(Steel, r - .031f, 1.506f, .194f, .023f, .976f, .023f);
            m.Box(Steel, r - .142f, 1.986f, .194f, .265f, .023f, .023f);
            m.Box(White, r - .21f, 1.79f, .194f, .143f, .269f, .053f);
            m.Box(Teal, r - .21f, 1.939f, .194f, .037f, .047f, .025f);
            m.Panel(0x8c3328, r - .21f, 1.741f, .165f, .13f, .147f);
            var start = new Vector3(r - .21f, 1.658f, .194f);
            var mid = start + new Vector3(-.25f, -.54f, -.076f);
            m.Cylinder(0x731c18, start, mid, .007f, .007f, 6);
            m.Cylinder(0x731c18, mid, mid + new Vector3(.089f, -.31f, -.143f), .007f, .007f, 6);
        }
    }
}
