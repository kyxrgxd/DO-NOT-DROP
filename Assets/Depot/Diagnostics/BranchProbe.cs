#if DEPOT_TEST
using System;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Commands only. In a crew the first player dispatches the train, the three
    // others operate the sluice and relay the mint boat to the platform.
    public sealed partial class DepotGame
    {
        float pressedAt;
        bool branchCinema;
        Intent BranchCheck(float clock)
        {
            bool online = mode is "pairhost" or "pairguest";
            showMap = false;
            if (stage == 0)
            {
                if (clock < .8f) return default;
                branchCinema = mode == "cinema";
                if (online && mode == "pairguest") JoinRoom();
                else
                {
                    SelectOrder(branchCinema ? Contract.Cinema : Contract.Harbour);
                    if (online) HostRoom();
                    else if (!campaign) page = Page.Orders;
                }
                stage++;
                return default;
            }
            if (stage == 1)
            {
                if (online && (Team != expectedTeam || Client && link.MySlot < 0)) return default;
                if (marks == 0)
                {
                    Snapshot("tickets");
                    marks++;
                    nextReport=clock+1.4f;
                    return default;
                }
                if (!Client && clock > nextReport) StartShift(branchCinema ? 8 : 6);
                if (world == null || world.contract != (branchCinema ? Contract.Cinema : Contract.Harbour)) return default;
                stage++;
            }
            if (world == null) return default;
            if (stage == 2)
            {
                if (page == Page.Intro)
                {
                    if (!Client && (!online || introClock < 7)) Back();
                    return default;
                }
                if (page != Page.Playing || world.Load != 0 || world.target != 2 || world.sluiceOpen ||
                    world.projecting || !LanRoom.ValidSnapshot(world,slot))
                    throw new Exception("Invalid branch start");
                PrepareBranch(online);
                stage++;
                Snapshot("entry");
            }
            if (stage == 3 && page == Page.Playing)
            {
                if (clock >= nextReport)
                {
                    nextReport = clock + 4;
                    Debug.Log($"ROUTE {world.contract} slot={slot} at={world.crew[slot].pos} load={world.Load} steps={tour.Count} hp={world.crew[slot].hp} tide={world.tide:F1} wheel={world.sluiceOpen} reel={world.projecting}");
                }
                return BranchWalk(online,clock);
            }
            if (stage == 3 && page == Page.Result)
            {
                if (!world.Boarded(slot) || world.Load != 2 || world.leftBehind != 0 || !service.Done(world.contract) ||
                    service.Best(world.contract,false) <= 0 || !service.NewRecord ||
                    (branchCinema ? !world.projecting || world.bursts != 0 : !world.sluiceOpen))
                {
                    Debug.LogError($"CHECK lost {world.contract} / {world.result} / {world.bursts}");
                    Application.Quit(3);
                    return default;
                }
                Debug.Log($"DEPOT_BRANCH_OK {world.contract} slot {slot} / {world.elapsed:0.00}s / hp {world.crew[slot].hp} / team {Team}");
                Back();
                Snapshot(world.contract + "-receipt");
                nextReport = clock + (Client ? .75f : 2);
                stage++;
            }
            if (stage == 4 && clock > nextReport)
            {
                if (campaign && !branchCinema) return ContinueCampaign("cinema");
                if (online && !branchCinema)
                {
                    branchCinema = true;
                    if (!Client)
                    {
                        SelectOrder(Contract.Cinema);
                        StartShift(8);
                    }
                    stage++;
                    return default;
                }
                if (campaign)
                {
                    if (service.Count != 3 || service.EndingCount != 1 || service.BranchCount != 2)
                        throw new Exception("Missing campaign result");
                    Debug.Log($"DEPOT_CAMPAIGN_OK stamps {service.Count} / endings {service.EndingCount} / river {service.BranchCount}");
                }
                if (online) Debug.Log("DEPOT_BRANCH_TEAM_OK " + slot);
                Application.Quit();
            }
            if (stage == 5 && world.contract == Contract.Cinema) stage = 2;
            return default;
        }

        void PrepareBranch(bool online)
        {
            tour.Clear();
            marks = 0;
            pressedAt = nextReport = -10;
            trackedBag = -1;
            tour.Enqueue(Center(0));
            if (!branchCinema)
            {
                if (!online || slot == 0) tour.Enqueue(DialPoint);
                if (!online || slot == 1) { Go(0,world.sluice); tour.Enqueue(ActionPoint); }
                if (!online || slot == 2) { Go(online ? 0 : world.sluice,9); tour.Enqueue(DialPoint); }
                if (!online || slot == 3) { Go(online ? 0 : 9,5); tour.Enqueue(DialPoint); }
                if (!online || slot != 0) Go(!online ? 5 : slot == 1 ? world.sluice : slot == 2 ? 9 : 5,0);
                if (slot == 0) tour.Enqueue(DialPoint);
            }
            else if (slot == 0)
            {
                Go(0,4); tour.Enqueue(ActionPoint);
                Go(4,15); tour.Enqueue(ActionPoint);
                int from = 15;
                if (!online)
                    foreach (var target in world.screens)
                    {
                        Go(from,target); tour.Enqueue(DialPoint);
                        from = target;
                    }
                Go(from,0);
            }
            else if (slot == 1 || slot == 2)
            {
                int target = world.screens[slot-1];
                Go(0,target); tour.Enqueue(DialPoint); Go(target,0);
            }
            if (slot == 0) tour.Enqueue(Desk+Vector3.forward*1.5f);
        }

        Intent BranchWalk(bool online, float t)
        {
            var p = world.crew[slot];
            var key = new Intent { yaw=yaw };
            int room = Room(p.pos);
            if (marks == 0 && world.elapsed > .48f) { showMap=true; Snapshot(world.contract+"-map"); marks++; }
            if (!branchCinema)
            {
                if (marks == 1 && world.sluiceOpen) { Snapshot("wheel"); marks++; }
                if (marks == 2 && world.tide < -1) { Snapshot("surge"); marks++; }
            }
            else
            {
                if (marks == 1 && p.carrying == 0) { Snapshot("reel"); marks++; }
                if (marks == 2 && world.projecting) { showMap=true; Snapshot("screens"); marks++; }
                if (marks == 3 && world.Load > 0) { Snapshot("projected"); marks++; }
                if (slot == 0 && Reclaim(p,out var recover)) return recover;
                if (p.lamp != world.projecting && t > pressedAt + .65f)
                {
                    key.flash = true;
                    pressedAt = t;
                }
            }
            if (tour.Count == 0)
            {
                if (slot == 0 && world.ReadyToLeave && Array.TrueForAll(world.crew,m=>!m.active||OnPlatform(m)))
                    key.use = true;
                return key;
            }
            var goal = tour.Peek();
            if (float.IsPositiveInfinity(goal.x))
            {
                bool done = !branchCinema ? world.sluiceOpen : room == 4 ? p.carrying == 0 : world.projecting;
                if (!done) key.use = true;
                else if (branchCinema || world.tide > 3.1f) tour.Dequeue();
                return key;
            }
            if (float.IsNegativeInfinity(goal.x))
            {
                if (branchCinema)
                {
                    int id = Array.IndexOf(world.screens,room);
                    key.yaw = yaw = room == 6 ? 180 : 0;
                    key.pitch = pitch = -9;
                    if (id >= 0 && world.development[id] >= 1)
                    {
                        tour.Dequeue();
                        Snapshot("frame" + id);
                        pitch = 0;
                    }
                    return key;
                }
                // The relay leader stays at 00. Its final whistle targets the
                // mint boat even if the first boat is still approaching.
                int which = room == 0 && tour.Count > 2 ? 0 : 1;
                var duck = world.bags[which];
                int hall = Room(duck.pos);
                if (duck.owner == -2 || world.destinations[which] == room || hall == room ||
                    (which == 1 && room != 0 && notes.Hops(hall,0) < notes.Hops(room,0)))
                {
                    tour.Dequeue();
                    return key;
                }
                if (which == 1 && room==0 && !world.sluiceOpen || notes.Hops(hall,room)>2) return key;
                if (t > pressedAt+2.06f) { key.honk=true; pressedAt=t; }
                return key;
            }
            var delta = goal-p.pos;
            if (delta.magnitude < (Client ? .34f : .133f)) tour.Dequeue();
            else
            {
                key.yaw = yaw = Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                key.forward = Mathf.Min(1,delta.magnitude*(Client ? 1.65f : 5));
            }
            return key;
        }
    }
}
#endif
