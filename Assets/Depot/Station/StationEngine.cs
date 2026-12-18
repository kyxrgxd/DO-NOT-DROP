using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        Transform eyeSocket, enginePupil;
        Light furnace;

        // The northeast corner is the only blind end of this train. Build into
        // the unused space behind the diagonal collision plane to keep it clear.
        void Engine(StationMesh m, Transform hall, float width, float height)
        {
            m.Panel(Soot, 0, height * .5f, .20f, width, height);
            m.Box(Iron, 0, .08f, .08f, width, .16f, .24f);
            m.Box(Iron, 0, height - .11f, .08f, width, .22f, .24f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign * (width * .5f - .11f);
                m.Box(Oxide, x, height * .5f, .06f, .22f, height, .26f);
                m.Box(Iron, x, height * .5f, -.076f, .13f, height, .03f);
                for (int j = 0; j < 11; j++)
                    m.Disc(Rivet, x, .36f + .45f*j, -.096f, .036f, .04f, 8);
                // Cab glass and a pair of fluted exhaust stacks.
                m.Box(Iron, 1.22f * sign, 3.91f, .073f, 1.09f, 1.17f, .19f);
                m.Panel(Paint.Neon(0xcd4b21, 1.17f), 1.22f * sign, 3.91f, -.026f, .91f, .98f);
                for (int j = -1; j <= 1; j++)
                    m.Box(Black, 1.22f * sign + .23f*j, 3.91f, -.056f, .045f, .99f, .05f);
                float pipe = sign * .64f;
                m.Cylinder(Iron, new Vector3(pipe, 3.43f, .096f), new Vector3(pipe, 4.77f, .096f), .19f, .17f);
                m.Cylinder(Rivet, new Vector3(pipe, 4.71f, .096f), new Vector3(pipe, 4.93f, .096f), .17f, .27f);
                m.Cylinder(Black, new Vector3(pipe, 4.93f, .096f), new Vector3(pipe, 5.01f, .096f), .28f, .28f);
                m.Box(Black, 1.33f * sign, 1.96f, .087f, .77f, 2.71f, .21f);
                for (int j = 0; j < 8; ++j)
                {
                    float y = 1.42f + .236f * j;
                    m.Box(j % 3 == 2 ? Rivet : Iron, 1.48f * sign, y, -.033f, .47f, .103f, .17f, sign * 27);
                }
                m.Disc(Oxide, 1.47f * sign, 1.17f, -.043f, .238f, .18f);
                m.Disc(Brass, 1.47f * sign, 1.17f, -.15f, .184f, .065f);
                m.Disc(TrackGold, 1.47f * sign, 1.17f, -.191f, .141f, .035f);
            }

            // Boiler front. Like the passenger's lantern its lens can look away.
            const float axis = 2.42f;
            m.Disc(Black, 0, axis, .21f, 1.40f, .59f, 64);
            m.Disc(Oxide, 0, axis, -.09f, 1.33f, .12f, 64);
            m.Disc(Iron, 0, axis, -.156f, 1.23f, .075f, 64);
            m.Disc(Rivet, 0, axis, -.203f, 1.018f, .048f, 64);
            m.Disc(Black, 0, axis, -.223f, .965f, .052f, 64);
            for (int n = 0; n < 36; n++)
            {
                float a = n * Mathf.PI / 18;
                float x = Mathf.Cos(a), y = Mathf.Sin(a);
                m.Disc(Rivet, x * 1.14f, axis + y * 1.14f, -.210f, .039f, .05f, 6);
                m.Box(n % 2 == 0 ? Oxide : Iron, x * .848f, axis + y * .848f, -.252f, .226f, .085f, .083f, n * 10 + 16);
            }
            m.Oval(Paint.Neon(0xff9d55, 2.6f), 0, axis, -.302f, .897f, .484f, 44);
            for (int n = -7; n <= 7; ++n)
            {
                float x = n * .108f;
                float h = Mathf.Sqrt(1 - x*x / (.897f*.897f)) * .484f;
                m.Panel(Oxide, x, axis + h - .029f, -.307f, .019f, .11f, -n * 7);
                m.Panel(Oxide, x, axis - h + .028f, -.307f, .016f, .095f, n * 7);
            }

            m.Box(Black, 0, 3.96f, -.076f, .95f, .46f, .16f);
            m.Panel(Brass, 0, 3.96f, -.163f, .88f, .405f);
            m.Panel(Oxide, 0, 3.96f, -.168f, .82f, .35f);
            m.Label(Paper, "00", 0, 3.96f, -.172f, .244f);

            // The cowcatcher doubles as a jaw around the furnace.
            m.Box(Oxide, 0, .884f, -.066f, 3.53f, .177f, .28f);
            m.Box(Black, 0, .48f, .023f, 3.52f, .72f, .22f);
            m.Panel(Paint.Neon(0xba3912, 1.44f), 0, .473f, -.092f, 3.38f, .566f);
            for (int n = -10; n <= 10; n++)
            {
                float x = n * .16f, d = .10f * Mathf.Cos(n * 2.34f);
                var lip = new Vector3(x, .85f, -.16f);
                m.Cylinder(Rivet, lip, lip + new Vector3(-x*.024f, -.39f+d, -.043f), .069f, .018f, 8);
                var chin = new Vector3(x, .133f, -.19f);
                m.Cylinder(Iron, chin, chin + new Vector3(x*.024f, .34f+d, -.041f), .072f, .021f, 8);
            }
            m.Box(Oxide, 0, .13f, -.079f, 3.53f, .139f, .29f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.Disc(Iron, sign * 1.32f, .652f, -.136f, .18f, .297f);
                m.Disc(Steel, sign * 1.32f, .652f, -.308f, .259f, .067f);
                m.Disc(Black, sign * 1.32f, .652f, -.346f, .217f, .039f);
            }
            eyeSocket = Child(hall, "Фара", m.origin + m.frame * new Vector3(0, axis, -.341f));
            eyeSocket.localRotation = m.frame;
            furnace = Bulb(hall, m.origin + m.frame * new Vector3(0, 1.43f, -1.26f), 0xff591e, 5.4f, 5.4f);
        }

        void MountPupil(StationMesh pupil)
        {
            pupil.Disc(Oxide, 0, 0, 0, .357f, .033f, 36);
            pupil.Disc(Black, 0, 0, -.024f, .308f, .022f, 36);
            pupil.Disc(StopGlass, 0, 0, -.047f, .218f, .029f, 32);
            pupil.Oval(Black, 0, 0, -.066f, .086f, .219f);
            pupil.Oval(Lamp, -.126f, .099f, -.071f, .038f, .047f);
            enginePupil = Mount(eyeSocket, "Зрачок", Keep(pupil.Make("Фара 00"))).transform;
        }
    }
}
