using System;
using System.Collections.Generic;
using System.Text;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Net
{
    public sealed class DiscoveredLanHost
    {
        public string Ip { get; init; } = "";
        public int Port { get; init; } = 24810;
        public string Version { get; init; } = "";
        public string MapName { get; init; } = "";
        public string HostRace { get; init; } = "";
        public double LastSeenSec { get; set; }
    }

    /// <summary>
    /// Direct-IP / LAN Host &amp; Client controller built on Godot ENetMultiplayerPeer,
    /// with UDP broadcast auto-discovery (port 24811) and tactical chat pings.
    /// Gracefully disabled on WebAssembly (browser) exports where raw UDP sockets are unavailable.
    /// </summary>
    public partial class LanMultiplayerController : Node
    {
        public const int DefaultPort = 24810;
        public const int DiscoveryPort = 24811;

        public bool IsHost { get; private set; }
        public bool IsClient { get; private set; }
        public bool IsSpectator { get; private set; }
        public bool IsInLobby { get; private set; }
        public bool LocalReady { get; private set; }
        public bool RivalReady { get; private set; }
        public bool IsConnectedMatch { get; private set; }
        public int ConnectedPeerId { get; private set; } = -1;
        public int SpectatorCount => _spectatorPeerIds.Count;
        public string StatusText { get; private set; } = "Offline";

        public event Action<string>? OnStatusChanged;
        public event Action<int, int, int, int>? OnMatchStarted; // seed, preset, hostRace, clientRace
        public event Action<NetCommandMsg>? OnClientCommandReceived;
        public event Action<NetSnapshotMsg>? OnSnapshotReceived;
        public event Action<float, float, string>? OnChatPingReceived;
        public event Action<string, string>? OnChatMessageReceived;
        public event Action<string>? OnLobbyStateChanged;
        public event Action<List<DiscoveredLanHost>>? OnDiscoveredHostsChanged;
        public event Action<int>? OnSpectatorJoinedMidMatch;
        public event Action? OnPeerDisconnected;

        private readonly List<int> _spectatorPeerIds = new();

        private RaceId _hostRace = RaceId.IronCrown;
        private RaceId _clientRace = RaceId.XenoHive;
        private MapPreset _hostPreset = MapPreset.TwinFords;
        private int _matchPort = DefaultPort;
        private int _matchSeed = 4040;
        private ENetMultiplayerPeer? _peer;
        private PacketPeerUdp? _udpBroadcast;
        private PacketPeerUdp? _udpListen;
        private float _broadcastTimer;
        private float _scanTimer;
        private readonly Dictionary<string, DiscoveredLanHost> _discovered = new();

        public override void _Ready()
        {
            if (OperatingSystem.IsBrowser() || OS.HasFeature("web")) return;
            Multiplayer.PeerConnected += HandlePeerConnected;
            Multiplayer.PeerDisconnected += HandlePeerDisconnected;
            Multiplayer.ConnectedToServer += HandleConnectedToServer;
            Multiplayer.ConnectionFailed += HandleConnectionFailed;
            _udpListen = new PacketPeerUdp();
            if (_udpListen.Bind(DiscoveryPort) != Error.Ok) { _udpListen.Close(); _udpListen = null; }
        }

        public override void _Process(double delta)
        {
            if (OperatingSystem.IsBrowser() || OS.HasFeature("web")) return;
            float dt = (float)delta;
            if (IsHost && !IsConnectedMatch)
            {
                _broadcastTimer -= dt;
                if (_broadcastTimer <= 0f)
                {
                    _broadcastTimer = 1.5f;
                    try
                    {
                        if (_udpBroadcast == null)
                        {
                            _udpBroadcast = new PacketPeerUdp();
                            _udpBroadcast.SetBroadcastEnabled(true);
                            _udpBroadcast.SetDestAddress("255.255.255.255", DiscoveryPort);
                        }
                        string ver = ProjectSettings.GetSetting("application/config/version", "1.51.1").AsString();
                        string payload = $"FL_LAN|{ver}|{_hostRace}|{_hostPreset}|{_matchPort}";
                        _udpBroadcast.PutPacket(Encoding.UTF8.GetBytes(payload));
                    }
                    catch { /* ignore restricted networks */ }
                }
            }
            if (_udpListen != null && !IsConnectedMatch)
            {
                bool changed = false;
                double now = Time.GetTicksMsec() * 0.001;
                int udpRead = 0;
                while (_udpListen.GetAvailablePacketCount() > 0 && udpRead < 16)
                {
                    udpRead++;
                    byte[] raw = _udpListen.GetPacket();
                    if (raw.Length > 256) continue;
                    string ip = _udpListen.GetPacketIP();
                    string msg = Encoding.UTF8.GetString(raw);
                    var parts = msg.Split('|');
                    if (parts.Length >= 5 && parts[0] == "FL_LAN" && int.TryParse(parts[4], out int port) && port >= 1 && port <= 65535)
                    {
                        string v = parts[1].Length > 20 ? parts[1].Substring(0, 20) : parts[1];
                        string r = parts[2].Length > 24 ? parts[2].Substring(0, 24) : parts[2];
                        string m = parts[3].Length > 32 ? parts[3].Substring(0, 32) : parts[3];
                        _discovered[ip] = new DiscoveredLanHost
                        {
                            Ip = ip, Version = v, HostRace = r, MapName = m, Port = port, LastSeenSec = now
                        };
                        changed = true;
                    }
                }
                _scanTimer -= dt;
                if (_scanTimer <= 0f)
                {
                    _scanTimer = 1.0f;
                    var stale = new List<string>();
                    foreach (var kv in _discovered)
                        if (now - kv.Value.LastSeenSec > 5.0) stale.Add(kv.Key);
                    foreach (var k in stale) { _discovered.Remove(k); changed = true; }
                }
                if (changed) OnDiscoveredHostsChanged?.Invoke(new List<DiscoveredLanHost>(_discovered.Values));
            }
        }

        public void SendChatPing(Vec2 pos, string text)
        {
            if (!IsConnectedMatch || !float.IsFinite(pos.X) || !float.IsFinite(pos.Y)) return;
            string clean = (text ?? "Ping!").Trim();
            if (clean.Length > 80) clean = clean.Substring(0, 80);
            OnChatPingReceived?.Invoke(pos.X, pos.Y, clean);
            if (IsHost)
            {
                if (ConnectedPeerId > 0) RpcId(ConnectedPeerId, MethodName.RpcReceiveChatPing, pos.X, pos.Y, clean);
                for (int i = 0; i < _spectatorPeerIds.Count; i++)
                    RpcId(_spectatorPeerIds[i], MethodName.RpcReceiveChatPing, pos.X, pos.Y, clean);
            }
            else if (IsClient) RpcId(1, MethodName.RpcReceiveChatPing, pos.X, pos.Y, clean);
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcReceiveChatPing(float x, float y, string text)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y)) return;
            int senderId = Multiplayer.GetRemoteSenderId();
            if (IsHost ? senderId != ConnectedPeerId : senderId != 1) return;
            string clean = (text ?? "Ping!").Trim();
            if (clean.Length > 80) clean = clean.Substring(0, 80);
            OnChatPingReceived?.Invoke(x, y, clean);
            if (IsHost)
            {
                for (int i = 0; i < _spectatorPeerIds.Count; i++)
                    RpcId(_spectatorPeerIds[i], MethodName.RpcReceiveChatPing, x, y, clean);
            }
        }

        public void SendChatMessage(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string clean = text.Trim();
            if (clean.Length > 140) clean = clean.Substring(0, 140);
            if (!IsHost && !IsClient && !IsSpectator)
            {
                OnChatMessageReceived?.Invoke("Local", clean);
                return;
            }
            if (IsHost)
            {
                BroadcastChat("Host", clean);
            }
            else if (IsClient || IsSpectator)
            {
                RpcId(1, MethodName.RpcSubmitChatMessage, clean);
            }
        }

        private void BroadcastChat(string sender, string text)
        {
            OnChatMessageReceived?.Invoke(sender, text);
            if (ConnectedPeerId > 0) RpcId(ConnectedPeerId, MethodName.RpcReceiveChatMessage, sender, text);
            for (int i = 0; i < _spectatorPeerIds.Count; i++)
                RpcId(_spectatorPeerIds[i], MethodName.RpcReceiveChatMessage, sender, text);
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcSubmitChatMessage(string text)
        {
            if (!IsHost) return;
            int senderId = Multiplayer.GetRemoteSenderId();
            bool isSpec = _spectatorPeerIds.Contains(senderId);
            if (!isSpec && senderId != ConnectedPeerId) return;
            string tag = isSpec ? "Spectator" : "Rival";
            string clean = (text ?? "").Trim();
            if (clean.Length == 0) return;
            if (clean.Length > 140) clean = clean.Substring(0, 140);
            BroadcastChat(tag, clean);
        }

        [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcReceiveChatMessage(string sender, string text)
        {
            OnChatMessageReceived?.Invoke(sender, text);
        }

        public void ToggleReady()
        {
            LocalReady = !LocalReady;
            if (IsHost)
            {
                BroadcastLobbyState();
                if (LocalReady && RivalReady && ConnectedPeerId > 0) HostLaunchMatch();
            }
            else if (IsClient)
            {
                RpcId(1, MethodName.RpcSetReady, LocalReady);
            }
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcSetReady(bool ready)
        {
            if (!IsHost) return;
            if (Multiplayer.GetRemoteSenderId() != ConnectedPeerId) return;
            RivalReady = ready;
            BroadcastLobbyState();
            BroadcastChat("Lobby", ready ? "Rival is READY!" : "Rival is not ready.");
            if (LocalReady && RivalReady && ConnectedPeerId > 0) HostLaunchMatch();
        }

        public void HostLaunchMatch()
        {
            if (!IsHost || ConnectedPeerId <= 0 || IsConnectedMatch) return;
            IsInLobby = false;
            IsConnectedMatch = true;
            SetStatus("Match live! (Host vs Rival)");
            RpcId(ConnectedPeerId, MethodName.RpcStartMatch, _matchSeed, (int)_hostPreset, (int)_hostRace, (int)_clientRace, false);
            for (int i = 0; i < _spectatorPeerIds.Count; i++)
                RpcId(_spectatorPeerIds[i], MethodName.RpcStartMatch, _matchSeed, (int)_hostPreset, (int)_hostRace, (int)_clientRace, true);
            OnMatchStarted?.Invoke(_matchSeed, (int)_hostPreset, (int)_hostRace, (int)_clientRace);
        }

        private void BroadcastLobbyState()
        {
            string hostTxt = LocalReady ? "READY" : "Waiting";
            string rivalTxt = ConnectedPeerId > 0 ? (RivalReady ? "READY" : "Waiting") : "Open";
            string summary = $"Lobby — Host: {hostTxt} • Rival: {rivalTxt} • Spectators: {_spectatorPeerIds.Count}";
            SetStatus(summary);
            OnLobbyStateChanged?.Invoke(summary);
            if (ConnectedPeerId > 0) RpcId(ConnectedPeerId, MethodName.RpcLobbyUpdate, summary, LocalReady, RivalReady);
            for (int i = 0; i < _spectatorPeerIds.Count; i++)
                RpcId(_spectatorPeerIds[i], MethodName.RpcLobbyUpdate, summary, LocalReady, RivalReady);
        }

        [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcLobbyUpdate(string summary, bool hostReady, bool rivalReady)
        {
            IsInLobby = true;
            if (!IsSpectator)
            {
                RivalReady = hostReady;
                LocalReady = rivalReady;
            }
            SetStatus(summary);
            OnLobbyStateChanged?.Invoke(summary);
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
            _matchPort = port;
            _matchSeed = (int)(DateTime.UtcNow.Ticks & 0x7FFF);
            _peer = new ENetMultiplayerPeer();
            var err = _peer.CreateServer(port, maxClients: 4);
            if (err != Error.Ok)
            {
                SetStatus($"Host failed on port {port}: {err}");
                _peer = null;
                return false;
            }
            Multiplayer.MultiplayerPeer = _peer;
            IsHost = true;
            IsClient = false;
            IsSpectator = false;
            IsInLobby = true;
            LocalReady = false;
            RivalReady = false;
            SetStatus($"Hosting lobby on port {port}... waiting for rival/spectators!");
            return true;
        }

        public bool JoinMatch(string hostIp, int port, RaceId clientRace, bool asSpectator = false)
        {
            if (OperatingSystem.IsBrowser() || OS.HasFeature("web"))
            {
                SetStatus("LAN Join requires Desktop or Android build.");
                return false;
            }
            Disconnect();
            _clientRace = clientRace;
            IsSpectator = asSpectator;
            _peer = new ENetMultiplayerPeer();
            var err = _peer.CreateClient(string.IsNullOrWhiteSpace(hostIp) ? "127.0.0.1" : hostIp.Trim(), port);
            if (err != Error.Ok)
            {
                SetStatus($"Join failed ({hostIp}:{port}): {err}");
                _peer = null;
                IsSpectator = false;
                return false;
            }
            Multiplayer.MultiplayerPeer = _peer;
            IsHost = false;
            IsClient = !asSpectator;
            SetStatus(asSpectator ? $"Spectating {hostIp}:{port}..." : $"Connecting to {hostIp}:{port}...");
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
            _spectatorPeerIds.Clear();
            _discovered.Clear();
            _udpBroadcast?.Close();
            _udpBroadcast = null;
            IsHost = false;
            IsClient = false;
            IsSpectator = false;
            IsInLobby = false;
            LocalReady = false;
            RivalReady = false;
            IsConnectedMatch = false;
            ConnectedPeerId = -1;
            SetStatus("Offline");
        }

        public void BroadcastSnapshot(SimulationWorld world)
        {
            if (!IsHost || !IsConnectedMatch) return;
            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(world));
            if (ConnectedPeerId > 0) RpcId(ConnectedPeerId, MethodName.RpcReceiveSnapshot, json);
            for (int i = 0; i < _spectatorPeerIds.Count; i++)
                RpcId(_spectatorPeerIds[i], MethodName.RpcReceiveSnapshot, json);
        }

        public void SendCommandToHost(NetCommandMsg cmd)
        {
            if (!IsClient || IsSpectator || !IsConnectedMatch) return;
            string json = NetProtocol.SerializeCommand(cmd);
            RpcId(1, MethodName.RpcSubmitCommand, json);
        }

        public override void _ExitTree()
        {
            Disconnect();
            try { _udpListen?.Close(); } catch { }
            _udpListen = null;
        }

        private void HandlePeerConnected(long id)
        {
            if (!IsHost) return;
            SetStatus($"Peer #{id} joined...");
        }

        private void HandlePeerDisconnected(long id)
        {
            int pid = (int)id;
            if (_spectatorPeerIds.Remove(pid))
            {
                BroadcastChat("Lobby", "Spectator left.");
                if (IsInLobby) BroadcastLobbyState();
                return;
            }
            if (IsHost && pid != ConnectedPeerId) return;
            if (!IsHost && pid != 1) return; // Clients/Spectators only disconnect when Host (peer 1) drops!
            SetStatus($"Peer #{id} disconnected.");
            bool wasInLobby = IsInLobby;
            if (IsHost && wasInLobby)
            {
                ConnectedPeerId = -1;
                LocalReady = false;
                RivalReady = false;
                BroadcastLobbyState();
                BroadcastChat("Lobby", "Rival left the lobby.");
                return;
            }
            IsConnectedMatch = false;
            IsInLobby = false;
            LocalReady = false;
            RivalReady = false;
            ConnectedPeerId = -1;
            OnPeerDisconnected?.Invoke();
            if (IsHost)
            {
                Disconnect();
                return;
            }
            if (_peer != null)
            {
                _peer.Close();
                _peer = null;
                if (!(OperatingSystem.IsBrowser() || OS.HasFeature("web")))
                    Multiplayer.MultiplayerPeer = null;
                IsClient = false;
                IsSpectator = false;
            }
        }

        private void HandleConnectedToServer()
        {
            SetStatus(IsSpectator ? "Joined as Spectator!" : "Connected! Entering lobby...");
            RpcId(1, MethodName.RpcClientJoin, (int)_clientRace, IsSpectator);
        }

        private void HandleConnectionFailed()
        {
            SetStatus("Connection failed. Check IP/port & firewall.");
            Disconnect();
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcClientJoin(int clientRaceInt, bool asSpectator)
        {
            if (!IsHost) return;
            int peerId = Multiplayer.GetRemoteSenderId();
            if (asSpectator || IsConnectedMatch || (ConnectedPeerId > 0 && ConnectedPeerId != peerId))
            {
                if (!_spectatorPeerIds.Contains(peerId)) _spectatorPeerIds.Add(peerId);
                BroadcastChat("Lobby", "Spectator joined!");
                if (IsConnectedMatch)
                {
                    RpcId(peerId, MethodName.RpcStartMatch, _matchSeed, (int)_hostPreset, (int)_hostRace, (int)_clientRace, true);
                    OnSpectatorJoinedMidMatch?.Invoke(peerId);
                }
                else
                    BroadcastLobbyState();
                return;
            }
            _clientRace = (RaceId)Math.Clamp(clientRaceInt, 0, 1);
            ConnectedPeerId = peerId;
            IsInLobby = true;
            RivalReady = false;
            BroadcastLobbyState();
            BroadcastChat("Lobby", "Rival joined! Toggle READY or Host can LAUNCH.");
        }

        [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcStartMatch(int seed, int preset, int hostRace, int clientRace, bool asSpectator)
        {
            IsSpectator = asSpectator;
            IsClient = !asSpectator;
            IsInLobby = false;
            IsConnectedMatch = true;
            SetStatus(asSpectator ? "Spectating LAN match live!" : "Match live! (Connected to Host)");
            OnMatchStarted?.Invoke(seed, preset, hostRace, clientRace);
        }

        [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
        public void RpcSubmitCommand(string cmdJson)
        {
            if (!IsHost) return;
            if (Multiplayer.GetRemoteSenderId() != ConnectedPeerId) return;
            if (string.IsNullOrEmpty(cmdJson) || cmdJson.Length > 4096) return;
            var cmd = NetProtocol.DeserializeCommand(cmdJson);
            if (cmd != null) OnClientCommandReceived?.Invoke(cmd);
        }

        [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
        public void RpcReceiveSnapshot(string snapJson)
        {
            if (!IsClient && !IsSpectator) return;
            if (string.IsNullOrEmpty(snapJson) || snapJson.Length > 512_000) return;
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
