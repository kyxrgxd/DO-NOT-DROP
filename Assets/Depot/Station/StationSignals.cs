using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        readonly Color[] hallTone = new Color[16];
        float alarmTint;

        void AlarmLighting(float dt, float alarm)
        {
            if (alarm <= 0 && alarmTint == 0) return;
            float target = alarm > 0 ? .78f + .11f * Mathf.Cos(3.4f * alarm) : 0;
            alarmTint = Mathf.MoveTowards(alarmTint, target, dt * (alarm > 0 ? 3f : 1.6f));
            Color red = new Paint(0xff4326).pigment;
            for (int i = 0; i < pendants.Length; ++i)
                pendants[i].color = Color.Lerp(hallTone[i], red, i == 0 ? .35f * alarmTint : alarmTint);
        }

        // The shipping case's straps and slit pupil recur in the wall-mounted relays.
        // They are baked into the wall and cast no extra light into adjoining halls.
        static void Watcher(StationMesh m, int room)
        {
            const float y = 1.85f;
            var strap = new Paint(0xfa6926);
            var rubber = new Paint(0x32353b, 1);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var wire = new Vector3(.20f * sign, y + .07f, -.06f);
                var elbow = new Vector3(.48f * sign, y + .31f, -.06f);
                var riser = new Vector3(elbow.x, Ceiling(room, true), -.06f);
                m.Cylinder(rubber, wire, elbow, .031f, .031f, 8);
                m.Cylinder(rubber, elbow - Vector3.up * .016f, riser, .031f, .031f, 8);
                m.Box(Brass, elbow.x, 2.45f, -.048f, .122f, .052f, .096f);
                m.Box(rubber, sign * .235f, y, -.062f, .173f, .44f, .124f);
                m.Box(strap, sign * .249f, y, -.068f, .055f, .452f, .136f);
                for (int j = -1; j <= 1; j += 2)
                    m.Disc(Brass, sign * .249f, y + .16f * j, -.137f, .017f, .012f, 8);
            }
            m.Disc(rubber, 0, y, -.074f, .249f, .148f, 32);
            m.Disc(Brass, 0, y, -.150f, .222f, .029f, 32);
            m.Disc(Black, 0, y, -.168f, .193f, .020f, 32);
            // Elliptical opal glass with an iris that glances to one side.
            m.Oval(Paint.Neon(0xffda66, 1.1f), 0, y, -.18f, .171f, .107f);
            float x = .037f * (room % 3 - 1);
            m.Disc(Paint.Neon(0xff5126, 1.8f), x, y, -.184f, .094f, .006f, 28);
            m.Oval(Black, x, y, -.189f, .021f, .084f, 16);
            m.Disc(Paper, x - .035f, y + .041f, -.191f, .014f, .003f, 8);
        }
    }
}
