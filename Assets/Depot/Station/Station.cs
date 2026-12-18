using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    /// <summary>Procedural interiors. Walking and line of sight use ShiftState.</summary>
    public sealed partial class Station : IDisposable
    {
        readonly Transform root;
        readonly List<Object> owned = new List<Object>();
        readonly Light[] pendants = new Light[16];
        readonly float[] intensity = new float[16];
        readonly Material enamel;
        readonly Texture2D grain;
        readonly StationStyle style;
        readonly bool live;
        readonly bool previousFog = RenderSettings.fog;
        readonly Color previousFogColour = RenderSettings.fogColor;
        readonly FogMode previousFogMode = RenderSettings.fogMode;
        readonly float previousDensity = RenderSettings.fogDensity;
        readonly AmbientMode previousMode = RenderSettings.ambientMode;
        readonly Color previousAmbient = RenderSettings.ambientLight;
        float age;
        float supply = 1;
        int previousHall = -1;

        static readonly Paint Iron = new Paint(0x26373e, 1);
        static readonly Paint Brass = new Paint(0xcd974c, 1);
        static readonly Paint Steel = new Paint(0x83989b, 1);
        static readonly Paint Black = new Paint(0x101a22);
        static readonly Paint Bone = new Paint(0xf4ddae);
        static readonly Paint Amber = Paint.Neon(0xffbb60, 2.4f);
        static readonly Paint Mint = Paint.Neon(0x57ffb0, 2f);
        static readonly Paint Paper = Paint.Neon(0xffefd0, .96f);
        static readonly Paint Lamp = Paint.Neon(0xffe6b2, 4.6f);
        static readonly Paint Tile = new Paint(0xadbcb0, 3);
        static readonly Paint Stone = new Paint(0x929e97, 4);
        static readonly Paint Red = new Paint(0xc9432d);
        readonly int[] Livery = { 0x156958, 0x236676, 0x803b38, 0x42546d, 0x725742 };
        static readonly int[] Offset = { 4, 1, -4, -1 };

        public Station(Transform root, ShiftState state, StationStyle style = null)
        {
            this.root = root;
            this.style = style;
            live = Application.isPlaying;
            var glow = Resources.Load<Shader>("DepotEnamel");
            if (!glow) throw new InvalidOperationException("Missing station enamel shader.");
            enamel = Keep(new Material(glow) { name = "Porcelain, enamel & brass" });
            try
            {
                grain = Keep(Weathering());
                enamel.SetTexture("_Grain", grain);
                if (style)
                {
                    style.ApplyLighting(enamel);
                    for (int i = 0; i < Livery.Length; ++i) Livery[i] = style.Livery(i);
                }
                if (live) Atmosphere();
                Build(state);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        void Build(ShiftState state)
        {
            var mesh = new StationMesh();
            if (state.contract == Contract.Harbour) River(mesh);
            for (int i = 0; i < state.doors.Length; ++i)
            {
                var hall = Child(root, $"Hall {i:00}", ShiftState.Center(i));
                int palette = i == 0 ? 0 : i == 4 || i == 8 ? 1 : i == 9 || i == 10 ? 2 : 1 + (i + i / 4) % 4;
                bool yard = i != 0 && state.contract == Contract.Return;
                bool interior = i != 0 && (state.contract == Contract.Call || state.contract == Contract.Living);
                bool phone = state.contract == Contract.Call && (i == LinePhones.CallerRoom || i == state.receiverRoom);
                bool living = state.contract == Contract.Living && i != 0;
                bool pier = state.contract == Contract.Harbour && i != 0;
                bool cinema = state.contract == Contract.Cinema && i != 0;
                if (pier) PierCanopy(mesh, hall, i);
                else if (cinema) PicturePalace(mesh, hall, i);
                else if (yard) YardFloor(mesh, hall, i, state);
                else if (interior) Interior(mesh, hall, i, living);
                else Shell(mesh, hall, i, palette);
                hallTone[i] = pendants[i].color;
                bool litWindow = false;
                for (int s = 0; s < 4; ++s)
                {
                    bool open = (state.doors[i] & (1 << s)) != 0;
                    int destination = i + Offset[s];
                    // Only the two actual exits to platform 00 carry a luminous arrow.
                    bool home = open && destination == 0;
                    mesh.frame = Quaternion.AngleAxis(90 * s, Vector3.up);
                    if (pier)
                        PierSide(mesh, hall, i, s, open, home);
                    else if (cinema)
                        PalaceWall(mesh, hall, i, s, open, home);
                    else if (yard)
                        YardWall(mesh, hall, i, s, open, home);
                    else if (interior)
                        InteriorWall(mesh, hall, i, s, open, home, phone, living, ref litWindow);
                    else
                        Wall(mesh, hall, i, palette, s, open, home, state.contract != Contract.Baggage);
                }
                if (i == 15 && state.contract == Contract.Baggage) ClockHall(mesh);
                if (living && ShiftState.Room(state.livingOrigin) == i)
                    ScatteredTickets(mesh, i, state.livingOrigin - ShiftState.Center(i));
                Furnish(mesh, i, hall, i == 0 ? Contract.Baggage : state.contract);
                mesh.origin = Vector3.zero;
                mesh.frame = Quaternion.identity;
                hall.gameObject.AddComponent<MeshFilter>().sharedMesh = Keep(mesh.Make(hall.name));
                hall.gameObject.AddComponent<MeshRenderer>().sharedMaterial = enamel;
                if (phone) Telephone(mesh, hall, i);
                if (yard) YardEquipment(mesh, hall, i, state.junction);
                if (pier) TideGauge(mesh, hall, i);
                if (pier && state.sluice == i) SluiceWheel(mesh,hall,i);
                if (cinema) Projection(mesh, hall, i, state);
            }

            Tick(0, Vector3.zero, state);
        }

        public void Tick(float dt, Vector3 eye, ShiftState state)
        {
            // After each case is accepted the train draws power from the other halls.
            float target = state.delivered == 0 ? 1f : state.delivered == 1 ? .69f : .32f;
            // The train takes power on pickup. Throwing the points brings the lamps back.
            if (state.contract == Contract.Return && state.returning)
                target = state.homebound ? .86f : .17f;
            if (supply != target)
            {
                supply = Mathf.MoveTowards(supply, target, dt * .57f);
                for (int i = 1; i < pendants.Length; i++) pendants[i].intensity = intensity[i] * supply;
            }
            age += dt;
            AlarmLighting(dt, state.alarm);
            if (caller != null) UpdatePhones(dt, state);
            if (state.contract == Contract.Return) UpdateYard(dt, state);
            if (state.contract == Contract.Harbour)
            {
                UpdateRiver(state.tide);
                TickSluice(dt,state.sluiceOpen);
            }
            if (state.contract == Contract.Cinema) UpdateProjection(state);
            int current = ShiftState.Room(eye);
            if (previousHall != current)
            {
                if (previousHall >= 0)
                {
                    pendants[previousHall].shadows = LightShadows.None;
                    pendants[previousHall].intensity = intensity[previousHall] * (previousHall == 0 ? 1 : supply);
                }
                pendants[current].shadows = LightShadows.Soft;
                previousHall = current;
            }

            // The starter in the old fluorescent ballast periodically fails, then recovers.
            float fault = Mathf.Repeat(age + current * 5.61f, 16.3f);
            float dip = current == 0 || state.contract is Contract.Harbour or Contract.Cinema ? 0 :
                Mathf.SmoothStep(0, .66f, 1 - Mathf.Abs(fault - 7) * 3);
            pendants[current].intensity = intensity[current] * (1 - dip) * (current == 0 ? 1 : supply);
        }

        public void Dispose()
        {
            for (int i = owned.Count - 1; i >= 0; --i)
            {
                if (!owned[i]) continue;
                if (live) Object.Destroy(owned[i]);
                else Object.DestroyImmediate(owned[i]);
            }
            owned.Clear();
            if (!live) return;
            RenderSettings.fog = previousFog;
            RenderSettings.fogColor = previousFogColour;
            RenderSettings.fogMode = previousFogMode;
            RenderSettings.fogDensity = previousDensity;
            RenderSettings.ambientLight = previousAmbient;
            RenderSettings.ambientMode = previousMode;
        }

        T Keep<T>(T resource) where T : Object
        {
            if (!live) resource.hideFlags = HideFlags.HideAndDontSave;
            owned.Add(resource);
            return resource;
        }

        internal static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            if (!Application.isPlaying) child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        MeshFilter Mount(Transform parent, string name, Mesh mesh, Vector3 at = default, Material finish = null)
        {
            var part = Child(parent, name, at).gameObject;
            var filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = finish ? finish : enamel;
            return filter;
        }

        Material Finish(string resource)
        {
            var material = Keep(new Material(Resources.Load<Shader>(resource)) { name = resource });
            material.SetTexture("_Grain", grain);
            return material;
        }

        void Atmosphere()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.21f, .26f, .31f) * (style ? style.ambient : 1);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = style ? style.fogDensity : .063f;
            RenderSettings.fogColor = style ? style.fog : new Color(.074f, .129f, .16f);

            var volume = Child(root, "Night service", Vector3.zero).gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            var profile = Keep(ScriptableObject.CreateInstance<VolumeProfile>());
            volume.sharedProfile = profile;
            var bloom = Keep(profile.Add<Bloom>());
            bloom.threshold.Override(1.03f);
            bloom.intensity.Override(style ? style.bloom : .22f);
            bloom.scatter.Override(.72f);
            var vignette = Keep(profile.Add<Vignette>());
            vignette.intensity.Override(.31f);
            vignette.smoothness.Override(.43f);
            Keep(profile.Add<Tonemapping>()).mode.Override(TonemappingMode.Neutral);
        }

        static Light Bulb(Transform hall, Vector3 local, int rgb, float power, float radius, bool down = false)
        {
            var lamp = Child(hall, down ? "Pendant" : "Spill", local).gameObject.AddComponent<Light>();
            lamp.type = down ? LightType.Spot : LightType.Point;
            lamp.range = radius;
            lamp.color = new Paint(rgb).pigment;
            lamp.intensity = power;
            lamp.shadows = LightShadows.None;
            if (down)
            {
                lamp.transform.localRotation = Quaternion.Euler(90, 0, 0);
                lamp.spotAngle = 112;
                lamp.innerSpotAngle = 53;
                lamp.shadowStrength = .94f;
                lamp.shadowBias = .12f;
                lamp.shadowNormalBias = .25f;
            }
            return lamp;
        }

        // Tileable value noise at several frequencies. The same 256 KiB texture serves all finishes.
        internal static Texture2D Weathering()
        {
            const int size = 256;
            var random = new System.Random(7645);
            var data = new Color32[size * size];
            var noise = new byte[size * size];
            random.NextBytes(noise);
            for (int y = 0; y < size; ++y)
                for (int x = 0; x < size; ++x)
                {
                    float large = ValueNoise(x, y, 32, noise) * .45f + ValueNoise(x, y, 8, noise) * .29f + ValueNoise(x, y, 4, noise) * .26f;
                    data[y * size + x] = new Color32((byte)large, (byte)ValueNoise(x, y, 2, noise), noise[y * size + x], 255);
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                name = "Glaze imperfections",
                anisoLevel = 4
            };
            tex.SetPixels32(data);
            tex.Apply(true, true);
            return tex;
        }

        static float ValueNoise(int x, int y, int period, byte[] noise)
        {
            int u = x / period, v = y / period, m = 256 / period - 1;
            int a = (v & m) * 256, b = ((v + 1) & m) * 256;
            float dx = Mathf.SmoothStep(0, 1, (x % period) / (float)period);
            float dy = Mathf.SmoothStep(0, 1, (y % period) / (float)period);
            return Mathf.Lerp(Mathf.Lerp(noise[a + u], noise[a + ((u + 1) & m)], dx),
                Mathf.Lerp(noise[b + u], noise[b + ((u + 1) & m)], dx), dy);
        }
    }
}
