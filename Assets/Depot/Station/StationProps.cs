using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        void Furnish(StationMesh m, int room, Transform hall, Contract contract)
        {
            var fixtures = StationMap.Halls[room].fixtures;
            for (int index = 0; index < fixtures.Length; index++)
            {
                var item = fixtures[index];
                m.frame = Quaternion.AngleAxis(90 * item.side, Vector3.up);
                m.origin = new Vector3(item.x, 0, item.z);
                if (style && style.TryPlace(hall, room, item)) continue;
                if (contract == Contract.Call) { DomesticFurniture(m, room, item.kind); continue; }
                if (contract == Contract.Living) { MedicalFurniture(m, room, item.kind, index); continue; }
                if (contract == Contract.Return) { YardFurniture(m, room, item.kind); continue; }
                if (contract == Contract.Harbour) { PierFurniture(m, room, item.kind); continue; }
                if (contract == Contract.Cinema) { PalaceFurniture(m, room, item.kind); continue; }
                switch (item.kind)
                {
                    case FurnitureKind.Bench: Bench(m); break;
                    case FurnitureKind.Lockers: Lockers(m, item.x < 0); break;
                    case FurnitureKind.Radio: Radio(m); break;
                    case FurnitureKind.Cart: Cart(m, room == 5 || room == 12); break;
                    case FurnitureKind.Drum: Drum(m, item.x > 2.7f && item.z > 2.6f); break;
                    case FurnitureKind.Table: Table(m, room == 6, room is 4 or 9 or 15); break;
                    case FurnitureKind.Chair: Chair(m); break;
                        // The dispatch desk and its conveyor belong to the terminal wall.
                }
            }
        }

        static void Bench(StationMesh m)
        {
            const float x = 0;
            m.origin -= m.frame * Vector3.forward * 3.505f;
            for (int side = -1; side <= 1; side += 2)
            {
                float leg = x + side * .495f;
                m.Box(Iron, leg, .224f, 3.54f, .073f, .45f, .13f);
                m.Box(Iron, leg, .061f, 3.54f, .096f, .12f, .62f);
                m.Box(Iron, leg, .685f, 3.752f, .062f, .65f, .077f, 0, 9);
                m.Box(Iron, leg, .412f, 3.49f, .071f, .054f, .65f);
            }
            for (int i = 0; i < 5; i++)
            {
                Paint wood = i % 2 == 0 ? 0x9e522d : 0xb86939;
                m.Box(wood, x, .489f, 3.23f + i * .108f, 1.34f, .068f, .093f);
                m.Box(wood, x, .579f + i * .109f, 3.656f + i * .018f, 1.34f, .093f, .068f, 0, 9);
                for (int side = -1; side <= 1; side += 2)
                    m.Disc(Brass, x + side * .495f, .579f + i * .109f, 3.616f + i * .018f, .012f, .02f, 6);
            }
        }

        static void Lockers(StationMesh m, bool left)
        {
            const float x = 0;
            m.origin -= m.frame * Vector3.forward * 3.443f;
            m.Box(Iron, x, 1.206f, 3.51f, 1.365f, 2.411f, .69f);
            m.Box(Brass, x, 2.415f, 3.493f, 1.39f, .033f, .73f);
            for (int j = 0; j < 4; j++)
                for (int k = -1; k <= 1; k++)
                {
                    float a = x + k * .44f, y = j * .547f + .445f;
                    bool missing = (j == 1 && k == 0 && left) || (j == 3 && k == 1 && !left);
                    if (missing)
                    {
                        m.Panel(Black, a, y, 3.16f, .406f, .516f);
                        m.Panel(0x9d8d69, a - .045f, y - .124f, 3.154f, .239f, .064f, -17);
                        continue;
                    }
                    m.Box((j + k) % 2 == 0 ? 0x436962 : 0x395958, a, y, 3.138f, .42f, .526f, .06f);
                    for (int l = 0; l < 3; l++) m.Panel(Black, a, y + .122f + l * .032f, 3.1f, .196f, .014f);
                    m.Panel(Brass, a + .092f, y - .1f, 3.09f, .109f, .109f);
                    m.Box(Iron, a + .085f, y - .097f, 3.059f, .03f, .084f, .064f);
                    m.Panel(Bone, a - .085f, y - .096f, 3.09f, .14f, .075f);
                    m.Label(Black, (10 + 3 * j + k).ToString(), a - .085f, y - .096f, 3.085f, .046f);
                }
        }

        static void Radio(StationMesh m)
        {
            const float x = 0;
            m.origin -= m.frame * Vector3.forward * 3.457f;
            m.Box(Iron, x, .61f, 3.531f, 1.186f, 1.22f, .646f);
            m.Box(0x725440, x, .67f, 3.503f, 1.232f, 1.202f, .686f);
            m.Panel(0x2d2621, x, .65f, 3.15f, 1.02f, .989f);
            for (int j = -7; j <= 7; ++j) m.Box(Brass, x + j * .065f, .585f, 3.125f, .023f, .726f, .032f);
            m.Panel(Amber, x, 1.059f, 3.138f, .628f, .085f);
            for (int n = -8; n <= 8; n++) m.Panel(Iron, x + n * .031f, 1.073f, 3.129f, .007f, (n % 4 == 0 ? .058f : .028f));
            m.Disc(Iron, x - .4f, 1.037f, 3.104f, .06f, .089f);
            m.Disc(Iron, x + .4f, 1.037f, 3.104f, .06f, .089f);
        }

        static void Clock(StationMesh m, float x, float y, float r)
        {
            m.Disc(Iron, x, y, 3.854f, r, .11f, 40);
            m.Disc(Brass, x, y, 3.778f, .954f * r, .068f, 40);
            m.Disc(Paint.Neon(0xf8d598, .68f), x, y, 3.741f, .884f * r, .029f, 40);
            for (int k = 0; k < 60; k++)
            {
                float angle = k * 6 * Mathf.Deg2Rad;
                bool hour = k % 5 == 0;
                float arm = (hour ? .729f : .798f) * r;
                m.Panel(Iron, x - Mathf.Sin(angle) * arm, y + Mathf.Cos(angle) * arm, 3.714f,
                    (hour ? .048f : .016f) * r, (hour ? .199f : .062f) * r, 6 * k);
            }
            m.Label(Iron, "00", x, y - .375f * r, 3.705f, .133f * r);
            m.Panel(Iron, x - .178f * r, y + .094f * r, 3.702f, .546f * r, .076f * r, -28);
            m.Panel(Iron, x + .041f * r, y + .331f * r, 3.699f, .044f * r, .718f * r, -7);
            m.Panel(Red, x - .18f * r, y - .25f * r, 3.695f, .016f * r, .842f * r, -36);
            m.Disc(Brass, x, y, 3.682f, .091f * r, .026f, 12);
        }

        static void Drum(StationMesh m, bool rust)
        {
            var lacquer = new Paint(rust ? 0x984932 : 0x416363, 1);
            m.Cylinder(lacquer, Vector3.up * .03f, Vector3.up * .88f, .30f, .30f, 24);
            for (int j = 0; j < 4; j++)
            {
                float y = j * .29f;
                m.Cylinder(Iron, Vector3.up * y, Vector3.up * (y + .032f), .32f, .32f, 24);
            }
            m.Cylinder(Steel, Vector3.up * .42f, Vector3.up * .48f, .303f, .303f, 24);
            m.Cylinder(lacquer, Vector3.up * .902f, Vector3.up * .91f, .275f, .27f, 24);
            var plug = new Vector3(.13f, .91f, -.11f);
            m.Cylinder(Brass, plug, plug + Vector3.up * .025f, .045f, .04f, 8);
        }

        static void Cart(StationMesh m, bool loaded)
        {
            // Cast-iron wheels, oak deck, tubular handles and a canvas strap.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .535f;
                m.Cylinder(Iron, new Vector3(x, .122f, -.295f), new Vector3(x, .122f, .295f), .037f, .037f);
                for (int end = -1; end <= 1; end += 2)
                {
                    m.Disc(Black, x, .122f, end * .272f, .122f, .075f);
                    m.Disc(Steel, x, .122f, end * .312f, .072f, .014f);
                    m.Disc(Brass, x, .122f, end * .328f, .027f, .021f, 8);
                    m.Box(Iron, x, .20f, end * .213f, .074f, .204f, .042f);
                    var foot = new Vector3(.69f * side, .31f, end * .285f);
                    m.Cylinder(Iron, foot, foot + new Vector3(.084f * side, .75f, 0), .028f, .028f);
                }
                m.Cylinder(Brass, new Vector3(.774f * side, 1.06f, -.315f), new Vector3(.774f * side, 1.06f, .315f), .033f, .033f);
                m.Box(Iron, 0, .285f, .345f * side, 1.54f, .07f, .041f);
            }
            m.Box(Iron, 0, .285f, 0, 1.54f, .056f, .67f);
            for (int k = -2; k <= 2; k++)
                m.Box(k % 2 == 0 ? 0x915737 : 0x784327, 0, .335f, .128f * k, 1.5f, .044f, .122f);
            if (!loaded) return;
            for (int j = 0; j < 3; j++)
            {
                float x = j == 0 ? -.32f : j == 1 ? .32f : -.20f;
                float y = j == 2 ? .912f : .542f;
                m.Box(j == 1 ? 0x9b7750 : 0xb49063, x, y, 0, .59f, .37f, .54f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    m.Box(Iron, x + sign * .16f, y, 0, .033f, .372f, .548f);
                    m.Box(Bone, x, y + .019f, .272f * sign, .20f, .124f, .004f);
                    m.Box(Red, x, y + .049f, .275f * sign, .135f, .015f, .002f);
                }
            }
        }

        static void Table(StationMesh m, bool canteen, bool clockwork = false)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = .645f * sign;
                for (int back = -1; back <= 1; back += 2)
                {
                    var p = new Vector3(x, 0, back * .305f);
                    m.Cylinder(Iron, p, p + Vector3.up * .72f, .022f, .032f, 8);
                    m.Cylinder(Brass, p, p + Vector3.up * .059f, .027f, .027f, 8);
                }
                m.Box(Iron, x, .215f, 0, .028f, .024f, .609f);
                m.Box(Iron, 0, .689f, sign * .314f, 1.27f, .071f, .021f);
            }
            m.Box(0x754127, 0, .742f, 0, 1.52f, .055f, .80f);
            m.Box(canteen ? Bone : new Paint(0x23493e), 0, .775f, 0, 1.50f, .011f, .78f);
            if (clockwork) Escapement(m);
            else if (canteen)
            {
                var place = new Vector3(-.26f, .781f, -.11f);
                m.Cylinder(Bone, place, place + Vector3.up * .026f, .113f, .159f, 20);
                m.Cylinder(0x56402e, place + Vector3.up * .026f, place + Vector3.up * .028f, .119f, .119f, 20);
                var pot = new Vector3(.19f, .781f, .087f);
                m.Cylinder(0xe4c687, pot, pot + Vector3.up * .145f, .062f, .068f, 14);
                m.Cylinder(Iron, pot + Vector3.up * .145f, pot + Vector3.up * .152f, .071f, .071f, 14);
                m.Disc(Iron, .26f, .858f, .087f, .043f, .014f);
            }
            else
            {
                for (int j = 0; j < 3; j++)
                    m.Box(j == 2 ? Bone : 0x945d38, .23f + .013f * j, .794f + j * .026f, 0, .37f, .026f, .25f);
                m.Box(Black, -.31f, .818f, 0, .38f, .072f, .26f);
                m.Box(0x4b5754, -.31f, .882f, .024f, .31f, .058f, .17f);
                m.Cylinder(Iron, new Vector3(-.52f, .946f, .05f), new Vector3(-.10f, .946f, .05f), .048f, .048f);
                m.Box(Bone, -.31f, 1.06f, .061f, .245f, .177f, .008f, 0, 12);
                for (int j = 0; j < 7; j++)
                    m.Box(Brass, -.45f + j * .046f, .869f, -.079f, .031f, .036f, .029f);
            }
        }

        static void Chair(StationMesh m)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = .19f * sign;
                m.Box(Iron, x, .22f, -.18f, .035f, .44f, .035f);
                m.Box(Iron, x, .452f, .194f, .035f, .904f, .035f);
                m.Box(Iron, x, .15f, 0, .024f, .024f, .38f);
                m.Disc(Brass, x, .824f, .138f, .01f, .009f, 8);
            }
            m.Box(0x9b5430, 0, .454f, -.024f, .48f, .046f, .444f);
            m.Box(0x9b5430, 0, .824f, .159f, .48f, .163f, .036f);
        }
    }
}
