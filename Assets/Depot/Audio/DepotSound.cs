using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    // Effects only. Voice transport has a separate mixer and lifecycle.
    internal sealed partial class DepotSound : IDisposable
    {
        readonly AudioSource space, desk, pulse, impact, projection;
        public float Atmosphere { get; set; } = .52f;
        readonly AudioSource[] steps = new AudioSource[4], bags = new AudioSource[6], creatures = new AudioSource[2];
        readonly float[] foot = new float[4], ring = new float[6], stalk = new float[2];
        readonly bool[] horn = new bool[4];
        readonly bool[] near = new bool[2], pursuing = new bool[2];
        readonly System.Random random = new System.Random(611);
        readonly SoundBank bank = new SoundBank();
        int count, held, cracked, caught;
        bool lamp, tracking;
        int countdown;
        float nextRush, beat, contactGap, warningGap;
        readonly Transform root;

        public DepotSound(Transform parent)
        {
            root = new GameObject("Акустика платформы").transform;
            root.SetParent(parent, false);
            space = Source("За стеной", true);
            projection = Source("Вступление", false);
            desk = Source("Касса", false);
            pulse = Source("Пульс", false);
            impact = Source("Перехват", true);
            impact.spatialBlend = 1;
            impact.maxDistance = 13;
            signal03 = Source("Семафор 03", true);
            signal12 = Source("Семафор 12", true);
            junction = Source("Стрелка", true);
            signal03.transform.position = ShiftState.Center(3) + Vector3.up;
            signal12.transform.position = ShiftState.Center(12) + Vector3.up;
            signal12.pitch = .86f;
            ending = Source("После рейса", false);
            telephone = Source("Телефон", true);
            keypad = Source("Номеронабиратель", true);
            cargo = Source("Живой багаж", true);
            telephone.spatialBlend = keypad.spatialBlend = cargo.spatialBlend = 1;
            telephone.maxDistance = 16;
            keypad.maxDistance = cargo.maxDistance = 10;
            for (int i = 0; i < 4; i++) steps[i] = Source("Ботинки " + i, true);
            for (int i = 0; i < 6; i++) bags[i] = Source("Замки " + i, true);
            for (int i = 0; i < 2; i++)
            {
                var src = creatures[i] = Source("Эхо " + i, true);
                src.spatialBlend = 1;
                src.maxDistance = 15;
            }
            Reset();
        }

        AudioSource Source(string name, bool spatial)
        {
            var a = new GameObject(name).AddComponent<AudioSource>();
            a.transform.SetParent(root, false);
            a.playOnAwake = false;
            a.spatialBlend = spatial ? .96f : 0;
            a.dopplerLevel = 0;
            a.minDistance = 2;
            a.maxDistance = 20;
            a.rolloffMode = AudioRolloffMode.Linear;
            return a;
        }

        public void Click() => desk.PlayOneShot(bank.paper, .64f);
        public void Hover() => desk.PlayOneShot(bank.key, .15f);
        public void Chime() => desk.PlayOneShot(bank.bell, .39f);
        public void Hit() => desk.PlayOneShot(bank.thud, .86f);
        public void End(bool ok, ShiftState state)
        {
            StopProjection();
            ResetContract();
            space.Stop();
            pulse.Stop();
            foreach (var src in creatures) src.Stop();
            if (ok && state.contract == Contract.Return)
            {
                ending.PlayOneShot(bank.wheels, .41f);
                coda = state.homebound ? bank.home : bank.loop;
                nextNote = 0;
                elapsed = 0;
            }
            else
            {
                desk.PlayOneShot(ok ? bank.win : bank.lose, .8f);
                if (ok) desk.PlayOneShot(bank.wheels, .33f * Atmosphere);
            }
        }
        public void Reset()
        {
            count = 0; held = -1; lamp = true; nextRush = 14 + random.Next(10);
            tracking = false;
            countdown = 0;
            contactGap = warningGap = beat = 0;
            stalk[0] = 2.5f;
            stalk[1] = 4;
            Array.Clear(near, 0, near.Length);
            Array.Clear(pursuing, 0, pursuing.Length);
            StopProjection();
            desk.Stop();
            impact.Stop();
            pulse.Stop();
            space.Stop();
            ResetContract();
            foreach (var group in new[] { steps, bags, creatures })
                foreach (var src in group) src.Stop();
            Array.Clear(horn, 0, 4);
            Array.Clear(ring, 0, 6);
        }

        public void Tick(float dt, ShiftState state, int local, bool paused, bool title = false)
        {
            space.volume = Atmosphere;
            projection.volume = Atmosphere;
            ending.volume = Atmosphere;
            if (coda != null) TickEnding(dt);
            foreach (var src in creatures) src.volume = Clamp01(Atmosphere * 1.4f);
            if (state == null && title)
            {
                TickTitle(dt);
                return;
            }
            // In solo mode the world is paused during the film, but the film is not.
            if (state != null && state.intro > 0 && state.phase == Phase.Playing)
            {
                TickArrival(state);
                return;
            }
            StopProjection();
            if (state == null || paused || state.phase != Phase.Playing) return;
            var me = state.crew[local];
            if (lamp != me.lamp) desk.PlayOneShot(bank.key, .65f);
            int remaining = CeilToInt(state.lastCall);
            if (remaining > 0 && countdown == 0) desk.PlayOneShot(bank.reed, .48f);
            else if (remaining > 0 && remaining <= 3 && remaining != countdown) Chime();
            countdown = remaining;
            if (state.delivered > count) Chime();
            else if (held != me.carrying && (!tracking || state.caught == caught))
                desk.PlayOneShot(bank.paper, .94f);
            // The first LAN snapshot can already contain old throws.
            if (tracking && (state.cracked > cracked || state.caught > caught))
            {
                impact.transform.position = state.impact;
                if (state.cracked > cracked)
                {
                    impact.PlayOneShot(bank.shatter, .89f);
                    ring[ShiftState.GlassBag] = .66f;
                }
                if (state.caught > caught) impact.PlayOneShot(bank.catchBag, .83f);
            }
            tracking = true;
            cracked = state.cracked;
            caught = state.caught;
            if (count < 2 && state.delivered >= 2) desk.PlayOneShot(bank.knock, .68f * Atmosphere);
            lamp = me.lamp; count = state.delivered; held = me.carrying;
            if (state.contract == Contract.Call) TickPhones(dt, state);
            if (state.contract == Contract.Living) TickCargo(dt, state);
            if (state.contract == Contract.Return) TickDepot(state);
            if (state.contract is Contract.Harbour or Contract.Cinema) TickBranch(state);
            for (int i = 0; i < 4; i++)
            {
                var p = state.crew[i];
                if (!p.active) continue;
                var src = steps[i];
                src.transform.position = p.pos + Vector3.up * .6f;
                // A failed dial also raises honk for AI hearing. Let the busy tone play alone.
                bool wrongNumber = state.contract == Contract.Call && state.alarm > 2.45f &&
                    p.honk <= .5f && LinePhones.Near(p.pos, state.receiverRoom);
                if (p.honk > 0 && !horn[i] && !wrongNumber)
                {
                    src.pitch = 1.05f - .085f * i;
                    src.PlayOneShot(bank.reed, .83f);
                }
                horn[i] = p.honk > 0;
                if (p.noise <= 0 || horn[i]) { foot[i] = .04f; continue; }
                if ((foot[i] -= dt) > 0) continue;
                bool fast = p.noise > .6f;
                src.pitch = .86f + (float)random.NextDouble() * .24f;
                src.PlayOneShot(bank.walk, fast ? .53f : .26f);
                foot[i] = fast ? .286f : .44f;
            }
            for (int i = 0; i < 6; i++)
            {
                var bag = state.bags[i];
                if (bag.ring <= 0) { ring[i] = 0; continue; }
                bags[i].transform.position = bag.pos;
                if ((ring[i] -= dt) > 0) continue;
                bags[i].pitch = .84f + .057f * i;
                bags[i].PlayOneShot(bank.metal, .64f);
                ring[i] = .81f;
            }
            float threat = TickVisitors(dt, state, me);
            if ((beat -= dt) < 0 && threat > .25f && me.down <= 0)
            {
                pulse.PlayOneShot(bank.heartbeat, .14f + threat * .35f);
                beat = 1.17f - .6f * threat;
            }
            if ((nextRush -= dt) < 0 && threat < .19f && ShiftState.Room(me.pos) != 0 &&
                contactGap < 5 && (state.contract != Contract.Call || state.alarm <= 0))
            {
                bool house = state.contract == Contract.Call;
                space.transform.position = me.pos + Quaternion.Euler(0, me.yaw + random.Next(85, 270), 0) *
                    Vector3.forward * 3.5f + Vector3.up * (house ? 3.15f : .8f);
                int chance = random.Next(5);
                AudioClip detail = state.contract switch
                {
                    Contract.Call => chance < 3 ? bank.upstairs : bank.latch,
                    Contract.Living => chance < 3 ? bank.gurney : bank.drip,
                    Contract.Return => chance < 2 ? bank.latch : bank.relay,
                    _ => chance == 0 ? bank.giggle : chance < 3 ? bank.relay : bank.shuffle
                };
                space.pitch = .91f + (float)random.NextDouble() * .16f;
                space.PlayOneShot(detail, .71f);
                nextRush = 24 + random.Next(34);
            }
        }

        bool wheelOpen, projected;
        float lastWater;

        void TickBranch(ShiftState s)
        {
            if (observed)
            {
                if (s.contract == Contract.Harbour)
                {
                    if (s.sluiceOpen && !wheelOpen)
                    {
                        cargo.transform.position = ShiftState.Center(s.sluice) + Vector3.up;
                        cargo.PlayOneShot(bank.latch,.61f);
                    }
                    if (s.tide <= 3 && lastWater > 3) desk.PlayOneShot(bank.relay,.40f);
                    if (s.tide < 0 && lastWater >= 0) desk.PlayOneShot(bank.drip,.52f);
                }
                else
                {
                    if (!projected && s.projecting) desk.PlayOneShot(bank.relay,.55f);
                    if (s.bursts > bursts) desk.PlayOneShot(bank.busy,.38f);
                }
            }
            lastWater = s.tide;
            wheelOpen = s.sluiceOpen;
            projected = s.projecting;
            bursts = s.bursts;
            observed = true;
        }

        public void Dispose() => bank.Dispose();
    }
}
