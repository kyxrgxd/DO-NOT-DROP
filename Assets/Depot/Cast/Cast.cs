using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Depot
{
    /// <summary>Visuals for a single station. All motion is derived from snapshots.</summary>
    public sealed partial class Cast : System.IDisposable
    {
        sealed class Puppet
        {
            public Transform root, body, head, left, right, legL, legR, lamp, lampFace, pull;
            public Transform hornL, hornR, jaw, handL, handR;
            public Transform minute, hour, pendulum, iris;
            public float pursuit;
            public Light spot;
            public float stride, motion, clock;
            public Vector3 last;
            public bool placed;
            MeshRenderer[] uniform;
            public bool OverlapsView { get; private set; }

            public void CacheUniform()
            {
                // Capture before the first pickup, so a transferred bag can never remain hidden.
                uniform = root.GetComponentsInChildren<MeshRenderer>(true);
            }

            public void KeepViewClear(Transform camera, bool down)
            {
                Vector3 delta = root.position - camera.position;
                delta.y = 0;
                // Two start ranks fit the door. Do not frame the back of a teammate's
                // cap when the whole team walks through it in single file.
                float facing = Vector3.Dot(delta.normalized, camera.forward);
                bool directlyAhead = facing > (OverlapsView ? .83f : .88f);
                float radius = (directlyAhead ? 1.04f : .52f) + (OverlapsView ? .1f : 0);
                bool inside = !down && delta.sqrMagnitude < radius * radius;
                if (inside == OverlapsView) return;
                OverlapsView = inside;
                // The torch still lights the room. Movement and handoffs stay host-authoritative.
                foreach (var mesh in uniform) mesh.enabled = !inside;
            }

            public void Advance(float dt, Vector3 pos, float yaw)
            {
                float distance = (pos - last).magnitude;
                if (!placed || distance > 1.5f)
                {
                    root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                    placed = true;
                    distance = 0;
                }
                else
                {
                    float blend = 1 - Mathf.Exp(-24 * dt);
                    root.position = Vector3.Lerp(root.position, pos, blend);
                    root.rotation = Quaternion.Slerp(root.rotation, Quaternion.Euler(0, yaw, 0), blend);
                }
                last = pos;
                float speed = distance / Mathf.Max(.001f, dt);
                motion = Mathf.Lerp(motion, Mathf.Clamp(speed / 3.2f, 0, 1.6f), 1 - Mathf.Exp(-10 * dt));
                stride += Mathf.Min(distance, .28f) * 3.1f;
            }
        }

        static readonly int[] Livery = { 0xED573F, 0x26C7B4, 0xF4B02B, 0xB397EE };
        readonly Puppet[] workers = new Puppet[4], guests = new Puppet[2];
        readonly MeshRenderer[] luggage = new MeshRenderer[6];
        MeshRenderer fractures;
        readonly Transform rig, torch, leftHand, dial;
        readonly Contract route;
        readonly int exhibitIndex;
        readonly Camera eye;
        readonly Light beam;
        readonly Texture2D grain;
        float time, lift;
        int previousBag = -1;

        // Only the two visitors on this ticket are built. An exhibit has no porters,
        // hand models, luggage or extra lights, and shares the same animation code.
        public static Cast Exhibit(Transform root, Camera cam, Contract contract, int index)
        {
            if ((uint)index > 1) throw new System.ArgumentOutOfRangeException(nameof(index));
            return new Cast(root, cam, contract, index);
        }

        public Cast(Transform root, Camera cam, Contract contract = Contract.Baggage)
            : this(root, cam, contract, -1) { }

        Cast(Transform root, Camera cam, Contract contract, int index)
        {
            route = contract;
            exhibitIndex = index;
            enamel = new Material(Resources.Load<Shader>("DepotEnamel")) { name = "Platform • Livery" };
            grain = Station.Weathering();
            enamel.SetTexture("_Grain", grain);
            eye = cam;
            if (index >= 0)
            {
                guests[index] = MakePassenger(root, index);
                return;
            }
            rig = Joint(root, "View • hands");
            torch = MakeTorch(rig, true, out dial);
            leftHand = MakeHand(rig);
            beam = Spotlight(rig, true);
            for (int i = 0; i < workers.Length; i++)
            {
                workers[i] = MakePorter(root, i);
                workers[i].CacheUniform();
            }
            for (int i = 0; i < guests.Length; i++) guests[i] = MakePassenger(root, i);
            switch (route)
            {
                case Contract.Return:
                    luggage[0] = MakeFatherCase(root);
                    return;
                case Contract.Harbour:
                    boats = new[] { MakeDuck(root, 0), MakeDuck(root, 1) };
                    return;
                case Contract.Cinema:
                    luggage[0] = MakeFilm(root);
                    return;
            }
            for (int i = 0; i < luggage.Length; ++i)
            {
                if (contract == Contract.Living && i == ShiftState.LivingBag)
                    luggage[i] = MakeLivingBag(root);
                else if (contract == Contract.Baggage && i == ShiftState.GlassBag)
                    luggage[i] = MakeGlass(root);
                else luggage[i] = MakeBag(root, i);
            }
        }

        Puppet MakePassenger(Transform root, int index)
        {
            if (index == 0) return route == Contract.Call ? MakeOperator(root) : MakeListener(root);
            return route switch
            {
                Contract.Baggage => MakeClockmaker(root),
                Contract.Living => MakeOrderly(root),
                Contract.Return => MakeLamplighter(root),
                Contract.Harbour => MakeDiver(root),
                Contract.Cinema => MakeProjectionist(root),
                _ => MakeStowaway(root)
            };
        }

        public void Pose(float dt, Visitor visitor)
        {
            if (exhibitIndex < 0) throw new System.InvalidOperationException("Pose requires an exhibit");
            PoseVisitor(dt, visitor, exhibitIndex);
        }

        void PoseVisitor(float dt, Visitor visitor, int index, float tide = 18f)
        {
            var p = guests[index];
            p.Advance(dt, visitor.pos, visitor.yaw);
            if (index == 0 && route == Contract.Call) AnimateOperator(dt, p, visitor.hunting);
            else if (index == 1 && route == Contract.Baggage) AnimateClockmaker(dt, p, visitor.hunting);
            else if (index == 1 && route == Contract.Living) AnimateOrderly(dt, p, visitor.hunting);
            else if (index == 1 && route == Contract.Return) AnimateLamplighter(dt, p, visitor.hunting);
            else if (index == 1 && route == Contract.Harbour) AnimateDiver(dt, p, visitor.hunting, tide);
            else if (index == 1 && route == Contract.Cinema) AnimateProjectionist(dt, p, visitor.hunting);
            else AnimateVisitor(dt, p, visitor, index);
        }

        static Light Spotlight(Transform parent, bool local)
        {
            var light = Joint(parent, "Torch beam").gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(1, .941f, .802f);
            light.innerSpotAngle = 23;
            light.spotAngle = 62;
            light.intensity = local ? 15 : 8;
            light.range = 15;
            // Keep the pendant and first-person beam sharp with all four workers in one room.
            if (!local && Application.isPlaying)
                light.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier =
                    UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            light.shadows = local ? LightShadows.Soft : LightShadows.Hard;
            light.shadowStrength = .95f;
            light.shadowBias = .12f;
            light.shadowNormalBias = .13f;
            light.shadowNearPlane = .05f;
            return light;
        }

        public void Tick(float dt, ShiftState state, int localId)
        {
            time += dt;
            bool firstPerson = localId >= 0 && state.crew[localId].active && state.crew[localId].down <= 0;
            rig.gameObject.SetActive(firstPerson);
            for (int i = 0; i < workers.Length; i++)
            {
                Worker w = state.crew[i];
                var puppet = workers[i];
                puppet.root.gameObject.SetActive(w.active && i != localId);
                if (!w.active) { puppet.placed = false; continue; }
                puppet.Advance(dt, w.pos, w.yaw);
                if (i != localId)
                {
                    AnimatePorter(w, puppet);
                    puppet.KeepViewClear(eye.transform, w.down > 0);
                }
                else if (firstPerson) AnimateHands(dt, w, puppet);
            }
            for (int i = 0; i < guests.Length; ++i) PoseVisitor(dt, state.monsters[i], i, state.tide);
            if (route == Contract.Harbour)
            {
                for (int i = 0; i < boats.Length; ++i) AnimateDuck(dt, state, i);
                return;
            }
            if (route == Contract.Return)
            {
                seal03.enabled = (state.signals & 1) == 0;
                seal12.enabled = (state.signals & 2) == 0;
            }
            for (int i = 0; i < luggage.Length; ++i)
            {
                var bag = state.bags[i];
                var mesh = luggage[i];
                if (!mesh) continue;
                bool held = bag.owner >= 0;
                bool first = held && bag.owner == localId;
                bool obscures = held && !first && workers[bag.owner].OverlapsView;
                mesh.gameObject.SetActive(bag.owner != -2 && !obscures);
                if (bag.owner == -2) continue;
                if (i == ShiftState.GlassBag && fractures != null) fractures.enabled = bag.cracked;
                var tr = mesh.transform;
                var parent = held ? (first ? leftHand : workers[bag.owner].pull) : rig.parent;
                if (tr.parent != parent)
                {
                    tr.SetParent(parent, false);
                    mesh.shadowCastingMode = first ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    if (living != null && i == ShiftState.LivingBag)
                        living.jaw.shadowCastingMode = mesh.shadowCastingMode;
                    tr.localScale = Vector3.one * (first ? .88f : held ? .85f : 1);
                }
                if (held)
                {
                    tr.localPosition = Vector3.down * (HandleHeight * tr.localScale.y);
                    tr.localRotation = Quaternion.identity;
                }
                else
                {
                    float buzz = Mathf.Clamp01(bag.ring * 4);
                    float wobble = Mathf.Sin(49 * time + i) * buzz;
                    float air = Mathf.Clamp01(bag.pos.y * 2);
                    tr.position = bag.pos + V(.009f * wobble, .021f * Mathf.Abs(wobble), 0);
                    tr.rotation = Quaternion.Euler(air * 13, -17f + 53 * i + air * 33, 4 * wobble + air * 25);
                }
                if (living != null && i == ShiftState.LivingBag)
                    AnimateLivingBag(dt, state, tr, held, first);
                if (route == Contract.Cinema) AnimateFilm(dt, state, tr, held);
            }
        }

        void AnimateHands(float dt, Worker w, Puppet puppet)
        {
            // Compress the whole assembly about the eye. Even at full pitch it stays
            // inside the collision radius. No overlay camera, no flashlight self-shadow.
            rig.SetPositionAndRotation(eye.transform.position, eye.transform.rotation);
            float aspect = Mathf.Min(1, eye.aspect / 1.58f);
            rig.localScale = Vector3.one * .175f;
            float sway = Mathf.Sin(puppet.stride) * puppet.motion;
            float bob = Mathf.Sin(puppet.stride * 2) * puppet.motion;
            float breath = .005f * Mathf.Sin(2.5f * time);
            float toot = Mathf.Sin(w.honk * 22) * w.honk;
            float jolt = Mathf.Clamp01((w.hurt - 2) * 2.5f);
            torch.localPosition = V(.344f * aspect + .019f * sway, -.284f + breath + .012f * bob - .05f * jolt, .585f);
            torch.localRotation = Quaternion.Euler(-7 + 1.6f * bob + toot * 11, -17 + 2 * sway, 6 + 3 * sway + toot * 16);
            beam.enabled = w.lamp;
            beam.transform.localPosition = V(.135f, -.1f, 1);
            dial.gameObject.SetActive(w.lamp);
            leftHand.gameObject.SetActive(w.carrying >= 0);
            if (previousBag != w.carrying) lift = 0;
            previousBag = w.carrying;
            lift = Mathf.MoveTowards(lift, 1, dt * 4);
            leftHand.localPosition = V(-.485f * aspect + .023f * sway, -.254f + breath - .02f * bob - .42f * (1 - lift) * (1 - lift), .712f);
            leftHand.localRotation = Quaternion.Euler(4, -8, 3 + 3 * sway);
            bool reel = film != null && w.carrying == 0;
            if ((living != null && w.carrying == ShiftState.LivingBag) || (fractures != null && w.carrying == ShiftState.GlassBag)
                || (route == Contract.Return && w.carrying == 0) || reel)
            {
                // Frame the fragile cargo below the reticle, even at narrow fields of view.
                float halfHeight = Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad * .5f);
                float height = reel ? .125f - .29f * halfHeight : .105f - .34f * halfHeight;
                float depth = reel ? Mathf.Max(.87f, .58f / halfHeight) : Mathf.Max(.79f, .52f / halfHeight);
                leftHand.localPosition = V(-.54f * aspect + .016f * sway,
                    height + breath - .012f * bob - .54f * (1 - lift) * (1 - lift), depth);
                leftHand.localRotation = Quaternion.Euler(20, -32, 3 + 2 * sway);
            }
        }

        void AnimatePorter(Worker w, Puppet p)
        {
            float step = Mathf.Sin(p.stride) * p.motion;
            float hop = Mathf.Abs(step);
            float honk = Mathf.Sin(w.honk * 22) * w.honk;
            float idle = Mathf.Sin(2.4f * time + p.root.position.x) * Mathf.Clamp01(1 - p.motion);
            bool down = w.down > 0;
            p.body.localPosition = down ? V(0, .27f, .76f) : V(0, .04f * hop, .0f);
            p.body.localRotation = down ? Quaternion.Euler(-90, 0, 0) :
                Quaternion.Euler(4 * p.motion, 3 * step, 4 * step + 17 * honk);
            p.head.localRotation = Quaternion.Euler(w.pitch * .5f - 22 * honk + idle * 2, 8 * honk + 3 * idle, -8 * honk - idle);
            p.legL.localRotation = Quaternion.Euler(28 * step, 0, 0);
            p.legR.localRotation = Quaternion.Euler(-28 * step, 0, 0);
            p.left.localRotation = w.catching ? Quaternion.Euler(-118 + 10 * idle, -12, -9) :
                Quaternion.Euler(w.carrying < 0 ? -23 * step : -13 - 7 * step, 0, -8);
            p.right.localRotation = Quaternion.Euler(-6 + 4 * step + idle * 2, 0, 6);
            p.lamp.rotation = p.root.rotation * Quaternion.Euler(w.pitch, 0, 0);
            p.lampFace.gameObject.SetActive(w.lamp && !down);
        }

        public void Dispose()
        {
            // The pre-build check constructs the real visitor rigs in edit mode.
            void Release(Object item)
            {
                if (Application.isPlaying) Object.Destroy(item);
                else Object.DestroyImmediate(item);
            }
            foreach (var mesh in meshes) Release(mesh);
            meshes.Clear();
            if (grain)
            {
                Release(grain);
                Release(enamel);
            }
        }
    }
}
