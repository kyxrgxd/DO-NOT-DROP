using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class Shift
    {
        const float GraceSeconds = 12;
        bool deskPressed;

        int Outside(out int boarded)
        {
            int away = 0;
            boarded = 0;
            for (int i = 0; i < State.crew.Length; ++i)
            {
                var mate = State.crew[i];
                if (!mate.active) continue;
                if (OnPlatform(mate)) ++boarded;
                else away |= 1 << i;
            }
            return away;
        }

        string Dispatch(bool execute)
        {
            bool waiting = State.lastCall > 0;
            int missing = Outside(out _);
            // Simultaneous E from two operators may only toggle the lever once.
            if (execute && !deskPressed)
            {
                deskPressed = true;
                if (missing == 0) Depart();
                else if (waiting)
                {
                    State.lastCall = 0;
                    Announce("Поезд ждёт. Вернитесь за бригадой!");
                }
                else
                {
                    State.lastCall = Mathf.Min(GraceSeconds, State.seconds);
                }
            }
            return waiting ? "E  Задержать поезд" :
                missing == 0 ? "E  Отправить поезд" : "E  Последний гудок";
        }

        void Boarding(float dt)
        {
            if (State.lastCall <= 0 || State.phase != Phase.Playing) return;
            State.lastCall = Mathf.Max(0, State.lastCall - dt);
            if (State.lastCall <= 0 || Outside(out _) == 0) Depart();
        }

        void Depart()
        {
            State.lastCall = 0;
            State.leftBehind = Outside(out int aboard);
            if (aboard == 0) Finish(Phase.Lost, "Перрон опустел");
            else if (State.leftBehind != 0) Finish(Phase.Won, "Вернулись не все");
            else if (State.contract == Contract.Return)
                Finish(Phase.Won, State.homebound ? "Следующая — Дом 23" : "Рейс вернулся в депо");
            else if (State.contract == Contract.Cinema) Finish(Phase.Won, "Сеанс окончен");
            else if (State.contract == Contract.Harbour) Finish(Phase.Won, "Оба утёнка на борту");
            else Finish(Phase.Won, "Поезд принял ваш багаж");
        }
    }
}
