#if DEPOT_TEST
using System;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Framing and service book tests run separately from the traversal checks.
    public sealed partial class DepotGame
    {
        void CheckTimes()
        {
            if (service.BranchCount != 0 || service.Recommendation != Contract.Harbour)
                throw new Exception("Recommendation after the depot");
            var demo = new ShiftState { phase = Phase.Won, contract = Contract.Harbour, elapsed = 79.125f };
            service.Close(demo);
            if (!service.NewRecord || service.Best(demo.contract, false) != 7913 || service.OpenedLetter)
                throw new Exception("First record");
            demo.elapsed = 91;
            service.Close(demo);
            if (service.NewRecord || service.Best(demo.contract, false) != 7913) throw new Exception("Slower record");
            demo.elapsed = 46.5f;
            service.Close(demo);
            if (!service.NewRecord || service.Best(demo.contract, false) != 4650) throw new Exception("Improved record");
            demo.elapsed = 12;
            demo.leftBehind = 1;
            service.Close(demo);
            if (service.NewRecord || service.Best(demo.contract, false) != 4650) throw new Exception("Missed train record");
            demo.leftBehind = 0;
            demo.express = true;
            demo.elapsed = 63;
            service.Close(demo);
            if (!service.NewRecord || service.Best(demo.contract, false) != 4650 ||
                service.Best(demo.contract, true) != 6300 || service.Next(demo.contract) != Contract.Cinema)
                throw new Exception("Express records must be separate");
            demo.contract = Contract.Cinema;
            demo.express = false;
            service.Close(demo);
            if (service.Count != 3 || service.BranchCount != 2 || service.EndingCount != 2)
                throw new Exception("Stamp masks interfered");
            Debug.Log("DEPOT_TIMES_OK");
        }

        int postcard;
        Intent FrameBranch(float elapsed)
        {
            if (elapsed < .75f || elapsed < nextReport) return default;
            if (stage == 6)
            {
                Debug.Log("DEPOT_BRANCH_ART_OK");
                Application.Quit();
                return default;
            }
            Contract job = stage < 3 ? Contract.Harbour : Contract.Cinema;
            if (world == null || world.contract != job)
            {
                SelectOrder(job);
                StartShift(job == Contract.Harbour ? 6 : 8);
                Back();
                nextReport = elapsed + .45f;
                return default;
            }
            postcard = stage++;
            Snapshot(job + "-" + postcard % 3);
            nextReport = elapsed + .45f;
            return default;
        }

        void SetBranchCamera()
        {
            void Take(int room, Vector3 pos, Vector3 target, float fov)
            {
                eye.transform.position = Center(room) + pos;
                eye.transform.LookAt(Center(room) + target);
                eye.fieldOfView = fov;
            }
            switch (postcard)
            {
                case 0: Take(4, new Vector3(-.78f,1.56f,-1.12f), new Vector3(-7.6f,1.83f,1.24f), 53); break;
                case 1: Take(4, new Vector3(1.43f,1.15f,-2.67f), new Vector3(-1.5f,.95f,.6f), 51); break;
                case 2: Take(4, new Vector3(.81f,1.28f,-2.13f), new Vector3(-6.2f,1.76f,1.1f), 43); break;
                case 3: Take(8, new Vector3(.4f,1.67f,-.39f), new Vector3(-6.3f,1.91f,-.56f), 43); break;
                case 4: Take(8, new Vector3(.81f,1.49f,-1.22f), new Vector3(-5.3f,1.95f,.25f), 46); break;
                case 5: Take(15, new Vector3(2.28f,1.53f,-1.84f), new Vector3(0,1.23f,0), 54); break;
            }
            station.Tick(0, eye.transform.position, world);
        }
    }
}
#endif
