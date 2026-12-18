using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class Shift
    {
        string LoadFilm(Worker p, bool execute)
        {
            if (execute)
            {
                p.carrying = -1;
                var film = State.bags[0];
                film.owner = -2;
                film.pos = Center(15);
                State.projecting = true;
                State.exposure = 0;
                Announce($"Включите фонари в центре залов {State.screens[0]:00} и {State.screens[1]:00}");
            }
            return "E  Зарядить проектор";
        }

        // Only a carrier's own light or a direct beam can spoil the reel.
        // The same strip of film retains its heat through passes and catches.
        bool InBeam(Worker carrier)
        {
            if (carrier.lamp) return true;
            foreach (var mate in State.crew)
            {
                if (!mate.active || mate.down > 0 || !mate.lamp) continue;
                Vector3 ray = carrier.pos - mate.pos;
                float distance = ray.magnitude;
                if (distance > 12 || Vector3.Dot(ray, Facing(mate.yaw)) *
                    Mathf.Cos(mate.pitch * Mathf.Deg2Rad) < distance * .92f) continue;
                if (map.Clear(mate.pos, carrier.pos)) return true;
            }
            return false;
        }

        void Develop(float dt)
        {
            if (State.projecting)
            {
                for (int i = 0; i < State.screens.Length; i++) ExposeFrame(i, dt);
                return;
            }

            var film = State.bags[0];
            if (film.owner < 0 || !InBeam(State.crew[film.owner]))
            {
                State.exposure = Mathf.Max(0, State.exposure - dt / 3);
                return;
            }
            State.exposure += dt / 5;
            if (State.exposure < .99999f) return;
            State.exposure = 1;
            Release(State.crew[film.owner], false);
            State.bursts++;
            Announce("Засветка! Погасите фонари и подберите плёнку");
        }

        void ExposeFrame(int index, float dt)
        {
            if (State.development[index] >= 1) return;
            int room = State.screens[index];
            var center = Center(room);
            foreach (var mate in State.crew)
            {
                if (!mate.active || mate.down > 0 || !mate.lamp ||
                    (mate.pos - center).sqrMagnitude > 4 || !map.Clear(mate.pos, center)) continue;
                // Multiple lamps cannot speed up one frame. Separate screens
                // can be lit by separate workers in the same step.
                State.development[index] += dt / 1.5f;
                if (State.development[index] < .99999f) return;
                State.development[index] = 1;
                State.delivered++;
                Announce(State.ReadyToLeave ? "Оба кадра готовы. К стойке 00" :
                    $"Кадр проявился. Остался зал {State.screens[1 - index]:00}");
                return;
            }
            State.development[index] = 0;
        }
    }
}
