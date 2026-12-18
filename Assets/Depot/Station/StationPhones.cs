using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        enum Signal { Idle, Ring, Error, Connected }

        sealed class Phone
        {
            public Light spill;
            public Transform hammer;
            public MeshFilter lamp;
            public readonly MeshFilter[] drums = new MeshFilter[3];
            public Transform[] keys;
            public int number = -1;
            public Signal lens;
        }

        Phone caller, receiver;
        Mesh[] signals, numerals;
        const float Readout = 1.511f;
        const float KeyHeight = 1.248f;
        static float KeyX(int key) => .111f + (key - 1.5f) * .112f;
        static float DrumX(int slot) => .111f + (slot - 1) * .125f;

        void UpdatePhones(float dt, ShiftState state)
        {
            // Two short rings, then a pause. Only the end waiting for the player rings.
            float t = Mathf.Repeat(age + .24f, 2.34f);
            float pulse = Mathf.SmoothStep(1, 0, Mathf.Min(Mathf.Abs(t - .24f), Mathf.Abs(t - .81f)) / .25f);
            Signal active = state.connected ? Signal.Connected : state.alarm > 0 ? Signal.Error : Signal.Ring;
            UpdateLine(caller, state.answered && !state.connected ? Signal.Idle : active, pulse,
                state.answered ? state.code : 0, state.answered ? 3 : 0);
            UpdateLine(receiver, state.answered ? active : Signal.Idle, pulse, state.entered, state.digits);
            foreach (var key in receiver.keys)
                if (key.localPosition.z > 0)
                    key.localPosition = Vector3.MoveTowards(key.localPosition, Vector3.zero, .134f * dt);
        }

        void UpdateLine(Phone phone, Signal signal, float pulse, int number, int count)
        {
            bool ringing = signal == Signal.Ring;
            var lens = ringing && pulse < .32f ? Signal.Idle : signal;
            if (phone.lens != lens)
            {
                phone.lens = lens;
                phone.lamp.sharedMesh = signals[(int)lens];
                phone.spill.color = new Paint(signal == Signal.Error ? 0xff3519 :
                    signal == Signal.Connected ? 0x55ffb1 : 0xffbe75).pigment;
            }
            phone.spill.intensity = ringing ? .56f + pulse * 1.25f : signal == Signal.Idle ? .35f : 1.18f;
            phone.hammer.localPosition = Vector3.right * (ringing ? .029f * pulse * Mathf.Sin(age * 56) : 0);

            if (phone.number == number) return;
            phone.number = number;
            for (int i = phone.drums.Length - 1; i >= 0; --i)
            {
                int digit = i < count ? number % 10 : 0;
                if (digit < 0 || digit >= numerals.Length) digit = 0;
                if (phone.keys != null && digit != 0 && i == count - 1)
                    phone.keys[digit - 1].localPosition = Vector3.forward * .022f;
                phone.drums[i].sharedMesh = numerals[digit];
                if (i < count) number /= 10;
            }
        }

        // The small movable parts share immutable mesh variants across both handsets.
        void PhoneInserts(StationMesh m)
        {
            numerals = new Mesh[5];
            for (int i = 0; i < numerals.Length; ++i)
            {
                m.Label(i == 0 ? Steel : Amber, i == 0 ? "-" : i.ToString(), 0, 0, 0, .098f);
                numerals[i] = Keep(m.Make($"Number drum {i}"));
            }
            signals = new Mesh[4];
            for (int i = 0; i < signals.Length; ++i)
            {
                var signal = (Signal)i;
                Paint glass = signal switch
                {
                    Signal.Connected => Mint,
                    Signal.Error => Paint.Neon(0xff2914, 3.2f),
                    Signal.Ring => Amber,
                    _ => new Paint(0x825c40)
                };
                m.Disc(glass, 0, 2.016f, -.146f, .076f, .054f, 24);
                for (int side = -1; side <= 1; side += 2)
                    m.Box(glass, side * .465f, 2.318f, -.106f, .028f, .247f, .148f);
                if (signal == Signal.Error)
                {
                    m.Panel(Black, 0, 2.016f, -.175f, .104f, .024f, 45);
                    m.Panel(Black, 0, 2.016f, -.176f, .104f, .024f, -45);
                }
                if (signal == Signal.Connected)
                {
                    m.Panel(Black, -.022f, 2.002f, -.175f, .056f, .022f, -45);
                    m.Panel(Black, .014f, 2.018f, -.176f, .096f, .022f, 55);
                }
                signals[i] = Keep(m.Make($"Line {signal}"));
            }
        }

        void Telephone(StationMesh m, Transform hall, int room)
        {
            if (signals == null) PhoneInserts(m);
            var phone = new Phone();
            bool keypad = room != LinePhones.CallerRoom;
            if (keypad) receiver = phone;
            else caller = phone;

            var site = LinePhones.Position(room) - ShiftState.Center(room);
            var panel = Child(hall, $"Telephone {room:00}", site);
            // StationMesh lettering faces -Z. LinePhones reports the outward normal.
            panel.localRotation = Quaternion.AngleAxis(LinePhones.Yaw(room) + 180, Vector3.up);
            TelephoneSign(m, room);
            TelephoneCase(m, keypad);
            Handset(m);
            Mount(panel, "Enamel & Bakelite", Keep(m.Make($"Telephone {room:00}")));
            phone.spill = Bulb(panel, new Vector3(.21f, 1.89f, -.92f), 0xffbe75, 1, 3.1f);
            phone.lamp = Mount(panel, "Line lamp", signals[0]);
            m.Cylinder(Brass, new Vector3(0, 1.674f, -.166f), new Vector3(0, 1.807f, -.166f), .008f, .008f, 8);
            m.Disc(Iron, 0, 1.81f, -.165f, .025f, .039f, 12);
            phone.hammer = Mount(panel, "Bell hammer", Keep(m.Make("Bell hammer"))).transform;
            for (int i = 0; i < phone.drums.Length; ++i)
                phone.drums[i] = Mount(panel, $"Drum {i + 1}", numerals[0], new Vector3(DrumX(i), Readout, -.166f));

            if (!keypad) return;
            phone.keys = new Transform[4];
            for (int i = 0; i < phone.keys.Length; ++i)
            {
                float x = KeyX(i);
                m.Disc(Brass, x, KeyHeight, -.19f, .049f, .061f);
                m.Disc(Paper, x, KeyHeight, -.223f, .043f, .012f);
                m.Label(Black, (i + 1).ToString(), x, KeyHeight, -.231f, .061f);
                phone.keys[i] = Mount(panel, $"Key {i + 1}", Keep(m.Make($"Key {i + 1}"))).transform;
            }
        }

        static void TelephoneSign(StationMesh m, int room)
        {
            // Twinned feeds run all the way up to the ceiling.
            float top = Ceiling(room, false);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .284f;
                var foot = new Vector3(x, 1.86f, -.048f);
                m.Cylinder(Iron, foot, new Vector3(x, top, foot.z), .025f, .025f, 8);
                for (float y = 2.76f; y < top; y += 1.15f)
                    m.Box(Brass, x, y, -.043f, .103f, .041f, .086f);
            }

            const float cy = 2.318f;
            m.Box(Iron, 0, cy, -.104f, .907f, .379f, .208f);
            m.Box(Brass, 0, cy, -.209f, .878f, .356f, .012f);
            m.Panel(Black, 0, cy, -.217f, .85f, .33f);
            m.Panel(Brass, 0, cy, -.219f, .009f, .27f);
            m.Label(Paper, room.ToString("00"), .211f, cy, -.22f, .221f);
            // A cream receiver silhouette on a black transit sign.
            m.Panel(Paper, -.213f, cy + .051f, -.22f, .165f, .059f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -.213f + side * .116f;
                m.Panel(Paper, x, cy + .024f, -.221f, .116f, .06f, -side * 32);
                m.Panel(Paper, x + side * .011f, cy - .042f, -.222f, .091f, .071f, side * 13);
            }
            m.Box(Iron, 0, 2.014f, -.046f, .195f, .25f, .092f);
            m.Disc(Brass, 0, 2.016f, -.11f, .094f, .062f, 24);
        }

        static void TelephoneCase(StationMesh m, bool keypad)
        {
            var shell = new Paint(keypad ? 0x138579 : 0xde4626, 1);
            m.Box(Black, 0, 1.439f, -.033f, .826f, .963f, .066f);
            m.Box(Brass, 0, 1.439f, -.071f, .797f, .941f, .018f);
            m.Box(shell, 0, 1.439f, -.102f, .773f, .914f, .063f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                // Two pressed brass gongs with raised crowns and slotted screws.
                float x = sign * .167f;
                m.Disc(Iron, x, 1.766f, -.158f, .119f, .058f, 28);
                m.Cylinder(Brass, new Vector3(x, 1.766f, -.188f), new Vector3(x, 1.766f, -.239f), .117f, .089f, 28);
                m.Disc(Brass, x, 1.766f, -.243f, .076f, .014f, 24);
                m.Disc(Iron, x, 1.766f, -.251f, .021f, .016f, 12);
                m.Panel(Steel, x, 1.766f, -.261f, .023f, .005f, sign * 36);
                for (int v = -1; v <= 1; v += 2)
                    m.Disc(Brass, .352f * sign, 1.439f + .419f * v, -.137f, .014f, .016f, 8);
            }
            m.Box(Brass, .111f, Readout, -.143f, .424f, .184f, .027f);
            m.Panel(Black, .111f, Readout, -.159f, .4f, .159f);
            for (int i = 0; i < 3; ++i)
                m.Panel(Iron, DrumX(i), Readout, -.161f, .105f, .137f);
            if (keypad)
            {
                m.Box(Iron, .111f, KeyHeight, -.149f, .482f, .168f, .049f);
                for (int i = 0; i < 4; ++i)
                    m.Disc(Black, KeyX(i), KeyHeight, -.173f, .054f, .015f);
                for (int i = -2; i <= 2; ++i)
                    m.Panel(Black, .111f + i * .065f, 1.077f, -.137f, .042f, .053f, -24);
            }
            else
            {
                m.Disc(Brass, .111f, 1.201f, -.147f, .162f, .038f, 32);
                m.Disc(Black, .111f, 1.201f, -.168f, .142f, .017f, 32);
                for (int i = -4; i <= 4; ++i)
                    m.Box(Brass, .111f, 1.201f + i * .029f, -.178f,
                        .29f * Mathf.Sqrt(1 - i * i * .04f), .014f, .017f);
                m.Disc(Brass, .111f, 1.201f, -.189f, .047f, .013f);
                m.Panel(Black, .111f, 1.201f, -.197f, .035f, .007f, -30);
            }
        }

        static void Handset(StationMesh m)
        {
            const float x = -.247f;
            const float y = 1.317f;
            var bakelite = new Paint(0x1c2028, 1);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float cap = y + .222f * sign;
                var middle = new Vector3(x, y, -.266f);
                var neck = new Vector3(x, y + .144f * sign, -.254f);
                var elbow = new Vector3(x, cap, -.228f);
                m.Cylinder(bakelite, middle, neck, .032f, .038f);
                m.Cylinder(bakelite, neck - Vector3.up * (.009f * sign), elbow, .038f, .053f);
                m.Cylinder(bakelite, elbow + Vector3.back * .047f, elbow + Vector3.forward * .054f, .056f, .09f, 20);
                m.Disc(Brass, x, cap, -.175f, .091f, .019f);
                m.Disc(bakelite, x, cap, -.151f, .086f, .031f);
                m.Disc(Iron, x, cap, -.277f, .043f, .017f);
                for (int k = -1; k <= 1; ++k)
                    m.Panel(Black, x, cap + .014f * k, -.288f, .043f, .006f);
                m.Box(Brass, x + sign * .051f, y + .119f, -.182f, .022f, .032f, .117f);
            }
            m.Box(Brass, x, y + .119f, -.234f, .122f, .028f, .019f);
            // Wind the cord around a hanging U. The neck and plug stay uncoiled.
            var prev = new Vector3(x, 1.058f, -.223f);
            const int turns = 24;
            const int steps = turns * 8;
            for (int i = 0; i <= steps; ++i)
            {
                float t = (float)i / steps;
                float a = Mathf.PI * t;
                float phase = a * 2 * turns;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                var curve = new Vector3(x + .181f * (1 - c), 1.006f - .54f * s - .10f * t, -.223f + .131f * t);
                var across = new Vector3(.54f * c, .181f * s, 0).normalized;
                var next = curve + .016f * (across * Mathf.Sin(phase) + Vector3.forward * Mathf.Cos(phase));
                var join = (next - prev).normalized * .002f;
                m.Cylinder(bakelite, prev - join, next + join, .006f, .006f, 6);
                prev = next;
            }
            m.Cylinder(Brass, prev, new Vector3(.115f, .997f, -.076f), .015f, .024f, 8);
        }
    }
}
