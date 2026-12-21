using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Rendering
{
    /// <summary>
    /// Zero-GC registry of Forsaken Lords' 14 hand-painted Nano Banana fantasy sprites
    /// paired with fantasy_sprite.gdshader.
    /// </summary>
    public static class SpriteVault
    {
        private static bool _loaded;

        public static Texture2D? UnitPeasant { get; private set; }
        public static Texture2D? UnitFootman { get; private set; }
        public static Texture2D? UnitArcher { get; private set; }
        public static Texture2D? UnitAcolyte { get; private set; }
        public static Texture2D? UnitLieutenant { get; private set; }

        public static Texture2D? BldKeep { get; private set; }
        public static Texture2D? BldHovel { get; private set; }
        public static Texture2D? BldLumberMill { get; private set; }
        public static Texture2D? BldBarracks { get; private set; }
        public static Texture2D? BldArcheryRange { get; private set; }
        public static Texture2D? BldArcaneSanctum { get; private set; }
        public static Texture2D? BldWatchtower { get; private set; }

        public static Texture2D? PropPineCluster { get; private set; }
        public static Texture2D? PropOreVein { get; private set; }

        public static Shader? FantasySpriteShader { get; private set; }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            UnitPeasant = LoadTex("res://Assets/Sprites/units/unit_peasant.png");
            UnitFootman = LoadTex("res://Assets/Sprites/units/unit_footman.png");
            UnitArcher = LoadTex("res://Assets/Sprites/units/unit_archer.png");
            UnitAcolyte = LoadTex("res://Assets/Sprites/units/unit_acolyte.png");
            UnitLieutenant = LoadTex("res://Assets/Sprites/units/unit_lieutenant.png");

            BldKeep = LoadTex("res://Assets/Sprites/buildings/bld_keep.png");
            BldHovel = LoadTex("res://Assets/Sprites/buildings/bld_hovel.png");
            BldLumberMill = LoadTex("res://Assets/Sprites/buildings/bld_lumber_mill.png");
            BldBarracks = LoadTex("res://Assets/Sprites/buildings/bld_barracks.png");
            BldArcheryRange = LoadTex("res://Assets/Sprites/buildings/bld_archery_range.png");
            BldArcaneSanctum = LoadTex("res://Assets/Sprites/buildings/bld_arcane_sanctum.png");
            BldWatchtower = LoadTex("res://Assets/Sprites/buildings/bld_watchtower.png");

            PropPineCluster = LoadTex("res://Assets/Sprites/props/prop_pine_cluster.png");
            PropOreVein = LoadTex("res://Assets/Sprites/props/prop_ore_vein.png");

            FantasySpriteShader = ResourceLoader.Exists("res://Shaders/fantasy_sprite.gdshader")
                ? GD.Load<Shader>("res://Shaders/fantasy_sprite.gdshader")
                : null;
        }

        public static Texture2D? ForUnit(UnitType type, bool isLieutenant)
        {
            EnsureLoaded();
            if (isLieutenant && UnitLieutenant != null)
                return UnitLieutenant;

            return type switch
            {
                UnitType.Peasant => UnitPeasant,
                UnitType.Footman => UnitFootman,
                UnitType.Archer => UnitArcher,
                UnitType.Acolyte => UnitAcolyte,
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
                _ => BldHovel
            };
        }

        private static Texture2D? LoadTex(string path) =>
            ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
