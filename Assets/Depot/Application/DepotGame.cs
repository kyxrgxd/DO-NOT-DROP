using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Depot
{
    internal enum Page { Main, Orders, Archive, Brief, Join, Lobby, Settings, Playing, Pause, Result, Intro }

    /// <summary>Scene composition, round transitions and host/client update order.</summary>
    public sealed partial class DepotGame : MonoBehaviour
    {
        [Header("Смена")]
        [SerializeField] internal ShiftSettings rules;
        [SerializeField] internal StationPreview layout;
        [SerializeField] internal Transform stationRoot;
        [SerializeField] internal GameObject fixtures;
        [Header("Камера и звук")]
        [SerializeField] internal Camera eye;
        [SerializeField] internal NightDirection direction;
        [SerializeField] internal Transform soundRoot;
        [SerializeField] internal DepotInterface screen;

        internal ClientOptions options;
        internal Page page, back;
        Transform level, actors;
        internal float departure;
        Station station;
        Cast cast;
        internal DepotSound sound;
        Shift sim;
        internal const float IntroLength = 9f;
        internal ShiftState world;
        NightPlatform platform;
        RoomPrologue prologue;
        internal FieldNotes notes;
        internal ServiceBook service;
        internal Contract selected;
        internal bool choosingNext;
        bool express;
        internal bool Express => Client ? link.Express : express;
        internal float FilmLength => world.contract == Contract.Return && world.Boarded(slot) ? 12 : 4.4f;
        internal Contract Offered => Client ? link.Offered : selected;
        internal int OrderSeconds => Client ? link.OfferSeconds :
            express ? Mathf.Max(30, rules.Duration(selected) / 2) : rules.Duration(selected);
        internal int OrderQuota => Client ? link.OfferQuota : rules.Quota(selected);

        internal void SelectOrder(Contract job, bool fast = false)
        {
            if (Client) return;
            selected = job;
            express = fast && service.Done(job);
            link?.Offer(job, OrderSeconds, OrderQuota, express);
        }
        internal DepotVoice voice;
        internal float introClock;
        internal LanRoom link;
        readonly Intent[] inputs = new Intent[4];
        readonly FirstPersonView view = new FirstPersonView();
        internal int slot;
        int round;
        internal float yaw;
        float pitch;
        internal bool showMap;
        bool needLock;
        internal string address = "127.0.0.1", error = "";
        internal bool AtWork => page == Page.Playing || page == Page.Pause || (page == Page.Settings && back == Page.Pause);
        internal bool Client => link != null && !link.Host;
        internal int Team => link?.Mask ?? 1;

        void Awake()
        {
            layout.Clear();
            layout.ApplyLayout();
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            options = new ClientOptions(rules);
            address = PlayerPrefs.GetString("LastHost", address);
            sound = new DepotSound(soundRoot);
            voice = new DepotVoice(soundRoot);
            ApplyMix();
            screen.Bind(this);
            ToTitle();
            PrepareProbe();
            notes = new FieldNotes(!probing);
            service = new ServiceBook(!probing);
            selected = service.Recommendation;
        }

        internal void ApplyMix()
        {
            if (probing) return;
            if (Application.targetFrameRate != options.frameLimit) Application.targetFrameRate = options.frameLimit;
            AudioListener.volume = options.volume;
            sound.Atmosphere = options.ambience;
            if (options.talkMode == 0) voice.Stop();
        }

        void ClearLevel()
        {
            prologue = null;
            if (!level) return;
            level.gameObject.SetActive(false);
            cast?.Dispose();
            station?.Dispose();
            platform?.Dispose();
            cast = null;
            station = null;
            platform = null;
            Destroy(level.gameObject);
            level = null;
        }

        void LoadLevel(ShiftState state)
        {
            ClearLevel();
            level = new GameObject("Станция   /   " + state.seed).transform;
            level.SetParent(stationRoot, false);
            fixtures.SetActive(true);
            station = new Station(level, state, layout.style);
            actors = new GameObject("Носильщики и пассажиры").transform;
            actors.SetParent(level, false);
            cast = new Cast(actors, eye, state.contract);
            sound.Reset();
        }

        internal void ToTitle(string reason = "")
        {
            voice.Stop();
            link?.Dispose();
            link = null;
            sim = null;
            slot = round = 0;
            error = reason;
            page = Page.Main;
            choosingNext = false;
            express = false;
            if (service != null) selected = service.Recommendation;
            SetCursor(false);
            world = null;
            OpenPlatform();
        }

        void OpenPlatform()
        {
            if (platform != null) return;
            ClearLevel();
            sound.Reset();
            level = new GameObject("Ночной перрон").transform;
            level.SetParent(transform, false);
            fixtures.SetActive(false);
            platform = new NightPlatform(level, eye, direction);
            platform.Tick(0, -1);
        }

        internal void HostRoom()
        {
            try
            {
                link = new LanRoom();
                link.Open();
                SelectOrder(selected);
                page = Page.Lobby;
                error = "";
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
                ToTitle("Не удалось открыть смену. Проверьте, свободен ли порт " + LanRoom.Port + ".");
            }
        }

        internal void JoinRoom()
        {
            try
            {
                link = new LanRoom();
                link.Connect(address);
                if (!probing) PlayerPrefs.SetString("LastHost", address);
                page = Page.Lobby;
                error = "";
            }
            catch (Exception) { ToTitle("Укажите IPv4 компьютера, на котором открыта смена."); }
        }

        internal void StartShift(int seed = 0)
        {
            if (Client) return;
            if (!service.Available(selected) && !probing) return;
            if (seed == 0) seed = rules.lockPreviewSeed ? layout.seed : UnityEngine.Random.Range(10000, 99999);
            bool showArrival = page != Page.Result || world?.contract != selected;
            sim = new Shift(seed, OrderSeconds, OrderQuota, selected, express);
            sim.State.intro = (options.playIntro || probing) && showArrival ? IntroLength : 0;
            for (int i = 0; i < 4; i++) if ((Team & (1 << i)) != 0) sim.Join(i);
            link?.NewRound();
            Array.Clear(inputs, 0, inputs.Length);
            Begin(sim.State);
        }

        void Begin(ShiftState state)
        {
            world = state;
            selected = state.contract;
            choosingNext = false;
            slot = link?.MySlot ?? 0;
            round = link?.Round ?? round + 1;
            if (state.intro > 0)
            {
                if (state.contract == Contract.Baggage) OpenPlatform();
                else
                {
                    LoadLevel(state);
                    prologue = new RoomPrologue(state, level);
                }
                page = Page.Intro;
                introClock = state.intro;
                SetCursor(true);
                return;
            }
            EnterStation();
        }

        void EnterStation()
        {
            if (prologue == null) LoadLevel(world);
            else
            {
                prologue.End();
                prologue = null;
            }
            notes.Start(world);
            yaw = pitch = 0;
            view.Reset(world.crew[slot].pos);
            showMap = false;
            screen.ResetHud();
            departure = 0;
            page = Page.Playing;
            eye.fieldOfView = options.fieldOfView;
            SetCursor(true);
            sound.Chime();
            PlayView(0);
        }

        void SetCursor(bool capture)
        {
            needLock = capture;
            if (probing) return;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        internal void Pause(bool pause)
        {
            if (pause) voice.Stop();
            page = pause ? Page.Pause : Page.Playing;
            SetCursor(!pause);
            showMap = false;
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) voice?.Stop();
            if (!focus && !probing && page == Page.Playing && world != null) Pause(true);
        }

        internal void Back()
        {
            switch (page)
            {
                case Page.Playing: Pause(true); break;
                case Page.Pause: Pause(false); break;
                case Page.Main: break;
                case Page.Orders:
                case Page.Archive: page = Page.Main; break;
                case Page.Result when choosingNext:
                    choosingNext = false;
                    SelectOrder(world.contract, world.express);
                    break;
                case Page.Intro: if (!Client) world.intro = 0; break;
                case Page.Result when world.phase == Phase.Won && departure < FilmLength:
                    departure = FilmLength;
                    if (world.contract == Contract.Return) sound.SkipEnding();
                    break;
                case Page.Settings: options.Save(); page = back; break;
                default: ToTitle(); break;
            }
        }

        Intent ReadInput()
        {
            var k = Keyboard.current;
            if (k != null && (k.escapeKey.wasPressedThisFrame || page == Page.Intro && k.spaceKey.wasPressedThisFrame)) Back();
            if (page != Page.Playing || k == null || !Application.isFocused)
                return new Intent { yaw = yaw, pitch = pitch };
            if (needLock && Cursor.lockState != CursorLockMode.Locked) SetCursor(true);
            var delta = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
            yaw = (yaw + delta.x * options.sensitivity) % 360;
            pitch = Mathf.Clamp(pitch - delta.y * options.sensitivity * (options.invertY ? -1 : 1), -81f, 81f);
            showMap = k.tabKey.isPressed;
            return new Intent
            {
                strafe = k.dKey.ReadValue() - k.aKey.ReadValue(),
                forward = k.wKey.ReadValue() - k.sKey.ReadValue(),
                digit = CallDigit(k),
                soothe = k.rKey.isPressed && !showMap,
                catchHeld = k.spaceKey.isPressed && !showMap,
                run = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed,
                use = k.eKey.wasPressedThisFrame,
                drop = k.gKey.wasPressedThisFrame,
                flash = k.fKey.wasPressedThisFrame,
                honk = k.qKey.wasPressedThisFrame,
                yaw = yaw,
                pitch = pitch
            };
        }

        int CallDigit(Keyboard keys)
        {
            if (showMap || world.contract != Contract.Call || !world.answered || world.connected) return 0;
            if (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame) return 1;
            if (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame) return 2;
            if (keys.digit3Key.wasPressedThisFrame || keys.numpad3Key.wasPressedThisFrame) return 3;
            if (keys.digit4Key.wasPressedThisFrame || keys.numpad4Key.wasPressedThisFrame) return 4;
            return 0;
        }

        void Update()
        {
            var dt = Mathf.Min(.15f, Time.unscaledDeltaTime);
            var intent = probing ? ProbeControls() : ReadInput();
            bool canTalk = !probing && Application.isFocused && page == Page.Playing && world != null &&
                world.phase == Phase.Playing && world.crew[slot].down <= 0;
            intent.voice = voice.Tick(link, world, slot, canTalk, options.talkMode, canTalk && Keyboard.current?.vKey.isPressed == true, options.chatGain);
            if (Client)
            {
                link.ClientTick(intent);
                if (link.Error != null) { ToTitle(link.Error); return; }
                if (link.MySlot >= 0) slot = link.MySlot;
                if (link.Round != round) Begin(link.Snapshot);
                world = link.Snapshot;
            }
            else
            {
                inputs[0] = intent;
                link?.ReceiveHost(sim, inputs);
                if (page == Page.Intro) world.intro = Mathf.Max(0, world.intro - dt);
                else if (sim != null && (page == Page.Playing || link != null))
                    sim.Tick(dt, inputs);
                for (int i = 1; i < 4; i++)
                    inputs[i].use = inputs[i].flash = inputs[i].drop = inputs[i].honk = false;
                link?.SendHost(sim);
            }
            if (world == null)
            {
                platform.Tick(dt, -1);
                if (page == Page.Archive) screen.UpdatePortrait();
            }
            else if (page == Page.Intro && world.intro > 0)
            {
                introClock = Client ? Mathf.Clamp(introClock - dt, world.intro - .07f, world.intro + .07f) : world.intro;
                float progress = Mathf.Clamp01(1 - introClock / IntroLength);
                if (prologue == null) platform.Tick(dt, progress);
                else prologue.Frame(eye, station, cast, progress, dt);
            }
            else
            {
                if (page == Page.Intro) EnterStation();
                if (world.phase != Phase.Playing && page != Page.Result)
                {
                    voice.Stop();
                    notes.Close(world.phase);
                    service.Close(world, slot);
                    page = Page.Result;
                    SetCursor(false);
                    sound.End(world.Boarded(slot), world);
                }
                if (page == Page.Result && world.phase == Phase.Won)
                {
                    if (actors.gameObject.activeSelf) actors.gameObject.SetActive(false);
                    departure = Mathf.Min(FilmLength, departure + dt);
                    if (departure >= 4 && FilmLength > 4.4f)
                        station.Epilogue(eye, world.homebound, departure - 4);
                    else
                    {
                        station.Depart(departure);
                        var position = new Vector3(-1.15f - .12f * departure, 1.52f, -.41f);
                        eye.transform.SetPositionAndRotation(position, Quaternion.Euler(-2, -82 - departure * 2, 0));
                        eye.fieldOfView = 59;
                        station.Tick(dt, position, world);
                    }
                }
                else if (page == Page.Playing || link != null) PlayView(dt);
            }
            sound.Tick(dt, world, slot, world != null && page != Page.Playing && link == null, page == Page.Main);
        }

        void PlayView(float dt)
        {
            var p = world.crew[slot];
            if (view.Tick(eye, options, p, yaw, pitch, dt, Client)) sound.Hit();
            station.Tick(dt, eye.transform.position, world);
            cast.Tick(dt, world, slot);
            if (page == Page.Playing && p.down <= 0) notes.Visit(world, ShiftState.Room(p.pos));
            if (page == Page.Playing && !showMap && (probing || Application.isFocused))
                notes.Observe(world, p, eye, dt);
        }

        void OnDestroy()
        {
            voice?.Dispose();
            link?.Dispose();
            ClearLevel();
            sound?.Dispose();
            if (!probing) SetCursor(false);
            AudioListener.volume = 1;
        }

        // Optional automated player checks are compiled only in a local test build.
        internal bool probing = false;
        partial void PrepareProbe();
        Func<Intent> readProbe = null;
        Intent ProbeControls() => readProbe?.Invoke() ?? default;
    }
}
