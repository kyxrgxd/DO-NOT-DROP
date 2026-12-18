#if DEPOT_TEST
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Test build only. Drives the same Intent as keyboard input, no writes into Shift.
    public sealed partial class DepotGame
    {
        string mode;
        bool campaign;
        float start, nextReport;
        int stage, marks, expectedTeam;
        bool requestDraw, arrival, progressed, deskSeen, arrivalGlass, firstSighting;
        float pickedUpAt;
        readonly Queue<Vector3> tour=new Queue<Vector3>();

        partial void PrepareProbe()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-depotCheck");
            if (i<0 || i+1>=args.Length) return;
            mode=args[i+1];
            campaign = mode == "campaign";
            if (campaign) mode = "solo";
            if (mode!="solo" && mode!="host" && mode!="guest" && mode!="noise" && mode!="pages" && mode!="call" && mode!="living" && mode!="line" && mode!="art" && mode!="films" && mode!="home" && mode!="loop" && mode!="express" && mode!="ticket" &&
                mode is not ("pier" or "cinema" or "pairhost" or "pairguest" or "branchart" or "cover" or "banner")) return;
            expectedTeam=Array.IndexOf(args,"-fourPlayers")>=0 ? 15 : 3;
            probing=true;
            eye.targetTexture=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            eye.targetTexture.Create();
            AudioListener.volume=0;
            Application.targetFrameRate=60;
            readProbe=CheckFrame;
            start=Time.realtimeSinceStartup;
        }

        void Snapshot(string id)
        {
            requestDraw=true;
            string label=campaign ? "campaign-" + mode : expectedTeam==15 ? mode+slot : mode;
            string file=Path.Combine(Application.dataPath,"..",label+"-"+id+".png");
            StartCoroutine(Capture(file));
            Debug.Log("CHECK " + mode+" "+id+" / "+Time.frameCount);
        }

        void LateUpdate()
        {
            if (!requestDraw) return;
            requestDraw=false;
            if (mode == "ticket") SetTicketCamera();
            if (mode == "branchart") SetBranchCamera();
            eye.Render();
            if (mode != "art" && mode != "ticket" && mode != "branchart") PaintFrame();
        }

        System.Collections.IEnumerator Capture(string path)
        {
            yield return new WaitForEndOfFrame();
            var old=RenderTexture.active;
            var src=eye.targetTexture;
            RenderTexture.active=src;
            var screen=new Texture2D(src.width,src.height,TextureFormat.RGB24,false);
            screen.ReadPixels(new Rect(0,0,src.width,src.height),0,0);
            screen.Apply();
            RenderTexture.active=old;
            File.WriteAllBytes(path,screen.EncodeToPNG());
            Destroy(screen);
        }

        void Go(int a,int b)
        {
            var queue=new Queue<int>();
            var prev=new Dictionary<int,int> { [a]=-1 };
            int[] sides={4,1,-4,-1};
            queue.Enqueue(a);
            while (queue.Count>0)
            {
                int cur=queue.Dequeue();
                if (cur==b) break;
                for (int j=0;j<4;j++)
                {
                    if ((world.doors[cur]&(1<<j))==0 || prev.ContainsKey(cur+sides[j])) continue;
                    queue.Enqueue(cur+sides[j]);
                    prev[cur+sides[j]]=cur;
                }
            }
            var rev=new Stack<int>();
            while (b!=a) { rev.Push(b); b=prev[b]; }
            foreach (var room in rev) tour.Enqueue(Center(room));
        }

        void CheckRecords()
        {
            var shift = new Shift(7, contract: Contract.Call);
            shift.Join(0);
            var state = shift.State;
            var worker = state.crew[0];
            notes.Start(state);
            var pose = eye.transform;
            pose.SetPositionAndRotation(worker.pos+Vector3.up*1.62f,Quaternion.identity);
            state.monsters[1].pos=worker.pos+Vector3.forward*3;
            state.monsters[0].pos=worker.pos+Vector3.back;
            notes.Observe(state,worker,eye,.14f);
            notes.Close(Phase.Playing);
            if (notes.Count!=0) throw new Exception("Premature unlock");
            notes.Close(Phase.Won);
            if (notes.Records!=2) throw new Exception("Dossier must require an on-screen sighting");
            notes.Start(state);
            notes.Close(Phase.Lost);
            if (notes.Published!=0 || notes.Records!=2) throw new Exception("Dossier lost between shifts");
            foreach (Contract job in Enum.GetValues(typeof(Contract)))
            {
                var demo = new Shift(7, contract: job);
                demo.Join(0);
                var s = demo.State;
                notes.Start(s);
                foreach(var monster in s.monsters) monster.pos = s.crew[0].pos + Vector3.forward * 3;
                notes.Observe(s,s.crew[0],eye,.14f);
                notes.Close(Phase.Lost);
            }
            if (notes.Records != (1 << PassengerRules.Count) - 1 || notes.Count != PassengerRules.Count) throw new Exception("Missing visitor ID");
            Debug.Log("DEPOT_RECORDS_OK " + notes.Count);
        }

        Intent ContinueCampaign(string next)
        {
            if (!service.Done(world.contract) || service.Count != Mathf.Min(3, (int)world.contract + 1) ||
                service.Next(world.contract) != world.contract + 1)
                throw new Exception("Campaign did not advance");
            mode = next;
            choosingNext = true;
            SelectOrder(service.Next(world.contract));
            start = Time.realtimeSinceStartup;
            stage = marks = recoveries = 0;
            trackedBag = -1;
            nextReport = 0;
            tour.Clear();
            return default;
        }

        Intent CheckFrame()
        {
            float elapsed=Time.realtimeSinceStartup-start;
            if (elapsed>155 || !string.IsNullOrEmpty(error))
            {
                Debug.LogError("CHECK incomplete "+stage+" "+error);
                Application.Quit(2);
                return default;
            }
            if (mode is "cover" or "banner")
            {
                if (stage == 0 && elapsed > 1.65f) { Snapshot("title"); stage++; }
                if (elapsed > 2.8f) { Debug.Log("DEPOT_TITLE_OK"); Application.Quit(); }
                return default;
            }
            if (mode == "branchart") return FrameBranch(elapsed);
            if (mode is "pier" or "cinema" or "pairhost" or "pairguest") return BranchCheck(elapsed);
            if (mode is "home" or "loop" or "express" or "ticket") return FinaleCheck(elapsed);
            if (mode=="call" || mode=="living") return CheckOrder(elapsed);
            if (mode=="art") return FrameLocations(elapsed);
            if (mode=="films")
            {
                if (stage == 3 * screen.RouteCount)
                {
                    if (page == Page.Playing)
                    {
                        Debug.Log("DEPOT_FILMS_OK");
                        Application.Quit();
                    }
                    return default;
                }
                Contract job = (Contract)(stage / 3);
                if (world == null || world.contract != job)
                {
                    if (page == Page.Intro) return default;
                    SelectOrder(job);
                    StartShift(9);
                    return default;
                }
                int shot = stage % 3;
                if (page != Page.Intro) throw new Exception("Missing film shot " + stage);
                if (IntroLength - introClock > (shot == 0 ? 2.03f : shot == 1 ? 4.3f : 7.7f))
                {
                    Snapshot(job + "-" + (shot + 1));
                    stage++;
                }
                return default;
            }
            if (mode=="line") return CheckLine();
            if (mode=="pages")
            {
                if (stage==0 && elapsed>.7f) { page=Page.Settings; Snapshot("settings"); stage++; }
                else if (stage==1 && elapsed>1.3f) { page=Page.Archive; Snapshot("bureau"); stage++; }
                else if (stage==2 && elapsed>1.9f)
                {
                    if (notes.Records!=0) throw new Exception("Archive not empty");
                    CheckRecords();
                    screen.selectedCase = 1;
                    Snapshot("portrait");
                    stage++;
                }
                else if (stage==3 && elapsed>2.6f)
                {
                    CheckStamps();
                    screen.selectedCase = -2;
                    Snapshot("letter");
                    stage++;
                }
                else if (stage==4 && elapsed>3.1f)
                {
                    page=Page.Orders;
                    SelectOrder(Contract.Baggage);
                    Snapshot("stamps");
                    stage++;
                }
                else if (stage==5 && elapsed>3.6f)
                {
                    page=Page.Brief;
                    Snapshot("brief");
                    stage++;
                }
                else if (stage >= 6 && stage < 9 && elapsed > 4.2f + .5f*(stage-6))
                {
                    page = Page.Archive;
                    screen.selectedCase = stage-4;
                    Snapshot("record"+screen.selectedCase);
                    stage++;
                }
                else if (stage==9 && elapsed>6)
                {
                    page = Page.Settings;
                    screen.settingsTab = 1;
                    Snapshot("camera");
                    stage++;
                }
                else if (stage==10 && elapsed>6.5f)
                {
                    screen.settingsTab = 2;
                    Snapshot("game");
                    stage++;
                }
                else if (stage==11 && elapsed>7)
                {
                    page=Page.Archive;
                    screen.selectedCase = PassengerRules.Lamplighter;
                    Snapshot("record5");
                    stage++;
                }
                else if (stage==12 && elapsed>7.5f)
                {
                    page=Page.Orders;
                    SelectOrder(Contract.Return);
                    Snapshot("depot");
                    stage++;
                }
                else if (stage==13 && elapsed>8)
                {
                    CheckEndings();
                    SelectOrder(Contract.Return, true);
                    Snapshot("express");
                    stage++;
                }
                else if (stage==14 && elapsed>8.5f)
                {
                    page=Page.Archive;
                    screen.selectedCase=-3;
                    Snapshot("ends");
                    stage++;
                }
                else if (stage >= 15 && stage < 17 && elapsed > 9 + (stage-15)*.6f)
                {
                    page = Page.Archive;
                    screen.selectedCase = stage - 9;
                    Snapshot("record" + screen.selectedCase);
                    stage++;
                }
                else if (stage >= 17 && stage < 19 && elapsed > 10.2f + (stage-17)*.6f)
                {
                    page = Page.Orders;
                    SelectOrder(stage == 17 ? Contract.Harbour : Contract.Cinema);
                    Snapshot(selected.ToString());
                    stage++;
                }
                else if (stage == 19 && elapsed > 11.5f)
                {
                    CheckTimes();
                    page = Page.Archive;
                    screen.selectedCase = -4;
                    Snapshot("times");
                    stage++;
                }
                else if (stage==20 && elapsed>12.2f)
                {
                    Debug.Log("DEPOT_ARCHIVE_OK");
                    Application.Quit();
                }
                return default;
            }
            if (mode=="noise" && stage>=6)
            {
                if (stage==6 && elapsed>.6f)
                {
                    if (!notes.Listed(0)) throw new Exception("Listener missing from archive");
                    ToTitle();
                    page=Page.Archive;
                    screen.selectedCase=0;
                    Snapshot("archive");
                    stage=7;
                }
                else if (stage==7 && elapsed>1.6f) Application.Quit();
                return default;
            }
            if (stage==0 && elapsed>.8f)
            {
                if (mode=="solo") Snapshot("menu");
                stage=1;
            }
            if (stage==1 && elapsed>1.6f)
            {
                stage=2;
                if (mode=="host") { SelectOrder(Contract.Call); HostRoom(); }
                else if (mode=="guest") { address="127.0.0.1"; JoinRoom(); }
                else StartShift(mode == "solo" ? 19 : 7);
            }
            if (stage==2 && Team==expectedTeam && world==null && Offered==Contract.Call && !arrival)
            {
                if (OrderSeconds!=rules.callSeconds || OrderQuota!=rules.callQuota) throw new Exception("Offer mismatch");
                arrival=true;
                Snapshot("lobby");
                nextReport=elapsed+1.3f;
            }
            if (stage==2 && mode=="host" && Team==expectedTeam && world==null && arrival && elapsed>=nextReport) StartShift(6);
            if (world==null) return default;
            if (stage>=7 && (mode=="host" || mode=="guest")) return FinishLanOrder(elapsed);
            if (page==Page.Intro)
            {
                if (world.seconds!=rules.Duration(world.contract)) throw new Exception("Shift clock ran during arrival");
                if (!arrival && mode=="solo" && world.intro<5.6f) { Snapshot("intro"); arrival=true; }
                return default;
            }
            if (stage==2)
            {
                stage=3; start=Time.realtimeSinceStartup;
                Debug.Log("CHECK seed "+world.seed+" team "+Team+" slot "+slot);
                return default;
            }
            if (stage==3 && elapsed>.4f)
            {
                Snapshot("start");
                stage=4;
            }
            if (stage==4 && elapsed>1.2f)
            {
                if (notes.Rooms!=1 || notes.Exits!=18) throw new Exception("Spawn map revealed extra rooms");
                showMap=true;
                Snapshot("map");
                stage=5;
            }
            if (stage<5 || elapsed<1.6f) return default;
            showMap=false;
            if (mode=="noise")
            {
                var worker=world.crew[0];
                if (world.phase==Phase.Lost)
                {
                    if (stage==5)
                    {
                        Snapshot("lost"); stage=6; start=Time.realtimeSinceStartup;
                        Debug.Log("DEPOT_LOSS_OK");
                    }
                    else Application.Quit();
                    return default;
                }
                if (notes.Records!=0) throw new Exception("Archive published before loss");
                if (worker.pos.z<Size-.1f) return new Intent { forward=1 };
                var to=world.monsters[0].pos-worker.pos;
                yaw=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
                pitch=10;
                if (to.magnitude<3.6f && marks==0) { Snapshot("encounter"); marks=1; }
                return new Intent { honk=true, yaw=yaw, pitch=pitch };
            }
            if (mode!="solo")
            {
                if (stage==5 && elapsed>4)
                {
                    Snapshot("crew"); stage=6;
                }
                if (world.contract==Contract.Call && world.answered && world.delivered==1 && Team==expectedTeam && elapsed>7 && stage==6 && arrival)
                {
                    Snapshot("delivered"); stage=7; start=Time.realtimeSinceStartup;
                    Debug.Log("DEPOT_LAN_OK "+mode+" delivery shared");
                    return default;
                }
                if (slot!=1 || world.delivered>0) return new Intent { catchHeld = slot == 3 };
                var worker=world.crew[slot];
                if (worker.carrying<0)
                    return new Intent { strafe=Mathf.Clamp(-worker.pos.x*1.6f,-1,1),
                        forward=worker.pos.z<Size-1.6f?1:0,use=worker.pos.z>=Size-1.6f };
                if (!world.answered)
                {
                    Vector3 delta=ApproachPhone(4)-worker.pos;
                    return new Intent { strafe=Mathf.Clamp(delta.x*3,-1,1), forward=Mathf.Clamp(delta.z*3,-1,1),
                        use=LinePhones.Near(worker.pos,4) };
                }
                return new Intent { strafe=Mathf.Clamp(-worker.pos.x*2,-1,1),forward=worker.pos.z>-.98f?-1:0,use=worker.pos.z<=-.98f };
            }
            if (stage==5)
            {
                for (int i=0;i<3;i++)
                {
                    int r=Room(world.bags[i].pos);
                    tour.Enqueue(Center(0));
                    Go(0,r);
                    tour.Enqueue(Vector3.positiveInfinity);
                    Go(r,0);
                    tour.Enqueue(Desk+Vector3.forward*1.5f);
                    tour.Enqueue(Vector3.positiveInfinity);
                }
                stage=6;
            }
            if (stage==6)
            {
                var p=world.crew[0];
                if (elapsed>nextReport)
                {
                    nextReport = elapsed+5;
                    Debug.Log($"TOUR {p.pos} {p.carrying} / {world.delivered} / {tour.Count} / {(tour.Count>0?tour.Peek():Vector3.zero)}");
                }
                if (!firstSighting && p.pos.z > Size - 2.9f && p.carrying < 0)
                {
                    firstSighting = true;
                    Snapshot("sighting");
                }
                if (!deskSeen && p.carrying==0 && p.pos.z<1.6f)
                {
                    deskSeen=true;
                    Snapshot("desk");
                }
                if (p.carrying>=0 && !progressed)
                {
                    if (!notes.Visited(4) || (notes.Exits & (1<<4))!=0 || notes.Rooms!=17)
                        throw new Exception("Discovery progression");
                    progressed=true;
                    showMap=true;
                    Snapshot("explore");
                    Debug.Log("DEPOT_MAP_OK "+notes.Rooms+" / "+notes.Exits);
                    return default;
                }
                if (p.carrying>=0 && marks==0 && p.pos.z<Size-1.3f)
                {
                    Snapshot("carry");
                    marks++;
                }
                if (p.carrying == GlassBag && pickedUpAt == 0) pickedUpAt = elapsed;
                if (p.carrying == GlassBag && elapsed - pickedUpAt > .4f && !arrivalGlass)
                {
                    arrivalGlass = true;
                    Snapshot("glass");
                }
                if (marks==1 && world.delivered==1 && Room(p.pos)!=0)
                {
                    Snapshot("hall"); marks++;
                }
                if (world.phase==Phase.Lost) { Debug.LogError("CHECK lost"); Application.Quit(3); }
                if (Reclaim(p, out var recover)) return recover;
                if (tour.Count==0)
                {
                    if (world.phase==Phase.Won)
                    {
                        Snapshot("train");
                        Debug.Log("DEPOT_SOLO_OK " + world.delivered);
                        stage=7; start=Time.realtimeSinceStartup;
                        return default;
                    }
                    return new Intent {use=true};
                }
                var goal=tour.Peek();
                if (float.IsInfinity(goal.x)) { tour.Dequeue(); return new Intent {use=true,yaw=yaw}; }
                var delta=goal-p.pos;
                if (delta.magnitude<.21f) { tour.Dequeue(); return new Intent {yaw=yaw}; }
                yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                return new Intent { forward=Mathf.Min(1,delta.magnitude*2), yaw=yaw };
            }
            if (stage==7 && elapsed>4.65f && marks<3)
            {
                Snapshot("won");
                marks=3;
            }
            if (stage==7 && elapsed>5.3f)
            {
                if (campaign) return ContinueCampaign("call");
                StartShift(40);
                stage=8;
            }
            if (stage==8 && elapsed>6 && world.delivered==0 && world.phase==Phase.Playing)
            {
                Debug.Log("DEPOT_RESTART_OK"); Application.Quit();
            }
            return default;
        }
    }
}
#endif
