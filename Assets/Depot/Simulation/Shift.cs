using System;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    /// <summary>Owns one shift. Only the host ticks it. Clients receive ShiftState.</summary>
    public sealed partial class Shift
    {
        readonly StationMap map;
        readonly Visitors visitors;
        readonly Vector3[] velocities = new Vector3[BagCount];
        readonly float[] hornCooldown = new float[4];
        readonly bool[] winded = new bool[4];
        readonly bool[] received = new bool[4];
        static Vector3 Spawn(int slot) => new Vector3((slot & 1) == 0 ? -.46f : .46f, 0,
            slot < 2 ? -1.15f : -.25f);
        public ShiftState State { get; }

        public Shift(int seed, int duration = 360, int quota = 4, Contract contract = Contract.Baggage, bool express = false)
        {
            State = new ShiftState
            {
                seed = seed,
                contract = contract,
                express = express,
                seconds = Mathf.Clamp(duration, 30, 1800),
                target = Mathf.Clamp(quota, 1, BagCount),
                monsters = new[] { new Visitor { pos = Center(10) }, new Visitor { pos = Center(15) } }
            };
            for (int i = 0; i < State.crew.Length; ++i) State.crew[i] = new Worker();
            var rng = new System.Random(seed);
            map = new StationMap(State.doors, rng, contract);
            visitors = new Visitors(State, map, rng);
            if (contract == Contract.Call) LinePhones.Configure(State);

            BaggagePlan.Place(State, rng);
            if (contract == Contract.Harbour) ferry = new Ferry(State, map);
        }

        public void Join(int id)
        {
            if (State.crew[id].active || State.phase != Phase.Playing) return;
            State.crew[id] = new Worker { active = true, pos = Spawn(id), hp = State.express ? 2 : 3 };
            hornCooldown[id] = 0;
            winded[id] = false;
        }

        public void Leave(int id)
        {
            Worker p = State.crew[id];
            if (p.carrying >= 0) Release(p, false);
            State.crew[id] = new Worker();
            if (State.caller == id) State.caller = -1;
        }

        public void Tick(float dt, Intent[] inputs)
        {
            if (State.phase != Phase.Playing || !(dt > 0) || float.IsInfinity(dt)) return;
            // Bound displacement at walls even if a long frame reaches the simulation.
            bool presses = true;
            while (dt > 0 && State.phase == Phase.Playing)
            {
                float step = Mathf.Min(dt, 1f / 30f);
                Step(step, inputs, presses);
                dt -= step;
                presses = false;
            }
        }

        void Step(float dt, Intent[] inputs, bool presses)
        {
            State.elapsed += Mathf.Min(State.seconds, dt);
            State.seconds = Mathf.Max(0, State.seconds - dt);
            if (State.seconds == 0)
            {
                if (State.lastCall > 0) Depart();
                else Finish(Phase.Lost, "Поезд ушёл без вас");
                return;
            }
            State.alarm = Mathf.Max(0, State.alarm - dt);
            escapedThisStep = false;
            System.Array.Clear(received, 0, received.Length);
            if (ferry == null)
                for (int i = 0; i < BagCount; ++i) MoveBag(i, dt, inputs);
            for (int i = 0; i < State.crew.Length; ++i)
            {
                if (!State.crew[i].active) continue;
                Move(i, inputs[i], dt, presses);
            }
            if (presses)
            {
                deskPressed = false;
                bool departureReady = State.ReadyToLeave;
                caseUnlocked = State.signals == 3;
                switchAvailable = State.returning && State.lastCall <= 0;
                bool answered = State.answered;
                bool canDial = State.contract == Contract.Call && State.answered && !State.connected;
                for (int i = 0; i < State.crew.Length; ++i)
                {
                    Worker p = State.crew[i];
                    if (!p.active || p.down > 0 || received[i]) continue;
                    if (inputs[i].drop && p.carrying >= 0)
                    {
                        int tossed = p.carrying;
                        Release(p, true);
                        thrower[tossed] = i;
                        Tell(p, IsGlass(tossed) ? "Лови! Стекло!" : "Багаж звенит! Отойди от него");
                    }
                    else if (inputs[i].use) Interact(i, true, departureReady, answered);
                    else if (canDial && Dial(p, inputs[i].digit)) canDial = false;
                    if (State.phase != Phase.Playing) return;
                }
            }

            if (State.contract == Contract.Return) CaseTune(dt);
            if (ferry != null) Sail(dt);
            if (State.contract == Contract.Cinema) Develop(dt);
            visitors.Tick(dt);
            int alive = 0;
            for (int i = 0; i < State.crew.Length; ++i)
            {
                Worker p = State.crew[i];
                if (!p.active) continue;
                int attacker = visitors.Attacker(p);
                if (attacker >= 0)
                {
                    if (p.carrying >= 0) Release(p, false);
                    p.hurt = 2.4f;
                    if (--p.hp <= 0)
                    {
                        p.down = State.express ? 30 : 15;
                        p.lamp = false;
                        p.noise = p.voice = 0;
                        Tell(p, "Жди помощи от напарника");
                    }
                    else Tell(p, PassengerRules.Identity(State.contract, attacker) switch
                    {
                        PassengerRules.Watchmaker => "Стрелка прошла по плечу",
                        PassengerRules.Operator => "В трубке слышно твоё дыхание",
                        PassengerRules.Orderly => "На рукаве остался бинт",
                        PassengerRules.Lamplighter => "Фонарщик идёт на свет. Погаси фонарь [F]",
                        PassengerRules.Diver => "Водолаз! Замри до отлива",
                        PassengerRules.Projectionist => "Смотри на Киномеханика, пока он рядом",
                        PassengerRules.Listener => "Кто-то дышит за спиной",
                        _ => "В глазах потемнело"
                    });
                }
                p.catching = ferry == null && inputs[i].catchHeld && p.down <= 0 && p.carrying < 0;
                p.prompt = p.down > 0 ? "" : Interact(i, false);
                if (p.down <= 0) ++alive;
                if (p.carrying >= 0) State.bags[p.carrying].pos = p.pos;
            }
            if (alive == 0) Finish(Phase.Lost, "Смена осталась на платформе");
            else Boarding(dt);
        }

        void Finish(Phase phase, string result)
        {
            State.phase = phase;
            State.result = result;
        }

        static void Tell(Worker p, string line)
        {
            p.notice = line;
            p.noticeTime = 2.4f;
        }

        static float Axis(float v, float max) => float.IsNaN(v) || float.IsInfinity(v) ? 0 : Mathf.Clamp(v, -max, max);

        internal static Vector3 Facing(float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
        }

        void Move(int id, Intent intent, float dt, bool presses)
        {
            Worker p = State.crew[id];
            p.yaw = Axis(intent.yaw, 1000000) % 360;
            p.pitch = Axis(intent.pitch, 89);
            p.hurt = Mathf.Max(0, p.hurt - dt);
            p.noticeTime = Mathf.Max(0, p.noticeTime - dt);
            p.honk = Mathf.Max(0, p.honk - dt);
            p.voice = p.down > 0 ? 0 : Mathf.Max(0, Axis(intent.voice, 1));
            hornCooldown[id] = Mathf.Max(0, hornCooldown[id] - dt);
            if (p.down > 0)
            {
                p.down = Mathf.Max(0, p.down - dt);
                if (p.down == 0)
                {
                    p.pos = Spawn(id);
                    Revive(p);
                    Tell(p, "Очнулся у стойки выдачи");
                }
                return;
            }
            if (presses && intent.flash) p.lamp = !p.lamp;
            bool honked = presses && intent.honk && hornCooldown[id] <= 0;
            if (honked)
            {
                p.honk = .65f;
                hornCooldown[id] = 2f;
            }
            Vector3 face = Facing(p.yaw);
            Vector3 dir = face * Axis(intent.forward, 1) + new Vector3(face.z, 0, -face.x) * Axis(intent.strafe, 1);
            dir = Vector3.ClampMagnitude(dir, 1);
            bool moving = dir.sqrMagnitude > .001f;
            bool run = intent.run && !winded[id] && moving;
            bool loaded = p.carrying >= 0;
            bool soothe = IsLiving(p.carrying) && intent.soothe && !run;
            float speed = run ? (loaded ? 4.65f : 5.65f) : (loaded ? 2.45f : 3.2f);
            if (soothe) speed = 1.35f;
            Vector3 start = p.pos;
            p.pos = map.Walk(start, dir * (speed * dt));
            if (ferry != null)
            {
                p.moving = moving && (p.pos != start || dt < .00001f);
                if (honked) CallBoats(id, p);
            }
            p.noise = p.honk > 0 ? 1f : !moving ? 0 : run ? .83f : loaded ? .35f : .12f;
            p.stamina = Mathf.Clamp01(p.stamina + dt * (run ? (loaded ? -.31f : -.21f) : .22f));
            if (p.stamina <= 0)
            {
                winded[id] = true;
                if (loaded)
                {
                    bool living = IsLiving(p.carrying);
                    if (living) received[id] = true;
                    Release(p, false);
                    Tell(p, living ? "Выдохся! Ящик выскользнул" : "Выдохся! Чемодан выскользнул");
                }
            }
            else if (p.stamina >= .32f) winded[id] = false;
            if (IsLiving(p.carrying)) CarryLiving(id, run, soothe, dt);
        }

        static void Revive(Worker p)
        {
            p.hp = 2;
            p.down = 0;
            p.hurt = 2.4f;
            p.lamp = true;
            p.stamina = 1;
        }

        // Same target selection for hints and execution. Every E is revalidated on the host.
        string Interact(int id, bool execute, bool departureReady = true, bool answered = false)
        {
            Worker p = State.crew[id];
            for (int i = 0; i < State.crew.Length; ++i)
            {
                Worker other = State.crew[i];
                if (!other.active || other.down <= 0 || (other.pos - p.pos).sqrMagnitude > 4 || !map.Clear(p.pos, other.pos)) continue;
                if (execute)
                {
                    Revive(other);
                    received[i] = true;
                    Tell(other, "Напарник поставил тебя на ноги");
                    Tell(p, "Напарник снова в строю");
                }
                return "E  Поднять";
            }
            if (State.contract == Contract.Call && !State.connected)
            {
                string phone = Phone(id, p, execute, execute ? answered : State.answered);
                if (phone != null) return phone;
            }
            if (State.contract == Contract.Cinema && p.carrying == 0 &&
                (p.pos - Center(15)).sqrMagnitude <= 4 && map.Clear(p.pos, Center(15)))
                return LoadFilm(p, execute);
            if ((p.pos - Desk).sqrMagnitude <= 2.25f * 2.25f && (State.Load >= State.target || p.carrying >= 0))
                return AtDesk(p, execute, departureReady);
            if (ferry != null) return Sluice(p, execute);
            if (p.carrying >= 0)
            {
                if (State.contract == Contract.Return)
                {
                    string action = ReturnAction(p, execute);
                    if (action != null) return action;
                }
                float best = 2.15f;
                int to = -1;
                for (int i = 0; i < State.crew.Length; ++i)
                {
                    Worker other = State.crew[i];
                    if (!other.active || other.down > 0 || other.carrying >= 0) continue;
                    Vector3 delta = other.pos - p.pos;
                    float d = delta.magnitude;
                    if (d >= best || Vector3.Dot(delta, Facing(p.yaw)) < d * .72f || !map.Clear(p.pos, other.pos)) continue;
                    best = d;
                    to = i;
                }
                if (to < 0) return "";
                if (execute)
                {
                    received[to] = true;
                    State.bags[p.carrying].owner = to;
                    State.crew[to].carrying = p.carrying;
                    bool living = IsLiving(p.carrying);
                    if (living) Settle(to);
                    if (State.contract == Contract.Return) State.nextChime = TunePeriod;
                    p.carrying = -1;
                    Tell(p, living ? "Ящик затих у напарника" : "Багаж передан");
                    Tell(State.crew[to], State.contract == Contract.Cinema ? "Плёнка! Гаси свет и неси в 15" :
                        living ? "Ящик затих. Неси к стойке 00" : "Лови! Неси к стойке 00");
                }
                return "E  Передать";
            }
            float bestDistance = 4;
            int nearest = -1;
            for (int i = 0; i < BagCount; ++i)
            {
                Bag bag = State.bags[i];
                if (bag.owner != -1 || thrower[i] >= 0 || (i == LivingBag && escapedThisStep)) continue;
                Vector3 floor = bag.pos;
                floor.y = 0;
                float d = (floor - p.pos).sqrMagnitude;
                if (d > bestDistance || !map.Clear(p.pos, floor)) continue;
                nearest = i;
                bestDistance = d;
            }
            // Recover a dropped case before touching the switch at the same spot.
            if (State.contract == Contract.Return && (nearest < 0 || !State.returning))
            {
                string action = ReturnAction(p, execute);
                if (action != null) return action;
            }
            if (nearest < 0) return "";
            if (execute)
            {
                p.carrying = nearest;
                State.bags[nearest].owner = id;
                State.bags[nearest].ring = 0;
                velocities[nearest] = Vector3.zero;
                if (State.contract == Contract.Return && !State.returning) TakeCase();
                else if (State.contract == Contract.Cinema)
                    Tell(p, p.lamp ? "Погаси фонарь [F]. Плёнку в проектор 15" : "Береги плёнку от света. Проектор в 15");
                else if (IsLiving(nearest))
                {
                    State.lastCarrier = id;
                    Tell(p, "Держи R на шагу или передай ящик");
                }
                else if (IsGlass(nearest) && !State.bags[nearest].cracked)
                    Tell(p, "Хрупкое! Целая колба стоит двух мест");
                else if (State.contract == Contract.Baggage && State.delivered == 0)
                    Tell(p, "Береги силы. На бегу легко уронить багаж");
            }
            if (State.contract == Contract.Return) return "E  Взять чемодан отца";
            if (State.contract == Contract.Cinema) return "E  Взять плёнку";
            return IsLiving(nearest) ? "E  Взять ящик" : IsGlass(nearest) ? "E  Взять колбу" : "E  Взять багаж";
        }

        void Release(Worker p, bool toss)
        {
            int index = p.carrying;
            if (IsLiving(index)) State.calming = 0;
            Bag bag = State.bags[index];
            p.carrying = -1;
            bag.owner = -1;
            bag.ring = 5;
            thrower[index] = -1;
            bag.pos = p.pos + Vector3.up * .86f;
            velocities[index] = toss ? Facing(p.yaw) * 7.5f + Vector3.up * 2 : Vector3.zero;
        }

        void MoveBag(int index, float dt, Intent[] inputs)
        {
            Bag bag = State.bags[index];
            if (bag.owner != -1) return;
            bag.ring = Mathf.Max(0, bag.ring - dt);
            Vector3 v = velocities[index];
            if (bag.pos.y <= 0 && v.sqrMagnitude == 0) return;
            v.y -= 13f * dt;
            var incoming = v;
            Vector3 pos = map.Slide(bag.pos, v * dt, .48f, ref v);
            if ((incoming - v).sqrMagnitude > 16)
            {
                thrower[index] = -1;
                BreakGlass(index, pos);
            }
            pos.y += v.y * dt;
            if (pos.y > .18f && thrower[index] >= 0 && TryCatch(index, pos, inputs)) return;
            if (pos.y <= 0)
            {
                pos.y = 0;
                thrower[index] = -1;
                if (v.y < -3.2f) BreakGlass(index, pos);
                v.y = -v.y * .38f;
                v.x *= .55f;
                v.z *= .55f;
                if (v.y < .45f) v = Vector3.zero;
            }
            velocities[index] = v;
            bag.pos = pos;
        }
    }
}
