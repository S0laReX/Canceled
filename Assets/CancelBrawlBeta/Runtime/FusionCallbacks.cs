#if FUNADOS_ONLINE
using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace CancelBrawl.Beta
{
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
