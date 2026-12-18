#if DEPOT_TEST
using System;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    public sealed partial class DepotGame
    {
        void CheckEndings()
        {
            if (service.Next(Contract.Living) != Contract.Return) throw new Exception("Finale unavailable");
            var s = new ShiftState { contract = Contract.Return, phase = Phase.Won, leftBehind = 1 };
            service.Close(s);
            if (service.EndingCount != 0) throw new Exception("Missed train");
            s.leftBehind = 0;
            service.Close(s);
            if (!service.NewEnding || service.EndingCount != 1) throw new Exception("Loop ending");
            service.Close(s);
            if (service.NewEnding || service.NewStamp) throw new Exception("Duplicate ending");
            s.homebound = s.express = true;
            service.Close(s);
            if (!service.NewExpress || !service.NewEnding || service.EndingCount != 2 || service.Count != 3 ||
                !service.HasLetter || !service.ExpressDone(Contract.Return)) throw new Exception("Express record");
            Debug.Log("DEPOT_ENDINGS_OK");
        }

        // Separate framing probe. The traversal checks below only supply input.
        void SetTicketCamera()
        {
            bool signal = stage == 3;
            var center = Center(signal ? 12 : 15);
            eye.transform.position = center + (signal ? new Vector3(2.31f,1.34f,-2.62f) : new Vector3(-2.20f,.77f,-2.85f));
            eye.transform.LookAt(center + (signal ? Vector3.up * 2.52f : new Vector3(.3f,1.27f,.3f)));
            eye.fieldOfView = signal ? 48 : 52;
            station.Tick(0, eye.transform.position, world);
        }

        Intent FinaleCheck(float elapsed)
        {
            if (stage == 6) { Application.Quit(); return default; }
            if (stage == 0)
            {
                if (elapsed < .7f) return default;
                if (campaign && !service.HasLetter) throw new Exception("Campaign letter missing");
                if (!campaign) CheckStamps();
                if (mode == "express") CheckEndings();
                SelectOrder(Contract.Return, mode == "express");
                StartShift(9);
                if (mode == "ticket") Back();
                stage++;
                return default;
            }
            if (page == Page.Intro) return default;
            if (mode == "ticket")
            {
                if (elapsed > nextReport)
                {
                    if (stage == 3) { Debug.Log("DEPOT_TICKET_OK"); Application.Quit(); return default; }
                    Snapshot(stage == 1 ? "loco" : "signal");
                    nextReport = elapsed + .45f;
                    stage++;
                }
                return default;
            }
            if (stage == 1)
            {
                if (world.express != (mode == "express") || world.target != 1 ||
                    world.seconds != rules.returnSeconds / (world.express ? 2 : 1)) throw new Exception("Final ticket");
                tour.Enqueue(Center(0));
                Go(0, 3);
                tour.Enqueue(ActionPoint);
                Go(3, 12);
                tour.Enqueue(ActionPoint);
                Go(12, 15);
                tour.Enqueue(ActionPoint);
                if (mode == "loop") Go(15, 0);
                else
                {
                    Go(15, world.junction);
                    tour.Enqueue(ActionPoint);
                    Go(world.junction, 0);
                }
                tour.Enqueue(Desk + Vector3.forward * 1.5f);
                tour.Enqueue(ActionPoint);
                stage++;
                Snapshot("start");
            }
            if (page == Page.Playing)
            {
                showMap = false;
                if (marks == 0 && Room(world.crew[0].pos) == 3) { Snapshot("signal"); marks++; }
                if (marks == 1 && world.signals == 3) { showMap = true; Snapshot("diagram"); marks++; }
                if (marks == 2 && world.returning) { Snapshot("carry"); marks++; }
                if (marks == 3 && world.homebound) { Snapshot("switch"); marks++; }
                var intent = FollowOrder(elapsed);
                intent.flash = world.crew[0].lamp;
                return intent;
            }
            if (page != Page.Result || world.phase != Phase.Won || world.homebound != (mode != "loop") ||
                !service.SeenEnding(world.homebound) || world.signals != 3 || !world.returning || !world.ReadyToLeave)
            {
                Debug.LogError($"CHECK lost {mode} / {world.result}");
                Application.Quit(3);
                return default;
            }
            if (stage == 2 && departure > 5.3f) { Snapshot("arrival"); stage++; }
            if (stage == 3 && departure > 9.4f) { Snapshot("ending"); stage++; }
            if (stage == 4 && departure >= 12)
            {
                Snapshot("receipt");
                stage++;
                nextReport = elapsed + .7f;
            }
            if (stage == 5 && elapsed > nextReport)
            {
                Debug.Log($"DEPOT_FINALE_OK {mode} / {world.seconds:0.0} / hp {world.crew[0].hp} / recoveries {recoveries}");
                if (campaign) return ContinueCampaign("pier");
                ToTitle();
                stage++;
            }

            return default;
        }

        Intent TeamFinale(float elapsed)
        {
            if (stage == 10)
            {
                if (world.target != 1 || world.signals != 0 || world.returning || world.homebound ||
                    Offered != Contract.Return || OrderSeconds != rules.returnSeconds || Team != expectedTeam)
                    throw new Exception("Bad LAN finale");
                tour.Clear();
                trackedBag = -1;
                recoveries = 0;
                if (slot == 0)
                {
                    tour.Enqueue(Center(0));
                    Go(0, 3);
                    tour.Enqueue(ActionPoint);
                    Go(3, 15);
                    tour.Enqueue(ActionPoint);
                    Go(15, 0);
                    tour.Enqueue(Desk + Vector3.forward * 1.5f);
                    tour.Enqueue(ActionPoint);
                }
                if (slot == 1)
                {
                    Go(0, 12);
                    tour.Enqueue(ActionPoint);
                    Go(12, world.junction);
                    tour.Enqueue(ActionPoint);
                    Go(world.junction, 0);
                }
                nextReport = elapsed;
                stage++;
            }
            if (page == Page.Result)
            {
                if (stage == 11)
                {
                    if (world.phase != Phase.Won || !world.homebound || !service.SeenEnding(true) || service.Count != 1 ||
                        world.leftBehind != 0 || Team != expectedTeam) throw new Exception("LAN finale did not converge");
                    Debug.Log($"DEPOT_TEAM_FINALE_OK slot {slot} / {world.signals} / {world.junction} / {world.delivered}");
                    Back();
                    Snapshot("home");
                    stage++;
                    nextReport = elapsed + (Client ? 1 : 3);
                }
                if (elapsed > nextReport) Application.Quit();
                return default;
            }
            if (page != Page.Playing || stage != 11 || slot > 1) return default;
            var worker = world.crew[slot];
            var intent = new Intent { flash = worker.lamp, yaw = yaw };
            if (elapsed > nextReport)
            {
                nextReport = elapsed + 4;
                Debug.Log($"DEPOT_SPLIT slot {slot} / {worker.pos} / hp {worker.hp} / {world.signals} / {tour.Count}");
            }
            if (slot == 1 && world.homebound && OnPlatform(worker)) return intent;
            if (slot == 0 && Reclaim(worker, out var recover)) return recover;
            if (tour.Count == 0)
            {
                if (slot == 0 && world.homebound && world.ReadyToLeave && OnPlatform(world.crew[1])) intent.use = true;
                return intent;
            }
            var goal = tour.Peek();
            if (float.IsInfinity(goal.x))
            {
                int room = Room(worker.pos);
                if (room == 15 && world.signals != 3 ||
                    room == world.junction && !world.returning) return intent;
                bool done = room switch
                {
                    3 => (world.signals & 1) != 0,
                    12 => (world.signals & 2) != 0,
                    15 => worker.carrying == 0,
                    0 => world.ReadyToLeave,
                    _ => world.homebound
                };
                if (done) tour.Dequeue();
                else intent.use = true;
                return intent;
            }
            Vector3 delta = goal - worker.pos;
            if (delta.magnitude < .36f) tour.Dequeue();
            else
            {
                intent.yaw = yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                intent.forward = Mathf.Min(1, delta.magnitude * 1.7f);
            }
            return intent;
        }
    }
}
#endif
