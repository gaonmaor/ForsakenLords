using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Rendering
{
    /// <summary>
    /// Zero-GC registry of Forsaken Lords' hand-painted fantasy sprites (front, back-3/4,
    /// attack/cast/action poses, buildings, and props) paired with fantasy_sprite.gdshader.
    /// Gracefully falls back to front sprites when an optional pose variant isn't present.
    /// </summary>
    public static class SpriteVault
    {
        private static bool _loaded;

        // Front / base unit sprites
        public static Texture2D? UnitPeasant { get; private set; }
        public static Texture2D? UnitFootman { get; private set; }
        public static Texture2D? UnitArcher { get; private set; }
        public static Texture2D? UnitAcolyte { get; private set; }
        public static Texture2D? UnitWarden { get; private set; }
        public static Texture2D? UnitTemplar { get; private set; }
        public static Texture2D? UnitSpellbow { get; private set; }
        public static Texture2D? UnitChampion { get; private set; }
        public static Texture2D? UnitLieutenant { get; private set; }
        public static Texture2D? UnitCommander { get; private set; }

        public static Texture2D? HeroWarlord { get; private set; }
        public static Texture2D? HeroShadowstalker { get; private set; }
        public static Texture2D? HeroArchmage { get; private set; }
        public static Texture2D? HeroDreadlord { get; private set; }

        // Back-3/4 directional sprites (walking North / away from camera)
        public static Texture2D? UnitPeasantBack { get; private set; }
        public static Texture2D? UnitFootmanBack { get; private set; }
        public static Texture2D? UnitArcherBack { get; private set; }
        public static Texture2D? UnitAcolyteBack { get; private set; }
        public static Texture2D? UnitWardenBack { get; private set; }
        public static Texture2D? UnitTemplarBack { get; private set; }
        public static Texture2D? UnitSpellbowBack { get; private set; }
        public static Texture2D? UnitChampionBack { get; private set; }
        public static Texture2D? UnitLieutenantBack { get; private set; }
        public static Texture2D? UnitCommanderBack { get; private set; }

        public static Texture2D? HeroWarlordBack { get; private set; }
        public static Texture2D? HeroShadowstalkerBack { get; private set; }
        public static Texture2D? HeroArchmageBack { get; private set; }

        // Action / Attack / Cast pose sprites
        public static Texture2D? UnitPeasantAction { get; private set; }
        public static Texture2D? UnitPeasantMine { get; private set; }
        public static Texture2D? UnitPeasantBuild { get; private set; }
        public static Texture2D? UnitFootmanAttack { get; private set; }
        public static Texture2D? UnitArcherAttack { get; private set; }
        public static Texture2D? UnitAcolyteCast { get; private set; }
        public static Texture2D? UnitWardenAttack { get; private set; }
        public static Texture2D? UnitTemplarAttack { get; private set; }
        public static Texture2D? UnitSpellbowAttack { get; private set; }
        public static Texture2D? UnitChampionAttack { get; private set; }
        public static Texture2D? UnitLieutenantAttack { get; private set; }
        public static Texture2D? UnitCommanderAttack { get; private set; }
        public static Texture2D? HeroWarlordAttack { get; private set; }
        public static Texture2D? HeroShadowstalkerAttack { get; private set; }
        public static Texture2D? HeroArchmageCast { get; private set; }

        // Buildings
        public static Texture2D? BldKeep { get; private set; }
        public static Texture2D? BldHovel { get; private set; }
        public static Texture2D? BldLumberMill { get; private set; }
        public static Texture2D? BldBarracks { get; private set; }
        public static Texture2D? BldArcheryRange { get; private set; }
        public static Texture2D? BldArcaneSanctum { get; private set; }
        public static Texture2D? BldWatchtower { get; private set; }
        public static Texture2D? BldBlacksmith { get; private set; }
        public static Texture2D? BldAltar { get; private set; }

        // Props & Environment Flora / Terrain
        public static Texture2D? PropPineCluster { get; private set; }
        public static Texture2D? PropOakTree { get; private set; }
        public static Texture2D? PropAncientPine { get; private set; }
        public static Texture2D? PropTreeStump { get; private set; }
        public static Texture2D? PropBoulderMossy { get; private set; }
        public static Texture2D? PropRiverRocks { get; private set; }
        public static Texture2D? PropGrassTuft { get; private set; }
        public static Texture2D? PropWildflowerBush { get; private set; }
        public static Texture2D? PropRuinedPillar { get; private set; }
        public static Texture2D? PropOreVein { get; private set; }
        public static Texture2D? PropRelicChest { get; private set; }

        public static Shader? FantasySpriteShader { get; private set; }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            UnitPeasant = LoadTex("res://Assets/Sprites/units/unit_peasant.png");
            UnitFootman = LoadTex("res://Assets/Sprites/units/unit_footman.png");
            UnitArcher = LoadTex("res://Assets/Sprites/units/unit_archer.png");
            UnitAcolyte = LoadTex("res://Assets/Sprites/units/unit_acolyte.png");
            UnitWarden = LoadTex("res://Assets/Sprites/units/unit_warden.png");
            UnitTemplar = LoadTex("res://Assets/Sprites/units/unit_templar.png");
            UnitSpellbow = LoadTex("res://Assets/Sprites/units/unit_spellbow.png");
            UnitChampion = LoadTex("res://Assets/Sprites/units/unit_champion.png");
            UnitLieutenant = LoadTex("res://Assets/Sprites/units/unit_lieutenant.png");
            UnitCommander = LoadTex("res://Assets/Sprites/units/unit_commander.png");

            HeroWarlord = LoadTex("res://Assets/Sprites/units/hero_warlord.png");
            HeroShadowstalker = LoadTex("res://Assets/Sprites/units/hero_shadowstalker.png");
            HeroArchmage = LoadTex("res://Assets/Sprites/units/hero_archmage.png");
            HeroDreadlord = LoadTex("res://Assets/Sprites/units/hero_dreadlord.png");

            UnitPeasantBack = LoadTex("res://Assets/Sprites/units/unit_peasant_back.png");
            UnitFootmanBack = LoadTex("res://Assets/Sprites/units/unit_footman_back.png");
            UnitArcherBack = LoadTex("res://Assets/Sprites/units/unit_archer_back.png");
            UnitAcolyteBack = LoadTex("res://Assets/Sprites/units/unit_acolyte_back.png");
            UnitWardenBack = LoadTex("res://Assets/Sprites/units/unit_warden_back.png");
            UnitTemplarBack = LoadTex("res://Assets/Sprites/units/unit_templar_back.png");
            UnitSpellbowBack = LoadTex("res://Assets/Sprites/units/unit_spellbow_back.png");
            UnitChampionBack = LoadTex("res://Assets/Sprites/units/unit_champion_back.png");
            UnitLieutenantBack = LoadTex("res://Assets/Sprites/units/unit_lieutenant_back.png");
            UnitCommanderBack = LoadTex("res://Assets/Sprites/units/unit_commander_back.png");

            HeroWarlordBack = LoadTex("res://Assets/Sprites/units/hero_warlord_back.png");
            HeroShadowstalkerBack = LoadTex("res://Assets/Sprites/units/hero_shadowstalker_back.png");
            HeroArchmageBack = LoadTex("res://Assets/Sprites/units/hero_archmage_back.png");

            UnitPeasantAction = LoadTex("res://Assets/Sprites/units/unit_peasant_action.png");
            UnitPeasantMine = LoadTex("res://Assets/Sprites/units/unit_peasant_mine.png");
            UnitPeasantBuild = LoadTex("res://Assets/Sprites/units/unit_peasant_build.png");
            UnitFootmanAttack = LoadTex("res://Assets/Sprites/units/unit_footman_attack.png");
            UnitArcherAttack = LoadTex("res://Assets/Sprites/units/unit_archer_attack.png");
            UnitAcolyteCast = LoadTex("res://Assets/Sprites/units/unit_acolyte_cast.png");
            UnitWardenAttack = LoadTex("res://Assets/Sprites/units/unit_warden_attack.png");
            UnitTemplarAttack = LoadTex("res://Assets/Sprites/units/unit_templar_attack.png");
            UnitSpellbowAttack = LoadTex("res://Assets/Sprites/units/unit_spellbow_attack.png");
            UnitChampionAttack = LoadTex("res://Assets/Sprites/units/unit_champion_attack.png");
            UnitLieutenantAttack = LoadTex("res://Assets/Sprites/units/unit_lieutenant_attack.png");
            UnitCommanderAttack = LoadTex("res://Assets/Sprites/units/unit_commander_attack.png");
            HeroWarlordAttack = LoadTex("res://Assets/Sprites/units/hero_warlord_attack.png");
            HeroShadowstalkerAttack = LoadTex("res://Assets/Sprites/units/hero_shadowstalker_attack.png");
            HeroArchmageCast = LoadTex("res://Assets/Sprites/units/hero_archmage_cast.png");

            BldKeep = LoadTex("res://Assets/Sprites/buildings/bld_keep.png");
            BldHovel = LoadTex("res://Assets/Sprites/buildings/bld_hovel.png");
            BldLumberMill = LoadTex("res://Assets/Sprites/buildings/bld_lumber_mill.png");
            BldBarracks = LoadTex("res://Assets/Sprites/buildings/bld_barracks.png");
            BldArcheryRange = LoadTex("res://Assets/Sprites/buildings/bld_archery_range.png");
            BldArcaneSanctum = LoadTex("res://Assets/Sprites/buildings/bld_arcane_sanctum.png");
            BldWatchtower = LoadTex("res://Assets/Sprites/buildings/bld_watchtower.png");
            BldBlacksmith = LoadTex("res://Assets/Sprites/buildings/bld_blacksmith.png");
            BldAltar = LoadTex("res://Assets/Sprites/buildings/bld_altar.png");

            PropPineCluster = LoadTex("res://Assets/Sprites/props/prop_pine_cluster.png");
            PropOakTree = LoadTex("res://Assets/Sprites/props/prop_oak_tree.png");
            PropAncientPine = LoadTex("res://Assets/Sprites/props/prop_ancient_pine.png");
            PropTreeStump = LoadTex("res://Assets/Sprites/props/prop_tree_stump.png");
            PropBoulderMossy = LoadTex("res://Assets/Sprites/props/prop_boulder_mossy.png");
            PropRiverRocks = LoadTex("res://Assets/Sprites/props/prop_river_rocks.png");
            PropGrassTuft = LoadTex("res://Assets/Sprites/props/prop_grass_tuft.png");
            PropWildflowerBush = LoadTex("res://Assets/Sprites/props/prop_wildflower_bush.png");
            PropRuinedPillar = LoadTex("res://Assets/Sprites/props/prop_ruined_pillar.png");
            PropOreVein = LoadTex("res://Assets/Sprites/props/prop_ore_vein.png");
            PropRelicChest = LoadTex("res://Assets/Sprites/props/prop_relic_chest.png");

            FantasySpriteShader = ResourceLoader.Exists("res://Shaders/fantasy_sprite.gdshader")
                ? GD.Load<Shader>("res://Shaders/fantasy_sprite.gdshader")
                : null;
        }

        public static Texture2D? ForUnit(UnitEntity u)
        {
            EnsureLoaded();
            if (u.IsHero && u.Faction == FactionId.Enemy && HeroDreadlord != null)
                return HeroDreadlord;
            return ForUnitArchetype(u.Type, u.Rank, u.IsHero ? u.HeroLineage : HeroLineage.None);
        }

        public static Texture2D? ForUnitType(UnitType type) => type switch
        {
            UnitType.Peasant => UnitPeasant,
            UnitType.Footman => UnitFootman,
            UnitType.Archer => UnitArcher,
            UnitType.Acolyte => UnitAcolyte,
            UnitType.Warden => UnitWarden ?? UnitFootman,
            UnitType.Templar => UnitTemplar ?? UnitLieutenant ?? UnitFootman,
            UnitType.Spellbow => UnitSpellbow ?? UnitArcher,
            UnitType.Champion => UnitChampion ?? UnitCommander ?? UnitFootman,
            _ => UnitPeasant
        };

        public static Texture2D? ForHeroLineage(HeroLineage lineage) => lineage switch
        {
            HeroLineage.Warlord => HeroWarlord ?? UnitCommander ?? UnitLieutenant,
            HeroLineage.Shadowstalker => HeroShadowstalker ?? UnitArcher,
            HeroLineage.Archmage => HeroArchmage ?? UnitAcolyte,
            _ => UnitCommander ?? UnitLieutenant
        };

        public static Texture2D? ForUnitDirectional(UnitEntity u, bool facingNorth, bool inActionPose, TileKind? gatherTileKind = null)
        {
            EnsureLoaded();
            if (u.IsHero && u.Faction == FactionId.Enemy && HeroDreadlord != null)
                return HeroDreadlord;
            if (inActionPose && !facingNorth)
            {
                Texture2D? act;
                if (u.IsHero)
                {
                    act = u.HeroLineage switch
                    {
                        HeroLineage.Warlord => HeroWarlordAttack,
                        HeroLineage.Shadowstalker => HeroShadowstalkerAttack,
                        HeroLineage.Archmage => HeroArchmageCast,
                        _ => UnitCommanderAttack ?? UnitLieutenantAttack
                    };
                }
                else if (u.IsCommander)
                {
                    act = UnitCommanderAttack ?? UnitLieutenantAttack;
                }
                else if (u.IsLieutenant)
                {
                    act = UnitLieutenantAttack ?? UnitFootmanAttack;
                }
                else if (u.Type == UnitType.Peasant)
                {
                    act = u.State == UnitState.Building
                        ? (UnitPeasantBuild ?? UnitPeasantAction)
                        : (gatherTileKind == TileKind.OreVein ? (UnitPeasantMine ?? UnitPeasantAction) : UnitPeasantAction);
                }
                else
                {
                    act = u.Type switch
                    {
                        UnitType.Footman => UnitFootmanAttack,
                        UnitType.Archer => UnitArcherAttack,
                        UnitType.Acolyte => UnitAcolyteCast,
                        UnitType.Warden => UnitWardenAttack ?? UnitFootmanAttack,
                        UnitType.Templar => UnitTemplarAttack ?? UnitLieutenantAttack,
                        UnitType.Spellbow => UnitSpellbowAttack ?? UnitArcherAttack,
                        UnitType.Champion => UnitChampionAttack ?? UnitCommanderAttack,
                        _ => null
                    };
                }
                if (act != null) return act;
            }

            if (facingNorth)
            {
                if (u.IsHero)
                {
                    Texture2D? hb = u.HeroLineage switch
                    {
                        HeroLineage.Warlord => HeroWarlordBack,
                        HeroLineage.Shadowstalker => HeroShadowstalkerBack,
                        HeroLineage.Archmage => HeroArchmageBack,
                        _ => UnitCommanderBack ?? UnitLieutenantBack
                    };
                    if (hb != null) return hb;
                }
                if (u.IsCommander && UnitCommanderBack != null) return UnitCommanderBack;
                if (u.IsLieutenant && UnitLieutenantBack != null) return UnitLieutenantBack;
                Texture2D? ub = u.Type switch
                {
                    UnitType.Peasant => UnitPeasantBack,
                    UnitType.Footman => UnitFootmanBack,
                    UnitType.Archer => UnitArcherBack,
                    UnitType.Acolyte => UnitAcolyteBack,
                    UnitType.Warden => UnitWardenBack ?? UnitFootmanBack,
                    UnitType.Templar => UnitTemplarBack ?? UnitLieutenantBack ?? UnitFootmanBack,
                    UnitType.Spellbow => UnitSpellbowBack ?? UnitArcherBack,
                    UnitType.Champion => UnitChampionBack ?? UnitCommanderBack ?? UnitFootmanBack,
                    _ => UnitPeasantBack
                };
                if (ub != null) return ub;
            }

            return ForUnit(u);
        }

        public static Texture2D? ForCorpse(UnitType type, OfficerRank rank, HeroLineage lineage) =>
            ForUnitArchetype(type, rank, lineage);

        private static Texture2D? ForUnitArchetype(UnitType type, OfficerRank rank, HeroLineage lineage)
        {
            EnsureLoaded();
            if (lineage != HeroLineage.None)
            {
                Texture2D? h = ForHeroLineage(lineage);
                if (h != null) return h;
            }
            if (rank == OfficerRank.Commander && UnitCommander != null) return UnitCommander;
            if (rank == OfficerRank.Lieutenant && UnitLieutenant != null) return UnitLieutenant;
            return ForUnitType(type);
        }

        public static Texture2D? ForBuilding(BuildingType type)
        {
            EnsureLoaded();
            return type switch
            {
                BuildingType.Keep => BldKeep,
                BuildingType.Hovel => BldHovel,
                BuildingType.LumberMill => BldLumberMill,
                BuildingType.Barracks => BldBarracks,
                BuildingType.ArcheryRange => BldArcheryRange,
                BuildingType.ArcaneSanctum => BldArcaneSanctum,
                BuildingType.Watchtower => BldWatchtower,
                BuildingType.Blacksmith => BldBlacksmith ?? BldBarracks,
                BuildingType.AltarOfLords => BldAltar ?? BldArcaneSanctum,
                _ => BldHovel
            };
        }

        private static Texture2D? LoadTex(string path) =>
            ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
