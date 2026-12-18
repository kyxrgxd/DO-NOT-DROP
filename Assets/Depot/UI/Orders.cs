using UnityEngine;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        TicketCatalog catalog;
        Texture2D[] photographs;
        internal int RouteCount => catalog.tickets.Length;
        string OrderName(Contract job) => catalog[job].title;
        static string SplitTime(int t) => $"{t / 6000:00}:{t / 100 % 60:00}.{t % 100:00}";
        static readonly Color Oxide = C("A6351C"), Print = C("233236");
        Texture2D stock;

        void Orders()
        {
            bool online = link != null;
            bool pending = game.Client && link.MySlot < 0;
            float x = w * .075f, y = (h - 788) / 2;
            Text(x, y, 630, online ? "СБОР БРИГАДЫ" : "НОЧНЫЕ СМЕНЫ", 58, Amber, 3);
            Text(x + 2, y + 96, 600, game.Client ? "СМЕНУ ВЫБИРАЕТ ВЕДУЩИЙ" :
                $"ДО ДЕПО    {game.service.Count} / 3       •       ПУТИ    {game.service.EndingCount} / 2       •       ЗА РЕКОЙ    {game.service.BranchCount} / 2", 20, Frost, 3);
            float step = 354f / catalog.tickets.Length;
            for (int i = 0; i < catalog.tickets.Length; i++)
            {
                var job = (Contract)i;
                var item = catalog[job];
                bool selected = !pending && game.Offered == job;
                float top = y + 140 + i * step;
                bool available = game.Client || game.service.Available(job);
                Rect hit = R(x - 9, top, 572, step - 3);
                bool hot = available && !game.Client && hit.Contains(Event.current.mousePosition);
                if (hot && Event.current.type == EventType.Repaint && hovered != item.title)
                {
                    hovered = item.title;
                    game.sound.Hover();
                }
                if (selected)
                {
                    Box(x - 12, top, 580, step - 3, C("C66F1B65"), fade);
                    Box(x - 15, top, 5, step - 3, Amber);
                }
                var type = selected || hot ? Gold : available ? Paper : Frost;
                float mid = top + (step - 3) * .5f;
                Text(x + 6, mid - 18, 45, $"{i + 1:00}", 23, selected ? type : Frost, 3);
                Text(x + 60, mid - 20, 167, item.location, 25, type, 3, 0, true);
                Text(x + 229, mid - 14, 228, available ? item.title : "Нужны печати 01–03", 21, selected ? Paper : Frost);
                if (game.service.ExpressDone(job)) Text(x + 450, mid - 16, 110, "ЭКСПРЕСС", 20, Gold, 3, 2);
                else if (game.service.Done(job)) Text(x + 450, mid - 16, 110, "СДАНО", 20, Mint, 3, 2);
                if (available && !game.Client && GUI.Button(hit, GUIContent.none, GUIStyle.none))
                {
                    game.SelectOrder(job, selected && game.Express);
                    game.sound.Click();
                }
            }

            if (online)
            {
                Text(x, y + 500, 606, pending ? "Соединение с депо…" :
                    link.Host ? "Адрес для друзей в локальной сети" : "Станция ведущего", 21, Frost);
                string address = link.Host ? link.Addresses : game.address;
                Text(x, y + 533, 595, address, address.Length > 30 ? 18 : 25, Paper, 2);
                for (int i = 0; i < 4; i++)
                {
                    bool here = (game.Team & 1 << i) != 0;
                    float left = x + 145 * i;
                    Box(left, y + 594, 116, 5, here ? Uniform[i] : C("50585A"));
                    string role = !here ? "Свободно" : i == link.MySlot ? "Вы" : i == 0 ? "Хост" : $"Игрок {i + 1}";
                    Text(left, y + 605, 127, role, 21, here ? Paper : Frost);
                }
            }
            if (!pending)
            {
                float ticketX = w * .51f;
                Ticket(ticketX, y + 88, game.Offered);
                if (game.Client)
                    Text(ticketX, y + 728, 640, game.Express ? "ЭКСПРЕСС    /    2 ЖИЗНИ, ПОЛОВИНА ВРЕМЕНИ" : "ОБЫЧНЫЙ РЕЙС", 23, Gold, 3, 1);
                else if (game.service.Done(game.Offered))
                {
                    bool fast = game.Express;
                    var toggle = R(ticketX + 8, y + 717, 592, 57);
                    bool hot = toggle.Contains(Event.current.mousePosition);
                    Box(ticketX + 8, y + 717, 592, 57, fast ? Oxide : Panel);
                    Text(ticketX + 27, y + 724, 256, fast ? "[ Х ]   ЭКСПРЕСС" : "[   ]   ЭКСПРЕСС", 26, hot ? Gold : Paper, 3);
                    Text(ticketX + 259, y + 731, 320, "2 жизни, половина времени", 21, Paper, 1, 2);
                    if (GUI.Button(toggle, GUIContent.none, GUIStyle.none))
                    {
                        game.SelectOrder(game.Offered, !fast);
                        game.sound.Click();
                    }
                }
            }
            if (game.Client) Text(x, y + 674, 578, pending ? "ОЖИДАНИЕ ОТВЕТА" : "ЖДЁМ ОТПРАВЛЕНИЯ", 26, Mint, 3);
            else if (Button(x, y + 658, 565, online ? "Отправить бригаду" : "Заступить на смену", true))
            {
                game.StartShift();
                return;
            }
            if (Button(x, y + 726, 560, page == Page.Lobby ? "Выйти из бригады" : "Назад")) game.Back();
        }

        // A single, cached sheet. Perforations let the station show through the tear line.
        Texture2D TicketStock()
        {
            if (stock) return stock;
            const int size = 608;
            stock = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var random = new System.Random(461);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Min(x, size - x - 1);
                int dy = y - 116;
                int edge = Mathf.Min(dx, Mathf.Min(y, size - y - 1));
                bool hole = dx * dx + dy * dy < 13 * 13 || edge < 3 && random.Next(3) > edge;
                int patina = random.Next(-11, 10) - Mathf.Max(0, 27 - edge) - (int)(12 * Mathf.PerlinNoise(x * .012f, y * .012f));
                pixels[y * size + x] = new Color32((byte)(245 + patina), (byte)(224 + patina),
                    (byte)(181 + patina), (byte)(hole ? 0 : 255));
            }
            stock.SetPixels32(pixels);
            stock.Apply(false, true);
            return stock;
        }

        void Ticket(float x, float y, Contract job)
        {
            int id = (int)job;
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(-2.6f, R(x, y, 608, 608).center);
            var paper = TicketStock();
            Box(x + 6, y + 12, 608, 608, Shadow, paper);
            Box(x, y, 608, 608, Color.white, paper);
            Color ink = id == 0 ? Print : id == 1 || id == 4 ? C("125856") : id == 5 ? C("563149") : Oxide;
            Box(x + 29, y + 26, 550, 46, ink);
            Text(x + 44, y + 34, 440, game.Express ? "Э К С П Р Е С С     /     Р Е Й С   0 0" : "Б Ю Р О    Н А Х О Д О К     /     Р Е Й С   0 0", 20, Paper);
            Text(x + 470, y + 32, 92, $"№  0{id + 1}", 24, Paper, 2, 2);
            var shot = photographs[id];
            if (shot)
                GUI.DrawTextureWithTexCoords(R(x + 29, y + 72, 550, 169), shot, new Rect(0, .39f, 1, .5463f));
            Box(x + 29, y + 72, 550, 169, C("080E13EE"), fade);
            Text(x + 45, y + 150, 500, catalog[job].location, 49, Paper, 3, 0, true);
            Text(x + 37, y + 257, 548, catalog[job].instructions, 23, Ink);
            Text(x + 37, y + 334, 545, catalog[job].controls, 21, Oxide);
            Box(x + 35, y + 384, 538, 2, Print);
            Text(x + 40, y + 412, 178, catalog[job].quotaLabel, 23, Print, 3);
            Text(x + 211, y + 408, 82, $"{game.OrderQuota:00}", 33, Print, 2);
            Text(x + 342, y + 412, 204, "ДО РЕЙСА", 23, Print, 3);
            Text(x + 416, y + 408, 154, $"{game.OrderSeconds / 60:00}:{game.OrderSeconds % 60:00}", 33, Print, 2, 2);
            for (int i = 0; i < 41; i++) Box(x + 25 + i * 13.8f, y + 490, 8, 2, Print);
            int best = game.service.Best(job, game.Express);
            if (best > 0) Text(x + 39, y + 506, 332, "ЛУЧШЕЕ ВРЕМЯ     " + SplitTime(best), 20, Print);
            for (int bar = 0; bar < 44; bar++)
                Box(x + 39 + bar * 6, y + (best > 0 ? 544 : 521), 1 + (bar * 17 + bar / 6 + id) % 5, best > 0 ? 27 : 51, Ink);
            if (game.service.Done(job)) Stamp(x + 401, y + 524, id, Oxide);
            else
            {
                GUIUtility.ScaleAroundPivot(Vector2.one * .62f, R(x + 514, y + 522, 1, 1).position);
                Pictogram(x + 514, y + 522, id);
            }
            GUI.matrix = old;
        }

        void Stamp(float x, float y, int id, Color ink)
        {
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(6 - 4 * id, R(x, y, 142, 49).center);
            Box(x, y, 142, 3, ink);
            Box(x, y + 46, 142, 3, ink);
            Box(x, y, 3, 49, ink);
            Box(x + 139, y, 3, 49, ink);
            Text(x, y + 7, 142, $"0{id + 1}   СДАНО", 22, ink, 3, 1);
            GUI.matrix = old;
        }

        void Pictogram(float x, float y, int id)
        {
            if (id == (int)Contract.Cinema)
            {
                Box(x, y + 6, 86, 66, Print);
                for (int p = 0; p < 6; p++)
                {
                    Box(x + 6 + 13 * p, y + 10, 8, 6, Paper);
                    Box(x + 6 + 13 * p, y + 61, 8, 6, Paper);
                }
                Box(x + 9, y + 21, 68, 34, Paper);
                Box(x + 39, y + 21, 9, 34, Oxide);
                return;
            }
            if (id == (int)Contract.Harbour)
            {
                Box(x + 17, y, 32, 34, Print);
                Box(x + 23, y + 9, 7, 7, Paper);
                Box(x + 2, y + 19, 20, 10, Oxide);
                Box(x + 12, y + 32, 72, 22, Print);
                Box(x + 74, y + 24, 10, 16, Print);
                Box(x + 20, y + 54, 53, 8, Print);
                Box(x, y + 69, 84, 5, Print);
                return;
            }
            if (id == 3)
            {
                Box(x + 39, y + 5, 10, 78, Print);
                Box(x + 6, y + 70, 76, 11, Print);
                Box(x + 21, y, 46, 49, Print);
                Box(x + 32, y + 13, 24, 23, Oxide);
                return;
            }
            if (id == 1)
            {
                Box(x + 11, y + 4, 66, 12, Print);
                Box(x, y + 10, 23, 18, Print);
                Box(x + 65, y + 10, 23, 18, Print);
                Box(x + 27, y + 22, 34, 19, Print);
                Box(x + 10, y + 36, 68, 34, Print);
                for (int i = 0; i < 4; i++)
                    Box(x + 31 + 16 * (i % 2), y + 34 + 15 * (i / 2), 10, 10, Paper);
                return;
            }
            Box(x + 26, y + 1, 35, 21, Print);
            Box(x + 32, y + 8, 23, 13, Paper);
            Box(x + 1, y + 17, 85, 55, Print);
            Box(x + 13, y + 17, 4, 55, Paper);
            Box(x + 70, y + 17, 4, 55, Paper);
            if (id != 2) return;
            Box(x + 29, y + 33, 29, 22, Paper);
            Box(x + 23, y + 38, 41, 12, Paper);
            Box(x + 39, y + 33, 9, 22, Oxide);
        }
    }
}
