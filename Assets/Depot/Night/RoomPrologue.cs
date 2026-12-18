using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Private poses use the real floor geometry but never write into host snapshots.
    // The hand-off reuses the loaded room, lighting and rig, even on an early skip.
    internal sealed class RoomPrologue
    {
        readonly ShiftState set;
        readonly Light spill;
        readonly Vector3 corner = Center(4);
        readonly Vector3 offstage = new Vector3(110, 0, 110);

        public RoomPrologue(ShiftState source, Transform parent)
        {
            set = new Shift(source.seed, contract: source.contract).State;
            foreach (var item in set.bags) item.owner = -2;
            foreach (var visitor in set.monsters) visitor.pos = offstage;
            spill = new GameObject("Свет вступления").AddComponent<Light>();
            spill.transform.SetParent(parent, false);
            spill.type = LightType.Point;
            spill.range = 5;
            if (set.contract == Contract.Living)
            {
                var box = set.bags[LivingBag];
                box.pos = corner;
                box.owner = -1;
            }
            if (set.contract is Contract.Harbour or Contract.Cinema)
            {
                set.bags[0].owner = -1;
                set.bags[0].pos = corner;
            }
            if (set.contract == Contract.Return)
            {
                set.bags[0].owner = -1;
                set.bags[0].pos = Center(15);
            }
        }

        public void Frame(Camera camera, Station station, Cast cast, float t, float dt)
        {
            int shot = t < .3f ? 0 : t < 2f/3 ? 1 : 2;
            float u = shot == 0 ? t/.3f : shot == 1 ? (t - .3f) / (2f/3 - .3f) : (t - 2f/3)*3;
            u = Mathf.SmoothStep(0, 1, u);
            if (set.contract == Contract.Call) Home(camera, shot, u);
            else if (set.contract == Contract.Return) Yard(camera, shot, u);
            else if (set.contract is Contract.Harbour or Contract.Cinema) Across(camera, shot, u);
            else Ward(camera, shot, u);
            station.Tick(dt, camera.transform.position, set);
            cast.Tick(dt, set, -1);
        }

        void Across(Camera eye, int shot, float t)
        {
            bool pier = set.contract == Contract.Harbour;
            spill.color = pier ? new Color(.52f,.96f,1) : new Color(1,.61f,.32f);
            spill.intensity = shot == 0 ? 0 : shot == 1 ? 1.53f : 3.46f;
            if (shot == 0)
            {
                Vector3 p = Center(pier ? 4 : 8);
                Shot(eye, p + new Vector3(.26f-t,1.56f,-1.47f+t*.55f),
                    p + new Vector3(-6.3f,1.87f,pier ? 1.24f : -.56f), (pier ? 58 : 49)-6*t);
            }
            else if (shot == 1)
            {
                if (pier) set.tide = 2.45f-2.44f*t;
                spill.transform.position = corner+new Vector3(.71f,1.18f,-.86f);
                Shot(eye,corner+new Vector3(.64f-.65f*t,.63f-.24f*t,-1.52f+.28f*t),
                    corner + Vector3.up*(pier ? .32f : .289f), 41-6*t);
            }
            else
            {
                var center = Center(pier ? 4 : 15);
                set.bags[0].owner = -2;
                if (pier) set.tide = -6+3*t;
                var visitor = set.monsters[1];
                visitor.yaw = 192-18*t;
                visitor.pos = center + new Vector3(pier ? .19f : -.39f,
                    pier ? -.96f*(1-Mathf.SmoothStep(0,1,t*2)) : 0, 1.64f-.95f*t);
                visitor.hunting = t > .42f;
                float high = pier ? 1.38f : 2.09f;
                spill.transform.position = center+new Vector3(-.69f,high-.18f,-.67f);
                Shot(eye,center+new Vector3(-.49f+.59f*t, high-.61f+.49f*t,(pier ? -1.61f : -1.25f)+.53f*t),
                    visitor.pos+Vector3.up*(high+(pier ? .19f : 0)),51-12*t);
            }
        }

        void Yard(Camera eye, int shot, float t)
        {
            spill.color = new Color(1, .53f, .29f);
            if (shot == 0)
            {
                spill.transform.position = corner + new Vector3(-2.87f, 1.86f, -.21f);
                spill.intensity = 1.35f;
                Shot(eye, corner + new Vector3(.74f - t * 1.08f, .82f + .35f*t, -3.08f + 1.41f*t),
                    corner + new Vector3(-3.31f, 1.53f, .65f + .78f*t), 61 - 7*t);
            }
            else if (shot == 1)
            {
                var relay = Center(12);
                set.signals = t > .40f ? 2 : 0;
                spill.intensity = 2.45f;
                spill.transform.position = relay + new Vector3(.96f, 3.14f, -.98f);
                Shot(eye, relay + new Vector3(1.43f + t * .16f, 1.32f + .95f*t, -2.94f + 1.54f*t),
                    relay + new Vector3(0, 2.52f + .14f*t, 0), 54 - 22*t);
            }
            else
            {
                // Tilt up from the remaining seal to the light that follows it.
                set.signals = 2;
                var pit = Center(15);
                // Leave time for the eye to meet the camera before the fade.
                float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .72f));
                var keeper = set.monsters[1];
                keeper.pos = pit + new Vector3(1.21f - t * .76f, 0, .74f - t * .31f);
                keeper.yaw = 192 + Mathf.Min(1, t * 2.35f) * 33;
                keeper.hunting = t > .4f;
                spill.transform.position = pit + new Vector3(1.02f, .79f + t * 1.24f, -1.02f);
                spill.intensity = 3.5f;
                Shot(eye, pit + new Vector3(.27f - 1.51f*t, .43f + 1.17f*rise, -1.28f - t*.12f),
                    pit + new Vector3(.19f*t, .34f + 1.72f*rise, .18f*t), 43 - 6*t);
            }
        }

        void Home(Camera eye, int shot, float t)
        {
            var tel = LinePhones.Position(LinePhones.CallerRoom);
            spill.color = new Color(1, .32f, .11f);
            spill.transform.position = tel + new Vector3(1.05f, 1.77f, .67f);
            spill.intensity = shot == 2 ? 2.4f : 1.1f;
            if (shot == 0)
                Shot(eye, corner + new Vector3(1.12f - t * 1.5f, 1.58f, -2.95f + .8f*t),
                    corner + new Vector3(-1.59f, 1.46f, 1.42f), 55 - 6*t);
            else if (shot == 1)
                Shot(eye, tel + new Vector3(1.76f - .54f*t, 1.18f + t * .3f, -.62f),
                    tel + new Vector3(.1f, 1.34f, 0), 40);
            else
            {
                var lady = set.monsters[0];
                lady.pos = tel + new Vector3(2.06f - .81f*t, 0, 1.62f - t*.88f);
                lady.yaw = 221 - t * 28;
                lady.hunting = t > .77f;
                Shot(eye, tel + new Vector3(1.87f, 1.34f, -1.90f + t*.25f),
                    tel + new Vector3(1.13f, 1.38f, 1), 46 - 5*t);
            }
        }

        void Ward(Camera eye, int shot, float t)
        {
            spill.color = new Color(.56f, .94f, 1);
            spill.transform.position = corner + new Vector3(-.92f, 1.5f, -.63f);
            spill.intensity = shot == 2 ? 3.6f : 1.5f;
            if (shot == 0)
            {
                var ward = Center(15);
                Shot(eye, ward + new Vector3(-1.15f + 1.7f*t, 1.12f, -2.36f),
                    ward + new Vector3(-1.2f, 1.4f, 2.4f), 59 - 4*t);
            }
            else if (shot == 1)
            {
                set.temper = .32f + t*.67f;
                Shot(eye, corner + new Vector3(.27f - .4f*t, .4f, -1.61f + t*.26f),
                    corner + Vector3.up*.29f, 39 - t*4);
            }
            else
            {
                var orderly = set.monsters[1];
                orderly.pos = corner + new Vector3(-.19f, 0, 1.84f - 1.15f*t);
                orderly.yaw = 176;
                orderly.hunting = t > .79f;
                Shot(eye, corner + new Vector3(.36f, .50f + .44f*t, -2.12f + .62f*t),
                    corner + new Vector3(-.1f, .98f + .86f*t, 1.1f), 53 - 10*t);
            }
        }

        static void Shot(Camera eye, Vector3 position, Vector3 target, float fov)
        {
            eye.transform.position = position;
            eye.transform.LookAt(target);
            eye.fieldOfView = fov;
        }

        public void End()
        {
            spill.enabled = false;
            Object.Destroy(spill.gameObject);
        }
    }
}
