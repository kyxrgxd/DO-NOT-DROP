using UnityEngine;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        internal void ResetHud()
        {
            storyIndex = 0;
            storyUntil = 0;
        }

        void Hud()
        {
            var p = world.crew[slot];
            float cx = w * .5f, cy = h * .5f;
            int room = ShiftState.Room(p.pos);
            bool full = world.ReadyToLeave;
            bool live = world.contract == Contract.Living && p.carrying == ShiftState.LivingBag;
            bool loaded = p.carrying >= 0;
            float danger = Mathf.Clamp01((p.hurt - 1.42f) * .43f);
            if (danger > 0) Box(0, 0, w, h, new Color(.85f, .065f, 0, danger));
            if (p.down > 0) Box(0, 0, w, h, Shadow);

            Box(0, 0, 500, 164, C("0510129E"), fade);
            if (world.contract == Contract.Return) ReturnObjective(full, loaded);
            else if (world.contract == Contract.Harbour) FerryObjective(full, room);
            else if (world.contract == Contract.Cinema) CinemaObjective(full, p);
            else LoadCounter(full, loaded);
            DrawSurvivalHud(p, cx, cy, room, full, live, loaded);
        }

        void LoadCounter(bool full, bool loaded)
        {
            BagIcon(46, 45, 1.52f, Gold);
            Text(99, 43, 360, world.contract == Contract.Baggage ? "МЕСТА В ВАГОНЕ" : "БАГАЖ В ВАГОНЕ", 21, Paper, 2, 0, true);
            Text(43, 79, 103, world.Load.ToString("00"), 57, full ? Mint : Paper, 2, 0, true);
            Text(133, 103, 95, "/   0" + world.target, 31, Paper, 2, 0, true);
            for (int i = 0; i < world.target; i++)
                Box(47 + 69 * i, 155, 62, 6, world.Load > i ? Mint : C("DBDCC784"));
            Objective(full, loaded);
        }

        void DrawSurvivalHud(Worker p, float cx, float cy, int room, bool full, bool live, bool loaded)
        {
            if (p.down <= 0 && world.contract == Contract.Call && world.answered && !world.connected &&
                LinePhones.Near(p.pos, world.receiverRoom))
                NumberPad(cx, cy);

            Color timer = world.seconds < 60 ? Red : Paper;
            Text(w - 400, 34, 355, Clock(), 54, timer, 2, 2, true);
            Text(w - 400, 105, 355, world.express ? "ЭКСПРЕСС" : "ДО ОТПРАВЛЕНИЯ", 20, timer, 2, 2, true);
            Box(w - 205, 152, 160, 36, Panel);
            Text(w - 205, 157, 160, Area(room).ToUpperInvariant() + "  " + room.ToString("00"), 19, room == 0 ? Mint : Paper, 2, 1);
            if (link != null)
            {
                int row = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (i == slot || !world.crew[i].active) continue;
                    var mate = world.crew[i];
                    float top = 215 + row++ * 36;
                    Box(w - 260, top - 2, 215, 32, Shadow);
                    Text(w - 355, top, 280, "0" + (i + 1) + "   /   " + (mate.down > 0 ? "Нужна помощь" : mate.catching ? "Ловлю!" : notes.Visited(ShiftState.Room(mate.pos)) ? "№ " + ShiftState.Room(mate.pos).ToString("00") : "В пути") +
                        (mate.carrying < 0 ? "" : "   + груз"), 20, Paper, 1, 2, true);
                    if (mate.voice > 0) Text(w - 324, top, 55, "МИК", 18, Mint, 2);
                    Box(w - 63, top + 5, 17, 17, mate.down > 0 ? Red : Uniform[i]);
                }
            }

            // Goal updates come from the authoritative count, including a teammate's deliveries.
            if (world.delivered != storyIndex)
            {
                storyIndex = world.delivered;
                storyUntil = Time.unscaledTime + 6.5f;
            }
            if (world.contract == Contract.Baggage && world.target == 4 && storyUntil > Time.unscaledTime && p.down <= 0 && (!full || link == null))
            {
                Box(cx - 265, 40, 530, 88, Shadow);
                Box(cx - 265, 40, 4, 88, Gold);
                Text(cx - 258, 53, 516, Story[full ? 3 : Mathf.Min(storyIndex, 2)], 22, Paper, 1, 1);
            }

            if (world.lastCall > 0)
            {
                string instruction = ShiftState.OnPlatform(p) ? "E у стойки   /   Задержать поезд" : "Вернитесь на перрон 00";
                Box(cx - 233, 34, 466, 91, Panel);
                Text(cx - 222, 42, 444, $"ПОСЛЕДНИЙ ГУДОК     {Mathf.CeilToInt(world.lastCall):00}", 26, Gold, 2, 1);
                Text(cx - 222, 81, 444, instruction, 23, Paper, 1, 1);
            }

            Box(cx - 3, cy - 3, 6, 6, Shadow);
            Box(cx - 2, cy - 2, 4, 4, Paper);
            if (p.catching)
            {
                Box(cx - 22, cy - 8, 3, 16, Mint);
                Box(cx + 19, cy - 8, 3, 16, Mint);
                Text(cx - 100, cy + 14, 200, "ЛОВЛЮ", 18, Mint, 2, 1, true);
            }
            if (!string.IsNullOrEmpty(p.prompt))
            {
                float half = world.contract >= Contract.Return ? 211 : 151;
                Box(cx - half, cy + 56, 2 * half, 47, Panel);
                Box(cx - half + 6, cy + 62, 36, 35, Gold);
                Text(cx - half + 6, cy + 64, 36, p.prompt.Substring(0, 1), 23, Ink, 2, 1);
                Text(cx - half + 57, cy + 63, 2 * half - 61, p.prompt.Substring(1).Trim(), 23, Paper);
            }
            if (p.down > 0)
            {
                Text(cx - 440, cy - 74, 880, "НУЖНА ПОМОЩЬ", 39, Red, 2, 1, true);
                Text(cx - 430, cy + 22, 860, "Напарник может поднять вас. Возврат через " + Mathf.CeilToInt(p.down) + " с", 25, Paper, 1, 1, true);
            }
            else if (p.noticeTime > 0)
            {
                style.font = strongFont;
                style.fontSize = Mathf.Max(10, Mathf.RoundToInt(25 * ui));
                float width = Mathf.Min(800, style.CalcSize(new GUIContent(p.notice)).x / ui + 38);
                Box(cx - width * .5f, cy + 126, width, 45, Shadow);
                Text(cx - 400, cy + 132, 800, p.notice, 25, Gold, 1, 1, true);
            }
            else if (loaded && p.stamina < .27f)
                Text(cx - 400, cy + 131, 800, "Сбавьте ход, иначе уроните багаж", 25, Red, 1, 1, true);

            Box(0, h - 166, 398, 166, C("051113B9"), fade);
            Text(46, h - 145, 255, "НОСИЛЬЩИК   0" + (slot + 1), 19, Paper, 2, 0, true);
            int lives = world.express ? 2 : 3;
            float cell = 195f / lives;
            for (int i = 0; i < lives; i++) Box(46 + i * cell, h - 106, cell - 5, 14, i < p.hp ? Uniform[slot] : C("93ADA644"));
            Box(46, h - 85, 190, 5, C("86A0977F"));
            Box(46, h - 85, 190 * Mathf.Clamp01(p.stamina), 5, p.stamina < .3f ? Red : Paper);
            Text(46, h - 64, 100, "ШУМ", 18, Paper, 2, 0, true);
            for (int i = 0; i < 10; i++)
            {
                float size = 6 + 1.6f * i;
                Box(112 + i * 12, h - 43 - size, 8, size, Mathf.Max(p.noise, p.voice) > i * .1f ? i < 5 ? Mint : Gold : C("BCD9CD77"));
            }
            if (live) Heartbeat(cx, h - 192);
            else if (world.contract == Contract.Cinema && loaded) FilmStrip(cx, h - 174, p);
            else if (loaded)
            {
                Box(cx - 206, h - 151, 412, 60, Panel);
                BagIcon(cx - 185, h - 134, 1.2f, Gold);
                bool vial = world.contract == Contract.Baggage && p.carrying == ShiftState.GlassBag;
                bool broken = vial && world.bags[p.carrying].cracked;
                string name = world.contract == Contract.Return ? "Чемодан отца" : !vial ? CaseName[p.carrying] : broken ? "Осколки   +1 место" : "Колба   +2 места";
                if (world.contract == Contract.Return && !world.homebound && room != 0)
                {
                    bool imminent = world.nextChime <= 3f;
                    name = $"До звона    {Mathf.CeilToInt(world.nextChime):00} с";
                    if (link != null) name += "     E   Передать";
                    Box(cx - 206, h - 94, 412 * (1 - world.nextChime / Shift.TunePeriod), 4, imminent ? Red : Gold);
                }
                Text(cx - 139, h - 138, 331, name, 25, broken ? Red : vial ? Mint : Paper, 2);
            }
            if (options.talkMode != 0 && p.down <= 0)
                Text(w - 379, h - 61, 332, game.voice.Status, 21, game.voice.Transmitting ? Mint : Grey, 1, 2, true);
            string keys = "TAB   Схема        F   " + (p.lamp ? "Погасить" : "Фонарь") + "        Q   Гудок        " + (loaded ? "G   Бросить" : link != null ? "ПРОБЕЛ   Ловить" : "SHIFT   Бег");
            Text(cx - 450, h - 61, 900, keys, 21, Paper, 1, 1, true);
        }

        string Area(int room) => room == 0 ? "Перрон" :
            world.contract == Contract.Harbour ? "Пирс" : world.contract == Contract.Return ? "Путь" :
            world.contract == Contract.Call ? "Комната" : world.contract == Contract.Living ? "Палата" : "Зал";

        static readonly int[] Neighbour = { 4, 1, -4, -1 };

        void Map()
        {
            float x = w * .5f - 426, y = h * .5f - 315;
            Box(0, 0, w, h, C("041012BD"));
            Box(x - 44, y - 23, 940, 685, Panel);
            Text(x, y, 820, catalog[world.contract].location + "    /    СХЕМА ПУТЕЙ", 31, Paper, 3);
            Text(x + 465, y + 6, 387, world.lastCall > 0 ?
                $"НА ПЕРРОН 00   /   {Mathf.CeilToInt(world.lastCall)} с" : Clock(), 28, Gold, 2, 2);
            Box(x, y + 64, 852, 2, Gold);

            // Routes requiring a split carry a printed diagram, including unvisited paths.
            bool printed = world.contract >= Contract.Return;
            int audible = world.contract == Contract.Harbour ? HornRange(ShiftState.Room(world.crew[slot].pos)) : 0;
            int known = printed ? 0xffff : notes.Rooms | notes.Exits;
            int left = 3, right = 0, bottom = 3, top = 0;
            for (int i = 0; i < 16; i++)
            {
                if ((known & 1 << i) == 0) continue;
                left = Mathf.Min(left, i % 4);
                right = Mathf.Max(right, i % 4);
                bottom = Mathf.Min(bottom, i / 4);
                top = Mathf.Max(top, i / 4);
            }
            float step = Mathf.Min(169, 525f / (Mathf.Max(right - left, top - bottom) + 1));
            float ox = x + 266 - step * (left + right) * .5f;
            float oy = y + 352 + step * (bottom + top) * .5f;
            Vector2 Point(int index) => new Vector2(ox + (index % 4) * step, oy - (index / 4) * step);

            // Never inspect the far side of a frontier. The same unknown can border two known halls.
            for (int i = 0; i < 16; i++)
            {
                if (!printed && !notes.Visited(i)) continue;
                Vector2 a = Point(i);
                for (int d = 0; d < 4; d++)
                {
                    if ((world.doors[i] & 1 << d) == 0) continue;
                    int next = i + Neighbour[d];
                    Vector2 b = Point(next);
                    Color line = notes.Visited(i) && notes.Visited(next) ? Frost : printed ? C("516971") : C("AE8653");
                    Box(Mathf.Min(a.x, b.x) - 3, Mathf.Min(a.y, b.y) - 3, Mathf.Abs(a.x - b.x) + 6, Mathf.Abs(a.y - b.y) + 6, line);
                }
            }
            for (int i = 0; i < 16; i++)
            {
                if ((known & 1 << i) == 0) continue;
                Vector2 a = Point(i);
                if (!printed && !notes.Visited(i))
                {
                    Box(a.x - 26, a.y - 26, 52, 52, C("443729"));
                    Text(a.x - 26, a.y - 23, 52, "?", 34, Gold, 2, 1);
                    continue;
                }
                Box(a.x - 47, a.y - 43, 94, 86, i == 0 ? C("23685C") : notes.Visited(i) ? C("254048") : C("172930"));
                if (world.contract == Contract.Return) ReturnMark(i, a);
                if (world.contract == Contract.Harbour) PierMark(i, a, (audible & (1 << i)) != 0);
                if (world.contract == Contract.Cinema) CinemaMark(i, a);
                Text(a.x - 38, a.y - 39, 65, i.ToString("00"), 20, i == 0 ? Mint : Frost, 2);
                if (world.contract is Contract.Harbour or Contract.Cinema) continue;
                bool baggage = false, living = false, intact = false;
                for (int j = 0; j < world.bags.Length; j++)
                {
                    var bag = world.bags[j];
                    if (bag.owner != -1 || ShiftState.Room(bag.pos) != i) continue;
                    baggage = true;
                    intact |= world.contract == Contract.Baggage && j == ShiftState.GlassBag && !bag.cracked;
                    living |= world.contract == Contract.Living && j == ShiftState.LivingBag;
                }
                if (baggage) BagIcon(a.x + 14, a.y - 34, .96f, living ? Red : intact ? Mint : Gold);
                if (intact) Text(a.x - 39, a.y + 12, 72, "+2", 18, Mint, 2);
                if (world.contract == Contract.Call && !world.connected &&
                    (i == LinePhones.CallerRoom || world.answered && i == world.receiverRoom))
                    Text(a.x - 39, a.y + 12, 72, "ТЕЛ.", 17, Gold, 2);
            }
            for (int i = 0; i < 4; i++)
            {
                var mate = world.crew[i];
                int hall = ShiftState.Room(mate.pos);
                if (!mate.active || !printed && !notes.Visited(hall)) continue;
                var offset = mate.pos - ShiftState.Center(hall);
                float px = Point(hall).x + 7 * offset.x, py = Point(hall).y - 6 * offset.z;
                Box(px - 9, py - 9, 18, 18, Ink);
                Box(px - 7, py - 7, 14, 14, Uniform[i]);
                if (i != slot) continue;
                var dir = new Vector2(Mathf.Sin(game.yaw * Mathf.Deg2Rad), -Mathf.Cos(game.yaw * Mathf.Deg2Rad));
                for (int n = 9; n < 22; n += 3) Box(px - 2 + n * dir.x, py - 2 + n * dir.y, 5, 5, Paper);
            }
            if (world.contract is Contract.Harbour or Contract.Cinema)
            {
                BranchNotes(x + 568, y + 121, audible);
                return;
            }
            Text(x + 570, y + 186, 305, "00    /    Стойка выдачи", 21, Mint, 2);
            BagIcon(x + 570, y + 266, 1, Gold);
            Text(x + 616, y + 261, 250, "Багаж", 23, Paper);
            Box(x + 570, y + 342, 22, 22, Uniform[slot]);
            Text(x + 616, y + 335, 265, "Вы здесь     /     " + ShiftState.Room(world.crew[slot].pos).ToString("00"), 23, Paper);
            if (printed) ReturnNote(x + 570, y + 410);
            else
            {
                Text(x + 573, y + 403, 40, "?", 31, Gold, 2);
                OrderNote(x + 570, y + 485);
                Text(x + 616, y + 410, 255, "Не исследовано", 23, Paper);
            }
        }
    }
}
