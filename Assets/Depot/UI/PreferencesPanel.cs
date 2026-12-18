using UnityEngine;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        static readonly string[] MicNames = { "Отключён", "Удерживать V", "Открыт" };
        static readonly string[] Tabs = { "ЗВУК", "КАМЕРА", "ИГРА" };
        internal int settingsTab;

        void Settings(float x, float y)
        {
            Text(x - 3, y - 25, 790, "НАСТРОЙКИ", 69, Bone, 3);
            Box(x, y + 149, 768, 1, C("645751"));
            for (int i = 0; i < Tabs.Length; ++i)
            {
                float left = x + 170 * i;
                var area = R(left, y + 91, 150, 58);
                bool active = settingsTab == i;
                bool hot = area.Contains(Event.current.mousePosition);
                Text(left, y + 92, 155, Tabs[i], 28, active ? Bone : hot ? Red : Dust, 3);
                if (active) Box(left, y + 146, 122, 4, Blood);
                if (Press(area)) settingsTab = i;
            }

            float top = y + 186;
            string description;
            switch (settingsTab)
            {
                case 0:
                    options.volume = Slider(x, top, "Общая громкость", options.volume, 0, 1, .01f, "%");
                    options.ambience = Slider(x, top + 81, "Звуки окружения", options.ambience, 0, 1, .01f, "%");
                    options.chatGain = Slider(x, top + 162, "Голоса бригады", options.chatGain, 0, 1, .01f, "%");
                    options.talkMode = Choice(x, top + 243, "Микрофон", MicNames[options.talkMode], options.talkMode, 3);
                    description = options.talkMode switch
                    {
                        2 => "Микрофон открыт до выхода из игры. У телефона держите V для связи.",
                        1 => "Держите V для разговора рядом или у телефона. В меню микрофон выключен.",
                        _ => "Микрофон отключён. Вы по-прежнему слышите остальных носильщиков."
                    };
                    break;
                case 1:
                    options.sensitivity = Slider(x, top, "Чувствительность мыши", options.sensitivity, .03f, .30f, .005f, "");
                    options.fieldOfView = Slider(x, top + 81, "Угол обзора", options.fieldOfView, 50, 100, 1, "°");
                    options.headBob = Slider(x, top + 162, "Покачивание при ходьбе", options.headBob, 0, 1.5f, .05f, "%");
                    options.invertY = Toggle(x, top + 243, "Инверсия по вертикали", options.invertY);
                    description = "Если вас укачивает, уберите покачивание и подберите удобный угол обзора.";
                    break;
                default:
                    options.frameLimit = Mathf.RoundToInt(Slider(x, top, "Лимит кадров в секунду", options.frameLimit, 30, 240, 1, " FPS"));
                    options.playIntro = Toggle(x, top + 81, "Вступления к сменам", options.playIntro);
                    description = "Для всей бригады вступление выбирает хозяин смены. Пропустить ролик можно пробелом.";
                    break;
            }
            float note = settingsTab == 2 ? top + 189 : top + 351;
            Box(x, note + 4, 3, 23, Blood);
            Text(x + 18, note, 810, description, 20, Dust, 0);
            Box(x, y + 622, 768, 1, C("645751"));
            if (Button(x, y + 659, 199, "Назад", true)) game.Back();
            else if (Button(x + 434, y + 659, 340, "Сбросить раздел"))
            {
                if (settingsTab == 0) options.ResetAudio();
                else if (settingsTab == 1) options.ResetCamera(game.rules);
                else { options.playIntro = true; options.frameLimit = game.rules.frameLimit; }
            }
            game.ApplyMix();
        }

        bool Press(Rect bounds)
        {
            if (!GUI.Button(bounds, GUIContent.none, GUIStyle.none)) return false;
            game.sound.Click();
            return true;
        }

        bool Toggle(float x, float y, string name, bool enabled)
            => Choice(x, y, name, enabled ? "Вкл." : "Выкл.", enabled ? 1 : 0, 2) != 0;

        int Choice(float x, float y, string name, string label, int value, int count)
        {
            Text(x, y + 9, 367, name, 25, Bone);
            Rect left = R(x + 365, y, 65, 53), right = R(x + 430, y, 350, 53);
            OptionArrow(x + 374, y, "‹", left);
            OptionArrow(x + 723, y, "›", right);
            Text(x + 430, y + 9, 278, label, 25, Bone, 1, 1);
            if (Press(left)) return (value + count - 1) % count;
            if (Press(right)) return (value + 1) % count;
            return value;
        }

        void OptionArrow(float x, float y, string text, Rect area)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            Text(x, y - 2, 45, text, 36, hover ? Red : Dust, 1, 1);
        }

        float Slider(float x, float y, string name, float value, float min, float max, float step, string unit)
        {
            Text(x, y + 9, 360, name, 25, Bone);
            var left = R(x + 365, y, 61, 53);
            var right = R(x + 714, y, 63, 53);
            OptionArrow(x + 374, y, "−", left);
            OptionArrow(x + 723, y, "+", right);
            if (Press(left)) value -= step;
            if (Press(right)) value += step;
            Rect track = R(x + 435, y, 176, 53);
            int id = GUIUtility.GetControlID(FocusType.Passive, track);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && track.Contains(e.mousePosition))
                GUIUtility.hotControl = id;
            if (GUIUtility.hotControl == id && e.isMouse && e.button == 0)
            {
                float fraction = Mathf.InverseLerp(track.xMin, track.xMax, e.mousePosition.x);
                value = min + step * Mathf.Round(fraction * (max - min) / step);
                if (e.type == EventType.MouseUp) GUIUtility.hotControl = 0;
                e.Use();
            }
            value = Mathf.Clamp(value, min, max);
            float fill = 176 * Mathf.InverseLerp(min, max, value);
            Box(x + 435, y + 25, 176, 4, C("544E4C"));
            Box(x + 435, y + 25, fill, 4, Blood);
            Box(x + 432 + fill, y + 16, 6, 22, Bone);
            string label = unit == "" ? value.ToString("F3") : Mathf.RoundToInt(value * (unit == "%" ? 100 : 1)) + unit;
            Text(x + 618, y + 11, 87, label, 22, Bone, 1, 2);
            return value;
        }
    }
}
