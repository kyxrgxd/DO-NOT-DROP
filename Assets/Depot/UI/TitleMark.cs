using UnityEngine;

namespace Depot
{
    public sealed partial class DepotInterface
    {
        readonly float[] stationHover = new float[7];
        static readonly float[] Stops = { 0, 62, 124, 214, 276, 338, 428 };

        static readonly Color Blood = C("F4402C"), Bone = C("EFE4CF"), Dust = C("B7B2A9");
        Texture2D distress, falloff;

        static Texture2D Darkroom()
        {
            var mask = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            mask.wrapMode = TextureWrapMode.Clamp;
            for (int j = 0; j < mask.height; j++)
            for (int i = 0; i < mask.width; i++)
            {
                float x = i / 127f - .54f, y = j / 127f - .55f;
                float density = Mathf.SmoothStep(0, .87f, (x*x + y*y*1.12f - .065f)*2.65f);
                mask.SetPixel(i, j, new Color(0, 0, 0, density));
            }
            mask.Apply(false, true);
            return mask;
        }

        // A single worn impression for both lines of the title. No per-frame random noise.
        static Texture2D Letterpress()
        {
            const int width = 828, height = 416;
            var stamp = new Texture2D(width, height, TextureFormat.RGBA32, true);
            var pixels = new Color32[width * height];
            var rng = new System.Random(2300);
            for (int i = 0; i < pixels.Length; ++i)
            {
                int n = rng.Next(100);
                pixels[i] = new Color32(9, 10, 11, (byte)(n > 96 ? rng.Next(70, 202) : n / 5));
            }
            for (int i = 0; i < 690; i++)
            {
                int x = rng.Next(width), y = rng.Next(height);
                int run = i % 18 == 0 ? rng.Next(24, 200) : rng.Next(2, 11);
                for (int j = 0; j < run && x + j < width && y >= 0 && y < height; j++)
                {
                    if (rng.Next(3) != 0) pixels[x + j + y * width].a = (byte)rng.Next(78, 250);
                    if (rng.Next(7) == 1) y += rng.Next(-1, 2);
                }
            }
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % width, y = i / width;
                int edge = Mathf.Min(Mathf.Min(x, width - x - 1), Mathf.Min(y, height - y - 1));
                pixels[i].a = (byte)(pixels[i].a * Mathf.Clamp01(edge / 36f));
            }
            stamp.SetPixels32(pixels);
            stamp.Apply(true, true);
            return stamp;
        }

        void TitleMark(float x, float y)
        {
            if (!distress) distress = Letterpress();
            Text(x - 3, y - 32, 520, "DO NOT", 94, Bone, 3);
            Text(x - 6, y + 36, 580, "DROP", 150, Blood, 3);
            Box(x - 10, y - 15, 358, 244, Color.white, distress);
            Box(x, y + 248, 34, 2, Blood);
            Text(x + 49, y + 236, 490, "Н У Л Е В А Я     П Л А Т Ф О Р М А", 18, Dust);
        }

        bool RouteButton(float x, float top, int index, string label)
        {
            float y = top + Stops[index];
            var area = R(x - 8, y, 512, 59);
            bool hot = area.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                stationHover[index] = Mathf.MoveTowards(stationHover[index], hot ? 1 : 0, 7 * Time.unscaledDeltaTime);
                if (hot && hovered != label)
                {
                    hovered = label;
                    game.sound.Hover();
                }
            }
            float t = stationHover[index];
            bool illuminated = hot || (index == 0 && !MenuContains(x, top));
            if (illuminated || t > .01f)
            {
                Box(x - 19, y + 12, 4, 33, Blood);
                Box(x - 15, y + 6, 398, 45, new Color(.55f, .036f, .014f, .16f + .2f * t), fade);
            }
            Text(x + 11 * t, y + 1, 483, label.ToUpperInvariant(), 32, illuminated ? Color.white : index < 3 ? Bone : Dust, 3, 0, true);
            if (!GUI.Button(area, GUIContent.none, GUIStyle.none)) return false;
            game.sound.Click();
            return true;
        }

        bool MenuContains(float x, float top)
        {
            foreach (float offset in Stops)
                if (R(x - 8, top + offset, 512, 59).Contains(Event.current.mousePosition)) return true;
            return false;
        }
    }
}
