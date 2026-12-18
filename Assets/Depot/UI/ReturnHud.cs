using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        void ReturnObjective(bool full, bool loaded)
        {
            Text(46, 37, 380, "СЕМАФОРЫ    /    ДЕПО", 21, Paper, 2, 0, true);
            for (int i = 0; i < 2; i++)
            {
                bool open = (world.signals & 1 << i) != 0;
                float x = 46 + i * 95;
                Box(x, 78, 82, 50, open ? Mint : Panel);
                Box(x, 124, 82, 4, open ? Mint : Gold);
                Text(x, 82, 82, i == 0 ? "03" : "12", 28, open ? Ink : Gold, 2, 1);
            }
            if (world.signals == 3) BagIcon(248, 87, 1.5f, full ? Mint : Gold);
            var bag = world.bags[0];
            string task = world.signals != 3 ? "Включите оба семафора    /    TAB" :
                full ? "Отправьте поезд у стойки 00" :
                loaded ? "Сдайте чемодан на стойку 00" :
                bag.owner < 0 ? $"Заберите чемодан в {Room(bag.pos):00}" :
                $"Чемодан у носильщика 0{bag.owner + 1}";
            Text(46, 145, 501, task, 23, Paper, 1, 0, true);
            if (world.returning && world.lastCall <= 0)
                Text(46, 181, 500, world.homebound ? "Стрелка переведена    /    Дом 23" :
                    $"В 00 по кольцу или через {world.junction:00} домой", 22, world.homebound ? Mint : Gold, 1, 0, true);
        }

        void ReturnMark(int room, Vector2 a)
        {
            int bit = room == 3 ? 1 : room == 12 ? 2 : 0;
            if (bit != 0)
            {
                bool open = (world.signals & bit) != 0;
                Text(a.x - 42, a.y + 14, 84, open ? "ОТКРЫТ" : "СИГНАЛ", 17, open ? Mint : Gold, 2, 1);
            }
            if (room == world.junction)
                Text(a.x - 42, a.y + 14, 84, world.homebound ? "ДОМ" : "СТРЕЛКА", 16, world.homebound ? Mint : Gold, 2, 1);
        }

        void ReturnNote(float x, float y)
        {
            Text(x, y, 305, "F    /    Погасить фонарь", 21, Frost);
            Box(x, y + 62, 282, 2, Frost);
            Text(x, y + 78, 310, world.homebound ? "ПУТЬ ДОМОЙ" : "КОЛЬЦО", 23, world.homebound ? Mint : Gold, 3);
            Text(x, y + 127, 315, world.homebound ? "Все на перрон 00" : world.returning ?
                $"Звон выдаёт вас. Стрелка\n{world.junction:00} остановит музыку." :
                "После двух сигналов заберите\nчемодан в 15. Начнётся отсчёт.", 21, Paper);
        }
    }
}
