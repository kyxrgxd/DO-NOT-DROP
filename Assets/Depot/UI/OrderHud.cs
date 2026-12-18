using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        void Objective(bool full, bool loaded)
        {
            string task = full ? "Отправьте поезд у стойки 00" : loaded ? "Верните багаж на стойку 00" :
                world.delivered == 0 ? "Найдите багаж с яркой биркой" : "Ищите оставшийся багаж";
            Color color = Paper;
            if (full && link != null)
            {
                int away = 0;
                foreach (var mate in world.crew)
                    if (mate.active && !OnPlatform(mate)) ++away;
                if (away > 0)
                {
                    task = world.lastCall > 0 ? $"Вне поезда   {away}" :
                        $"Ждём у 00   {away}   /   Гудок запустит отсчёт";
                    color = Gold;
                }
            }
            if (world.contract == Contract.Call && !world.connected)
            {
                color = Gold;
                var me = world.crew[slot];
                task = !world.answered ? "Снимите трубку в комнате 04" :
                    $"Телефон {world.receiverRoom:00}    /    " + (me.knowsCode ? "Код на TAB" : "Код у телефона 04");
                if (LinePhones.AtPhone(world, me))
                    foreach (var mate in world.crew)
                        if (LinePhones.Linked(world, me, mate))
                        {
                            task = options.talkMode == 0 ? "Линия открыта   /   Микрофон выключен" :
                                "V   Говорить по телефону";
                            if (me.knowsCode && LinePhones.Near(me.pos, LinePhones.CallerRoom))
                                task = options.talkMode == 0 ? "E   Отправить шумную телеграмму" :
                                    "V   Сказать код     /     E   Телеграмма с гудком";
                            color = Mint;
                            break;
                        }
            }
            if (world.contract == Contract.Living && !full)
            {
                int carrier = world.bags[LivingBag].owner;
                if (carrier == -1)
                {
                    task = world.delivered == world.target - 1 ? loaded ? "G   Освободите руки для ящика" :
                        "Найдите чёрный ящик" : "Сдайте чёрный ящик и багаж";
                    color = Gold;
                }
                else if (carrier >= 0 && carrier != slot && world.delivered == world.target - 1)
                    task = $"Помогите игроку 0{carrier + 1} донести ящик";
            }
            Text(46, 177, 506, task, 23, color, 1, 0, true);
        }

        void NumberPad(float cx, float cy)
        {
            string prefix = world.digits > 0 ? world.entered.ToString() : "";
            Box(cx - 145, cy - 202, 290, 109, Panel);
            Color line = world.alarm > 0 ? Red : Gold;
            Box(cx - 145, cy - 202, 290, 4, line);
            Text(cx - 145, cy - 188, 290, "НАБОР     /     КЛАВИШИ  1 – 4", 18, Paper, 1, 1);
            for (int i = 0; i < 3; i++)
            {
                bool on = i < prefix.Length;
                float x = cx - 80 + i * 55;
                Box(x, cy - 152, 49, 45, on ? Mint : C("30454B"));
                if (on) Text(x, cy - 147, 49, prefix[i].ToString(), 27, Ink, 2, 1);
                else Box(x + 13, cy - 132, 23, 3, line);
            }
        }

        void Heartbeat(float cx, float y)
        {
            Box(cx - 232, y, 464, 101, Panel);
            bool soothing = world.calming > 0;
            Color pulse = world.temper > .7f ? Red : Gold;
            Text(cx - 212, y + 9, 310, soothing ? "Тише, тише…" : "Чёрный ящик", 24, Paper, 2);
            Text(cx + 68, y + 11, 144, Mathf.FloorToInt(world.temper * 100) + "%", 21, pulse, 2, 2);
            Box(cx - 212, y + 48, 424, 8, C("4A4E48"));
            Box(cx - 212, y + 48, 424 * world.temper, 8, pulse);
            if (soothing) Box(cx - 212, y + 58, 424 * world.calming, 4, Mint);
            Text(cx - 224, y + 66, 448, "Держите R, чтобы укачать     /     E   Передать", 20, soothing ? Mint : Paper, 1, 1);
        }

        void OrderNote(float x, float y)
        {
            Box(x, y, 282, 2, Frost);
            Text(x, y + 14, 302, OrderName(world.contract).ToUpperInvariant(), 22, Gold, 3);
            if (world.contract == Contract.Baggage)
            {
                string hint = world.cracked > 0 ? "Колба разбита    +1 место" : "Целая колба    +2 места";
                Text(x, y + 55, 315, hint, 22, world.cracked > 0 ? Red : Mint);
                if (link != null) Text(x, y + 87, 320, "Держите пробел, чтобы ловить", 20, Paper);
                return;
            }
            if (world.contract == Contract.Call)
            {
                string note = world.crew[slot].knowsCode ? $"Код    {world.code}    /    Кнопки 1 – 4" :
                    world.caller >= 0 ? $"Код у 0{world.caller + 1} и в комнате 04" : "Запишите код у аппарата 04";
                string message = world.connected ? "Линия восстановлена" : !world.answered ?
                    "Звонок в комнате 04\nСнимите трубку" : $"Телефон в комнате {world.receiverRoom:00}\n{note}";
                Text(x, y + 60, 315, message, 22, world.connected ? Mint : Paper);
                return;
            }
            int owner = world.bags[LivingBag].owner;
            string state = owner == -2 ? "Ящик сдан" : owner == -1 ? "Красная метка на схеме\nпосле осмотра палаты" :
                $"Ящик у игрока 0{owner + 1}\nR   Укачать      E   Передать";
            Text(x, y + 60, 306, state, 22, owner == -2 ? Mint : Paper);
        }
    }
}
