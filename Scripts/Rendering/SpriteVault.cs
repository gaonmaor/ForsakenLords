using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Rendering
{
    /// <summary>
    /// Zero-GC registry of Forsaken Lords' hand-painted fantasy sprites paired with fantasy_sprite.gdshader.
    /// Automatically falls back gracefully when an optional Tier 2/Hero sprite isn't yet dropped in.
    /// </summary>
    public static class SpriteVault
    {
        private static bool _loaded;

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

        public static Texture2D? BldKeep { get; private set; }
        public static Texture2D? BldHovel { get; private set; }
        public static Texture2D? BldLumberMill { get; private set; }
        public static Texture2D? BldBarracks { get; private set; }
        public static Texture2D? BldArcheryRange { get; private set; }
        public static Texture2D? BldArcaneSanctum { get; private set; }
        public static Texture2D? BldWatchtower { get; private set; }
        public static Texture2D? BldBlacksmith { get; private set; }
        public static Texture2D? BldAltar { get; private set; }

        public static Texture2D? PropPineCluster { get; private set; }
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
            PropOreVein = LoadTex("res://Assets/Sprites/props/prop_ore_vein.png");
            PropRelicChest = LoadTex("res://Assets/Sprites/props/prop_relic_chest.png");

            FantasySpriteShader = ResourceLoader.Exists("res://Shaders/fantasy_sprite.gdshader")
                ? GD.Load<Shader>("res://Shaders/fantasy_sprite.gdshader")
                : null;
        }

        public static Texture2D? ForUnit(UnitEntity u)
        {
            EnsureLoaded();
            if (u.IsHero)
            {
                Texture2D? h = u.HeroLineage switch
                {
                    HeroLineage.Warlord => HeroWarlord,
                    HeroLineage.Shadowstalker => HeroShadowstalker,
                    HeroLineage.Archmage => HeroArchmage,
                    _ => UnitCommander ?? UnitLieutenant
                };
                if (h != null) return h;
            }
            if (u.IsCommander && UnitCommander != null) return UnitCommander;
            if (u.IsLieutenant && UnitLieutenant != null) return UnitLieutenant;

            return u.Type switch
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
