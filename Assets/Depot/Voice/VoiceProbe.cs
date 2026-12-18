#if DEPOT_TEST
using System;
using System.Net;
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // -depotVoiceCheck runs one isolated four-player round on an ephemeral
    // loopback port. No physical input device or active audio driver is needed.
    internal sealed class VoiceProbe : MonoBehaviour
    {
        const int Burst = 5;
        readonly LanRoom host = new LanRoom();
        readonly LanRoom[] peers = { new LanRoom(), new LanRoom(), new LanRoom() };
        readonly Intent[] inputs = new Intent[4];
        readonly VoicePcm tone = new VoicePcm();
        readonly VoiceBuffer mixer = new VoiceBuffer();
        readonly int[,] counts = new int[4,4];
        Shift sim;
        float deadline, expected;
        bool sent, reacted, wrongBytes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-depotVoiceCheck") >= 0)
                new GameObject("Voice check").AddComponent<VoiceProbe>();
        }

        static void Require(bool ok,string detail)
        {
            if (!ok) throw new InvalidOperationException(detail);
        }

        void CheckSignal()
        {
            var input = new float[VoicePcm.Frames];
            Require(tone.Encode(input,1) == 0,"silence");
            for (int i=0;i<input.Length;i++) input[i] = (i%2 == 0 ? -.01f : .01f);
            Require(tone.Encode(input,1) == 0,"hiss");
            tone.Reset();
            for (int i=0;i<input.Length;i++)
            {
                float phase = 2*Mathf.PI*200*i/VoicePcm.Rate;
                input[i] = .105f*Mathf.Sin(phase)+.045f*Mathf.Sin(3*phase)+.028f*Mathf.Sin(5*phase);
            }
            expected = tone.Encode(input,1);
            Require(expected > .4f && expected < 1,"synthetic voice");
            Require(!Hunt(default) && !Hunt(new Intent { forward=1 }) &&
                    !Hunt(new Intent { forward=1 },true),"quiet movement");
            Require(Hunt(new Intent { voice=expected }) && Hunt(new Intent { forward=1,run=true }) &&
                    Hunt(new Intent { honk=true }) && Hunt(new Intent { drop=true },true),"audible events");
            CheckHearingIsolation();
        }

        static void CheckHearingIsolation()
        {
            var loud = new Shift(16);
            var quiet = new Shift(16);
            loud.Join(0);
            loud.Join(1);
            quiet.Join(0);
            var middle = Center(4);
            loud.State.monsters[0].pos = quiet.State.monsters[0].pos = middle;
            loud.State.crew[0].pos = middle+Vector3.right*2;
            loud.State.crew[1].pos = middle-Vector3.right*2;
            var two = new Intent[4];
            two[0].honk = two[1].honk = true;
            loud.Tick(1/60f,two);
            Require(loud.State.monsters[0].hunting && loud.State.monsters[0].pos.x > middle.x,
                "equal sounds should favor the first slot");
            quiet.Tick(1/60f,two); // second shift's worker is still in the safe room
            Require(!quiet.State.monsters[0].hunting,"safe room or previous shift leaked a sound");
            loud.Tick(1/60f,new Intent[4]);
            Require(loud.State.monsters[0].hunting,"a second shift interrupted pursuit");
        }

        static bool Hunt(Intent action,bool loaded=false)
        {
            var round = new Shift(16);
            round.Join(0);
            var state = round.State;
            state.crew[0].pos = Center(4);
            state.monsters[0].pos = Center(4)+Vector3.right*3.3f;
            if (loaded)
            {
                state.crew[0].carrying = 0;
                state.bags[0].owner = 0;
            }
            round.Tick(1/60f,new Intent[] {action,default,default,default});
            return state.monsters[0].hunting;
        }

        void Begin()
        {
            CheckSignal();
            sim = new Shift(16);
            sim.Join(0);
            int port = host.Open(IPAddress.Loopback,0);
            host.NewRound();
            host.VoiceReceived = (from,pcm,offset) => Hear(0,from,pcm,offset);
            foreach (var peer in peers)
            {
                peer.VoiceReceived = (from,pcm,offset) => Hear(peer.MySlot,from,pcm,offset);
                peer.Connect("127.0.0.1",port);
            }
            deadline = Time.realtimeSinceStartup + 10;
        }

        void Hear(int to,int from,byte[] pcm,int offset)
        {
            counts[to,from]++;
            for (int i=0;i<VoicePcm.Bytes;i++) wrongBytes |= pcm[offset+i] != tone.data[i];
            if (to == 2 && from == 1) mixer.Push(pcm,offset);
        }

        void Update()
        {
            try
            {
                if (sim == null) Begin();
                Require(Time.realtimeSinceStartup < deadline,"timeout");
                bool ready = true;
                foreach (var peer in peers)
                {
                    // JSON alone must never activate the listener.
                    peer.ClientTick(new Intent { voice=1,yaw=5 });
                    Require(peer.Error == null,peer.Error);
                    ready &= peer.Round == 1 && peer.Mask == 15;
                }
                host.ReceiveHost(sim,inputs);
                host.SendHost(sim);
                if (!ready || inputs[1].yaw != 5) return;
                if (!sent)
                {
                    Require(inputs[1].voice == 0,"unverified JSON affected simulation");
                    sim.State.crew[1].pos = Center(4);
                    sim.State.crew[3].pos = Center(3);
                    sim.State.monsters[0].pos = Center(4)+Vector3.right*3.3f;
                    var guest = Array.Find(peers,p => p.MySlot == 1);
                    for (int i=0;i<Burst;i++)
                    {
                        guest.SendVoice(guest.Snapshot,tone.data);
                        host.SendVoice(sim.State,tone.data);
                    }
                    sent = true;
                    return;
                }
                if (counts[0,1] > 0 && !reacted)
                {
                    sim.Tick(1/60f,inputs);
                    var p = sim.State.crew[1];
                    Require(p.voice == expected && p.noise == 0 && sim.State.monsters[0].hunting,
                        "delivered speech did not trigger a stationary speaker's listener");
                    reacted = true;
                }
                if (!reacted || inputs[1].voice > 0 || counts[2,1]<Burst || counts[2,0]<Burst || counts[1,0]<Burst) return;
                Require(!wrongBytes,"PCM mismatch");
                for (int to=0;to<4;to++)
                    for (int from=0;from<4;from++)
                        Require(counts[to,from] == (from<=1 && to!=3 && from!=to ? Burst : 0),"range, echo or duplicate");
                var output = new float[VoicePcm.Frames];
                for (int i=0;i<Burst;i++)
                {
                    mixer.Read(output);
                    Require(Array.Exists(output,x => Mathf.Abs(x)>.05f),"mixer output");
                }
                mixer.Read(output);
                Require(Array.TrueForAll(output,x => x == 0),"underflow");
                Debug.Log("DEPOT_VOICE_OK 4 peers / PCM / range / no echo / host authority / ECS hearing");
                Finish(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("DEPOT_VOICE_FAILED " + ex);
                Finish(1);
            }
        }

        void Finish(int code)
        {
            enabled = false;
            foreach (var peer in peers) peer.Dispose();
            host.Dispose();
            Application.Quit(code);
        }
    }
}
#endif
