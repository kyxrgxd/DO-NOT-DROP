using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class Shift
    {
        bool escapedThisStep;

        void Announce(string message)
        {
            foreach (var mate in State.crew)
                if (mate.active && mate.down <= 0) Tell(mate, message);
        }

        string AtDesk(Worker p, bool execute, bool departureReady)
        {
            if (State.ReadyToLeave) return Dispatch(execute && departureReady);
            if (State.contract == Contract.Cinema)
            {
                if (execute) Tell(p, "Плёнку нужно зарядить в проектор 15");
                return "E  Уточнить адрес";
            }
            if (State.contract == Contract.Call && State.delivered >= State.target)
            {
                if (execute) Tell(p, State.answered ? $"Набери код в комнате {State.receiverRoom:00}" : "Ответь на звонок в комнате 04");
                return "E  Нет связи";
            }
            if (State.contract == Contract.Living && State.bags[LivingBag].owner != -2 &&
                State.delivered >= State.target - 1 && p.carrying != LivingBag)
            {
                if (execute) Tell(p, "Последнее место для чёрного ящика");
                return "E  Нужен ящик";
            }
            bool living = IsLiving(p.carrying);
            if (execute)
            {
                Bag bag = State.bags[p.carrying];
                bag.owner = -2;
                bag.pos = Desk;
                if (living) Settle(-1);
                State.credited += IsGlass(p.carrying) && !bag.cracked ? 2 : 1;
                p.carrying = -1;
                ++State.delivered;
                Announce(State.contract == Contract.Return && !State.homebound ?
                    $"Рейс по кольцу. Путь домой — стрелка {State.junction:00}" :
                    State.ReadyToLeave ? "Все на борт! К стойке выдачи" :
                    State.delivered == State.target ? "Багаж принят. Восстанови связь" :
                    living ? "Ящик принят. Неси остальной багаж" : "Багаж принят в нулевой вагон");
            }
            if (State.contract == Contract.Return) return "E  Сдать чемодан отца";
            return living ? "E  Сдать ящик" : IsGlass(p.carrying) ? "E  Сдать колбу" : "E  Сдать багаж";
        }

        string Phone(int id, Worker p, bool execute, bool answered)
        {
            if (LinePhones.Near(p.pos, LinePhones.CallerRoom))
            {
                if (!answered)
                {
                    if (execute)
                    {
                        State.caller = id;
                        State.answered = p.knowsCode = true;
                        Announce($"Код у 0{id + 1}. Нужен телефон {State.receiverRoom:00}");
                        Tell(p, $"Код {State.code}. Передай его к телефону {State.receiverRoom:00}");
                    }
                    return "E  Ответить";
                }
                if (!p.knowsCode)
                {
                    if (execute)
                    {
                        p.knowsCode = true;
                        Tell(p, $"Код {State.code} записан на схеме");
                    }
                    return "E  Записать код";
                }
                if (OtherEnd(p) && State.alarm <= 0)
                {
                    if (execute)
                    {
                        foreach (var mate in State.crew)
                            if (LinePhones.Linked(State, p, mate))
                            {
                                mate.knowsCode = true;
                                Tell(mate, $"Телеграмма! Код {State.code}");
                            }
                        p.honk = .65f;
                        p.noise = 1;
                        State.alarm = 3;
                        Tell(p, "Код отправлен. Шумно вышло!");
                    }
                    return "E  Передать код";
                }
                return null;
            }
            if (!LinePhones.Near(p.pos, State.receiverRoom)) return null;
            if (execute)
            {
                if (!State.answered) Tell(p, "Сначала сними трубку в 04");
                else if (p.knowsCode) Tell(p, $"Набери {State.code} клавишами 1–4");
                else
                {
                    foreach (var mate in State.crew)
                        if (mate.active && mate.knowsCode) Tell(mate, $"У телефона {State.receiverRoom:00} ждут код!");
                    Tell(p, "Узнай код у товарища или у аппарата 04");
                }
            }
            return !State.answered ? "E  Снять трубку" : p.knowsCode ? "E  Узнать код" : "E  Запросить код";
        }

        bool OtherEnd(Worker p)
        {
            foreach (var other in State.crew)
                if (LinePhones.Linked(State, p, other)) return true;
            return false;
        }

        // A single shared keypad accepts at most one press per host tick.
        bool Dial(Worker p, int digit)
        {
            if (digit < 1 || digit > 4 || !LinePhones.Near(p.pos, State.receiverRoom)) return false;
            int prefix = State.entered * 10 + digit;
            int divisor = State.digits == 0 ? 100 : State.digits == 1 ? 10 : 1;
            if (prefix != State.code / divisor)
            {
                State.entered = State.digits = 0;
                State.alarm = 3;
                p.honk = Mathf.Max(p.honk, .5f);
                p.noise = 1;
                Announce("Неверный код! Набери заново");
            }
            else
            {
                State.entered = prefix;
                if (++State.digits == 3)
                {
                    State.connected = true;
                    Announce(State.ReadyToLeave ? "Связь есть! К стойке 00" : "Связь есть! Доставь багаж");
                }
            }
            return true;
        }

        bool IsLiving(int index) => State.contract == Contract.Living && index == LivingBag;

        void Settle(int carrier)
        {
            State.temper = State.calming = 0;
            State.lastCarrier = carrier;
        }

        void CarryLiving(int id, bool run, bool soothe, float dt)
        {
            var p = State.crew[id];
            State.calming = soothe ? State.calming + dt / 1.4f : 0;
            // Tolerance keeps the threshold stable over 42 and 300 steps at 30 Hz.
            if (State.calming >= .99999f)
            {
                if (State.temper > .35f) Tell(p, "Ящик затих");
                Settle(id);
                return;
            }
            State.temper += dt * (run ? .25f : .10f);
            if (State.temper < .99999f) return;
            Release(p, true);
            // Neither the carrier nor a nearby co-worker can mute the sound in this step.
            escapedThisStep = received[id] = true;
            Settle(-1);
            ++State.bursts;
            State.alarm = 3;
            Announce("Ящик вырвался! Осторожно, шум");
        }
    }
}
