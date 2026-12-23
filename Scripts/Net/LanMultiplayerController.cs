using System;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Net
{
    /// <summary>
    /// Direct-IP / LAN Host &amp; Client controller built on Godot ENetMultiplayerPeer.
    /// Gracefully disabled on WebAssembly (browser) exports where raw UDP sockets are unavailable.
    /// </summary>
    public partial class LanMultiplayerController : Node
    {
        public const int DefaultPort = 24810;

        public bool IsHost { get; private set; }
        public bool IsClient { get; private set; }
        public bool IsConnectedMatch { get; private set; }
        public int ConnectedPeerId { get; private set; } = -1;
        public string StatusText { get; private set; } = "Offline";

        public event Action<string>? OnStatusChanged;
        public event Action<int, int, int, int>? OnMatchStarted; // seed, preset, hostRace, clientRace
        public event Action<NetCommandMsg>? OnClientCommandReceived;
        public event Action<NetSnapshotMsg>? OnSnapshotReceived;
        public event Action? OnPeerDisconnected;

        private RaceId _hostRace = RaceId.IronCrown;
        private RaceId _clientRace = RaceId.XenoHive;
        private MapPreset _hostPreset = MapPreset.TwinFords;
        private int _matchSeed = 4040;
        private ENetMultiplayerPeer? _peer;

        public override void _Ready()
        {
            if (OperatingSystem.IsBrowser() || OS.HasFeature("web")) return;
            Multiplayer.PeerConnected += HandlePeerConnected;
            Multiplayer.PeerDisconnected += HandlePeerDisconnected;
            Multiplayer.ConnectedToServer += HandleConnectedToServer;
            Multiplayer.ConnectionFailed += HandleConnectionFailed;
        }

        public bool HostMatch(int port, RaceId hostRace, MapPreset preset)
        {
            if (OperatingSystem.IsBrowser() || OS.HasFeature("web"))
            {
                SetStatus("LAN Host requires Desktop or Android build.");
                return false;
            }
            Disconnect();
            _hostRace = hostRace;
            _hostPreset = preset;
            _matchSeed = (int)(DateTime.UtcNow.Ticks & 0x7FFF);
            _peer = new ENetMultiplayerPeer();
            var err = _peer.CreateServer(port, maxClients: 1);
            if (err != Error.Ok)
            {
                SetStatus($"Host failed on port {port}: {err}");
                _peer = null;
                return false;
            }
            Multiplayer.MultiplayerPeer = _peer;
            IsHost = true;
            IsClient = false;
            SetStatus($"Hosting LAN on port {port}... waiting for rival!");
            return true;
        }

        public bool JoinMatch(string hostIp, int port, RaceId clientRace)
        {
            if (OperatingSystem.IsBrowser() || OS.HasFeature("web"))
            {
                SetStatus("LAN Join requires Desktop or Android build.");
                return false;
            }
            Disconnect();
            _clientRace = clientRace;
            _peer = new ENetMultiplayerPeer();
            var err = _peer.CreateClient(string.IsNullOrWhiteSpace(hostIp) ? "127.0.0.1" : hostIp.Trim(), port);
            if (err != Error.Ok)
            {
                SetStatus($"Join failed ({hostIp}:{port}): {err}");
                _peer = null;
                return false;
            }
            Multiplayer.MultiplayerPeer = _peer;
            IsHost = false;
            IsClient = true;
            SetStatus($"Connecting to {hostIp}:{port}...");
            return true;
        }

        public void Disconnect()
        {
            if (_peer != null)
            {
                _peer.Close();
                _peer = null;
            }
            if (!(OperatingSystem.IsBrowser() || OS.HasFeature("web")))
                Multiplayer.MultiplayerPeer = null;
            IsHost = false;
            IsClient = false;
            IsConnectedMatch = false;
            ConnectedPeerId = -1;
            SetStatus("Offline");
        }

        public void BroadcastSnapshot(SimulationWorld world)
        {
            if (!IsHost || !IsConnectedMatch || ConnectedPeerId <= 0) return;
            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(world));
            RpcId(ConnectedPeerId, MethodName.RpcReceiveSnapshot, json);
        }

        public void SendCommandToHost(NetCommandMsg cmd)
        {
            if (!IsClient || !IsConnectedMatch) return;
            string json = NetProtocol.SerializeCommand(cmd);
            RpcId(1, MethodName.RpcSubmitCommand, json);
        }

        private void HandlePeerConnected(long id)
        {
            if (!IsHost) return;
            ConnectedPeerId = (int)id;
            SetStatus($"Rival connected (#{id})! Launching match...");
        }

        private void HandlePeerDisconnected(long id)
        {
            SetStatus($"Peer #{id} disconnected.");
            IsConnectedMatch = false;
            ConnectedPeerId = -1;
            OnPeerDisconnected?.Invoke();
        }

        private void HandleConnectedToServer()
        {
            SetStatus("Connected! Negotiating match...");
            RpcId(1, MethodName.RpcClientReady, (int)_clientRace);
        }

        private void HandleConnectionFailed()
        {
            SetStatus("Connection failed. Check IP/port & firewall.");
            Disconnect();
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcClientReady(int clientRaceInt)
        {
            if (!IsHost) return;
            _clientRace = (RaceId)Math.Clamp(clientRaceInt, 0, 1);
            int peerId = Multiplayer.GetRemoteSenderId();
            ConnectedPeerId = peerId;
            IsConnectedMatch = true;
            SetStatus("Match live! (Host vs Client)");
            RpcId(peerId, MethodName.RpcStartMatch, _matchSeed, (int)_hostPreset, (int)_hostRace, (int)_clientRace);
            OnMatchStarted?.Invoke(_matchSeed, (int)_hostPreset, (int)_hostRace, (int)_clientRace);
        }

        [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcStartMatch(int seed, int preset, int hostRace, int clientRace)
        {
            IsConnectedMatch = true;
            SetStatus("Match live! (Connected to Host)");
            OnMatchStarted?.Invoke(seed, preset, hostRace, clientRace);
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcSubmitCommand(string cmdJson)
        {
            if (!IsHost) return;
            var cmd = NetProtocol.DeserializeCommand(cmdJson);
            if (cmd != null) OnClientCommandReceived?.Invoke(cmd);
        }

        [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
        public void RpcReceiveSnapshot(string snapJson)
        {
            if (!IsClient) return;
            var snap = NetProtocol.DeserializeSnapshot(snapJson);
            if (snap != null) OnSnapshotReceived?.Invoke(snap);
        }

        private void SetStatus(string msg)
        {
            StatusText = msg;
            OnStatusChanged?.Invoke(msg);
        }
    }
}
