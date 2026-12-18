using UnityEngine;

namespace Depot
{
    // One replacement per editable footprint. Keep moving parts high enough
    // to clear the bench and trolley wheels, never over the walking axes.
    public sealed partial class Station
    {
        static void YardFurniture(StationMesh m, int room, FurnitureKind kind)
        {
            switch (kind)
            {
                case FurnitureKind.Bench:
                    Bench(m);
                    break;
                case FurnitureKind.Chair:
                    Chair(m);
                    break;
                case FurnitureKind.Lockers:
                    Compressor(m);
                    break;
                case FurnitureKind.Cart:
                    Cart(m, false);
                    Axle(m);
                    break;
                case FurnitureKind.Drum:
                    Cable(m);
                    break;
                case FurnitureKind.Table:
                    if (room == 15) Table(m, true);
                    else PointsDesk(m);
                    break;
                case FurnitureKind.Radio:
                    // The brake wheel is free-standing, so it remains visible from behind.
                    m.Box(Iron, 0, .13f, 0, 1.22f, .26f, .78f);
                    m.Box(Oxide, 0, .61f, 0, .31f, .98f, .37f);
                    m.Disc(Iron, 0, 1.21f, 0, .218f, .56f);
                    m.Disc(Brass, 0, 1.21f, -.222f, .505f, .065f, 32);
                    m.Disc(Soot, 0, 1.21f, -.225f, .457f, .068f, 32);
                    for (int j = 0; j < 4; j++)
                        m.Box(Oxide, 0, 1.21f, -.236f, .089f, .93f, .119f, j * 45 + 17);
                    m.Disc(Steel, 0, 1.21f, -.295f, .134f, .086f, 8);
                    m.Disc(Black, .339f, 1.105f, -.323f, .036f, .136f);
                    break;
            }
        }

        static void Cable(StationMesh m)
        {
            for (int i = 0; i < 2; i++)
            {
                float y = .43f * i;
                m.Cylinder(Oak, Vector3.up*y, Vector3.up*(y+.038f), .312f, .312f, 16);
                for (int j = 0; j < 8; j++)
                {
                    float band = y + .038f + .043f*j;
                    m.Cylinder(j % 3 == 0 ? Iron : Black, Vector3.up * band, Vector3.up * (band+.04f), .26f, .251f);
                }
                m.Cylinder(Oak, Vector3.up*(y+.38f), Vector3.up*(y+.43f), .312f, .312f, 16);
            }
            m.Cylinder(Iron, Vector3.up*.86f, Vector3.up*.872f, .097f, .097f);
            m.Cylinder(Black, Vector3.up*.872f, Vector3.up*.876f, .066f, .066f);
        }

        static void Axle(StationMesh m)
        {
            m.Cylinder(Steel, new Vector3(-.69f,.67f,0), new Vector3(.69f,.67f,0), .096f, .096f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.Cylinder(Iron, new Vector3(.39f*sign,.67f,0), new Vector3(.51f*sign,.67f,0), .304f, .304f, 24);
                m.Cylinder(Oxide, new Vector3(.38f*sign,.67f,0), new Vector3(.52f*sign,.67f,0), .245f, .245f, 24);
                m.Cylinder(Iron, new Vector3(.32f*sign,.67f,0), new Vector3(.59f*sign,.67f,0), .12f, .12f);
                for (int side = -1; side <= 1; side += 2)
                    m.Box(Oak, .46f*sign, .412f, .224f*side, .204f, .106f, .19f, 0, -side*26);
            }
        }

        static void Compressor(StationMesh m)
        {
            m.Box(Iron, 0, .13f, 0, 1.37f, .26f, .81f);
            for (int j = -1; j <= 1; j++)
            {
                float x = .448f * j;
                var bottom = new Vector3(x, .26f, .089f);
                var cap = new Vector3(x, j == 0 ? 1.95f : 1.66f, .089f);
                m.Cylinder(j == 0 ? Oxide : Teal, bottom, cap, .208f, .208f, 16);
                m.Cylinder(Steel, cap, cap + .125f * Vector3.up, .208f, .103f, 16);
                m.Cylinder(Iron, cap + .125f * Vector3.up, new Vector3(x,2.24f,.089f), .045f, .045f);
                for (int k = 0; k < 2; k++)
                    m.Disc(Brass, x, 1.36f, -.23f+k*.078f, .168f, .086f);
                m.Disc(Bone, x, 1.36f, -.277f, .134f, .012f);
                m.Panel(Black, x + .012f*j, 1.38f, -.288f, .016f, .168f, -j*42);
                m.Disc(Oxide, x, 1.36f, -.295f, .029f, .019f, 8);
                m.Box(Black, x, .48f, -.112f, .241f, .138f, .033f);
                m.Label(Bone, (12 + j).ToString(), x, .48f, -.134f, .088f);
            }
            m.Cylinder(Iron, new Vector3(-.53f,2.24f,.089f), new Vector3(.53f,2.24f,.089f), .051f, .051f);
            m.Box(Iron, 0, .96f, -.097f, 1.36f, .081f, .134f);
        }

        static void PointsDesk(StationMesh m)
        {
            m.Box(Iron, 0, .394f, .025f, 1.43f, .79f, .729f);
            m.Box(Brass, 0, .80f, 0, 1.50f, .060f, .79f);
            m.Box(Black, 0, .852f, 0, 1.43f, .044f, .743f);
            for (int j = -3; j <= 3; j++)
            {
                float x = j * .19f;
                bool reversed = j == -2 || j == 1;
                m.Box(Iron, x, .883f, .014f, .134f, .091f, .57f);
                var lever = new Vector3(x, .921f, .014f);
                var knob = lever + new Vector3(0, .39f, reversed ? .22f : -.22f);
                m.Cylinder(Steel, lever, knob, .026f, .018f, 8);
                m.Cylinder(j % 2 == 0 ? Oxide : Bone, knob, knob + .096f * (knob - lever).normalized, .056f, .046f);
                m.Panel(Brass, x, .686f, -.35f, .159f, .145f);
                m.Label(Black, (j+4).ToString(), x, .686f, -.355f, .092f);
            }
        }
    }
}
