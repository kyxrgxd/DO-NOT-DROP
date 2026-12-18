using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    internal sealed partial class DepotSound
    {
        readonly AudioSource telephone, keypad, cargo;
        bool observed, answered, connected, soothing;
        float nextCall, alarm, nextStir, temper;
        int digits, carrier, bursts;

        void ResetContract()
        {
            observed = false;
            telephone.Stop();
            keypad.Stop();
            cargo.Stop();
            signal03.Stop();
            signal12.Stop();
            junction.Stop();
            SkipEnding();
        }

        void TickPhones(float dt, ShiftState state)
        {
            if (connected && observed) return;
            var pickup = LinePhones.Position(LinePhones.CallerRoom) + Vector3.up * 1.37f;
            var receiver = LinePhones.Position(state.receiverRoom) + Vector3.up * 1.37f;
            if (!observed)
            {
                // Joining a running game must not replay old calls and key presses.
                keypad.transform.position = receiver;
                nextCall = .71f;
            }
            else if (!answered && state.answered)
            {
                telephone.Stop();
                telephone.transform.position = pickup;
                telephone.PlayOneShot(bank.pickup, .74f);
                nextCall = 1.65f;
            }
            if (observed && (state.alarm > alarm || state.digits > digits || state.connected))
            {
                telephone.Stop();
                nextCall = 7.3f;
                if (state.alarm > alarm)
                {
                    keypad.Stop();
                    keypad.PlayOneShot(bank.busy, .55f);
                }
                if (state.digits > digits)
                    keypad.PlayOneShot(bank.keypad[state.entered % 10 - 1], .45f);
                if (state.connected) keypad.PlayOneShot(bank.connected, .66f);
            }
            if (!state.connected && (nextCall -= dt) <= 0)
            {
                telephone.transform.position = state.answered ? receiver : pickup;
                telephone.PlayOneShot(bank.phone, .53f);
                nextCall = 7.3f;
            }
            observed = true;
            answered = state.answered;
            digits = state.digits;
            alarm = state.alarm;
            connected = state.connected;
        }

        void TickCargo(float dt, ShiftState state)
        {
            var bag = state.bags[ShiftState.LivingBag];
            if (bag.owner == -2)
            {
                if (observed) cargo.Stop();
                observed = false;
                return;
            }
            bool held = bag.owner >= 0;
            cargo.transform.position = bag.pos + Vector3.up * (held ? 1.07f : .31f);
            bool calming = state.calming > .15f;
            if (!observed)
                nextStir = .65f;
            else if (state.bursts > bursts)
            {
                cargo.Stop();
                cargo.pitch = 1;
                cargo.PlayOneShot(bank.escape, .94f);
                ring[ShiftState.LivingBag] = .86f; // Leave room for the first crack.
                nextStir = 2.8f;
            }
            else if (held && (carrier >= 0 && carrier != bag.owner || temper - state.temper > .05f))
            {
                cargo.Stop();
                cargo.pitch = 1;
                cargo.PlayOneShot(bank.sigh, .62f);
                nextStir = 1.56f;
            }
            else if (calming && !soothing)
            {
                cargo.PlayOneShot(bank.shuffle, .4f);
                nextStir = 1.37f;
            }
            else if (held && carrier < 0)
                nextStir = .31f;
            else if ((nextStir -= dt) <= 0 && bag.ring <= 0)
            {
                float strain = held ? state.temper : 0;
                cargo.pitch = .87f + strain * .51f;
                cargo.PlayOneShot(bank.stir, held ? .4f + .55f * strain : .30f);
                nextStir = held ? Lerp(2.26f, .62f, strain) : 5.3f;
            }
            observed = true;
            carrier = bag.owner;
            bursts = state.bursts;
            temper = state.temper;
            soothing = calming;
        }
    }
}
