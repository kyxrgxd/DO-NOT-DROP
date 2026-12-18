#if DEPOT_TEST
using System;
using System.Net;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class DepotGame
    {
        // The guest handles hall 04 and delivers the first bag. The host then collects
        // the second one and dials. Every participant must see the win and the next job.
        Intent FinishLanOrder(float elapsed)
        {
            if (stage == 7)
            {
                if (mode == "host") { PlanOrder(1); readCode = true; }
                stage++;
            }
            if (stage == 8)
            {
                if (page == Page.Playing)
                {
                    // Slot 4 waits across the threshold until the driver sounds the last call.
                    if (expectedTeam == 15 && slot == 3)
                    {
                        if (world.lastCall > 0 && !firstSighting)
                        {
                            Snapshot("whistle");
                            Debug.Log("DEPOT_LAST_CALL_OK remote clock " + world.lastCall);
                            firstSighting = true;
                        }
                        float goal = firstSighting ? 1 : Size * .5f + .7f;
                        return new Intent { forward = Mathf.Clamp(goal - world.crew[slot].pos.z, -1, 1) };
                    }
                    if (mode == "host" && world.lastCall <= 0) return FollowOrder(elapsed);
                    return default;
                }
                if (expectedTeam == 15 && slot == 3 && !firstSighting) throw new Exception("Last call not visible");
                if (page != Page.Result || world.phase != Phase.Won || !world.connected ||
                    !service.Done(Contract.Call) || service.Count != 1 || Team != expectedTeam)
                    throw new Exception("Missing LAN result");
                Debug.Log($"DEPOT_TEAM_WIN_OK slot {slot} / {world.entered} / stamps {service.Count}");
                Back();
                Snapshot("result");
                stage++;
                start = Time.realtimeSinceStartup;
                return default;
            }
            if (stage == 9 && mode == "host" && world.contract == Contract.Call && elapsed > 1.8f)
            {
                SelectOrder(Contract.Living);
                StartShift(26);
            }
            if (stage == 9 && world.contract == Contract.Living && page == Page.Playing)
            {
                if (world.delivered != 0 || world.answered || world.connected || service.Count != 1 || Team != expectedTeam)
                    throw new Exception("Second round did not reset");
                Snapshot("living");
                Debug.Log($"DEPOT_TEAM_RESTART_OK slot {slot} / {world.contract}");
                stage++;
                start = Time.realtimeSinceStartup;
                return default;
            }
            if (stage == 10 && elapsed > 2 && !Client && world.contract == Contract.Living)
            {
                SelectOrder(Contract.Return);
                StartShift(9);
            }
            if (stage >= 10 && world.contract == Contract.Return && page != Page.Intro)
                return TeamFinale(elapsed);
            return default;
        }

        LanRoom testHost, testClient;
        Shift testShift;
        bool sentLine;
        int linePackets;
        readonly Intent[] testKeys = new Intent[4];

        // Socket test with preset starting positions. In particular the 3 digits arrive before a single host tick.
        Intent CheckLine()
        {
            if (stage == 0)
            {
                testHost = new LanRoom();
                testHost.VoiceReceived = (source, bytes, offset) =>
                {
                    if (source != 1 || bytes[offset + 1] != 33) throw new Exception("Unwanted phone delivery");
                    linePackets++;
                };
                testClient = new LanRoom();
                int port = testHost.Open(IPAddress.Loopback, 0);
                testHost.Offer(Contract.Call, 420, 2);
                testClient.Connect("127.0.0.1", port);
                stage++;
            }
            testClient.ClientTick(new Intent { soothe = stage == 5, catchHeld = stage >= 7, yaw = stage >= 7 ? 180 : 0 });
            if (testClient.Error != null) throw new Exception(testClient.Error);
            var view = testClient.Snapshot;
            if (stage == 1 && testClient.Offered == Contract.Call && testClient.MySlot == 1)
            {
                testHost.NewRound();
                testShift = new Shift(9, 420, 2, Contract.Call);
                testShift.Join(0);
                testShift.Join(1);
                testShift.State.crew[0].pos = ApproachPhone(4);
                testShift.State.crew[1].pos = ApproachPhone(testShift.State.receiverRoom);
                testKeys[0].use = true;
                stage++;
            }
            else if (stage == 2 && view != null && view.answered)
            {
                if (view.crew[1].knowsCode || !view.crew[0].knowsCode) throw new Exception("Shared note");
                if (!sentLine)
                {
                    if (Vector3.Distance(view.crew[0].pos, view.crew[1].pos) <= VoicePcm.Range)
                        throw new Exception("Expected phones beyond ordinary speech");
                    var testPcm = new byte[VoicePcm.Bytes];
                    for (int i = 1; i < testPcm.Length; i += 4) testPcm[i] = 22;
                    testClient.SendVoice(view, testPcm);
                    testPcm[1] = 33;
                    testClient.SendVoice(view, testPcm, true);
                    sentLine = true;
                }
                if (linePackets == 1)
                {
                    Debug.Log("DEPOT_HANDSET_OK remote voice only while pressing V");
                    SendDigits(view);
                    stage++;
                }
            }
            else if (stage == 3 && view.connected)
            {
                if (view.entered != view.code || view.alarm > 0) throw new Exception("Keypad order");
                testHost.Offer(Contract.Living, 450, 2);
                testHost.NewRound();
                testShift = new Shift(9, 450, 2, Contract.Living);
                testShift.Join(0);
                testShift.Join(1);
                testShift.State.crew[1].pos = Vector3.zero;
                testShift.State.crew[0].pos = Vector3.forward;
                testShift.State.bags[LivingBag].pos = Vector3.zero;
                stage++;
            }
            else if (stage == 4 && view.contract == Contract.Living)
            {
                testClient.ClientTick(new Intent { use = true });
                stage++;
            }
            else if (stage == 5 && view.calming > .5f) progressed = true;
            else if (stage == 5 && progressed && view.calming < .15f && view.temper < .05f)
            {
                testClient.ClientTick(new Intent { use = true });
                stage++;
            }
            else if (stage == 6 && view.crew[0].carrying == LivingBag)
            {
                if (view.lastCarrier != 0 || view.temper > .05f || view.bursts != 0) throw new Exception("Handoff");
                Debug.Log("DEPOT_LINE_OK shared keypad, second round, soothe and transfer");
                testHost.Offer(Contract.Baggage, 360, 4);
                testHost.NewRound();
                testShift = new Shift(27);
                testShift.Join(0);
                testShift.Join(1);
                testShift.State.crew[0].pos = Vector3.zero;
                testShift.State.crew[1].pos = Vector3.forward * 3.35f;
                testShift.State.crew[0].carrying = GlassBag;
                testShift.State.bags[GlassBag].owner = 0;
                stage++;
            }
            else if (stage == 7 && view.contract == Contract.Baggage && view.crew[1].catching)
            {
                testKeys[0].drop = true;
                stage++;
            }
            else if (stage == 8 && view.caught == 1)
            {
                if (view.crew[1].carrying != GlassBag || view.bags[GlassBag].cracked || view.cracked != 0)
                    throw new Exception("Glass failed to transfer");
                Debug.Log("DEPOT_CATCH_OK guest caught intact glass on third round");
                testClient.Dispose();
                testHost.Dispose();
                Application.Quit();
                return default;
            }
            testHost.ReceiveHost(testShift, testKeys);
            testShift?.Tick(1f / 60, testKeys);
            testKeys[0].drop = testKeys[0].use = testKeys[1].use = false;
            testHost.SendHost(testShift);
            return default;
        }

        void SendDigits(ShiftState view)
        {
            for (int divisor = 100; divisor >= 1; divisor /= 10)
                testClient.ClientTick(new Intent { digit = view.code / divisor % 10 });
        }
    }
}
#endif
