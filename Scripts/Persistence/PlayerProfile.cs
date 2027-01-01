using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Persistence
{
    public sealed class PlayerProfileData
    {
        public int Wins { get; set; }
        public int MatchesPlayed { get; set; }
        public float BestWinSeconds { get; set; }
        public int TotalHeroesAscended { get; set; }
        public bool MusicMuted { get; set; }
        public bool SfxMuted { get; set; }
        public float MusicVolume { get; set; } = 0.85f;
        public float SfxVolume { get; set; } = 0.90f;
        public float AmbienceVolume { get; set; } = 0.70f;
        public float VoiceVolume { get; set; } = 0.95f;
        public int LastMapPreset { get; set; } = (int)MapPreset.TwinFords;
        public int LastDifficulty { get; set; } = (int)SkirmishDifficulty.Lord;
        public int LastAiStrategy { get; set; } = -1; // -1 = Random, 0..4 = AiStrategyStyle
        public int LastPlayerRace { get; set; } = (int)RaceId.IronCrown;
        public int LastEnemyRace { get; set; } = (int)RaceId.XenoHive;
        public int HighestCampaignMissionUnlocked { get; set; } = 1;
        public int HighestXenoCampaignUnlocked { get; set; } = 9;
        public int CompletedMissionMask { get; set; }
        public int CampaignDifficulty { get; set; } = (int)SkirmishDifficulty.Lord;
        public int SideQuestsCompletedMask { get; set; }
        public int[] MissionBestDifficulty { get; set; } = new int[17];
        public bool CompactHudMode { get; set; }
        public int UiLayoutOverride { get; set; } // 0 = Auto (screen size), 1 = Compact Phone, 2 = Full Desktop

        public int CountArcMasteredMissions(string arc)
        {
            int c = 0;
            int start = arc == "XenoHive" ? 9 : 1;
            int end = arc == "XenoHive" ? 16 : 8;
            for (int id = start; id <= end; id++)
                if ((CompletedMissionMask & (1 << (id - 1))) != 0) c++;
            return c;
        }
        public string CustomMapCode { get; set; } = "";
        public int LastDoctrine { get; set; }
        public int LastMutators { get; set; }
        public int BestSurvivalWave { get; set; }
        public int BestSurvivalScore { get; set; }
        public bool TutorialCompleted { get; set; }
        public int SelectedHeroAura { get; set; }
        public int SelectedKeepBanner { get; set; }
        public int SelectedHeroSkin { get; set; }
        public bool ColorblindMode { get; set; }
        public int HudScalePct { get; set; } = 100;
        public bool SubtitlesEnabled { get; set; } = true;
        public int ShakeScalePct { get; set; } = 100;
        public int TouchPanSensitivityPct { get; set; } // 0 = Auto (62% Windows/ROG Ally, 100% Android/Web)
        public bool PauseOnUnfocus { get; set; } = true;

        // Lifetime Stats & 16 Commander Medals (Achievements)
        public int TotalEnemiesSlain { get; set; }
        public int TotalBossesSlain { get; set; }
        public int TotalRelicsClaimed { get; set; }
        public int CrownWins { get; set; }
        public int XenoWins { get; set; }
        public int UnlockedAchievementMask { get; set; }

        public static readonly (string Name, string Desc)[] AchievementCatalog =
        {
            ("First Blood", "Win your first battle"),
            ("Veteran Marshal", "Win 5 battles"),
            ("Grand Conqueror", "Win 15 battles"),
            ("Iron Crown Champion", "Win a battle as Iron Crown"),
            ("Apex Will Ascendant", "Win a battle as Xeno Hive"),
            ("Heroic Ascension", "Ascend 3 Heroes across campaigns"),
            ("Slayer of Titans", "Defeat 100 enemy units total"),
            ("Legion Breaker", "Defeat 500 enemy units total"),
            ("Boss Hunter", "Slay a Neutral World Boss"),
            ("Relic Seeker", "Claim 10 Sunforged Relics"),
            ("Campaign Starter", "Clear 3 Campaign missions"),
            ("Dual-Arc Master", "Clear all 16 Campaign missions"),
            ("Star Collector", "Earn 18 Campaign mastery stars"),
            ("Survivalist", "Reach Endless Survival Wave 5"),
            ("Enduring Bastion", "Reach Endless Survival Wave 10"),
            ("Swift Victory", "Win a battle in under 8 minutes")
        };

        public int CountUnlockedAchievements()
        {
            int c = 0;
            for (int i = 0; i < 16; i++)
                if ((UnlockedAchievementMask & (1 << i)) != 0) c++;
            return c;
        }

        public int EvaluateAchievements() => EvaluateAchievementsDetailed().Count;

        public System.Collections.Generic.List<string> EvaluateAchievementsDetailed()
        {
            var unlocked = new System.Collections.Generic.List<string>();
            int cleared = CountArcMasteredMissions("IronCrown") + CountArcMasteredMissions("XenoHive");
            bool[] conds =
            {
                Wins >= 1,
                Wins >= 5,
                Wins >= 15,
                CrownWins >= 1,
                XenoWins >= 1,
                TotalHeroesAscended >= 3,
                TotalEnemiesSlain >= 100,
                TotalEnemiesSlain >= 500,
                TotalBossesSlain >= 1,
                TotalRelicsClaimed >= 10,
                cleared >= 3,
                cleared >= 16,
                CountTotalCampaignStars() >= 18,
                BestSurvivalWave >= 5,
                BestSurvivalWave >= 10,
                BestWinSeconds > 0f && BestWinSeconds <= 480f
            };
            for (int i = 0; i < conds.Length; i++)
            {
                int bit = 1 << i;
                if (conds[i] && (UnlockedAchievementMask & bit) == 0)
                {
                    UnlockedAchievementMask |= bit;
                    unlocked.Add(AchievementCatalog[i].Name);
                }
            }
            return unlocked;
        }

        public int CountTotalCampaignStars()
        {
            int stars = 0;
            for (int id = 1; id <= 16; id++)
            {
                if ((CompletedMissionMask & (1 << (id - 1))) != 0)
                {
                    int saved = (MissionBestDifficulty != null && id < MissionBestDifficulty.Length && MissionBestDifficulty[id] > 0) ? MissionBestDifficulty[id] : 1;
                    stars += Math.Clamp(saved, 1, 3);
                }
            }
            return stars;
        }

        public bool IsAuraUnlocked(int idx) => idx switch
        {
            1 => CountTotalCampaignStars() >= 3,
            2 => CountTotalCampaignStars() >= 10,
            3 => CountTotalCampaignStars() >= 18 || BestSurvivalWave >= 5,
            _ => true
        };

        public bool IsBannerUnlocked(int idx) => idx switch
        {
            1 => Wins >= 2,
            2 => Wins >= 5,
            3 => CountTotalCampaignStars() >= 8 || BestSurvivalWave >= 3,
            _ => true
        };

        public bool IsHeroSkinUnlocked(int idx) => idx switch
        {
            1 => CountTotalCampaignStars() >= 3 || Wins >= 2,
            2 => CountTotalCampaignStars() >= 8 || Wins >= 5,
            3 => CountTotalCampaignStars() >= 14 || BestSurvivalWave >= 4,
            4 => CountTotalCampaignStars() >= 24 || BestSurvivalWave >= 7,
            _ => true
        };

        public static string GetAuraName(int idx) => idx switch
        {
            1 => "Solar Halo",
            2 => "Astral Frost",
            3 => "Voidflame",
            _ => "Classic Gold"
        };

        public static string GetBannerName(int idx) => idx switch
        {
            1 => "Gilded Sun",
            2 => "Obsidian",
            3 => "Starwarden",
            _ => "Royal Blue"
        };

        public static string GetHeroSkinName(int idx) => idx switch
        {
            1 => "Royal Sunforged",
            2 => "Obsidian Vanguard",
            3 => "Astral Frost",
            4 => "Void Sovereign",
            _ => "Classic"
        };

        public static (float R, float G, float B) GetHeroSkinTint(int idx) => idx switch
        {
            1 => (1.00f, 0.90f, 0.64f),
            2 => (0.76f, 0.68f, 0.72f),
            3 => (0.72f, 0.94f, 1.00f),
            4 => (0.86f, 0.70f, 1.00f),
            _ => (1.00f, 1.00f, 1.00f)
        };

        public static (float R, float G, float B) GetHeroSkinEmissive(int idx) => idx switch
        {
            1 => (1.00f, 0.84f, 0.24f),
            2 => (0.98f, 0.30f, 0.28f),
            3 => (0.40f, 0.92f, 1.00f),
            4 => (0.84f, 0.32f, 1.00f),
            _ => (1.00f, 0.86f, 0.34f)
        };
    }

    [JsonSerializable(typeof(PlayerProfileData))]
    internal sealed partial class PlayerProfileJsonContext : JsonSerializerContext { }

    /// <summary>
    /// Atomic JSON persistence matching Wyrm-Morph / Immune Vector reliability:
    /// Desktop/Android writes user://profile.json via .tmp rename + .bak recovery.
    /// WebAssembly persists via window.__flStorageGet/Set (localStorage).
    /// </summary>
    public sealed class PlayerProfileStore
    {
        private static bool IsWeb => OperatingSystem.IsBrowser() || OS.HasFeature("web");
        private const string SaveKey = "profile";
        private static string SavePath => ProjectSettings.GlobalizePath("user://profile.json");

        public PlayerProfileData Data { get; private set; } = new();

        private static string EscapeJsString(string s) =>
            s.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029").Replace("\0", "\\0");

        private static PlayerProfileData? TryParseProfile(string? json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length >= 65536) return null;
            try { return JsonSerializer.Deserialize(json, PlayerProfileJsonContext.Default.PlayerProfileData); }
            catch { return null; }
        }

        public void Load()
        {
            try
            {
                PlayerProfileData? parsed = null;
                if (IsWeb)
                {
                    var res = JavaScriptBridge.Eval($"window.__flStorageGet?window.__flStorageGet('{SaveKey}'):'';");
                    if (res.VariantType == Variant.Type.String) parsed = TryParseProfile(res.AsString());
                }
                else
                {
                    string path = SavePath;
                    if (File.Exists(path)) parsed = TryParseProfile(File.ReadAllText(path));
                    if (parsed == null && File.Exists(path + ".bak")) parsed = TryParseProfile(File.ReadAllText(path + ".bak"));
                }
                if (parsed != null)
                {
                    parsed.MusicVolume = float.IsFinite(parsed.MusicVolume) ? Math.Clamp(parsed.MusicVolume, 0f, 1f) : 0.85f;
                    parsed.SfxVolume = float.IsFinite(parsed.SfxVolume) ? Math.Clamp(parsed.SfxVolume, 0f, 1f) : 0.90f;
                    parsed.AmbienceVolume = float.IsFinite(parsed.AmbienceVolume) ? Math.Clamp(parsed.AmbienceVolume, 0f, 1f) : 0.70f;
                    parsed.VoiceVolume = float.IsFinite(parsed.VoiceVolume) ? Math.Clamp(parsed.VoiceVolume, 0f, 1f) : 0.95f;
                    parsed.BestWinSeconds = float.IsFinite(parsed.BestWinSeconds) && parsed.BestWinSeconds >= 0f ? parsed.BestWinSeconds : 0f;
                    parsed.CustomMapCode ??= "";
                    parsed.HudScalePct = UiScalePolicy.SnapScalePct(parsed.HudScalePct);
                parsed.UiLayoutOverride = Math.Clamp(parsed.UiLayoutOverride, 0, 2);
                    parsed.ShakeScalePct = parsed.ShakeScalePct <= 10 ? 0 : (parsed.ShakeScalePct <= 75 ? 50 : 100);
                    parsed.SelectedHeroAura = Math.Clamp(parsed.SelectedHeroAura, 0, 3);
                    parsed.SelectedKeepBanner = Math.Clamp(parsed.SelectedKeepBanner, 0, 3);
                    parsed.SelectedHeroSkin = Math.Clamp(parsed.SelectedHeroSkin, 0, 4);
                    parsed.HighestCampaignMissionUnlocked = Math.Clamp(parsed.HighestCampaignMissionUnlocked, 1, 8);
                    parsed.HighestXenoCampaignUnlocked = Math.Clamp(parsed.HighestXenoCampaignUnlocked, 9, 16);
                    parsed.LastPlayerRace = Math.Clamp(parsed.LastPlayerRace, 0, 1);
                    parsed.LastEnemyRace = Math.Clamp(parsed.LastEnemyRace, 0, 1);
                    parsed.LastMapPreset = Math.Clamp(parsed.LastMapPreset, 0, WorldMap.PresetCount - 1);
                    parsed.LastDifficulty = Math.Clamp(parsed.LastDifficulty, 0, 2);
                    parsed.LastAiStrategy = Math.Clamp(parsed.LastAiStrategy, -1, 4);
                    parsed.LastDoctrine = Math.Clamp(parsed.LastDoctrine, 0, 4);
                    parsed.CampaignDifficulty = Math.Clamp(parsed.CampaignDifficulty, 0, 2);
                    parsed.Wins = Math.Max(0, parsed.Wins);
                    parsed.MatchesPlayed = Math.Max(0, parsed.MatchesPlayed);
                    parsed.TotalHeroesAscended = Math.Max(0, parsed.TotalHeroesAscended);
                    parsed.BestSurvivalWave = Math.Max(0, parsed.BestSurvivalWave);
                    parsed.BestSurvivalScore = Math.Max(0, parsed.BestSurvivalScore);
                    parsed.TotalEnemiesSlain = Math.Max(0, parsed.TotalEnemiesSlain);
                    parsed.TotalBossesSlain = Math.Max(0, parsed.TotalBossesSlain);
                    parsed.TotalRelicsClaimed = Math.Max(0, parsed.TotalRelicsClaimed);
                    parsed.CrownWins = Math.Max(0, parsed.CrownWins);
                    parsed.XenoWins = Math.Max(0, parsed.XenoWins);
                    parsed.CompletedMissionMask &= 0xFFFF;
                    parsed.SideQuestsCompletedMask &= 0x1FFFE;
                    parsed.UnlockedAchievementMask &= 0xFFFF;
                    parsed.LastMutators &= 0x7F;
                    if (parsed.MissionBestDifficulty == null || parsed.MissionBestDifficulty.Length != 17)
                    {
                        var arr = new int[17];
                        if (parsed.MissionBestDifficulty != null)
                            Array.Copy(parsed.MissionBestDifficulty, arr, Math.Min(17, parsed.MissionBestDifficulty.Length));
                        parsed.MissionBestDifficulty = arr;
                    }
                    for (int mi = 0; mi < parsed.MissionBestDifficulty.Length; mi++)
                        parsed.MissionBestDifficulty[mi] = Math.Clamp(parsed.MissionBestDifficulty[mi], 0, 3);
                    Data = parsed;
                }
            }
            catch
            {
                Data = new PlayerProfileData();
            }
        }

        private static string ReplayPath => ProjectSettings.GlobalizePath("user://latest_replay.json");

        public void SaveLatestReplay(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            try
            {
                if (IsWeb)
                {
                    if (json.Length > 600_000) return;
                    string escaped = EscapeJsString(json);
                    JavaScriptBridge.Eval($"window.__flStorageSet&&window.__flStorageSet('latest_replay','{escaped}');");
                    return;
                }
                if (json.Length > 4 * 1024 * 1024) return;
                string path = ReplayPath;
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                File.Move(tmp, path, overwrite: true);
            }
            catch { /* keep gameplay uninterrupted */ }
        }

        public string? LoadLatestReplay()
        {
            try
            {
                if (IsWeb)
                {
                    var res = JavaScriptBridge.Eval("window.__flStorageGet?window.__flStorageGet('latest_replay'):'';");
                    return res.VariantType == Variant.Type.String && !string.IsNullOrWhiteSpace(res.AsString()) ? res.AsString() : null;
                }
                string path = ReplayPath;
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch { return null; }
        }

        public const int SaveSlotCount = 4; // 0 = Auto-Save, 1..3 = Manual Slots

        private static string SlotKey(int slot) => $"save_slot_{Math.Clamp(slot, 0, SaveSlotCount - 1)}";
        private static string SlotPath(int slot) => ProjectSettings.GlobalizePath($"user://save_slot_{Math.Clamp(slot, 0, SaveSlotCount - 1)}.json");

        public bool SaveMatchSlot(int slot, string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            slot = Math.Clamp(slot, 0, SaveSlotCount - 1);
            try
            {
                if (IsWeb)
                {
                    if (json.Length > 800_000) return false;
                    string escaped = EscapeJsString(json);
                    var res = JavaScriptBridge.Eval($"window.__flStorageSet?window.__flStorageSet('{SlotKey(slot)}','{escaped}'):false;");
                    if (res.VariantType == Variant.Type.Bool && res.AsBool()) return true;
                    JavaScriptBridge.Eval("window.__flStorageRemove&&window.__flStorageRemove('latest_replay');");
                    res = JavaScriptBridge.Eval($"window.__flStorageSet?window.__flStorageSet('{SlotKey(slot)}','{escaped}'):false;");
                    if (res.VariantType == Variant.Type.Bool && res.AsBool()) return true;
                    if (slot != 0)
                    {
                        JavaScriptBridge.Eval("window.__flStorageRemove&&window.__flStorageRemove('save_slot_0');");
                        res = JavaScriptBridge.Eval($"window.__flStorageSet?window.__flStorageSet('{SlotKey(slot)}','{escaped}'):false;");
                        return res.VariantType == Variant.Type.Bool && res.AsBool();
                    }
                    return false;
                }
                string path = SlotPath(slot);
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path) && new FileInfo(path).Length > 16)
                {
                    try
                    {
                        string prev = File.ReadAllText(path);
                        if (WorldSaveCodec.DeserializeMeta(prev) != null)
                            File.Copy(path, path + ".bak", overwrite: true);
                    }
                    catch { /* preserve existing .bak if previous slot was corrupted */ }
                }
                File.Move(tmp, path, overwrite: true);
                return true;
            }
            catch { return false; }
        }

        public string? LoadMatchSlot(int slot)
        {
            slot = Math.Clamp(slot, 0, SaveSlotCount - 1);
            try
            {
                if (IsWeb)
                {
                    var res = JavaScriptBridge.Eval($"window.__flStorageGet?window.__flStorageGet('{SlotKey(slot)}'):'';");
                    string? raw = res.VariantType == Variant.Type.String && !string.IsNullOrWhiteSpace(res.AsString()) ? res.AsString() : null;
                    return raw != null && WorldSaveCodec.DeserializeMeta(raw) != null ? raw : null;
                }
                string path = SlotPath(slot);
                if (File.Exists(path))
                {
                    string txt = File.ReadAllText(path);
                    if (!string.IsNullOrWhiteSpace(txt) && WorldSaveCodec.DeserializeMeta(txt) != null)
                        return txt;
                }
                if (File.Exists(path + ".bak"))
                {
                    string bak = File.ReadAllText(path + ".bak");
                    if (!string.IsNullOrWhiteSpace(bak) && WorldSaveCodec.DeserializeMeta(bak) != null)
                        return bak;
                }
                return null;
            }
            catch { return null; }
        }

        public string? LoadMatchSlotBackup(int slot)
        {
            if (IsWeb) return null;
            slot = Math.Clamp(slot, 0, SaveSlotCount - 1);
            try
            {
                string bakPath = SlotPath(slot) + ".bak";
                if (!File.Exists(bakPath)) return null;
                string bak = File.ReadAllText(bakPath);
                return !string.IsNullOrWhiteSpace(bak) ? bak : null;
            }
            catch { return null; }
        }

        public void DeleteMatchSlot(int slot)
        {
            slot = Math.Clamp(slot, 0, SaveSlotCount - 1);
            try
            {
                if (IsWeb)
                {
                    JavaScriptBridge.Eval($"window.__flStorageRemove?window.__flStorageRemove('{SlotKey(slot)}'):(window.__flStorageSet&&window.__flStorageSet('{SlotKey(slot)}',''));");
                    return;
                }
                string path = SlotPath(slot);
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            }
            catch { /* ignore cleanup errors */ }
        }

        public SaveSlotMeta?[] ListSaveSlotMetas()
        {
            var metas = new SaveSlotMeta?[SaveSlotCount];
            for (int i = 0; i < SaveSlotCount; i++)
            {
                string? json = LoadMatchSlot(i);
                if (!string.IsNullOrWhiteSpace(json))
                    metas[i] = WorldSaveCodec.DeserializeMeta(json);
            }
            return metas;
        }

        public bool HasAnySaveSlot()
        {
            for (int i = 0; i < SaveSlotCount; i++)
            {
                string? json = LoadMatchSlot(i);
                if (!string.IsNullOrWhiteSpace(json) && WorldSaveCodec.DeserializeMeta(json) != null) return true;
            }
            return false;
        }

        public void Save()
        {
            try
            {
                string json = JsonSerializer.Serialize(Data, PlayerProfileJsonContext.Default.PlayerProfileData);
                if (IsWeb)
                {
                    string escaped = EscapeJsString(json);
                    var ok = JavaScriptBridge.Eval($"window.__flStorageSet?window.__flStorageSet('{SaveKey}','{escaped}'):false;");
                    if (!(ok.VariantType == Variant.Type.Bool && ok.AsBool()))
                    {
                        JavaScriptBridge.Eval("window.__flStorageRemove&&window.__flStorageRemove('latest_replay');");
                        ok = JavaScriptBridge.Eval($"window.__flStorageSet?window.__flStorageSet('{SaveKey}','{escaped}'):false;");
                        if (!(ok.VariantType == Variant.Type.Bool && ok.AsBool()))
                        {
                            JavaScriptBridge.Eval("window.__flStorageRemove&&window.__flStorageRemove('save_slot_0');");
                            JavaScriptBridge.Eval($"window.__flStorageSet&&window.__flStorageSet('{SaveKey}','{escaped}');");
                        }
                    }
                    return;
                }
                string path = SavePath;
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path) && TryParseProfile(File.ReadAllText(path)) != null) File.Copy(path, path + ".bak", overwrite: true);
                File.Move(tmp, path, overwrite: true);
            }
            catch
            {
                // Keep gameplay uninterrupted on read-only paths
            }
        }
    }
}
