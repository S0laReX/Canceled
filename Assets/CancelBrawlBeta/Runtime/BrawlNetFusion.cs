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
            var packed = NetCommand.Encode(command, ref toggles);
            packed.Seq = match ? match.PredictSeq : 0;
            input.Set(packed);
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
}
#endif
