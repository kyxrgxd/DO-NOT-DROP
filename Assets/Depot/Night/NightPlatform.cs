using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    /// <summary>Title scene and three shots of the arrival. Independent of a playable Shift.</summary>
    public sealed partial class NightPlatform : IDisposable
    {
        static readonly Paint Iron = new Paint(0x253F47, 1), Ink = new Paint(0x0F1C26, 1);
        static readonly Paint Brass = new Paint(0xD39146, 1), Gold = new Paint(0xF5C571, 1);
        static readonly Paint Chrome = new Paint(0x91ABB4, 1), Red = new Paint(0xBD3029, 1);
        static readonly Paint Jade = new Paint(0x1D7368, 1), Black = new Paint(0x0B1118);
        static readonly Paint Amber = Paint.Neon(0xFFAD53, 2.2f), Bulb = Paint.Neon(0xFFE0A6, 4f);
        static readonly Paint Stop = Paint.Neon(0xFF3619, 3.8f);
        internal static readonly Vector3 ClockCenter = new Vector3(3.03f, 2.94f, -1.16f);
        static readonly int Seconds = Shader.PropertyToID("_Seconds");
        static readonly int InMenu = Shader.PropertyToID("_InMenu");
        readonly Camera eye;
        readonly Transform root, secondHand, clockEye;
        readonly NightDirection direction;
        readonly Material paint, air;
        readonly Cast porter;
        readonly List<Object> owned = new List<Object>();
        readonly float previousFar, previousFov;
        float age;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public NightPlatform(Transform root, Camera eye) : this(root, eye, null) { }

        public NightPlatform(Transform root, Camera eye, NightDirection marks)
        {
            this.root = root;
            this.eye = eye;
            direction = marks && marks.HasMarks ? marks : NightDirection.CreateDefault(root);
            previousFov = eye.fieldOfView;
            previousFar = eye.farClipPlane;
            eye.farClipPlane = 145;
            var grit = Station.Weathering();
            owned.Add(grit);
            paint = Finish("MidnightEnamel", grit);
            air = Finish("MidnightMist", grit);
            var mesh = new StationMesh();
            var particles = new Weather();
            Landscape(mesh, particles);
            Mount(mesh, "The old line");
            Quay(mesh, particles);
            Mount(mesh, "Platform zero");
            Engine(mesh, particles);
            Mount(mesh, "00   /   Night mail");
            StationClock(mesh);
            Mount(mesh, "Midnight", ClockCenter);
            mesh.Box(0x941819, 0, .137f, -.21f, .009f, .46f, .006f);
            mesh.Disc(Brass, 0, 0, -.224f, .024f, .02f);
            secondHand = Mount(mesh, "Dead second", ClockCenter);
            clockEye = MakeClockEye();
            porter = new Cast(paint, root);
            PrepareVisitor();
            Mount(particles.Make(), air, "Boiler steam, rain and light", default);
            Tick(0, -1);
        }

        Material Finish(string shader, Texture2D noise)
        {
            var material = new Material(Resources.Load<Shader>(shader)) { name = shader };
            owned.Add(material);
            material.SetTexture("_Grain", noise);
            return material;
        }

        Transform Mount(StationMesh m, string name, Vector3 position = default)
            => Mount(m.Make(name), paint, name, position);

        Transform Mount(Mesh mesh, Material mat, string name, Vector3 pos)
        {
            owned.Add(mesh);
            var tr = new GameObject(name).transform;
            tr.SetParent(root, false);
            tr.localPosition = pos;
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = tr.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return tr;
        }

        // Match horizontal framing on narrow displays without cropping the cap or clock.
        void Frame(Vector3 position, Quaternion orientation, float fov)
        {
            float squeeze = Mathf.Max(1, 1.74f / Mathf.Max(.8f, eye.aspect));
            eye.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad * .5f) * squeeze);
            eye.transform.SetPositionAndRotation(position, orientation);
        }

        void Track(float t, NightDirection.Shot shot)
        {
            Vector3 position = Vector3.Lerp(shot.start.position, shot.end.position, t);
            var heading = Quaternion.Slerp(shot.start.rotation, shot.end.rotation, t);
            Frame(position, heading, Mathf.Lerp(shot.startFov, shot.endFov, t));
        }

        public void Tick(float dt, float intro)
        {
            age += dt;
            bool menu = intro < 0;
            paint.SetFloat(Seconds, age);
            air.SetFloat(Seconds, age);
            paint.SetFloat(InMenu, menu ? 1 : 0);
            air.SetFloat(InMenu, menu ? 1 : 0);
            Vector3 torch = porter.WatchTrain(age, intro, direction, out var beam);
            paint.SetVector("_Lantern", torch);
            air.SetVector("_Lantern", torch);
            paint.SetVector("_LanternAxis", beam);
            paint.SetVector("_Porter", direction.porter.position);
            paint.SetVector("_Trunk", direction.cases.position);
            paint.SetVector("_Sodium", direction.lampTint.linear);
            paint.SetFloat("_FogDensity", direction.fogDensity);
            float lastTick = menu ? 0 : Mathf.SmoothStep(6, 0, Mathf.InverseLerp(.158f, .169f, intro));
            secondHand.localRotation = Quaternion.Euler(0, 0, lastTick);
            float lid = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.168f, .199f, intro))
                * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.293f, .27f, intro));
            clockEye.gameObject.SetActive(lid > 0);
            clockEye.localScale = V(1, Mathf.Max(.001f, lid), 1);
            if (menu)
            {
                float drift = Mathf.Sin(age * .23f);
                Vector3 sway = V(drift * .115f, .026f * Mathf.Sin(age * .37f), Mathf.Sin(age * .16f) * .13f);
                Vector3 angle = V(.21f * Mathf.Sin(age * .3f), -.7f * drift, 0);
                Frame(direction.menuCamera.position + sway * direction.cameraDrift,
                    direction.menuCamera.rotation * Quaternion.Euler(angle * direction.cameraDrift), direction.fieldOfView);
            }
            else if (intro < .3f)
                Track(intro / .3f, direction.midnight);
            else if (intro < 2f / 3)
                Track((intro - .3f) / (2f / 3 - .3f), direction.arrival);
            else
                Track((intro - 2f / 3) * 3, direction.porterCloseup);
            FrameVisitor(dt, menu);
        }

        public void Dispose()
        {
            if (eye)
            {
                eye.farClipPlane = previousFar;
                eye.fieldOfView = previousFov;
            }
            titleCast.Dispose();
            porter.Dispose();
            for (int i = owned.Count - 1; i >= 0; i--) if (owned[i]) Object.Destroy(owned[i]);
            owned.Clear();
        }
    }
}
