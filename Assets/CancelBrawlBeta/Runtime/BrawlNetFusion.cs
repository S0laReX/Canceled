#if FUNADOS_ONLINE
using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace CancelBrawl.Beta
{
    // The plain online structs become Fusion network data (input and replicated state) only in online builds.
    public partial struct NetCommand : INetworkInput { }
    public partial struct NetFighterState : INetworkStruct { }

    /// <summary>
    /// Replicated room and match (Photon Fusion 2, Host mode). The host writes it every tick; clients read it in Render
    /// and hand it to their mirror of the match. One object per session, spawned by the host from Resources.
    /// </summary>
    public sealed class BrawlNetMatch : NetworkBehaviour
    {
        public const string PrefabPath = "Online/BrawlNetMatch";
        public static BrawlNetMatch Instance { get; private set; }

        [Networked] public int Step { get; set; }
        [Networked] public int Phase { get; set; }
        [Networked] public int InRound { get; set; }
        [Networked] public int RoundSerial { get; set; }
        [Networked] public int Arena { get; set; }
        [Networked] public int FighterCount { get; set; }
        [Networked] public float Remaining { get; set; }
        [Networked] public float Countdown { get; set; }
        [Networked, Capacity(BrawlMatch.MaxPlayers)] public NetworkArray<NetFighterState> States => default;
        [Networked, Capacity(BrawlMatch.MaxPlayers)] public NetworkArray<NetCommand> Commands => default;
        [Networked, Capacity(BrawlMatch.MaxPlayers)] public NetworkArray<int> Kinds => default;
        [Networked, Capacity(BrawlMatch.MaxPlayers)] public NetworkArray<int> Characters => default;
        [Networked, Capacity(BrawlMatch.MaxPlayers)] public NetworkArray<int> Skins => default;
        [Networked, Capacity(BrawlMatch.MaxPlayers)] public NetworkArray<PlayerRef> Players => default;

        private BrawlMatch match;
        private readonly NetFighterState[] states = new NetFighterState[BrawlMatch.MaxPlayers];
        private readonly NetCommand[] commands = new NetCommand[BrawlMatch.MaxPlayers];
        private readonly NetSlotKind[] kinds = new NetSlotKind[BrawlMatch.MaxPlayers];
        private readonly int[] characters = new int[BrawlMatch.MaxPlayers], skins = new int[BrawlMatch.MaxPlayers];
        private int seenRound = -1;

        // ───── Host room model: humans in join order (host first), then AI rivals. ─────
        private sealed class Seat { public PlayerRef Player; public int Character, Skin; public bool Bot; }
        private readonly List<Seat> seats = new List<Seat>();
        private readonly PlayerRef[] roundPlayers = new PlayerRef[BrawlMatch.MaxPlayers];
        private readonly byte[] lastToggles = new byte[BrawlMatch.MaxPlayers];
        private readonly bool[] toggleSeen = new bool[BrawlMatch.MaxPlayers];

        public override void Spawned()
        {
            Instance = this;
            match = FindAnyObjectByType<BrawlMatch>();
            if (Object.HasStateAuthority)
            {
                seats.Clear();
                seats.Add(new Seat { Player = Runner.LocalPlayer, Character = match ? match.SelectedCharacter : 0 });
                seats.Add(new Seat { Bot = true, Character = BrawlRoster.Step(seats[0].Character, 1) });
                Arena = match ? match.ArenaIndex : 0;
                Publish();
                BrawlOnline.SetStatus(OnlineStatus.Lobby, "Sala abierta. Esperando jugadores…");
                if (match) match.EnterOnlineRoom(NetRole.Host, 0);
            }
            else
            {
                BrawlOnline.SetStatus(OnlineStatus.Lobby, "Conectado a la sala.");
                if (match) match.EnterOnlineRoom(NetRole.Client, -1);
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState) { if (Instance == this) Instance = null; }

        // ───── Host ─────
        public void HostPlayerJoined(PlayerRef player)
        {
            if (!Object || !Object.HasStateAuthority || player == Runner.LocalPlayer) return;
            int humans = 0; foreach (var s in seats) if (!s.Bot) humans++;
            if (humans >= BrawlMatch.MaxOnlineHumans) return;
            int character = BrawlRoster.Step(seats[0].Character, humans);
            seats.Insert(humans, new Seat { Player = player, Character = character });
            // Never more than five fighters: a new player takes an AI rival's place.
            while (seats.Count > BrawlMatch.MaxPlayers) seats.RemoveAt(seats.Count - 1);
            Publish();
            BrawlOnline.SetStatus(OnlineStatus.Lobby, "Se ha unido un jugador.");
        }

        public void HostPlayerLeft(PlayerRef player)
        {
            if (!Object || !Object.HasStateAuthority) return;
            if (InRound != 0)
                for (int i = 0; i < BrawlMatch.MaxPlayers; i++)
                    if (roundPlayers[i] == player) { roundPlayers[i] = PlayerRef.None; if (match) match.MakeSlotBot(i); }
            seats.RemoveAll(s => !s.Bot && s.Player == player);
            if (InRound == 0) Publish();
            BrawlOnline.SetStatus(BrawlOnline.Status, "Un jugador ha salido de la sala.");
        }

        public void HostChoose(PlayerRef from, int code, int skin)
        {
            int slot = code / 1000, character = code % 1000;
            if (slot < 0 || slot >= seats.Count || InRound != 0) return;
            var seat = seats[slot];
            // Each player changes only their own fighter; the host also sets its AI rivals'.
            if (seat.Bot ? from != Runner.LocalPlayer : seat.Player != from) return;
            seat.Character = ((character % BrawlRoster.Count) + BrawlRoster.Count) % BrawlRoster.Count;
            seat.Skin = BrawlRoster.WrapSkin(seat.Character, skin);
            Publish();
        }

        public void HostSetArena(int arena) { if (InRound == 0 && match) { Arena = Mathf.Clamp(arena, 0, match.ArenaCount - 1); Publish(); } }

        public void HostSetBots(int bots)
        {
            if (InRound != 0) return;
            int humans = 0; foreach (var s in seats) if (!s.Bot) humans++;
            bots = Mathf.Clamp(bots, 0, BrawlMatch.MaxPlayers - humans);
            while (seats.Count > humans + bots) seats.RemoveAt(seats.Count - 1);
            while (seats.Count < humans + bots) seats.Add(new Seat { Bot = true, Character = BrawlRoster.Step(seats[seats.Count - 1].Character, 1) });
            Publish();
        }

        public void HostStart()
        {
            if (!match || seats.Count < 2) return;
            Publish();
            for (int i = 0; i < BrawlMatch.MaxPlayers; i++)
            {
                roundPlayers[i] = i < seats.Count && !seats[i].Bot ? seats[i].Player : PlayerRef.None;
                toggleSeen[i] = false;
            }
            InRound = 1; RoundSerial++;
            if (Runner.SessionInfo.IsValid) Runner.SessionInfo.IsOpen = false;
            match.BeginOnlineRound(NetRole.Host, 0, seats.Count, Arena, characters, skins, kinds);
            BrawlOnline.SetStatus(OnlineStatus.InMatch, "");
        }

        public void HostBackToLobby()
        {
            InRound = 0;
            if (Runner.SessionInfo.IsValid) Runner.SessionInfo.IsOpen = true;
            if (match) match.EnterOnlineRoom(NetRole.Host, 0);
            Publish();
            BrawlOnline.SetStatus(OnlineStatus.Lobby, "De vuelta en la sala.");
        }

        private void Publish()
        {
            for (int i = 0; i < BrawlMatch.MaxPlayers; i++)
            {
                bool used = i < seats.Count;
                kinds[i] = !used ? NetSlotKind.Empty : seats[i].Bot ? NetSlotKind.Bot : NetSlotKind.Human;
                characters[i] = used ? seats[i].Character : 0; skins[i] = used ? seats[i].Skin : 0;
                Kinds.Set(i, (int)kinds[i]); Characters.Set(i, characters[i]); Skins.Set(i, skins[i]);
                Players.Set(i, used && !seats[i].Bot ? seats[i].Player : PlayerRef.None);
            }
            BrawlOnline.UpdateRoom(0, Arena, kinds, characters, skins);
        }

        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || !match) return;
            if (InRound != 0)
            {
                for (int slot = 1; slot < BrawlMatch.MaxPlayers; slot++)
                {
                    var player = roundPlayers[slot];
                    if (player == PlayerRef.None || !Runner.TryGetInputForPlayer(player, out NetCommand input)) continue;
                    if (!toggleSeen[slot]) { lastToggles[slot] = input.Toggles; toggleSeen[slot] = true; }
                    match.PushRemoteInput(slot, input.Decode(ref lastToggles[slot]));
                }
                FighterCount = match.CaptureHostStep(states, commands);
                for (int i = 0; i < BrawlMatch.MaxPlayers; i++) { States.Set(i, states[i]); Commands.Set(i, commands[i]); }
            }
            Phase = (int)match.Phase; Remaining = match.RemainingTime; Countdown = match.CountdownRemaining;
            Step = Runner.Tick.Raw;
        }

        // ───── Client ─────
        public override void Render()
        {
            if (Object.HasStateAuthority || !match) return;
            int local = -1;
            for (int i = 0; i < BrawlMatch.MaxPlayers; i++)
            {
                kinds[i] = (NetSlotKind)Kinds[i]; characters[i] = Characters[i]; skins[i] = Skins[i];
                if (kinds[i] == NetSlotKind.Human && Players[i] == Runner.LocalPlayer) local = i;
            }
            BrawlOnline.UpdateRoom(local, Arena, kinds, characters, skins);
            if (InRound != 0 && RoundSerial != seenRound)
            {
                seenRound = RoundSerial;
                int count = 0; for (int i = 0; i < BrawlMatch.MaxPlayers; i++) if (kinds[i] != NetSlotKind.Empty) count++;
                match.BeginOnlineRound(NetRole.Client, local, count, Arena, characters, skins, kinds);
                BrawlOnline.SetStatus(OnlineStatus.InMatch, "");
            }
            else if (InRound == 0 && BrawlOnline.Status == OnlineStatus.InMatch)
            {
                match.EnterOnlineRoom(NetRole.Client, local);
                BrawlOnline.SetStatus(OnlineStatus.Lobby, "De vuelta en la sala.");
            }
            if (InRound == 0) return;
            for (int i = 0; i < BrawlMatch.MaxPlayers; i++) { states[i] = States[i]; commands[i] = Commands[i]; }
            match.ReceiveHostStep(Step, (MatchPhase)Phase, Remaining, Countdown, FighterCount, states, commands);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        public void RPC_Choose(int code, int skin, RpcInfo info = default)
        {
            PlayerRef from = info.Source == PlayerRef.None ? Runner.LocalPlayer : info.Source;
            HostChoose(from, code, skin);
        }
    }

    /// <summary>Photon Fusion 2 session: a NetworkRunner in Host or Client mode, named after the room code.</summary>
    public sealed class FusionOnlineBackend : IBrawlOnlineBackend
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => BrawlOnline.Backend = new FusionOnlineBackend();

        private NetworkRunner runner;
        private BrawlMatch match;
        private bool leaving;
        private byte toggles;

        public void Create(BrawlMatch owner, string code) => Start(owner, code, GameMode.Host);
        public void Join(BrawlMatch owner, string code) => Start(owner, code, GameMode.Client);

        private async void Start(BrawlMatch owner, string code, GameMode mode)
        {
            match = owner; leaving = false; toggles = 0;
            if (runner) Leave();
            var settings = Fusion.Photon.Realtime.PhotonAppSettings.Global;
            if (settings == null || string.IsNullOrEmpty(settings.AppSettings.AppIdFusion))
            { BrawlOnline.Fail("Falta el App ID de Fusion: pégalo en PhotonAppSettings (Assets/Photon/Fusion/Resources)."); return; }

            var host = new GameObject("FUNADOS en línea");
            UnityEngine.Object.DontDestroyOnLoad(host);
            runner = host.AddComponent<NetworkRunner>();
            runner.ProvideInput = mode == GameMode.Client;
            // NetworkEvents' UnityEvents are null when the component is added from code: use the callback interface.
            var callbacks = host.AddComponent<FusionCallbacks>();
            callbacks.Backend = this;
            runner.AddCallbacks(callbacks);
            var scenes = host.AddComponent<NetworkSceneManagerDefault>();

            StartGameResult result;
            try
            {
                result = await runner.StartGame(new StartGameArgs
                {
                    GameMode = mode, SessionName = code, PlayerCount = BrawlMatch.MaxOnlineHumans,
                    SceneManager = scenes, IsVisible = false, IsOpen = true
                });
            }
            catch (Exception error) { Debug.LogException(error); BrawlOnline.Fail("No se pudo conectar: " + error.Message); Cleanup(); return; }

            if (!result.Ok)
            {
                string why = result.ShutdownReason == ShutdownReason.GameNotFound ? "No hay ninguna sala con el código " + code + "."
                    : result.ShutdownReason == ShutdownReason.GameIsFull ? "La sala " + code + " está llena."
                    : result.ShutdownReason == ShutdownReason.GameIdAlreadyExists ? "Ese código ya está en uso; crea la sala otra vez."
                    : result.ShutdownReason == ShutdownReason.GameClosed ? "La sala " + code + " ya está jugando una partida."
                    : "No se pudo conectar (" + result.ShutdownReason + ").";
                BrawlOnline.Fail(why); Cleanup(); return;
            }
            if (mode == GameMode.Host)
            {
                var prefab = Resources.Load<NetworkObject>(BrawlNetMatch.PrefabPath);
                if (!prefab) { BrawlOnline.Fail("Falta el prefab de red (Resources/" + BrawlNetMatch.PrefabPath + ")."); Leave(); return; }
                runner.Spawn(prefab);
            }
            else BrawlOnline.SetStatus(OnlineStatus.Connecting, "Conectado. Recibiendo la sala " + code + "…");
        }

        internal void OnInput(NetworkRunner r, NetworkInput input)
        {
            BrawlCommand command = match ? match.TakeLocalOnlineCommand() : default;
            input.Set(NetCommand.Encode(command, ref toggles));
        }

        internal void OnShutdown(NetworkRunner r, ShutdownReason reason)
        {
            bool expected = leaving;
            runner = null;
            if (expected) return;
            string message = reason == ShutdownReason.DisconnectedByPluginLogic || reason == ShutdownReason.Ok ? "El anfitrión ha cerrado la sala."
                : "Conexión perdida (" + reason + ").";
            BrawlOnline.Closed(message);
        }

        public void Leave()
        {
            leaving = true;
            // Shutdown destroys the runner's GameObject once the session is closed.
            if (runner) runner.Shutdown();
            runner = null;
        }

        private void Cleanup()
        {
            if (runner) UnityEngine.Object.Destroy(runner.gameObject);
            runner = null;
        }

        private static BrawlNetMatch Room => BrawlNetMatch.Instance;

        public void ChooseCharacter(int code, int skin) { if (Room) Room.RPC_Choose(code, skin); }
        public void SetArena(int arena) { if (Room && Room.Object.HasStateAuthority) Room.HostSetArena(arena); }
        public void SetBots(int bots) { if (Room && Room.Object.HasStateAuthority) Room.HostSetBots(bots); }
        public void StartMatch() { if (Room && Room.Object.HasStateAuthority) Room.HostStart(); }
        public void BackToLobby() { if (Room && Room.Object.HasStateAuthority) Room.HostBackToLobby(); }
    }

    /// <summary>Forwards the runner's callbacks to the backend and the room object.</summary>
    public sealed class FusionCallbacks : MonoBehaviour, INetworkRunnerCallbacks
    {
        internal FusionOnlineBackend Backend;
        public void OnInput(NetworkRunner runner, NetworkInput input) => Backend?.OnInput(runner, input);
        public void OnShutdown(NetworkRunner runner, ShutdownReason reason) => Backend?.OnShutdown(runner, reason);
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { if (BrawlNetMatch.Instance) BrawlNetMatch.Instance.HostPlayerJoined(player); }
        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { if (BrawlNetMatch.Instance) BrawlNetMatch.Instance.HostPlayerLeft(player); }
        public void OnDisconnectedFromServer(NetworkRunner runner, Fusion.Sockets.NetDisconnectReason reason) => Debug.Log("FUNADOS_ONLINE desconectado: " + reason);
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, Fusion.Sockets.NetAddress remoteAddress, Fusion.Sockets.NetConnectFailedReason reason) => Debug.Log("FUNADOS_ONLINE conexión fallida: " + reason);
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, Fusion.Sockets.ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, Fusion.Sockets.ReliableKey key, float progress) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    }
}
#endif
