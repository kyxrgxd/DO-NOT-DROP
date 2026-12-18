#if DEPOT_TEST
using System;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Test builds only. Both complete routes use the same inputs as a player.
    public sealed partial class DepotGame
    {
        static Vector3 ApproachPhone(int room) =>
            LinePhones.Position(room) + Quaternion.Euler(0, LinePhones.Yaw(room), 0) * Vector3.forward * 1.45f;

        void CheckStamps()
        {
            var result = new ShiftState { phase = Phase.Lost };
            service.Close(result);
            if (service.Count != 0) throw new Exception("Stamped on defeat");
            result.phase = Phase.Won;
            result.leftBehind = 2;
            service.Close(result, 1);
            if (service.Count != 0) throw new Exception("Stamped after missing train");
            result.leftBehind = 0;
            for (int i = 0; i < 3; i++)
            {
                result.contract = (Contract)i;
                service.Close(result);
                if (!service.NewStamp || service.OpenedLetter != (i == 2)) throw new Exception("Letter gate");
                service.Close(result);
                if (service.Count != i + 1 || service.NewStamp) throw new Exception("Duplicate stamp");
            }
            Debug.Log("DEPOT_STAMPS_OK");
        }

        static readonly Vector3 ActionPoint = Vector3.positiveInfinity;
        static readonly Vector3 DialPoint = Vector3.negativeInfinity;
        bool soothed, readCode;
        int trackedBag = -1;
        int recoveries;

        // A hit drops the parcel at the worker's feet. A normal E can recover it.
        bool Reclaim(Worker worker, out Intent intent)
        {
            intent = new Intent { yaw = yaw, pitch = pitch };
            if (worker.carrying >= 0)
            {
                trackedBag = worker.carrying;
                return false;
            }
            if (trackedBag < 0) return false;
            var bag = world.bags[trackedBag];
            if (bag.owner == -2) { trackedBag = -1; return false; }
            if (worker.down > 0 || bag.owner != -1 || (worker.pos - bag.pos).sqrMagnitude > 4) return false;
            if (++recoveries > 24)
            {
                Debug.LogError("CHECK could not reclaim lost cargo");
                Application.Quit(2);
                return true;
            }
            Debug.Log("CHECK recovering dropped baggage " + trackedBag);
            intent.use = true;
            return true;
        }

        void PlanOrder(int first = 0)
        {
            for (int i = first; i < 2; i++)
            {
                int index = mode == "living" && i == 1 ? LivingBag : i;
                int hall = Room(world.bags[index].pos);
                tour.Enqueue(Center(0));
                Go(0, hall);
                tour.Enqueue(ActionPoint);
                if (i == 0 && mode == "call")
                {
                    tour.Enqueue(ApproachPhone(4));
                    tour.Enqueue(ActionPoint);
                    tour.Enqueue(Center(4));
                }
                Go(hall, 0);
                tour.Enqueue(Desk + Vector3.forward * 1.5f);
                tour.Enqueue(ActionPoint);
            }
            if (world.contract == Contract.Call)
            {
                tour.Enqueue(Center(0));
                Go(0, world.receiverRoom);
                tour.Enqueue(ApproachPhone(world.receiverRoom));
                tour.Enqueue(DialPoint);
                tour.Enqueue(Center(world.receiverRoom));
                Go(world.receiverRoom, 0);
                tour.Enqueue(Desk + Vector3.forward * 1.5f);
            }
        }

        Intent FollowOrder(float elapsed)
        {
            var worker = world.crew[0];
            if (elapsed > nextReport)
            {
                nextReport = elapsed + 5;
                Debug.Log($"ROUTE {worker.pos} {worker.carrying} / {world.delivered} / {tour.Count} / {(tour.Count > 0 ? tour.Peek() : Vector3.zero)}");
            }
            if (Reclaim(worker, out var recover)) return recover;
            var intent = new Intent { yaw = yaw, pitch = pitch, soothe = worker.carrying == LivingBag && world.temper >= .62f };
            if (world.answered && !readCode) { readCode = showMap = true; Snapshot("code"); }
            if (world.calming > .5f && !soothed) { soothed = true; Snapshot("temper"); }
            if (tour.Count == 0)
            {
                if (!world.ReadyToLeave || world.bursts != 0 || (mode == "living" && !soothed))
                {
                    Debug.LogError($"CHECK failed {mode}: load {world.Load}, bursts {world.bursts}, soothed {soothed}");
                    Application.Quit(2);
                    return default;
                }
                intent.use = true;
                return intent;
            }
            Vector3 goal = tour.Peek();
            if (float.IsNegativeInfinity(goal.x))
            {
                if (world.connected) { tour.Dequeue(); Snapshot("connected"); }
                else
                {
                    if (world.digits == 1) Snapshot("pad");
                    intent.digit = world.code / (world.digits == 0 ? 100 : world.digits == 1 ? 10 : 1) % 10;
                }
                return intent;
            }
            if (float.IsPositiveInfinity(goal.x))
            {
                tour.Dequeue();
                intent.use = true;
                return intent;
            }
            Vector3 delta = goal - worker.pos;
            if (delta.magnitude < .135f)
            {
                if (mode == "call" && LinePhones.Near(worker.pos, 4) && !world.answered) Snapshot("phone");
                tour.Dequeue();
                return intent;
            }
            if (mode == "living" && marks == 0 && worker.carrying < 0 && world.bags[LivingBag].owner == -1 &&
                (worker.pos - world.bags[LivingBag].pos).magnitude < 3.1f)
            {
                marks++;
                pitch = 17;
                Snapshot("case");
            }
            else pitch = mode == "call" && Mathf.Abs(delta.x) > .05f ? 5 : 0;
            intent.pitch = pitch;
            intent.yaw = yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            intent.forward = Mathf.Clamp01(delta.magnitude * 6);
            // The host backs away while keeping the second visitor in the torch cone.
            if (mode == "host")
            {
                var toVisitor = world.monsters[1].pos - worker.pos;
                if (toVisitor.sqrMagnitude < 64 && toVisitor.sqrMagnitude > .001f)
                {
                    var direction = toVisitor.normalized;
                    var motion = delta.normalized * intent.forward;
                    intent.yaw = yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                    intent.forward = Vector3.Dot(motion, direction);
                    intent.strafe = Vector3.Dot(motion, Vector3.Cross(Vector3.up, direction));
                }
            }
            return intent;
        }

        Intent CheckOrder(float elapsed)
        {
            showMap = false;
            if (stage == 0 && elapsed > .4f)
            {
                SelectOrder(mode == "call" ? Contract.Call : Contract.Living);
                if (!campaign) page = Page.Orders;
                Snapshot("orders");
                stage++;
            }
            else if (stage == 1 && elapsed > 1)
            {
                StartShift(9);
                stage++;
            }
            else if (page == Page.Intro) Back();
            else if (page == Page.Playing)
            {
                if (stage == 2) { PlanOrder(); stage++; }
                return FollowOrder(elapsed);
            }
            else if (page == Page.Result && stage == 3)
            {
                if (world.phase != Phase.Won || !service.Done(world.contract)) { Debug.LogError("CHECK order lost"); Application.Quit(3); }
                else
                {
                    Debug.Log($"DEPOT_ORDER_OK {world.contract} {world.delivered} {world.code} {world.entered} {world.bursts}");
                    Back();
                    Snapshot("completed");
                    start = Time.realtimeSinceStartup;
                    stage++;
                }
            }
            else if (stage == 4 && elapsed > .6f)
            {
                if (campaign) return ContinueCampaign(mode == "call" ? "living" : "home");
                Application.Quit();
            }
            return default;
        }
    }
}
#endif
