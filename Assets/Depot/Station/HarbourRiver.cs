using System.Collections.Generic;
using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    // One surface for the whole river and a dry cut-out for platform 00.
    // The host's tide clock drives the boats, water, warning lamps and toys.
    public sealed partial class Station
    {
        static readonly Paint Tar = new Paint(0x1d282c, 1);
        static readonly Paint Flaking = new Paint(0xa34b2a, 4);
        static readonly Paint Canvas = new Paint(0xb7aa86, 4);
        static readonly Paint BuoyRed = Paint.Neon(0xff431b, 3.1f);
        Material river;
        Transform surface;
        readonly List<Transform> fleet = new List<Transform>();
        MeshFilter[] gauges;
        Mesh[] gaugeFaces;
        Light[] beacons;
        int previousWarning = -1;

        internal static float TideHeight(float tide)
        {
            if (tide > 0) return Mathf.SmoothStep(-.52f, -.02f, 1 - tide / 3);
            return tide < -.8f ? Mathf.SmoothStep(-.02f, .125f, (tide + 6) / .55f)
                : Mathf.SmoothStep(-.52f, .125f, -tide / .8f);
        }

        void River(StationMesh m)
        {
            river = Finish("HarbourWater");
            m.Box(new Paint(0, 1), 0, 0, 0, 48, 48, 48);
            m.Face(Black, new Vector3(-65,0,-65), new Vector3(-65,0,95),
                new Vector3(95,0,95), new Vector3(95,0,-65));
            surface = Mount(root, "Река и небо", Keep(m.Make("Лунная дорожка")), finish: river).transform;

            // Distant structures use the same enamel, with lighter, longer fog.
            var bank = Finish("DepotEnamel");
            bank.SetVector("_StationFog", new Vector4(.033f, .071f, .091f, .00091f));
            bank.SetFloat("_StationAmbient", 1.63f);
            for (int i = 0; i < 4; i++)
            {
                m.origin = new Vector3(15, 0, 15);
                m.frame = Quaternion.AngleAxis(90 * i, Vector3.up);
                if (i == 3) Bridge(m);
                else OppositeBank(m, i);
            }
            m.origin = Vector3.zero;
            m.frame = Quaternion.identity;
            Mount(root, "Дальний берег", Keep(m.Make("Причалы и мост")), finish: bank);

            // Two cranes reach across the outer corners. Never swing through playable space.
            m.origin = new Vector3(37.8f, 0, -6.5f);
            m.frame = Quaternion.AngleAxis(59, Vector3.up);
            Derrick(m);
            m.origin = new Vector3(19, 0, 37.6f);
            m.frame = Quaternion.AngleAxis(-12, Vector3.up);
            Derrick(m);
            m.origin = Vector3.zero;
            m.frame = Quaternion.identity;
            Mount(root, "Грузовой рейд", Keep(m.Make("Портовые краны")), finish: bank);

            // The western launch is framed from platform 04, under the bridge.
            Launch(m, new Vector3(-7.56f,0,11.02f), -9, true);
            Launch(m, new Vector3(1.2f,0,37.68f), 102, true);
            Launch(m, new Vector3(34.85f,0,20.78f), 6, false);
            Launch(m, new Vector3(14.2f,0,-6.76f), 88, false);
            Launch(m, new Vector3(-6.48f,0,26.8f), 184, false);
            gauges = new MeshFilter[16];
            beacons = new Light[16];
        }

        void UpdateRiver(float tide)
        {
            float y = TideHeight(tide);
            surface.localPosition = Vector3.up * y;
            river.SetFloat("_Seconds", age);
            river.SetFloat("_Surge", Mathf.SmoothStep(0,1,(y + .14f) / .23f));
            for (int i = 0; i < fleet.Count; i++)
            {
                float phase = age * (1.21f + .043f*i) + i * 1.544f;
                fleet[i].localPosition = new Vector3(.054f * Mathf.Cos(phase), y + .048f * Mathf.Sin(phase), 0);
                fleet[i].localRotation = Quaternion.Euler(1.52f * Mathf.Sin(phase), 0, 2.26f * Mathf.Cos(phase*1.41f));
            }

            // Amber for three seconds, red for the entire surge, blue for slack tide.
            // No blinking. Each lamp also has a different number of stripes.
            int warning = tide < 0 ? 2 : tide > 0 && tide <= 3 ? 1 : 0;
            if (warning == previousWarning) return;
            previousWarning = warning;
            var colour = new Paint(warning == 0 ? 0x88dde7 : warning == 1 ? 0xffac33 : 0xff351d).pigment;
            for (int i = 1; i < gauges.Length; ++i)
            {
                gauges[i].sharedMesh = gaugeFaces[warning];
                beacons[i].color = colour;
                beacons[i].intensity = warning == 0 ? .7f : 2.68f;
            }
        }

        void TideGauge(StationMesh m, Transform hall, int i)
        {
            if (gaugeFaces == null)
            {
                gaugeFaces = new Mesh[3];
                for (int phase = 0; phase < 3; phase++)
                {
                    Paint colour = phase == 0 ? Tube : phase == 1 ? Amber : BuoyRed;
                    for (int j = 0; j < 3; j++)
                    {
                        float y = (j - 1) * .104f;
                        m.Cylinder(j <= phase ? colour : Iron, new Vector3(0,y-.042f,0),
                            new Vector3(0,y+.042f,0), .144f, .144f, 16);
                    }
                    // Measure the change in the floor as well, even when looking down.
                    for (int j = 0; j < 4; j++)
                    {
                        m.frame = Quaternion.AngleAxis(j*90, Vector3.up);
                        m.Box(colour, 0, .23f, .163f, .12f, .031f, .023f);
                    }
                    m.frame = Quaternion.identity;
                    gaugeFaces[phase] = Keep(m.Make("Огонь " + phase));
                }
            }
            var position = GaugePosition(i);
            gauges[i] = Mount(hall, "Уровень воды", gaugeFaces[0], position);
            beacons[i] = Bulb(hall, position + Vector3.down * .31f, 0x88dde7, .7f, 4.9f);
        }

        static void OppositeBank(StationMesh m, int side)
        {
            var random = new System.Random(721 + side);
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 6.24f;
                float z = 29 + random.Next(6);
                float y = 2.2f + random.Next(6);
                m.Box(Soot, x, y*.5f - 1, z, 6, y+2, 4.4f);
                m.Box(Black, x, y, z, 6.19f, .24f, 4.61f);
                if (i % 3 == 0)
                {
                    m.Cylinder(Iron, new Vector3(x,y,z), new Vector3(x,y+5.4f,z), .44f, .32f);
                    m.Disc(BuoyRed, x, y+5.4f, z-.32f, .087f, .051f, 8);
                }
                for (int pane = 0; pane < 6; pane++)
                {
                    float at = x + pane - 2.5f;
                    m.Panel(random.Next(4) == 0 ? Amber : Black, at, y-.64f, z-2.22f, .53f, .47f);
                    if (y > 5)
                        m.Panel(random.Next(6) == 0 ? Tube : Black, at, 2.04f, z-2.22f, .63f, .67f);
                }
            }
        }

        static void Bridge(StationMesh m)
        {
            const float distance = 28;
            m.Box(Tar, 0, 3.61f, distance, 65, .71f, 3.08f);
            for (int i = -8; i <= 8; ++i)
            {
                float x = i * 3.92f;
                if ((i & 1) == 0)
                {
                    m.Box(Graphite, x, .72f, distance, .92f, 5.32f, 2.75f);
                    m.Box(Black, x, 2.94f, distance, 1.69f, .68f, 3);
                    m.Disc(Amber, x, 1.04f, distance-1.42f, .123f, .16f, 12);
                    m.Box(Black, x, 5.34f, distance-1, .104f, 3.4f, .104f);
                    m.Disc(Lamp, x, 6.93f, distance-1.03f, .146f, .26f, 10);
                }
                var start = new Vector3(x, 3.93f, distance - 1.23f);
                m.Cylinder(Iron, start, start + Vector3.up*1.83f, .083f, .083f, 6);
                for (int sign = -1; sign <= 1; sign += 2)
                    m.Cylinder(Iron, start, start + new Vector3(sign*1.96f,1.81f,0), .084f,.084f,6);
            }
            m.Box(Tar, 0, 5.76f, distance - 1.23f, 65, .18f, .23f);
            // Beacon on the end of the breakwater. The lantern's slit faces the pier.
            const float bx = 9.2f, bz = 23.8f;
            for (int i = 0; i < 6; i++)
            {
                var basePoint = new Vector3(bx, i*1.65f - 1, bz);
                m.Cylinder((i & 1) == 0 ? Canvas : Oxide, basePoint, basePoint+Vector3.up*1.65f,
                    1.87f - .17f*i, 1.70f - .17f*i, 16);
            }
            var top = new Vector3(bx,8.90f,bz);
            m.Cylinder(Tar, top, top + .32f*Vector3.up, 1.29f,1.51f,16);
            m.Cylinder(Amber, top + .32f*Vector3.up, top + 1.71f*Vector3.up, .84f,.84f,16);
            m.Cylinder(Iron, top + 1.71f*Vector3.up, top + 2.52f*Vector3.up, 1.09f,.056f,16);
            for (int k = 0; k < 8; k++)
            {
                var at = top + Quaternion.Euler(0,45*k,0)*Vector3.forward*.84f;
                m.Cylinder(Tar, at, at+Vector3.up*1.75f, .046f,.046f,6);
            }
            m.Oval(Black, bx, 9.95f, bz-.87f,.21f,.54f);
        }

        static void Derrick(StationMesh m)
        {
            m.Box(Graphite, 0, -.33f, 0, 3.74f, 1.28f, 3.74f);
            for (int side = -1; side <= 1; side += 2)
            for (int end = -1; end <= 1; end += 2)
                m.Cylinder(Oxide, new Vector3(side*1.43f,0,end*1.43f), new Vector3(side*.71f,4.52f,end*.71f), .22f,.17f,8);
            m.Box(Iron, 0, 4.58f, 0, 2.92f, .44f, 2.62f);
            m.Box(Flaking, 0, 5.76f, 0, 2.37f, 2.08f, 1.89f);
            m.Box(Black, 0, 6.84f, 0, 2.67f, .19f, 2.11f);
            for (int j = -1; j <= 1; j++)
                m.Panel(j == 1 ? Soot : Amber, j*.68f, 6.11f, -.96f, .58f, .87f);
            var boom = new Vector3(-6.38f, 11.83f, 0);
            var foot = new Vector3(-.72f,4.96f,0);
            for (int edge = -1; edge <= 1; edge += 2)
            {
                var a = foot + Vector3.forward * (edge * .41f);
                var b = boom + Vector3.forward * (edge * .31f);
                m.Cylinder(Oxide, a,b,.109f,.096f,6);
                m.Cylinder(Iron, b, new Vector3(.97f,6.83f,.31f*edge), .026f,.026f,6);
                for (int i = 0; i < 10; i++)
                {
                    var p = Vector3.Lerp(a,b,i*.1f);
                    var q = Vector3.Lerp(a,b,(i+1)*.1f);
                    m.Cylinder(Rivet, p,q-Vector3.forward*(edge*.66f), .032f,.032f,6);
                }
            }
            m.Disc(Iron, boom.x,boom.y,0,.26f,.87f);
            m.Disc(BuoyRed,boom.x,boom.y,-.46f,.13f,.043f);
            for (int edge = -1; edge <= 1; edge += 2)
            {
                var p = boom + Vector3.right*(.15f*edge);
                m.Cylinder(Tar,p,p+Vector3.down*6,.024f,.024f,6);
            }
            m.Box(Brass,boom.x,5.84f,0,.59f,.61f,.48f);
            m.Disc(Tar,boom.x,5.84f,-.243f,.197f,.09f);
            m.Oval(Amber,boom.x,5.84f,-.30f,.063f,.15f);
        }
    }
}
