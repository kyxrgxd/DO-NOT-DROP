using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    // A small set beyond the playable halls. Both shots share the same clock
    // and table. Only one version is built, and only for workers on the train.
    public sealed partial class Station
    {
        Transform kitchen, second, iris, passingTrain;
        Light morning;
        static readonly Vector3 ClockPos = new Vector3(-.39f, .29f, .19f);

        public void Epilogue(Camera camera, bool home, float time)
        {
            if (!kitchen) BuildTerminus(home);
            float t = Mathf.SmoothStep(0, 1, time / 8);
            Vector3 from = new Vector3(-.39f, .52f, -1.05f);
            Vector3 to = home ? new Vector3(.38f, .36f, -.79f) : new Vector3(-.28f, .31f, -.27f);
            Vector3 focus = Vector3.Lerp(new Vector3(-.09f, .23f, 0), home ? new Vector3(.12f,.15f,0) : ClockPos, t);
            var position = Vector3.Lerp(from, to, t);
            camera.fieldOfView = 42 + Mathf.Max(0, 1.65f - camera.aspect) * 23;
            camera.transform.SetPositionAndRotation(kitchen.position + position, Quaternion.LookRotation(focus - position));
            if (home)
            {
                second.localRotation = Quaternion.Euler(0, 0, -6 * Mathf.Floor(time));
                passingTrain.localPosition = new Vector3(5 - time * 1.45f, .44f, 3.6f);
                morning.intensity = .55f + .93f * t;
            }
            else
            {
                float open = Mathf.SmoothStep(0, 1, (time - 3.26f) * 1.55f);
                iris.localScale = new Vector3(1, .003f + open, 1);
                morning.intensity = .3f + .16f * open * (1 + Mathf.Sin(time * 9));
                second.localRotation = Quaternion.Euler(0, 0, 3 * Mathf.Sin(time * 24));
            }
        }

        Transform Part(StationMesh m, string name, Vector3 position)
        {
            var tr = Child(kitchen, name, position);
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh = Keep(m.Make(name));
            tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial = enamel;
            return tr;
        }

        void BuildTerminus(bool home)
        {
            kitchen = Child(root, home ? "Квартира 04" : "Дежурная часть", new Vector3(-40, 4, -40));
            var m = new StationMesh();
            morning = Bulb(kitchen, new Vector3(.75f, .66f, .33f), home ? 0xFFBD71 : 0xEE3B1A, 1, 3);
            Bulb(kitchen, new Vector3(-.41f, .8f, -.62f), home ? 0xFFF2C6 : 0x8AB6C7, home ? .94f : .52f, 2.95f);
            m.Box(home ? 0xDEC79F : 0x1B3B40, 0, -.048f, 0, 3.1f, .09f, 1.46f);
            if (home)
            {
                for (int i = -10; i <= 10; ++i)
                {
                    m.Box(0xB76643, i * .128f, -.002f, 0, .018f, .003f, 1.45f);
                    if (Mathf.Abs(i) > 5) continue;
                    m.Box(0xBA7254, 0, -.001f, i * .128f, 3.1f, .002f, .018f);
                    for (int j = -10; j <= 10; j++)
                        m.Box(0x762F23, j * .128f, .0002f, i * .128f, .018f, .001f, .018f);
                }
                Cup(m, -.06f, -.11f, .74f, 0xBBBFC7, -1);
                Cup(m, .34f, .05f, 1, 0x1B6567, 1);
                m.Box(0xAB3D22, .67f, .166f, .42f, .22f, .33f, .22f);
                m.Box(Brass, .67f, .329f, .42f, .23f, .034f, .23f);
                m.Label(Bone, "ЧАЙ", .67f, .21f, .307f, .058f);
                for (int i = 0; i < 4; ++i)
                    m.Disc(0xCE9347, .675f, .092f, .306f - i * .001f, .04f - i * .009f, .001f, 8);
                Window(m);
            }
            else
            {
                m.Box(new Paint(0x345661, 3), 0, .5f, .86f, 4, 2.6f, .1f);
                m.Box(Iron, .27f, .62f, .78f, .85f, .26f, .054f);
                m.Label(Paint.Neon(0xFF7E4B, 2.3f), "ДЕПО 00", .27f, .62f, .746f, .116f);
                DutyPhone(m);
            }
            BuildAlarm(m, home);
            Part(m, "Стол", Vector3.zero);

            m.Box(Red, 0, .058f, -.079f, .008f, .174f, .004f);
            m.Disc(Brass, 0, 0, -.085f, .016f, .013f);
            second = Part(m, "Секунда", ClockPos);
            if (home)
            {
                for (int i = -1; i < 2; i++)
                {
                    float x = i * 2.77f;
                    m.Box(0x15434C, x, 0, 0, 2.67f, .81f, .52f);
                    m.Box(0xDEA053, x, -.1f, -.266f, 2.67f, .092f, .024f);
                    for (int j = -3; j <= 3; j++)
                        m.Box(Amber, x + j * .35f, .153f, -.268f, .255f, .26f, .02f);
                }
                passingTrain = Part(m, "Утренний рейс", Vector3.zero);
            }
            else
            {
                m.Oval(Black, 0, 0, 0, .141f, .076f);
                m.Oval(Paint.Neon(0xFE7231, .9f), 0, 0, -.002f, .123f, .059f);
                m.Disc(0x83341B, .012f, 0, -.005f, .059f, .003f);
                m.Oval(Black, .012f, 0, -.01f, .025f, .06f);
                m.Disc(Lamp, .031f, .024f, -.014f, .009f, .002f);
                iris = Part(m, "За циферблатом", ClockPos + Vector3.back * .102f);
            }
        }

        static void BuildAlarm(StationMesh m, bool home)
        {
            m.origin = ClockPos;
            m.Disc(Iron, 0, 0, .02f, .203f, .151f, 64);
            m.Disc(Brass, 0, 0, -.048f, .193f, .026f, 64);
            m.Disc(Bone, 0, 0, -.057f, .173f, .016f, 64);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.Box(Brass, sign * .099f, -.218f, 0, .033f, .153f, .055f, sign * 22);
                m.Box(Brass, sign * .128f, .194f, 0, .021f, .125f, .03f, -sign * 30);
                m.Disc(Iron, sign * .145f, .226f, 0, .061f, .09f);
                m.Disc(Brass, sign * .145f, .226f, -.047f, .04f, .008f);
            }
            for (int i = 0; i < 60; i++)
            {
                m.frame = Quaternion.Euler(0, 0, -6 * i);
                m.Box(Iron, 0, .154f, -.066f, i % 5 == 0 ? .009f : .003f, i % 5 == 0 ? .028f : .012f, .002f);
            }
            m.frame = Quaternion.Euler(0, 0, home ? -213.5f : 0);
            m.Box(Black, 0, .038f, -.069f, .016f, .098f, .004f);
            m.frame = Quaternion.Euler(0, 0, home ? -42 : 0);
            m.Box(Black, 0, .065f, -.073f, .01f, .14f, .004f);
            m.frame = Quaternion.identity;
            m.origin = Vector3.zero;
        }

        static void Cup(StationMesh m, float x, float z, float size, int tint, int side)
        {
            void Band(Paint color, float a, float b, float r, float s)
            {
                var point = new Vector3(x, 0, z);
                m.Cylinder(color, point + Vector3.up * (a * size), point + Vector3.up * (b * size), r * size, s * size, 36);
            }
            Band(Bone, .003f, .023f, .143f, .166f);
            Band(Brass, .023f, .026f, .166f, .165f);
            Band(Bone, .026f, .028f, .152f, .152f);
            Band(tint, .028f, .194f, .068f, .11f);
            Band(Brass, .165f, .17f, .104f, .105f);
            Band(Bone, .194f, .199f, .112f, .112f);
            Band(0x531F0F, .199f, .2005f, .101f, .101f);
            Vector3 Rim(float a) => new Vector3(x + side * size * (.086f + .075f * Mathf.Cos(a)),
                size * (.114f + .053f * Mathf.Sin(a)), z);
            for (int i = -9; i < 9; i++) m.Cylinder(tint, Rim(i * .2f), Rim((i + 1) * .2f), .012f * size, .012f * size);
            m.Disc(Brass, x, .108f * size, z - .095f * size, .036f * size, .006f);
            m.Disc(0xA2261E, x, .108f * size, z - .099f * size, .026f * size, .004f);
        }

        static void Window(StationMesh m)
        {
            m.Panel(Paint.Neon(0xFFCA82, 2.2f), 0, .8f, 6, 18, 8);
            m.Disc(Lamp, 1.24f, 1.24f, 5, .47f, .04f, 48);
            for (int i = -8; i < 9; i++)
            {
                float h = .95f + .34f * Mathf.Sin(i * 11);
                float x = i * .76f;
                m.Box(0x9F6551, x, h - 1, 4.62f, .765f, 2, .5f);
                for (int j = 0; j < 4; j++)
                    m.Box(j == 1 ? Amber : 0x565152, x + j * .16f - .24f, h - .18f, 4.36f, .088f, .138f, .014f);
            }
            m.Box(0x506952, 0, -.32f, 1, 5, .99f, .2f);
            m.Box(Bone, 0, .16f, .94f, 4, .061f, .18f);
            for (int i = -1; i <= 1; i++)
                m.Box(Bone, .1f + i * .83f, .74f, 1, .052f, 1.24f, .1f);
            m.Box(Bone, 0, .8f, 1, 4, .044f, .1f);
            for (int i = 0; i < 12; i++)
                foreach (int side in new[] { -1, 1 })
                    m.Box(i % 2 == 0 ? 0xAD5525 : 0x783323, .1f + side * (.815f + i * .075f), .79f,
                        .83f + .035f * (i % 2), .096f, 1.39f, .076f);
        }

        static void DutyPhone(StationMesh m)
        {
            m.origin = new Vector3(.27f, .02f, -.04f);
            m.Box(0x661914, 0, .096f, .03f, .43f, .19f, .28f);
            m.Box(Red, 0, .072f, -.134f, .43f, .158f, .25f, 0, 39);
            m.Box(Black, 0, .244f, .016f, .44f, .068f, .078f);
            for (int i = -1; i <= 1; i += 2)
                m.Disc(Black, i * .186f, .226f, .006f, .072f, .14f);
            m.frame = Quaternion.Euler(39, 0, 0);
            m.Disc(Brass, 0, 0, -.278f, .104f, .016f);
            m.Disc(Bone, 0, 0, -.29f, .045f, .012f);
            m.Label(Black, "00", 0, 0, -.298f, .029f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * .56f;
                m.Disc(Black, .077f * Mathf.Cos(a), .077f * Mathf.Sin(a), -.287f, .016f, .004f);
            }
            m.frame = Quaternion.identity;
            m.origin = Vector3.zero;
        }
    }
}
