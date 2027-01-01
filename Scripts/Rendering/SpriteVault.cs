using ForsakenLords.Core;
using Godot;

namespace ForsakenLords.Rendering
{
    public enum WalkSheetLayout
    {
        /// <summary>Row 0 = Front-3/4 (S/SE/SW), Row 1 = Back-3/4 (N/NE/NW).</summary>
        TwoDir = 2,
        /// <summary>Row 0 = Front-3/4 (S/SE/SW), Row 1 = Side (E/W), Row 2 = Back-3/4 (N/NE/NW).</summary>
        ThreeDir = 3,
        /// <summary>Warcraft-2 5-direction sheet: Row 0=S, 1=SE, 2=E, 3=NE, 4=N (mirrored horizontally for W/SW/NW).</summary>
        FiveDir = 5
    }

    public sealed class UnitWalkSheet
    {
        public Texture2D Texture { get; }
        public int Cols { get; }
        public int Rows { get; }
        public WalkSheetLayout Layout { get; }
        public float StridePixels { get; }

        public UnitWalkSheet(Texture2D texture, int cols, int rows, WalkSheetLayout layout, float stridePixels = 32f)
        {
            Texture = texture;
            Cols = cols;
            Rows = rows;
            Layout = layout;
            StridePixels = stridePixels;
        }
    }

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
        public static Texture2D? UnitKnightRider { get; private set; }
        public static Texture2D? UnitHorseArcher { get; private set; }
        public static Texture2D? UnitPaladinRider { get; private set; }
        public static Texture2D? UnitBallista { get; private set; }
        public static Texture2D? UnitBallistaFired { get; private set; }
        public static Texture2D? UnitDragon { get; private set; }
        public static Texture2D? UnitDragonFlyDown { get; private set; }
        public static Texture2D? UnitDragonBreath { get; private set; }
        public static Texture2D? UnitBerserker { get; private set; }
        public static Texture2D? UnitCrossbowman { get; private set; }
        public static Texture2D? UnitWarlock { get; private set; }
        public static Texture2D? UnitCatapult { get; private set; }
        public static Texture2D? UnitGryphonRider { get; private set; }
        public static Texture2D? UnitXenoDrone { get; private set; }
        public static Texture2D? UnitXenoScytheling { get; private set; }
        public static Texture2D? UnitXenoSpitter { get; private set; }
        public static Texture2D? UnitXenoRavager { get; private set; }
        public static Texture2D? UnitXenoMutalisk { get; private set; }
        public static Texture2D? UnitXenoCerebrate { get; private set; }
        public static Texture2D? UnitXenoBileBomber { get; private set; }
        public static Texture2D? UnitXenoSporeLurker { get; private set; }
        public static Texture2D? UnitXenoBroodQueen { get; private set; }
        public static Texture2D? UnitXenoHiveLeviathan { get; private set; }
        public static Texture2D? UnitNeutralForestGolem { get; private set; }
        public static Texture2D? UnitNeutralForestGolemAttack { get; private set; }
        public static Texture2D? UnitNeutralForestGolemWindup { get; private set; }
        public static Texture2D? UnitNeutralEmberDrake { get; private set; }
        public static Texture2D? UnitNeutralEmberDrakeBreath { get; private set; }
        public static Texture2D? UnitNeutralEmberDrakeDown { get; private set; }
        public static Texture2D? UnitNeutralVoidStalker { get; private set; }
        public static Texture2D? UnitNeutralVoidStalkerAttack { get; private set; }
        public static Texture2D? UnitNeutralVoidStalkerPhase { get; private set; }
        public static Texture2D? UnitNeutralBoneColossus { get; private set; }
        public static Texture2D? UnitNeutralBoneColossusAttack { get; private set; }
        public static Texture2D? UnitNeutralBoneColossusWindup { get; private set; }
        // v1.1.4 New Playable Units & Living World Monsters
        public static Texture2D? UnitSapper { get; private set; }
        public static Texture2D? UnitSapperBack { get; private set; }
        public static Texture2D? UnitSapperAttack { get; private set; }
        public static Texture2D? UnitSapperAttackBack { get; private set; }
        public static Texture2D? UnitXenoBroodlord { get; private set; }
        public static Texture2D? UnitXenoBroodlordDown { get; private set; }
        public static Texture2D? UnitXenoBroodlordAttack { get; private set; }
        public static Texture2D? UnitXenoBroodlordAttackBack { get; private set; }
        public static Texture2D? UnitNeutralDireWolf { get; private set; }
        public static Texture2D? UnitNeutralDireWolfBack { get; private set; }
        public static Texture2D? UnitNeutralDireWolfAttack { get; private set; }
        public static Texture2D? UnitNeutralCrystalBasilisk { get; private set; }
        public static Texture2D? UnitNeutralCrystalBasiliskBack { get; private set; }
        public static Texture2D? UnitNeutralCrystalBasiliskAttack { get; private set; }
        public static Texture2D? UnitNeutralMagmaBehemoth { get; private set; }
        public static Texture2D? UnitNeutralMagmaBehemothBack { get; private set; }
        public static Texture2D? UnitNeutralMagmaBehemothWindup { get; private set; }
        public static Texture2D? UnitNeutralMagmaBehemothAttack { get; private set; }
        public static Texture2D? UnitRoyalGuard { get; private set; }
        public static Texture2D? UnitRoyalGuardBack { get; private set; }
        public static Texture2D? UnitRoyalGuardAttack { get; private set; }
        public static Texture2D? UnitRoyalGuardAttackBack { get; private set; }
        public static Texture2D? UnitXenoVoidStinger { get; private set; }
        public static Texture2D? UnitXenoVoidStingerBack { get; private set; }
        public static Texture2D? UnitXenoVoidStingerAttack { get; private set; }
        public static Texture2D? UnitXenoVoidStingerAttackBack { get; private set; }
        public static Texture2D? UnitXenoCharger { get; private set; }
        public static Texture2D? UnitXenoChargerBack { get; private set; }
        public static Texture2D? UnitXenoMantis { get; private set; }
        public static Texture2D? UnitXenoMantisBack { get; private set; }
        public static Texture2D? UnitXenoMortar { get; private set; }
        public static Texture2D? UnitXenoMortarBack { get; private set; }
        public static Texture2D? UnitXenoShrieker { get; private set; }
        public static Texture2D? UnitXenoShriekerBack { get; private set; }
        public static Texture2D? UnitXenoBroodQueenCast { get; private set; }
        public static Texture2D? UnitXenoLeviathanAttack { get; private set; }
        public static Texture2D? UnitXenoDroneBack { get; private set; }
        public static Texture2D? UnitXenoScythelingBack { get; private set; }
        public static Texture2D? UnitXenoSpitterBack { get; private set; }
        public static Texture2D? UnitXenoRavagerBack { get; private set; }
        public static Texture2D? UnitXenoSporeLurkerBurrowed { get; private set; }
        public static Texture2D? UnitXenoBileBomberBack { get; private set; }
        public static Texture2D? UnitSunlanceAttack { get; private set; }
        public static Texture2D? UnitIronbreakerAttack { get; private set; }
        public static Texture2D? UnitArbalestAttack { get; private set; }
        public static Texture2D? UnitPyromancerCast { get; private set; }
        public static Texture2D? UnitXenoDroneGather { get; private set; }
        public static Texture2D? UnitXenoScythelingAttack { get; private set; }
        public static Texture2D? UnitXenoSpitterAttack { get; private set; }
        public static Texture2D? UnitXenoRavagerAttack { get; private set; }
        public static Texture2D? UnitXenoMutaliskDown { get; private set; }
        public static Texture2D? UnitXenoCerebrateCast { get; private set; }
        public static Texture2D? UnitGryphonFlyDown { get; private set; }
        public static Texture2D? UnitCatapultFired { get; private set; }
        public static Texture2D? UnitLieutenant { get; private set; }
        public static Texture2D? UnitCommander { get; private set; }
        public static Texture2D? UnitLtVanguard { get; private set; }
        public static Texture2D? UnitLtRuneblade { get; private set; }
        public static Texture2D? UnitLtAstral { get; private set; }
        public static Texture2D? UnitLtStormrider { get; private set; }

        public static Texture2D? HeroWarlord { get; private set; }
        public static Texture2D? HeroShadowstalker { get; private set; }
        public static Texture2D? HeroArchmage { get; private set; }
        public static Texture2D? HeroDreadlord { get; private set; }

        // Warcraft-2 style multi-frame directional walk-cycle sprite sheets (res://Assets/Sprites/sheets/walk_*.png)
        public static UnitWalkSheet? WalkFootman { get; private set; }
        public static UnitWalkSheet? WalkPeasant { get; private set; }
        public static UnitWalkSheet? WalkPeasantCarry { get; private set; }
        public static UnitWalkSheet? WalkPeasantCarryOre { get; private set; }
        public static UnitWalkSheet? WalkArcher { get; private set; }
        public static UnitWalkSheet? WalkAcolyte { get; private set; }
        public static UnitWalkSheet? WalkWarden { get; private set; }
        public static UnitWalkSheet? WalkTemplar { get; private set; }
        public static UnitWalkSheet? WalkSpellbow { get; private set; }
        public static UnitWalkSheet? WalkChampion { get; private set; }
        public static UnitWalkSheet? WalkIronbreaker { get; private set; }
        public static UnitWalkSheet? WalkArbalest { get; private set; }
        public static UnitWalkSheet? WalkPyromancer { get; private set; }
        public static UnitWalkSheet? WalkRoyalGuard { get; private set; }
        public static UnitWalkSheet? WalkSapper { get; private set; }
        public static UnitWalkSheet? WalkSunlance { get; private set; }
        public static UnitWalkSheet? WalkDawnstrider { get; private set; }
        public static UnitWalkSheet? WalkWindstrider { get; private set; }
        public static UnitWalkSheet? WalkLieutenant { get; private set; }
        public static UnitWalkSheet? WalkCommander { get; private set; }
        public static UnitWalkSheet? WalkLtVanguard { get; private set; }
        public static UnitWalkSheet? WalkLtRuneblade { get; private set; }
        public static UnitWalkSheet? WalkLtAstral { get; private set; }
        public static UnitWalkSheet? WalkLtStormrider { get; private set; }
        public static UnitWalkSheet? WalkHeroWarlord { get; private set; }
        public static UnitWalkSheet? WalkHeroShadowstalker { get; private set; }
        public static UnitWalkSheet? WalkHeroArchmage { get; private set; }
        public static UnitWalkSheet? WalkHeroDreadlord { get; private set; }
        public static UnitWalkSheet? WalkXenoDrone { get; private set; }
        public static UnitWalkSheet? WalkXenoDroneCarry { get; private set; }
        public static UnitWalkSheet? WalkXenoDroneCarryTimber { get; private set; }
        public static UnitWalkSheet? WalkXenoScytheling { get; private set; }
        public static UnitWalkSheet? WalkXenoSpitter { get; private set; }
        public static UnitWalkSheet? WalkXenoRavager { get; private set; }
        public static UnitWalkSheet? WalkXenoBileBomber { get; private set; }
        public static UnitWalkSheet? WalkXenoSporeLurker { get; private set; }
        public static UnitWalkSheet? WalkXenoBroodQueen { get; private set; }
        public static UnitWalkSheet? WalkXenoLeviathan { get; private set; }
        public static UnitWalkSheet? WalkXenoVoidStinger { get; private set; }
        public static UnitWalkSheet? WalkXenoCharger { get; private set; }
        public static UnitWalkSheet? WalkXenoMantis { get; private set; }
        public static UnitWalkSheet? WalkXenoMortar { get; private set; }
        public static UnitWalkSheet? WalkForestGolem { get; private set; }
        public static UnitWalkSheet? WalkBoneColossus { get; private set; }
        public static UnitWalkSheet? WalkVoidStalker { get; private set; }
        public static UnitWalkSheet? WalkMagmaBehemoth { get; private set; }
        public static UnitWalkSheet? WalkCrystalBasilisk { get; private set; }
        public static UnitWalkSheet? WalkDireWolf { get; private set; }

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
        public static Texture2D? UnitLtVanguardBack { get; private set; }
        public static Texture2D? UnitLtRunebladeBack { get; private set; }
        public static Texture2D? UnitLtAstralBack { get; private set; }

        public static Texture2D? HeroWarlordBack { get; private set; }
        public static Texture2D? HeroShadowstalkerBack { get; private set; }
        public static Texture2D? HeroArchmageBack { get; private set; }

        // Action / Windup / Attack / Carry / Cast pose sprites
        public static Texture2D? UnitPeasantChopUp { get; private set; }
        public static Texture2D? UnitPeasantMineUp { get; private set; }
        public static Texture2D? UnitPeasantCarry { get; private set; }
        public static Texture2D? UnitPeasantCarryOre { get; private set; }
        public static Texture2D? UnitPeasantCarryOreBack { get; private set; }
        public static Texture2D? UnitPeasantAction { get; private set; }
        public static Texture2D? UnitPeasantMine { get; private set; }
        public static Texture2D? UnitPeasantBuild { get; private set; }
        public static Texture2D? UnitFootmanWindup { get; private set; }
        public static Texture2D? UnitFootmanAttack { get; private set; }
        public static Texture2D? UnitArcherAttack { get; private set; }
        public static Texture2D? UnitAcolyteCast { get; private set; }
        public static Texture2D? UnitWardenAttack { get; private set; }
        public static Texture2D? UnitTemplarAttack { get; private set; }
        public static Texture2D? UnitSpellbowAttack { get; private set; }
        public static Texture2D? UnitChampionAttack { get; private set; }
        public static Texture2D? UnitChampionCast { get; private set; }
        public static Texture2D? UnitLieutenantAttack { get; private set; }
        public static Texture2D? UnitCommanderAttack { get; private set; }
        public static Texture2D? UnitLtVanguardAttack { get; private set; }
        public static Texture2D? UnitLtRunebladeAttack { get; private set; }
        public static Texture2D? UnitLtAstralAttack { get; private set; }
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
        public static Texture2D? BldStables { get; private set; }
        public static Texture2D? BldDragonRoost { get; private set; }
        public static Texture2D? BldSiegeWorkshop { get; private set; }
        public static Texture2D? BldXenoOverhive { get; private set; }
        public static Texture2D? BldXenoBroodPit { get; private set; }
        public static Texture2D? BldXenoSpawningPool { get; private set; }
        public static Texture2D? BldXenoSporeNest { get; private set; }
        public static Texture2D? BldXenoSpineCrawler { get; private set; }
        public static Texture2D? BldXenoBioSpire { get; private set; }
        public static Texture2D? BldXenoEvoChamber { get; private set; }
        public static Texture2D? BldXenoSporeCannon { get; private set; }
        public static Texture2D? BldXenoAbyssalDen { get; private set; }
        public static Texture2D? BldXenoChitinFoundry { get; private set; }
        public static Texture2D? BldXenoSynapseSpire { get; private set; }
        public static Texture2D? BldXenoMyceliumVat { get; private set; }
        public static Texture2D? BldKeepT2 { get; private set; }
        public static Texture2D? BldBarracksT2 { get; private set; }
        public static Texture2D? BldArcheryRangeT2 { get; private set; }
        public static Texture2D? BldBlacksmithT2 { get; private set; }
        public static Texture2D? BldStablesT2 { get; private set; }
        public static Texture2D? BldXenoSpawningPoolT2 { get; private set; }
        public static Texture2D? BldXenoSporeNestT2 { get; private set; }
        public static Texture2D? BldXenoEvoChamberT2 { get; private set; }
        public static Texture2D? BldXenoBioSpireT2 { get; private set; }
        public static Texture2D? BldHovelT2 { get; private set; }
        public static Texture2D? BldLumberMillT2 { get; private set; }
        public static Texture2D? BldArcaneSanctumT2 { get; private set; }
        public static Texture2D? BldAltarT2 { get; private set; }
        public static Texture2D? BldXenoBroodPitT2 { get; private set; }
        public static Texture2D? BldXenoAbyssalDenT2 { get; private set; }
        public static Texture2D? BldKeepT3 { get; private set; }
        public static Texture2D? BldXenoOverhiveT2 { get; private set; }
        public static Texture2D? BldXenoOverhiveT3 { get; private set; }
        public static Texture2D? BldWatchtowerFrost { get; private set; }
        public static Texture2D? BldWatchtowerCannon { get; private set; }
        public static Texture2D? BldXenoSpineVenom { get; private set; }
        public static Texture2D? BldXenoSporePlasma { get; private set; }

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
        public static Texture2D? PropBridgeFord { get; private set; }
        public static Texture2D? PropCampBanner { get; private set; }
        public static Texture2D? PropFallenLog { get; private set; }
        public static Texture2D? PropShrubBerry { get; private set; }
        public static Texture2D? PropLandmarkWatermill { get; private set; }
        public static Texture2D? PropLandmarkRuinedCastle { get; private set; }
        public static Texture2D? PropLandmarkVarionStatue { get; private set; }
        public static Texture2D? PropLandmarkCrashedPod { get; private set; }
        public static Texture2D? PropStarwardenRelay { get; private set; }
        public static Texture2D? PropBioCreepNode { get; private set; }
        public static Texture2D? PropStarwardenObelisk { get; private set; }
        public static Texture2D? PropObsidianSpire { get; private set; }
        public static Texture2D? PropLavaVent { get; private set; }
        public static Texture2D? PropAshTree { get; private set; }
        public static Texture2D? PropBonePile { get; private set; }
        public static Texture2D? PropShrineFountain { get; private set; }
        public static Texture2D? PropShrineFury { get; private set; }
        public static Texture2D? PropMerchantCamp { get; private set; }
        public static Texture2D? CritterSheep { get; private set; }
        public static Texture2D? CritterDeer { get; private set; }
        public static Texture2D? CritterRaven { get; private set; }
        public static Texture2D? CritterRavenFlap { get; private set; }
        public static Texture2D? CritterDeerGraze { get; private set; }
        public static Texture2D? PropOreVeinRich { get; private set; }
        public static Texture2D? PropCalderaBrazier { get; private set; }
        public static Texture2D? PropHighlandCairn { get; private set; }
        public static Texture2D? PropXenoRibcage { get; private set; }
        public static Texture2D? CritterBioBeetle { get; private set; }
        public static Texture2D? UnitGryphonAttack { get; private set; }
        public static Texture2D? UnitDawnstriderAttack { get; private set; }
        public static Texture2D? UnitWindstriderAttack { get; private set; }
        public static Texture2D? UnitLtStormriderAttack { get; private set; }
        public static Texture2D? HeroDreadlordAttack { get; private set; }
        public static Texture2D? UnitXenoMutaliskAttack { get; private set; }
        public static Texture2D? UnitXenoBileBomberAttack { get; private set; }
        public static Texture2D? UnitXenoBileBomberAttackBack { get; private set; }
        public static Texture2D? UnitXenoSporeLurkerAttack { get; private set; }
        public static Texture2D? UnitXenoCerebrateBack { get; private set; }
        public static Texture2D? UnitXenoBroodQueenBack { get; private set; }
        public static Texture2D? UnitXenoLeviathanBack { get; private set; }
        public static Texture2D? UnitXenoMutaliskBack { get; private set; }
        public static Texture2D? UnitXenoSporeLurkerBack { get; private set; }
        public static Texture2D? UnitSunlanceBack { get; private set; }
        public static Texture2D? UnitWindstriderBack { get; private set; }
        public static Texture2D? UnitDawnstriderBack { get; private set; }
        public static Texture2D? UnitIronbreakerBack { get; private set; }
        public static Texture2D? UnitArbalestBack { get; private set; }
        public static Texture2D? UnitPyromancerBack { get; private set; }
        public static Texture2D? HeroDreadlordBack { get; private set; }
        public static Texture2D? UnitDragonBack { get; private set; }
        public static Texture2D? UnitGryphonBack { get; private set; }
        public static Texture2D? UnitLtStormriderBack { get; private set; }
        public static Texture2D? UnitBallistaBack { get; private set; }
        public static Texture2D? UnitCatapultBack { get; private set; }
        public static Texture2D? UnitNeutralForestGolemBack { get; private set; }
        public static Texture2D? UnitNeutralEmberDrakeBack { get; private set; }
        public static Texture2D? UnitNeutralVoidStalkerBack { get; private set; }
        public static Texture2D? UnitNeutralBoneColossusBack { get; private set; }
        public static Texture2D? UnitXenoDroneAttack { get; private set; }

        // Seamless Hand-Painted Terrain Tiles (512x512 opaque)
        public static Texture2D? TileGrass { get; private set; }
        public static Texture2D? TileGrassLush { get; private set; }
        public static Texture2D? TileDirt { get; private set; }
        public static Texture2D? TileWater { get; private set; }
        public static Texture2D? TileStone { get; private set; }
        public static Texture2D? TileVolcanicRock { get; private set; }
        public static Texture2D? TileLava { get; private set; }

        // Ornate Medieval 9-Slice UI Frames & Glossy HUD Icons
        public static Texture2D? TitleKeyArt { get; private set; }
        public static Texture2D? UiPanelStone { get; private set; }
        public static Texture2D? UiBtnBevel { get; private set; }
        public static Texture2D? UiBtnCrownGold { get; private set; }
        public static Texture2D? UiBtnCrownSteel { get; private set; }
        public static Texture2D? UiBtnCrownCrimson { get; private set; }
        public static Texture2D? UiBtnCrownEmerald { get; private set; }
        public static Texture2D? UiBtnCrownArcane { get; private set; }
        public static Texture2D? UiBtnXenoChitin { get; private set; }
        public static Texture2D? UiSheetOrnate { get; private set; }
        public static Texture2D? UiPanelXeno { get; private set; }
        public static Texture2D? UiCrestDivider { get; private set; }
        public static Texture2D? IconMenuSettings { get; private set; }
        public static Texture2D? IconMenuAudio { get; private set; }
        public static Texture2D? IconMenuDisplay { get; private set; }
        public static Texture2D? IconMenuSave { get; private set; }
        public static Texture2D? IconMenuMedals { get; private set; }
        public static Texture2D? IconMenuTrophy { get; private set; }
        public static Texture2D? IconTimber { get; private set; }
        public static Texture2D? IconOre { get; private set; }
        public static Texture2D? IconPop { get; private set; }
        public static Texture2D? IconSun { get; private set; }
        public static Texture2D? IconMoon { get; private set; }
        public static Texture2D? IconWeatherRain { get; private set; }
        public static Texture2D? IconCmdGuard { get; private set; }
        public static Texture2D? IconCmdHold { get; private set; }
        public static Texture2D? IconCmdHunt { get; private set; }
        public static Texture2D? IconCmdAttack { get; private set; }
        public static Texture2D? IconCmdMove { get; private set; }
        public static Texture2D? IconCmdRally { get; private set; }
        public static Texture2D? IconCmdCrown { get; private set; }
        public static Texture2D? IconDutyBuild { get; private set; }
        public static Texture2D? IconUpgWeapon { get; private set; }
        public static Texture2D? IconUpgArmor { get; private set; }
        public static Texture2D? IconRelicFang { get; private set; }
        public static Texture2D? IconRelicBannerHaste { get; private set; }
        public static Texture2D? IconRelicAegisShard { get; private set; }
        public static Texture2D? IconRelicCrown { get; private set; }
        public static Texture2D? PortraitAldric { get; private set; }
        public static Texture2D? PortraitLyra { get; private set; }
        public static Texture2D? PortraitBram { get; private set; }
        public static Texture2D? PortraitKael { get; private set; }
        public static Texture2D? PortraitKraxthul { get; private set; }
        public static Texture2D? PortraitVexara { get; private set; }
        public static Texture2D? PortraitForestGolem { get; private set; }
        public static Texture2D? PortraitEmberDrake { get; private set; }
        public static Texture2D? PortraitVoidStalker { get; private set; }
        public static Texture2D? PortraitBoneColossus { get; private set; }
        public static Texture2D? PortraitWarlord { get; private set; }
        public static Texture2D? PortraitShadowstalker { get; private set; }
        public static Texture2D? PortraitArchmage { get; private set; }
        public static Texture2D? PortraitDreadlord { get; private set; }
        public static Texture2D? PortraitApexBehemoth { get; private set; }
        public static Texture2D? PortraitVenomMatriarch { get; private set; }
        public static Texture2D? PortraitBroodSovereign { get; private set; }
        public static Texture2D? PortraitElderCerebrate { get; private set; }
        public static Texture2D? PortraitSapper { get; private set; }
        public static Texture2D? PortraitBroodlord { get; private set; }
        public static Texture2D? PortraitDireWolf { get; private set; }
        public static Texture2D? PortraitCrystalBasilisk { get; private set; }
        public static Texture2D? PortraitMagmaBehemoth { get; private set; }
        public static Texture2D? PortraitPeasant { get; private set; }
        public static Texture2D? PortraitFootman { get; private set; }
        public static Texture2D? PortraitArcher { get; private set; }
        public static Texture2D? PortraitAcolyte { get; private set; }
        public static Texture2D? PortraitWarden { get; private set; }
        public static Texture2D? PortraitTemplar { get; private set; }
        public static Texture2D? PortraitSpellbow { get; private set; }
        public static Texture2D? PortraitChampion { get; private set; }
        public static Texture2D? PortraitKnightRider { get; private set; }
        public static Texture2D? PortraitHorseArcher { get; private set; }
        public static Texture2D? PortraitPaladinRider { get; private set; }
        public static Texture2D? PortraitBallista { get; private set; }
        public static Texture2D? PortraitDragon { get; private set; }
        public static Texture2D? PortraitBerserker { get; private set; }
        public static Texture2D? PortraitCrossbowman { get; private set; }
        public static Texture2D? PortraitWarlock { get; private set; }
        public static Texture2D? PortraitCatapult { get; private set; }
        public static Texture2D? PortraitGryphonRider { get; private set; }
        public static Texture2D? PortraitDrone { get; private set; }
        public static Texture2D? PortraitScytheling { get; private set; }
        public static Texture2D? PortraitAcidSpitter { get; private set; }
        public static Texture2D? PortraitRavager { get; private set; }
        public static Texture2D? PortraitMutalisk { get; private set; }
        public static Texture2D? PortraitCerebrate { get; private set; }
        public static Texture2D? PortraitBileBomber { get; private set; }
        public static Texture2D? PortraitSporeLurker { get; private set; }
        public static Texture2D? PortraitBroodQueen { get; private set; }
        public static Texture2D? PortraitHiveLeviathan { get; private set; }
        public static Texture2D? PortraitRoyalGuard { get; private set; }
        public static Texture2D? PortraitVoidStinger { get; private set; }
        public static Texture2D? PortraitXenoCharger { get; private set; }
        public static Texture2D? PortraitXenoMantis { get; private set; }
        public static Texture2D? PortraitXenoMortar { get; private set; }
        public static Texture2D? PortraitXenoShrieker { get; private set; }
        public static Texture2D? BldScaffoldCrown { get; private set; }
        public static Texture2D? BldXenoCocoon { get; private set; }
        public static Texture2D? PropRubbleCrown { get; private set; }
        public static Texture2D? PropRubbleXeno { get; private set; }
        public static Texture2D? DecalCrater { get; private set; }
        public static Texture2D? UnitPeasantCarryBack { get; private set; }
        public static Texture2D? UnitXenoDroneCarry { get; private set; }
        public static Texture2D? UnitXenoDroneCarryTimber { get; private set; }
        public static Texture2D? UnitXenoDroneCarryTimberBack { get; private set; }
        public static Texture2D? UnitFootmanAttackBack { get; private set; }
        public static Texture2D? UnitArcherAttackBack { get; private set; }
        public static Texture2D? UnitSunlanceAttackBack { get; private set; }
        public static Texture2D? UnitChampionAttackBack { get; private set; }
        public static Texture2D? UnitXenoScythelingAttackBack { get; private set; }
        public static Texture2D? UnitXenoSpitterAttackBack { get; private set; }
        public static Texture2D? UnitXenoRavagerAttackBack { get; private set; }
        public static Texture2D? UnitDawnstriderAttackBack { get; private set; }
        public static Texture2D? UnitWindstriderAttackBack { get; private set; }
        public static Texture2D? UnitWardenAttackBack { get; private set; }
        public static Texture2D? UnitTemplarAttackBack { get; private set; }
        public static Texture2D? UnitSpellbowAttackBack { get; private set; }
        public static Texture2D? UnitXenoLeviathanAttackBack { get; private set; }
        public static Texture2D? UnitXenoBroodQueenCastBack { get; private set; }
        public static Texture2D? UnitXenoDroneCarryBack { get; private set; }
        public static Texture2D? UnitBerserkerAttackBack { get; private set; }
        public static Texture2D? UnitCrossbowmanAttackBack { get; private set; }
        public static Texture2D? UnitIronbreakerAttackBack { get; private set; }
        public static Texture2D? UnitArbalestAttackBack { get; private set; }
        public static Texture2D? UnitXenoBroodlordBack { get; private set; }
        public static Texture2D? UnitWarlockCastBack { get; private set; }
        public static Texture2D? UnitAcolyteCastBack { get; private set; }
        public static Texture2D? UnitGryphonAttackBack { get; private set; }
        public static Texture2D? UnitXenoMutaliskAttackBack { get; private set; }
        public static Texture2D? UnitXenoCerebrateCastBack { get; private set; }
        public static Texture2D? UnitXenoSporeLurkerAttackBack { get; private set; }
        public static Texture2D? UnitCommanderAttackBack { get; private set; }
        public static Texture2D? UnitLtVanguardAttackBack { get; private set; }
        public static Texture2D? UnitLtRunebladeAttackBack { get; private set; }
        public static Texture2D? UnitLtAstralAttackBack { get; private set; }
        public static Texture2D? UnitLtStormriderAttackBack { get; private set; }
        public static Texture2D? UnitDragonFlyDownBack { get; private set; }
        public static Texture2D? UnitGryphonFlyDownBack { get; private set; }
        public static Texture2D? UnitXenoMutaliskDownBack { get; private set; }
        public static Texture2D? HeroWarlordAttackBack { get; private set; }
        public static Texture2D? HeroShadowstalkerAttackBack { get; private set; }
        public static Texture2D? HeroArchmageCastBack { get; private set; }
        public static Texture2D? HeroDreadlordAttackBack { get; private set; }
        public static Texture2D? UnitNeutralForestGolemAttackBack { get; private set; }
        public static Texture2D? UnitNeutralEmberDrakeBreathBack { get; private set; }
        public static Texture2D? UnitNeutralVoidStalkerAttackBack { get; private set; }
        public static Texture2D? UnitNeutralBoneColossusAttackBack { get; private set; }
        public static Texture2D? UnitNeutralCrystalBasiliskAttackBack { get; private set; }
        public static Texture2D? UnitNeutralMagmaBehemothAttackBack { get; private set; }
        public static Texture2D? UnitNeutralDireWolfAttackBack { get; private set; }
        public static Texture2D? UnitDragonBreathBack { get; private set; }
        public static Texture2D? IconRelicFrost { get; private set; }
        public static Texture2D? IconRelicChalice { get; private set; }
        public static Texture2D? IconRelicTomeStrength { get; private set; }
        public static Texture2D? IconRelicTomeWisdom { get; private set; }
        public static Texture2D? IconRelicTomeFortitude { get; private set; }
        public static Texture2D? IconRelicBootsSwift { get; private set; }
        public static Texture2D? IconRelicCloakShadows { get; private set; }
        public static Texture2D? IconRelicRuneblade { get; private set; }
        public static Texture2D? IconRelicVoidCore { get; private set; }
        public static Texture2D? IconRelicManaCrystal { get; private set; }
        public static Texture2D? IconRelicWarhorn { get; private set; }
        public static Texture2D? IconRelicScrollProt { get; private set; }
        public static Texture2D? IconItemSalve { get; private set; }
        public static Texture2D? IconItemPortal { get; private set; }
        public static Texture2D? IconStatHp { get; private set; }
        public static Texture2D? IconStatMelee { get; private set; }
        public static Texture2D? IconStatRanged { get; private set; }
        public static Texture2D? IconStatHybrid { get; private set; }
        public static Texture2D? IconStatArmor { get; private set; }
        public static Texture2D? IconStatMagic { get; private set; }
        public static Texture2D? IconUpgArcane { get; private set; }
        public static Texture2D? IconUpgSanctuary { get; private set; }
        public static Texture2D? IconUpgMasonry { get; private set; }
        public static Texture2D? IconCmdMilitiaBell { get; private set; }
        public static Texture2D? IconUpgAxes { get; private set; }
        public static Texture2D? IconUpgBarding { get; private set; }
        public static Texture2D? IconUpgScales { get; private set; }
        public static Texture2D? IconUpgSiege { get; private set; }
        public static Texture2D? IconUpgTactics { get; private set; }
        public static Texture2D? IconUpgKeepTier { get; private set; }
        public static Texture2D? IconCmdAssign { get; private set; }
        public static Texture2D? IconCmdLeave { get; private set; }
        public static Texture2D? IconCmdEvolve { get; private set; }

        public static Shader? FantasySpriteShader { get; private set; }
        public static Shader? FantasyTerrainShader { get; private set; }
        public static Shader? TitleKeyArtShader { get; private set; }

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
            UnitKnightRider = LoadTex("res://Assets/Sprites/units/unit_sunlance.png");
            UnitHorseArcher = LoadTex("res://Assets/Sprites/units/unit_windstrider.png");
            UnitPaladinRider = LoadTex("res://Assets/Sprites/units/unit_dawnstrider.png");
            UnitBallista = LoadTex("res://Assets/Sprites/units/unit_ballista.png");
            UnitBallistaFired = LoadTex("res://Assets/Sprites/units/unit_ballista_fired.png");
            UnitDragon = LoadTex("res://Assets/Sprites/units/unit_dragon.png");
            UnitDragonFlyDown = LoadTex("res://Assets/Sprites/units/unit_dragon_fly_down.png");
            UnitDragonBreath = LoadTex("res://Assets/Sprites/units/unit_dragon_breath.png");
            UnitBerserker = LoadTex("res://Assets/Sprites/units/unit_ironbreaker.png");
            UnitCrossbowman = LoadTex("res://Assets/Sprites/units/unit_arbalest.png");
            UnitWarlock = LoadTex("res://Assets/Sprites/units/unit_pyromancer.png");
            UnitCatapult = LoadTex("res://Assets/Sprites/units/unit_trebuchet.png");
            UnitGryphonRider = LoadTex("res://Assets/Sprites/units/unit_griffin.png");
            UnitXenoDrone = LoadTex("res://Assets/Sprites/units/unit_xeno_drone.png");
            UnitXenoScytheling = LoadTex("res://Assets/Sprites/units/unit_xeno_scytheling.png");
            UnitXenoSpitter = LoadTex("res://Assets/Sprites/units/unit_xeno_spitter.png");
            UnitXenoRavager = LoadTex("res://Assets/Sprites/units/unit_xeno_ravager.png");
            UnitXenoMutalisk = LoadTex("res://Assets/Sprites/units/unit_xeno_mutalisk.png");
            UnitXenoCerebrate = LoadTex("res://Assets/Sprites/units/unit_xeno_cerebrate.png");
            UnitXenoBileBomber = LoadTex("res://Assets/Sprites/units/unit_xeno_bile_bomber.png");
            UnitXenoSporeLurker = LoadTex("res://Assets/Sprites/units/unit_xeno_spore_lurker.png");
            UnitXenoBroodQueen = LoadTex("res://Assets/Sprites/units/unit_xeno_brood_queen.png");
            UnitXenoHiveLeviathan = LoadTex("res://Assets/Sprites/units/unit_xeno_leviathan.png");
            UnitNeutralForestGolem = LoadTex("res://Assets/Sprites/units/unit_neutral_forest_golem.png");
            UnitNeutralForestGolemAttack = LoadTex("res://Assets/Sprites/units/unit_neutral_forest_golem_attack.png");
            UnitNeutralForestGolemWindup = LoadTex("res://Assets/Sprites/units/unit_neutral_forest_golem_windup.png");
            UnitNeutralEmberDrake = LoadTex("res://Assets/Sprites/units/unit_neutral_ember_drake.png");
            UnitNeutralEmberDrakeBreath = LoadTex("res://Assets/Sprites/units/unit_neutral_ember_drake_breath.png");
            UnitNeutralEmberDrakeDown = LoadTex("res://Assets/Sprites/units/unit_neutral_ember_drake_down.png");
            UnitNeutralVoidStalker = LoadTex("res://Assets/Sprites/units/unit_neutral_void_stalker.png");
            UnitNeutralVoidStalkerAttack = LoadTex("res://Assets/Sprites/units/unit_neutral_void_stalker_attack.png");
            UnitNeutralVoidStalkerPhase = LoadTex("res://Assets/Sprites/units/unit_neutral_void_stalker_phase.png");
            UnitNeutralBoneColossus = LoadTex("res://Assets/Sprites/units/unit_neutral_bone_colossus.png");
            UnitNeutralBoneColossusAttack = LoadTex("res://Assets/Sprites/units/unit_neutral_bone_colossus_attack.png");
            UnitNeutralBoneColossusWindup = LoadTex("res://Assets/Sprites/units/unit_neutral_bone_colossus_windup.png");
            UnitSapper = LoadTex("res://Assets/Sprites/units/unit_sapper.png");
            UnitSapperBack = LoadTex("res://Assets/Sprites/units/unit_sapper_back.png");
            UnitSapperAttack = LoadTex("res://Assets/Sprites/units/unit_sapper_attack.png");
            UnitSapperAttackBack = LoadTex("res://Assets/Sprites/units/unit_sapper_attack_back.png");
            UnitXenoBroodlord = LoadTex("res://Assets/Sprites/units/unit_xeno_broodlord.png");
            UnitXenoBroodlordDown = LoadTex("res://Assets/Sprites/units/unit_xeno_broodlord_down.png");
            UnitXenoBroodlordAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_broodlord_attack.png");
            UnitNeutralDireWolf = LoadTex("res://Assets/Sprites/units/unit_neutral_dire_wolf.png");
            UnitNeutralDireWolfBack = LoadTex("res://Assets/Sprites/units/unit_neutral_dire_wolf_back.png");
            UnitNeutralDireWolfAttack = LoadTex("res://Assets/Sprites/units/unit_neutral_dire_wolf_attack.png");
            UnitNeutralCrystalBasilisk = LoadTex("res://Assets/Sprites/units/unit_neutral_crystal_basilisk.png");
            UnitNeutralCrystalBasiliskBack = LoadTex("res://Assets/Sprites/units/unit_neutral_crystal_basilisk_back.png");
            UnitNeutralCrystalBasiliskAttack = LoadTex("res://Assets/Sprites/units/unit_neutral_crystal_basilisk_attack.png");
            UnitNeutralMagmaBehemoth = LoadTex("res://Assets/Sprites/units/unit_neutral_magma_behemoth.png");
            UnitNeutralMagmaBehemothBack = LoadTex("res://Assets/Sprites/units/unit_neutral_magma_behemoth_back.png");
            UnitNeutralMagmaBehemothWindup = LoadTex("res://Assets/Sprites/units/unit_neutral_magma_behemoth_windup.png");
            UnitNeutralMagmaBehemothAttack = LoadTex("res://Assets/Sprites/units/unit_neutral_magma_behemoth_attack.png");
            UnitRoyalGuard = LoadTex("res://Assets/Sprites/units/unit_royal_guard.png");
            UnitRoyalGuardBack = LoadTex("res://Assets/Sprites/units/unit_royal_guard_back.png");
            UnitRoyalGuardAttack = LoadTex("res://Assets/Sprites/units/unit_royal_guard_attack.png");
            UnitRoyalGuardAttackBack = LoadTex("res://Assets/Sprites/units/unit_royal_guard_attack_back.png");
            UnitXenoVoidStinger = LoadTex("res://Assets/Sprites/units/unit_xeno_void_stinger.png");
            UnitXenoVoidStingerBack = LoadTex("res://Assets/Sprites/units/unit_xeno_void_stinger_back.png");
            UnitXenoVoidStingerAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_void_stinger_attack.png");
            UnitXenoVoidStingerAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_void_stinger_attack_back.png");
            UnitXenoCharger = LoadTex("res://Assets/Sprites/units/unit_xeno_charger.png");
            UnitXenoChargerBack = LoadTex("res://Assets/Sprites/units/unit_xeno_charger_back.png");
            UnitXenoMantis = LoadTex("res://Assets/Sprites/units/unit_xeno_mantis.png");
            UnitXenoMantisBack = LoadTex("res://Assets/Sprites/units/unit_xeno_mantis_back.png");
            UnitXenoMortar = LoadTex("res://Assets/Sprites/units/unit_xeno_mortar.png");
            UnitXenoMortarBack = LoadTex("res://Assets/Sprites/units/unit_xeno_mortar_back.png");
            UnitXenoShrieker = LoadTex("res://Assets/Sprites/units/unit_xeno_shrieker.png");
            UnitXenoShriekerBack = LoadTex("res://Assets/Sprites/units/unit_xeno_shrieker_back.png");
            UnitXenoBroodQueenCast = LoadTex("res://Assets/Sprites/units/unit_xeno_brood_queen_cast.png");
            UnitXenoLeviathanAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_leviathan_attack.png");
            UnitXenoDroneBack = LoadTex("res://Assets/Sprites/units/unit_xeno_drone_back.png");
            UnitXenoScythelingBack = LoadTex("res://Assets/Sprites/units/unit_xeno_scytheling_back.png");
            UnitXenoSpitterBack = LoadTex("res://Assets/Sprites/units/unit_xeno_spitter_back.png");
            UnitXenoRavagerBack = LoadTex("res://Assets/Sprites/units/unit_xeno_ravager_back.png");
            UnitXenoSporeLurkerBurrowed = LoadTex("res://Assets/Sprites/units/unit_xeno_spore_lurker_burrowed.png");
            UnitXenoBileBomberBack = LoadTex("res://Assets/Sprites/units/unit_xeno_bile_bomber_back.png");
            UnitSunlanceAttack = LoadTex("res://Assets/Sprites/units/unit_sunlance_attack.png");
            UnitIronbreakerAttack = LoadTex("res://Assets/Sprites/units/unit_ironbreaker_attack.png");
            UnitArbalestAttack = LoadTex("res://Assets/Sprites/units/unit_arbalest_attack.png");
            UnitPyromancerCast = LoadTex("res://Assets/Sprites/units/unit_pyromancer_cast.png");
            UnitXenoDroneGather = LoadTex("res://Assets/Sprites/units/unit_xeno_drone_gather.png");
            UnitXenoScythelingAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_scytheling_attack.png");
            UnitXenoSpitterAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_spitter_attack.png");
            UnitXenoRavagerAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_ravager_attack.png");
            UnitXenoMutaliskDown = LoadTex("res://Assets/Sprites/units/unit_xeno_mutalisk_down.png");
            UnitXenoCerebrateCast = LoadTex("res://Assets/Sprites/units/unit_xeno_cerebrate_cast.png");
            UnitGryphonFlyDown = LoadTex("res://Assets/Sprites/units/unit_griffin_fly_down.png");
            UnitCatapultFired = LoadTex("res://Assets/Sprites/units/unit_trebuchet_fired.png");
            UnitLieutenant = LoadTex("res://Assets/Sprites/units/unit_lieutenant.png");
            UnitCommander = LoadTex("res://Assets/Sprites/units/unit_commander.png");
            UnitLtVanguard = LoadTex("res://Assets/Sprites/units/unit_lt_vanguard.png");
            UnitLtRuneblade = LoadTex("res://Assets/Sprites/units/unit_lt_runeblade.png");
            UnitLtAstral = LoadTex("res://Assets/Sprites/units/unit_lt_astral.png");
            UnitLtStormrider = LoadTex("res://Assets/Sprites/units/unit_lt_stormrider.png");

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
            UnitLtVanguardBack = LoadTex("res://Assets/Sprites/units/unit_lt_vanguard_back.png");
            UnitLtRunebladeBack = LoadTex("res://Assets/Sprites/units/unit_lt_runeblade_back.png");
            UnitLtAstralBack = LoadTex("res://Assets/Sprites/units/unit_lt_astral_back.png");

            HeroWarlordBack = LoadTex("res://Assets/Sprites/units/hero_warlord_back.png");
            HeroShadowstalkerBack = LoadTex("res://Assets/Sprites/units/hero_shadowstalker_back.png");
            HeroArchmageBack = LoadTex("res://Assets/Sprites/units/hero_archmage_back.png");

            UnitPeasantChopUp = LoadTex("res://Assets/Sprites/units/unit_peasant_chop_up.png");
            UnitPeasantMineUp = LoadTex("res://Assets/Sprites/units/unit_peasant_mine_up.png");
            UnitPeasantCarry = LoadTex("res://Assets/Sprites/units/unit_peasant_carry.png");
            UnitPeasantCarryOre = LoadTex("res://Assets/Sprites/units/unit_peasant_carry_ore.png");
            UnitPeasantCarryOreBack = LoadTex("res://Assets/Sprites/units/unit_peasant_carry_ore_back.png");
            UnitPeasantAction = LoadTex("res://Assets/Sprites/units/unit_peasant_action.png");
            UnitPeasantMine = LoadTex("res://Assets/Sprites/units/unit_peasant_mine.png");
            UnitPeasantBuild = LoadTex("res://Assets/Sprites/units/unit_peasant_build.png");
            UnitFootmanWindup = LoadTex("res://Assets/Sprites/units/unit_footman_windup.png");
            UnitFootmanAttack = LoadTex("res://Assets/Sprites/units/unit_footman_attack.png");
            UnitArcherAttack = LoadTex("res://Assets/Sprites/units/unit_archer_attack.png");
            UnitAcolyteCast = LoadTex("res://Assets/Sprites/units/unit_acolyte_cast.png");
            UnitWardenAttack = LoadTex("res://Assets/Sprites/units/unit_warden_attack.png");
            UnitTemplarAttack = LoadTex("res://Assets/Sprites/units/unit_templar_attack.png");
            UnitSpellbowAttack = LoadTex("res://Assets/Sprites/units/unit_spellbow_attack.png");
            UnitChampionAttack = LoadTex("res://Assets/Sprites/units/unit_champion_attack.png");
            UnitChampionCast = LoadTex("res://Assets/Sprites/units/unit_champion_cast.png");
            UnitLieutenantAttack = LoadTex("res://Assets/Sprites/units/unit_lieutenant_attack.png");
            UnitCommanderAttack = LoadTex("res://Assets/Sprites/units/unit_commander_attack.png");
            UnitLtVanguardAttack = LoadTex("res://Assets/Sprites/units/unit_lt_vanguard_attack.png");
            UnitLtRunebladeAttack = LoadTex("res://Assets/Sprites/units/unit_lt_runeblade_attack.png");
            UnitLtAstralAttack = LoadTex("res://Assets/Sprites/units/unit_lt_astral_attack.png");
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
            BldStables = LoadTex("res://Assets/Sprites/buildings/bld_stables.png");
            BldDragonRoost = LoadTex("res://Assets/Sprites/buildings/bld_wyrmspire.png");
            BldSiegeWorkshop = LoadTex("res://Assets/Sprites/buildings/bld_siege_foundry.png");
            BldXenoOverhive = LoadTex("res://Assets/Sprites/buildings/bld_xeno_overhive.png");
            BldXenoBroodPit = LoadTex("res://Assets/Sprites/buildings/bld_xeno_brood_pit.png");
            BldXenoSpawningPool = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spawning_pool.png");
            BldXenoSporeNest = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spore_nest.png");
            BldXenoSpineCrawler = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spine_crawler.png");
            BldXenoBioSpire = LoadTex("res://Assets/Sprites/buildings/bld_xeno_bio_spire.png");
            BldXenoEvoChamber = LoadTex("res://Assets/Sprites/buildings/bld_xeno_evo_chamber.png");
            BldXenoSporeCannon = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spore_cannon.png");
            BldXenoAbyssalDen = LoadTex("res://Assets/Sprites/buildings/bld_xeno_abyssal_den.png");
            BldXenoChitinFoundry = LoadTex("res://Assets/Sprites/buildings/bld_xeno_chitin_foundry.png");
            BldXenoSynapseSpire = LoadTex("res://Assets/Sprites/buildings/bld_xeno_synapse_spire.png");
            BldXenoMyceliumVat = LoadTex("res://Assets/Sprites/buildings/bld_xeno_mycelium_vat.png");
            BldKeepT2 = LoadTex("res://Assets/Sprites/buildings/bld_keep_t2.png");
            BldBarracksT2 = LoadTex("res://Assets/Sprites/buildings/bld_barracks_t2.png");
            BldArcheryRangeT2 = LoadTex("res://Assets/Sprites/buildings/bld_archery_range_t2.png");
            BldBlacksmithT2 = LoadTex("res://Assets/Sprites/buildings/bld_blacksmith_t2.png");
            BldStablesT2 = LoadTex("res://Assets/Sprites/buildings/bld_stables_t2.png");
            BldXenoSpawningPoolT2 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spawning_pool_t2.png");
            BldXenoSporeNestT2 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spore_nest_t2.png");
            BldXenoEvoChamberT2 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_evo_chamber_t2.png");
            BldXenoBioSpireT2 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_bio_spire_t2.png");
            BldHovelT2 = LoadTex("res://Assets/Sprites/buildings/bld_hovel_t2.png");
            BldLumberMillT2 = LoadTex("res://Assets/Sprites/buildings/bld_lumber_mill_t2.png");
            BldArcaneSanctumT2 = LoadTex("res://Assets/Sprites/buildings/bld_arcane_sanctum_t2.png");
            BldAltarT2 = LoadTex("res://Assets/Sprites/buildings/bld_altar_t2.png");
            BldXenoBroodPitT2 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_brood_pit_t2.png");
            BldXenoAbyssalDenT2 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_abyssal_den_t2.png");
            BldKeepT3 = LoadTex("res://Assets/Sprites/buildings/bld_keep_t3.png");
            BldXenoOverhiveT2 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_overhive_t2.png");
            BldXenoOverhiveT3 = LoadTex("res://Assets/Sprites/buildings/bld_xeno_overhive_t3.png");
            BldWatchtowerFrost = LoadTex("res://Assets/Sprites/buildings/bld_watchtower_frost.png");
            BldWatchtowerCannon = LoadTex("res://Assets/Sprites/buildings/bld_watchtower_cannon.png");
            BldXenoSpineVenom = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spine_venom.png");
            BldXenoSporePlasma = LoadTex("res://Assets/Sprites/buildings/bld_xeno_spore_plasma.png");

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
            PropBridgeFord = LoadTex("res://Assets/Sprites/props/prop_bridge_ford.png");
            PropCampBanner = LoadTex("res://Assets/Sprites/props/prop_camp_banner.png");
            PropFallenLog = LoadTex("res://Assets/Sprites/props/prop_fallen_log.png");
            PropShrubBerry = LoadTex("res://Assets/Sprites/props/prop_shrub_berry.png");
            PropLandmarkWatermill = LoadTex("res://Assets/Sprites/props/prop_landmark_watermill.png");
            PropLandmarkRuinedCastle = LoadTex("res://Assets/Sprites/props/prop_landmark_ruined_castle.png");
            PropLandmarkVarionStatue = LoadTex("res://Assets/Sprites/props/prop_landmark_varion_statue.png");
            PropLandmarkCrashedPod = LoadTex("res://Assets/Sprites/props/prop_landmark_crashed_pod.png");
            PropStarwardenRelay = LoadTex("res://Assets/Sprites/props/prop_starwarden_relay.png");
            PropBioCreepNode = LoadTex("res://Assets/Sprites/props/prop_bio_creep_node.png");
            PropStarwardenObelisk = LoadTex("res://Assets/Sprites/props/prop_starwarden_obelisk.png");
            PropObsidianSpire = LoadTex("res://Assets/Sprites/props/prop_obsidian_spire.png");
            PropLavaVent = LoadTex("res://Assets/Sprites/props/prop_lava_vent.png");
            PropAshTree = LoadTex("res://Assets/Sprites/props/prop_ash_tree.png");
            PropBonePile = LoadTex("res://Assets/Sprites/props/prop_bone_pile.png");
            PropShrineFountain = LoadTex("res://Assets/Sprites/props/prop_shrine_fountain.png");
            PropShrineFury = LoadTex("res://Assets/Sprites/props/prop_shrine_fury.png");
            PropMerchantCamp = LoadTex("res://Assets/Sprites/props/prop_merchant_camp.png");
            CritterSheep = LoadTex("res://Assets/Sprites/props/critter_sheep.png");
            CritterDeer = LoadTex("res://Assets/Sprites/props/critter_deer.png");
            CritterRaven = LoadTex("res://Assets/Sprites/props/critter_raven.png");
            CritterRavenFlap = LoadTex("res://Assets/Sprites/props/critter_raven_flap.png");
            CritterDeerGraze = LoadTex("res://Assets/Sprites/props/critter_deer_graze.png");
            PropOreVeinRich = LoadTex("res://Assets/Sprites/props/prop_ore_vein_rich.png");
            PropCalderaBrazier = LoadTex("res://Assets/Sprites/props/prop_caldera_brazier.png");
            PropHighlandCairn = LoadTex("res://Assets/Sprites/props/prop_highland_cairn.png");
            PropXenoRibcage = LoadTex("res://Assets/Sprites/props/prop_xeno_ribcage.png");
            CritterBioBeetle = LoadTex("res://Assets/Sprites/props/critter_biobeetle.png");
            UnitGryphonAttack = LoadTex("res://Assets/Sprites/units/unit_griffin_attack.png");
            UnitDawnstriderAttack = LoadTex("res://Assets/Sprites/units/unit_dawnstrider_attack.png");
            UnitWindstriderAttack = LoadTex("res://Assets/Sprites/units/unit_windstrider_attack.png");
            UnitLtStormriderAttack = LoadTex("res://Assets/Sprites/units/unit_lt_stormrider_attack.png");
            HeroDreadlordAttack = LoadTex("res://Assets/Sprites/units/hero_dreadlord_attack.png");
            UnitXenoMutaliskAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_mutalisk_attack.png");
            UnitXenoBileBomberAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_bile_bomber_attack.png");
            UnitXenoBileBomberAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_bile_bomber_attack_back.png");
            UnitXenoSporeLurkerAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_spore_lurker_attack.png");
            UnitXenoCerebrateBack = LoadTex("res://Assets/Sprites/units/unit_xeno_cerebrate_back.png");
            UnitXenoBroodQueenBack = LoadTex("res://Assets/Sprites/units/unit_xeno_brood_queen_back.png");
            UnitXenoLeviathanBack = LoadTex("res://Assets/Sprites/units/unit_xeno_leviathan_back.png");
            UnitXenoMutaliskBack = LoadTex("res://Assets/Sprites/units/unit_xeno_mutalisk_back.png");
            UnitXenoSporeLurkerBack = LoadTex("res://Assets/Sprites/units/unit_xeno_spore_lurker_back.png");
            UnitSunlanceBack = LoadTex("res://Assets/Sprites/units/unit_sunlance_back.png");
            UnitWindstriderBack = LoadTex("res://Assets/Sprites/units/unit_windstrider_back.png");
            UnitDawnstriderBack = LoadTex("res://Assets/Sprites/units/unit_dawnstrider_back.png");
            UnitIronbreakerBack = LoadTex("res://Assets/Sprites/units/unit_ironbreaker_back.png");
            UnitArbalestBack = LoadTex("res://Assets/Sprites/units/unit_arbalest_back.png");
            UnitPyromancerBack = LoadTex("res://Assets/Sprites/units/unit_pyromancer_back.png");
            HeroDreadlordBack = LoadTex("res://Assets/Sprites/units/hero_dreadlord_back.png");
            UnitDragonBack = LoadTex("res://Assets/Sprites/units/unit_dragon_back.png");
            UnitGryphonBack = LoadTex("res://Assets/Sprites/units/unit_griffin_back.png");
            UnitLtStormriderBack = LoadTex("res://Assets/Sprites/units/unit_lt_stormrider_back.png");
            UnitBallistaBack = LoadTex("res://Assets/Sprites/units/unit_ballista_back.png");
            UnitCatapultBack = LoadTex("res://Assets/Sprites/units/unit_trebuchet_back.png");
            UnitNeutralForestGolemBack = LoadTex("res://Assets/Sprites/units/unit_neutral_forest_golem_back.png");
            UnitNeutralEmberDrakeBack = LoadTex("res://Assets/Sprites/units/unit_neutral_ember_drake_back.png");
            UnitNeutralVoidStalkerBack = LoadTex("res://Assets/Sprites/units/unit_neutral_void_stalker_back.png");
            UnitNeutralBoneColossusBack = LoadTex("res://Assets/Sprites/units/unit_neutral_bone_colossus_back.png");
            UnitXenoDroneAttack = LoadTex("res://Assets/Sprites/units/unit_xeno_drone_attack.png");

            TileGrass = LoadTex("res://Assets/Sprites/tiles/tile_grass.png");
            TileGrassLush = LoadTex("res://Assets/Sprites/tiles/tile_grass_lush.png");
            TileDirt = LoadTex("res://Assets/Sprites/tiles/tile_dirt.png");
            TileWater = LoadTex("res://Assets/Sprites/tiles/tile_water.png");
            TileStone = LoadTex("res://Assets/Sprites/tiles/tile_stone.png");
            TileVolcanicRock = LoadTex("res://Assets/Sprites/tiles/tile_volcanic_rock.png");
            TileLava = LoadTex("res://Assets/Sprites/tiles/tile_lava.png");

            TitleKeyArt = LoadTex("res://Assets/Sprites/ui/title_key_art_16x9.jpg");
            UiPanelStone = LoadTex("res://Assets/Sprites/ui/ui_panel_stone.png");
            UiBtnBevel = LoadTex("res://Assets/Sprites/ui/ui_btn_bevel.png");
            UiBtnCrownGold = LoadTex("res://Assets/Sprites/ui/ui_btn_crown_gold.png");
            UiBtnCrownSteel = LoadTex("res://Assets/Sprites/ui/ui_btn_crown_steel.png");
            UiBtnCrownCrimson = LoadTex("res://Assets/Sprites/ui/ui_btn_crown_crimson.png");
            UiBtnCrownEmerald = LoadTex("res://Assets/Sprites/ui/ui_btn_crown_emerald.png");
            UiBtnCrownArcane = LoadTex("res://Assets/Sprites/ui/ui_btn_crown_arcane.png");
            UiBtnXenoChitin = LoadTex("res://Assets/Sprites/ui/ui_btn_xeno_chitin.png");
            UiSheetOrnate = LoadTex("res://Assets/Sprites/ui/ui_sheet_ornate.png");
            UiPanelXeno = LoadTex("res://Assets/Sprites/ui/ui_panel_xeno.png");
            UiCrestDivider = LoadTex("res://Assets/Sprites/ui/ui_crest_divider.png");
            IconMenuSettings = LoadTex("res://Assets/Sprites/ui/icon_menu_settings.png");
            IconMenuAudio = LoadTex("res://Assets/Sprites/ui/icon_menu_audio.png");
            IconMenuDisplay = LoadTex("res://Assets/Sprites/ui/icon_menu_display.png");
            IconMenuSave = LoadTex("res://Assets/Sprites/ui/icon_menu_save.png");
            IconMenuMedals = LoadTex("res://Assets/Sprites/ui/icon_menu_medals.png");
            IconMenuTrophy = LoadTex("res://Assets/Sprites/ui/icon_menu_trophy.png");
            IconTimber = LoadTex("res://Assets/Sprites/ui/icon_timber.png");
            IconOre = LoadTex("res://Assets/Sprites/ui/icon_ore.png");
            IconPop = LoadTex("res://Assets/Sprites/ui/icon_pop.png");
            IconSun = LoadTex("res://Assets/Sprites/ui/icon_sun.png");
            IconMoon = LoadTex("res://Assets/Sprites/ui/icon_moon.png");
            IconWeatherRain = LoadTex("res://Assets/Sprites/ui/icon_weather_rain.png");
            IconCmdGuard = LoadTex("res://Assets/Sprites/ui/icon_cmd_guard.png");
            IconCmdHold = LoadTex("res://Assets/Sprites/ui/icon_cmd_hold.png");
            IconCmdHunt = LoadTex("res://Assets/Sprites/ui/icon_cmd_hunt.png");
            IconCmdAttack = LoadTex("res://Assets/Sprites/ui/icon_cmd_attack.png");
            IconCmdMove = LoadTex("res://Assets/Sprites/ui/icon_cmd_move.png");
            IconCmdRally = LoadTex("res://Assets/Sprites/ui/icon_cmd_rally.png");
            IconCmdCrown = LoadTex("res://Assets/Sprites/ui/icon_cmd_crown.png");
            IconDutyBuild = LoadTex("res://Assets/Sprites/ui/icon_duty_build.png");
            IconUpgWeapon = LoadTex("res://Assets/Sprites/ui/icon_upg_weapon.png");
            IconUpgArmor = LoadTex("res://Assets/Sprites/ui/icon_upg_armor.png");
            IconRelicFang = LoadTex("res://Assets/Sprites/ui/icon_relic_fang.png");
            IconRelicBannerHaste = LoadTex("res://Assets/Sprites/ui/icon_relic_banner_haste.png");
            IconRelicAegisShard = LoadTex("res://Assets/Sprites/ui/icon_relic_aegis_shard.png");
            IconRelicCrown = LoadTex("res://Assets/Sprites/ui/icon_relic_crown.png");
            PortraitAldric = LoadTex("res://Assets/Sprites/portraits/portrait_aldric.png");
            PortraitLyra = LoadTex("res://Assets/Sprites/portraits/portrait_lyra.png");
            PortraitBram = LoadTex("res://Assets/Sprites/portraits/portrait_bram.png");
            PortraitKael = LoadTex("res://Assets/Sprites/portraits/portrait_kael.png");
            PortraitKraxthul = LoadTex("res://Assets/Sprites/portraits/portrait_kraxthul.png");
            PortraitVexara = LoadTex("res://Assets/Sprites/portraits/portrait_vexara.png");
            PortraitForestGolem = LoadTex("res://Assets/Sprites/portraits/portrait_forest_golem.png");
            PortraitEmberDrake = LoadTex("res://Assets/Sprites/portraits/portrait_ember_drake.png");
            PortraitVoidStalker = LoadTex("res://Assets/Sprites/portraits/portrait_void_stalker.png");
            PortraitBoneColossus = LoadTex("res://Assets/Sprites/portraits/portrait_bone_colossus.png");
            PortraitWarlord = LoadTex("res://Assets/Sprites/portraits/portrait_warlord.png");
            PortraitShadowstalker = LoadTex("res://Assets/Sprites/portraits/portrait_shadowstalker.png");
            PortraitArchmage = LoadTex("res://Assets/Sprites/portraits/portrait_archmage.png");
            PortraitDreadlord = LoadTex("res://Assets/Sprites/portraits/portrait_dreadlord.png");
            PortraitApexBehemoth = LoadTex("res://Assets/Sprites/portraits/portrait_apex_behemoth.png");
            PortraitVenomMatriarch = LoadTex("res://Assets/Sprites/portraits/portrait_venom_matriarch.png");
            PortraitBroodSovereign = LoadTex("res://Assets/Sprites/portraits/portrait_brood_sovereign.png");
            PortraitElderCerebrate = LoadTex("res://Assets/Sprites/portraits/portrait_elder_cerebrate.png");
            PortraitSapper = LoadTex("res://Assets/Sprites/portraits/portrait_sapper.png");
            PortraitBroodlord = LoadTex("res://Assets/Sprites/portraits/portrait_broodlord.png");
            PortraitDireWolf = LoadTex("res://Assets/Sprites/portraits/portrait_dire_wolf.png");
            PortraitCrystalBasilisk = LoadTex("res://Assets/Sprites/portraits/portrait_crystal_basilisk.png");
            PortraitMagmaBehemoth = LoadTex("res://Assets/Sprites/portraits/portrait_magma_behemoth.png");
            PortraitPeasant = LoadTex("res://Assets/Sprites/portraits/portrait_peasant.png");
            PortraitFootman = LoadTex("res://Assets/Sprites/portraits/portrait_footman.png");
            PortraitArcher = LoadTex("res://Assets/Sprites/portraits/portrait_archer.png");
            PortraitAcolyte = LoadTex("res://Assets/Sprites/portraits/portrait_acolyte.png");
            PortraitWarden = LoadTex("res://Assets/Sprites/portraits/portrait_warden.png");
            PortraitTemplar = LoadTex("res://Assets/Sprites/portraits/portrait_templar.png");
            PortraitSpellbow = LoadTex("res://Assets/Sprites/portraits/portrait_spellbow.png");
            PortraitChampion = LoadTex("res://Assets/Sprites/portraits/portrait_champion.png");
            PortraitKnightRider = LoadTex("res://Assets/Sprites/portraits/portrait_knight_rider.png");
            PortraitHorseArcher = LoadTex("res://Assets/Sprites/portraits/portrait_horse_archer.png");
            PortraitPaladinRider = LoadTex("res://Assets/Sprites/portraits/portrait_paladin_rider.png");
            PortraitBallista = LoadTex("res://Assets/Sprites/portraits/portrait_ballista.png");
            PortraitDragon = LoadTex("res://Assets/Sprites/portraits/portrait_dragon.png");
            PortraitBerserker = LoadTex("res://Assets/Sprites/portraits/portrait_berserker.png");
            PortraitCrossbowman = LoadTex("res://Assets/Sprites/portraits/portrait_crossbowman.png");
            PortraitWarlock = LoadTex("res://Assets/Sprites/portraits/portrait_warlock.png");
            PortraitCatapult = LoadTex("res://Assets/Sprites/portraits/portrait_catapult.png");
            PortraitGryphonRider = LoadTex("res://Assets/Sprites/portraits/portrait_gryphon_rider.png");
            PortraitDrone = LoadTex("res://Assets/Sprites/portraits/portrait_drone.png");
            PortraitScytheling = LoadTex("res://Assets/Sprites/portraits/portrait_scytheling.png");
            PortraitAcidSpitter = LoadTex("res://Assets/Sprites/portraits/portrait_acid_spitter.png");
            PortraitRavager = LoadTex("res://Assets/Sprites/portraits/portrait_ravager.png");
            PortraitMutalisk = LoadTex("res://Assets/Sprites/portraits/portrait_mutalisk.png");
            PortraitCerebrate = LoadTex("res://Assets/Sprites/portraits/portrait_cerebrate.png");
            PortraitBileBomber = LoadTex("res://Assets/Sprites/portraits/portrait_bile_bomber.png");
            PortraitSporeLurker = LoadTex("res://Assets/Sprites/portraits/portrait_spore_lurker.png");
            PortraitBroodQueen = LoadTex("res://Assets/Sprites/portraits/portrait_brood_queen.png");
            PortraitHiveLeviathan = LoadTex("res://Assets/Sprites/portraits/portrait_hive_leviathan.png");
            PortraitRoyalGuard = LoadTex("res://Assets/Sprites/portraits/portrait_royal_guard.png");
            PortraitVoidStinger = LoadTex("res://Assets/Sprites/portraits/portrait_void_stinger.png");
            PortraitXenoCharger = LoadTex("res://Assets/Sprites/portraits/portrait_xeno_charger.png");
            PortraitXenoMantis = LoadTex("res://Assets/Sprites/portraits/portrait_xeno_mantis.png");
            PortraitXenoMortar = LoadTex("res://Assets/Sprites/portraits/portrait_xeno_mortar.png");
            PortraitXenoShrieker = LoadTex("res://Assets/Sprites/portraits/portrait_xeno_shrieker.png");
            BldScaffoldCrown = LoadTex("res://Assets/Sprites/buildings/bld_scaffold_crown.png");
            BldXenoCocoon = LoadTex("res://Assets/Sprites/buildings/bld_xeno_cocoon.png");
            PropRubbleCrown = LoadTex("res://Assets/Sprites/props/prop_rubble_crown.png");
            PropRubbleXeno = LoadTex("res://Assets/Sprites/props/prop_rubble_xeno.png");
            DecalCrater = LoadTex("res://Assets/Sprites/props/decal_crater.png");
            UnitPeasantCarryBack = LoadTex("res://Assets/Sprites/units/unit_peasant_carry_back.png");
            UnitXenoDroneCarry = LoadTex("res://Assets/Sprites/units/unit_xeno_drone_carry.png");
            UnitXenoDroneCarryTimber = LoadTex("res://Assets/Sprites/units/unit_xeno_drone_carry_timber.png");
            UnitXenoDroneCarryTimberBack = LoadTex("res://Assets/Sprites/units/unit_xeno_drone_carry_timber_back.png");
            UnitFootmanAttackBack = LoadTex("res://Assets/Sprites/units/unit_footman_attack_back.png");
            UnitArcherAttackBack = LoadTex("res://Assets/Sprites/units/unit_archer_attack_back.png");
            UnitSunlanceAttackBack = LoadTex("res://Assets/Sprites/units/unit_sunlance_attack_back.png");
            UnitChampionAttackBack = LoadTex("res://Assets/Sprites/units/unit_champion_attack_back.png");
            UnitXenoScythelingAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_scytheling_attack_back.png");
            UnitXenoSpitterAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_spitter_attack_back.png");
            UnitXenoRavagerAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_ravager_attack_back.png");
            UnitDawnstriderAttackBack = LoadTex("res://Assets/Sprites/units/unit_dawnstrider_attack_back.png");
            UnitWindstriderAttackBack = LoadTex("res://Assets/Sprites/units/unit_windstrider_attack_back.png");
            UnitWardenAttackBack = LoadTex("res://Assets/Sprites/units/unit_warden_attack_back.png");
            UnitTemplarAttackBack = LoadTex("res://Assets/Sprites/units/unit_templar_attack_back.png");
            UnitSpellbowAttackBack = LoadTex("res://Assets/Sprites/units/unit_spellbow_attack_back.png");
            UnitXenoLeviathanAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_leviathan_attack_back.png");
            UnitXenoBroodQueenCastBack = LoadTex("res://Assets/Sprites/units/unit_xeno_brood_queen_cast_back.png");
            UnitXenoDroneCarryBack = LoadTex("res://Assets/Sprites/units/unit_xeno_drone_carry_back.png");
            UnitBerserkerAttackBack = LoadTex("res://Assets/Sprites/units/unit_berserker_attack_back.png");
            UnitCrossbowmanAttackBack = LoadTex("res://Assets/Sprites/units/unit_crossbowman_attack_back.png");
            UnitIronbreakerAttackBack = ResourceLoader.Exists("res://Assets/Sprites/units/unit_ironbreaker_attack_back.png")
                ? LoadTex("res://Assets/Sprites/units/unit_ironbreaker_attack_back.png") : null;
            UnitArbalestAttackBack = ResourceLoader.Exists("res://Assets/Sprites/units/unit_arbalest_attack_back.png")
                ? LoadTex("res://Assets/Sprites/units/unit_arbalest_attack_back.png") : null;
            UnitXenoBroodlordBack = LoadTex("res://Assets/Sprites/units/unit_xeno_broodlord_back.png");
            UnitXenoBroodlordAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_broodlord_attack_back.png");
            UnitWarlockCastBack = LoadTex("res://Assets/Sprites/units/unit_warlock_cast_back.png");
            UnitAcolyteCastBack = LoadTex("res://Assets/Sprites/units/unit_acolyte_cast_back.png");
            UnitGryphonAttackBack = LoadTex("res://Assets/Sprites/units/unit_griffin_attack_back.png");
            UnitXenoMutaliskAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_mutalisk_attack_back.png");
            UnitXenoCerebrateCastBack = LoadTex("res://Assets/Sprites/units/unit_xeno_cerebrate_cast_back.png");
            UnitXenoSporeLurkerAttackBack = LoadTex("res://Assets/Sprites/units/unit_xeno_spore_lurker_attack_back.png");
            UnitCommanderAttackBack = LoadTex("res://Assets/Sprites/units/unit_commander_attack_back.png");
            UnitLtVanguardAttackBack = LoadTex("res://Assets/Sprites/units/unit_lt_vanguard_attack_back.png");
            UnitLtRunebladeAttackBack = LoadTex("res://Assets/Sprites/units/unit_lt_runeblade_attack_back.png");
            UnitLtAstralAttackBack = LoadTex("res://Assets/Sprites/units/unit_lt_astral_attack_back.png");
            UnitLtStormriderAttackBack = LoadTex("res://Assets/Sprites/units/unit_lt_stormrider_attack_back.png");
            UnitDragonFlyDownBack = LoadTex("res://Assets/Sprites/units/unit_dragon_fly_down_back.png");
            UnitGryphonFlyDownBack = LoadTex("res://Assets/Sprites/units/unit_griffin_fly_down_back.png");
            UnitXenoMutaliskDownBack = LoadTex("res://Assets/Sprites/units/unit_xeno_mutalisk_down_back.png");
            HeroWarlordAttackBack = LoadTex("res://Assets/Sprites/units/hero_warlord_attack_back.png");
            HeroShadowstalkerAttackBack = LoadTex("res://Assets/Sprites/units/hero_shadowstalker_attack_back.png");
            HeroArchmageCastBack = LoadTex("res://Assets/Sprites/units/hero_archmage_cast_back.png");
            HeroDreadlordAttackBack = LoadTex("res://Assets/Sprites/units/hero_dreadlord_attack_back.png");
            UnitNeutralForestGolemAttackBack = LoadTex("res://Assets/Sprites/units/unit_neutral_forest_golem_attack_back.png");
            UnitNeutralEmberDrakeBreathBack = LoadTex("res://Assets/Sprites/units/unit_neutral_ember_drake_breath_back.png");
            UnitNeutralVoidStalkerAttackBack = LoadTex("res://Assets/Sprites/units/unit_neutral_void_stalker_attack_back.png");
            UnitNeutralBoneColossusAttackBack = LoadTex("res://Assets/Sprites/units/unit_neutral_bone_colossus_attack_back.png");
            UnitNeutralCrystalBasiliskAttackBack = LoadTex("res://Assets/Sprites/units/unit_neutral_crystal_basilisk_attack_back.png");
            UnitNeutralMagmaBehemothAttackBack = LoadTex("res://Assets/Sprites/units/unit_neutral_magma_behemoth_attack_back.png");
            UnitNeutralDireWolfAttackBack = LoadTex("res://Assets/Sprites/units/unit_neutral_dire_wolf_attack_back.png");
            UnitDragonBreathBack = LoadTex("res://Assets/Sprites/units/unit_dragon_breath_back.png");
            IconRelicFrost = LoadTex("res://Assets/Sprites/ui/icon_relic_frost.png");
            IconRelicChalice = LoadTex("res://Assets/Sprites/ui/icon_relic_chalice.png");
            IconRelicTomeStrength = LoadTex("res://Assets/Sprites/ui/icon_relic_tome_strength.png");
            IconRelicTomeWisdom = LoadTex("res://Assets/Sprites/ui/icon_relic_tome_wisdom.png");
            IconRelicTomeFortitude = LoadTex("res://Assets/Sprites/ui/icon_relic_tome_fortitude.png");
            IconRelicBootsSwift = LoadTex("res://Assets/Sprites/ui/icon_relic_boots_swift.png");
            IconRelicCloakShadows = LoadTex("res://Assets/Sprites/ui/icon_relic_cloak_shadows.png");
            IconRelicRuneblade = LoadTex("res://Assets/Sprites/ui/icon_relic_runeblade.png");
            IconRelicVoidCore = LoadTex("res://Assets/Sprites/ui/icon_relic_void_core.png");
            IconRelicManaCrystal = LoadTex("res://Assets/Sprites/ui/icon_relic_mana_crystal.png");
            IconRelicWarhorn = LoadTex("res://Assets/Sprites/ui/icon_relic_warhorn.png");
            IconRelicScrollProt = LoadTex("res://Assets/Sprites/ui/icon_relic_scroll_prot.png");
            IconItemSalve = LoadTex("res://Assets/Sprites/ui/icon_item_salve.png");
            IconItemPortal = LoadTex("res://Assets/Sprites/ui/icon_item_portal.png");

            // Dedicated v0.11.0 icons with graceful fallback to existing glossy Nano Banana icons
            IconStatHp = LoadTex("res://Assets/Sprites/ui/icon_stat_hp.png") ?? IconRelicChalice;
            IconStatMelee = LoadTex("res://Assets/Sprites/ui/icon_stat_melee.png") ?? IconUpgWeapon;
            IconStatRanged = LoadTex("res://Assets/Sprites/ui/icon_stat_ranged.png") ?? IconCmdHunt;
            IconStatHybrid = LoadTex("res://Assets/Sprites/ui/icon_stat_hybrid.png") ?? IconCmdAttack;
            IconStatArmor = LoadTex("res://Assets/Sprites/ui/icon_stat_armor.png") ?? IconUpgArmor;
            IconStatMagic = LoadTex("res://Assets/Sprites/ui/icon_stat_magic.png") ?? IconRelicFrost;
            IconUpgArcane = LoadTex("res://Assets/Sprites/ui/icon_upg_arcane.png") ?? IconRelicFrost;
            IconUpgSanctuary = LoadTex("res://Assets/Sprites/ui/icon_upg_sanctuary.png") ?? IconRelicChalice;
            IconUpgMasonry = LoadTex("res://Assets/Sprites/ui/icon_upg_masonry.png") ?? IconDutyBuild;
            IconCmdMilitiaBell = LoadTex("res://Assets/Sprites/ui/icon_cmd_militia_bell.png") ?? IconCmdCrown;
            IconUpgAxes = LoadTex("res://Assets/Sprites/ui/icon_upg_axes.png") ?? IconTimber;
            IconUpgBarding = LoadTex("res://Assets/Sprites/ui/icon_upg_barding.png") ?? IconUpgArmor;
            IconUpgScales = LoadTex("res://Assets/Sprites/ui/icon_upg_scales.png") ?? IconStatMagic;
            IconUpgSiege = LoadTex("res://Assets/Sprites/ui/icon_upg_siege.png") ?? IconStatRanged;
            IconUpgTactics = LoadTex("res://Assets/Sprites/ui/icon_upg_tactics.png") ?? IconCmdCrown;
            IconUpgKeepTier = LoadTex("res://Assets/Sprites/ui/icon_upg_keep_tier.png") ?? IconRelicCrown;
            IconCmdAssign = LoadTex("res://Assets/Sprites/ui/icon_cmd_assign.png") ?? IconCmdRally;
            IconCmdLeave = LoadTex("res://Assets/Sprites/ui/icon_cmd_leave.png") ?? IconCmdHold;
            IconCmdEvolve = LoadTex("res://Assets/Sprites/ui/icon_cmd_evolve.png") ?? IconRelicCrown;

            FantasySpriteShader = ResourceLoader.Exists("res://Shaders/fantasy_sprite.gdshader")
                ? GD.Load<Shader>("res://Shaders/fantasy_sprite.gdshader")
                : null;
            FantasyTerrainShader = ResourceLoader.Exists("res://Shaders/fantasy_terrain.gdshader")
                ? GD.Load<Shader>("res://Shaders/fantasy_terrain.gdshader")
                : null;
            TitleKeyArtShader = ResourceLoader.Exists("res://Shaders/title_key_art.gdshader")
                ? GD.Load<Shader>("res://Shaders/title_key_art.gdshader")
                : null;

            // Load Warcraft-2 style directional walk-cycle sprite sheets when present
            WalkFootman = LoadWalkSheet("res://Assets/Sprites/sheets/walk_footman.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkPeasant = LoadWalkSheet("res://Assets/Sprites/sheets/walk_peasant.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkPeasantCarry = LoadWalkSheet("res://Assets/Sprites/sheets/walk_peasant_carry.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkPeasantCarryOre = LoadWalkSheet("res://Assets/Sprites/sheets/walk_peasant_carry_ore.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkArcher = LoadWalkSheet("res://Assets/Sprites/sheets/walk_archer.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkAcolyte = LoadWalkSheet("res://Assets/Sprites/sheets/walk_acolyte.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkWarden = LoadWalkSheet("res://Assets/Sprites/sheets/walk_warden.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkTemplar = LoadWalkSheet("res://Assets/Sprites/sheets/walk_templar.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkSpellbow = LoadWalkSheet("res://Assets/Sprites/sheets/walk_spellbow.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkChampion = LoadWalkSheet("res://Assets/Sprites/sheets/walk_champion.png", 4, 2, WalkSheetLayout.TwoDir, 34f);
            WalkIronbreaker = LoadWalkSheet("res://Assets/Sprites/sheets/walk_ironbreaker.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkArbalest = LoadWalkSheet("res://Assets/Sprites/sheets/walk_arbalest.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkPyromancer = LoadWalkSheet("res://Assets/Sprites/sheets/walk_pyromancer.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkRoyalGuard = LoadWalkSheet("res://Assets/Sprites/sheets/walk_royal_guard.png", 4, 2, WalkSheetLayout.TwoDir, 32f);
            WalkSapper = LoadWalkSheet("res://Assets/Sprites/sheets/walk_sapper.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkSunlance = LoadWalkSheet("res://Assets/Sprites/sheets/walk_sunlance.png", 4, 2, WalkSheetLayout.TwoDir, 44f);
            WalkDawnstrider = LoadWalkSheet("res://Assets/Sprites/sheets/walk_dawnstrider.png", 4, 2, WalkSheetLayout.TwoDir, 44f);
            WalkWindstrider = LoadWalkSheet("res://Assets/Sprites/sheets/walk_windstrider.png", 4, 2, WalkSheetLayout.TwoDir, 44f);
            WalkLieutenant = LoadWalkSheet("res://Assets/Sprites/sheets/walk_lieutenant.png", 4, 2, WalkSheetLayout.TwoDir, 32f);
            WalkCommander = LoadWalkSheet("res://Assets/Sprites/sheets/walk_commander.png", 4, 2, WalkSheetLayout.TwoDir, 34f);
            WalkLtVanguard = LoadWalkSheet("res://Assets/Sprites/sheets/walk_lt_vanguard.png", 4, 2, WalkSheetLayout.TwoDir, 32f);
            WalkLtRuneblade = LoadWalkSheet("res://Assets/Sprites/sheets/walk_lt_runeblade.png", 4, 2, WalkSheetLayout.TwoDir, 32f);
            WalkLtAstral = LoadWalkSheet("res://Assets/Sprites/sheets/walk_lt_astral.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkLtStormrider = LoadWalkSheet("res://Assets/Sprites/sheets/walk_lt_stormrider.png", 4, 2, WalkSheetLayout.TwoDir, 44f);
            WalkHeroWarlord = LoadWalkSheet("res://Assets/Sprites/sheets/walk_hero_warlord.png", 4, 2, WalkSheetLayout.TwoDir, 34f);
            WalkHeroShadowstalker = LoadWalkSheet("res://Assets/Sprites/sheets/walk_hero_shadowstalker.png", 4, 2, WalkSheetLayout.TwoDir, 32f);
            WalkHeroArchmage = LoadWalkSheet("res://Assets/Sprites/sheets/walk_hero_archmage.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkHeroDreadlord = LoadWalkSheet("res://Assets/Sprites/sheets/walk_hero_dreadlord.png", 4, 2, WalkSheetLayout.TwoDir, 34f);
            WalkXenoDrone = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_drone.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkXenoDroneCarry = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_drone_carry.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkXenoDroneCarryTimber = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_drone_carry_timber.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkXenoScytheling = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_scytheling.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkXenoSpitter = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_spitter.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkXenoRavager = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_ravager.png", 4, 2, WalkSheetLayout.TwoDir, 36f);
            WalkXenoBileBomber = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_bile_bomber.png", 4, 2, WalkSheetLayout.TwoDir, 28f);
            WalkXenoSporeLurker = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_spore_lurker.png", 4, 2, WalkSheetLayout.TwoDir, 34f);
            WalkXenoBroodQueen = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_brood_queen.png", 4, 2, WalkSheetLayout.TwoDir, 34f);
            WalkXenoLeviathan = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_leviathan.png", 4, 2, WalkSheetLayout.TwoDir, 44f);
            WalkXenoVoidStinger = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_void_stinger.png", 4, 2, WalkSheetLayout.TwoDir, 32f);
            WalkXenoCharger = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_charger.png", 4, 2, WalkSheetLayout.TwoDir, 38f);
            WalkXenoMantis = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_mantis.png", 4, 2, WalkSheetLayout.TwoDir, 32f);
            WalkXenoMortar = LoadWalkSheet("res://Assets/Sprites/sheets/walk_xeno_mortar.png", 4, 2, WalkSheetLayout.TwoDir, 30f);
            WalkForestGolem = LoadWalkSheet("res://Assets/Sprites/sheets/walk_neutral_forest_golem.png", 4, 2, WalkSheetLayout.TwoDir, 40f);
            WalkBoneColossus = LoadWalkSheet("res://Assets/Sprites/sheets/walk_neutral_bone_colossus.png", 4, 2, WalkSheetLayout.TwoDir, 42f);
            WalkVoidStalker = LoadWalkSheet("res://Assets/Sprites/sheets/walk_neutral_void_stalker.png", 4, 2, WalkSheetLayout.TwoDir, 38f);
            WalkMagmaBehemoth = LoadWalkSheet("res://Assets/Sprites/sheets/walk_neutral_magma_behemoth.png", 4, 2, WalkSheetLayout.TwoDir, 42f);
            WalkCrystalBasilisk = LoadWalkSheet("res://Assets/Sprites/sheets/walk_neutral_crystal_basilisk.png", 4, 2, WalkSheetLayout.TwoDir, 38f);
            WalkDireWolf = LoadWalkSheet("res://Assets/Sprites/sheets/walk_neutral_dire_wolf.png", 4, 2, WalkSheetLayout.TwoDir, 34f);
        }

        public static Texture2D? ForLieutenantArchetype(LieutenantArchetype arch)
        {
            EnsureLoaded();
            return arch switch
            {
                LieutenantArchetype.VanguardCaptain => UnitLtVanguard ?? UnitLieutenant,
                LieutenantArchetype.RunebladeMarshal => UnitLtRuneblade ?? UnitLieutenant,
                LieutenantArchetype.AstralRanger => UnitLtAstral ?? UnitLieutenant,
                LieutenantArchetype.StormriderCaptain => UnitLtStormrider ?? UnitKnightRider ?? UnitCommander,
                LieutenantArchetype.GrandChampionOfficer => UnitChampion ?? UnitCommander,
                _ => UnitLieutenant
            };
        }

        /// <summary>
        /// Specialist, mounted, ranged, arcane, siege &amp; flying units preserve their own unique sprite when promoted
        /// to Lieutenant or Commander (e.g. a Dawnstrider mounted mage stays a mounted mage commander, never a generic foot/horse knight).
        /// </summary>
        public static bool PreservesOwnOfficerSprite(UnitType type) => type is
            UnitType.Warden or UnitType.Templar or UnitType.Spellbow or UnitType.KnightRider
            or UnitType.PaladinRider or UnitType.HorseArcher
            or UnitType.Warlock or UnitType.Crossbowman or UnitType.Berserker or UnitType.RoyalGuard
            or UnitType.GryphonRider or UnitType.Dragon or UnitType.Acolyte or UnitType.Archer
            or UnitType.Sapper or UnitType.Ballista or UnitType.Catapult or UnitType.Champion;

        public static bool PreservesOwnHeroSilhouette(UnitType type) => type is
            UnitType.Dragon or UnitType.GryphonRider or UnitType.KnightRider
            or UnitType.PaladinRider or UnitType.HorseArcher or UnitType.Ballista
            or UnitType.Catapult or UnitType.Sapper or UnitType.RoyalGuard;

        public static Texture2D? ForUnit(UnitEntity u)
        {
            EnsureLoaded();
            if (u.Spec.IsXeno)
                return ForUnitType(u.Type);
            if (u.IsHero && u.CampaignHeroId == CampaignHeroId.Kael && HeroDreadlord != null)
                return HeroDreadlord;
            if (u.IsHero && PreservesOwnHeroSilhouette(u.Type))
                return ForUnitType(u.Type);
            if (!u.IsHero && PreservesOwnOfficerSprite(u.Type))
                return ForUnitType(u.Type);
            if (!u.IsHero && u.IsLieutenant && u.LtArchetype != LieutenantArchetype.None && u.LtArchetype != LieutenantArchetype.GrandChampionOfficer)
            {
                Texture2D? ltTex = ForLieutenantArchetype(u.LtArchetype);
                if (ltTex != null) return ltTex;
            }
            if (!u.IsHero && (u.Type == UnitType.Champion || u.LtArchetype == LieutenantArchetype.GrandChampionOfficer) && UnitChampion != null)
                return UnitChampion;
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
            UnitType.KnightRider => UnitKnightRider ?? UnitCommander ?? UnitFootman,
            UnitType.HorseArcher => UnitHorseArcher ?? UnitArcher,
            UnitType.PaladinRider => UnitPaladinRider ?? UnitTemplar ?? UnitLieutenant,
            UnitType.Ballista => UnitBallista ?? UnitArcher,
            UnitType.Dragon => UnitDragon ?? HeroDreadlord ?? UnitCommander,
            UnitType.Berserker => UnitBerserker ?? UnitFootman,
            UnitType.Crossbowman => UnitCrossbowman ?? UnitArcher,
            UnitType.Warlock => UnitWarlock ?? UnitAcolyte,
            UnitType.Catapult => UnitCatapult ?? UnitBallista,
            UnitType.GryphonRider => UnitGryphonRider ?? UnitDragon,
            UnitType.Drone => UnitXenoDrone ?? UnitPeasant,
            UnitType.Scytheling => UnitXenoScytheling ?? UnitFootman,
            UnitType.AcidSpitter => UnitXenoSpitter ?? UnitArcher,
            UnitType.Ravager => UnitXenoRavager ?? UnitChampion,
            UnitType.Mutalisk => UnitXenoMutalisk ?? UnitDragon,
            UnitType.Cerebrate => UnitXenoCerebrate ?? UnitAcolyte,
            UnitType.BileBomber => UnitXenoBileBomber ?? UnitXenoScytheling ?? UnitFootman,
            UnitType.SporeLurker => UnitXenoSporeLurker ?? UnitXenoRavager ?? UnitChampion,
            UnitType.BroodQueen => UnitXenoBroodQueen ?? UnitXenoSpitter ?? UnitAcolyte,
            UnitType.HiveLeviathan => UnitXenoHiveLeviathan ?? UnitXenoRavager ?? UnitChampion,
            UnitType.ForestGolem => UnitNeutralForestGolem ?? UnitBerserker ?? UnitFootman,
            UnitType.EmberDrake => UnitNeutralEmberDrake ?? UnitDragon,
            UnitType.VoidStalker => UnitNeutralVoidStalker ?? UnitXenoRavager ?? UnitChampion,
            UnitType.BoneColossus => UnitNeutralBoneColossus ?? UnitXenoHiveLeviathan ?? UnitChampion,
            UnitType.Sapper => UnitSapper ?? UnitBallista ?? UnitWarlock ?? UnitFootman,
            UnitType.Broodlord => UnitXenoBroodlord ?? UnitXenoMutalisk ?? UnitDragon,
            UnitType.DireWolf => UnitNeutralDireWolf ?? UnitXenoScytheling ?? UnitFootman,
            UnitType.CrystalBasilisk => UnitNeutralCrystalBasilisk ?? UnitNeutralForestGolem ?? UnitArcher,
            UnitType.MagmaBehemoth => UnitNeutralMagmaBehemoth ?? UnitNeutralBoneColossus ?? UnitNeutralForestGolem,
            UnitType.RoyalGuard => UnitRoyalGuard ?? UnitTemplar ?? UnitFootman,
            UnitType.VoidStinger => UnitXenoVoidStinger ?? UnitXenoScytheling ?? UnitXenoRavager,
            UnitType.CarapaceCharger => UnitXenoCharger ?? UnitXenoRavager,
            UnitType.PlasmaMantis => UnitXenoMantis ?? UnitXenoSpitter,
            UnitType.ArtilleryBeetle => UnitXenoMortar ?? UnitXenoSporeLurker,
            UnitType.WraithScreecher => UnitXenoShrieker ?? UnitXenoMutalisk,
            _ => UnitPeasant
        };

        public static Texture2D? ForLandmark(LandmarkKind kind)
        {
            EnsureLoaded();
            return kind switch
            {
                LandmarkKind.Watermill => PropLandmarkWatermill,
                LandmarkKind.RuinedCastle => PropLandmarkRuinedCastle,
                LandmarkKind.VarionStatue => PropLandmarkVarionStatue,
                LandmarkKind.CrashedPod => PropLandmarkCrashedPod,
                LandmarkKind.StarwardenObelisk => PropStarwardenObelisk ?? PropRuinedPillar,
                _ => null
            };
        }

        public static Texture2D? ForCampaignHero(CampaignHeroId id)
        {
            EnsureLoaded();
            return id switch
            {
                CampaignHeroId.Aldric => PortraitAldric,
                CampaignHeroId.Lyra => PortraitLyra,
                CampaignHeroId.Bram => PortraitBram,
                CampaignHeroId.Kael => PortraitKael,
                CampaignHeroId.Kraxthul => PortraitKraxthul,
                CampaignHeroId.Vexara => PortraitVexara,
                _ => null
            };
        }

        public static Texture2D? ForUnitPortrait(UnitType type)
        {
            EnsureLoaded();
            return type switch
            {
                UnitType.Peasant => PortraitPeasant,
                UnitType.Footman => PortraitFootman,
                UnitType.Archer => PortraitArcher,
                UnitType.Acolyte => PortraitAcolyte,
                UnitType.Warden => PortraitWarden,
                UnitType.Templar => PortraitTemplar,
                UnitType.Spellbow => PortraitSpellbow,
                UnitType.Champion => PortraitChampion,
                UnitType.KnightRider => PortraitKnightRider,
                UnitType.HorseArcher => PortraitHorseArcher,
                UnitType.PaladinRider => PortraitPaladinRider,
                UnitType.Ballista => PortraitBallista,
                UnitType.Dragon => PortraitDragon,
                UnitType.Berserker => PortraitBerserker,
                UnitType.Crossbowman => PortraitCrossbowman,
                UnitType.Warlock => PortraitWarlock,
                UnitType.Catapult => PortraitCatapult,
                UnitType.GryphonRider => PortraitGryphonRider,
                UnitType.Drone => PortraitDrone,
                UnitType.Scytheling => PortraitScytheling,
                UnitType.AcidSpitter => PortraitAcidSpitter,
                UnitType.Ravager => PortraitRavager,
                UnitType.Mutalisk => PortraitMutalisk,
                UnitType.Cerebrate => PortraitCerebrate,
                UnitType.BileBomber => PortraitBileBomber,
                UnitType.SporeLurker => PortraitSporeLurker,
                UnitType.BroodQueen => PortraitBroodQueen,
                UnitType.HiveLeviathan => PortraitHiveLeviathan,
                UnitType.Sapper => PortraitSapper,
                UnitType.Broodlord => PortraitBroodlord,
                UnitType.DireWolf => PortraitDireWolf,
                UnitType.CrystalBasilisk => PortraitCrystalBasilisk,
                UnitType.MagmaBehemoth => PortraitMagmaBehemoth,
                UnitType.RoyalGuard => PortraitRoyalGuard,
                UnitType.VoidStinger => PortraitVoidStinger,
                UnitType.CarapaceCharger => PortraitXenoCharger,
                UnitType.PlasmaMantis => PortraitXenoMantis,
                UnitType.ArtilleryBeetle => PortraitXenoMortar,
                UnitType.WraithScreecher => PortraitXenoShrieker,
                UnitType.ForestGolem => PortraitForestGolem,
                UnitType.EmberDrake => PortraitEmberDrake,
                UnitType.VoidStalker => PortraitVoidStalker,
                UnitType.BoneColossus => PortraitBoneColossus,
                _ => null
            };
        }

        public static Texture2D? ForSpeakerPortrait(string speaker, UnitType fallbackUnit)
        {
            EnsureLoaded();
            if (!string.IsNullOrEmpty(speaker))
            {
                if (speaker.Contains("Aldric", System.StringComparison.OrdinalIgnoreCase)) return PortraitAldric ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Lyra", System.StringComparison.OrdinalIgnoreCase)) return PortraitLyra ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Bram", System.StringComparison.OrdinalIgnoreCase)) return PortraitBram ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Dreadlord", System.StringComparison.OrdinalIgnoreCase)) return PortraitDreadlord ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Kael", System.StringComparison.OrdinalIgnoreCase)) return PortraitKael ?? PortraitDreadlord ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Krax", System.StringComparison.OrdinalIgnoreCase)) return PortraitKraxthul ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Vex", System.StringComparison.OrdinalIgnoreCase)) return PortraitVexara ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Sapper", System.StringComparison.OrdinalIgnoreCase)) return PortraitSapper ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Broodlord", System.StringComparison.OrdinalIgnoreCase)) return PortraitBroodlord ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Dire Wolf", System.StringComparison.OrdinalIgnoreCase) || speaker.Contains("DireWolf", System.StringComparison.OrdinalIgnoreCase)) return PortraitDireWolf ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Basilisk", System.StringComparison.OrdinalIgnoreCase)) return PortraitCrystalBasilisk ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Magma", System.StringComparison.OrdinalIgnoreCase)) return PortraitMagmaBehemoth ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Golem", System.StringComparison.OrdinalIgnoreCase)) return PortraitForestGolem ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Drake", System.StringComparison.OrdinalIgnoreCase)) return PortraitEmberDrake ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Stalker", System.StringComparison.OrdinalIgnoreCase)) return PortraitVoidStalker ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Colossus", System.StringComparison.OrdinalIgnoreCase)) return PortraitBoneColossus ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Behemoth", System.StringComparison.OrdinalIgnoreCase)) return PortraitApexBehemoth ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Matriarch", System.StringComparison.OrdinalIgnoreCase)) return PortraitVenomMatriarch ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Sovereign", System.StringComparison.OrdinalIgnoreCase)) return PortraitBroodSovereign ?? ForUnitType(fallbackUnit);
                if (speaker.Contains("Cerebrate", System.StringComparison.OrdinalIgnoreCase)) return PortraitElderCerebrate ?? ForUnitType(fallbackUnit);
            }
            return ForUnitPortrait(fallbackUnit) ?? ForUnitType(fallbackUnit);
        }

        public static Texture2D? ForHeroPortrait(HeroLineage lineage)
        {
            EnsureLoaded();
            return lineage switch
            {
                HeroLineage.Warlord => PortraitWarlord ?? ForHeroLineage(lineage),
                HeroLineage.Shadowstalker => PortraitShadowstalker ?? ForHeroLineage(lineage),
                HeroLineage.Archmage => PortraitArchmage ?? ForHeroLineage(lineage),
                HeroLineage.FolkSovereign => PortraitDreadlord ?? ForHeroLineage(lineage),
                HeroLineage.ApexBehemoth => PortraitApexBehemoth ?? ForHeroLineage(lineage),
                HeroLineage.VenomMatriarch => PortraitVenomMatriarch ?? ForHeroLineage(lineage),
                HeroLineage.BroodSovereign => PortraitBroodSovereign ?? ForHeroLineage(lineage),
                HeroLineage.ElderCerebrate => PortraitElderCerebrate ?? ForHeroLineage(lineage),
                _ => ForHeroLineage(lineage)
            };
        }

        public static Texture2D? ForHeroLineage(HeroLineage lineage) => lineage switch
        {
            HeroLineage.Warlord => HeroWarlord ?? UnitCommander ?? UnitLieutenant,
            HeroLineage.Shadowstalker => HeroShadowstalker ?? UnitArcher,
            HeroLineage.Archmage => HeroArchmage ?? UnitAcolyte,
            HeroLineage.FolkSovereign => HeroDreadlord ?? UnitCommander ?? UnitLieutenant,
            HeroLineage.ApexBehemoth => UnitXenoHiveLeviathan ?? UnitXenoRavager,
            HeroLineage.VenomMatriarch => UnitXenoBroodQueen ?? UnitXenoSpitter,
            HeroLineage.BroodSovereign => UnitXenoRavager ?? UnitXenoScytheling,
            HeroLineage.ElderCerebrate => UnitXenoCerebrate ?? UnitXenoBroodQueen,
            _ => UnitCommander ?? UnitLieutenant
        };

        public static Texture2D? ForRelic(RelicKind kind)
        {
            EnsureLoaded();
            return kind switch
            {
                RelicKind.VampiricFang => IconRelicFang,
                RelicKind.BannerOfHaste => IconRelicBannerHaste ?? IconCmdRally ?? IconRelicCrown,
                RelicKind.AegisShard => IconRelicAegisShard ?? IconUpgArmor ?? IconRelicFrost,
                RelicKind.FrostbiteOrb => IconRelicFrost,
                RelicKind.CrownOfValor => IconRelicCrown,
                RelicKind.ChaliceOfRenewal => IconRelicChalice ?? IconRelicCrown,
                RelicKind.TomeOfStrength => IconRelicTomeStrength ?? IconUpgWeapon,
                RelicKind.TomeOfWisdom => IconRelicTomeWisdom ?? IconRelicFrost,
                RelicKind.TomeOfFortitude => IconRelicTomeFortitude ?? IconUpgArmor,
                RelicKind.BootsOfSwiftness => IconRelicBootsSwift ?? IconCmdMove,
                RelicKind.CloakOfShadows => IconRelicCloakShadows ?? IconCmdHold,
                RelicKind.RunebladeOfDawn => IconRelicRuneblade ?? IconUpgWeapon,
                RelicKind.VoidSymbioteCore => IconRelicVoidCore ?? IconRelicFang,
                RelicKind.CrystalOfMana => IconRelicManaCrystal ?? IconRelicFrost,
                RelicKind.HornOfTheAncients => IconRelicWarhorn ?? IconRelicCrown,
                RelicKind.ScrollOfProtection => IconRelicScrollProt ?? IconUpgMasonry,
                _ => IconRelicCrown
            };
        }

        public static Texture2D? ForConsumable(HeroConsumableKind kind)
        {
            EnsureLoaded();
            return kind switch
            {
                HeroConsumableKind.HealingSalve => IconItemSalve ?? IconRelicChalice,
                HeroConsumableKind.TownPortal => IconItemPortal ?? IconRelicFrost,
                HeroConsumableKind.ScrollOfProtection => IconRelicScrollProt ?? IconUpgMasonry,
                _ => null
            };
        }

        public static Texture2D? ForUpgrade(UpgradeKind kind)
        {
            EnsureLoaded();
            return kind switch
            {
                UpgradeKind.Weapons => IconUpgWeapon,
                UpgradeKind.Armor => IconUpgArmor,
                UpgradeKind.ArcaneMastery => IconUpgArcane ?? IconRelicFrost,
                UpgradeKind.SacredVigor => IconUpgSanctuary ?? IconRelicChalice,
                UpgradeKind.FortifiedMasonry => IconUpgMasonry ?? IconDutyBuild,
                UpgradeKind.TimberAxes => IconUpgAxes ?? IconTimber ?? IconDutyBuild,
                UpgradeKind.WarBarding => IconUpgBarding ?? IconCmdMove ?? IconUpgArmor,
                UpgradeKind.DragonfireScale => IconUpgScales ?? IconStatMagic ?? IconRelicFang,
                UpgradeKind.SiegeEngineering => IconUpgSiege ?? IconStatRanged ?? IconUpgWeapon,
                UpgradeKind.BattleTactics => IconUpgTactics ?? IconCmdCrown ?? IconRelicCrown,
                UpgradeKind.KeepTierUpgrade => IconUpgKeepTier ?? IconRelicCrown ?? BldKeep,
                _ => IconUpgWeapon
            };
        }

        public static Texture2D? ForUnitDirectional(UnitEntity u, bool facingNorth, bool inActionPose, TileKind? gatherTileKind = null, bool inWindupPose = false, bool isCarrying = false)
        {
            EnsureLoaded();
            if (u.IsHero && u.CampaignHeroId == CampaignHeroId.Kael && !u.Spec.IsXeno && HeroDreadlord != null)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && HeroDreadlordAttackBack != null) ? HeroDreadlordAttackBack : (HeroDreadlordAttack ?? HeroDreadlord);
                if (facingNorth && HeroDreadlordBack != null) return HeroDreadlordBack;
                return HeroDreadlord;
            }
            if (u.IsHero && PreservesOwnHeroSilhouette(u.Type))
            {
                // Keep mounted/flying/siege Hero body identity intact rather than swapping to a ground footman hero!
                Texture2D? baseH = u.Type switch
                {
                    UnitType.Dragon => (u.CastAnimTimer > 0.04f || inActionPose)
                        ? ((facingNorth && UnitDragonBreathBack != null) ? UnitDragonBreathBack : (UnitDragonBreath ?? UnitDragon))
                        : (facingNorth ? (inWindupPose ? (UnitDragonFlyDownBack ?? UnitDragonBack ?? UnitDragon) : (UnitDragonBack ?? UnitDragonFlyDownBack ?? UnitDragon)) : (inWindupPose ? (UnitDragonFlyDown ?? UnitDragon) : UnitDragon)),
                    UnitType.GryphonRider => (inActionPose || u.AttackAnimTimer > 0.04f) ? ((facingNorth && UnitGryphonAttackBack != null) ? UnitGryphonAttackBack : (UnitGryphonAttack ?? UnitGryphonRider))
                        : (facingNorth ? (inWindupPose ? (UnitGryphonFlyDownBack ?? UnitGryphonBack ?? UnitGryphonRider) : (UnitGryphonBack ?? UnitGryphonRider)) : (inWindupPose ? (UnitGryphonFlyDown ?? UnitGryphonRider) : UnitGryphonRider)),
                    UnitType.KnightRider => (inActionPose || u.AttackAnimTimer > 0.04f) ? ((facingNorth && UnitSunlanceAttackBack != null) ? UnitSunlanceAttackBack : (UnitSunlanceAttack ?? UnitKnightRider)) : (facingNorth ? (UnitSunlanceBack ?? UnitKnightRider) : UnitKnightRider),
                    UnitType.PaladinRider => (inActionPose || u.AttackAnimTimer > 0.04f) ? ((facingNorth && UnitDawnstriderAttackBack != null) ? UnitDawnstriderAttackBack : (UnitDawnstriderAttack ?? UnitPaladinRider)) : (facingNorth ? (UnitDawnstriderBack ?? UnitPaladinRider) : UnitPaladinRider),
                    UnitType.HorseArcher => (inActionPose || u.AttackAnimTimer > 0.04f) ? ((facingNorth && UnitWindstriderAttackBack != null) ? UnitWindstriderAttackBack : (UnitWindstriderAttack ?? UnitHorseArcher)) : (facingNorth ? (UnitWindstriderBack ?? UnitHorseArcher) : UnitHorseArcher),
                    UnitType.RoyalGuard => (inActionPose || u.AttackAnimTimer > 0.04f) ? ((facingNorth && UnitRoyalGuardAttackBack != null) ? UnitRoyalGuardAttackBack : (UnitRoyalGuardAttack ?? UnitRoyalGuard)) : (facingNorth ? (UnitRoyalGuardBack ?? UnitRoyalGuard) : UnitRoyalGuard),
                    _ => ForUnitType(u.Type)
                };
                if (baseH != null) return baseH;
            }

            // Neutral Boss Monsters: bespoke attack, windup/telegraph, breath & flight downstroke poses
            if (u.Type == UnitType.ForestGolem)
            {
                if (u.BossTelegraphTimer > 0f || inWindupPose) return UnitNeutralForestGolemWindup ?? UnitNeutralForestGolem;
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitNeutralForestGolemAttackBack != null) ? UnitNeutralForestGolemAttackBack : (UnitNeutralForestGolemAttack ?? UnitNeutralForestGolem);
                if (facingNorth && UnitNeutralForestGolemBack != null) return UnitNeutralForestGolemBack;
                return UnitNeutralForestGolem;
            }
            if (u.Type == UnitType.EmberDrake)
            {
                if (u.CastAnimTimer > 0.04f || u.BossTelegraphTimer > 0f || inActionPose)
                    return (facingNorth && UnitNeutralEmberDrakeBreathBack != null) ? UnitNeutralEmberDrakeBreathBack : (UnitNeutralEmberDrakeBreath ?? UnitNeutralEmberDrake);
                if (facingNorth && UnitNeutralEmberDrakeBack != null) return UnitNeutralEmberDrakeBack;
                if (inWindupPose) return UnitNeutralEmberDrakeDown ?? UnitNeutralEmberDrake;
                return UnitNeutralEmberDrake;
            }
            if (u.Type == UnitType.VoidStalker)
            {
                if (u.BossTelegraphTimer > 0f || inWindupPose) return UnitNeutralVoidStalkerPhase ?? UnitNeutralVoidStalker;
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitNeutralVoidStalkerAttackBack != null) ? UnitNeutralVoidStalkerAttackBack : (UnitNeutralVoidStalkerAttack ?? UnitNeutralVoidStalker);
                if (facingNorth && UnitNeutralVoidStalkerBack != null) return UnitNeutralVoidStalkerBack;
                return UnitNeutralVoidStalker;
            }
            if (u.Type == UnitType.BoneColossus)
            {
                if (u.BossTelegraphTimer > 0f || inWindupPose) return UnitNeutralBoneColossusWindup ?? UnitNeutralBoneColossus;
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitNeutralBoneColossusAttackBack != null) ? UnitNeutralBoneColossusAttackBack : (UnitNeutralBoneColossusAttack ?? UnitNeutralBoneColossus);
                if (facingNorth && UnitNeutralBoneColossusBack != null) return UnitNeutralBoneColossusBack;
                return UnitNeutralBoneColossus;
            }
            if (u.Type == UnitType.MagmaBehemoth)
            {
                if (u.BossTelegraphTimer > 0f || inWindupPose) return UnitNeutralMagmaBehemothWindup ?? UnitNeutralMagmaBehemoth;
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitNeutralMagmaBehemothAttackBack != null) ? UnitNeutralMagmaBehemothAttackBack : (UnitNeutralMagmaBehemothAttack ?? UnitNeutralMagmaBehemoth);
                if (facingNorth && UnitNeutralMagmaBehemothBack != null) return UnitNeutralMagmaBehemothBack;
                return UnitNeutralMagmaBehemoth;
            }
            if (u.Type == UnitType.CrystalBasilisk)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f || u.CastAnimTimer > 0.04f)
                    return (facingNorth && UnitNeutralCrystalBasiliskAttackBack != null) ? UnitNeutralCrystalBasiliskAttackBack : (UnitNeutralCrystalBasiliskAttack ?? UnitNeutralCrystalBasilisk);
                if (facingNorth && UnitNeutralCrystalBasiliskBack != null) return UnitNeutralCrystalBasiliskBack;
                return UnitNeutralCrystalBasilisk;
            }
            if (u.Type == UnitType.DireWolf)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitNeutralDireWolfAttackBack != null) ? UnitNeutralDireWolfAttackBack : (UnitNeutralDireWolfAttack ?? UnitNeutralDireWolf);
                if (facingNorth && UnitNeutralDireWolfBack != null) return UnitNeutralDireWolfBack;
                return UnitNeutralDireWolf;
            }
            if (u.Type == UnitType.Sapper && !u.IsHero)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitSapperAttackBack != null) ? UnitSapperAttackBack : (UnitSapperAttack ?? UnitSapper);
                if (facingNorth && UnitSapperBack != null) return UnitSapperBack;
                return UnitSapper;
            }
            if (u.Type == UnitType.Broodlord)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f || u.CastAnimTimer > 0.04f)
                    return (facingNorth && UnitXenoBroodlordAttackBack != null) ? UnitXenoBroodlordAttackBack : (UnitXenoBroodlordAttack ?? UnitXenoBroodlord);
                if (facingNorth && UnitXenoBroodlordBack != null) return UnitXenoBroodlordBack;
                if (inWindupPose) return UnitXenoBroodlordDown ?? UnitXenoBroodlord;
                return UnitXenoBroodlord;
            }
            if (u.Type == UnitType.RoyalGuard && !u.IsHero)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitRoyalGuardAttackBack != null) ? UnitRoyalGuardAttackBack : (UnitRoyalGuardAttack ?? UnitRoyalGuard);
                if (facingNorth && UnitRoyalGuardBack != null) return UnitRoyalGuardBack;
                return UnitRoyalGuard;
            }
            if (u.Type == UnitType.VoidStinger)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitXenoVoidStingerAttackBack != null) ? UnitXenoVoidStingerAttackBack : (UnitXenoVoidStingerAttack ?? UnitXenoVoidStinger);
                if (facingNorth && UnitXenoVoidStingerBack != null) return UnitXenoVoidStingerBack;
                return UnitXenoVoidStinger;
            }

            // Emberwyrm Dragon: upstroke / downstroke flight cycle + roaring fire-breath pose
            if (u.Type == UnitType.Dragon && !u.IsHero)
            {
                if (u.CastAnimTimer > 0.04f || inActionPose)
                    return (facingNorth && UnitDragonBreathBack != null) ? UnitDragonBreathBack : (UnitDragonBreath ?? UnitDragon);
                if (facingNorth)
                    return inWindupPose ? (UnitDragonFlyDownBack ?? UnitDragonBack ?? UnitDragon) : (UnitDragonBack ?? UnitDragonFlyDownBack ?? UnitDragon);
                if (inWindupPose)
                    return UnitDragonFlyDown ?? UnitDragon;
                return UnitDragon;
            }

            // Ironbolt Ballista & Brimstone Trebuchet: keep north-facing siege engines on Back sprite instead of 180° flipping to front Fired sprite!
            if (u.Type == UnitType.Ballista && !u.IsHero)
            {
                if (facingNorth && UnitBallistaBack != null)
                    return UnitBallistaBack;
                if (u.AttackAnimTimer > 0.02f || u.AttackCooldownTimer > u.Spec.AttackCooldown * 0.45f)
                    return UnitBallistaFired ?? UnitBallista;
                return UnitBallista;
            }
            if (u.Type == UnitType.Catapult && !u.IsHero)
            {
                if (facingNorth && UnitCatapultBack != null)
                    return UnitCatapultBack;
                if (u.AttackAnimTimer > 0.02f || u.AttackCooldownTimer > u.Spec.AttackCooldown * 0.50f)
                    return UnitCatapultFired ?? UnitCatapult;
                return UnitCatapult;
            }
            // Skyclaw Griffin & Brood Mutalisk: alternating wingbeat downstroke/upstroke + attack keyframes
            if (u.Type == UnitType.GryphonRider && !u.IsHero)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitGryphonAttackBack != null) ? UnitGryphonAttackBack : (UnitGryphonAttack ?? UnitGryphonRider);
                if (facingNorth)
                    return inWindupPose ? (UnitGryphonFlyDownBack ?? UnitGryphonBack ?? UnitGryphonRider) : (UnitGryphonBack ?? UnitGryphonRider);
                return inWindupPose ? (UnitGryphonFlyDown ?? UnitGryphonRider) : UnitGryphonRider;
            }
            if (u.Type == UnitType.Mutalisk)
            {
                if (inActionPose || u.AttackAnimTimer > 0.04f)
                    return (facingNorth && UnitXenoMutaliskAttackBack != null) ? UnitXenoMutaliskAttackBack : (UnitXenoMutaliskAttack ?? UnitXenoMutalisk);
                if (facingNorth)
                    return inWindupPose ? (UnitXenoMutaliskDownBack ?? UnitXenoMutaliskBack ?? UnitXenoMutalisk) : (UnitXenoMutaliskBack ?? UnitXenoMutalisk);
                return inWindupPose ? (UnitXenoMutaliskDown ?? UnitXenoMutalisk) : UnitXenoMutalisk;
            }
            // Xeno Hive action/gather/cast keyframes (prioritized over back-3/4 idle)
            if (u.Spec.IsXeno)
            {
                if (u.Type == UnitType.SporeLurker && u.IsBurrowed)
                    return UnitXenoSporeLurkerBurrowed ?? UnitXenoSporeLurker;
                if (u.Type == UnitType.SporeLurker && (inActionPose || u.AttackAnimTimer > 0.04f))
                    return (facingNorth && UnitXenoSporeLurkerAttackBack != null) ? UnitXenoSporeLurkerAttackBack : (UnitXenoSporeLurkerAttack ?? UnitXenoSporeLurker);
                if (u.Type == UnitType.BileBomber && (inActionPose || u.AttackAnimTimer > 0.04f))
                    return (facingNorth && UnitXenoBileBomberAttackBack != null) ? UnitXenoBileBomberAttackBack : (UnitXenoBileBomberAttack ?? UnitXenoBileBomber);
                if (u.Type == UnitType.Drone && isCarrying)
                {
                    if (u.CarriedResourceKind == TileKind.Forest)
                    {
                        if (facingNorth && UnitXenoDroneCarryTimberBack != null) return UnitXenoDroneCarryTimberBack;
                        if (!facingNorth && UnitXenoDroneCarryTimber != null) return UnitXenoDroneCarryTimber;
                    }
                    if (facingNorth && UnitXenoDroneCarryBack != null) return UnitXenoDroneCarryBack;
                    if (!facingNorth && UnitXenoDroneCarry != null) return UnitXenoDroneCarry;
                }
                if (u.Type == UnitType.Drone && u.State == UnitState.Combat && (u.AttackAnimTimer > 0.04f || inActionPose))
                    return UnitXenoDroneAttack ?? UnitXenoDroneGather ?? UnitXenoDrone;
                if (u.Type == UnitType.Drone && (inActionPose || inWindupPose))
                    return UnitXenoDroneGather ?? UnitXenoDrone;
                if (u.Type == UnitType.Scytheling && inActionPose)
                    return (facingNorth && UnitXenoScythelingAttackBack != null) ? UnitXenoScythelingAttackBack : (UnitXenoScythelingAttack ?? UnitXenoScytheling);
                if (u.Type == UnitType.AcidSpitter && (inActionPose || u.CastAnimTimer > 0.04f))
                    return (facingNorth && UnitXenoSpitterAttackBack != null) ? UnitXenoSpitterAttackBack : (UnitXenoSpitterAttack ?? UnitXenoSpitter);
                if (u.Type == UnitType.Ravager && inActionPose)
                    return (facingNorth && UnitXenoRavagerAttackBack != null) ? UnitXenoRavagerAttackBack : (UnitXenoRavagerAttack ?? UnitXenoRavager);
                if (u.Type == UnitType.Cerebrate && (inActionPose || u.CastAnimTimer > 0.04f))
                    return (facingNorth && UnitXenoCerebrateCastBack != null) ? UnitXenoCerebrateCastBack : (UnitXenoCerebrateCast ?? UnitXenoCerebrate);
                if (u.Type == UnitType.BroodQueen && (inActionPose || u.CastAnimTimer > 0.04f))
                    return (facingNorth && UnitXenoBroodQueenCastBack != null) ? UnitXenoBroodQueenCastBack : (UnitXenoBroodQueenCast ?? UnitXenoBroodQueen);
                if (u.Type == UnitType.HiveLeviathan && (inActionPose || u.AttackAnimTimer > 0.04f))
                    return (facingNorth && UnitXenoLeviathanAttackBack != null) ? UnitXenoLeviathanAttackBack : (UnitXenoLeviathanAttack ?? UnitXenoHiveLeviathan);
                if (facingNorth)
                {
                    Texture2D? xb = u.Type switch
                    {
                        UnitType.Drone => UnitXenoDroneBack ?? UnitXenoDrone,
                        UnitType.Scytheling => UnitXenoScythelingBack ?? UnitXenoScytheling,
                        UnitType.AcidSpitter => UnitXenoSpitterBack,
                        UnitType.Ravager => UnitXenoRavagerBack,
                        UnitType.BileBomber => UnitXenoBileBomberBack,
                        UnitType.Mutalisk => UnitXenoMutaliskBack ?? UnitXenoMutalisk,
                        UnitType.SporeLurker => UnitXenoSporeLurkerBack,
                        UnitType.Cerebrate => UnitXenoCerebrateBack,
                        UnitType.BroodQueen => UnitXenoBroodQueenBack ?? UnitXenoBroodQueen,
                        UnitType.HiveLeviathan => UnitXenoLeviathanBack ?? UnitXenoHiveLeviathan,
                        UnitType.CarapaceCharger => UnitXenoChargerBack ?? UnitXenoCharger,
                        UnitType.PlasmaMantis => UnitXenoMantisBack ?? UnitXenoMantis,
                        UnitType.ArtilleryBeetle => UnitXenoMortarBack ?? UnitXenoMortar,
                        UnitType.WraithScreecher => UnitXenoShriekerBack ?? UnitXenoShrieker,
                        _ => null
                    };
                    if (xb != null) return xb;
                }
                return ForUnitType(u.Type);
            }

            // Peasant carrying timber logs or golden ore sack (front & back 3/4!)
            if (u.Type == UnitType.Peasant && isCarrying)
            {
                if (u.CarriedResourceKind == TileKind.OreVein)
                {
                    if (facingNorth && UnitPeasantCarryOreBack != null) return UnitPeasantCarryOreBack;
                    if (!facingNorth && UnitPeasantCarryOre != null) return UnitPeasantCarryOre;
                }
                if (facingNorth && UnitPeasantCarryBack != null) return UnitPeasantCarryBack;
                if (!facingNorth && UnitPeasantCarry != null) return UnitPeasantCarry;
            }
            // Peasant active chop/mine/build poses play in ALL directions (including North, matching Drone!)
            if (u.Type == UnitType.Peasant && (inWindupPose || inActionPose))
            {
                if (inWindupPose)
                {
                    Texture2D? wu = u.State == UnitState.Building
                        ? (UnitPeasantBuild ?? UnitPeasantAction)
                        : (gatherTileKind == TileKind.OreVein ? (UnitPeasantMineUp ?? UnitPeasantMine) : (UnitPeasantChopUp ?? UnitPeasantAction));
                    if (wu != null) return wu;
                }
                else
                {
                    Texture2D? pa = u.State == UnitState.Building
                        ? (UnitPeasantBuild ?? UnitPeasantAction)
                        : (gatherTileKind == TileKind.OreVein ? (UnitPeasantMine ?? UnitPeasantAction) : UnitPeasantAction);
                    if (pa != null) return pa;
                }
            }

            // Dramatic overhead windup keyframes (raise axe / pickaxe / sword before strike!)
            if (inWindupPose && !facingNorth)
            {
                if (u.Type == UnitType.Footman && !u.IsHero && !u.IsLieutenant && UnitFootmanWindup != null)
                {
                    return UnitFootmanWindup;
                }
            }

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
                        HeroLineage.FolkSovereign => HeroDreadlordAttack ?? HeroDreadlord,
                        _ => UnitCommanderAttack ?? UnitLieutenantAttack
                    };
                }
                else if (!u.IsHero && !PreservesOwnOfficerSprite(u.Type) && u.LtArchetype != LieutenantArchetype.None && u.LtArchetype != LieutenantArchetype.GrandChampionOfficer)
                {
                    act = u.LtArchetype switch
                    {
                        LieutenantArchetype.VanguardCaptain => UnitLtVanguardAttack ?? UnitLtVanguard ?? UnitLieutenantAttack,
                        LieutenantArchetype.RunebladeMarshal => UnitLtRunebladeAttack ?? UnitLtRuneblade ?? UnitLieutenantAttack,
                        LieutenantArchetype.AstralRanger => UnitLtAstralAttack ?? UnitLtAstral ?? UnitLieutenantAttack,
                        LieutenantArchetype.StormriderCaptain => UnitLtStormriderAttack ?? UnitLtStormrider ?? UnitKnightRider ?? UnitCommanderAttack,
                        _ => UnitLieutenantAttack
                    };
                }
                else if (!u.IsHero && (u.Type == UnitType.Champion || u.LtArchetype == LieutenantArchetype.GrandChampionOfficer))
                {
                    act = (u.CastAnimTimer > 0.08f && UnitChampionCast != null) ? UnitChampionCast : (UnitChampionAttack ?? UnitChampion);
                }
                else if (u.IsCommander && !PreservesOwnOfficerSprite(u.Type))
                {
                    act = UnitCommanderAttack ?? UnitLieutenantAttack;
                }
                else if (u.IsLieutenant && !PreservesOwnOfficerSprite(u.Type))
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
                        UnitType.KnightRider => UnitSunlanceAttack ?? UnitKnightRider,
                        UnitType.HorseArcher => UnitWindstriderAttack ?? UnitHorseArcher,
                        UnitType.PaladinRider => UnitDawnstriderAttack ?? UnitPaladinRider,
                        UnitType.Ballista => UnitBallista,
                        UnitType.Dragon => UnitDragon,
                        UnitType.Berserker => UnitIronbreakerAttack ?? UnitBerserker ?? UnitFootmanAttack,
                        UnitType.Crossbowman => UnitArbalestAttack ?? UnitCrossbowman ?? UnitArcherAttack,
                        UnitType.Warlock => UnitPyromancerCast ?? UnitWarlock ?? UnitAcolyteCast,
                        UnitType.Catapult => UnitCatapult ?? UnitBallista,
                        UnitType.GryphonRider => UnitGryphonRider ?? UnitDragon,
                        UnitType.Drone => UnitXenoDrone,
                        UnitType.Scytheling => UnitXenoScytheling,
                        UnitType.AcidSpitter => UnitXenoSpitter,
                        UnitType.Ravager => UnitXenoRavager,
                        UnitType.Mutalisk => UnitXenoMutalisk,
                        UnitType.Cerebrate => UnitXenoCerebrate,
                        UnitType.SporeLurker => UnitXenoSporeLurker,
                        _ => null
                    };
                }
                if (act != null) return act;
            }

            if (facingNorth)
            {
                if (inActionPose)
                {
                    if (u.IsHero)
                    {
                        Texture2D? hab = u.HeroLineage switch
                        {
                            HeroLineage.Warlord => HeroWarlordAttackBack,
                            HeroLineage.Shadowstalker => HeroShadowstalkerAttackBack,
                            HeroLineage.Archmage => HeroArchmageCastBack,
                            HeroLineage.FolkSovereign => HeroDreadlordAttackBack ?? HeroDreadlordAttack ?? HeroDreadlord,
                            _ => UnitCommanderAttackBack
                        };
                        if (hab != null) return hab;
                    }
                    if (!u.IsHero && !PreservesOwnOfficerSprite(u.Type) && u.LtArchetype != LieutenantArchetype.None && u.LtArchetype != LieutenantArchetype.GrandChampionOfficer)
                    {
                        Texture2D? ltab = u.LtArchetype switch
                        {
                            LieutenantArchetype.VanguardCaptain => UnitLtVanguardAttackBack,
                            LieutenantArchetype.RunebladeMarshal => UnitLtRunebladeAttackBack,
                            LieutenantArchetype.AstralRanger => UnitLtAstralAttackBack,
                            LieutenantArchetype.StormriderCaptain => UnitLtStormriderAttackBack ?? UnitLtStormriderAttack ?? UnitLtStormrider,
                            _ => null
                        };
                        if (ltab != null) return ltab;
                    }
                    if (!u.IsHero && u.IsCommander && !PreservesOwnOfficerSprite(u.Type) && UnitCommanderAttackBack != null)
                        return UnitCommanderAttackBack;
                    if (!u.IsHero && u.IsLieutenant && !PreservesOwnOfficerSprite(u.Type) && UnitLieutenantAttack != null)
                        return UnitLieutenantAttack;
                    Texture2D? nb = u.Type switch
                    {
                        UnitType.Footman when !u.IsHero && !u.IsLieutenant => UnitFootmanAttackBack,
                        UnitType.Archer when !u.IsHero => UnitArcherAttackBack,
                        UnitType.KnightRider when !u.IsHero => UnitSunlanceAttackBack,
                        UnitType.PaladinRider when !u.IsHero => UnitDawnstriderAttackBack ?? UnitDawnstriderAttack ?? UnitDawnstriderBack ?? UnitPaladinRider,
                        UnitType.HorseArcher when !u.IsHero => UnitWindstriderAttackBack,
                        UnitType.Warden when !u.IsHero && !u.IsLieutenant => UnitWardenAttackBack ?? UnitWardenAttack ?? UnitWardenBack ?? UnitWarden,
                        UnitType.Templar when !u.IsHero && !u.IsLieutenant => UnitTemplarAttackBack ?? UnitTemplarAttack ?? UnitTemplarBack ?? UnitTemplar,
                        UnitType.Spellbow when !u.IsHero && !u.IsLieutenant => UnitSpellbowAttackBack,
                        UnitType.Berserker when !u.IsHero => UnitIronbreakerAttackBack ?? UnitIronbreakerAttack,
                        UnitType.Crossbowman when !u.IsHero => UnitArbalestAttackBack ?? UnitArbalestBack ?? UnitArbalestAttack,
                        UnitType.Warlock when !u.IsHero => UnitWarlockCastBack,
                        UnitType.Acolyte when !u.IsHero => UnitAcolyteCastBack ?? UnitAcolyteCast ?? UnitAcolyteBack ?? UnitAcolyte,
                        UnitType.Champion when !u.IsHero => UnitChampionAttackBack ?? UnitChampionBack ?? UnitChampionAttack,
                        _ => null
                    };
                    if (nb != null) return nb;
                }
                if (u.IsHero)
                {
                    Texture2D? hb = u.HeroLineage switch
                    {
                        HeroLineage.Warlord => HeroWarlordBack,
                        HeroLineage.Shadowstalker => HeroShadowstalkerBack,
                        HeroLineage.Archmage => HeroArchmageBack ?? HeroArchmage,
                        HeroLineage.FolkSovereign => HeroDreadlordBack ?? HeroDreadlord,
                        _ => UnitCommanderBack ?? UnitLieutenantBack
                    };
                    if (hb != null) return hb;
                }
                if (!u.IsHero && !PreservesOwnOfficerSprite(u.Type) && u.LtArchetype != LieutenantArchetype.None && u.LtArchetype != LieutenantArchetype.GrandChampionOfficer)
                {
                    Texture2D? ltb = u.LtArchetype switch
                    {
                        LieutenantArchetype.VanguardCaptain => UnitLtVanguardBack ?? UnitLtVanguard ?? UnitLieutenantBack,
                        LieutenantArchetype.RunebladeMarshal => UnitLtRunebladeBack ?? UnitLtRuneblade ?? UnitLieutenantBack,
                        LieutenantArchetype.AstralRanger => UnitLtAstralBack ?? UnitLtAstral ?? UnitLieutenantBack,
                        LieutenantArchetype.StormriderCaptain => UnitLtStormriderBack ?? UnitLtStormrider ?? UnitKnightRider ?? UnitLieutenantBack,
                        _ => UnitLieutenantBack
                    };
                    if (ltb != null) return ltb;
                }
                if (u.IsCommander && !PreservesOwnOfficerSprite(u.Type) && UnitCommanderBack != null) return UnitCommanderBack;
                if (u.IsLieutenant && !PreservesOwnOfficerSprite(u.Type) && UnitLieutenantBack != null) return UnitLieutenantBack;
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
                    UnitType.KnightRider => UnitSunlanceBack ?? UnitKnightRider ?? UnitFootmanBack,
                    UnitType.HorseArcher => UnitWindstriderBack ?? UnitHorseArcher ?? UnitArcherBack,
                    UnitType.PaladinRider => UnitDawnstriderBack ?? UnitPaladinRider ?? UnitTemplarBack,
                    UnitType.Ballista => UnitBallistaBack ?? UnitBallista ?? UnitArcherBack,
                    UnitType.Dragon => UnitDragonBack ?? UnitDragonFlyDownBack ?? UnitDragon ?? UnitCommanderBack,
                    UnitType.Berserker => UnitIronbreakerBack ?? UnitBerserker ?? UnitFootmanBack,
                    UnitType.Crossbowman => UnitArbalestBack ?? UnitCrossbowman ?? UnitArcherBack,
                    UnitType.Warlock => UnitPyromancerBack ?? UnitWarlock ?? UnitAcolyteBack,
                    UnitType.Catapult => UnitCatapultBack ?? UnitCatapult ?? UnitBallista,
                    UnitType.GryphonRider => UnitGryphonBack ?? UnitGryphonRider ?? UnitDragon,
                    _ => UnitPeasantBack
                };
                if (ub != null) return ub;
            }

            return ForUnit(u);
        }

        public static Texture2D? ForCorpse(UnitType type, OfficerRank rank, HeroLineage lineage, LieutenantArchetype ltArchetype = LieutenantArchetype.None, FactionId faction = FactionId.Player)
        {
            EnsureLoaded();
            if (lineage != HeroLineage.None && faction == FactionId.Enemy && !GameCatalog.GetUnit(type).IsXeno && HeroDreadlord != null)
                return HeroDreadlord;
            return ForUnitArchetype(type, rank, lineage, ltArchetype);
        }

        private static Texture2D? ForUnitArchetype(UnitType type, OfficerRank rank, HeroLineage lineage, LieutenantArchetype ltArchetype = LieutenantArchetype.None)
        {
            EnsureLoaded();
            if (GameCatalog.GetUnit(type).IsXeno)
                return ForUnitType(type);
            if (lineage != HeroLineage.None)
            {
                Texture2D? h = ForHeroLineage(lineage);
                if (h != null) return h;
            }
            if (PreservesOwnOfficerSprite(type))
                return ForUnitType(type);
            if (ltArchetype != LieutenantArchetype.None && ltArchetype != LieutenantArchetype.GrandChampionOfficer)
            {
                Texture2D? lt = ForLieutenantArchetype(ltArchetype);
                if (lt != null) return lt;
            }
            if (ltArchetype == LieutenantArchetype.GrandChampionOfficer && UnitChampion != null) return UnitChampion;
            if (rank == OfficerRank.Commander && UnitCommander != null) return UnitCommander;
            if (rank == OfficerRank.Lieutenant && UnitLieutenant != null) return UnitLieutenant;
            return ForUnitType(type);
        }

        public static Texture2D? ForBuilding(BuildingEntity b, int keepTier)
        {
            EnsureLoaded();
            if (b.Type == BuildingType.Keep)
            {
                if (keepTier >= 3 && BldKeepT3 != null) return BldKeepT3;
                if (keepTier >= 2 && BldKeepT2 != null) return BldKeepT2;
            }
            else if (b.Type == BuildingType.Overhive)
            {
                if (keepTier >= 3 && BldXenoOverhiveT3 != null) return BldXenoOverhiveT3;
                if (keepTier >= 2 && BldXenoOverhiveT2 != null) return BldXenoOverhiveT2;
            }
            else if (b.Type == BuildingType.Watchtower)
            {
                if (b.TowerMode == TowerUpgradeMode.ArcaneFrost && BldWatchtowerFrost != null) return BldWatchtowerFrost;
                if (b.TowerMode == TowerUpgradeMode.HeavyCannon && BldWatchtowerCannon != null) return BldWatchtowerCannon;
            }
            else if (b.Type == BuildingType.SpineCrawler && b.TowerMode == TowerUpgradeMode.VenomAcid && BldXenoSpineVenom != null)
                return BldXenoSpineVenom;
            else if (b.Type == BuildingType.SporeCannon && b.TowerMode == TowerUpgradeMode.BioPlasma && BldXenoSporePlasma != null)
                return BldXenoSporePlasma;
            else if (keepTier >= 2)
            {
                Texture2D? t2 = b.Type switch
                {
                    BuildingType.Barracks => BldBarracksT2,
                    BuildingType.ArcheryRange => BldArcheryRangeT2,
                    BuildingType.Blacksmith => BldBlacksmithT2,
                    BuildingType.Stables => BldStablesT2,
                    BuildingType.SpawningPool => BldXenoSpawningPoolT2,
                    BuildingType.SporeNest => BldXenoSporeNestT2,
                    BuildingType.EvoChamber => BldXenoEvoChamberT2,
                    BuildingType.BioSpire => BldXenoBioSpireT2,
                    BuildingType.Hovel => BldHovelT2,
                    BuildingType.LumberMill => BldLumberMillT2,
                    BuildingType.ArcaneSanctum => BldArcaneSanctumT2,
                    BuildingType.AltarOfLords => BldAltarT2,
                    BuildingType.BroodPit => BldXenoBroodPitT2,
                    BuildingType.AbyssalDen => BldXenoAbyssalDenT2,
                    _ => null
                };
                if (t2 != null) return t2;
            }
            return ForBuilding(b.Type);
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
                BuildingType.Stables => BldStables ?? BldHovel,
                BuildingType.DragonRoost => BldDragonRoost ?? BldAltar,
                BuildingType.SiegeWorkshop => BldSiegeWorkshop ?? BldBlacksmith,
                BuildingType.Overhive => BldXenoOverhive ?? BldKeep,
                BuildingType.BroodPit => BldXenoBroodPit ?? BldHovel,
                BuildingType.SpawningPool => BldXenoSpawningPool ?? BldBarracks,
                BuildingType.SporeNest => BldXenoSporeNest ?? BldArcheryRange,
                BuildingType.SpineCrawler => BldXenoSpineCrawler ?? BldWatchtower,
                BuildingType.BioSpire => BldXenoBioSpire ?? BldDragonRoost,
                BuildingType.EvoChamber => BldXenoEvoChamber ?? BldBlacksmith,
                BuildingType.SporeCannon => BldXenoSporeCannon ?? BldXenoSpineCrawler ?? BldWatchtower,
                BuildingType.AbyssalDen => BldXenoAbyssalDen ?? BldXenoSpawningPool ?? BldDragonRoost,
                BuildingType.ChitinFoundry => BldXenoChitinFoundry ?? BldXenoEvoChamber ?? BldBlacksmith,
                BuildingType.SynapseSpire => BldXenoSynapseSpire ?? BldXenoBioSpire ?? BldAltar,
                BuildingType.MyceliumExtractor => BldXenoMyceliumVat ?? BldXenoBroodPit ?? BldLumberMill,
                _ => BldHovel
            };
        }

        /// <summary>
        /// Returns a Warcraft-2 style multi-frame directional walk sprite sheet for the given unit when authored.
        /// Returning null falls back seamlessly to the single-frame sprite with counter-scissoring leg stride shader.
        /// </summary>
        public static UnitWalkSheet? TryGetWalkSheet(UnitEntity u, bool isCarrying)
        {
            EnsureLoaded();
            if (u.Type == UnitType.Peasant && isCarrying)
            {
                return u.CarriedResourceKind == TileKind.OreVein ? WalkPeasantCarryOre : WalkPeasantCarry;
            }
            if (u.Type == UnitType.Drone && isCarrying)
            {
                return u.CarriedResourceKind == TileKind.Forest ? WalkXenoDroneCarryTimber : WalkXenoDroneCarry;
            }
            if (u.IsHero && !u.Spec.IsXeno && !PreservesOwnHeroSilhouette(u.Type))
            {
                return u.HeroLineage switch
                {
                    HeroLineage.Warlord => WalkHeroWarlord,
                    HeroLineage.Shadowstalker => WalkHeroShadowstalker,
                    HeroLineage.Archmage => WalkHeroArchmage,
                    HeroLineage.FolkSovereign => WalkHeroDreadlord,
                    _ => WalkCommander
                };
            }
            if (!u.IsHero && !u.Spec.IsXeno && !PreservesOwnOfficerSprite(u.Type))
            {
                if (u.LtArchetype != LieutenantArchetype.None && u.LtArchetype != LieutenantArchetype.GrandChampionOfficer)
                {
                    return u.LtArchetype switch
                    {
                        LieutenantArchetype.VanguardCaptain => WalkLtVanguard,
                        LieutenantArchetype.RunebladeMarshal => WalkLtRuneblade,
                        LieutenantArchetype.AstralRanger => WalkLtAstral,
                        LieutenantArchetype.StormriderCaptain => WalkLtStormrider,
                        _ => null
                    };
                }
                if (u.IsCommander) return WalkCommander;
                if (u.IsLieutenant) return WalkLieutenant;
            }
            return u.Type switch
            {
                UnitType.Footman => WalkFootman,
                UnitType.Peasant => WalkPeasant,
                UnitType.Archer => WalkArcher,
                UnitType.Acolyte => WalkAcolyte,
                UnitType.Warden => WalkWarden,
                UnitType.Templar => WalkTemplar,
                UnitType.Spellbow => WalkSpellbow,
                UnitType.Champion => WalkChampion,
                UnitType.Berserker => WalkIronbreaker,
                UnitType.Crossbowman => WalkArbalest,
                UnitType.Warlock => WalkPyromancer,
                UnitType.RoyalGuard => WalkRoyalGuard,
                UnitType.Sapper => WalkSapper,
                UnitType.KnightRider => WalkSunlance,
                UnitType.PaladinRider => WalkDawnstrider,
                UnitType.HorseArcher => WalkWindstrider,
                UnitType.Drone => WalkXenoDrone,
                UnitType.Scytheling => WalkXenoScytheling,
                UnitType.AcidSpitter => WalkXenoSpitter,
                UnitType.Ravager => WalkXenoRavager,
                UnitType.BileBomber => WalkXenoBileBomber,
                UnitType.SporeLurker => WalkXenoSporeLurker,
                UnitType.BroodQueen => WalkXenoBroodQueen,
                UnitType.HiveLeviathan => WalkXenoLeviathan,
                UnitType.VoidStinger => WalkXenoVoidStinger,
                UnitType.CarapaceCharger => WalkXenoCharger,
                UnitType.PlasmaMantis => WalkXenoMantis,
                UnitType.ArtilleryBeetle => WalkXenoMortar,
                UnitType.ForestGolem => WalkForestGolem,
                UnitType.BoneColossus => WalkBoneColossus,
                UnitType.VoidStalker => WalkVoidStalker,
                UnitType.MagmaBehemoth => WalkMagmaBehemoth,
                UnitType.CrystalBasilisk => WalkCrystalBasilisk,
                UnitType.DireWolf => WalkDireWolf,
                _ => null
            };
        }

        private static UnitWalkSheet? LoadWalkSheet(string path, int cols, int defaultRows, WalkSheetLayout layout, float stridePx = 32f)
        {
            var tex = LoadTex(path);
            if (tex == null || cols <= 0) return null;
            int cellW = System.Math.Max(1, tex.GetWidth() / cols);
            int inferredRows = System.Math.Max(1, tex.GetHeight() / cellW);
            int rows = inferredRows >= 1 ? inferredRows : System.Math.Max(1, defaultRows);
            var resolvedLayout = rows >= 5 ? WalkSheetLayout.FiveDir : (rows >= 3 ? WalkSheetLayout.ThreeDir : WalkSheetLayout.TwoDir);
            return new UnitWalkSheet(tex, cols, rows, resolvedLayout == layout ? layout : resolvedLayout, stridePx);
        }

        private static Texture2D? LoadTex(string path) =>
            ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
    }
}
