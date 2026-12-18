using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        int HornRange(int origin)
        {
            int area = 0;
            for (int i = 0; i < world.doors.Length; ++i)
                if (notes.Hops(origin, i) <= 2) area |= 1 << i;
            return area;
        }

        static Color DuckColor(int i) => i == 0 ? Gold : Mint;

        void Duck(float x, float y, int id)
        {
            var c = DuckColor(id);
            Box(x + 4, y, 10, 11, c);
            Box(x, y + 6, 6, 4, Red);
            Box(x + 6, y + 3, 3, 3, Ink);
            Box(x + 3, y + 10, 23, 8, c);
            Box(x + 22, y + 7, 4, 4, c);
            Box(x + 6, y + 17, 16, 3, c);
        }

        string Landing(int i)
        {
            var boat = world.bags[i];
            if (boat.owner == -2) return "НА БОРТУ";
            return (world.sailing & 1 << i) != 0 ? $"В {world.destinations[i]:00}" : $"У {Room(boat.pos):00}";
        }

        void Tide(float x, float y, bool showClock)
        {
            if (!showClock && world.tide > 3.05f) return;
            bool high = world.tide < 0;
            Color c = high ? Red : world.tide <= 3.05f ? Gold : Frost;
            int seconds = Mathf.CeilToInt(Mathf.Abs(world.tide));
            string line = high ? $"ЗАМРИТЕ    /    ПРИЛИВ    {seconds:00}" : $"ДО ПРИЛИВА    {seconds:00} С";
            Box(x, y, 281, 44, Panel);
            Box(x, y, 4, 44, c);
            Text(x + 15, y + 3, 260, line, 22, c, 3);
        }

        void FerryObjective(bool full, int room)
        {
            Text(46, 37, 428, "ПЕРЕПРАВА    /    В 00", 21, Paper, 2, 0, true);
            for (int i = 0; i < 2; i++)
            {
                float x = 46 + i * 172;
                Box(x, 78, 162, 46, Panel);
                Duck(x + 12, 90, i);
                Text(x + 52, 82, 108, Landing(i), 22, DuckColor(i), 3);
            }
            bool heard = false;
            for (int i = 0; i < 2; i++)
                if (world.bags[i].owner != -2 && notes.Hops(room, Room(world.bags[i].pos)) <= 2) heard = true;
            string action = full ? "Отправьте поезд у стойки 00" :
                !world.sluiceOpen && (world.delivered > 0 || !heard || room == world.sluice) ?
                    $"Откройте шлюз на пирсе {world.sluice:00}" :
                heard ? "Q   Позвать к себе" : "Подойдите на два перехода    /    TAB";
            Text(46, 136, 440, action, 23, Paper, 1, 0, true);
            Tide(46, 178, false);
        }

        void CinemaObjective(bool full, Worker me)
        {
            Text(46, 37, 402, world.projecting ? "ЭКРАНЫ" : "КИНОПЛЁНКА", 21, Paper, 2, 0, true);
            if (!world.projecting)
            {
                var reel = world.bags[0];
                string to = reel.owner == -1 ? $"Заберите плёнку в {Room(reel.pos):00}" :
                    reel.owner == slot ? "К проектору в зале 15" : $"Плёнка у 0{reel.owner + 1}    /    Проектор в 15";
                Text(46, 79, 461, to, 24, Gold, 1, 0, true);
                if (reel.owner != slot)
                {
                    Text(46, 115, 448, reel.owner < 0 ? "До проектора берегите от света" : "Не светите на носильщика", 21, Frost, 1, 0, true);
                    if (world.exposure > .05f)
                    {
                        Box(46, 157, 261, 5, Panel);
                        Box(46, 157, 261 * world.exposure, 5, Red);
                    }
                }
                return;
            }
            for (int i = 0; i < 2; ++i)
            {
                float x = 46 + i * 102;
                float progress = world.development[i];
                bool done = progress >= 1;
                Box(x, 78, 89, 49, done ? Mint : Panel);
                Box(x, 122, 89 * progress, 5, done ? Mint : Gold);
                Text(x, 82, 89, world.screens[i].ToString("00"), 28, done ? Ink : Gold, 2, 1);
            }
            Text(46, 144, 508, full ? "Отправьте поезд у стойки 00" :
                me.lamp ? "Стойте со светом в центре зала" : "F   Зажгите фонарь в центре зала", 23, Paper, 1, 0, true);
        }

        void FilmStrip(float x, float y, Worker me)
        {
            Box(x - 212, y, 424, 83, Panel);
            Color c = world.exposure > .62f ? Red : Gold;
            Text(x - 196, y + 7, 393, me.lamp ? "F   Гасите свет!" : world.exposure > 0 ?
                "Берегите плёнку от света" : "Плёнка в темноте", 23, me.lamp ? c : Paper, 2, 1);
            Box(x - 194, y + 47, 388, 17, C("26383A"));
            Box(x - 194, y + 47, 388 * world.exposure, 17, c);
            for (int i = 1; i < 12; i++) Box(x - 195 + 32.4f * i, y + 47, 3, 17, Ink);
        }

        void PierMark(int room, Vector2 a, bool audible)
        {
            if (audible) Box(a.x - 47, a.y - 43, 94, 4, Gold);
            if (world.sluice == room)
                Text(a.x - 44, a.y + 13, 88, world.sluiceOpen ? "ОТКРЫТ" : "ШЛЮЗ", 17, world.sluiceOpen ? Mint : Gold, 2, 1);
            for (int i = 0; i < 2; ++i)
                if (Room(world.bags[i].pos) == room)
                    Duck(a.x + 16, a.y - 34 + i * 25, i);
        }

        void CinemaMark(int room, Vector2 a)
        {
            if (room == 15) Text(a.x - 44, a.y + 14, 88, "КИНО", 17, world.projecting ? Mint : Gold, 2, 1);
            if (!world.projecting)
            {
                var film = world.bags[0];
                if (Room(film.owner >= 0 ? world.crew[film.owner].pos : film.pos) == room)
                    Text(a.x + 5, a.y - 41, 38, "П", 23, Gold, 2, 1);
                return;
            }
            for (int i = 0; i < 2; i++)
                if (world.screens[i] == room)
                    Text(a.x - 44, a.y + 14, 88, world.development[i] >= 1 ? "ГОТОВ" : "ЭКРАН", 17,
                        world.development[i] >= 1 ? Mint : Gold, 2, 1);
        }

        void BranchNotes(float x, float y, int audible)
        {
            int hall = Room(world.crew[slot].pos);
            Text(x, y, 304, "00    /    Стойка выдачи", 21, Mint, 2);
            Box(x, y + 56, 20, 20, Uniform[slot]);
            Text(x + 40, y + 49, 256, $"Вы здесь    /    {hall:00}", 23, Paper);
            Box(x, y + 107, 282, 2, Frost);
            if (world.contract == Contract.Harbour)
            {
                for (int i = 0; i < 2; ++i)
                {
                    float top = y + 135 + i * 48;
                    Duck(x, top + 8, i);
                    var boat = world.bags[i];
                    bool heard = boat.owner == -1 && (audible & 1 << Room(boat.pos)) != 0;
                    Text(x + 42, top, 246, Landing(i) + (heard ? "    /    СЛЫШИТ" : ""), 22, DuckColor(i), 3);
                }
                Box(x, y + 237, 27, 4, Gold);
                Text(x + 42, y + 222, 251, "Дальность гудка Q", 22, Paper);
                Text(x, y + 286, 303, world.sluiceOpen ? "Шлюз открыт" : $"E    /    Шлюз на пирсе {world.sluice:00}", 22, Mint);
                Text(x, y + 334, 309, world.sluiceOpen ? "Утята плывут на гудок.\nЗовите их с перрона 00." :
                    "Для мятного утёнка\nповерните штурвал.\nВода поднимется.", 21, Paper);
                Tide(x, y + 462, true);
                return;
            }
            Text(x, y + 130, 315, "15    /    Проектор", 23, Gold);
            if (!world.projecting)
            {
                Text(x, y + 201, 309, "П    /    Плёнка\nСвет портит плёнку\nв руках носильщика.", 23, Paper);
                Text(x, y + 355, 310, "Взгляд удержит\nКиномеханика на месте\nдаже в темноте.", 22, Frost);
                return;
            }
            for (int i = 0; i < 2; ++i)
            {
                bool done = world.development[i] >= 1;
                Text(x, y + 201 + i * 54, 315, $"{world.screens[i]:00}    /    " +
                    (done ? "Кадр готов" : "Экран"), 23, done ? Mint : Gold);
            }
            Text(x, y + 346, 310, world.ReadyToLeave ? "Все на перрон 00" :
                "В центре каждого зала\nвключите фонарь на\nполторы секунды.", 23, Paper);
        }
    }
}
