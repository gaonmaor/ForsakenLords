using System;
using System.Linq;
using ForsakenLords.Audio;
using ForsakenLords.Core;
using ForsakenLords.Input;
using ForsakenLords.Rendering;
using ForsakenLords.UI;
using Godot;

namespace ForsakenLords.Judge
{
    /// <summary>
    /// Debug-only automated 48-second 60 FPS gameplay trailer choreographer for v1.96.0.
    /// Launch with: godot --resolution 1920x1080 --write-movie store_kit/video/ForsakenLords_v1.96.0_Trailer_Raw.avi --fixed-fps 60 -- --store-trailer
    /// </summary>
    public sealed class TrailerDirector : IDisposable
    {
        public bool Active { get; private set; }
        public bool Done { get; private set; }

        public void Dispose()
        {
#if DEBUG
            _overlay?.QueueFree();
            _overlay = null;
            _captionBox = null;
            _captionLbl = null;
            _captionSubLbl = null;
            _fadeRect = null;
            _endCard = null;
#endif
        }

#if DEBUG
        private float _time;
        private int _beat = -1;
        private CanvasLayer? _overlay;
        private PanelContainer? _captionBox;
        private Label? _captionLbl;
        private Label? _captionSubLbl;
        private ColorRect? _fadeRect;
        private Control? _endCard;
        private Vector2 _camFrom;
        private Vector2 _camTo;
        private float _zoomFrom = 1.0f;
        private float _zoomTo = 1.0f;
        private float _beatStart;
        private float _beatEnd = 14.0f;
        private Vec2 _arena;
        private Vec2 _siegeArena;
        private Vec2 _dragonArena;
        private Vec2 _heroArena;
        private bool _triggeredSiegeBoom;
        private bool _triggeredUlt;
        private bool _triggeredDragonFire;

        public void Activate(Node rootNode)
        {
            Active = true;
            _time = 0f;
            _beat = -1;
            BuildOverlay(rootNode);
            GD.Print("[TrailerDirector] Active — choreographing 66.5s 60 FPS v1.96.0 voiced gameplay trailer...");
        }

        private void BuildOverlay(Node rootNode)
        {
            SpriteVault.EnsureLoaded();
            var titleFont = GD.Load<Font>("res://Assets/Fonts/Cinzel-Variable.ttf") ?? ThemeDB.FallbackFont;
            var boldFont = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            var semiFont = GD.Load<Font>("res://Assets/Fonts/Rajdhani-SemiBold.ttf") ?? ThemeDB.FallbackFont;
            var logoTex = ResourceLoader.Exists("res://Assets/Sprites/ui/wonky_wolf_logo.png")
                ? GD.Load<Texture2D>("res://Assets/Sprites/ui/wonky_wolf_logo.png") : null;

            _overlay = new CanvasLayer { Layer = 60, Name = "TrailerOverlay" };
            rootNode.AddChild(_overlay);

            var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _overlay.AddChild(root);

            var botScrim = new ColorRect { Color = new Color(0.02f, 0.025f, 0.045f, 0.62f), MouseFilter = Control.MouseFilterEnum.Ignore };
            botScrim.AnchorLeft = 0; botScrim.AnchorRight = 1; botScrim.AnchorTop = 1; botScrim.AnchorBottom = 1;
            botScrim.OffsetTop = -132; botScrim.OffsetBottom = 0;
            root.AddChild(botScrim);

            _captionBox = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            var capStyle = new StyleBoxFlat
            {
                BgColor = new Color(0.04f, 0.05f, 0.08f, 0.90f),
                BorderColor = new Color(0.94f, 0.76f, 0.30f, 0.94f),
                BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
                ContentMarginLeft = 32, ContentMarginRight = 32, ContentMarginTop = 11, ContentMarginBottom = 11
            };
            _captionBox.AddThemeStyleboxOverride("panel", capStyle);
            _captionBox.AnchorLeft = 0.5f; _captionBox.AnchorRight = 0.5f;
            _captionBox.AnchorTop = 1; _captionBox.AnchorBottom = 1;
            _captionBox.OffsetLeft = -620; _captionBox.OffsetRight = 620;
            _captionBox.OffsetTop = -114; _captionBox.OffsetBottom = -18;
            root.AddChild(_captionBox);

            var capVb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            capVb.AddThemeConstantOverride("separation", 4);
            _captionBox.AddChild(capVb);

            _captionLbl = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _captionLbl.AddThemeFontOverride("font", titleFont);
            _captionLbl.AddThemeFontSizeOverride("font_size", 26);
            _captionLbl.AddThemeColorOverride("font_color", new Color(1.0f, 0.88f, 0.44f));
            _captionLbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.94f));
            _captionLbl.AddThemeConstantOverride("shadow_offset_y", 2);
            capVb.AddChild(_captionLbl);

            _captionSubLbl = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _captionSubLbl.AddThemeFontOverride("font", semiFont);
            _captionSubLbl.AddThemeFontSizeOverride("font_size", 20);
            _captionSubLbl.AddThemeColorOverride("font_color", new Color(0.94f, 0.95f, 0.99f));
            _captionSubLbl.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.90f));
            _captionSubLbl.AddThemeConstantOverride("shadow_offset_y", 1);
            capVb.AddChild(_captionSubLbl);

            _fadeRect = new ColorRect { Color = new Color(0.02f, 0.025f, 0.04f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
            _fadeRect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            root.AddChild(_fadeRect);

            // Ornate Key-Art End Card (Beat 5: 28.5s - 34.0s)
            _endCard = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
            _endCard.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            root.AddChild(_endCard);

            var ecBg = new ColorRect { Color = new Color(0.02f, 0.025f, 0.045f, 1f), MouseFilter = Control.MouseFilterEnum.Ignore };
            ecBg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _endCard.AddChild(ecBg);

            if (SpriteVault.TitleKeyArt != null)
            {
                var art = new TextureRect
                {
                    Texture = SpriteVault.TitleKeyArt,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                art.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                _endCard.AddChild(art);
            }

            var dim = new ColorRect { Color = new Color(0.02f, 0.025f, 0.05f, 0.62f), MouseFilter = Control.MouseFilterEnum.Ignore };
            dim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _endCard.AddChild(dim);

            var center = new CenterContainer();
            center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            _endCard.AddChild(center);

            var vb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            vb.AddThemeConstantOverride("separation", 12);
            center.AddChild(vb);

            if (logoTex != null)
            {
                vb.AddChild(new TextureRect
                {
                    Texture = logoTex,
                    CustomMinimumSize = new Vector2(126, 126),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
                });
            }

            var studio = new Label { Text = "WONKY WOLF GAMES", HorizontalAlignment = HorizontalAlignment.Center };
            studio.AddThemeFontOverride("font", boldFont);
            studio.AddThemeFontSizeOverride("font_size", 22);
            studio.AddThemeColorOverride("font_color", new Color(0.56f, 0.90f, 1.0f));
            vb.AddChild(studio);

            var title = new Label { Text = "FORSAKEN LORDS", HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontOverride("font", titleFont);
            title.AddThemeFontSizeOverride("font_size", 82);
            title.AddThemeColorOverride("font_color", new Color(0.98f, 0.85f, 0.42f));
            title.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.94f));
            title.AddThemeConstantOverride("shadow_offset_y", 4);
            vb.AddChild(title);

            var sub = new Label { Text = LoreCatalog.ChronicleSubtitle, HorizontalAlignment = HorizontalAlignment.Center };
            sub.AddThemeFontOverride("font", titleFont);
            sub.AddThemeFontSizeOverride("font_size", 26);
            sub.AddThemeColorOverride("font_color", new Color(0.96f, 0.90f, 0.78f));
            vb.AddChild(sub);

            var tag = new Label { Text = "IRON CROWN  •  XENO HIVE  •  16-MISSION CAMPAIGN  •  SURVIVAL  •  LAN PVP  •  487 VOICES", HorizontalAlignment = HorizontalAlignment.Center };
            tag.AddThemeFontOverride("font", boldFont);
            tag.AddThemeFontSizeOverride("font_size", 24);
            tag.AddThemeColorOverride("font_color", new Color(1.0f, 0.62f, 0.28f));
            vb.AddChild(tag);

            var cta = new Label { Text = "v1.96.0  •  Touch-First & Desktop RTS  •  Map Editor & Replay Theater  •  Play Free on Web, Android & Windows", HorizontalAlignment = HorizontalAlignment.Center };
            cta.AddThemeFontOverride("font", semiFont);
            cta.AddThemeFontSizeOverride("font_size", 23);
            cta.AddThemeColorOverride("font_color", new Color(0.90f, 0.94f, 1.0f));
            vb.AddChild(cta);
        }

        private void SetCaption(string headline, string subline = "")
        {
            if (_captionLbl != null) _captionLbl.Text = headline;
            if (_captionSubLbl != null)
            {
                _captionSubLbl.Text = subline;
                _captionSubLbl.Visible = !string.IsNullOrEmpty(subline);
            }
            if (_captionBox != null) _captionBox.Visible = !string.IsNullOrEmpty(headline);
        }

        public void Tick(
            float dt,
            Node rootNode,
            SimulationWorld? world,
            CameraTouchController camera,
            WorldRenderer renderer,
            RtsHud hud,
            RtsAudioEngine audio,
            Action startNewMatch)
        {
            if (!Active || Done) return;

            if (world == null && _time == 0f)
            {
                startNewMatch();
                hud.HideAll();
                camera.InputEnabled = false;
                renderer.IsTitleDiorama = true;
                renderer.ShowAllZones = false;
                return;
            }
            if (world == null) return;

            _time += dt;
            hud.HideAll();
            renderer.IsTitleDiorama = true;
            renderer.ShowAllZones = false;
            camera.InputEnabled = false;
            audio.MusicMuted = true;
            world.SimSpeed = 1.15f;

            var keep = world.GetKeep(FactionId.Player);
            if (keep == null) return;

            // Beat 0: Tier 3 Grand Citadel, Frost & Cannon Watchtowers, Vanguard (0.0s - 14.0s)
            if (_beat < 0)
            {
                _beat = 0; _beatStart = 0f; _beatEnd = 14.0f;
                SetCaption(
                    "THE IRON CROWN SHATTERED — AND THE SKIES TORE OPEN",
                    "For three centuries the Iron Crown bound Valenreach in peace — until the throne fell and a living violet star tore open the sky.");
                world.SetWeather(WeatherKind.Clear, 0f);
                world.Player.KeepTier = 3;
                world.Player.Timber = 2000; world.Player.Ore = 2000;
                world.Map.RevealCircle(keep.Center + new Vec2(350f, -150f), 46f);
                world.Map.FogDirty = true;

                TryPlaceDone(world, BuildingType.Hovel, keep.TileOrigin, -3, 2);
                TryPlaceDone(world, BuildingType.Hovel, keep.TileOrigin, 2, 4);
                TryPlaceDone(world, BuildingType.LumberMill, keep.TileOrigin, -5, -1);
                TryPlaceDone(world, BuildingType.Barracks, keep.TileOrigin, 4, -3);
                TryPlaceDone(world, BuildingType.ArcheryRange, keep.TileOrigin, 4, 1);
                TryPlaceDone(world, BuildingType.ArcaneSanctum, keep.TileOrigin, -4, -2);
                TryPlaceDone(world, BuildingType.Blacksmith, keep.TileOrigin, -3, 0);
                TryPlaceDone(world, BuildingType.AltarOfLords, keep.TileOrigin, 1, -4);
                TryPlaceDone(world, BuildingType.Stables, keep.TileOrigin, -5, 4);
                TryPlaceDone(world, BuildingType.DragonRoost, keep.TileOrigin, 5, -5);
                var frostT = SpawnForced(world, FactionId.Player, BuildingType.Watchtower, new Int2(keep.TileOrigin.X + 6, keep.TileOrigin.Y - 2));
                frostT.TowerMode = TowerUpgradeMode.ArcaneFrost;
                var canT = SpawnForced(world, FactionId.Player, BuildingType.Watchtower, new Int2(keep.TileOrigin.X + 6, keep.TileOrigin.Y + 2));
                canT.TowerMode = TowerUpgradeMode.HeavyCannon;

                for (int i = 0; i < 6; i++)
                {
                    var ut = i < 2 ? UnitType.KnightRider : (i < 4 ? UnitType.Footman : UnitType.Archer);
                    var f = world.SpawnUnit(FactionId.Player, ut, keep.Center + new Vec2(160f + i * 26f, -90f));
                    world.IssueUnitMove(f.Id, keep.Center + new Vec2(360f + i * 18f, -140f));
                }

                _camFrom = new Vector2(keep.Center.X + 36f, keep.Center.Y - 36f);
                _camTo = new Vector2(keep.Center.X + 240f, keep.Center.Y - 110f);
                _zoomFrom = 1.06f; _zoomTo = 1.22f;
            }
            // Beat 1: Tier 3 Apex Overhive, Brood Queen, Hive Leviathan, Bio-Plasma Spore Cannon (14.0s - 26.2s)
            else if (_beat == 0 && _time >= 14.0f)
            {
                _beat = 1; _beatStart = 14.0f; _beatEnd = 26.2f;
                SetCaption(
                    "MEDIEVAL STEEL MEETS THE LIVING XENO HIVE",
                    "Two asymmetric worlds collide: cross-trained medieval knights and spellcasters against the creeping, morphing horrors of the Xeno Hive.");
                _arena = keep.Center + new Vec2(390f, -110f);
                world.Enemy.KeepTier = 3;
                Int2 xTile = world.Map.WorldToTile(_arena + new Vec2(85f, -10f));
                var xHive = SpawnForced(world, FactionId.Enemy, BuildingType.Overhive, xTile);
                SpawnForced(world, FactionId.Enemy, BuildingType.SpawningPool, new Int2(xTile.X - 4, xTile.Y + 1));
                SpawnForced(world, FactionId.Enemy, BuildingType.SporeNest, new Int2(xTile.X - 4, xTile.Y - 2));
                SpawnForced(world, FactionId.Enemy, BuildingType.EvoChamber, new Int2(xTile.X + 4, xTile.Y - 2));
                SpawnForced(world, FactionId.Enemy, BuildingType.BroodPit, new Int2(xTile.X + 2, xTile.Y + 3));
                SpawnForced(world, FactionId.Enemy, BuildingType.AbyssalDen, new Int2(xTile.X + 4, xTile.Y + 1));
                SpawnForced(world, FactionId.Enemy, BuildingType.BioSpire, new Int2(xTile.X + 1, xTile.Y - 3));
                var plasma = SpawnForced(world, FactionId.Enemy, BuildingType.SporeCannon, new Int2(xTile.X - 2, xTile.Y - 3));
                plasma.TowerMode = TowerUpgradeMode.BioPlasma;
                var levi = world.SpawnUnit(FactionId.Enemy, UnitType.HiveLeviathan, xHive.Center + new Vec2(-78f, 44f));
                levi.VeterancyRank = 3; levi.KillCount = 12;
                world.SpawnUnit(FactionId.Enemy, UnitType.VoidStinger, xHive.Center + new Vec2(-114f, 18f));
                world.SpawnUnit(FactionId.Enemy, UnitType.Broodlord, xHive.Center + new Vec2(-22f, -68f));
                var bq = world.SpawnUnit(FactionId.Enemy, UnitType.BroodQueen, xHive.Center + new Vec2(-36f, -16f));
                bq.CastAnimTimer = 0.45f;
                world.SpawnUnit(FactionId.Enemy, UnitType.BileBomber, xHive.Center + new Vec2(-102f, 68f));
                var lurk = world.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, xHive.Center + new Vec2(-128f, 88f));
                world.ToggleBurrow(lurk.Id);
                world.SpawnUnit(FactionId.Enemy, UnitType.Mutalisk, xHive.Center + new Vec2(28f, -28f));
                world.SpawnUnit(FactionId.Enemy, UnitType.Cerebrate, xHive.Center + new Vec2(-48f, -38f));
                world.SpawnUnit(FactionId.Player, UnitType.RoyalGuard, _arena + new Vec2(-106f, 0f));
                world.SpawnUnit(FactionId.Player, UnitType.KnightRider, _arena + new Vec2(-132f, -20f));
                world.SpawnUnit(FactionId.Player, UnitType.PaladinRider, _arena + new Vec2(-148f, 20f));
                world.SpawnUnit(FactionId.Player, UnitType.GryphonRider, _arena + new Vec2(-120f, -58f));
                world.Map.RevealCircle(_arena, 28f); world.Map.FogDirty = true;
                world.SetWeather(WeatherKind.Clear, 0f);
                _camFrom = new Vector2(_arena.X - 24f, _arena.Y + 14f);
                _camTo = new Vector2(_arena.X + 86f, _arena.Y - 10f);
                _zoomFrom = 1.20f; _zoomTo = 1.36f;
            }
            // Beat 2: Trebuchets, Ballistas, Pyromancers, Arbalests & Ironbreakers (26.2s - 36.2s)
            else if (_beat == 1 && _time >= 26.2f)
            {
                _beat = 2; _beatStart = 26.2f; _beatEnd = 36.2f;
                SetCaption(
                    "SIEGE ENGINES, MOUNTED WARBANDS & ARCANE FIRE",
                    "Roll out Trebuchets and Ballistas, muster Officer-led Companies, and turn every ridge into a fortress of arcane fire.");
                _siegeArena = keep.Center + new Vec2(560f, -260f);
                Int2 eOrigin = world.Map.WorldToTile(_siegeArena + new Vec2(120f, -20f));
                var t1 = SpawnForced(world, FactionId.Enemy, BuildingType.Watchtower, eOrigin);
                SpawnForced(world, FactionId.Enemy, BuildingType.Barracks, new Int2(eOrigin.X + 2, eOrigin.Y - 2));
                t1.Hp = 190f;
                var bal1 = world.SpawnUnit(FactionId.Player, UnitType.Ballista, _siegeArena + new Vec2(-136f, -28f));
                var cat1 = world.SpawnUnit(FactionId.Player, UnitType.Catapult, _siegeArena + new Vec2(-124f, 38f));
                world.SpawnUnit(FactionId.Player, UnitType.Berserker, _siegeArena + new Vec2(-42f, 4f));
                world.SpawnUnit(FactionId.Player, UnitType.Crossbowman, _siegeArena + new Vec2(-86f, -44f));
                var pyro = world.SpawnUnit(FactionId.Player, UnitType.Warlock, _siegeArena + new Vec2(-78f, 30f));
                pyro.CastAnimTimer = 0.4f;
                bal1.HoldManualPosition = false; cat1.HoldManualPosition = false;
                bal1.AttackCooldownTimer = 0.05f; cat1.AttackCooldownTimer = 0.30f;
                world.Map.RevealCircle(_siegeArena, 26f); world.Map.FogDirty = true;
                world.SetWeather(WeatherKind.Misty, 0.35f);
                _camFrom = new Vector2(_siegeArena.X - 30f, _siegeArena.Y + 10f);
                _camTo = new Vector2(_siegeArena.X + 92f, _siegeArena.Y - 18f);
                _zoomFrom = 1.28f; _zoomTo = 1.42f;
            }
            // Beat 3: Emberwyrm Dragons & Skyclaw Griffins in Rain (36.2s - 47.8s)
            else if (_beat == 2 && _time >= 36.2f)
            {
                _beat = 3; _beatStart = 36.2f; _beatEnd = 47.8f;
                SetCaption(
                    "RULE THE BURNING SKIES WITH DRAGONS & BROODLORDS",
                    "Unleash fire-breathing Emberwyrm Dragons, Skyclaw Griffins, and venomous Vesperwings across storm-lashed night battlefields.");
                _dragonArena = new Vec2(world.Map.WorldWidth * 0.48f, world.Map.WorldHeight * 0.50f);
                world.Map.RevealCircle(_dragonArena, 30f); world.Map.FogDirty = true;
                var dr1 = world.SpawnUnit(FactionId.Player, UnitType.Dragon, _dragonArena + new Vec2(-180f, 30f));
                var dr2 = world.SpawnUnit(FactionId.Player, UnitType.Dragon, _dragonArena + new Vec2(-150f, -55f));
                var gr1 = world.SpawnUnit(FactionId.Player, UnitType.GryphonRider, _dragonArena + new Vec2(-115f, 8f));
                world.IssueUnitMove(dr1.Id, _dragonArena + new Vec2(12f, 12f));
                world.IssueUnitMove(dr2.Id, _dragonArena + new Vec2(22f, -34f));
                world.IssueUnitMove(gr1.Id, _dragonArena + new Vec2(-4f, -10f));
                for (int i = 0; i < 6; i++)
                    world.SpawnUnit(FactionId.Enemy, i < 3 ? UnitType.Scytheling : UnitType.AcidSpitter, _dragonArena + new Vec2(92f + (i % 3) * 28f, -34f + (i / 3) * 44f));
                world.SetWeather(WeatherKind.Rain, 0.85f);
                _camFrom = new Vector2(_dragonArena.X - 110f, _dragonArena.Y + 8f);
                _camTo = new Vector2(_dragonArena.X + 74f, _dragonArena.Y - 10f);
                _zoomFrom = 1.26f; _zoomTo = 1.40f;
            }
            // Beat 4: Heroes, Relics, Grand Archon & Ultimates vs Dreadlord Kael (47.8s - 60.4s)
            else if (_beat == 3 && _time >= 47.8f)
            {
                _beat = 4; _beatStart = 47.8f; _beatEnd = 60.4f;
                SetCaption(
                    "16-MISSION STORY CAMPAIGN  •  ENDLESS SURVIVAL  •  LAN PVP",
                    "Sixteen voiced campaign missions, endless Survival, Map Editor, Replay Theater, and LAN multiplayer — command the Forsaken Lords!");
                _heroArena = keep.Center + new Vec2(290f, -150f);
                var hWar = world.SpawnUnit(FactionId.Player, UnitType.Templar, _heroArena + new Vec2(-36f, -8f));
                var hArc = world.SpawnUnit(FactionId.Player, UnitType.Spellbow, _heroArena + new Vec2(-92f, 22f));
                world.SpawnUnit(FactionId.Player, UnitType.Champion, _heroArena + new Vec2(-64f, -36f));
                world.SpawnUnit(FactionId.Player, UnitType.Dragon, _heroArena + new Vec2(-18f, -72f));
                world.Player.Ore = 900;
                world.AscendToHero(hWar.Id);
                world.AscendToHero(hArc.Id);
                hWar.HeroLevel = 6; hArc.HeroLevel = 6;
                var kael = world.SpawnUnit(FactionId.Enemy, UnitType.Templar, _heroArena + new Vec2(56f, 0f));
                world.Enemy.Ore = 500;
                world.AscendToHero(kael.Id);
                kael.Name = "Dreadlord Kael"; kael.HeroLevel = 6;
                for (int i = 0; i < 6; i++)
                    world.SpawnUnit(FactionId.Enemy, i < 3 ? UnitType.Footman : UnitType.Archer, _heroArena + new Vec2(82f + (i % 3) * 28f, -36f + (i / 3) * 52f));
                world.SetWeather(WeatherKind.Storm, 1.0f);
                _camFrom = new Vector2(_heroArena.X - 24f, _heroArena.Y - 12f);
                _camTo = new Vector2(_heroArena.X + 26f, _heroArena.Y - 22f);
                _zoomFrom = 1.36f; _zoomTo = 1.48f;
            }
            // Beat 5: Key-Art End Card (60.4s - 66.5s)
            else if (_beat == 4 && _time >= 60.4f)
            {
                _beat = 5; _beatStart = 60.4f; _beatEnd = 66.5f;
                SetCaption("");
                if (_endCard != null) { _endCard.Visible = true; _endCard.Modulate = new Color(1f, 1f, 1f, 0f); }
            }

            if (_beat == 2 && !_triggeredSiegeBoom && _time >= 31.0f)
            {
                _triggeredSiegeBoom = true;
                var eT = world.Buildings.FirstOrDefault(b => b.IsAlive && b.Faction == FactionId.Enemy && b.Type == BuildingType.Watchtower && Vec2.Distance(b.Center, _siegeArena) < 350f);
                if (eT != null)
                {
                    eT.Hp = 20f;
                    world.Events.Add(new SimEvent(SimEventKind.BuildingDestroyed, eT.Center, FactionId.Enemy, (float)eT.Type, "2x2"));
                    camera.AddShake(11f);
                }
            }
            if (_beat == 3 && !_triggeredDragonFire && _time >= 39.2f)
            {
                _triggeredDragonFire = true;
                foreach (var d in world.Units.Where(u => u.IsAlive && u.Faction == FactionId.Player && (u.Type == UnitType.Dragon || u.Type == UnitType.GryphonRider)))
                {
                    d.ManualMoveTarget = null;
                    d.AttackCooldownTimer = 0f;
                }
            }
            if (_beat == 4 && !_triggeredUlt && _time >= 50.8f)
            {
                _triggeredUlt = true;
                foreach (var h in world.GetActiveHeroes(FactionId.Player))
                {
                    if (h.HeroLevel >= 6) world.CastHeroUltimate(h.Id);
                    else world.CastHeroSkill(h.Id);
                }
                camera.AddShake(9f);
            }

            float frac = Math.Clamp((_time - _beatStart) / Math.Max(0.1f, _beatEnd - _beatStart), 0f, 1f);
            float ease = frac * frac * (3f - 2f * frac);
            camera.FocusWorldPosition(_camFrom.Lerp(_camTo, ease));
            float z = _zoomFrom + (_zoomTo - _zoomFrom) * ease;
            camera.Zoom = new Vector2(z, z);

            if (_fadeRect != null)
            {
                float a = 0f;
                if (_time < 0.45f) a = 1f - _time / 0.45f;
                else if (_beat < 5 && frac < 0.04f) a = (1f - frac / 0.04f) * 0.60f;
                else if (_beat < 5 && frac > 0.96f) a = ((frac - 0.96f) / 0.04f) * 0.60f;
                _fadeRect.Color = new Color(0.02f, 0.025f, 0.04f, Math.Clamp(a, 0f, 1f));
            }
            if (_beat == 5 && _endCard != null)
            {
                float ecA = Math.Clamp((_time - 60.4f) / 0.85f, 0f, 1f);
                _endCard.Modulate = new Color(1f, 1f, 1f, ecA);
            }

            if (_time >= 66.5f)
            {
                Done = true;
                GD.Print("[TrailerDirector] Trailer sequence complete (66.5s). Exiting cleanly.");
                rootNode.GetTree().Quit(0);
            }
        }

        private static void TryPlaceDone(SimulationWorld world, BuildingType bt, Int2 origin, int dx, int dy)
        {
            for (int r = 0; r <= 6; r++)
                for (int ox = -r; ox <= r; ox++)
                    for (int oy = -r; oy <= r; oy++)
                    {
                        int tx = origin.X + dx + ox, ty = origin.Y + dy + oy;
                        if (world.Map.CanPlaceBuilding(bt, tx, ty))
                        { world.SpawnBuilding(FactionId.Player, bt, new Int2(tx, ty), true); return; }
                    }
        }

        private static BuildingEntity SpawnForced(SimulationWorld world, FactionId faction, BuildingType bt, Int2 origin)
        {
            int tx = Math.Clamp(origin.X, 4, world.Map.Width - 6);
            int ty = Math.Clamp(origin.Y, 4, world.Map.Height - 6);
            return world.SpawnBuilding(faction, bt, new Int2(tx, ty), true);
        }
#endif
    }
}
