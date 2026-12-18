using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace Depot
{
    // One TCP stream per worker on a trusted LAN. No external account or relay.
    // Delivery, damage and departure live in Shift. Speech travels outside the JSON.
    internal sealed class LanRoom : IDisposable
    {
        public const int Port = 27441;
        const int Revision = 7001;
        readonly Queue<int>[] keypad = { null, new Queue<int>(3), new Queue<int>(3), new Queue<int>(3) };
        public Contract Offered { get; private set; }
        public bool Express { get; private set; }
        public int OfferSeconds { get; private set; }
        public int OfferQuota { get; private set; }

        public void Offer(Contract job, int duration, int quota, bool express = false)
        {
            if (!Host) return;
            Offered = job;
            Express = express;
            OfferSeconds = duration;
            OfferQuota = quota;
            sendAt = 0;
        }

        readonly LanPeer[] peers = new LanPeer[4];
        TcpListener listener;
        TcpClient connecting;
        Task attempt;
        float deadline, sendAt;
        int sequence;
        Intent pending;
        public bool Host { get; private set; }
        public string Addresses { get; private set; }
        public int MySlot { get; private set; } = -1;
        public int Mask { get; private set; }
        public int Round { get; private set; }
        public ShiftState Snapshot { get; private set; }
        public string Error { get; private set; }
        // Consume synchronously. The bytes belong to the socket's receive buffer.
        public Action<int, byte[], int> VoiceReceived;

        [Serializable]
        sealed class Command
        {
            public int revision, round;
            public Intent input;
        }
        [Serializable]
        sealed class Frame
        {
            public int revision, round, slot, mask, duration, quota;
            public Contract offered;
            public bool express;
            public ShiftState state;
        }

        public void Open() => Open(IPAddress.Any, Port);

        internal int Open(IPAddress bind, int port)
        {
            listener = new TcpListener(bind, port);
            listener.Start(4);
            Host = true;
            Mask = 1;
            MySlot = 0;
            Addresses = "";
            if (bind.Equals(IPAddress.Any))
                foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                    if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                        Addresses += (Addresses == "" ? "" : "    /    ") + ip;
            if (Addresses == "") Addresses = "127.0.0.1";
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }

        public void Connect(string address, int port = Port)
        {
            if (!IPAddress.TryParse(address.Trim(), out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
                throw new FormatException();
            connecting = new TcpClient(AddressFamily.InterNetwork);
            attempt = connecting.ConnectAsync(ip, port);
            deadline = Time.realtimeSinceStartup + 8;
        }

        public void NewRound()
        {
            Round = ++sequence;
            for (int i = 1; i < 4; i++) keypad[i].Clear();
            foreach (var peer in peers) if (peer != null) peer.voiceUntil = 0;
            sendAt = 0;
        }

        const int ViaPhone = 4;

        public void SendVoice(ShiftState world, byte[] pcm, bool useLine = false)
        {
            if (Round == 0 || MySlot < 0 || world?.phase != Phase.Playing) return;
            bool line = useLine && LinePhones.AtPhone(world, world.crew[MySlot]);
            if (Host) Relay(world, MySlot, pcm, 0, line);
            else peers[0]?.SendVoice(Round, MySlot | (line ? ViaPhone : 0), pcm, 0);
        }

        void Relay(ShiftState world, int from, byte[] pcm, int offset, bool line)
        {
            var speaker = world.crew[from];
            for (int i = 0; i < 4; i++)
            {
                var target = world.crew[i];
                if (i == from || !target.active) continue;
                if ((target.pos - speaker.pos).sqrMagnitude > VoicePcm.Range * VoicePcm.Range &&
                    !(line && LinePhones.Linked(world, speaker, target))) continue;
                if (i == 0) VoiceReceived?.Invoke(from, pcm, offset);
                else peers[i]?.SendVoice(Round, from, pcm, offset);
            }
        }

        public void ReceiveHost(Shift sim, Intent[] inputs)
        {
            if (listener.Pending())
            {
                var socket = listener.AcceptTcpClient();
                int free = 1;
                while (free < 4 && peers[free] != null) free++;
                if (free == 4 || (sim != null && sim.State.phase != Phase.Playing)) socket.Close();
                else peers[free] = new LanPeer(socket, 1024);
            }
            for (int i = 1; i < 4; i++)
            {
                var link = peers[i];
                if (link == null) continue;
                bool alive = link.Poll(json =>
                {
                    var cmd = JsonUtility.FromJson<Command>(json);
                    if (cmd == null || cmd.revision != Revision || !Valid(cmd.input)) return false;
                    if (!link.ready)
                    {
                        link.ready = true;
                        Mask |= 1 << i;
                        sim?.Join(i);
                        inputs[i] = default;
                        sendAt = 0;
                    }
                    if (cmd.round == Round)
                    {
                        // Several presses can arrive in one host frame. Deliver them in TCP order.
                        if (cmd.input.digit != 0 && keypad[i].Count < 6 && sim?.State.contract == Contract.Call &&
                            sim.State.answered && !sim.State.connected && sim.State.phase == Phase.Playing &&
                            LinePhones.Near(sim.State.crew[i].pos, sim.State.receiverRoom))
                            keypad[i].Enqueue(cmd.input.digit);
                        Merge(ref inputs[i], cmd.input);
                    }
                    return true;
                }, (round, from, pcm, offset) =>
                {
                    if (!link.ready || (from & ~ViaPhone) != i) return false;
                    float now = Time.realtimeSinceStartup;
                    if (round != Round || sim?.State.phase != Phase.Playing || sim.State.intro > 0 || !link.AcceptVoice(now)) return true;
                    var worker = sim.State.crew[i];
                    if (!worker.active || worker.down > 0) return true;
                    float level = VoicePcm.Level(pcm, offset);
                    if (level <= 0) return true;
                    link.voice = level;
                    link.voiceUntil = now + .09f;
                    Relay(sim.State, i, pcm, offset, (from & ViaPhone) != 0);
                    return true;
                });
                inputs[i].digit = keypad[i].Count == 0 ? 0 : keypad[i].Dequeue();
                // Never trust a client's JSON loudness. Only accepted PCM can make noise.
                inputs[i].voice = Time.realtimeSinceStartup < link.voiceUntil ? link.voice : 0;
                float silent = Time.realtimeSinceStartup - link.Seen;
                if (silent > .4f) inputs[i] = new Intent { yaw = inputs[i].yaw, pitch = inputs[i].pitch };
                if (!alive || (!link.ready && silent > 4)) Detach(i, sim);
            }
        }

        void Detach(int i, Shift sim)
        {
            if (peers[i].ready)
            {
                Mask &= ~(1 << i);
                sim?.Leave(i);
            }
            keypad[i].Clear();
            peers[i].Dispose();
            peers[i] = null;
        }

        public void SendHost(Shift sim)
        {
            float now = Time.realtimeSinceStartup;
            if (now < sendAt) return;
            sendAt = now + (sim == null ? .2f : .042f);
            for (int i = 1; i < 4; i++)
                if (peers[i] != null && peers[i].ready &&
                    !peers[i].Send(new Frame
                    {
                        revision = Revision, slot = i, round = Round, mask = Mask, state = sim?.State,
                        offered = Offered, express = Express, duration = OfferSeconds, quota = OfferQuota
                    }))
                    Detach(i, sim);
        }

        public void ClientTick(Intent input)
        {
            float now = Time.realtimeSinceStartup;
            if (attempt != null)
            {
                if (!attempt.IsCompleted && now < deadline) return;
                if (attempt.Status != TaskStatus.RanToCompletion)
                {
                    _ = attempt.Exception;
                    Error = "Нет связи. Проверьте адрес и убедитесь, что смена открыта.";
                    return;
                }
                peers[0] = new LanPeer(connecting, 16384);
                connecting = null;
                attempt = null;
            }
            var link = peers[0];
            Merge(ref pending, input);
            if (now >= sendAt || pending.use || pending.drop || pending.flash || pending.honk || pending.digit != 0)
            {
                if (!link.Send(new Command { revision = Revision, round = Round, input = pending }))
                    Error = "Хост отключился.";
                pending = default;
                sendAt = now + (MySlot < 0 ? .2f : .025f);
            }
            if (!link.Poll(ReadFrame, ReadVoice))
                Error = MySlot < 0 ? "Нет свободных мест или версии игры различаются." : "Связь с хостом потеряна.";
        }

        bool ReadVoice(int round, int from, byte[] pcm, int offset)
        {
            if (from >= 4 || from == MySlot) return false;
            if (round == Round && Snapshot?.phase == Phase.Playing && Snapshot.crew[from].active)
                VoiceReceived?.Invoke(from, pcm, offset);
            return true;
        }

        bool ReadFrame(string json)
        {
            var f = JsonUtility.FromJson<Frame>(json);
            if (f == null || f.revision != Revision || f.slot < 1 || f.slot >= 4) return false;
            if ((uint)f.offered > (uint)Contract.Cinema) return false;
            Offered = f.offered;
            Express = f.express;
            OfferSeconds = Mathf.Clamp(f.duration, 30, 1800);
            OfferQuota = Mathf.Clamp(f.quota, 1, 6);
            var s = f.state;
            if (f.round != 0 && !ValidSnapshot(s, f.slot)) return false;
            MySlot = f.slot;
            Round = f.round;
            Mask = f.mask;
            // JsonUtility materializes empty nested objects in the lobby's round-zero frame.
            Snapshot = Round == 0 ? null : s;
            return true;
        }

        internal static bool ValidSnapshot(ShiftState s, int slot)
        {
            if (s == null || (uint)slot >= 4 || s.crew?.Length != 4 || s.bags?.Length != ShiftState.BagCount ||
                s.doors?.Length != 16 || s.monsters?.Length != 2 || s.target < 1 || s.target > ShiftState.BagCount ||
                (uint)s.phase > (uint)Phase.Lost || !(s.seconds >= 0 && s.seconds <= 1800)) return false;
            foreach (var mate in s.crew)
                if (mate == null || mate.carrying < -1 || mate.carrying >= ShiftState.BagCount) return false;
            if (!s.crew[slot].active) return false;
            foreach (var bag in s.bags)
                if (bag == null || bag.owner < -2 || bag.owner >= s.crew.Length) return false;
            foreach (var visitor in s.monsters) if (visitor == null) return false;
            return s.contract switch
            {
                Contract.Baggage or Contract.Living => true,
                Contract.Call => s.receiverRoom is 3 or 12 or 15 && (uint)s.digits <= 3,
                Contract.Return => s.junction is 6 or 9 && (uint)s.signals <= 3,
                Contract.Harbour => s.sluice is 3 or 12 && s.destinations?.Length == 2 && (uint)s.sailing <= 3 &&
                    (uint)(s.destinations[0] + 1) <= 16 && (uint)(s.destinations[1] + 1) <= 16,
                Contract.Cinema => s.screens?.Length == 2 && s.development?.Length == 2 &&
                    s.screens[0] is 3 or 6 or 9 or 12 && s.screens[1] is 3 or 6 or 9 or 12 && s.screens[0] != s.screens[1] &&
                    s.exposure >= 0 && s.exposure <= 1 && s.development[0] >= 0 && s.development[0] <= 1 &&
                    s.development[1] >= 0 && s.development[1] <= 1,
                _ => false
            };
        }

        static bool Valid(Intent input) =>
            Mathf.Abs(input.yaw) <= 3600 && Mathf.Abs(input.pitch) <= 90 &&
            Mathf.Abs(input.forward) <= 1 && Mathf.Abs(input.strafe) <= 1 &&
            (uint)input.digit <= 4 && input.voice >= 0 && input.voice <= 1;

        static void Merge(ref Intent old, Intent current)
        {
            current.use |= old.use;
            current.honk |= old.honk;
            current.drop |= old.drop;
            current.flash |= old.flash;
            old = current;
        }

        public void Dispose()
        {
            VoiceReceived = null;
            listener?.Stop();
            connecting?.Close();
            foreach (var peer in peers) peer?.Dispose();
        }
    }
}
