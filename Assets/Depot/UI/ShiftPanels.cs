using UnityEngine;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        void PanelMenu()
        {
            if (page == Page.Settings) { Settings(w * .083f, (h - 734) * .5f); return; }
            float x = w * .085f, y = (h - 715) / 2;
            string heading = page switch
            {
                Page.Brief => "Инструктаж",
                Page.Join => "Вход в смену",
                Page.Result when world.contract == Contract.Return && world.Boarded(slot) => world.homebound ? "Конечная / Дом 23" : "Конечная / Кольцо",
                Page.Result => world.Boarded(slot) ? "Смена закрыта" : world.phase == Phase.Won ? "Вы опоздали" : "Рейс потерян",
                _ => link == null ? "Пауза" : "Смена идёт"
            };
            Text(x, y, 900, heading.ToUpperInvariant(), 63, Amber, 3);
            switch (page)
            {
                case Page.Brief:
                    Text(x, y + 136, 760, "Сдайте вещи у стойки 00. Ещё раз E отправит поезд.\nЕсли вернулись не все, E запустит или отменит отсчёт.\nПечать получат только успевшие на перрон.", 25, Paper);
                    Instruction(x, y + 253, "WASD    /    SHIFT", "Идите или бегите. Берегите силы.");
                    Instruction(x, y + 310, "E", "Поднять, передать, сдать или помочь.");
                    Instruction(x, y + 367, "G    /    Q", "Бросить багаж или подать гудок.");
                    Instruction(x, y + 424, "F    /    TAB", "Фонарь или схема залов. Удерживайте Tab.");
                    Instruction(x, y + 481, "V    /    R", "Говорить рядом и у трубки или качать ящик.");
                    Instruction(x, y + 538, "1 – 4    /    ESC", "Кнопки телефона или меню.");
                    Instruction(x, y + 595, "ПРОБЕЛ", "Держите и смотрите на летящий багаж.");
                    break;
                case Page.Join:
                    Text(x, y + 157, 640, "Введите IPv4 хоста из окна сбора бригады.\nОба компьютера должны быть в одной локальной сети.", 24, Paper);
                    Text(x, y + 284, 600, "АДРЕС ХОСТА", 19, Mint, 2);
                    Box(x, y + 323, 622, 66, Paper);
                    entry ??= new GUIStyle(GUI.skin.textField);
                    entry.font = titleFont;
                    entry.fontSize = Mathf.RoundToInt(ui * 29);
                    entry.alignment = TextAnchor.MiddleLeft;
                    entry.normal.background = entry.hover.background = entry.focused.background = null;
                    entry.normal.textColor = entry.hover.textColor = entry.focused.textColor = Ink;
                    GUI.skin.settings.cursorColor = Red;
                    game.address = GUI.TextField(R(x + 15, y + 325, 592, 60), game.address, 15, entry);
                    Text(x, y + 410, 628, "TCP   /   " + LanRoom.Port, 19, Frost, 2);
                    if (Button(x, y + 516, 622, "Войти в смену", true)) { game.JoinRoom(); return; }
                    break;
                case Page.Result:
                    bool won = world.Boarded(slot);
                    Receipt(w - 568, y + 71, won);
                    Text(x, y + 154, 625, world.result, 28, won ? Mint : Red, 2);
                    string units = world.contract switch
                    {
                        Contract.Baggage => "МЕСТА",
                        Contract.Harbour => "УТЯТА",
                        Contract.Cinema => "КАДРЫ",
                        _ => "ВЫДАНО"
                    };
                    Text(x, y + 228, 672, $"{units}     {world.Load} / {world.target}          ОСТАЛОСЬ     " + Clock(), 24, Paper, 2);
                    string tally = catalog[world.contract].location + (world.contract == Contract.Harbour ?
                        (world.sluiceOpen ? "    /    Шлюз открыт" : "    /    Шлюз закрыт") : $"    /    Поймано на лету   {world.caught}");
                    if (world.contract == Contract.Cinema) tally += $"    /    Засветок   {world.bursts}";
                    if (world.contract == Contract.Baggage)
                        tally += world.cracked > 0 ? "    /    Колба разбита" :
                            world.bags[ShiftState.GlassBag].owner == -2 ? "    /    Стекло цело" : "";
                    if (world.contract == Contract.Living) tally += $"    /    Срывов   {world.bursts}";
                    Text(x, y + 99, 730, tally, 20, Frost);
                    string ending = world.contract switch
                    {
                        Contract.Call => book.onAnswer,
                        Contract.Living => book.onArrival,
                        Contract.Return => world.homebound ? book.home : book.loop,
                        Contract.Harbour => book.onPier,
                        Contract.Cinema => book.onFilm,
                        _ => book.onReturn
                    };
                    if (won && world.leftBehind != 0)
                    {
                        string missing = "";
                        for (int i = 0; i < 4; i++)
                            if ((world.leftBehind & (1 << i)) != 0) missing += $"   0{i + 1}";
                        ending = "За стеклом остались носильщики" + missing + ".\nДиспетчер внёс их в опись багажа.";
                    }
                    Text(x, y + 299, 681, won ? ending : world.phase == Phase.Won ?
                        "Бригада уехала без вас. Печать осталась в вагоне.\nВ следующий раз попросите задержать поезд." :
                        "Ведомость закрыта. В графе «невостребованный багаж»\nдиспетчер обвёл фамилии всей вашей смены.", 24, Paper);
                    string record = game.service.OpenedLetter ? "Депо открыто. Письмо в архиве" :
                        game.service.NewExpress ? "Экспресс пройден" :
                        game.service.NewEnding ? "Новый финал в архиве" :
                        notes.Published != 0 ? "Новое дело в архиве" : game.service.NewStamp ? "Новая печать бюро" : OrderName(world.contract);
                    string progress = world.contract switch
                    {
                        Contract.Return => $"Пути   {game.service.EndingCount} / 2",
                        Contract.Harbour or Contract.Cinema => $"За рекой   {game.service.BranchCount} / 2",
                        _ => $"Печати   {game.service.Count} / 3"
                    };
                    Text(x, y + 411, 683, progress + "       •       " + record, 24, Gold);
                    string time = SplitTime(Mathf.CeilToInt(world.elapsed * 100));
                    int best = game.service.Best(world.contract, world.express);
                    Text(x, y + 450, 672, "В пути    " + time + (game.service.NewRecord ? "       •       Личный рекорд" :
                        best > 0 ? "       •       Лучшее    " + SplitTime(best) : ""), 21, game.service.NewRecord ? Mint : Frost);
                    if (game.Client) Text(x, y + 532, 705, "Выбор ведущего    /    " + OrderName(game.Offered), 25, Mint);
                    else
                    {
                        if (Button(x, y + 509, 622, won && game.service.Next(world.contract) != world.contract ? "Дальше    /    " + OrderName(game.service.Next(world.contract)) : "Выбрать смену", won))
                        {
                            game.choosingNext = true;
                            game.SelectOrder(won ? game.service.Next(world.contract) : world.contract, !won && world.express);
                            return;
                        }
                        if (Button(x, y + 570, 622, "Повторить смену", !won)) { game.StartShift(); return; }
                    }
                    break;
                case Page.Pause:
                    Text(x, y + 152, 651, link == null ? "Время остановлено." : "В сетевой игре таймер и монстры не останавливаются.", 23, Gold);
                    Instruction(x, y + 224, "E    /    G", "Взаимодействие или бросок.");
                    Instruction(x, y + 279, "Q    /    F", "Гудок или фонарь.");
                    Instruction(x, y + 385, "V    /    ПРОБЕЛ", "Говорить или ловить багаж.");
                    Instruction(x, y + 334, "TAB    /    SHIFT", "Схема маршрута или бег.");
                    Text(w - 641, y + 206, 592, OrderName(world.contract).ToUpperInvariant(), 32, Gold, 3);
                    Text(w - 641, y + 282, 591, catalog[world.contract].instructions, 23, Paper);
                    Text(w - 641, y + 372, 591, catalog[world.contract].controls, 21, Frost);
                    if (Button(x, y + 441, 622, "Вернуться на станцию", true)) { game.Pause(false); return; }
                    if (Button(x, y + 516, 622, "Настройки")) { game.back = page; page = Page.Settings; return; }
                    break;
            }
            bool leave = page == Page.Pause || page == Page.Result;
            if (Button(x, y + 652, 674, leave ? link?.Host == true ? "Закрыть смену для всех" : "В главное меню" : "Назад"))
            {
                if (leave) game.ToTitle();
                else game.Back();
            }
        }

        void Receipt(float x, float y, bool won)
        {
            int id = (int)world.contract;
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(5, R(x, y, 412, 504).center);
            var sheet = TicketStock();
            Box(x + 5, y + 12, 412, 504, Shadow, sheet);
            Box(x, y, 412, 504, Color.white, sheet);
            Box(x + 23, y + 25, 366, 45, Print);
            Text(x + 30, y + 33, 352, world.express ? "Э К С П Р Е С С     /     0 0" : "Б Ю Р О    Н А Х О Д О К     /     0 0", 20, Paper, 1, 1);
            if (photographs[id]) Box(x + 23, y + 70, 366, 206, Color.white, photographs[id]);
            Text(x + 27, y + 290, 355, catalog[world.contract].location, 38, Print, 3);
            Text(x + 28, y + 350, 348, $"НОСИЛЬЩИК    0{slot + 1}        /        БИЛЕТ    0{id + 1}", 20, Print);
            for (int i = 0; i < 27; i++) Box(x + 23 + i * 13.8f, y + 407, 8, 2, Print);
            for (int n = 0; n < 28; n++)
                Box(x + 30 + n * 6, y + 435, 1 + (n * 17 + n / 6 + id) % 5, 42, Ink);
            if (won) Stamp(x + 233, y + 431, id, Oxide);
            else Text(x + 207, y + 434, 172, "ПОГАШЕН", 28, Oxide, 3, 1);
            GUI.matrix = old;
        }

        void Instruction(float x, float y, string key, string text)
        {
            Text(x, y + 2, 170, key, 19, Gold, 2);
            Text(x + 190, y, 560, text, 23, Paper);
        }
    }
}
