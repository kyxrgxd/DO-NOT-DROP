using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        const float Pivot = 2.61f;
        sealed class Semaphore
        {
            public Transform left, right;
            public Light spill;
            public MeshFilter glass;
            public Mesh[] states;
            public float rise;
        }

        Semaphore west, east, turnout;
        MeshFilter[] locks;
        Mesh[] arcs;

        // The arms, eyes and spill are suspended above head height. The lit
        // circle marks the control underfoot from either direction of travel.
        void YardEquipment(StationMesh m, Transform hall, int i, int junction)
        {
            if (i == 15)
            {
                MountPupil(m);
                arcs = new Mesh[2];
                locks = new MeshFilter[2];
                for (int k = 0; k < 2; k++)
                {
                    MarkTrack(m, k == 0 ? StopGlass : Mint, 16);
                    arcs[k] = Keep(m.Make("Замок " + k));
                    var at = Mount(hall, "Блокировка " + (k == 0 ? "03" : "12"), arcs[0]);
                    at.transform.localRotation = Quaternion.AngleAxis(180 * k + 5.625f, Vector3.up);
                    locks[k] = at;
                }
                return;
            }
            if (i != 3 && i != 12 && i != junction) return;
            bool points = i == junction;
            var panel = Child(hall, points ? "Стрелка" : "Семафор", Vector3.zero);
            panel.localRotation = Quaternion.AngleAxis(i is 3 or 6 ? 135 : -45, Vector3.up);
            var head = new Semaphore();
            if (points) turnout = head;
            else if (i == 3) east = head;
            else west = head;

            float top = StationMap.Halls[i].height;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign * .17f;
                m.Cylinder(Iron, new Vector3(x, Pivot, 0), new Vector3(x, top, 0), .043f, .043f);
                for (float y = Pivot + .27f; y < top; y += .39f)
                    m.Box(Brass, x, y, 0, .104f, .077f, .104f);
            }
            m.Disc(Iron, 0, Pivot, 0, .389f, .45f, 36);
            m.Disc(Brass, 0, Pivot, 0, .352f, .48f, 36);
            m.Disc(Black, 0, Pivot, 0, .311f, .50f, 36);
            m.Box(Black, 0, Pivot - .397f, 0, .54f, .211f, .20f);
            for (int face = 0; face < 2; face++)
            {
                m.frame = Quaternion.AngleAxis(180 * face, Vector3.up);
                m.Arch(Iron, Pivot, .294f, .029f, -.481f, .23f, rear:true);
                m.Label(Paper, i.ToString("00"), 0, Pivot - .396f, -.111f, .135f);
            }
            m.frame = Quaternion.identity;
            if (points)
            {
                m.Box(Iron, 0, Pivot + .54f, 0, 1.16f, .327f, .146f);
                m.Box(Brass, 0, Pivot + .54f, 0, 1.113f, .293f, .158f);
                m.Box(Black, 0, Pivot + .54f, 0, 1.064f, .260f, .164f);
            }
            Mount(panel, "Корпус", Keep(m.Make("Корпус семафора")));

            // A raised semaphore clears the line. The junction has two opposing
            // blades mounted at different heights from the destination board.
            float length = points ? .75f : 1.06f;
            float middle = .28f + length * .5f;
            m.Box(points ? Teal : Oxide, middle, 0, 0, length, .22f, .09f);
            m.Box(Paper, middle + .19f, 0, 0, .134f, .229f, .10f);
            m.Box(Brass, length + .28f, 0, 0, .047f, .245f, .13f);
            m.Box(Black, middle - .127f, 0, 0, .287f, .05f, .101f);
            var wing = Keep(m.Make("Крыло"));
            head.left = Mount(panel, "Левое крыло", wing, Vector3.up * Pivot).transform;
            head.right = Mount(panel, "Правое крыло", wing, Vector3.up * Pivot).transform;

            head.states = new Mesh[points ? 3 : 2];
            for (int k = 0; k < head.states.Length; k++)
            {
                var glass = k == 1 ? Mint : points ? k == 2 ? TrackGold : Steel : StopGlass;
                MarkTrack(m, glass, 32);
                for (int face = 0; face < 2; face++)
                {
                    m.frame = Quaternion.AngleAxis(180 * face, Vector3.up);
                    m.Disc(glass, 0, Pivot, -.259f, .254f, .011f, 32);
                    m.Oval(Black, 0, Pivot, -.274f, k == 1 ? .17f : .042f, k == 1 ? .04f : .172f);
                    m.Oval(Paper, -.098f, Pivot + .087f, -.278f, .029f, .042f, 12);
                    if (points) m.Label(k == 1 ? Mint : Paper, k == 1 ? "ДОМОЙ" : "В ДЕПО", 0, Pivot + .54f, -.088f, .186f);
                }
                m.frame = Quaternion.identity;
                head.states[k] = Keep(m.Make("Линза " + k));
            }
            head.glass = Mount(panel, "Линза", head.states[0]);
            head.spill = Bulb(panel, Vector3.up * 1.79f, 0xff351e, 1, 4.65f);
        }

        static void MarkTrack(StationMesh m, Paint shade, int segments)
        {
            for (int j = 0; j < segments; j++)
            {
                m.frame = Quaternion.AngleAxis(j * 11.25f, Vector3.up);
                m.Box(shade, 0, .045f, 1.44f, .197f, .007f, .043f);
            }
            m.frame = Quaternion.identity;
        }

        void UpdateYard(float dt, ShiftState state)
        {
            bool openEast = (state.signals & 1) != 0;
            bool openWest = (state.signals & 2) != 0;
            AnimateSignal(east, openEast, true, dt);
            AnimateSignal(west, openWest, true, dt);
            AnimateSignal(turnout, state.homebound, state.returning && state.lastCall <= 0, dt);
            for (int j = 0; j < 2; j++)
            {
                var arc = arcs[(state.signals >> j) & 1];
                if (locks[j].sharedMesh != arc) locks[j].sharedMesh = arc;
            }

            // The boiler is awake as long as its owner is on the wrong train.
            float glance = Mathf.Clamp(Mathf.Sin(age * 1.43f) * 2.8f, -1, 1);
            enginePupil.localPosition = new Vector3(state.homebound ? 0 : .242f * glance, -.052f, 0);
            furnace.intensity = state.homebound ? .43f : 5.2f + Mathf.Sin(age * (state.returning ? 6 : 1.8f)) * 1.5f;
        }

        void AnimateSignal(Semaphore head, bool set, bool available, float dt)
        {
            bool points = head == turnout;
            int k = set ? 1 : available && points ? 2 : 0;
            if (head.glass.sharedMesh != head.states[k]) head.glass.sharedMesh = head.states[k];
            float target = set ? 1 : 0;
            head.rise = dt == 0 ? target : Mathf.MoveTowards(head.rise, target, 2.1f * dt);
            float angle = Mathf.SmoothStep(0, points ? 24 : 44, head.rise);
            head.left.localRotation = Quaternion.Euler(0, 180, angle);
            head.right.localRotation = Quaternion.AngleAxis(angle, Vector3.forward);
            head.spill.color = new Paint(set ? 0x57ffbc : !points ? 0xff3921 : available ? 0xffb33e : 0x618493).pigment;
            head.spill.intensity = set ? 1.36f : available ? 2.6f + .72f * Mathf.Cos(age * 4) : .54f;
        }
    }
}
