using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace ForsakenLords.Core
{
    public sealed class ReplayHeader
    {
        public string Version { get; set; } = "1.0.0";
        public string Timestamp { get; set; } = "";
        public int Seed { get; set; } = 1337;
        public int MapPreset { get; set; }
        public string CustomMapCode { get; set; } = "";
        public int PlayerRace { get; set; }
        public int EnemyRace { get; set; }
        public float DurationSec { get; set; }
        public int WinnerStatus { get; set; }
        public int Difficulty { get; set; } = 1;
        public int MissionId { get; set; }
        public bool IsSurvivalMode { get; set; }
        public bool IsTutorialMode { get; set; }
        public bool DisableEnemyAi { get; set; }
        public int Mutators { get; set; }
    }

    public sealed class ReplayBookmark
    {
        public float TimeSec { get; set; }
        public string Label { get; set; } = "";
        public float X { get; set; }
        public float Y { get; set; }
    }

    public sealed class MatchReplayData
    {
        public ReplayHeader Header { get; set; } = new();
        public List<NetSnapshotMsg> Frames { get; } = new();
        public List<ReplayBookmark> Bookmarks { get; } = new();
    }

    /// <summary>
    /// Compact keyframe recorder for Forsaken Lords Replay Theater.
    /// Automatically decimates older keyframes if a match exceeds 240 frames so disk/Web storage stays small.
    /// Pure C#, zero Godot imports.
    /// </summary>
    public sealed class ReplayRecorder
    {
        private const int MaxFrames = 240;
        private MatchReplayData _data = new();
        private float _sampleTimer;
        private float _sampleInterval = 1.0f;
        private bool _recording;

        public MatchReplayData CurrentData => _data;
        public int FrameCount => _data.Frames.Count;

        public void Begin(SimulationWorld world, string version)
        {
            _data = new MatchReplayData
            {
                Header = new ReplayHeader
                {
                    Version = version,
                    Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                    Seed = world.Seed,
                    MapPreset = (int)world.Preset,
                    CustomMapCode = world.CustomMapCode,
                    PlayerRace = (int)world.Player.Race,
                    EnemyRace = (int)world.Enemy.Race,
                    DurationSec = 0f,
                    WinnerStatus = (int)world.Status,
                    Difficulty = (int)world.Difficulty,
                    MissionId = world.ActiveMissionId,
                    IsSurvivalMode = world.IsSurvivalMode,
                    IsTutorialMode = world.IsTutorialMode,
                    DisableEnemyAi = world.DisableEnemyAi,
                    Mutators = (int)world.Mutators
                }
            };
            _sampleInterval = 1.0f;
            _sampleTimer = 0f;
            _recording = true;
            _data.Frames.Add(NetProtocol.BuildSnapshot(world));
        }

        public void RecordTick(SimulationWorld world, float dt, List<SimEvent> events)
        {
            if (!_recording) return;
            _data.Header.DurationSec = world.ElapsedTime;
            _data.Header.WinnerStatus = (int)world.Status;

            for (int i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                if (ev.Kind == SimEventKind.HeroAscended || ev.Kind == SimEventKind.BuildingDestroyed || ev.Kind == SimEventKind.MatchEnded)
                {
                    if (_data.Bookmarks.Count < 48)
                    {
                        string label = ev.Kind == SimEventKind.BuildingDestroyed
                            ? $"{GameCatalog.GetBuilding((BuildingType)(int)ev.Value).ShortName} Razed"
                            : (string.IsNullOrWhiteSpace(ev.Text) ? ev.Kind.ToString() : ev.Text);
                        _data.Bookmarks.Add(new ReplayBookmark
                        {
                            TimeSec = world.ElapsedTime,
                            Label = label,
                            X = ev.Position.X,
                            Y = ev.Position.Y
                        });
                    }
                }
            }

            if (world.SimSpeed <= 0.01f) return;
            _sampleTimer += dt;
            if (_sampleTimer >= _sampleInterval)
            {
                _sampleTimer = 0f;
                CaptureFrame(world);
            }
        }

        public MatchReplayData FinalizeMatch(SimulationWorld world)
        {
            if (_recording)
            {
                _data.Header.DurationSec = world.ElapsedTime;
                _data.Header.WinnerStatus = (int)world.Status;
                if (_data.Frames.Count == 0 || world.ElapsedTime - _data.Frames[_data.Frames.Count - 1].ElapsedTime >= 0.05f)
                    CaptureFrame(world);
                _recording = false;
            }
            return _data;
        }

        private void CaptureFrame(SimulationWorld world)
        {
            if (_data.Frames.Count >= MaxFrames)
            {
                var decimated = new List<NetSnapshotMsg>(MaxFrames / 2 + 4);
                for (int i = 0; i < _data.Frames.Count; i += 2)
                    decimated.Add(_data.Frames[i]);
                _data.Frames.Clear();
                _data.Frames.AddRange(decimated);
                _sampleInterval *= 2.0f;
            }
            _data.Frames.Add(NetProtocol.BuildSnapshot(world));
        }
    }

    /// <summary>
    /// 100% AOT-safe manual JSON codec for MatchReplayData (safe under .NET 10 WebAssembly trimming).
    /// </summary>
    public static class MatchReplayCodec
    {
        public static string Serialize(MatchReplayData data)
        {
            using var ms = new MemoryStream(8192);
            using (var w = new Utf8JsonWriter(ms))
            {
                w.WriteStartObject();
                w.WriteStartObject("h");
                w.WriteString("v", data.Header.Version);
                w.WriteString("ts", data.Header.Timestamp);
                w.WriteNumber("sd", data.Header.Seed);
                w.WriteNumber("mp", data.Header.MapPreset);
                w.WriteString("mc", data.Header.CustomMapCode ?? "");
                w.WriteNumber("pr", data.Header.PlayerRace);
                w.WriteNumber("er", data.Header.EnemyRace);
                static float Fin(float v) => float.IsFinite(v) ? v : 0f;
                w.WriteNumber("d", MathF.Round(Fin(data.Header.DurationSec), 2));
                w.WriteNumber("w", data.Header.WinnerStatus);
                w.WriteNumber("df", data.Header.Difficulty);
                w.WriteNumber("mid", data.Header.MissionId);
                w.WriteBoolean("srv", data.Header.IsSurvivalMode);
                if (data.Header.IsTutorialMode) w.WriteBoolean("tut", true);
                if (data.Header.DisableEnemyAi) w.WriteBoolean("noAi", true);
                if (data.Header.Mutators != 0) w.WriteNumber("mut", data.Header.Mutators);
                w.WriteEndObject();

                w.WriteStartArray("bm");
                for (int i = 0; i < data.Bookmarks.Count; i++)
                {
                    var b = data.Bookmarks[i];
                    w.WriteStartObject();
                    w.WriteNumber("t", MathF.Round(Fin(b.TimeSec), 2));
                    w.WriteString("l", b.Label ?? "");
                    w.WriteNumber("x", MathF.Round(Fin(b.X), 1));
                    w.WriteNumber("y", MathF.Round(Fin(b.Y), 1));
                    w.WriteEndObject();
                }
                w.WriteEndArray();

                w.WriteStartArray("f");
                for (int i = 0; i < data.Frames.Count; i++)
                {
                    string fJson = NetProtocol.SerializeSnapshot(data.Frames[i]);
                    w.WriteRawValue(fJson);
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public static byte[] SerializeCompressed(MatchReplayData data, out int rawBytes)
        {
            string json = Serialize(data);
            byte[] raw = Encoding.UTF8.GetBytes(json);
            rawBytes = raw.Length;
            using var ms = new MemoryStream(Math.Max(256, raw.Length / 6));
            using (var gz = new GZipStream(ms, CompressionLevel.SmallestSize, leaveOpen: true))
                gz.Write(raw, 0, raw.Length);
            return ms.ToArray();
        }

        public static MatchReplayData? DeserializeCompressed(byte[] gzBytes)
        {
            if (gzBytes == null || gzBytes.Length == 0) return null;
            try
            {
                using var src = new MemoryStream(gzBytes);
                using var gz = new GZipStream(src, CompressionMode.Decompress);
                using var dst = new MemoryStream(Math.Min(gzBytes.Length * 8, 8 * 1024 * 1024));
                byte[] buf = new byte[8192];
                int n;
                int total = 0;
                const int maxDecompressed = 16 * 1024 * 1024;
                while ((n = gz.Read(buf, 0, buf.Length)) > 0)
                {
                    total += n;
                    if (total > maxDecompressed) return null; // Zip-bomb guard
                    dst.Write(buf, 0, n);
                }
                return Deserialize(Encoding.UTF8.GetString(dst.ToArray()));
            }
            catch { return null; }
        }

        public static MatchReplayData? Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            if (json.StartsWith("FLGZ:", StringComparison.Ordinal))
            {
                try { return DeserializeCompressed(Convert.FromBase64String(json.Substring(5))); }
                catch { return null; }
            }
            static float Fin(double v) => double.IsFinite(v) ? (float)v : 0f;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var h = root.GetProperty("h");
                var data = new MatchReplayData
                {
                    Header = new ReplayHeader
                    {
                        Version = h.GetProperty("v").GetString() ?? "",
                        Timestamp = h.GetProperty("ts").GetString() ?? "",
                        Seed = h.GetProperty("sd").GetInt32(),
                        MapPreset = h.GetProperty("mp").GetInt32(),
                        CustomMapCode = h.TryGetProperty("mc", out var mcp) ? (mcp.GetString() ?? "") : "",
                        PlayerRace = h.GetProperty("pr").GetInt32(),
                        EnemyRace = h.GetProperty("er").GetInt32(),
                        DurationSec = Math.Max(0f, Fin(h.GetProperty("d").GetDouble())),
                        WinnerStatus = h.GetProperty("w").GetInt32(),
                        Difficulty = h.TryGetProperty("df", out var dfp) ? dfp.GetInt32() : 1,
                        MissionId = h.TryGetProperty("mid", out var midp) ? midp.GetInt32() : 0,
                        IsSurvivalMode = h.TryGetProperty("srv", out var srvp) && srvp.GetBoolean(),
                        IsTutorialMode = h.TryGetProperty("tut", out var tutp) && tutp.GetBoolean(),
                        DisableEnemyAi = h.TryGetProperty("noAi", out var noAiP) && noAiP.GetBoolean(),
                        Mutators = h.TryGetProperty("mut", out var mutp) ? mutp.GetInt32() : 0
                    }
                };
                if (root.TryGetProperty("bm", out var bmEl) && bmEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var eb in bmEl.EnumerateArray())
                    {
                        data.Bookmarks.Add(new ReplayBookmark
                        {
                            TimeSec = Math.Max(0f, Fin(eb.GetProperty("t").GetDouble())),
                            Label = eb.GetProperty("l").GetString() ?? "",
                            X = Fin(eb.GetProperty("x").GetDouble()),
                            Y = Fin(eb.GetProperty("y").GetDouble())
                        });
                    }
                }
                if (root.TryGetProperty("f", out var fEl) && fEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var ef in fEl.EnumerateArray())
                    {
                        string? snapJson = ef.ValueKind == JsonValueKind.Object ? ef.GetRawText() : ef.GetString();
                        if (snapJson == null) continue;
                        var snap = NetProtocol.DeserializeSnapshot(snapJson);
                        if (snap != null) data.Frames.Add(snap);
                    }
                }
                return data.Frames.Count > 0 ? data : null;
            }
            catch { return null; }
        }
    }

    /// <summary>
    /// Scrubbing &amp; interpolated playback driver for MatchReplayData.
    /// </summary>
    public sealed class ReplayPlayer
    {
        public MatchReplayData Data { get; }
        public bool Playing { get; set; } = true;
        public float CurrentTime { get; private set; }
        public float Speed { get; set; } = 1.0f;
        public bool AutoRevealFog { get; set; } = true;
        public float StartTime { get; }
        public float Duration { get; }

        public ReplayPlayer(MatchReplayData data)
        {
            Data = data;
            StartTime = data.Frames.Count > 0 && float.IsFinite(data.Frames[0].ElapsedTime) ? Math.Max(0f, data.Frames[0].ElapsedTime) : 0f;
            float hdrDur = float.IsFinite(data.Header.DurationSec) && data.Header.DurationSec > 0f ? data.Header.DurationSec : 0f;
            float lastFrameT = data.Frames.Count > 0 && float.IsFinite(data.Frames[data.Frames.Count - 1].ElapsedTime) ? data.Frames[data.Frames.Count - 1].ElapsedTime : 0f;
            Duration = Math.Max(StartTime, Math.Max(hdrDur, lastFrameT));
            CurrentTime = StartTime;
        }

        private readonly Dictionary<int, NetUnitState> _nextByIdCache = new();
        private readonly Dictionary<int, (float X, float Y)> _frameAPosCache = new();
        private SimulationWorld? _cachedWorld;
        private int _lastAppliedFrameIdx = -1;
        private TileKind[]? _origTiles;
        private int[]? _origRes;

        public void Seek(float timeSec, SimulationWorld world)
        {
            CurrentTime = Math.Clamp(timeSec, StartTime, Math.Max(StartTime, Duration));
            if (Data.Frames.Count == 0) return;

            if (!ReferenceEquals(_cachedWorld, world))
            {
                _cachedWorld = world;
                _lastAppliedFrameIdx = -1;
                int tot = world.Map.Width * world.Map.Height;
                _origTiles = new TileKind[tot];
                _origRes = new int[tot];
                int k = 0;
                for (int y = 0; y < world.Map.Height; y++)
                    for (int x = 0; x < world.Map.Width; x++, k++)
                    {
                        _origTiles[k] = world.Map.GetTile(x, y);
                        _origRes[k] = world.Map.GetResource(x, y);
                    }
            }

            int idx = 0;
            for (int i = 0; i < Data.Frames.Count - 1; i++)
            {
                if (Data.Frames[i + 1].ElapsedTime <= CurrentTime) idx = i + 1;
                else break;
            }
            var a = Data.Frames[idx];
            if (idx != _lastAppliedFrameIdx)
            {
                int prevIdx = _lastAppliedFrameIdx;
                bool scrubbingBackward = idx < _lastAppliedFrameIdx;
                _lastAppliedFrameIdx = idx;
                // Restore original Forest/Ore tiles before applying frame's depleted mask so backward scrubbing restores trees & ore without leaking stumps!
                if (scrubbingBackward && _origTiles != null && _origRes != null && world.Map.Width * world.Map.Height == _origTiles.Length)
                {
                    world.Map.DepletedTileIndices.Clear();
                    world.Map.DepletedForestTiles.Clear();
                    world.Map.DepletedOreTiles.Clear();
                    int k = 0;
                    bool anyRestored = false;
                    for (int y = 0; y < world.Map.Height; y++)
                        for (int x = 0; x < world.Map.Width; x++, k++)
                        {
                            var cur = world.Map.GetTile(x, y);
                            if (cur != _origTiles[k])
                            {
                                world.Map.SetTile(x, y, _origTiles[k], _origRes[k]);
                                anyRestored = true;
                            }
                        }
                    if (anyRestored)
                    {
                        world.Map.TerrainDirty = true;
                        world.Map.FullTerrainRebuildNeeded = true;
                    }
                    if (!AutoRevealFog) world.Map.ResetFog();
                }
                NetProtocol.ApplySnapshot(world, a, snapPositions: true);
                if (scrubbingBackward || (prevIdx >= 0 && idx != prevIdx + 1))
                {
                    world.Map.DepletedForestTiles.Clear();
                    world.Map.DepletedOreTiles.Clear();
                }
                _frameAPosCache.Clear();
                for (int i = 0; i < a.Units.Count; i++) _frameAPosCache[a.Units[i].Id] = (a.Units[i].X, a.Units[i].Y);
            }

            if (idx + 1 < Data.Frames.Count)
            {
                var b = Data.Frames[idx + 1];
                float span = b.ElapsedTime - a.ElapsedTime;
                if (span > 0.01f)
                {
                    float frac = Math.Clamp((CurrentTime - a.ElapsedTime) / span, 0f, 1f);
                    var nextById = _nextByIdCache;
                    nextById.Clear();
                    for (int j = 0; j < b.Units.Count; j++) nextById[b.Units[j].Id] = b.Units[j];
                    for (int i = 0; i < world.Units.Count; i++)
                    {
                        var u = world.Units[i];
                        if (_frameAPosCache.TryGetValue(u.Id, out var ap) && nextById.TryGetValue(u.Id, out var nb))
                        {
                            float dx = nb.X - ap.X;
                            float dy = nb.Y - ap.Y;
                            float d2 = dx * dx + dy * dy;
                            float maxInterpDist = MathF.Max(320f, span * 260f);
                            if (d2 <= maxInterpDist * maxInterpDist)
                            {
                                u.Position = new Vec2(ap.X + dx * frac, ap.Y + dy * frac);
                                u.Velocity = (Playing && d2 > 1f) ? new Vec2(dx / span, dy / span) : Vec2.Zero;
                                if (d2 > 1f)
                                    u.FacingAngle = MathF.Atan2(dy, dx);
                            }
                            else
                            {
                                u.Velocity = Vec2.Zero;
                            }
                        }
                        else
                        {
                            u.Velocity = Vec2.Zero;
                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < world.Units.Count; i++) world.Units[i].Velocity = Vec2.Zero;
            }

            // Smoothly advance & expire snapshot projectiles between keyframes instead of freezing them mid-air!
            float projDt = Math.Max(0f, CurrentTime - a.ElapsedTime);
            world.Projectiles.Clear();
            if (projDt <= 0.45f)
            {
                for (int i = 0; i < a.Projectiles.Count; i++)
                {
                    var sp = a.Projectiles[i];
                    Vec2 p0 = new(sp.X, sp.Y);
                    Vec2 pt = new(sp.Tx, sp.Ty);
                    Vec2 delta = pt - p0;
                    float dist = delta.Length();
                    float speed = (ProjectileKind)sp.Kind switch
                    {
                        ProjectileKind.Boulder or ProjectileKind.AcidGlob => 280f,
                        ProjectileKind.DragonFire => 320f,
                        _ => 420f
                    };
                    float travel = speed * projDt;
                    if (dist <= 6f || travel >= dist) continue;
                    Vec2 curPos = p0 + delta * (travel / dist);
                    world.Projectiles.Add(new ProjectileEntity
                    {
                        Id = 900000 + i,
                        Kind = (ProjectileKind)sp.Kind,
                        Faction = (FactionId)sp.Faction,
                        StartPos = sp.HasStart ? new Vec2(sp.Sx, sp.Sy) : p0,
                        Position = curPos,
                        FallbackTarget = pt,
                        Speed = speed,
                        LifeRemaining = Math.Max(0.05f, 0.45f - projDt)
                    });
                }
            }

            world.ElapsedTime = CurrentTime;
            if (AutoRevealFog) world.Map.RevealAll();
        }

        public void Step(float dt, SimulationWorld world)
        {
            if (!Playing) return;
            CurrentTime += dt * Speed;
            if (CurrentTime >= Duration)
            {
                CurrentTime = Duration;
                Playing = false;
            }
            Seek(CurrentTime, world);
        }

        public ReplayBookmark? NextBookmark()
        {
            if (Data.Bookmarks.Count == 0) return null;
            for (int i = 0; i < Data.Bookmarks.Count; i++)
                if (Data.Bookmarks[i].TimeSec > CurrentTime + 0.25f)
                    return Data.Bookmarks[i];
            return Data.Bookmarks[0];
        }
    }
}
