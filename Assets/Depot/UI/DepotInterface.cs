using UnityEngine;

namespace Depot
{
    public sealed partial class DepotInterface : MonoBehaviour
    {
        public StationChronicle book;
        [Range(.85f, 1.15f)] public float menuScale = 1;
        DepotGame game;
        ShiftState world => game.world;
        int slot => game.slot;
        FieldNotes notes => game.notes;
        LanRoom link => game.link;
        ClientOptions options => game.options;
        Page page { get => game.page; set => game.page = value; }
        static readonly Color Amber = C("FFAC38"), Grey = C("C5C9BE");
        static Color C(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
        static readonly Color Ink = C("0B191E"), Paper = C("FFF3D6"), Mint = C("76E0C1"), Gold = C("FFBF4D"),
            Red = C("FF593B"), Frost = C("B6CECA"), Panel = C("09191EEA"), Shadow = C("050F15C0");
        static readonly Color[] Uniform = { C("ED573F"), C("26C7B4"), C("F4B02B"), C("B397EE") };
        static readonly string[] CaseName = { "Горчичный чемодан", "Саквояж доктора", "Почтовый кофр",
            "Шляпная коробка", "Чёрный ящик", "Чемодан молодожёнов" };
        static readonly string[] Story = {
            "Рейс 00 пропал в тоннеле 23 года назад.\nСегодня пассажиры пришли за вещами.",
            "На первой бирке — сегодняшнее число.\nА чемодан пролежал здесь 23 года.",
            "Из вагона стучат. Три раза. Потом ещё раз.\nПроводник просит сверить список бригады.",
            "На последней бирке — ваше имя.\nОтправьте поезд, пока двери открыты." };
        Font titleFont, bodyFont, strongFont, narrow;
        GUIStyle style, entry;
        Texture2D fade;
        float ui, w, h, storyUntil;
        int storyIndex = -1;
        string hovered;

        internal void Bind(DepotGame owner)
        {
            game = owner;
            catalog = TicketCatalog.Load();
            photographs = new Texture2D[catalog.tickets.Length];
            for (int i = 0; i < photographs.Length; ++i)
                photographs[i] = Resources.Load<Texture2D>("Route" + (Contract)i);
            narrow = Resources.Load<Font>("Oswald");
            titleFont = Resources.Load<Font>("RussoOne-Regular");
            strongFont = Resources.Load<Font>("PT_Sans-Web-Bold");
            bodyFont = Resources.Load<Font>("PT_Sans-Web-Regular");
            fade = new Texture2D(128, 1, TextureFormat.RGBA32, false);
            fade.wrapMode = TextureWrapMode.Clamp;
            for (int i = 0; i < 128; i++) fade.SetPixel(i, 0, new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, i / 127f)));
            fade.Apply();
        }

        void OnDestroy()
        {
            if (fade) Destroy(fade);
            if (stock) Destroy(stock);
            if (distress) Destroy(distress);
            if (falloff) Destroy(falloff);
            portrait.Dispose();
        }

        Rect R(float x, float y, float a, float b) => new Rect(Mathf.Round(x * ui), Mathf.Round(y * ui),
            Mathf.Ceil(a * ui), Mathf.Ceil(b * ui));

        void Box(float x, float y, float a, float b, Color color, Texture texture = null)
        {
            if (a <= 0 || b <= 0) return;
            GUI.color = color;
            GUI.DrawTexture(R(x, y, a, b), texture ? texture : Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void Text(float x, float y, float width, string copy, int size, Color color, int face = 1, int align = 0, bool shade = false)
        {
            if (string.IsNullOrEmpty(copy)) return;
            style.font = face == 3 ? narrow : face == 2 ? titleFont : face == 1 ? strongFont : bodyFont;
            style.fontSize = Mathf.Max(10, Mathf.RoundToInt(size * ui));
            style.alignment = align == 0 ? TextAnchor.UpperLeft : align == 1 ? TextAnchor.UpperCenter : TextAnchor.UpperRight;
            var rect = R(x, y, width, (copy.IndexOf('\n') < 0 ? 1.65f : 5.8f) * size);
            if (shade)
            {
                style.normal.textColor = Shadow;
                rect.y += 2 * ui;
                GUI.Label(rect, copy, style);
                rect.y -= 2 * ui;
            }
            style.normal.textColor = color;
            GUI.Label(rect, copy, style);
        }

        void BagIcon(float x, float y, float scale, Color color)
        {
            Box(x + 7 * scale, y, 10 * scale, 2 * scale, color);
            Box(x + 7 * scale, y, 2 * scale, 6 * scale, color);
            Box(x + 15 * scale, y, 2 * scale, 6 * scale, color);
            Box(x, y + 5 * scale, 24 * scale, 16 * scale, color);
            Box(x + 4 * scale, y + 6 * scale, 2 * scale, 14 * scale, Ink);
            Box(x + 18 * scale, y + 6 * scale, 2 * scale, 14 * scale, Ink);
        }

        void OnGUI()
        {
            if (!game || game.probing || Event.current.type == EventType.Layout) return;
            DrawInterface();
        }

        internal void DrawInterface()
        {
            ui = Mathf.Min(Screen.width / 1410f, Screen.height / 900f);
            w = Screen.width / ui;
            h = Screen.height / ui;
            style ??= new GUIStyle { richText = false, clipping = TextClipping.Clip };
            if (page == Page.Playing)
            {
                if (game.showMap) Map();
                else Hud();
                return;
            }
            if (page == Page.Intro)
            {
                var t = 1 - game.introClock / DepotGame.IntroLength;
                string line = world.contract switch
                {
                    Contract.Harbour => t < .3f ? book.pierOne : t < 2f/3 ? book.pierTwo : book.pierThree,
                    Contract.Cinema => t < .3f ? book.filmOne : t < 2f/3 ? book.filmTwo : book.filmThree,
                    Contract.Call => t < .3f ? book.houseOne : t < 2f/3 ? book.houseTwo : book.houseThree,
                    Contract.Return => t < .3f ? book.yardOne : t < 2f/3 ? book.yardTwo : book.yardThree,
                    Contract.Living => t < .3f ? book.wardOne : t < 2f/3 ? book.wardTwo : book.wardThree,
                    _ => t < .3f ? book.clock : t < 2f/3 ? book.train : book.porter
                };
                float cut = Mathf.Min(Mathf.Abs(t - .3f), Mathf.Abs(t - 2f/3));
                float veil = Mathf.InverseLerp(.027f, 0, Mathf.Min(Mathf.Min(t, 1 - t), cut));
                if (veil > 0) Box(0, 0, w, h, new Color(0,0,0,veil));
                Film(line, !game.Client);
                Text(55, 14, 630, catalog[world.contract].location + "    /    " + OrderName(world.contract).ToUpperInvariant(), 22, Paper, 3);
                return;
            }
            if (page == Page.Result && world.phase == Phase.Won && game.departure < game.FilmLength)
            {
                if (world.contract == Contract.Return && world.Boarded(slot))
                {
                    float time = game.departure;
                    bool home = world.homebound;
                    string line = time < 4 ? home ? book.homeOne : book.loopOne :
                        time < 8 ? home ? book.homeTwo : book.loopTwo :
                        home ? book.homeThree : book.loopThree;
                    float veil = Mathf.Max(Mathf.InverseLerp(.48f, 0, Mathf.Abs(time - 4)), Mathf.InverseLerp(10.7f, 11.8f, time));
                    if (veil > 0) Box(0, 0, w, h, new Color(0, 0, 0, veil));
                    Film(line, true);
                    if (time > 8)
                        Text(55, 14, 640, home ? "КОНЕЧНАЯ     /     ДОМ 23" : "КОНЕЧНАЯ     /     КОЛЬЦО", 22, Paper, 3);
                    return;
                }
                Film(!world.Boarded(slot) ? "На месте вашего имени теперь стоит номер багажа." :
                    game.departure < 3.6f ? "Рейс 00 отправляется." : "До следующей смены.", true);
                return;
            }
            if (page == Page.Main)
            {
                if (!falloff) falloff = Darkroom();
                Box(0, 0, w, h, Color.white, falloff);
                Box(0, 0, w * .68f, h, C("010102F5"), fade);
                MainMenu();
                return;
            }
            bool orders = page == Page.Orders || game.choosingNext || page == Page.Lobby;
            bool wide = page == Page.Archive;
            Box(0, 0, w, h, wide || game.AtWork || page == Page.Result ? C("04090DE3") : C("010408AB"));
            Box(0, 0, Mathf.Max(1350, w * .92f), h, C("010305FC"), fade);
            if (wide) Archive();
            else if (orders) Orders();
            else PanelMenu();
        }

        void Film(string line, bool skip)
        {
            Box(0, 0, w, 66, Color.black);
            Box(0, h - 96, w, 96, Color.black);
            Text(60, h - 74, w - 120, line, 27, Paper, 1, 1);
            if (skip) Text(w - 480, 17, 430, page == Page.Intro ? "ПРОБЕЛ    /    ПРОПУСТИТЬ" : "ESC    /    ПРОПУСТИТЬ", 18, Grey, 3, 2);
        }

        bool Button(float x, float y, float width, string label, bool prime = false)
        {
            var bounds = R(x - 15, y, width + 15, 54);
            bool hover = bounds.Contains(Event.current.mousePosition);
            if (hover && Event.current.type == EventType.Repaint && hovered != label)
            {
                hovered = label;
                game.sound.Hover();
            }
            if (hover)
            {
                Box(x - 31, y + 23, 17, 5, Amber);
                Box(x - 22, y + 19, 5, 13, Amber);
            }
            Text(x + (hover ? 9 : 0), y, width, label.ToUpperInvariant(), 31, hover ? Amber : prime ? Paper : Grey, 3, 0, true);
            if (!GUI.Button(bounds, GUIContent.none, GUIStyle.none)) return false;
            game.sound.Click();
            return true;
        }

        void MainMenu()
        {
            float x = w * .068f;
            float y = (h - 776) * .5f;
            var old = GUI.matrix;
            GUIUtility.ScaleAroundPivot(Vector2.one * menuScale, new Vector2(x * ui, h * ui * .5f));
            TitleMark(x, y);
            y += 305;
            if (RouteButton(x, y, 0, "Одиночная смена")) page = Page.Orders;
            else if (RouteButton(x, y, 1, "Собрать бригаду")) game.HostRoom();
            else if (RouteButton(x, y, 2, "Присоединиться")) { page = Page.Join; game.error = ""; }
            else if (RouteButton(x, y, 3, "Архив бюро")) { selectedCase = game.service.EndingCount > 0 ? -3 : game.service.HasLetter ? -2 : -1; page = Page.Archive; }
            else if (RouteButton(x, y, 4, "Инструктаж")) page = Page.Brief;
            else if (RouteButton(x, y, 5, "Настройки")) { game.back = page; page = Page.Settings; }
            else if (RouteButton(x, y, 6, "Выход"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            GUI.matrix = old;
            if (game.error.Length > 0) Text(x, h - 66, 900, game.error, 22, Gold, 1, 0, true);
            Text(w - 310, h - 53, 258, "V  " + Application.version, 18, Grey, 3, 2, true);
        }

        string Clock()
        {
            int sec = Mathf.Max(0, Mathf.CeilToInt(world.seconds));
            return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
        }
    }
}
