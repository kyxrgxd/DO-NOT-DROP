using UnityEngine;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        internal int selectedCase = -1;
        static readonly string[] FiledNames = { "Слухач", "Безбилетник", "Часовщик", "Телефонистка", "Санитар", "Фонарщик", "Водолаз", "Киномеханик" };

        string Statement(int id) => id switch
        {
            PassengerRules.Listener => book.listener,
            PassengerRules.Stowaway => book.stowaway,
            PassengerRules.Watchmaker => book.watchmaker,
            PassengerRules.Operator => book.phoneLady,
            PassengerRules.Lamplighter => book.lamplighter,
            PassengerRules.Diver => book.diver,
            PassengerRules.Projectionist => book.projectionist,
            _ => book.orderly
        };

        static readonly string[] Margins =
        {
            "Слышит шаги, голоса и звон замков.\nЯ бросил чемодан, а сам тихо ушёл\nв другую сторону.",
            "Замер, едва я навёл фонарь.\nБатареи хватило до самой стойки.\nХорошо, что напарник светил сзади.",
            "Между рывками он встаёт.\nНа этом щелчке мы проскочили мимо.\nФонарь тоже сбивает ему ход.",
            "После ответа отойди от аппарата.\nОна идёт на звонок. Если заговоришь,\nможет свернуть за тобой.",
            "Пока я качал ящик, Санитар потерял\nнаш след. Из-за угла слышал, как он\nвернулся за первым ударом сердца.",
            "Я погасил фонарь. Он прошёл сквозь\nменя и кинулся за светом в конце\nвагона. Там стоял мой напарник.",
            "На большой воде лучше не шевелиться.\nОн прополз мимо моих ног и схватил\nтого, кто побежал по сходням.",
            "Гляди ему прямо в лицо. Хоть в темноте.\nМы так и вышли. Я задом наперёд,\nсменщик шепчет, куда свернуть."
        };
        readonly PassengerPortrait portrait = new PassengerPortrait();

        internal void UpdatePortrait()
        {
            if (selectedCase >= 0 && notes.Listed(selectedCase)) portrait.Show(selectedCase);
        }

        void Folder(float x, ref float y, int id, string label)
        {
            var hit = R(x - 9, y, 315, 40);
            bool hot = hit.Contains(Event.current.mousePosition);
            if (selectedCase == id)
            {
                Box(x - 11, y + 3, 312, 35, C("C66F1B5B"), fade);
                Box(x - 14, y + 3, 4, 35, Amber);
            }
            Text(x + 4, y, 293, label.ToUpperInvariant(), 24, hot || selectedCase == id ? Gold : Paper, 3);
            if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
            {
                selectedCase = id;
                game.sound.Click();
            }
            y += 41;
        }

        void Records(float x, float y)
        {
            Text(x, y, 840, "ЛУЧШЕЕ ВРЕМЯ В ПУТИ", 28, Gold, 3);
            Text(x + 330, y + 60, 170, "ОБЫЧНЫЙ", 23, Frost, 3);
            Text(x + 563, y + 60, 170, "ЭКСПРЕСС", 23, Frost, 3);
            for (int i = 0; i < catalog.tickets.Length; i++)
            {
                var job = (Contract)i;
                float top = y + 111 + i * 55;
                Box(x, top - 7, 725, 1, C("485358"));
                Text(x, top, 300, $"{i + 1:00}     " + catalog[job].location, 24, Paper, 3);
                for (int q = 0; q <= 1; q++)
                {
                    bool fast = q == 1;
                    int t = game.service.Best(job, fast);
                    bool done = fast ? game.service.ExpressDone(job) : game.service.Done(job);
                    Text(x + 330 + q * 233, top + 5, 177, t > 0 ? SplitTime(t) : done ? "Сдано" : "—",
                        22, done ? fast ? Gold : Mint : Frost, 2);
                }
            }
            Text(x, y + 519, 820, "В зачёт идут только рейсы, на которые вы успели.", 22, Frost);
        }

        void Archive()
        {
            float x = w * .066f, y = (h - 751) / 2;
            Text(x, y, 980, "АРХИВ БЮРО", 62, Amber, 3);
            float row = y + 120;
            Folder(x, ref row, -1, "Дело № 00");
            if (game.service.HasLetter) Folder(x, ref row, -2, "Письмо Лиды");
            if (game.service.EndingCount > 0) Folder(x, ref row, -3, "Конечная");
            Folder(x, ref row, -4, "Мои смены");
            row += 12;
            Text(x + 3, row, 317, $"ПАССАЖИРЫ     {notes.Count} / {PassengerRules.Count}", 19, Frost, 3);
            row += 38;
            for (int i = 0; i < PassengerRules.Count; i++)
                if (notes.Listed(i)) Folder(x, ref row, i, FiledNames[i]);
            if (Button(x, y + 700, 285, "Назад")) game.Back();
            x += 350;
            if (selectedCase == -4)
            {
                Records(x, y + 131);
                return;
            }
            if (selectedCase == -3 && game.service.EndingCount > 0)
            {
                Text(x, y + 135, 780, $"РЕЙС 00     /     КОНЕЧНЫЕ СТАНЦИИ     {game.service.EndingCount} ИЗ 2", 26, Amber, 3);
                for (int i = 0; i < 2; i++)
                {
                    bool seen = game.service.SeenEnding(i == 1);
                    float top = y + 237 + 188 * i;
                    Text(x, top, 755, !seen ? "ПУТЬ ЗАКРЫТ" : i == 1 ? "ДОМ 23" : "КОЛЬЦО", 26, seen ? Mint : Frost, 3);
                    Text(x, top + 54, 811, !seen ? "В депо можно выбрать другой путь." :
                        i == 1 ? book.home : book.loop, 25, Paper);
                }
                return;
            }
            if (selectedCase == -2 && game.service.HasLetter)
            {
                Text(x, y + 138, 795, "ИЗ КАРМАНА ФОРМЕННОГО ПАЛЬТО    /    ВАГОН 00", 24, Amber, 3);
                Text(x, y + 212, 823, book.letter, 26, Paper);
                Text(x, y + 362, 823, book.reply, 26, Paper);
                Text(x, y + 515, 811, book.signature, 26, Gold);
                for (int i = 0; i < 3; i++) Stamp(x + i * 165, y + 627, i, Mint);
                return;
            }
            if (selectedCase < 0 || !notes.Listed(selectedCase))
            {
                Text(x, y + 136, 800, "ИЗ СВОДКИ ДИСПЕТЧЕРА    /    23 ГОДА НАЗАД", 24, Amber, 3);
                Text(x, y + 192, 825, book.incident, 27, Paper);
                Text(x, y + 343, 825, book.call, 27, Paper);
                Text(x, y + 524, 800, "РАСПОРЯЖЕНИЕ НА СЕГОДНЯ", 24, Amber, 3);
                Text(x, y + 582, 825, book.order, 27, Paper);
                return;
            }
            Text(x, y + 140, 680, "ПОКАЗАНИЯ НОСИЛЬЩИКА", 24, Amber, 3);
            Text(x, y + 204, 603, Statement(selectedCase), 24, Paper);
            Text(x, y + 421, 654, "НА ПОЛЯХ ВЕДОМОСТИ", 24, Amber, 3);
            Text(x, y + 486, 645, Margins[selectedCase], 24, Paper);
            if (portrait.Id == selectedCase && portrait.Image)
            {
                float width = Mathf.Min(455, w - x - 582);
                float left = w - width - w * .043f;
                Box(left - 5, y + 154, width + 10, width * 1.25f + 10, Paper);
                Box(left, y + 159, width, width * 1.25f, Color.white, portrait.Image);
            }
        }
    }
}
