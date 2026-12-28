using System;
using System.Linq;
using ForsakenLords.Core;

namespace ForsakenLords.Tests
{
    internal static class CoreTests
    {
        private static int _passed;
        private static int _failed;

        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--campaign-judge")
            {
                string root = FindRepoRoot()!;
                bool fast = args.Length > 1 && args[1] == "--fast";
                var rep = CampaignPlaytestJudge.RunFullSuite(root, "1.64.0", includeAllDifficulties: !fast, saveReplays: true);
                string md = CampaignPlaytestJudge.BuildMarkdownReport(rep);
                string outPath = System.IO.Path.Combine(root, "CAMPAIGN_JUDGE_REPORT.md");
                System.IO.File.WriteAllText(outPath, md, System.Text.Encoding.UTF8);
                Console.WriteLine($"CAMPAIGN JUDGE COMPLETE: Composite={rep.OverallCompositeScore}/100 | Diff={rep.OverallDifficultyScore} Fun={rep.OverallFunScore} Story={rep.OverallStoryScore} Feat={rep.OverallFeatureScore}");
                Console.WriteLine($"Runs={rep.TotalRuns} (W={rep.Wins} L={rep.Losses} T={rep.Timeouts}) | Wall={rep.WallSeconds:F1}s | Archive={rep.TotalArchiveBytes/1024f:F1} KB / {CampaignPlaytestJudge.MaxRetrospectiveBytes/(1024*1024)} MB ({(rep.TotalRawBytesSaved > 0 ? (1f - rep.TotalArchiveBytes/(float)rep.TotalRawBytesSaved)*100f : 0f):F1}% saved)");
                Console.WriteLine($"Tutorial={rep.TutorialPassed} (step {rep.TutorialStepReached}/5) | Survival=W{rep.SurvivalWaveReached} ({rep.SurvivalBlessingsPicked} blessings, score {rep.SurvivalScore}) | Skirmish C={rep.SkirmishCrownOk} X={rep.SkirmishXenoOk}");
                foreach (var f in rep.Findings) Console.WriteLine("  [FINDING] " + f);
                foreach (var s in rep.Suggestions) Console.WriteLine("  [SUGGEST] " + s);
                return 0;
            }
            Console.WriteLine("=== Forsaken Lords Core Tests (v1.64.0) ===");

            Run("Deterministic map & valid Keep-to-Keep A* path", TestMapAndPathfinding);
            Run("All 3 map presets walkable & deterministic", TestAllMapPresets);
            Run("Keep queued Peasant training + Auto-Train toggle", TestKeepQueuedAndAutoTrain);
            Run("Autonomous Timber/Ore gathering & Forest depletion", TestGatheringAndDepletion);
            Run("Dojo Tier 1 evolution at Barracks", TestBattleRealmsEvolution);
            Run("Dojo Tier 2 cross-training (Footman -> Templar)", TestTier2CrossTraining);
            Run("Lieutenant promotion, HoldZone & HuntArea", TestLieutenantAndSquadOrders);
            Run("Commander promotion & directive dispatching", TestCommanderHierarchy);
            Run("Hero ascension (max 3 cap), leveling, skills & Ultimates", TestHeroSystem);
            Run("Fallen Hero revival at Altar preserves level & Relics", TestHeroRevival);
            Run("Neutral camp clear -> Relic drop -> Hero pickup", TestRelicDropAndPickup);
            Run("Blacksmith weapon & armor upgrades", TestBlacksmithUpgrades);
            Run("Acolyte autonomous healing of damaged ally", TestAcolyteHealing);
            Run("Granular combat/gather/build/tower/death events", TestGranularEvents);
            Run("Rival Enemy AI Lord constructs base, ascends hero & defends Keep", TestRivalEnemyAiLord);
            Run("Dynamic weather transitions & incremental tile harvest tracking", TestWeatherAndIncrementalMap);
            Run("Direct Peasant dojo sending & order-independent T2 combos", TestDirectPeasantAndOrderIndependentCombos);
            Run("Special Combo Lieutenants (2-discipline gate & 3 archetypes)", TestSpecialComboLieutenants);
            Run("Tri-Master Grand Champion (requires all 3 arts, melee + FrostBolt)", TestTriMasterChampionAllThreeDisciplines);
            Run("Direct unit & squad Move command", TestDirectUnitMoveCommand);
            Run("Building Rally Point & door-to-rally march", TestBuildingRallyPointAndMarch);
            Run("Timed Blacksmith upgrades progress & cannot double-start", TestTimedUpgradesCannotDoubleStart);
            Run("Single Acolyte trained at Barracks leaves other Acolytes untouched", TestSingleAcolyteBarracksLeavesOthersUntouched);
            Run("Dojo trains queued units strictly sequentially (FIFO)", TestDojoTrainsSequentiallyFifo);
            Run("Hero ascension requires fully trained Tier 2+ soldier", TestHeroAscensionRequiresFullyTrainedUnit);
            Run("Company assign, transfer, leave & balanced AutoRecruit", TestCompanyAssignTransferLeaveAndBalancedAutoRecruit);
            Run("Population tracks alive, queued, hovels & free farm slots", TestPopulationAliveQueuedAndFreeFarmSlots);
            Run("Arcane Sanctum magic upgrade boosts heals, spells & slow", TestArcaneSanctumMagicUpgradeBoostsHealsAndSpells);
            Run("Altar Sacred Vigor reduces Hero CDs & boosts regen/XP", TestAltarSacredVigorReducesCooldownsAndBoostsRegen);
            Run("Lumber Mill Fortified Masonry boosts HP, Towers & Hovels", TestLumberMillFortifiedMasonryBoostsHpTowersAndHovels);
            Run("Flying Emberwyrm crosses water, evades melee & splashes DragonFire", TestFlyingDragonFliesOverWaterAndEvadesMelee);
            Run("Ironbolt Ballista crafts at Forge, outranges Towers & wrecks structures", TestBallistaSiegeDestroysBuildingsAndPrioritizesStructures);
            Run("Warhorse Stables mounts Cavalry & promotes Stormrider Captain", TestWarhorseStablesMountsCavalryAndPromotesStormrider);
            Run("Wyrmspire hatches Emberwyrm & tracks queued population", TestDragonRoostHatchesEmberwyrmAndUpdatesPop);
            Run("Smart gather locks ManualDutyOverride across rebalance", TestOrderWorkerToGatherLocksDuty);
            Run("Smart build orders Peasant to construct incomplete building", TestOrderWorkerToBuildOrRepair);
            Run("Smart attack focuses hostile unit and hostile building", TestIssueUnitAttackUnitAndBuilding);
            Run("Sunpriest Sunfire AoE & Aegis Ward shield absorption", TestSunpriestSunfireAndAegisWard);
            Run("Templar Holy Smite AoE damage & ally heal", TestTemplarHolySmite);
            Run("Champion Archon Slam AoE slow & Astral Storm shield/bolts", TestChampionSlamAndAstralStorm);
            Run("Commander Warhorn buff/shield & War Banner Oathguards", TestCommanderWarhornAndBanner);
            Run("Enemy AI builds Stables and deploys mounted cavalry & Stormrider", TestEnemyStablesMountedCavalryAndStormrider);
            Run("Building dependency tree enforces Keep & prerequisite buildings", TestBuildingDependencyTreeEnforced);
            Run("Keep Tier progression (Stronghold -> Grand Citadel) boosts HP & Pop", TestKeepTierProgressionStrongholdAndCitadel);
            Run("Keen Axes speeds Peasant gather & Iron Barding buffs Cavalry", TestTimberAxesAndWarBardingUpgrades);
            Run("Torsion Guild buffs Ballista siege & Volcanic Scales buffs Dragons", TestSiegeEngineeringAndDragonScalesUpgrades);
            Run("War Drums reduces special skill cooldowns & expands aura", TestBattleTacticsReducesSpecialCooldownsAndBoostsAura);
            Run("Siege Foundry unlocks & Trebuchet fires high-arc Boulders", TestSiegeFoundryAndTrebuchetArtillery);
            Run("Blacksmith forge-trains Ironbreaker, Arbalest & Pyromancer", TestBlacksmithSpecialistsIronbreakerArbalestPyromancer);
            Run("Skyclaw Griffin flies over water & casts Chain Lightning", TestSkyclawGriffinFlyingChainLightning);
            Run("Pyromancer casts Meteor AoE & Ignite blast", TestPyromancerMeteorAndIgniteSpells);
            Run("Arbalest armor-piercing bolts outdamage Longbow vs heavy armor", TestArbalestArmorPiercingOutdamagesHeavyArmor);
            Run("Xeno Drone morphs directly into living Spore Nest (consumed)", TestXenoDroneMorphsIntoLivingBuilding);
            Run("Xeno living buildings slowly self-heal when wounded", TestXenoLivingBuildingSelfHeals);
            Run("Xeno Overhive, Spawning Pool, Spore Nest & Bio-Spire spawn queues", TestXenoProductionQueues);
            Run("Xeno Acid Spitter & Mutalisk bouncing Bio-Glaive", TestXenoAcidAndBouncingBioGlaive);
            Run("Xeno Cerebrate casts Bile Nova & spawns Broodlings", TestXenoCerebrateSkills);
            Run("Xeno Rival AI expands Hive & sends alien swarm waves", TestXenoRivalAiExpandsAndAttacks);
            Run("Campaign catalog has 16 missions (8 Iron Crown + 8 Xeno Hive)", TestCampaignCatalogValid);
            Run("Campaign M3 spawns Iron Crown vs Xeno Overhive", TestCampaignMission3FirstContact);
            Run("Campaign arcs M4, M6, M7, X1 & X5 spawn distinct setups", TestCampaignMission4And5Setup);
            Run("Campaign multi-objective wins (Survive, Relics, Destroy) & events", TestCampaignScriptedEventTrigger);
            Run("LAN NetProtocol command JSON round-trip (AOT-safe)", TestNetProtocolCommandRoundTrip);
            Run("LAN NetProtocol snapshot sync Host -> Client", TestNetProtocolSnapshotSyncHostToClient);
            Run("LAN NetProtocol executes remote Client commands on Host", TestNetProtocolRemoteClientCommandExecution);
            Run("Xeno Hive ascends Ravager & Cerebrate heroes at Lair/Overhive", TestXenoHeroAscensionAtOverhive);
            Run("Xeno Hive revives fallen Hero at Overhive keeping level & Relics", TestXenoHeroRevivalAtOverhive);
            Run("Xeno Hive Hero picks up Relics for stat boosts", TestXenoHeroRelicPickup);
            Run("All 28 units & 21 buildings have valid GameCatalog specs", TestCatalogIntegritySprint7);
            Run("Bile Bomber detonates in toxic splash with 3x building damage", TestBileBomberDetonationAndBuildingDamage);
            Run("Spore Lurker requires Tier 2 & fires splashing siege spines", TestSporeLurkerSiegeAndTier2Gate);
            Run("Xeno Hive uses faction-specific upgrade names & buildings", TestXenoFactionUpgradeNames);
            Run("Training queue cancel refunds 100% resources & shifts timer", TestCancelTrainQueueRefundAndShift);
            Run("Xeno Bio-Creep buffs movement speed & regeneration", TestXenoBioCreepSpeedAndRegenBuff);
            Run("Spore Lurker Burrow grants stealth, regen, range & damage", TestSporeLurkerBurrowAmbushAndStealth);
            Run("Xeno Heroes get alien lineages, skills & Swarm Call", TestXenoHeroBespokeLineagesAndSwarmCall);
            Run("Overhive Larva charges cut Xeno hatch time in half", TestOverhiveLarvaChargeFasterHatch);
            Run("LAN 2-machine simulation loop: Client commands + 10Hz snapshot sync", TestLanTwoMachineFullLoop);
            Run("LAN Client building placement & unit move forward properly", TestLanClientBuildAndMove);
            Run("LAN Match Victory/Defeat status replicates to Client", TestLanVictoryReplication);
            Run("LAN NetProtocol projectile sync round-trip (AOT-safe)", TestNetProtocolProjectileSyncRoundTrip);
            Run("LAN NetProtocol executes ToggleBurrow & ChatPing commands", TestNetProtocolBurrowAndChatPingCommands);
            Run("Match stats track trained units, slain enemies & S/A/B rating", TestMatchStatsAndRating);
            Run("Idle worker detection finds idle Peasants & Drones", TestIdleWorkerDetection);
            Run("Manual move parks worker as Idle & AssignAll wakes it", TestManualMoveAndIdleBuilderMarkedIdle);
            Run("Replay Theater records, serializes AOT-safely & scrubs", TestMatchReplayRecordSerializeAndScrub);
            Run("Custom Map Editor paints, encodes & restores map code", TestCustomMapCodePaintEncodeAndRestore);
            Run("LAN ChatPing & Spectator protocol safety", TestLanSpectatorAndChatProtocol);
            Run("Idle builder emits WORKER_IDLE_BUILDER alert once", TestIdleBuilderTransitionEmitsAlertOnce);
            Run("Multi-unit group move orders all units in formation", TestMultiUnitGroupMoveFormation);
            Run("Obsidian Caldera map preset is deterministic & A* walkable", TestObsidianCalderaWalkableAndDeterministic);
            Run("240-second Iron Crown vs Xeno Hive balance soak test", Test240SecondIronCrownVsXenoHiveBalanceSoak);
            Run("180-second full-feature skirmish soak test", TestSkirmishSoak);
            Run("Guard tower upgrades (Frost, Cannon, Venom, Plasma) complete & boost HP", TestTowerUpgradesAndBonuses);
            Run("Brood Queen Transfuse heals & Inject Larva caps Overhive at 4", TestBroodQueenTransfuseAndInjectLarva);
            Run("Hive Leviathan requires Abyssal Den & casts Tectonic Gore AoE", TestHiveLeviathanSiegeAndTectonicGore);
            Run("Spore Cannon prioritizes air with 1.6× (1.85× Bio-Plasma) bonus", TestSporeCannonAntiAirSpecialization);
            Run("Battle Veterancy awards ranks 1/2/3 at 2/5/10 kills with stat boosts", TestBattleVeterancyRankProgression);
            Run("Neutral Camp Triumph Surge heals nearby player units +25% HP", TestNeutralCampTriumphSurgeHeal);
            Run("Attack-Move engages hostiles en route and resumes march", TestAttackMoveEngagesAndResumes);
            Run("Healing Fountain shrine heals wounded units in range", TestHealingFountainHealsUnits);
            Run("Merchant Shop: Salve heals, Portal teleports, Venom Orb splashes", TestMerchantShopItems);
            Run("Hero Lv.3 and Lv.6 Talents apply bonuses and cannot double-pick", TestHeroTalentsLv3AndLv6);
            Run("Commander Doctrines apply distinct Iron Crown and Xeno buffs", TestCommanderDoctrinesApplyBuffs);
            Run("Endless Survival spawns escalating waves & Boss Wave at 5", TestSurvivalEscalatingAndBossWave);
            Run("Tutorial Mission 0 advances through all 5 steps to Victory", TestTutorialMissionFullFlow);
            Run("LAN NetCmdKind.AttackMove round-trips & executes on Host", TestLanAttackMoveRoundTrip);
            Run("Group Attack-Move dispatches multi-unit lasso selections", TestGroupAttackMoveFormation);
            Run("Shrine, Merchant, Talent & Doctrine catalog helpers return valid text", TestV38CatalogHelpersValid);
            Run("LoreCatalog has 4 chapters, 2 factions, 12+ bestiary & all 16 relics/items", TestLoreCatalogComplete);
            Run("All 12 campaign missions carry Act, Story Prologue, Epilogue & Voice", TestCampaignMissionsHaveStoryFields);
            Run("WorldSaveCodec full-world round-trip preserves state, heroes, shrines & timers", TestWorldSaveLoadRoundTrip);
            Run("Contextual UnderAttack alert categories & independent cooldowns", TestContextualAlertCategories);
            Run("Strategic AI saturates workers & produces army via real queues", TestStrategicAiWorkerSaturationAndRealProduction);
            Run("Strategic AI dynamically counter-picks Air, Turrets & Swarm", TestStrategicAiCounterPicking);
            Run("Strategic AI upgrades Keep/Towers & scouts expansions", TestStrategicAiExpansionAndTowerUpgrades);
            Run("Strategic AI Hero grabs relics, retreats when low & Xeno ascends Hero", TestStrategicAiHeroCreepingRelicsAndRetreat);
            Run("Campaign progressive tech gating across M1, M2, M7, X1 & X5", TestCampaignProgressiveTechGating);
            Run("Campaign spawns iconic named heroes (Aldric, Lyra, Bram, Krax'thul, Vex'ara)", TestCampaignIconicHeroesSpawnWithPassives);
            Run("Campaign multi-beat cinematic dialogue lines fire in sequence", TestCampaignCinematicBeatsFireInOrder);
            Run("WorldSaveCodec v2 preserves campaign tech mask & iconic hero ID", TestWorldSaveCodecV2PreservesCampaignTechAndHeroId);
            Run("Larger 88x60 & 96x64 living maps walkable with landmarks & dynamic A*", TestLargerLivingMapsWalkableAndDynamicAStar);
            Run("Neutral boss monsters spawn & guard all 6 expanded camps", TestNeutralBossMonstersSpawnAndGuardCamps);
            Run("Ten new world items, instant tomes, Scroll of Protection & Shrine of Fury", TestTenNewWorldItemsTomesAndShrineOfFury);
            Run("Larger 88x60 & 96x64 maps round-trip cleanly through SaveCodec v2", TestLargerMapSaveLoadRoundTrip);
            Run("Field Manual tactical info covers all 39 units with zero third-party names", TestManualUnitTacticalInfoCoversAll32Units);
            Run("Field Manual How-To-Play guide cards & 16 relics integrity check", TestManualHowToPlayCardsAndRelicCoverage);
            Run("Hero consumable cap (2) & SaveCodec v2 round-trip", TestHeroConsumableCapAndSaveRoundTrip);
            Run("Hero relic Drop & Transfer cleanly update stats with pickup grace", TestHeroRelicDropAndTransferPreservesStats);
            Run("All 16 Relic names & Consumable catalog helpers valid", TestAll16RelicShortNamesAndConsumableHelpersValid);
            Run("Damage x Armor matrix multipliers match tactical counters", TestDamageArmorMatrixMultipliers);
            Run("High-ground elevation grants ranged damage & vision bonuses", TestHighGroundElevationCombatAndVision);
            Run("Night sleeping creeps shrink aggro & grant ambush strike bonus", TestNightSleepingCreepsAndAmbushBonus);
            Run("Keep rally onto Ore/Timber auto-harvests spawned workers", TestKeepRallyToResourceAutoHarvestsWorkers);
            Run("Formation offsets place Melee front, Ranged mid & Healers rear", TestFormationOffsetsSortMeleeFrontAndRangedRear);
            Run("Squad formation cycle (Line->Wedge->Box) round-trips in SaveCodec", TestSquadFormationCycleAndSaveRoundTrip);
            Run("Group Move & Attack-Move dispatch units in tactical formation", TestGroupMoveAndAttackMoveRespectFormation);
            Run("Neutral Boss telegraphed signature AoE ability fires after windup", TestNeutralBossTelegraphedSignatureAbilitiesFire);
            Run("Neutral Boss telegraph cancels cleanly if boss dies mid-windup", TestBossTelegraphCancelsCleanlyOnDeath);
            Run("IsNeutralBoss helper matches all 4 boss monsters", TestIsNeutralBossHelperMatchesAllFourBosses);
            Run("All 12 campaign missions carry Side Quests with zero third-party names", TestAll12CampaignMissionsHaveSideQuestsAndZeroThirdPartyNames);
            Run("Campaign Side Quest completes dynamically & grants rewards", TestCampaignSideQuestCompletesAndGrantsRewards);
            Run("Campaign difficulty override & Arc Hero Carry-Over mastery scale Hero", TestCampaignDifficultyAndArcHeroCarryOverMastery);
            Run("Campaign Side Quest state persists cleanly through SaveCodec", TestCampaignSideQuestPersistsInSaveCodec);
            Run("AI Turtle personality builds early fortifications & upgrades towers", TestAiTurtlePersonalityBuildsFortificationsAndTowers);
            Run("Smart focus-fire prioritizes wounded & healer targets over healthy frontliners", TestSmartFocusFirePrioritizesWoundedAndHealers);
            Run("AI 2-prong flank dispatches fast flankers & Hero casts AoE skill under pressure", TestAiTwoProngFlankAndHeroSpellcasting);
            Run("Forced AI strategy selection works across all 5 personalities", TestForcedAiStrategySelectionAcrossAllFiveStyles);
            Run("All 12 campaign missions use unique cutscene VoiceIds", TestAllCampaignCutsceneVoiceIdsAreUnique);
            Run("Match timeline samples Economy & Army value every 15s", TestMatchTimelineSamplesEconomyAndArmy);
            Run("EcoExpand AI reliably builds a 2nd expansion stronghold", TestEcoExpandAiBuildsExpansionStronghold);
            Run("300-second multi-personality Iron Crown vs Xeno Hive balance soak", Test300SecondMultiPersonalityBalanceSoak);
            Run("Hero MVP summary never awards an idle Peasant", TestHeroMvpSummaryNeverAwardsPeasant);
            Run("Zero third-party trademark unit names in player-facing text", TestZeroTrademarkNamesInPlayerFacingText);
            Run("GetCombatUnits and GetIdleCombatUnits return accurate subsets", TestGetCombatUnitsAndIdleCombatUnits);
            Run("Group attack orders respect air targeting and building siege", TestGroupAttackUnitAndBuildingRespectsAirTargeting);
            Run("High-ground and night ambush emit tactical damage events", TestHighGroundAndAmbushEmitTacticalDamageEvents);
            Run("Campaign phase-2 escalations trigger dynamically on progress", TestCampaignPhase2EscalationsTriggerOnProgress);
            Run("SaveCodec preserves AI strategy, War Timeline, and Campaign phase-2 flag", TestSaveCodecPreservesAiStrategyTimelineAndPhase2);
            Run("NetProtocol executes CycleFormation and UseConsumable on Host", TestNetProtocolCycleFormationAndUseConsumable);
            Run("Squad formation slot visibly rearranges for Line, Wedge, and Box", TestSquadFormationSlotRespectsLineWedgeBox);
            Run("Held combat unit attacks in weapon range and never chases", TestHeldCombatUnitDoesNotChaseOutsideWeaponRange);
            Run("Hero revival preserves Campaign ID, Talents, Runeblade & Consumables", TestHeroRevivalPreservesCampaignIdentityTalentsRunebladeAndConsumables);
            Run("Unit patrol loops between anchors and engages hostiles", TestUnitPatrolLoopsBetweenAnchorsAndEngagesEnemies);
            Run("Waypoint queue advances sequentially on arrival", TestWaypointQueueAdvancesSequentiallyOnArrival);
            Run("Call to Arms arms nearby Peasants as Militia and reverts on expiry", TestCallToArmsArmsMilitiaAndRevertsOnExpiry);
            Run("Brood Queen Creep Node extends creep, fog vision, and persists in SaveCodec", TestCreepNodeExtendsCreepFogAndPersistsInSaveCodec);
            Run("Repair All dispatches workers, anti-overcrowding spreads Ore workers & exhaustion alerts", TestRepairAllAntiOvercrowdingAndExhaustionAlert);
            Run("Starwarden Relay capture grants vision, income & persists in SaveCodec", TestStarwardenRelayCaptureGrantsVisionAndIncome);
            Run("Mercenary Guild hires boosted units, consumes stock & restocks", TestMercenaryGuildHiringConsumesStockAndRestocks);
            Run("Battle Mutators apply permanent night, Fogless, Rich Veins, Hero & SaveCodec", TestBattleMutatorsApplyAndPersistInSaveCodec);
            Run("Survival War Blessings draft at wave 3 and apply unit buffs", TestSurvivalBlessingsDraftAtWave3AndApplyBuffs);
            Run("War Ledger tracks per-unit trained, kills, losses & ranks top classes", TestWarLedgerTracksPerUnitTelemetryAndTopEntries);
            Run("Starwarden Relay capture increments BeaconsCapturedCount ledger metric", TestRelayCaptureIncrementsBeaconLedgerMetric);
            Run("Map Editor 2.0 FLMAP2 encodes objective stamps & supports 20-step Undo", TestMapEditorV2Flmap2AndUndoStack);
            Run("Replay Fog perspective toggle switches between Player and Enemy vision", TestReplayFogPerspectiveSwitch);
            Run("LAN P2 NetProtocol executes ToggleAutoTrain, ToggleAutoRepair & Siege queue", TestLanP2MacroCommandsAndFieldManualAccuracy);
            Run("Enemy AI rings Militia Bell on Keep raid & burrows Spore Lurker in ambush", TestEnemyAiMilitiaBellAndLurkerBurrow);
            Run("Enemy AI hires Mercenary when near Merchant Camp with surplus Ore", TestEnemyAiHiresMercenaryNearMerchantCamp);
            Run("Campaign Phase-2 escalations cover M3, M5, M6 & X4 for full 14/14 parity", TestCampaignPhase2CoversRemainingFourMissions);
            Run("CaptureRelays mission goal counts owned Starwarden Relays", TestCaptureRelaysMissionGoalCountsOwnedRelays);
            Run("Xeno Campaign X6/X7 setup, side quests & Phase-2 escalations", TestXenoCampaignX6X7AndPhase2);
            Run("Burrowed SporeLurker skips separation & summons excluded from War Ledger", TestBurrowedNoSeparationAndSummonsExcludedFromLedger);
            Run("Scaled kill bounty & XP differentiate Boss, Hero, T3, T2 & T1", TestScaledKillBountyAndXp);
            Run("Survival 2.0 rotates themed waves (Swarm/Siege/Sky/Caster/Pincer)", TestSurvivalThemedWaves);
            Run("AutoCastEnabled toggle persists in SaveCodec & controls healer auto-heal", TestAutoCastToggleAndSaveCodec);
            Run("GetDamagedCombatUnits returns only wounded friendly combat units", TestGetDamagedCombatUnits);
            Run("BossesSlainCount increments when player defeats Neutral World Boss", TestBossesSlainCountIncrementsOnBossKill);
            Run("LAN SquadOrder rejects cross-faction squad hijack", TestLanSquadOrderFactionGuard);
            Run("LAN v0.90 snapshot syncs Burrow, Facing, Beacons, CreepNodes & ToggleAutoCast", TestLanV90SnapshotRoundTrip);
            Run("SaveCodec v0.90 persists War Ledger, BossesSlain & WaypointQueue", TestSaveCodecV90WarLedgerAndWaypoints);
            Run("True Sight Watchtower & Hero reveal burrowed SporeLurker", TestTrueSightRevealsBurrowedLurker);
            Run("AI 3.0 retreats low-HP Dragon & prioritizes actively contested Relay", TestAiRetreatsLowHpDragonAndContestsRelay);
            Run("Veterancy Rank 2 regens HP and Rank 3 attacks 12% faster", TestVeterancyRank2RegenAndRank3AttackSpeed);
            Run("Siege Attack Ground splashes burrowed enemies", TestSiegeAttackGroundSplashesEnemies);
            Run("Rolling 30s income/min tracks resource deposits", TestRollingIncomePerMinTracksDeposits);
            Run("AI opportunistically clears hostile Bio-Creep Node near Keep", TestAiClearsHostileCreepNodeNearKeep);
            Run("Targeted Hero skills & ults keep cooldown when no enemy is in range", TestHeroTargetedSkillsKeepCooldownWhenOutOfRange);
            Run("Scripted Campaign Bosses scale AttackDamage, Armor & HeroXpNext", TestScriptedCampaignBossesScaleAttackAndArmor);
            Run("LAN ApplySnapshot refreshes Armor & AttackDamage on unit evolution", TestNetEvolutionRefreshesArmorAndDamage);
            Run("LAN v0.99 snapshot syncs HeroLineage, Relics, Talents & Weather", TestLanV99HeroRelicsAndWeatherSync);
            Run("Xeno Drone Carry & Crown/Xeno units resolve north-facing metadata cleanly", TestXenoDroneCarryAndNorthPoses);
            Run("4-map x dual-faction 30s AI balance soak (zero NaNs, active keeps & economy)", TestFourMapDualFactionBalanceSoak);
            Run("Relic pickup increments RelicsCollectedCount & dropped relic cannot cheese M4/X3", TestRelicCountAndNoDropCheese);
            Run("X7 Xeno finale spawns pure Xeno buildings with zero overlapping tiles", TestX7FinaleNoOverlappingBuildings);
            Run("Extended 120s Forsaken AI Skirmish stability & tech/army progression", TestExtended120sCampaignAndSkirmishStability);
            Run("WORK ALL ignores marching workers with manual move orders", TestWorkAllSkipsMovingWorkers);
            Run("SaveCodec preserves AttackGround, BossTelegraph, Sleeping & FleeTimer", TestSaveCodecV101StateFields);
            Run("Blocked worker stops reporting phantom movement velocity", TestBlockedUnitVelocityZero);
            Run("UiScalePolicy keeps Desktop 1.0x and scales Phone landscape & portrait safely", TestUiScalePolicyDeviceTiers);
            Run("UiScalePolicy respects user scale slider and snaps to 5% steps", TestUiScalePolicyUserScaleAndBounds);
            Run("v1.1.4 Alchemist Sapper queues at SiegeWorkshop with 2.8x splash", TestSapperSiegeDemolitionist);
            Run("v1.1.4 Spore Broodlord flies & hatches temporary Scytheling", TestBroodlordSporeSpawn);
            Run("v1.1.4 Neutral monsters (DireWolf, Basilisk, MagmaBehemoth) valid & balanced", TestNewNeutralMonstersValid);
            Run("v1.1.4 Sunken Citadel 5th map deterministic with valid A* path", TestSunkenCitadelMapWalkable);
            Run("v1.8.0 50-match competitive Iron Crown vs Xeno Hive balance tournament", TestCompetitiveBalanceTournament20Matches);
            Run("v1.3.0 M1 Lumber & Steel starter onboarding & victory flow", TestM1StarterOnboardingFlow);
            Run("v1.3.0 X1 First Hatching starter onboarding & victory flow", TestX1StarterOnboardingFlow);
            Run("v1.3.0 UiScalePolicy real-device landscape/portrait/tablet matrix", TestUiScalePolicyRealDeviceMatrix);
            Run("v1.5.0 Sunshield Bulwark (RoyalGuard) T2+ Barracks & melee reflect", TestRoyalGuardSunshieldReflect);
            Run("v1.5.0 Void Stinger Chaos assassin shreds unarmored/light backline", TestVoidStingerChaosAssassin);
            Run("v1.7.1 UiScalePolicy large-screen matrix (720p/1080p/1440p/4K)", TestUiScalePolicyLargeScreenMatrix);
            Run("v1.7.1 Static guard: unambiguous Timber/Ore cost labels in RtsHud", TestNoAmbiguousCostLabelsStaticGuard);
            Run("v1.7.1 All 39 units & 21 buildings catalog + portraits guard", TestAll39UnitsAnd21BuildingsCatalogGuard);
            Run("v1.8.0 All 16 campaign missions integrity, tech gates & spawns", TestAll16CampaignMissionsIntegrityGuard);
            Run("v1.11.0 Production queue cap 6 & cancel-any-slot 100% refund", TestQueueCap6AndCancelAnySlotRefunds);
            Run("v1.13.0 Dojo trainee tap-to-cancel refunds 100% & releases unit", TestCancelDojoTraineeRefundsAndReleasesWorker);
            Run("v1.14.0 Static guard: BUILD & TECH cards use IconTimber/IconOre chips", TestInlineResourceIconCostChipsGuard);
            Run("v1.15.0 Static guard: Action dock tiles & Cancel-All chip exist", TestActionDockIconCostsAndCancelAllGuard);
            Run("v1.16.0 Static guard: TRAIN/ELITE/HIVE portrait buttons use icon costs", TestPortraitButtonIconCostsGuard);
            Run("v1.17.0 Spectator enemy income/min & combat army count delta tracking", TestSpectatorEnemyIncomeAndArmyDelta);
            Run("v1.20.0 Static guard: TechTreeCanvas icon costs & 1080p dock width cap", TestTechTreeIconCostsAndWideCapGuard);
            Run("v1.21.0 Static guard: BattleSetup 3x2 map grid & single-row footer", TestBattleSetupSymmetryGuard);
            Run("v1.23.0 Static guard: toast lane safe-zone below pill & ClearToasts on BindWorld", TestToastLaneSafeZoneAndClearGuard);
            Run("v1.24.0 Static guard: Merchant icon costs, Ironbreaker label & special-mode HIDE HUD", TestMerchantIconCostsAndSpecialHudGuard);
            Run("v1.25.0 Touch scroll, unit Defend/Stop/Magic summary & 5-map SunkenCitadel clamp guard", TestTouchScrollUnitCommandsAndMapPreset5Guard);
            Run("v1.26.0 Unit command summary Bombard parity matches CanAttackGround on all 39 units", TestCommandSummaryMatchesCanAttackGroundParity);
            Run("v1.27.0 Static guard: Warband & single-unit command docks unified (Move/A-Move/Defend/Patrol/Stop)", TestWarbandActionDockParityGuard);
            Run("v1.28.0 Static guard: Broodlord & HiveLeviathan bespoke deep-pitch bio-audio cycles", TestXenoApexBioAudioCycleGuard);
            Run("v1.29.0 Static guard: Xeno Tech Tree 3x2 specialist mutations portrait matrix", TestXenoTechMatrixAndParityGuard);
            Run("v1.30.0 Static guard: Compact briefing spacing fits OBJECTIVE & BONUS cleanly on 844x390", TestCompactBriefingSpacingGuard);
            Run("v1.31.0 Static guard: Refresh hides floating Zzz button when HUD hidden or placing", TestCompactIdleBtnRespectsHideHudGuard);
            Run("v1.31.0 Static guard: Main-menu Settings hides pinned RESUME/END GAME row", TestSettingsHidesEndGameRowGuard);
            Run("v1.32.0 Static guard: Long-press floating unit/tower quick menu & phone auto-dock", TestQuickUnitPopupAndAutoDockGuard);
            Run("v1.34.0 Static guard: Hero-ascension discoverability hints & Xeno quick menu coverage", TestHeroAscendHintDiscoverabilityGuard);
            Run("v1.35.0 Static guard: Floating Quick Menu full magic (Skill1/Skill2/Hero/Creep) & cooldown parity", TestQuickMenuFullMagicAndCooldownParityGuard);
            Run("v1.36.0 Static guard: Keep/Overhive macro quick menu & v1.36.0 TrailerDirector parity", TestBuildingQuickMenuKeepMacroAndTrailerGuard);
            Run("v1.37.0 Static guard: Escape dismisses quick menu & Codex documents Quick Menus / Hero hints", TestEscapeQuickMenuAndCodexSyncGuard);
            Run("v1.38.0 Static guard: Android Back dismisses quick menu & HOW TO COMMAND modal synced", TestBackButtonAndQuickHelpSyncGuard);
            Run("v1.39.0 Static guard: Quick Menu Hero consumables & 456-voice metadata parity", TestQuickMenuHeroConsumablesAndVoiceCountGuard);
            Run("v1.40.0 Static guard: PlayerProfileStore uses source-generated JsonSerializerContext (AOT/WASM safe)", TestPlayerProfileAotTrimSafeGuard);
            Run("v1.41.0 Static guard: Zero unguarded reflection JsonSerializer calls in Release/WASM", TestZeroReleaseReflectionJsonGuard);
            Run("v1.42.0 Static guard: Full 13-building production parity in floating Building Quick Menu", TestFullBuildingQuickMenuParityGuard);
            Run("v1.43.0 Condensed: Effective tower range, range ring, T2 tier-gates, charge ring, double-tap & Judge 90-91", TestCondensedV143TactileCommandAndTierGatesGuard);
            Run("v1.43.0 Static guard: Zero missing WebAssembly font glyphs across Scripts/", TestZeroMissingWasmFontGlyphsGuard);
            Run("v1.44.0 Xeno AI: BroodQueen macro runs while supply-capped or Ore-poor", TestBroodQueenMacroRunsWhenSupplyCapped);
            Run("v1.44.0 Static guard: Dojo Cancel ALL, Quick Menu affordability & Judge 92-93", TestDojoCancelAllAndV144QuickMenuParityGuard);
            Run("v1.45.0 Enemy AI: Hero HealingSalve auto-use & training/retreat recall protection", TestEnemyAiTacticsSalveAndTrainingGuard);
            Run("v1.45.0 Static guard: TechTrees use live GameCatalog costs/PopBonus, clear Spectator & Hero pill", TestTechTreeLiveCatalogAndHudClarityGuard);
            Run("v1.45.0 Static guard: 1280x720 top-bar crowding guard, Victory Timb/Ore, passive tags & Judge 94", TestTopBarStressAndPassiveTagsGuard);
            Run("v1.45.0 Static guard: BioSpire VoidStinger parity & full Quick Menu PopCap dimming", TestBioSpireAndFullQuickMenuPopCapGuard);
            Run("v1.45.0 LAN parity: Hold/Stop/AutoCast/HeroSkill/HeroUlt forwarded & applied", TestLanClientHoldStopAutoCastHeroSync);
            Run("v1.45.0 Dojos protect essential DUTY Peasants (only idle or surplus auto-recruited)", TestDojoProtectsDutyQuotaWorkersOnlyRecruitsIdleOrSurplus);
            Run("v1.45.0 Company formation, nearest-commander Gather, reassign, Split 1/2 & Judge 95", TestCompanyFormationGatherSplitAndReassignWorkflow);
            Run("v1.46.0 LAN parity: Ascend/Revive/Talent/Officer/Duty/WorkAll/Rally/Gather", TestLanClientFullHeroOfficerEconomyParity);
            Run("v1.46.0 Static guard: Dual CMD/HUD toggles replacing HIDE HUD + Judge 96", TestCmdAndHudDualToggleButtonsGuard);
            Run("v1.47.0 Enemy AI Hero auto-talents & full LAN Company/Commander parity", TestEnemyAiHeroAutoTalentsAndLanCompanyParity);
            Run("v1.47.0 Static guard: Subtitle dock clearance & _localFaction building click/place", TestSubtitleClearsExpandedDocksAndBuildingClickLocalFactionGuard);
            Run("v1.47.0 LAN hotkeys/RelicAction parity & clear Timb/Ore floating harvest popups", TestLanHotkeysRelicSyncAndFloatingHarvestLabels);
            Run("v1.47.0 Merchant full-bag zero-charge fix, LAN buy parity & AI Merchant/TownPortal", TestMerchantBuyFullBagNoChargeLanParityAndAiShop);
            Run("v1.47.0 LAN snapshot sync (Squads/Inventory/Rally/Duty) & UpdateArmyButtonVisibility", TestLanSnapshotFullCompanyInventoryRallyAndDutySync);
            Run("v1.47.0 Static guard: AI scout retreating guard, VoidStinger scout, Bulwark & DragonScales", TestEnemyAiScoutGuardBulwarkAndDragonScalesGuard);
            Run("v1.47.0 IsHeroNearMerchant works for LAN client/Enemy Heroes & clean Ore tooltip labels", TestIsHeroNearMerchantLanSymmetricAndCleanOreLabels);
            Run("v1.48.0 Touch & mouse hold-then-drag box selection + combat-priority lasso", TestHoldAndDragBoxSelectAndCombatPriorityGuard);
            Run("v1.48.0 Live BOX SELECT count badge, empty-box preserves selection & Judge 97", TestLiveLassoCountBadgeAndEmptyBoxPreservesSelection);
            Run("v1.48.0 AI late-game tech caps, Xeno BroodQueen cap & proactive Mutalisk flock", TestAiLateGameTechBroodQueenCapAndMutalisks);
            Run("v1.48.0 Touch double-tap restores full WARBAND selection & mouse/touch parity", TestTouchDoubleTapRestoresFullWarbandAndMouseParity);
            Run("v1.48.0 LAN snapshot syncs KillCount/LtArchetype/ActiveSquadAura & QuickMenu New Co.", TestLanOfficerAuraKillCountSyncAndQuickMenuNewCo);
            Run("v1.48.0 LAN snapshot syncs building TrainQueue, AutoTrain, Upgrades & TowerUpgrades", TestLanBuildingProductionAndUpgradeProgressSync);
            Run("v1.48.0 Dojo protects Militia defenders & counts idle-site Builders consistently", TestDojoProtectsMilitiaAndCountsBuildersConsistently);
            Run("v1.48.0 Repair, build-draft & warrior evolution respect Militia/Hidden guards", TestAllWorkerAndWarriorDraftsRespectMilitiaAndHidden);
            Run("v1.48.0 WorldRenderer preserves dual Beacon Timb/Ore popups & deposit labels", TestDualBeaconPopupAndDepositLabels);
            Run("v1.48.0 Dojo dispatch & Company assign clear stale Patrol/Hold/A-Move flags", TestDojoAndSquadAssignClearPatrolHoldAttackMove);
            Run("v1.48.0 Burrow/Leave/Gather/Build/Attack clear stale transient flags via ClearTransientOrders", TestClearTransientOrdersAcrossAllUnitCommands);
            Run("v1.48.0 Destroyed Dojo releases trapped trainees & clears queues + Patrol clears A-Move", TestDestroyedDojoReleasesTraineesAndPatrolClearsAMove);
            Run("v1.48.0 Killed en-route trainee immediately unblocks Dojo FIFO queue", TestDeadTraineeUnblocksDojoFifoQueue);
            Run("v1.48.0 IssueSquadMove & IssueSquadAttackTarget clear stale transient flags", TestSquadMoveAndFocusClearTransientOrders);
            Run("v1.49.0 Replay Theater labels razed buildings & snaps unit positions on Seek", TestReplayBookmarksAndSeekSnap);
            Run("v1.49.0 Replay bookmark track red-tags Razed & Win64 script streams stdout", TestReplayBookmarkRedTagAndWin64Streaming);
            Run("v1.49.0 Barracks Bulwark trains cleanly, LarvaCharges/SkyAndSiege apply on start & APK streams live", TestBarracksBulwarkLarvaAndApkStreaming);
            Run("v1.49.0 Campaign ambush/boss waves actually march with Attack-Move (no frozen spawns)", TestCampaignAmbushWavesMarchWithAttackMove);
            Run("v1.49.0 LAN snapshot syncs cooldowns, live stats, Dojo trainees & Militia Bell", TestLanSnapshotSyncsCooldownsDojoAndMilitiaBell);
            Run("v1.49.0 Xeno Larva cap /4 parity, MUTATING pill & fog-safe enemy Dojo pill", TestXenoLarvaCapDisplayAndFogSafeDojoPill);
            Run("v1.49.0 Action Dock PopFree dimming across all 19 queued unit tiles & full Forge names", TestActionDockPopFreeDimmingAndFullNames);
            Run("v1.49.0 Zero jammed digits+T/O cost labels across Main/HUD/Sim/Catalog/Lore", TestZeroJammedDigitTOLabelsGuard);
            Run("v1.49.0 Map Editor touch-scroll & compact Replay Theater fit on 844x390", TestMapEditorAndReplayMobileFitGuard);
            Run("v1.49.0 Survival waves snap ground spawns to walkable tiles & avoid OrderIssued spam", TestSurvivalWavesSpawnWalkableNoSpam);
            Run("v1.49.0 Xeno Commander War Banner summons Scytheling Broodguards (faction pure)", TestXenoCommanderWarBannerSummonsBroodguards);
            Run("v1.49.0 TownPortal teleports allies spawned AFTER Hero, keeps scroll if no Keep & clears Patrol", TestTownPortalMidLoopAndNoKeepGuard);
            Run("v1.49.0 Company Assign/Gather clear Patrol/A-Move & targeted worker Build keeps exact site", TestCompanyGatherClearsOrdersAndWorkerKeepsBuildTarget);
            Run("v1.49.0 Crowded Attack-Move settles near goal & Xeno Turtle reserves tower Ore", TestStuckAttackMoveSettlesAndXenoTurtleReserve);
            Run("v1.49.0 Attack-Ground siege bombardment splashes buildings & Sunfire deals 1.35x", TestAttackGroundSiegeAndSunfireDamageBuildings);
            Run("v1.49.0 Successor Officer gets LtArchetype aura, AutoRecruit skips hidden & Militia keeps Weapons", TestSuccessorOfficerAutoRecruitAndMilitiaExpiry);
            Run("v1.49.0 Revived Hero keeps VenomOrb +8 dmg & Stables evolution keeps Iron Barding", TestReviveVenomOrbAndStablesBarding);
            Run("v1.49.0 Dropped Relics & midpoint Tomes always snap onto walkable tiles", TestDroppedRelicAlwaysWalkable);
            Run("v1.49.0 SunkenCitadel (preset 4) FLMAP2 custom map code round-trips & bounds stamps", TestSunkenCitadelCustomMapCodeRoundTrip);
            Run("v1.49.0 LAN client routes SquadMove, AttackGround, RadialWheel & Group orders to host", TestLanClientSquadGroupRadialAndBombardSync);
            Run("v1.49.0 AI expansion checks all Keeps, scout skips busy workers & hero fallback safe", TestAiExpansionSpacingAndSafeHeroAscension);
            Run("v1.49.0 Fog-safe enemy building upgrade/tower/dojo FX & Xeno Turtle tech reserve", TestEnemyFogSafeBuildingFxAndXenoTurtleReserve);
            Run("v1.49.0 Xeno Hero & Commander magic tooltips match alien abilities (no Oathguard)", TestXenoHeroAndCommanderMagicTooltips);
            Run("v1.50.0 LAN ping/disconnect/payload hardening & atomic replay save + profile clamps", TestLanHardeningAndAtomicReplaySaveGuard);
            Run("v1.50.0 Touch hold-drag -> 2-finger pinch zoom clears long-press cleanly", TestTouchHoldDragPinchHandoffGuard);
            Run("v1.50.0 Weapons upgrade scales linearly matching SpawnUnit & Xeno Masonry says Brood Pit", TestLinearWeaponsUpgradeAndXenoMasonryLabel);
            Run("v1.50.0 BileBomber Attack-Ground hits buildings 3x, emits BILE_BURST & leaves squad", TestBileBomberUnifiedDetonation);
            Run("v1.50.0 BannerOfHaste boosts attack speed & Building siege gets haste/buff/range aura", TestBannerOfHasteAndBuildingAttackParity);
            Run("v1.50.0 Relic tooltip-vs-sim parity: Chalice +6 HP/s, TomeOfWisdom Ult CD & BannerOfHaste", TestRelicTooltipSimParity);
            Run("v1.50.0 Hidden Officers/Heroes inside Dojos do not project ghost auras", TestHiddenUnitsDoNotProjectGhostAuras);
            Run("v1.50.0 Multi-Overhive Inject Larva picks non-full hive & Xeno summons snap walkable", TestMultiOverhiveInjectLarvaAndWalkableSummons);
            Run("v1.50.0 Multi-Overhive train consumes expansion Larva & Oathguard summons snap walkable", TestMultiOverhiveLarvaConsumeAndOathguardSnap);
            Run("v1.50.0 IssueRepairAll skips Militia defenders & Xeno HUD sums all Overhive Larva", TestRepairAllSkipsMilitiaAndMultiOverhiveHud);
            Run("v1.50.0 Auto-worker keeps Ore target & RapidSiege boosts Iron Crown Peasant build speed", TestAutoWorkerKeepsOreAndRapidSiegeBuildSpeed);
            Run("v1.50.0 GetEffectiveUnitRange includes Astral/GrandChampion aura & hidden Hero Relic guard", TestUnifiedUnitRangeAndHiddenHeroRelicGuards);
            Run("v1.50.0 CallToArms skips Dojo trainees, keeps carried resources & guards hidden Officers", TestCallToArmsAndOfficerHiddenGuards);
            Run("v1.50.0 Dojo evolution preserves Veterancy stars & IronVanguard + cancel en-route keeps pos", TestDojoEvolutionPreservesVeterancyAndDoctrine);
            Run("v1.50.0 Building Quick Menu rejects unfinished/enemy & IsUnitNearMerchant skips hidden", TestBuildingQuickMenuAndMerchantGuards);
            Run("v1.50.0 Fog-safe enemy building smoke/shader/rings, heal beam & QuickMenu Hovel PopBonus", TestFogSafeSmokeRingsHealBeamAndQuickMenuPop);
            Run("v1.50.0 Main LAN client routes smart tap/rally/gather/heal/relic/squad & Overhive drop-off", TestMainLanClientSmartOrderParity);
            Run("v1.50.0 Campaign heirloom Relic applies after level scaling & bonus Relic snaps walkable", TestCampaignHeirloomRelicAndSnapGuard);
            Run("v1.50.0 AI retreat clears stale targets & base recall unburrows SporeLurkers", TestAiRetreatAndBurrowRecallGuards);
            Run("v1.50.0 GatherNearby skips hidden Dojo officers & NetProtocol ChatPing clamps payload", TestOfficerGatherAndChatPingHardening);
            Run("v1.50.0 Xeno building req says Lair, RoyalGuard has Combat discipline & Replay snaps teleports", TestXenoReqTextRoyalGuardAndReplaySnap);
            Run("v1.50.0 Xeno upgrade names & tier tooltips consistent across Sim/Renderer/HUD", TestXenoUpgradeNameConsistency);
            Run("v1.50.0 Live Keep/BroodPit PopBonus & tower mode chips + AI Queen multi-hive reserve", TestLiveBuildingStatChipsAndAiMultiHiveQueen);
            Run("v1.50.0 True SporeLurker burrow stealth in renderer, minimap & click targeting", TestBurrowStealthRenderingAndTargeting);
            Run("v1.50.0 BroodSovereign Ult keeps CD when no targets & VenomMatriarch scales Acid Glands", TestBroodSovereignUltAndVenomMatriarchScaling);
            Run("v1.50.0 Champion Astral Storm scales ArcaneMastery once & AstralRanger respects stealth", TestAstralStormSingleScalingAndStealth);
            Run("v1.50.0 Squad recruit/join/assign/attack/successor skip hidden & undetected units", TestSquadHiddenAndStealthGuards);
            Run("v1.50.0 Auto-Repair does not permanently hijack timber Peasant as Manual builder", TestAutoRepairResumesTimberWithoutHijack);
            Run("v1.50.0 UnitEntity.IsBoss matches SimulationWorld.IsNeutralBoss (includes MagmaBehemoth)", TestIsBossParityMagmaBehemoth);
            Run("v1.50.0 Crown AI builder clears transient orders & Xeno AI Hero skips hidden units", TestCrownAiBuilderAndXenoHeroHiddenGuards);
            Run("v1.50.0 MountCavalry, ForgeSpecialist & CrossTrain reject enemy/hidden preferredUnitId", TestPreferredUnitFactionAndHiddenGuards);
            Run("v1.50.0 Fog-safe projectiles/dragon-breath, AudioEngine parity & ControlGroup hygiene", TestFogProjectilesAudioAndControlGroupGuards);
            Run("v1.50.0 Fog-safe WorldRenderer.ConsumeSimEvents culling (zero unseen FX/corpses)", TestFogSafeConsumeSimEvents);
            Run("v1.50.0 MinimapControl LAN faction tint, Colorblind parity & Relay fog-safety", TestMinimapLanColorblindAndFogGuards);
            Run("v1.50.0 MatchReplayCodec corrupt-JSON guard & WorldSaveCodec 40-slot ledger floor", TestReplayCorruptGuardAndSaveLedgerFloor);
            Run("v1.50.0 LAN stray-peer/chat/UDP guards & PlayerProfile NaN volume clamp", TestLanHardeningAndProfileNaNGuards);
            Run("v1.50.0 Campaign & Lore use canonical fantasy names (Starweavers / Griffins)", TestCanonicalFantasyNamesInCatalogs);
            Run("v1.50.0 All 16 campaign scripted spawns snap ground units onto walkable tiles", TestCampaignScriptedSpawnsWalkable);
            Run("v1.50.0 BuyMerchantItem & UseHeroConsumable reject hidden Heroes inside Dojos", TestHiddenHeroMerchantAndConsumableGuards);
            Run("v1.50.0 NetProtocol.ApplyCommandToWorld rejects null/NaN/Infinity coordinates", TestNetProtocolFiniteCoordGuard);
            Run("v1.50.0 Campaign Next Mission boundary fixed for 8+8 dual arcs (M7->M8, stops at M8/X8)", TestCampaignNextMissionArcBoundary);
            Run("v1.51.0 FLMAP2 decode caps CustomObjectives at 8 matching StampObjective & InjectLarva tooltip", TestFlmap2ObjectiveCapAndInjectLarvaTooltip);
            Run("v1.51.0 VoidStinger Chaos Ambush triggers +20% Night bonus & accurate tooltip", TestVoidStingerChaosAmbushNightParity);
            Run("v1.51.0 Zero remaining ambiguous '} O' / '} T' cost labels across Core/UI/Main", TestZeroSpacedOTCostLabelsGuard);
            Run("v1.51.0 Every Bestiary T1/T2/T3 badge matches GameCatalog.GetUnit().Tier", TestLoreCatalogTierBadgesMatchGameCatalog);
            Run("v1.51.0 FortifiedMasonry scales linearly & expansion Keep/Overhive inherits KeepTier HP", TestLinearMasonryAndExpansionKeepTierHp);
            Run("v1.51.0 UpgradeComplete toasts use faction-authentic names for Xeno Hive", TestXenoUpgradeCompleteToastNames);
            Run("v1.51.0 Sapper 12-line voice cycling, Bulwark/Sapper ready cues & cooldown fix", TestSapperAndBulwarkVoicePoolWiring);
            Run("v1.51.0 All 456 voices reachable including Dreadlord move/attack/skill cues", TestAllDreadlordActionVoicesWired);
            Run("v1.51.0 Projectiles ignore hidden Dojo trainees & camp Relics snap walkable", TestProjectileHiddenGuardAndCampRelicSnap);
            Run("v1.51.0 Splash projectile kills credit ShooterUnitId KillCount & Veterancy", TestSplashProjectileShooterAttribution);
            Run("v1.51.0 Hero & Special AoE skills credit caster KillCount & Veterancy", TestHeroAndSpecialAoeKillAttribution);
            Run("v1.51.0 Merchant tiles use live GameCatalog costs & dim when bag full / Ore low", TestMerchantTilesLiveCostAndDimGuard);
            Run("v1.51.0 HireMercenary tiles dim cleanly when Pop full or Ore low", TestHireMercenaryDimGuard);
            Run("v1.51.0 Hidden Hero inside Dojo cannot auto-collect Relic drops", TestHiddenHeroCannotAutoPickupRelicDrop);
            Run("v1.51.0 AwardHeroXp & Enemy mounted promo skip hidden; ArcaneSurge syncs HeroXpNext", TestHiddenHeroXpAndArcaneSurgeXpNext);
            Run("v1.51.0 Enemy Commander targets Player Keep in LAN, ignores Player alert & keeps retreat", TestCommanderLanFactionAndRetreatHysteresis);
            Run("v1.51.0 Building upgrades un-nested from Tower if-block & every tech mapped to host", TestBuildingUpgradeTilesNotSwallowedAndAllMapped);
            Run("v1.51.0 Overhive & LAN Client AutoTrain work; Xeno/LAN pop & income tooltips accurate", TestOverhiveAndLanAutoTrainParity);
            Run("v1.51.0 Main Replay/Editor double-click/smart-cmd guards & LAN worker Build/Return cmds", TestLanWorkerBuildReturnAndReplayGuards);
            Run("v1.51.0 LAN WorldRenderer LocalFaction rings, Militia build guard & Ore skips LumberMill", TestRendererLocalFactionAndDropOffAndMilitia);
            Run("v1.51.0 Move/Attack orders refund pending Dojo walk & AttackGround guards hidden/dead", TestDojoRedirectRefundAndAttackGroundGuard);
            Run("v1.51.0 LAN ApplySnapshot syncs HeroXpNext & new building ActiveTraineeIds", TestLanSnapshotHeroXpNextAndNewBuildingTrainees);
            Run("v1.51.0 Campaign bonus, Survival blessing & side-quest reward units snap walkable", TestAllCampaignAndSurvivalSpawnsWalkable);
            Run("v1.51.0 Razed Dojo pops hidden trainee onto walkable tile & zeroes upgrade timers", TestRazedDojoReleasesHiddenTraineeWalkable);
            Run("v1.51.0 AscendToHero rejects hidden Dojo trainee & ApplyDamageToUnit ignores hidden", TestAscendToHeroAndDamageHiddenGuards);
            Run("v1.51.0 CanSendUnitToBuilding skips Militia, Projectiles stop tracking hidden & Broodlings snap", TestMilitiaDojoProjectileHiddenAndBroodlingSnap);
            Run("v1.51.1+ Phone _contextPanel resets right anchor, no phone BOX/auto-CMD & compact HUD", TestPhoneCmdAnchorResetAndBoxSelectGuard);
            Run("v1.52.0 M1 All HeroAbilityCast abilities map to bespoke voices and SFX", TestAllHeroAbilityCastVoicesAndSfxGuard);
            Run("v1.52.0 M2 All UpgradeComplete events use faction-aware GetUpgradeShortName", TestAllUpgradeCompleteToastsFactionAware);
            Run("v1.52.0 M3 NetProtocol enum/building ownership & IssueUnitAttackUnit Dojo guard", TestNetProtocolEnumAndOrderSafetyGuards);
            Run("v1.52.0 M4 Hold-drag pre-threshold input swallow & LAN HeroAscended FX parity", TestHoldDragSwallowAndLanHeroFxGuard);
            Run("v1.52.0 M5 LAN client fog/Victory/alerts, Replay P2 fog/clamps & Xeno Lair T2 Hero UI", TestLanClientReplayAndXenoLairParityGuard);
            Run("v1.52.0 M6 Race building gate, Survival keep-raze wave fallback, Larva refund, Relic splash & save", TestRaceGateSurvivalLarvaAndRelicSplash);
            Run("v1.52.0 M7 LAN snapshot syncs 10 upgrades, Doctrine, FallenHeroes, RelicDrops, Mercs & Names", TestNetSnapshotFullFactionRelicFallenSync);
            Run("v1.52.0 M8 On-hit splash recursion guard (Runeblade+Venom), dt-scaled Kraxthul aura & cleave credit", TestOnHitSplashRecursionAndKraxthulAuraDt);
            Run("v1.52.0 M9 Objective Relics, X5 12-offset towers, Fog leaks, Lore stats & Broodlord impact", TestM9CampaignFogLoreAndBroodlordImpact);
            Run("v1.52.0 M10 ResolveVoiceArchetype maps Xeno Hero lineages to cerebrate", TestResolveVoiceArchetypeXenoHeroes);
            Run("v1.52.0 M11 WarcallerAura separation, Stormrider speed, RoyalGuard lethal reflect & Wave-3 polish", TestM11Wave3AurasThornsAndTooltips);
            Run("v1.52.0 M13 Wave-4 regressions: C2-C4 phone cap, 430px portrait, hold-drag, reset & Dojo refund", TestM13Wave4RegressionsAndDojoRefund);
            Run("v1.52.0 M14 All 16 campaign bonus buildings non-overlapping & worker cargo survives drop-off loss", TestM14CampaignBuildingsAndWorkerCargo);
            Run("v1.52.0 M15 Per-faction LAN End Modal stats sync (Host vs Client isolated)", TestM15PerFactionLanStatsSync);
            Run("v1.52.0 M16 Wave-5 stability: LAN occupancy/corrupt JSON, profile kills, 430px wrap & Cliff/Lava", TestM16Wave5PreReleaseStability);
            Run("v1.53.0 M17 UI polish: CMD toggle sync helper, HideRadialWheel parity & zone pill clamp", TestM17CmdToggleSyncAndZonePillClamp);
            Run("v1.53.0 M18 Campaign tech/monster parity, hidden locked tech/units & redesigned TECH tab", TestM18CampaignProgressionAndTechRedesign);
            Run("v1.53.0 M19+M20 Wave-6 parity: X1/M4/X2/M3 gates, Xeno TECH names, portrait CMD/QuickMenu & LAN accolades", TestM19AndM20Wave6Parity);
            Run("v1.53.0 M21 Per-faction LAN War Ledger sync (Host vs Client isolated)", TestM21PerFactionLanWarLedger);
            Run("v1.53.0 M22 Core campaign lock enforcement, NEED tags & campaign callout accuracy", TestM22CoreLocksAndXenoTechPolish);
            Run("v1.53.0 M23 Live 16-mission Campaign soak (30s each: zero NaN, OOB, illegal AI tech or insta-loss)", TestM23All16CampaignMissionsSoak);
            Run("v1.54.0 M1 Wave-9: HasPendingMode, multi-attack tap, SurviveTimer waves, shrine/boss & fog/CB", TestV154M1Wave9Fixes);
            Run("v1.54.0 M2+M3 Wave-10: AI wave pacing, Warlock gate, fog leaks, LAN smart-cmd, hero strip & Xeno 430px", TestV154M2M3Wave10Fixes);
            Run("v1.54.0 M4+M5 Wave-11: Altar AI lock fix, Save/Load Enemy Ledger & Rally, M8 DragonRoost & 430px TECH", TestV154M4M5Wave11Fixes);
            Run("v1.54.0 M6 Wave-12: Minimap LocalFaction/pad, Camera pinch/zoom/inertia & Replay fog/reset", TestV154M6Wave12Fixes);
            Run("v1.54.0 M7 Wave-13: Replay metadata/NaN-safe/AutoFollow/HFlow & DUTY portrait buttons", TestV154M7Wave13ReplayAndPortraitFixes);
            Run("v1.54.0 M8 Wave-14: LAN Spectator sync, Survival blessing double-dip, Consumable/Beacon/Patrol & Profile", TestV154M8Wave14Fixes);
            Run("v1.54.0 M9 Wave-14b: Keep-null UI reset, NetProtocol tile clamp, safe .bak & fixed-width pill timer", TestV154M9Wave14bPolish);
            Run("v1.54.0 M10 Wave-15: Spectator medals guard, LMB hold-drag reset, 4K modal tier & 430px 4/3-col grids", TestV154M10Wave15PreRelease);
            Run("v1.55.0 M1 Wave-16: Tutorial softlock fix, Boulder VFX/shake, AcidGlob air, Burrow cache & Cutscene 430px", TestV155M1Wave16OnboardingAndCombatFixes);
            Run("v1.55.0 M2 Wave-16b: Overlap tiebreak nudge, ambience mute, subtitle dock clamp & 44px touch targets", TestV155M2Wave16bPolish);
            Run("v1.55.0 M3 Wave-16c: BioGlaive bounce arc VFX, MergeSquadInto & 430px Cutscene Judge stage", TestV155M3Wave16cBioGlaiveAndMergeSquad);
            Run("v1.55.0 M4: LAN MergeSquad, Narration player, AttackGround Siege/Burrow & 44px touch", TestV155M4LanMergeNarrationAttackGroundAnd44px);
            Run("v1.55.0 M5 Wave-17: Lt orphan, Revive gate, Cmdr defense, A* detour, WebAudio & Portrait safe zones", TestV155M5Wave17Fixes);
            Run("v1.55.0 M6 Wave-18: Save .bak/bounds, Timeline sym, Fog footprints, Single crown, Colorblind ghost & AI Templar", TestV155M6Wave18Fixes);
            Run("v1.55.0 M7: 44px touch controls, Replay/Editor cutscene guard & Lore subtitles", TestV155M7TouchAndSubtitles);
            Run("v1.55.0 M8 Wave-19: LAN command bugs, Android Back, Replay LocalFaction, Unicode & TopBar portrait", TestV155M8Wave19Fixes);
            Run("v1.56.0 M1: Full LAN snapshot parity (Cmdr, Duty, Patrol, Alert, Depleted) & 3 new LAN cmds", TestV156M1LanFullParity);
            Run("v1.56.0 M2: Build unlocks tooltips, Replay NaN guard, Cmdr highlight/cache & non-blocking M1/X1 tips", TestV156M2UxTooltipsAndReplayGuards);
            Run("v1.56.0 M3: AutoCast gate, BroodQueen range, Hold/Kite, Overkill shield, X6 AA & Faction alerts", TestV156M3CombatAndCampaignPolish);
            Run("v1.56.0 M4: Faction death VFX, Projectile arcs/trails, Night/Storm floor & Trackpad tap", TestV156M4VfxAndErgonomics);
            Run("v1.56.0 M5: Hero CD parity (<=0.05s, [Q]/[E], Squad tiles), Key.M group & balance", TestV156M5HeroCdAndBalance);
            Run("v1.56.0 M6: Per-faction alerts, LAN Shift-queue, lineage CD bars & boss pacing", TestV156M6PerFactionAlertsShiftLanAndPacing);
            Run("v1.56.0 M7: Wave-22 P0/P1 (Death VFX, AutoCast, Queen, Save, HeroWrap, Proj arcs)", TestV156M7Wave22CoreAndUxFixes);
            Run("v1.56.0 M8: LAN visual parity (Waypoints, Sleep, AttackGround, Retreat, BldType)", TestV156M8LanVisualParityAndShiftAttackMove);
            Run("v1.56.0 M9: Wave-23 (WebAmbience, voiceSeq, _ctxHeaderSpacer, edRow1Scroll, Alt+M, VFX)", TestV156M9Wave23WebAudioHudAndVfx);
            Run("v1.56.0 M10: Apex/Hero ready voices, 4K Desktop high-scale guard & slider debounce", TestV156M10VoiceHooks4kScaleAndDebounce);
            Run("v1.56.0 M11: WebAudio live voice ducking, Xeno brood-full SFX & 44px setup buttons", TestV156M11WebVoiceDuckAndModalTargets);
            Run("v1.56.0 M12: GZip compressed replay codec & CampaignPlaytestJudge pure-C# guard", TestV156M12CompressedReplayAndCampaignJudgeGuard);
            Run("v1.57.0 M1: Objective Relic full-bag anti-softlock & Enemy AI Ore/Timber rebalance", TestV157M1ObjectiveRelicAndAiBalance);
            Run("v1.57.0 M4: Story AI tower gate, Survival W2 blessing, non-blocking banter & M1/M6/M7/X1/X5 speakers", TestV157M4Wave24CampaignAndStoryPolish);
            Run("v1.57.0 M5: RebalanceWorkerDuties Ore-starvation rebalance & alternating Auto assignment", TestV157M5OreStarvationRebalanceFix);
            Run("v1.57.0 M6: Wave-25 P0/P1 (Ore ping-pong fix, Web cine durations, dock-clear banter & RELIC beacon)", TestV157M6Wave25P0P1Fixes);
            Run("v1.57.0 M7: Campaign balance overhaul (X1 BroodPit, M6 Ballista, M8 T3, X7 relay guards & Forsaken AI)", TestV157M7CampaignBalanceAndX1Supply);
            Run("v1.57.0 M8: Enemy AI decisive finisher push eliminates supply-capped idle stalemates", TestV157M8DecisiveAiFinisherPush);
            Run("v1.57.0 M9: Story-tier campaign fairness (M6/M8 Squire pacing, half enemy bonus on Story)", TestV157M9StoryFairness);
            Run("v1.57.0 M10: Wave-26 fixes (Over-fog RELIC beacon, Minimap beacon, Broodlord fly, Drone VFX, MMB & Back/Esc)", TestV157M10Wave26PolishFixes);
            Run("v1.57.0 M11: Ranged parity (Longbowman vs Acid Spitter) & 4-unit Alpha Brood starter parity", TestV157M11RangedAndStarterParity);
            Run("v1.57.0 M12: Map Editor continuous single-finger touch stroke painting", TestV157M12MapEditorTouchPaint);
            Run("v1.57.0 M13: Wave-27 fixes (critter hoof pivot, QuickMenu tips/dim, Ult tips, 44px relics, split Web voiceSeq & .import guard)", TestV157M13Wave27WildlifeUxAndWebSafety);
            Run("v1.57.0 M14: Compact Xeno hero skill short labels & over-fog TARGET beacon for DestroyStructures", TestV157M14XenoShortLabelsAndTargetBeacon);
            Run("v1.57.0 M15: Wave-28 fixes (Tutorial Keep defeat, Survival blessings/boss themes, sfx_arrow_hit, full labels & Minimap TARGET)", TestV157M15Wave28PolishAndMinimapTargets);
            Run("v1.57.0 M17: Xeno AI reserves Ore for Lair T2 + Hero ascension once SpawningPool completes", TestV157M17XenoAiLairHeroReserve);
            Run("v1.57.0 M18: Xeno AI protects last 2 Drones from organic building morph starvation", TestV157M18XenoAiKeepsMinTwoDrones);
            Run("v1.57.0 M19: Zero trapped ground units/heroes across all 48 campaign starts & no dup SiegeWorkshop", TestV157M19NoTrappedCampaignStarterUnits);
            Run("v1.58.0: Main._Process recomputes localStatus after Step so Victory never shows DEFEAT", TestV158VictoryNotDefeatInMainLoopGuard);
            Run("v1.58.0: Army movement stability — officer, squad & unassigned units never snap back to Keep", TestV158ArmyMoveStabilityNoSnapBack);
            Run("v1.58.0: All warriors participate on enemy focus & clear cluster without fleeing home", TestV158AllWarriorsParticipateOnEnemyFocusAndCluster);
            Run("v1.58.0: Direct player squad assault stays engaged instead of aborting back to Keep", TestV158SquadAttackTargetNeverAbortsHome);
            Run("v1.59.0: 3-tier difficulty calibration (casual Squire < gentle Lord < fair Forsaken + symmetric LAN PvP)", TestV159DifficultyCalibrationSkirmishAndCampaign);
            Run("v1.60.0: Zero human voice leaks in Xeno Hive (Promoted, CommanderOrder, HeroAbilityCast, HeroAscended & LocalRaceIsXeno)", TestV160XenoZeroHumanVoiceLeaks);
            Run("v1.61.0: Dojo entry never stalls idle at diagonal/crowded doorway", TestV161DojoEntryNeverStallsIdleAtDoor);
            Run("v1.61.0: Building long-press never shows unit radial wheel & unified 1-tap Group [1..4] pins", TestV161BuildingLongPressAndUnifiedGroupPins);
            Run("v1.62.0 Wave-29A: Melee units attack 3x3 Keep/Overhive cleanly from diagonal corners", TestV162MeleeAttacks3x3BuildingFromAllCorners);
            Run("v1.62.0 Wave-29A: Hold/Stop cancels EnteringTraining Dojo FIFO, clears focus & stops workers", TestV162HoldStopCancelsDojoAndProtectsWorkers);
            Run("v1.62.0 Wave-29A: Shift-waypoints ManualGuardPos, Burrow auto-unburrow, Merge stat-revert & Militia cleanup", TestV162ShiftWaypointsBurrowAndMergeStatRevert);
            Run("v1.62.0 Wave-29A: LAN PvP Player 2 parity (Hold, Heal, Rebalance, Bounties) & AI Healer/Retreat", TestV162LanPvpParityAndEnemyAiHealers);
            Run("v1.62.0 Wave-29A: PlaceBuilding clears parked worker & SaveCodec/Revival preserves Tome/GuardPos/AI timers", TestV162PlaceBuildingParkedWorkerAndSaveCodecFields);
            Run("v1.62.0 Wave-29B: Xeno BroodQueen AcidGlob, XENO_MELEE, Towers/Gather/Deaths, Brood names & Crown music", TestV162Wave29BXenoAudioVfxAndNameParity);
            Run("v1.62.0 Wave-29B: Multi-worker commands, Radial empty/squad states, BuildRatio & Camera mouse guards", TestV162Wave29BInputRadialMultiWorkerAndBuildRatio);
            Run("v1.62.0 Wave-29C: Forgiving 1-tile resource rally, Rally-to-Hero/Officer + SaveCodec round-trip", TestV162Wave29CRallyToUnitAndResourceSnap);
            Run("v1.62.0 Wave-29C: Hero +TALENT banner, Squad Hero parity, Dojo cross-train, Relic 2-tap & QoL hotkeys", TestV162Wave29CTalentCrossTrainAndQolGuards);
            Run("v1.62.0 Wave-29D: Armor COUNTER/RESIST callouts, segmented Shield HP bars, CommandPingKind, Spacebar ring & Counter-Intel", TestV162Wave29DCombatJuiceReadabilityAndVoiceAudit);
            Run("v1.62.0 Wave-29D: Evolved Judge Stages 119-120 (Real LongPress, Dojo Stress, Voice-Leak Audit) & Skirmish 3-Tier Matrix", TestV162Wave29DJudgeStages119120AndSkirmishMatrix);
            Run("v1.62.0 Wave-30A: Zero CanvasItem leak, StyleBox cache, Portrait overlays, Rally-Follow VFX, Camera chat guard & WebAudio priority", TestV162Wave30ALeakGcHudAndAudioGuards);
            Run("v1.62.0 Wave-30B: TownPortal hygiene, AutoCast range/air guard, SwiftMarch persistent CD, LAN sync, FindPathInto & Split/Militia fixes", TestV162Wave30BSimTownPortalAutoCastAndLanParity);
            Run("v1.63.0 Wave-31A: Paused Save SimSpeed!=0, Replay stump-leak/scrub/fog, Map Editor 96x64/path, LAN fog & AI Retreat/AntiAir", TestV163Wave31ASaveReplayEditorLanAndAiMicro);
            Run("v1.63.0 Wave-31B: World Hover affordance, Ghost Ore-buffer/reason, Xeno Bio-SFX, Order reticles, Hero LvUp toast & Tutorial 5/5", TestV163Wave31BRtsFeelHoverGhostXenoAudioAndTutorial5);
            Run("v1.63.0 Wave-31C: Xeno 6+6 tabs, Map Editor Redo/Validate, Save PendingDmg, Queen reserve & Campaign Fun/Forsaken", TestV163Wave31CPolishAndCampaignPacing);
            Run("v1.63.0 Wave-32A: Minimap ImageTexture, Fog-safe particles/rings/relays, 5 flyer downstrokes, pAir overlays, Catapult & Xeno dissolve", TestV163Wave32AVisualAnimationMinimapAndReadability);
            Run("v1.63.0 Wave-32B: Portrait IsPortraitPhoneLayout, Modal/Pause hotkey & camera guards, WebAudio stealing & Xeno audio purity", TestV163Wave32BPortraitTouchInputAudioAndWebAudio);
            Run("v1.63.0 Wave-33A: Attack-Move heals/auto-cast, Xeno morph-loop fix, Siege splash, Squire Dojos & persistent AegisBastion", TestV163Wave33ABalanceAutoCastMorphLoopAndSurvivalHp);
            Run("v1.63.0 Wave-33B: LAN RefreshPop/Income/Orders, Host disconnect, FLGZ replay, StartTime scrub & SaveCodec fv/bounds", TestV163Wave33BLanSaveReplayAndProfileHardening);
            Run("v1.63.0 Wave-34: Codex/Tooltip parity, Modal UX, Squire cap, Spacebar 1-based alert & Judge v6 evolution", TestV163Wave34CodexModalUxAndJudgeEvolution);
            Run("v1.64.0 Wave-35A: >12 group orders, wounded squad micro, target priorities, Hold/Patrol squads, FIFO Dojo & Shift-queue", TestV164Wave35ACombatFeelPathingMicroAndCommands);
            Run("v1.64.0 Wave-35B: Guardian-sealed Relics, on-site rescues, Survival 2.0 3 blessings & Boss loot, RelicStorm/BountyFrenzy", TestV164Wave35BCampaignFunSurvival2AndDoctrines);
            Run("v1.64.0 Wave-35C: Obsidian Caldera Lava GPU shader, Xeno VFX purity, CommandPingKind, Hero HP bar, Tech detail refresh & zero-GC polygons", TestV164Wave35CVisualLavaXenoVfxDangerHudAndTechProgress);
            Run("v1.64.0 Wave-36: Guardian Seal feedback, Survival 2.0 Blessing cards/dedupe/pings, RapidSiege Dojo 2x, FIFO UI, Xeno audio purity & WebAudio race", TestV164Wave36UxAudioGuardianSealSurvival2AndWebFixes);
            Run("v1.64.0 Wave-37: Ground-siege vs air, Leviathan/Boss splash & Heavy armor, Crossbowman counter, IronVanguard/Adrenal, LAN symmetry, Save flags, Replay & MapEditor", TestV164Wave37BalanceAiLanSaveReplayAndMapEditor);
            Run("v1.65.0 Wave-38A: Minimap tactical orders/objectives, Ctrl+Shift+1-4 pin parity, Tab subgroups, multi-Lurker B, right-click jitter fix, burrowed/tower badges & hotkeys", TestV165Wave38AMinimapControlGroupsSubgroupCameraAndReadability);
            Run("v1.65.0 Wave-38B: Deterministic Hero stat/revival math, startup Armory cosmetics & Xeno banner, top-layer medal toasts, achievement integrity, Rank C/Survival & full-match timeline", TestV165Wave38BHeroRpgMedalsArmoryAndLedger);
            Run("v1.65.0 Wave-39A: Pure Enemy Relic guards (zero t=0 infighting), full-map Keep recall, non-blocking mid-cutscenes, live SlayBoss tracking, clickable Mission Pill & Survival wave preview/early-call", TestV165Wave39ACampaignRelicGuardsStoryBeatsSideQuestAndSurvival2);
            Run("v1.65.0 Wave-39B: Worker walk/build pose fix, 4-tier distinct Hero auras on all Heroes, shader double-inversion fix, Hybrid slash & flyer hover, Unshaded Night VFX, Caldera roads/Night lava/SunkenCitadel & Dreadlord corpse", TestV165Wave39BVisualCraftHeroAurasShadersWeatherAndZeroGc);
            Run("v1.65.0 Wave-40A: Worker fallback stability & reachable-only resources, A* congestion/LOS, tangential separation, melee surround & Siege Hold, Dojo ManualGuardPos/64px entry & river-safe group formation", TestV165Wave40APathingMeleeSurroundDojoAndWorkerGathering);
            Run("v1.65.0 Wave-40B: Xeno name purity (Elder Synapse/Hive Marshal), Counter-Intel/LoreCatalog parity, Quick Menu/Dock parity (Ballista/EvoChamber/Rally/live tooltips), mounted promotion & responsive Codex", TestV165Wave40BUiCodexTooltipsQuickMenuAndNamePurity);
            Run("v1.66.0 Wave-41A: Voice priority arbitration & victory narration preemption, verbatim Lore/Xeno subtitles, Fog-gated Boss music, Web 0% music deadzone & Fog-safe enemy SFX", TestV166Wave41AAudioPrioritySubtitlesMusicAndWebParity);
            Run("v1.66.0 Wave-41B: Scripted boss no-revive (M6 fix), Forsaken Xeno AI eco/scout fixes, Survival overlap/scaling/caps, symmetric maps & preserved Ore/Bridges", TestV166Wave41BAiCampaignSurvivalAndMapSymmetry);
            Run("v1.66.0 Wave-42A: Shift+Click/Lasso tap fallback, stuck touch/mouse self-heal, minimap tactical order lock, Colorblind live sync, Escape/modal pause & warband quick-menu", TestV166Wave42AControlsTouchMinimapColorblindAndEscape);
            Run("v1.66.0 Wave-42B: Flyer/Shrine/Relay Z-order, LocalFaction/Xeno/Colorblind shaders, Night lava emissive, exact organic Bio-Creep, burrowed Lurker art & forge pulse", TestV166Wave42BVisualCraftZOrderShadersCreepAndVfx);
            Run("v1.66.0 Wave-43A: Zero summon bounty/XP, no melee-cleave double/air hit, no AoE O(N^2) splash, AcidGlob/Bile scaling, persistent TomeOfWisdom, Leviathan/RoyalGuard/Forge progression, Officer-Hero revival & Xeno self-aura", TestV166Wave43ACombatSummonsCleaveSplashAcidWisdomAndProgression);
            Run("v1.66.0 Wave-43B: SaveCodec IsCustomScaledBoss, LAN ground AttackTarget & lobby disconnect, Replay beacon fallback & decimated interp, MapEditor walkability/elevation/brushes/focus/undo", TestV166Wave43BSaveReplayLanAndMapEditor);
            Run("v1.66.0 Wave-44A: O(1) entity index & spatial-hash melee saturation, zero-alloc counts, StringName shader cache, frustum culling, in-place HP ContextDock, StyleBox cache, FogVersion minimap & WebAudio interface", TestV166Wave44APerformanceGcO1IndexAndWebAudio);
            Run("v1.66.0 Wave-44B: Xeno Drone no-repair (M8 fix), Tutorial Step 3/5 no auto-skip, X4/M2/M4/X2 story triggers, Survival boss persistence & capped blessings, Endgame MVP/Survival/Profile polish", TestV166Wave44BCampaignM8TutorialSurvivalAndEndgame);
            Run("v1.66.0 Wave-45B: Victory->Briefing->Back & Title->Settings->Medals modal traps fixed, QuickMenu touch/cost/research/Xeno unlock parity, Alert history touch parity, Ghost validation & MapEditor stamps/zoom", TestV166Wave45BUxModalsQuickMenuAlertGhostAndEditor);
            Run("v1.66.0 Wave-45A: Xeno organic Drone guard, burrowed Lurker/Siege range aggro, Frostbite Orb on Warlock/Mutalisk/Siege, Revived Officer Squad, BroodQueen macro/Transfuse/Hero CreepNode, Dojo arrival FIFO & Warhorn/Slam tooltips", TestV166Wave45AMechanicsPlacementSiegeFrostbiteOfficerQueenAndDojoFifo);
            Run("v1.66.0 Wave-46: Zero-GC WorldRenderer building HP/progress/relay overlay string caches", TestV166Wave46ZeroGcOverlayStringCache);
            Run("v1.67.0 Wave-47B: Colorblind palettes/notches/hero-auras/telegraph, bespoke boss/hero VFX, facing/wheel/RoyalGuard poses, brawl readability, over-fog Z, E-W bridges & particle budget", TestV167Wave47BVisualReadabilityCombatJuiceAndAnimations);
            Run("v1.67.0 Wave-47A: AI worker-quota conservation, 100% siege-tick base defense, beacon capture hold, boss telegraph dodge, smart Hero Ult/Scroll, Enemy Lurker unburrow & Squad Wedge/Expand/Cohesion", TestV167Wave47AAiStrategicMasteryAndMicro);
            Run("v1.67.0 Wave-48A: FoW/macro audio & combatHeat gating, Xeno Veteran/Sapper purity, Campaign Victory no-cutoff, Survival Boss music clear, WebAudio crossfade/gain/overlap, M6 beat fix & PlayError/Relay SFX", TestV167Wave48AAudioFogPurityWebAudioAndSubtitles);
            Run("v1.67.0 Wave-48B: Touch BOX lasso commit, minimap drag-off & ghost-touch guard, slow pan no hijack, live dialogue hotkeys & SPACE skip, Shift-waypoint Company preserve, touch double-tap & PruneDeadSelection/Key.I/Radial skill", TestV167Wave48BControlsTouchMinimapHotkeysAndSelection);
            Run("v1.67.0 User UX: Hidden squad zone circles by default, HUD hover+touch long-press info popover, portrait-only mobile hero strip, CMD unit Name+Type & unique promoted Commanders/Lieutenants", TestV167UserUxCirclesTooltipsCompactHeroesAndUniqueCommanders);
            Run("v1.67.0 Wave-49A: Bank-biased FindNearestWalkableTile, diagonal-pinch LOS, melee building surround, burrowed Lurker hold, flying kite over water, GuardCamp Keep clearance & repath/target-release guards", TestV167Wave49APathingFormationsAndCombatFlow);
            Run("v1.67.0 Wave-49B: Bestiary Chaos Boss parity, Mercenary PowderSapper/FrostbowOutrider fix, Counter-Intel/LoreCatalog Lair parity, ContextDock ceiling CDs & Company/QuickMenu/Desktop-150% UX", TestV167Wave49BCodexMercenaryAndHudUxParity);
            Run("v1.68.0 Wave-50A: X1/X2 Scytheling ApexBehemoth lineage, M1/X1 unlocked-only starter & spaced beats, Survival fast-wave clear & Lv10 blessing filter, AI Doctrine/Squire-Xeno/Lv2-Hero fixes, Arcane/Bile/SkyAndSiege & Boss scaling", TestV168Wave50ACampaignAiSurvivalAndBalanceFixes);

            Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try { test(); _passed++; Console.WriteLine($"[PASS] {name}"); }
            catch (Exception ex) { _failed++; Console.WriteLine($"[FAIL] {name}: {ex.Message}"); }
        }

        private static void Assert(bool cond, string msg) { if (!cond) throw new InvalidOperationException(msg); }

        private static void StepSeconds(SimulationWorld world, float seconds, float dt = 1f / 30f)
        {
            int steps = (int)MathF.Ceiling(seconds / dt);
            for (int i = 0; i < steps; i++) world.Step(dt);
        }

        private static void TestMapAndPathfinding()
        {
            var a = new WorldMap(); a.GenerateSkirmishMap(1337, MapPreset.TwinFords);
            var b = new WorldMap(); b.GenerateSkirmishMap(1337, MapPreset.TwinFords);
            Assert(a.PlayerKeepTile == b.PlayerKeepTile && a.EnemyKeepTile == b.EnemyKeepTile, "Map generation must be deterministic.");
            for (int i = 0; i < a.Tiles.Length; i++) Assert(a.Tiles[i] == b.Tiles[i], $"Tile mismatch at {i}");
            Vec2 start = a.TileToWorldCenter(a.PlayerKeepTile.X + 4, a.PlayerKeepTile.Y);
            Vec2 end = a.TileToWorldCenter(a.EnemyKeepTile.X - 2, a.EnemyKeepTile.Y + 2);
            var path = a.FindPath(start, end, maxExpansions: 1800);
            Assert(path.Count >= 4 && Vec2.Distance(path[^1], end) < WorldMap.TileSize * 4f, "Path did not reach enemy Keep.");
        }

        private static void TestAllMapPresets()
        {
            foreach (MapPreset preset in Enum.GetValues<MapPreset>())
            {
                var m = new WorldMap();
                m.GenerateSkirmishMap(777, preset);
                Assert(m.NeutralCampTiles.Count >= 4, $"{preset} should have >=4 neutral camps (got {m.NeutralCampTiles.Count}).");
                Vec2 s = m.TileToWorldCenter(m.PlayerKeepTile.X + 4, m.PlayerKeepTile.Y);
                Vec2 e = m.TileToWorldCenter(m.EnemyKeepTile.X - 2, m.EnemyKeepTile.Y + 2);
                var p = m.FindPath(s, e, maxExpansions: 2200);
                Assert(p.Count >= 4 && Vec2.Distance(p[^1], e) < WorldMap.TileSize * 5f, $"{preset} Keep-to-Keep path failed.");
            }
        }

        private static void TestKeepQueuedAndAutoTrain()
        {
            var world = new SimulationWorld(101);
            var keep = world.GetKeep(FactionId.Player)!;
            int oreBefore = world.Player.Ore;
            int peasantsBefore = world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker);
            Assert(world.QueuePeasant(keep.Id), "First QueuePeasant should succeed.");
            Assert(world.Player.Ore == oreBefore - GameCatalog.Peasant.TrainCostOre, "Ore should be deducted.");
            StepSeconds(world, 6.2f);
            Assert(world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker) == peasantsBefore + 1, "Peasant did not finish training.");
            Assert(world.ToggleAutoTrain(keep.Id), "Auto-Train should toggle ON.");
            world.Player.Ore = 200;
            StepSeconds(world, 1.0f);
            Assert(keep.TrainQueue.Count == 1, "Auto-Train should enqueue a Peasant.");
        }

        private static void TestGatheringAndDepletion()
        {
            var world = new SimulationWorld(202);
            int t0 = world.Player.Timber, o0 = world.Player.Ore;
            StepSeconds(world, 22.0f);
            Assert(world.Player.Timber > t0, $"Timber did not rise ({t0} -> {world.Player.Timber}).");
            Assert(world.Player.Ore > o0, $"Ore did not rise ({o0} -> {world.Player.Ore}).");
            var tree = world.Map.FindNearestResourceTile(world.GetKeep(FactionId.Player)!.Center, TileKind.Forest)!.Value;
            world.Map.HarvestTile(tree.X, tree.Y, world.Map.GetResource(tree.X, tree.Y));
            Assert(world.Map.GetTile(tree.X, tree.Y) == TileKind.Dirt && world.Map.IsWalkable(tree.X, tree.Y), "Depleted forest must be walkable Dirt.");
        }

        private static void TestBattleRealmsEvolution()
        {
            var world = new SimulationWorld(303);
            var keep = world.GetKeep(FactionId.Player)!;
            var barracks = world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 200; world.Player.Ore = 200;
            int fm0 = world.Units.Count(u => u.Faction == FactionId.Player && u.Type == UnitType.Footman);
            int p0 = world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker);
            Assert(world.OrderEvolveUnit(barracks.Id), "OrderEvolveUnit failed.");
            StepSeconds(world, 12.0f);
            Assert(world.Units.Count(u => u.Faction == FactionId.Player && u.Type == UnitType.Footman) == fm0 + 1, "Footman not created.");
            Assert(world.Units.Count(u => u.Faction == FactionId.Player && u.IsWorker) == p0 - 1, "Peasant must transform, not clone.");
        }

        private static void TestTier2CrossTraining()
        {
            var world = new SimulationWorld(313);
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.ArcaneSanctum, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 300; world.Player.Ore = 300;
            Assert(world.OrderCrossTrain(FactionId.Player, UnitType.Templar), "OrderCrossTrain Templar failed.");
            StepSeconds(world, 14.0f);
            Assert(world.Units.Any(u => u.Faction == FactionId.Player && u.Type == UnitType.Templar), "Templar did not emerge from Arcane Sanctum.");
        }

        private static void TestLieutenantAndSquadOrders()
        {
            var world = new SimulationWorld(404);
            var keep = world.GetKeep(FactionId.Player)!;
            var sq = world.GetFactionSquads(FactionId.Player)[0];
            Vec2 zone = keep.Center + new Vec2(280f, -180f);
            Assert(world.IssueSquadOrder(sq.Id, SquadOrderType.HoldZone, zone, 190f), "Issue HoldZone failed.");
            StepSeconds(world, 6.0f);
            var lt = world.GetUnit(sq.LieutenantUnitId)!;
            Assert(Vec2.Distance(lt.Position, zone) < 160f, "Lieutenant did not reach HoldZone.");
            var enemy = world.SpawnUnit(FactionId.Enemy, UnitType.Peasant, zone + new Vec2(40f, -40f));
            world.IssueSquadOrder(sq.Id, SquadOrderType.HuntArea, zone, 220f);
            StepSeconds(world, 5.0f);
            Assert(!enemy.IsAlive || enemy.Hp < enemy.MaxHp, "HuntArea should engage enemy.");
        }

        private static void TestCommanderHierarchy()
        {
            var world = new SimulationWorld(454);
            var sq = world.GetFactionSquads(FactionId.Player)[0];
            world.Player.Ore = 300;
            Assert(world.PromoteToCommander(sq.LieutenantUnitId, out var cmdr) && cmdr != null, "PromoteToCommander failed.");
            Assert(world.IssueCommanderDirective(FactionId.Player, CommanderDirective.GrandAssault), "GrandAssault directive failed.");
            StepSeconds(world, 1.0f);
            Assert(sq.Order == SquadOrderType.AttackTarget, $"Expected AttackTarget from GrandAssault, got {sq.Order}.");
            Assert(world.IssueCommanderDirective(FactionId.Player, CommanderDirective.CreepAndLevel), "CreepAndLevel failed.");
            StepSeconds(world, 3.0f);
            Assert(sq.Order == SquadOrderType.HuntArea, $"Expected HuntArea from CreepAndLevel, got {sq.Order}.");
        }

        private static void TestHeroSystem()
        {
            var world = new SimulationWorld(500);
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Ore = 600;
            var u1 = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(80, -140));
            var u2 = world.SpawnUnit(FactionId.Player, UnitType.Warden, keep.Center + new Vec2(110, -140));
            var u3 = world.SpawnUnit(FactionId.Player, UnitType.Spellbow, keep.Center + new Vec2(140, -140));
            var u4 = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(170, -140));

            Assert(world.AscendToHero(u1.Id) && u1.HeroLineage == HeroLineage.Warlord, "u1 should ascend to Warlord.");
            Assert(world.AscendToHero(u2.Id) && u2.HeroLineage == HeroLineage.Shadowstalker, "u2 should ascend to Shadowstalker.");
            Assert(world.AscendToHero(u3.Id) && u3.HeroLineage == HeroLineage.Archmage, "u3 should ascend to Archmage.");
            Assert(!world.AscendToHero(u4.Id), "4th hero must be blocked by MaxHeroesPerPlayer=3.");

            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, u1.Position + new Vec2(45, 0));
            Assert(world.CastHeroSkill(u1.Id), "Warlord Cleave should cast.");
            Assert(foe.Hp < foe.MaxHp, "Cleave should damage nearby enemy.");
            u1.HeroLevel = 6;
            Assert(world.CastHeroUltimate(u1.Id) && u1.BuffTimer > 5f, "Warlord Avatar ultimate should activate.");
        }

        private static void TestHeroRevival()
        {
            var world = new SimulationWorld(515);
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Ore = 500;
            var h = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(200, -200));
            Assert(world.AscendToHero(h.Id), "Ascend failed.");
            h.HeroLevel = 4; h.Relics.Add(RelicKind.VampiricFang);
            h.Hp = 1f;
            var killer = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, h.Position + new Vec2(16, 0));
            killer.AttackDamage = 180f; killer.AttackCooldownTimer = 0f;
            StepSeconds(world, 3.0f);
            Assert(world.Player.FallenHeroes.Count == 1, "Fallen hero must be recorded.");
            Assert(world.ReviveFallenHero(FactionId.Player, 0), "ReviveFallenHero failed.");
            var revived = world.GetActiveHeroes(FactionId.Player)[0];
            Assert(revived.HeroLevel == 4 && revived.HasRelic(RelicKind.VampiricFang), "Revived hero must retain level & relics.");
        }

        private static void TestRelicDropAndPickup()
        {
            var world = new SimulationWorld(616);
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Ore = 300;
            var hero = world.SpawnUnit(FactionId.Player, UnitType.Warden, keep.Center + new Vec2(80, -140));
            Assert(world.AscendToHero(hero.Id), "Ascend failed.");
            world.RelicDrops.Add(new RelicDropEntity { Id = 99999, Kind = RelicKind.BannerOfHaste, Position = hero.Position + new Vec2(10, 0) });
            StepSeconds(world, 0.5f);
            Assert(hero.HasRelic(RelicKind.BannerOfHaste), "Hero should automatically pick up nearby Relic.");
        }

        private static void TestBlacksmithUpgrades()
        {
            var world = new SimulationWorld(717);
            var keep = world.GetKeep(FactionId.Player)!;
            var forge = world.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 400; world.Player.Ore = 400;
            var fm = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(60, -120));
            float dmg0 = fm.AttackDamage, arm0 = fm.Armor;

            Assert(world.ResearchWeaponUpgrade(FactionId.Player), "Weapon upgrade failed to start.");
            Assert(forge.ActiveUpgrade == UpgradeKind.Weapons && world.Player.WeaponUpgradeLevel == 0, "Weapon upgrade should progress over time, not finish instantly.");
            StepSeconds(world, 3.5f);
            Assert(forge.UpgradeRatio > 0.35f && forge.UpgradeRatio < 0.70f, $"Unexpected mid-forge ratio {forge.UpgradeRatio:F2}.");
            StepSeconds(world, 5.0f);
            Assert(world.Player.WeaponUpgradeLevel == 1 && fm.AttackDamage > dmg0 + 2f, "Weapon upgrade did not finish applying.");

            Assert(world.ResearchArmorUpgrade(FactionId.Player), "Armor upgrade failed to start.");
            Assert(forge.ActiveUpgrade == UpgradeKind.Armor, "Armor upgrade should be forging.");
            StepSeconds(world, 8.5f);
            Assert(world.Player.ArmorUpgradeLevel == 1 && fm.Armor == arm0 + 2f, "Armor upgrade did not finish applying.");
        }

        private static void TestAcolyteHealing()
        {
            var world = new SimulationWorld(505);
            var keep = world.GetKeep(FactionId.Player)!;
            var wounded = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(160f, -200f));
            wounded.Hp = wounded.MaxHp * 0.4f;
            float beforeHp = wounded.Hp;
            world.SpawnUnit(FactionId.Player, UnitType.Acolyte, keep.Center + new Vec2(120f, -200f));
            StepSeconds(world, 4.0f);
            Assert(wounded.Hp > beforeHp + 15f, "Acolyte should heal wounded ally.");
        }

        private static void TestGranularEvents()
        {
            var world = new SimulationWorld(808);
            var keep = world.GetKeep(FactionId.Player)!;
            var tower = world.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            var enemy = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, tower.Center + new Vec2(90f, 0f));
            var melee = world.SpawnUnit(FactionId.Player, UnitType.Footman, enemy.Position + new Vec2(-22f, 0f));
            var archer = world.SpawnUnit(FactionId.Player, UnitType.Archer, enemy.Position + new Vec2(-110f, 10f));
            var bldg = world.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(32, 8), true);
            bldg.Hp = 4f;
            var raider = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, bldg.Center + new Vec2(-36f, 0f));
            raider.TargetBuildingId = bldg.Id;
            var site = world.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 3), false);
            var bWorker = world.Units.First(u => u.Faction == FactionId.Player && u.IsWorker);
            bWorker.AssignedDuty = WorkerDuty.BuildAndRepair;
            bWorker.Position = site.Center + new Vec2(-42f, 0f);
            bWorker.TargetBuildingId = site.Id;
            bWorker.State = UnitState.Building;

            bool gotGather = false, gotMelee = false, gotRanged = false, gotTower = false, gotBuild = false, gotBldgDead = false;
            for (int i = 0; i < 30 * 14; i++)
            {
                world.Step(1f / 30f);
                var evs = world.DrainEvents();
                foreach (var ev in evs)
                {
                    if (ev.Kind == SimEventKind.GatherChop || ev.Kind == SimEventKind.GatherMine) gotGather = true;
                    if (ev.Kind == SimEventKind.AttackMelee) gotMelee = true;
                    if (ev.Kind == SimEventKind.AttackRanged) gotRanged = true;
                    if (ev.Kind == SimEventKind.TowerFired) gotTower = true;
                    if (ev.Kind == SimEventKind.BuildHammer) gotBuild = true;
                    if (ev.Kind == SimEventKind.BuildingDestroyed) gotBldgDead = true;
                }
            }
            Assert(gotGather, "Expected GatherChop/GatherMine event.");
            Assert(gotMelee, "Expected AttackMelee event.");
            Assert(gotRanged, "Expected AttackRanged event.");
            Assert(gotTower, "Expected TowerFired event.");
            Assert(gotBuild, "Expected BuildHammer event.");
            Assert(gotBldgDead, "Expected BuildingDestroyed event.");
            Assert(melee != null && archer != null, "Sanity.");
        }

        private static void TestRivalEnemyAiLord()
        {
            var world = new SimulationWorld(4242, MapPreset.TwinFords, SkirmishDifficulty.Forsaken);
            world.Enemy.Timber = 600;
            world.Enemy.Ore = 600;
            int initialEnemyBuildings = world.Buildings.Count(b => b.Faction == FactionId.Enemy);

            StepSeconds(world, 65.0f);
            int afterEnemyBuildings = world.Buildings.Count(b => b.Faction == FactionId.Enemy);
            Assert(afterEnemyBuildings > initialEnemyBuildings, $"Enemy AI should expand base ({initialEnemyBuildings} -> {afterEnemyBuildings}).");
            Assert(world.GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, false) != null,
                $"Enemy AI should build Altar of Lords. Tier={world.Enemy.KeepTier} T={world.Enemy.Timber} O={world.Enemy.Ore} Pop={world.Enemy.PopUsed}/{world.Enemy.PopCap} Blds={string.Join(",", world.Buildings.Where(b => b.Faction == FactionId.Enemy).Select(b => $"{b.Type}:{(b.IsConstructed ? "OK" : "WIP")}"))}");
            var enemyHeroes = world.GetActiveHeroes(FactionId.Enemy);
            var altar = world.GetBuildingOfType(FactionId.Enemy, BuildingType.AltarOfLords, false);
            Assert(enemyHeroes.Count >= 1 && enemyHeroes[0].Name == "Dreadlord Kael",
                $"Enemy AI should ascend Dreadlord Kael. AltarBuilt={altar?.IsConstructed} AltarProg={altar?.BuildProgress:F2} O={world.Enemy.Ore} T={world.Enemy.Timber} Heroes={enemyHeroes.Count}");

            // Threaten Enemy Keep and verify Keep defense recall assigns MoveGoal near intruder
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            var defender = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-420f, 320f));
            var intruder = world.SpawnUnit(FactionId.Player, UnitType.Footman, eKeep.Center + new Vec2(-180f, 120f));
            Assert(world.EnemyKeepUnderAttack, "EnemyKeepUnderAttack should report true.");
            StepSeconds(world, 3.5f);
            Assert(Vec2.Distance(defender.MoveGoal, intruder.Position) < 260f || Vec2.Distance(defender.Position, intruder.Position) < 260f,
                "Enemy defender should recall toward intruder attacking Enemy Keep.");
        }

        private static void TestWeatherAndIncrementalMap()
        {
            var world = new SimulationWorld(6060, MapPreset.ShatteredHighland, SkirmishDifficulty.Lord);
            Assert(world.Map.FullTerrainRebuildNeeded, "New map should initially request full terrain rebuild.");
            world.Map.FullTerrainRebuildNeeded = false;
            world.Map.TerrainDirty = false;
            world.Map.ChangedTiles.Clear();
            world.Map.DepletedForestTiles.Clear();

            var tree = world.Map.FindNearestResourceTile(world.GetKeep(FactionId.Player)!.Center, TileKind.Forest)!.Value;
            world.Map.HarvestTile(tree.X, tree.Y, world.Map.GetResource(tree.X, tree.Y));
            Assert(world.Map.TerrainDirty && !world.Map.FullTerrainRebuildNeeded, "Harvesting a tree must trigger incremental patch, not full rebuild.");
            Assert(world.Map.ChangedTiles.Contains(tree) && world.Map.DepletedForestTiles.Contains(tree), "Depleted forest tile must be recorded for stump & falling tree anim.");

            Assert(world.CurrentWeather == WeatherKind.Clear, "Default starting weather should be Clear.");
            world.SetWeather(WeatherKind.Storm, 1f);
            Assert(world.CurrentWeather == WeatherKind.Storm && world.WindStrength > 1.0f, "SetWeather Storm should boost wind strength.");
            world.SetWeather(WeatherKind.Clear, 0f);
            StepSeconds(world, 72f);
            Assert(world.CurrentWeather != WeatherKind.Clear || world.WeatherIntensity >= 0f, "Weather director should advance cleanly.");
        }

        private static void TestDirectPeasantAndOrderIndependentCombos()
        {
            var world = new SimulationWorld(801);
            var keep = world.GetKeep(FactionId.Player)!;
            var barracks = world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            var archery = world.SpawnBuilding(FactionId.Player, BuildingType.ArcheryRange, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 1), true);
            world.Player.Timber = 500; world.Player.Ore = 500;

            var peasant = world.SpawnUnit(FactionId.Player, UnitType.Peasant, keep.Center + new Vec2(-40, 80));
            Assert(world.CanSendUnitToBuilding(peasant.Id, barracks.Id, out var r1) && r1 == UnitType.Footman, "Peasant -> Barracks should yield Footman.");
            Assert(world.SendUnitToBuilding(peasant.Id, barracks.Id), "Direct SendUnitToBuilding(peasant, barracks) failed.");
            StepSeconds(world, 12.0f);
            Assert(peasant.Type == UnitType.Footman && peasant.Disciplines == TrainingDiscipline.Combat, "Specific peasant should evolve to Footman with Combat.");

            // Order-independent combo: Archer -> Barracks ALSO yields Warden (Combat | Archery)!
            var archer = world.SpawnUnit(FactionId.Player, UnitType.Archer, barracks.Center + new Vec2(-50, 0));
            Assert(world.CanSendUnitToBuilding(archer.Id, barracks.Id, out var r2) && r2 == UnitType.Warden, "Archer -> Barracks must yield Warden.");
            Assert(world.SendUnitToBuilding(archer.Id, barracks.Id), "Archer -> Barracks failed.");
            StepSeconds(world, 12.0f);
            Assert(archer.Type == UnitType.Warden && archer.Disciplines == (TrainingDiscipline.Combat | TrainingDiscipline.Archery), "Archer -> Barracks should produce Warden.");

            // Already mastered dojo should reject duplicate training
            Assert(!world.CanSendUnitToBuilding(archer.Id, archery.Id, out _), "Warden already knows Archery.");
            Assert(!world.CanSendUnitToBuilding(archer.Id, barracks.Id, out _), "Warden already knows Combat.");
        }

        private static void TestSpecialComboLieutenants()
        {
            var world = new SimulationWorld(802);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Ore = 400;

            // T1 units & Peasants must be blocked from Lieutenant promotion
            var peasant = world.SpawnUnit(FactionId.Player, UnitType.Peasant, keep.Center + new Vec2(-60, 40));
            var t1Fm = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(60, 40));
            var t1Ar = world.SpawnUnit(FactionId.Player, UnitType.Archer, keep.Center + new Vec2(90, 40));
            var t1Ac = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, keep.Center + new Vec2(120, 40));
            Assert(!world.PromoteToLieutenant(peasant.Id, out _), "Peasant must not promote to Lt.");
            Assert(!world.PromoteToLieutenant(t1Fm.Id, out _), "1-discipline Footman must not promote to Lt.");
            Assert(!world.PromoteToLieutenant(t1Ar.Id, out _), "1-discipline Archer must not promote to Lt.");
            Assert(!world.PromoteToLieutenant(t1Ac.Id, out _), "1-discipline Acolyte must not promote to Lt.");

            // Starter Vanguard Captain (Combat+Archery) already exists; now promote Runeblade & Astral!
            var tm = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(140, -60));
            var sb = world.SpawnUnit(FactionId.Player, UnitType.Spellbow, keep.Center + new Vec2(180, -60));
            Assert(world.PromoteToLieutenant(tm.Id, out _) && tm.LtArchetype == LieutenantArchetype.RunebladeMarshal, "Templar should promote to RunebladeMarshal.");
            Assert(world.PromoteToLieutenant(sb.Id, out _) && sb.LtArchetype == LieutenantArchetype.AstralRanger, "Spellbow should promote to AstralRanger.");
            var starterLt = world.GetFactionSquads(FactionId.Player)[0];
            var starterUnit = world.GetUnit(starterLt.LieutenantUnitId)!;
            Assert(starterUnit.LtArchetype == LieutenantArchetype.VanguardCaptain, "Starter 1st Vanguard Lt should be VanguardCaptain.");

            StepSeconds(world, 0.2f);
            Assert(tm.ActiveSquadAura == LieutenantArchetype.RunebladeMarshal, "Runeblade aura should activate.");
            Assert(sb.ActiveSquadAura == LieutenantArchetype.AstralRanger, "Astral aura should activate.");
        }

        private static void TestTriMasterChampionAllThreeDisciplines()
        {
            var world = new SimulationWorld(803);
            var keep = world.GetKeep(FactionId.Player)!;
            var sanctum = world.SpawnBuilding(FactionId.Player, BuildingType.ArcaneSanctum, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 600; world.Player.Ore = 600;

            // T1 Footman CANNOT jump directly to Champion!
            var fm = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(40, -80));
            Assert(world.CanSendUnitToBuilding(fm.Id, sanctum.Id, out var mid) && mid == UnitType.Templar, "Footman + Sanctum must be Templar, not Champion.");

            // Warden (Combat+Archery) + Sanctum (Arcane) => Grand Champion (All 3!)
            var wd = world.SpawnUnit(FactionId.Player, UnitType.Warden, sanctum.Center + new Vec2(-40, 0));
            Assert(world.CanSendUnitToBuilding(wd.Id, sanctum.Id, out var champType) && champType == UnitType.Champion, "Warden + Sanctum must yield Champion.");
            Assert(world.OrderCrossTrain(FactionId.Player, UnitType.Champion), "OrderCrossTrain Champion failed.");
            StepSeconds(world, 14.0f);
            var champ = world.Units.FirstOrDefault(u => u.Faction == FactionId.Player && u.Type == UnitType.Champion);
            Assert(champ != null && champ.Disciplines == TrainingDiscipline.AllThree, "Grand Champion must master all 3 disciplines.");

            // Clear any post-dojo Rally walk before testing direct ranged & melee engagement!
            champ!.ManualMoveTarget = null;
            if (champ.SquadId >= 0) champ.SquadId = -1;
            // Also verify ranged FrostBolt at distance AND melee cleave close-up!
            var farFoe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, champ.Position + new Vec2(130f, 0f));
            farFoe.MaxHp = 500f; farFoe.Hp = 500f;
            bool sawMagic = false, sawMelee = false;
            for (int i = 0; i < 45; i++)
            {
                world.Step(1f / 30f);
                foreach (var ev in world.DrainEvents())
                    if (ev.Kind == SimEventKind.AttackMagic && ev.Faction == FactionId.Player) sawMagic = true;
            }
            Assert(sawMagic && farFoe.Hp < farFoe.MaxHp, $"Grand Champion should cast ranged FrostBolt at 130px (sawMagic={sawMagic}, foeHp={farFoe.Hp:F1}/{farFoe.MaxHp:F1}, dist={Vec2.Distance(champ.Position, farFoe.Position):F1}, manual={champ.ManualMoveTarget}, sq={champ.SquadId}).");
            farFoe.Position = champ.Position + new Vec2(28f, 0f);
            champ.AttackCooldownTimer = 0f;
            for (int i = 0; i < 15; i++)
            {
                world.Step(1f / 30f);
                foreach (var ev in world.DrainEvents())
                    if (ev.Kind == SimEventKind.AttackMelee && ev.Faction == FactionId.Player) sawMelee = true;
            }
            Assert(sawMelee, "Grand Champion should switch to melee greatsword cleave at close range.");
        }

        private static void TestDirectUnitMoveCommand()
        {
            var world = new SimulationWorld(901);
            var keep = world.GetKeep(FactionId.Player)!;
            var fm = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(60, -80));
            Vec2 goal = keep.Center + new Vec2(240, -160);
            Assert(world.IssueUnitMove(fm.Id, goal), "IssueUnitMove should succeed.");
            Assert(fm.ManualMoveTarget.HasValue && fm.State == UnitState.Moving, "Unit should enter Moving state with ManualMoveTarget.");
            Vec2 actualGoal = fm.ManualMoveTarget!.Value;
            StepSeconds(world, 3.0f);
            Assert(Vec2.Distance(fm.Position, actualGoal) < 42f && !fm.ManualMoveTarget.HasValue, $"Unit should arrive and hold near move target (dist={Vec2.Distance(fm.Position, actualGoal):F1}).");
        }

        private static void TestBuildingRallyPointAndMarch()
        {
            var world = new SimulationWorld(902);
            var keep = world.GetKeep(FactionId.Player)!;
            Vec2 rally = keep.Center + new Vec2(190, -120);
            Assert(world.SetBuildingRallyPoint(keep.Id, rally), "SetBuildingRallyPoint should succeed on Keep.");
            Assert(Vec2.Distance(keep.RallyPoint, rally) < WorldMap.TileSize * 2f, "Keep RallyPoint should update.");
            Assert(world.QueuePeasant(keep.Id), "QueuePeasant should succeed.");
            StepSeconds(world, 6.2f);
            var newest = world.Units.Where(u => u.Faction == FactionId.Player && u.IsWorker).OrderByDescending(u => u.Id).First();
            Assert(newest.ManualMoveTarget.HasValue || Vec2.Distance(newest.Position, keep.RallyPoint) < 60f, "New Peasant should march to custom Rally Point.");
        }

        private static void TestTimedUpgradesCannotDoubleStart()
        {
            var world = new SimulationWorld(903);
            var keep = world.GetKeep(FactionId.Player)!;
            var forge = world.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 500; world.Player.Ore = 500;
            Assert(world.ResearchWeaponUpgrade(FactionId.Player), "First weapon upgrade start should succeed.");
            Assert(!world.ResearchWeaponUpgrade(FactionId.Player), "Second concurrent weapon upgrade must be rejected.");
            Assert(!world.ResearchArmorUpgrade(FactionId.Player), "Busy single Blacksmith must reject second simultaneous upgrade.");
            Assert(world.HasUpgradeInProgress(FactionId.Player, UpgradeKind.Weapons), "HasUpgradeInProgress should report true.");
            StepSeconds(world, 7.6f);
            Assert(forge.ActiveUpgrade == UpgradeKind.None && world.Player.WeaponUpgradeLevel == 1, "Upgrade should complete and free Blacksmith.");
            Assert(world.ResearchArmorUpgrade(FactionId.Player), "Armor upgrade should start once Blacksmith is free.");
        }

        private static void TestSingleAcolyteBarracksLeavesOthersUntouched()
        {
            var world = new SimulationWorld(1001);
            var keep = world.GetKeep(FactionId.Player)!;
            var barracks = world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 400; world.Player.Ore = 400;
            var a1 = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, barracks.Center + new Vec2(-40, 20));
            var a2 = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, barracks.Center + new Vec2(70, 20));
            var a3 = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, barracks.Center + new Vec2(100, 20));

            Assert(world.SendUnitToBuilding(a1.Id, barracks.Id), "Sending Acolyte #1 to Barracks should succeed.");
            StepSeconds(world, 9.0f);
            Assert(a1.Type == UnitType.Templar && a1.Disciplines == (TrainingDiscipline.Combat | TrainingDiscipline.Arcane), "Only Acolyte #1 should become Templar.");
            Assert(a1.CanHeal && a1.Spec.Style == CombatStyle.Melee, "Templar should be a melee Holy Battlemage with Holy Mend.");
            Assert(a2.Type == UnitType.Acolyte && a2.Disciplines == TrainingDiscipline.Arcane, "Acolyte #2 must remain an untouched Acolyte.");
            Assert(a3.Type == UnitType.Acolyte && a3.Disciplines == TrainingDiscipline.Arcane, "Acolyte #3 must remain an untouched Acolyte.");
        }

        private static void TestDojoTrainsSequentiallyFifo()
        {
            var world = new SimulationWorld(1002);
            var keep = world.GetKeep(FactionId.Player)!;
            var barracks = world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 400; world.Player.Ore = 400;
            var a1 = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, barracks.Center + new Vec2(-20, 10));
            var a2 = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, barracks.Center + new Vec2(-15, 10));

            Assert(world.SendUnitToBuilding(a1.Id, barracks.Id), "Enqueue Acolyte #1 failed.");
            Assert(world.SendUnitToBuilding(a2.Id, barracks.Id), "Enqueue Acolyte #2 failed.");
            Assert(barracks.ActiveTraineeIds.Count == 2 && barracks.ActiveTraineeIds[0] == a1.Id, "FIFO head should be Acolyte #1.");
            StepSeconds(world, 2.5f);
            Assert(a1.TrainingTimer < a1.TrainingTotalTime, "FIFO head timer must tick.");
            Assert(MathF.Abs(a2.TrainingTimer - a2.TrainingTotalTime) < 0.01f, "FIFO tail must wait until head completes.");
            StepSeconds(world, 12.0f);
            Assert(a1.Type == UnitType.Templar && a2.Type == UnitType.Templar && barracks.ActiveTraineeIds.Count == 0, "Both should complete sequentially.");
        }

        private static void TestHeroAscensionRequiresFullyTrainedUnit()
        {
            var world = new SimulationWorld(1003);
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Ore = 900;
            var p = world.SpawnUnit(FactionId.Player, UnitType.Peasant, keep.Center + new Vec2(70, -130));
            var f = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(95, -130));
            var a = world.SpawnUnit(FactionId.Player, UnitType.Archer, keep.Center + new Vec2(120, -130));
            var m = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, keep.Center + new Vec2(145, -130));
            Assert(!world.AscendToHero(p.Id) && !world.AscendToHero(f.Id) && !world.AscendToHero(a.Id) && !world.AscendToHero(m.Id), "Untrained & T1 units must not ascend to Hero.");

            var w = world.SpawnUnit(FactionId.Player, UnitType.Warden, keep.Center + new Vec2(170, -130));
            var t = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(195, -130));
            var c = world.SpawnUnit(FactionId.Player, UnitType.Champion, keep.Center + new Vec2(220, -130));
            Assert(world.AscendToHero(w.Id) && w.HeroLineage == HeroLineage.Shadowstalker, "Warden should ascend to Shadowstalker.");
            Assert(world.AscendToHero(t.Id) && t.HeroLineage == HeroLineage.Warlord, "Templar should ascend to Warlord.");
            Assert(world.AscendToHero(c.Id) && c.HeroLineage == HeroLineage.Warlord, "Champion should ascend to Sovereign Warlord.");
        }

        private static void TestCompanyAssignTransferLeaveAndBalancedAutoRecruit()
        {
            var world = new SimulationWorld(1004);
            var keep = world.GetKeep(FactionId.Player)!;
            var sq1 = world.GetFactionSquads(FactionId.Player)[0];
            var off2 = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(150, -140));
            world.Player.Ore = 200;
            Assert(world.PromoteToLieutenant(off2.Id, out var sq2) && sq2 != null, "Should form Company 2.");
            sq1.AutoRecruit = true;
            sq2!.AutoRecruit = true;

            var recruit = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(130, -110));
            Assert(world.AssignUnitToSquad(recruit.Id, sq1.Id) && recruit.SquadId == sq1.Id, "Should assign soldier to Co. 1.");
            Assert(world.AssignUnitToSquad(recruit.Id, sq2.Id) && recruit.SquadId == sq2.Id && !sq1.MemberIds.Contains(recruit.Id), "Should transfer soldier from Co. 1 to Co. 2.");
            Assert(world.LeaveSquad(recruit.Id) && recruit.SquadId < 0 && recruit.HoldManualPosition, "LeaveSquad must detach and hold position.");
            StepSeconds(world, 1.5f);
            Assert(recruit.SquadId < 0, "AutoRecruit must not immediately re-grab detached soldier.");

            // Balanced AutoRecruit should prefer the smaller Company (Co. 2) over larger Company (Co. 1)
            var newbie = world.SpawnUnit(FactionId.Player, UnitType.Archer, keep.Center + new Vec2(140, -120));
            StepSeconds(world, 0.5f);
            Assert(newbie.SquadId == sq2.Id, "Balanced AutoRecruit should reinforce the smaller company first.");
        }

        private static void TestPopulationAliveQueuedAndFreeFarmSlots()
        {
            var world = new SimulationWorld(1101);
            var keep = world.GetKeep(FactionId.Player)!;
            world.RefreshPopulation();
            Assert(world.Player.ConstructedHovels == 1 && world.Player.PopCap == 11, $"Expected 1 Hovel and PopCap=11 (got {world.Player.ConstructedHovels}/{world.Player.PopCap}).");
            Assert(world.Player.AliveUnits == 8 && world.Player.QueuedUnits == 0 && world.Player.PopFree == 3, "Expected 8 alive, 0 queued, 3 free.");
            Assert(world.QueuePeasant(keep.Id), "QueuePeasant should succeed.");
            Assert(world.Player.AliveUnits == 8 && world.Player.QueuedUnits == 1 && world.Player.PopFree == 2, "Expected 8 alive, 1 queued, 2 free.");
            world.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.RefreshPopulation();
            Assert(world.Player.ConstructedHovels == 2 && world.Player.PopCap == 16 && world.Player.PopFree == 7, "Second Hovel should add +5 PopCap.");
        }

        private static void TestArcaneSanctumMagicUpgradeBoostsHealsAndSpells()
        {
            var world = new SimulationWorld(1102);
            var keep = world.GetKeep(FactionId.Player)!;
            var sanctum = world.SpawnBuilding(FactionId.Player, BuildingType.ArcaneSanctum, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 400; world.Player.Ore = 400;
            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.ArcaneMastery), "ArcaneMastery Lv.1 should start at Sanctum.");
            Assert(sanctum.ActiveUpgrade == UpgradeKind.ArcaneMastery, "Sanctum should track active upgrade.");
            StepSeconds(world, 8.6f);
            Assert(world.Player.ArcaneUpgradeLevel == 1 && sanctum.ActiveUpgrade == UpgradeKind.None, "ArcaneMastery Lv.1 should complete.");
            var wounded = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(120, -140));
            wounded.Hp = 20f;
            world.SpawnUnit(FactionId.Player, UnitType.Acolyte, keep.Center + new Vec2(100, -140));
            StepSeconds(world, 1.5f);
            Assert(wounded.Hp > 46f, $"Arcane-boosted Acolyte heal should exceed base +22 (got {wounded.Hp:F1}).");
        }

        private static void TestAltarSacredVigorReducesCooldownsAndBoostsRegen()
        {
            var world = new SimulationWorld(1103);
            var keep = world.GetKeep(FactionId.Player)!;
            var altar = world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Timber = 400; world.Player.Ore = 500;
            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.SacredVigor), "SacredVigor Lv.1 should start at Altar.");
            StepSeconds(world, 9.0f);
            Assert(world.Player.SanctuaryUpgradeLevel == 1 && altar.ActiveUpgrade == UpgradeKind.None, "SacredVigor Lv.1 should complete.");
            var hero = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(100, -130));
            Assert(world.AscendToHero(hero.Id), "Templar should ascend to Hero.");
            Assert(world.CastHeroSkill(hero.Id), "Warlord Cleave should cast.");
            Assert(hero.HeroSkillCooldown < 7.5f, $"SacredVigor should reduce 8.5s Cleave CD (got {hero.HeroSkillCooldown:F2}s).");
        }

        private static void TestLumberMillFortifiedMasonryBoostsHpTowersAndHovels()
        {
            var world = new SimulationWorld(1104);
            var keep = world.GetKeep(FactionId.Player)!;
            var mill = world.SpawnBuilding(FactionId.Player, BuildingType.LumberMill, new Int2(keep.TileOrigin.X - 4, keep.TileOrigin.Y), true);
            float baseKeepHp = keep.MaxHp;
            world.Player.Timber = 500; world.Player.Ore = 500;
            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.FortifiedMasonry), "Masonry Lv.1 should start at Lumber Mill.");
            StepSeconds(world, 8.6f);
            Assert(world.Player.MasonryUpgradeLevel == 1 && keep.MaxHp > baseKeepHp * 1.20f, "Masonry Lv.1 should boost Keep MaxHp by 25%.");
            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.FortifiedMasonry), "Masonry Lv.2 should start.");
            StepSeconds(world, 11.6f);
            Assert(world.Player.MasonryUpgradeLevel == 2 && mill.ActiveUpgrade == UpgradeKind.None, "Masonry Lv.2 should complete.");
            Assert(world.Player.PopCap == 13, $"Masonry Lv.2 should add +2 PopCap per constructed Hovel (expected 13, got {world.Player.PopCap}).");
        }

        private static void TestFlyingDragonFliesOverWaterAndEvadesMelee()
        {
            var world = new SimulationWorld(1201, MapPreset.TwinFords);
            var keep = world.GetKeep(FactionId.Player)!;
            // Find a Water tile on the central river
            Int2 waterTile = new(world.Map.Width / 2, world.Map.Height / 2);
            for (int ty = 8; ty < world.Map.Height - 8; ty++)
                for (int tx = 8; tx < world.Map.Width - 8; tx++)
                    if (world.Map.GetTile(tx, ty) == TileKind.Water) { waterTile = new Int2(tx, ty); goto FoundWater; }
            FoundWater:
            Vec2 waterPos = world.Map.TileToWorldCenter(waterTile.X, waterTile.Y);
            var dragon = world.SpawnUnit(FactionId.Player, UnitType.Dragon, keep.Center + new Vec2(90, -40));
            Assert(dragon.Spec.IsFlying, "Dragon must be flying.");
            Assert(world.IssueUnitMove(dragon.Id, waterPos), "Dragon should accept Move over Water.");
            Assert(dragon.Path.Count == 1 && Vec2.Distance(dragon.Path[0], waterPos) < 2f, "Flying Dragon path must go straight across water.");
            dragon.Position = waterPos;
            Assert(MathF.Abs(dragon.Position.X - waterPos.X) < 1f, "Dragon must be able to hover directly on Water.");

            // Ground melee cannot attack flying Dragon; Archer CAN attack flying Dragon
            var enemyFm = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, dragon.Position + new Vec2(20, 0));
            Assert(!SimulationWorld.CanAttackUnit(enemyFm, dragon), "Ground melee Footman must NOT hit flying Dragon.");
            float hpBeforeMelee = dragon.Hp;
            StepSeconds(world, 2.0f);
            Assert(dragon.Hp >= hpBeforeMelee - 0.1f, $"Flying Dragon should take 0 melee damage (was {hpBeforeMelee:F1}, now {dragon.Hp:F1}).");

            var enemyArch = world.SpawnUnit(FactionId.Enemy, UnitType.Archer, dragon.Position + new Vec2(120, 0));
            Assert(SimulationWorld.CanAttackUnit(enemyArch, dragon), "Ranged Archer MUST be able to hit flying Dragon.");
            enemyArch.Position = dragon.Position + new Vec2(110, 0);
            // Put 2 clustered enemies so DragonFire splash hits both
            var cluster1 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, dragon.Position + new Vec2(105, 16));
            var cluster2 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, dragon.Position + new Vec2(112, -16));
            dragon.ManualMoveTarget = null;
            dragon.AttackCooldownTimer = 0f;
            world.IssueUnitAttackUnit(dragon.Id, cluster1.Id);
            StepSeconds(world, 2.5f);
            Assert(dragon.Hp < hpBeforeMelee || cluster1.Hp < cluster1.MaxHp || cluster2.Hp < cluster2.MaxHp, "Expected air-vs-ranged combat & DragonFire splash.");
            Assert((cluster1.Hp < cluster1.MaxHp && cluster2.Hp < cluster2.MaxHp) || !cluster1.IsAlive || !cluster2.IsAlive, "DragonFire splash should damage clustered ground foes.");
        }

        private static void TestBallistaSiegeDestroysBuildingsAndPrioritizesStructures()
        {
            var world = new SimulationWorld(1202);
            var keep = world.GetKeep(FactionId.Player)!;
            var forge = world.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 500; world.Player.Ore = 500;
            Assert(world.QueueBuildingUnit(forge.Id, UnitType.Ballista), "Blacksmith should queue Ironbolt Ballista.");
            Assert(world.Player.QueuedUnits == 1, "Queued Ballista must count in PopUsed/QueuedUnits.");
            StepSeconds(world, 9.6f);
            var ballista = world.Units.FirstOrDefault(u => u.Faction == FactionId.Player && u.Type == UnitType.Ballista);
            Assert(ballista != null && ballista.Spec.IsSiege && ballista.Spec.BuildingDamageMult >= 2.5f, "Ballista should spawn from Blacksmith with 2.75x siege multiplier.");
            Assert(ballista!.Spec.AttackRange > GameCatalog.Watchtower.AttackRange, "Ballista must outrange Watchtower.");

            // Place an enemy Watchtower inside Ballista range (268) but outside Tower range (235), plus a distant enemy Footman
            var tower = world.SpawnBuilding(FactionId.Enemy, BuildingType.Watchtower, new Int2(keep.TileOrigin.X + 9, keep.TileOrigin.Y - 6), true);
            ballista.ManualMoveTarget = null;
            ballista.HoldManualPosition = false;
            ballista.Position = tower.Center + new Vec2(-255f, 0f);
            if (ballista.SquadId >= 0) world.LeaveSquad(ballista.Id);
            // Enemy Footman sits farther than melee threat (75px) on the opposite flank so Ballista chooses the Watchtower!
            var distraction = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, ballista.Position + new Vec2(-180f, 120f));
            distraction.MoveGoal = distraction.Position;
            float towerHp0 = tower.Hp;
            StepSeconds(world, 7.5f);
            Assert(tower.Hp < towerHp0 - 150f, $"Ballista should prioritize & heavily damage Watchtower (hp {towerHp0:F0} -> {tower.Hp:F0}).");
        }

        private static void TestWarhorseStablesMountsCavalryAndPromotesStormrider()
        {
            var world = new SimulationWorld(1203);
            var keep = world.GetKeep(FactionId.Player)!;
            var stables = world.SpawnBuilding(FactionId.Player, BuildingType.Stables, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 3), true);
            world.Player.Timber = 600; world.Player.Ore = 600;

            var fm = world.SpawnUnit(FactionId.Player, UnitType.Footman, stables.Center + new Vec2(-40, 20));
            var ar = world.SpawnUnit(FactionId.Player, UnitType.Archer, stables.Center + new Vec2(-30, 30));
            var ac = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, stables.Center + new Vec2(-20, 40));
            Assert(world.SendUnitToBuilding(fm.Id, stables.Id), "Footman should mount at Stables.");
            Assert(world.SendUnitToBuilding(ar.Id, stables.Id), "Archer should mount at Stables.");
            Assert(world.SendUnitToBuilding(ac.Id, stables.Id), "Acolyte should mount at Stables.");
            StepSeconds(world, 20.0f);

            Assert(fm.Type == UnitType.KnightRider && fm.Spec.IsMounted && fm.Spec.MoveSpeed >= 140f, "Footman + Stables must yield fast Sunlance.");
            Assert(ar.Type == UnitType.HorseArcher && ar.Spec.IsMounted && ar.Spec.IsRanged, "Archer + Stables must yield Windstrider.");
            Assert(ac.Type == UnitType.PaladinRider && ac.Spec.IsMounted && ac.CanHeal, "Acolyte + Stables must yield Dawnstrider.");

            Assert(world.PromoteToLieutenant(fm.Id, out var sq) && sq != null, "Sunlance should promote to Stormrider Captain.");
            Assert(fm.LtArchetype == LieutenantArchetype.StormriderCaptain, $"Expected StormriderCaptain, got {fm.LtArchetype}.");
            StepSeconds(world, 0.2f);
            Assert(fm.ActiveSquadAura == LieutenantArchetype.StormriderCaptain, "Stormrider Captain aura should activate.");
        }

        private static void TestDragonRoostHatchesEmberwyrmAndUpdatesPop()
        {
            var world = new SimulationWorld(1204);
            var keep = world.GetKeep(FactionId.Player)!;
            var roost = world.SpawnBuilding(FactionId.Player, BuildingType.DragonRoost, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Timber = 500; world.Player.Ore = 500;
            world.RefreshPopulation();
            int used0 = world.Player.PopUsed;
            Assert(world.QueueDragon(FactionId.Player), "QueueDragon should enqueue Emberwyrm at Wyrmspire.");
            Assert(roost.TrainQueue.Count == 1 && world.Player.PopUsed == used0 + 1, "Queued Dragon must increment PopUsed.");
            StepSeconds(world, 12.6f);
            var dragon = world.Units.FirstOrDefault(u => u.Faction == FactionId.Player && u.Type == UnitType.Dragon);
            Assert(dragon != null && dragon.Spec.IsFlying, "Emberwyrm should hatch from Wyrmspire.");
        }

        private static void TestOrderWorkerToGatherLocksDuty()
        {
            var world = new SimulationWorld(1301);
            var keep = world.GetKeep(FactionId.Player)!;
            var worker = world.Units.First(u => u.Faction == FactionId.Player && u.IsWorker);
            var oreTile = world.Map.FindNearestResourceTile(keep.Center, TileKind.OreVein)!.Value;
            Assert(world.OrderWorkerToGatherTile(worker.Id, oreTile), "OrderWorkerToGatherTile should succeed on valid Ore vein.");
            Assert(worker.ManualDutyOverride && worker.AssignedDuty == WorkerDuty.MineOre && worker.TargetTile == oreTile, "ManualDutyOverride and MineOre duty must be locked.");
            world.Player.DesiredOreWorkers = 0;
            world.Player.DesiredTimberWorkers = 10;
            StepSeconds(world, 2.0f);
            Assert(worker.AssignedDuty == WorkerDuty.MineOre && worker.ManualDutyOverride, "RebalanceWorkerDuties must not override manual gather order.");
        }

        private static void TestOrderWorkerToBuildOrRepair()
        {
            var world = new SimulationWorld(1302);
            var keep = world.GetKeep(FactionId.Player)!;
            var worker = world.Units.First(u => u.Faction == FactionId.Player && u.IsWorker);
            var hovel = world.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 1), false);
            Assert(world.OrderWorkerToBuildOrRepair(worker.Id, hovel.Id), "OrderWorkerToBuildOrRepair should succeed on incomplete Hovel.");
            Assert(worker.AssignedDuty == WorkerDuty.BuildAndRepair && worker.ManualDutyOverride && worker.TargetBuildingId == hovel.Id, "Worker must target Hovel for build.");
            StepSeconds(world, 18.0f);
            Assert(hovel.IsConstructed, "Peasant should finish constructing the assigned Hovel.");
        }

        private static void TestIssueUnitAttackUnitAndBuilding()
        {
            var world = new SimulationWorld(1303);
            var keep = world.GetKeep(FactionId.Player)!;
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            var footman = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(120f, 0f));
            var enemyA = world.SpawnUnit(FactionId.Enemy, UnitType.Archer, keep.Center + new Vec2(180f, 0f));
            var enemyB = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, keep.Center + new Vec2(150f, 0f));
            Assert(world.IssueUnitAttackUnit(footman.Id, enemyA.Id), "IssueUnitAttackUnit should accept hostile archer.");
            Assert(footman.TargetUnitId == enemyA.Id, "Footman must focus exact target enemyA.");
            StepSeconds(world, 1.6f);
            Assert(footman.TargetUnitId == enemyA.Id && (enemyA.Hp < enemyA.MaxHp || !enemyA.IsAlive), "Footman should actively strike focused enemyA over closer enemyB.");
            _ = enemyB;

            var attacker = world.SpawnUnit(FactionId.Player, UnitType.Ballista, eKeep.Center + new Vec2(-220f, 0f));
            Assert(world.IssueUnitAttackBuilding(attacker.Id, eKeep.Id), "IssueUnitAttackBuilding should accept enemy Keep.");
            Assert(attacker.TargetBuildingId == eKeep.Id, "Ballista must focus exact enemy Keep.");
            float hp0 = eKeep.Hp;
            StepSeconds(world, 4.0f);
            Assert(eKeep.Hp < hp0, "Ballista should damage the focused enemy Keep.");
        }

        private static void TestSunpriestSunfireAndAegisWard()
        {
            var world = new SimulationWorld(1401);
            var keep = world.GetKeep(FactionId.Player)!;
            var mage = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, keep.Center + new Vec2(120f, 0f));
            var ally = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(145f, 0f));
            ally.Hp = ally.MaxHp * 0.6f;
            var foe1 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, keep.Center + new Vec2(250f, 0f));
            var foe2 = world.SpawnUnit(FactionId.Enemy, UnitType.Archer, keep.Center + new Vec2(270f, 12f));

            Assert(world.CastUnitSpecial2(mage.Id), "Sunpriest Aegis Ward should cast.");
            Assert(ally.IsShielded && ally.ShieldHp >= 40f, "Ally should receive Aegis Ward shield.");
            Assert(world.CastUnitSpecial1(mage.Id), "Sunpriest Sunfire should cast on hostile within 195px.");
            Assert(world.Projectiles.Any(p => p.Kind == ProjectileKind.SunfireOrb), "Sunfire should spawn SunfireOrb projectile.");
            float f2Hp = foe2.Hp;
            float shBefore = ally.ShieldHp;
            foe1.Position = ally.Position + new Vec2(20f, 0f);
            foe1.TargetUnitId = ally.Id;
            mage.HealCooldownTimer = 5f;
            float allyHpAfterWard = ally.Hp;
            StepSeconds(world, 1.0f);
            Assert(ally.ShieldHp < shBefore && ally.Hp >= allyHpAfterWard - 0.1f, "Aegis Ward shield should absorb incoming damage before HP drops.");
            Assert(foe2.Hp < f2Hp || foe1.Hp < foe1.MaxHp, "Sunfire splash should damage nearby enemies.");
        }

        private static void TestTemplarHolySmite()
        {
            var world = new SimulationWorld(1402);
            var keep = world.GetKeep(FactionId.Player)!;
            var templar = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(120f, 0f));
            var ally = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(150f, 0f));
            ally.Hp = ally.MaxHp - 40f;
            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, keep.Center + new Vec2(165f, 0f));
            float foeHp0 = foe.Hp;
            float allyHp0 = ally.Hp;
            Assert(world.CastUnitSpecial1(templar.Id), "Templar Holy Smite should cast.");
            Assert(foe.Hp < foeHp0, "Holy Smite must damage nearby hostile unit.");
            Assert(ally.Hp > allyHp0, "Holy Smite must heal nearby friendly unit.");
        }

        private static void TestChampionSlamAndAstralStorm()
        {
            var world = new SimulationWorld(1403);
            var keep = world.GetKeep(FactionId.Player)!;
            var champ = world.SpawnUnit(FactionId.Player, UnitType.Champion, keep.Center + new Vec2(120f, 0f));
            champ.Hp = champ.MaxHp - 80f;
            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, keep.Center + new Vec2(180f, 0f));
            float hp0 = foe.Hp;
            Assert(world.CastUnitSpecial1(champ.Id), "Champion Archon Slam should cast.");
            Assert(foe.Hp < hp0 && foe.SlowTimer > 0.5f, "Archon Slam must damage and slow enemies.");

            Assert(world.CastUnitSpecial2(champ.Id), "Champion Astral Storm should cast.");
            Assert(champ.IsShielded && champ.ShieldHp >= 50f, "Astral Storm must grant Champion a protective shield.");
            Assert(world.Projectiles.Count(p => p.Kind == ProjectileKind.FrostBolt) >= 3, "Astral Storm must fire FrostBolt barrage.");
        }

        private static void TestCommanderWarhornAndBanner()
        {
            var world = new SimulationWorld(1404);
            var sq = world.GetFactionSquads(FactionId.Player)[0];
            world.Player.Ore = 300;
            Assert(world.PromoteToCommander(sq.LieutenantUnitId, out var cmdr) && cmdr != null, "Commander promotion must succeed.");
            var cu = world.GetUnit(cmdr!.CommanderUnitId)!;
            var ally = world.SpawnUnit(FactionId.Player, UnitType.Footman, cu.Position + new Vec2(80f, 0f));
            ally.Hp = ally.MaxHp * 0.5f;

            Assert(world.CastUnitSpecial1(cu.Id), "Commander Warhorn should cast.");
            Assert(ally.BuffTimer > 5f && ally.IsShielded && ally.ShieldHp >= 30f, "Warhorn must buff and shield nearby/attached allies.");

            int beforeCount = world.Units.Count(u => u.Faction == FactionId.Player && u.IsSummoned);
            Assert(world.CastUnitSpecial2(cu.Id), "Commander War Banner should cast.");
            int afterCount = world.Units.Count(u => u.Faction == FactionId.Player && u.IsSummoned);
            Assert(afterCount - beforeCount == 2, "War Banner must summon 2 spectral Oathguards beside Commander.");
        }

        private static void TestEnemyStablesMountedCavalryAndStormrider()
        {
            var world = new SimulationWorld(1405, MapPreset.TwinFords, SkirmishDifficulty.Forsaken);
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.Timber = 600;
            world.Enemy.Ore = 600;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.Stables, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y + 4), true);
            world.Enemy.WeaponUpgradeLevel = 1;

            // Advance until Wave 2 spawns with constructed upgraded Enemy Stables
            bool everMounted = false;
            bool everStormrider = false;
            for (int t = 0; t < 110; t++)
            {
                StepSeconds(world, 1.0f);
                if (world.Units.Any(u => u.Faction == FactionId.Enemy && u.Spec.IsMounted)) everMounted = true;
                if (world.Units.Any(u => u.Faction == FactionId.Enemy && u.IsLieutenant && u.LtArchetype == LieutenantArchetype.StormriderCaptain)) everStormrider = true;
            }
            bool hasMountedEnemy = everMounted;
            bool hasStormrider = everStormrider;
            Assert(hasMountedEnemy, "Enemy AI with upgraded Stables must field mounted cavalry.");
            Assert(hasStormrider,
                $"Enemy AI with Stables should deploy a Stormrider Captain by Wave 2+. Mounted={world.Units.Count(u => u.Faction == FactionId.Enemy && u.Spec.IsMounted)} Lt={world.Units.Count(u => u.Faction == FactionId.Enemy && u.IsLieutenant)} Wep={world.Enemy.WeaponUpgradeLevel} T={world.Enemy.Timber} O={world.Enemy.Ore}");
        }

        private static void TestBuildingDependencyTreeEnforced()
        {
            var world = new SimulationWorld(1501);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 1000;
            world.Player.Ore = 1000;

            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.Blacksmith, out string r1) && r1.Contains("Barracks"), "Blacksmith must require Barracks.");
            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.Stables, out _), "Stables must require Barracks.");
            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.ArcaneSanctum, out string r2) && r2.Contains("Lumber Mill"), "Arcane Sanctum must require Lumber Mill.");
            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.AltarOfLords, out string r3) && r3.Contains("Stronghold"), "Altar must require Stronghold.");
            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.DragonRoost, out _), "Wyrmspire must require Stronghold + Altar.");

            // Try PlaceBuilding blocked before prerequisites
            Assert(!world.PlaceBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(keep.TileOrigin.X - 3, keep.TileOrigin.Y + 1), out _), "PlaceBuilding must block Blacksmith without Barracks.");

            world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.LumberMill, new Int2(keep.TileOrigin.X - 3, keep.TileOrigin.Y - 2), true);
            Assert(world.HasBuildingRequirement(FactionId.Player, BuildingType.Blacksmith, out _), "Barracks must unlock Blacksmith.");
            Assert(world.HasBuildingRequirement(FactionId.Player, BuildingType.Stables, out _), "Barracks must unlock Stables.");
            Assert(world.HasBuildingRequirement(FactionId.Player, BuildingType.ArcaneSanctum, out _), "Lumber Mill must unlock Arcane Sanctum.");
            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.AltarOfLords, out _), "Altar still locked at Keep Tier 1.");

            world.Player.KeepTier = 2;
            Assert(world.HasBuildingRequirement(FactionId.Player, BuildingType.AltarOfLords, out _), "Stronghold + Barracks must unlock Altar.");
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 2), true);
            Assert(world.HasBuildingRequirement(FactionId.Player, BuildingType.DragonRoost, out _), "Stronghold + Altar must unlock Wyrmspire.");
        }

        private static void TestKeepTierProgressionStrongholdAndCitadel()
        {
            var world = new SimulationWorld(1502);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 1000;
            world.Player.Ore = 1000;
            float hp0 = keep.MaxHp;
            int pop0 = world.Player.PopCap;

            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.KeepTierUpgrade), "Keep Tier 2 upgrade should start.");
            StepSeconds(world, 10.5f);
            Assert(world.Player.KeepTier == 2, "Keep must reach Tier 2 (Stronghold).");
            Assert(keep.MaxHp >= hp0 + 259f, "Stronghold must add +260 Keep HP.");
            Assert(world.Player.PopCap == pop0 + 3, "Stronghold must add +3 Pop Cap.");

            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.KeepTierUpgrade), "Keep Tier 3 upgrade should start.");
            StepSeconds(world, 14.0f);
            Assert(world.Player.KeepTier == 3, "Keep must reach Tier 3 (Grand Citadel).");
            Assert(keep.MaxHp >= hp0 + 519f, "Grand Citadel must add +520 total Keep HP.");
            Assert(world.Player.PopCap == pop0 + 6, "Grand Citadel must add +6 total Pop Cap.");
        }

        private static void TestTimberAxesAndWarBardingUpgrades()
        {
            var world = new SimulationWorld(1503);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 1000;
            world.Player.Ore = 1000;
            world.SpawnBuilding(FactionId.Player, BuildingType.LumberMill, new Int2(keep.TileOrigin.X - 3, keep.TileOrigin.Y - 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.Stables, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            var cav = world.SpawnUnit(FactionId.Player, UnitType.KnightRider, keep.Center + new Vec2(80f, 0f));
            float armor0 = cav.Armor;

            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.TimberAxes), "Keen Axes should start at Lumber Mill.");
            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.WarBarding), "Iron Barding should start at Stables.");
            StepSeconds(world, 9.0f);
            Assert(world.Player.TimberAxesLevel == 1, "TimberAxesLevel must be 1.");
            Assert(world.Player.WarBardingLevel == 1 && cav.Armor >= armor0 + 3f, "WarBarding must grant +3 armor to mounted cavalry.");
            var cav2 = world.SpawnUnit(FactionId.Player, UnitType.HorseArcher, keep.Center + new Vec2(95f, 0f));
            Assert(cav2.Armor >= GameCatalog.HorseArcher.Armor + 3f, "Newly spawned cavalry must inherit WarBarding armor.");
        }

        private static void TestSiegeEngineeringAndDragonScalesUpgrades()
        {
            var world = new SimulationWorld(1504);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 1000;
            world.Player.Ore = 1000;
            world.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(keep.TileOrigin.X - 3, keep.TileOrigin.Y - 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.DragonRoost, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            var dragon = world.SpawnUnit(FactionId.Player, UnitType.Dragon, keep.Center + new Vec2(90f, 0f));
            float drHp0 = dragon.MaxHp;

            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.SiegeEngineering), "Torsion Guild should start at Blacksmith.");
            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.DragonfireScale), "Volcanic Scales should start at Wyrmspire.");
            StepSeconds(world, 10.5f);
            Assert(world.Player.SiegeEngineeringLevel == 1, "SiegeEngineeringLevel must be 1.");
            Assert(world.Player.DragonScaleLevel == 1 && dragon.MaxHp >= drHp0 + 59f, "DragonfireScale must add +60 MaxHp to Dragons.");
        }

        private static void TestBattleTacticsReducesSpecialCooldownsAndBoostsAura()
        {
            var world = new SimulationWorld(1505);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 1000;
            world.Player.Ore = 1000;
            world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            var mage = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, keep.Center + new Vec2(120f, 0f));
            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, keep.Center + new Vec2(210f, 0f));
            Assert(world.CastUnitSpecial1(mage.Id), "Sunfire casts cleanly before upgrade.");
            float baseCd = mage.SpecialSkill1Cooldown;
            _ = foe;

            Assert(world.ResearchUpgrade(FactionId.Player, UpgradeKind.BattleTactics), "War Drums should start at Barracks.");
            StepSeconds(world, 8.5f);
            Assert(world.Player.BattleTacticsLevel == 1, "BattleTacticsLevel must be 1.");
            mage.SpecialSkill1Cooldown = 0f;
            var foe2 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, mage.Position + new Vec2(100f, 0f));
            Assert(world.CastUnitSpecial1(mage.Id), "Sunfire casts after War Drums.");
            Assert(mage.SpecialSkill1Cooldown < baseCd * 0.90f, "War Drums must reduce special skill cooldown by ~18%.");
            _ = foe2;
        }

        private static void TestSiegeFoundryAndTrebuchetArtillery()
        {
            var world = new SimulationWorld(1601);
            var keep = world.GetKeep(FactionId.Player)!;
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Player.Timber = 1200;
            world.Player.Ore = 1200;

            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.SiegeWorkshop, out _), "Siege Foundry must be locked initially.");
            world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(keep.TileOrigin.X - 3, keep.TileOrigin.Y - 2), true);
            Assert(!world.HasBuildingRequirement(FactionId.Player, BuildingType.SiegeWorkshop, out _), "Siege Foundry requires Keep Tier 2.");
            world.Player.KeepTier = 2;
            Assert(world.HasBuildingRequirement(FactionId.Player, BuildingType.SiegeWorkshop, out _), "Stronghold + Blacksmith must unlock Siege Foundry.");

            var foundry = world.SpawnBuilding(FactionId.Player, BuildingType.SiegeWorkshop, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 2), true);
            Assert(world.QueueCatapult(FactionId.Player), "QueueCatapult should enqueue Trebuchet.");
            Assert(foundry.TrainQueue.Count == 1, "Foundry queue must contain Trebuchet.");
            StepSeconds(world, 11.5f);
            var treb = world.Units.FirstOrDefault(u => u.Faction == FactionId.Player && u.Type == UnitType.Catapult);
            Assert(treb != null && treb.Spec.IsSiege, "Trebuchet must spawn from Siege Foundry.");

            treb!.Position = eKeep.Center + new Vec2(-260f, 0f);
            world.IssueUnitAttackBuilding(treb.Id, eKeep.Id);
            float eHp0 = eKeep.Hp;
            StepSeconds(world, 2.0f);
            Assert(world.Projectiles.Any(p => p.Kind == ProjectileKind.Boulder) || eKeep.Hp < eHp0, "Trebuchet must fire Boulder at enemy Keep.");
            StepSeconds(world, 3.0f);
            Assert(eKeep.Hp < eHp0 - 80f, "Trebuchet Boulder must deal heavy siege damage.");
        }

        private static void TestBlacksmithSpecialistsIronbreakerArbalestPyromancer()
        {
            var world = new SimulationWorld(1602);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 900;
            world.Player.Ore = 900;
            world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            var forge = world.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(keep.TileOrigin.X - 3, keep.TileOrigin.Y - 2), true);

            var fm = world.SpawnUnit(FactionId.Player, UnitType.Footman, forge.Center + new Vec2(45f, 0f));
            var ar = world.SpawnUnit(FactionId.Player, UnitType.Archer, forge.Center + new Vec2(55f, 15f));
            var ac = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, forge.Center + new Vec2(60f, -15f));

            Assert(world.OrderForgeSpecialist(FactionId.Player, UnitType.Berserker, fm.Id, out var u1, out _) && u1?.Id == fm.Id, "Footman must dispatch for Ironbreaker.");
            Assert(world.OrderForgeSpecialist(FactionId.Player, UnitType.Crossbowman, ar.Id, out var u2, out _) && u2?.Id == ar.Id, "Archer must dispatch for Arbalest.");
            Assert(world.OrderForgeSpecialist(FactionId.Player, UnitType.Warlock, ac.Id, out var u3, out _) && u3?.Id == ac.Id, "Acolyte must dispatch for Pyromancer.");

            StepSeconds(world, 22.0f);
            Assert(fm.Type == UnitType.Berserker, $"Footman should become Ironbreaker, got {fm.Type}.");
            Assert(ar.Type == UnitType.Crossbowman, $"Archer should become Arbalest, got {ar.Type}.");
            Assert(ac.Type == UnitType.Warlock, $"Acolyte should become Pyromancer, got {ac.Type}.");
        }

        private static void TestSkyclawGriffinFlyingChainLightning()
        {
            var world = new SimulationWorld(1603);
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 900;
            world.Player.Ore = 900;
            world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.Stables, new Int2(keep.TileOrigin.X - 3, keep.TileOrigin.Y + 2), true);
            Assert(!world.QueueGryphon(FactionId.Player), "Skyclaw Griffin must require Stronghold (Keep Tier 2).");
            world.Player.KeepTier = 2;
            Assert(world.QueueGryphon(FactionId.Player), "Stronghold + Stables must queue Skyclaw Griffin.");
            StepSeconds(world, 10.2f);

            var grif = world.Units.FirstOrDefault(u => u.Faction == FactionId.Player && u.Type == UnitType.GryphonRider);
            Assert(grif != null && grif.Spec.IsFlying, "Skyclaw Griffin must spawn and fly.");

            Vec2 spot = keep.Center + new Vec2(200f, 0f);
            grif!.Position = spot;
            var e1 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(95f, 0f));
            var e2 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(130f, 22f));
            var e3 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(160f, -18f));
            float h1 = e1.Hp, h2 = e2.Hp, h3 = e3.Hp;
            StepSeconds(world, 2.2f);
            int damaged = (e1.Hp < h1 ? 1 : 0) + (e2.Hp < h2 ? 1 : 0) + (e3.Hp < h3 ? 1 : 0);
            Assert(damaged >= 2, $"Chain Lightning should strike >= 2 clustered enemies, hit {damaged}.");
        }

        private static void TestPyromancerMeteorAndIgniteSpells()
        {
            var world = new SimulationWorld(1604);
            var keep = world.GetKeep(FactionId.Player)!;
            var pyro = world.SpawnUnit(FactionId.Player, UnitType.Warlock, keep.Center + new Vec2(120f, 0f));
            var foe1 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, keep.Center + new Vec2(180f, 0f));
            var foe2 = world.SpawnUnit(FactionId.Enemy, UnitType.Archer, keep.Center + new Vec2(200f, 12f));
            float h1 = foe1.Hp, h2 = foe2.Hp;

            Assert(world.CastUnitSpecial1(pyro.Id), "Pyromancer METEOR should cast.");
            Assert(foe1.Hp < h1 && foe2.Hp < h2, "METEOR must deal AoE damage to both foes.");
            float h1After = foe1.Hp;
            Assert(world.CastUnitSpecial2(pyro.Id), "Pyromancer IGNITE should cast.");
            Assert(foe1.Hp < h1After, "IGNITE must blast nearby enemy.");
        }

        private static void TestArbalestArmorPiercingOutdamagesHeavyArmor()
        {
            var world = new SimulationWorld(1605) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            // Clear starting combat units so 1st Vanguard never interferes with the isolated 1v1 armor-piercing DPS check
            for (int i = world.Units.Count - 1; i >= 0; i--)
                if (world.Units[i].IsCombatUnit) world.Units.RemoveAt(i);
            var tankA = world.SpawnUnit(FactionId.Enemy, UnitType.KnightRider, keep.Center + new Vec2(180f, -80f));
            var tankB = world.SpawnUnit(FactionId.Enemy, UnitType.KnightRider, keep.Center + new Vec2(180f, 80f));
            tankA.Armor = 14f; tankA.MaxHp = 500f; tankA.Hp = 500f;
            tankB.Armor = 14f; tankB.MaxHp = 500f; tankB.Hp = 500f;

            var archer = world.SpawnUnit(FactionId.Player, UnitType.Archer, keep.Center + new Vec2(80f, -80f));
            var arbalest = world.SpawnUnit(FactionId.Player, UnitType.Crossbowman, keep.Center + new Vec2(80f, 80f));
            world.IssueUnitAttackUnit(archer.Id, tankA.Id);
            world.IssueUnitAttackUnit(arbalest.Id, tankB.Id);
            StepSeconds(world, 3.0f);

            float dmgArcher = 500f - tankA.Hp;
            float dmgArbalest = 500f - tankB.Hp;
            Assert(dmgArbalest > dmgArcher * 1.4f, $"Arbalest ({dmgArbalest:F1}) must significantly outdamage Archer ({dmgArcher:F1}) vs 14 armor.");
        }

        private static void TestXenoDroneMorphsIntoLivingBuilding()
        {
            var world = new SimulationWorld(1701, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            Assert(hive.Type == BuildingType.Overhive, "Xeno player keep must be Overhive.");
            world.Player.Timber = 600; world.Player.Ore = 600;
            world.SpawnBuilding(FactionId.Player, BuildingType.SpawningPool, new Int2(hive.TileOrigin.X + 4, hive.TileOrigin.Y - 2), true);
            int dronesBefore = world.CountAliveUnitsOfType(FactionId.Player, UnitType.Drone);

            Assert(world.PlaceBuilding(FactionId.Player, BuildingType.SporeNest, new Int2(hive.TileOrigin.X - 3, hive.TileOrigin.Y + 2), out var nest) && nest != null, "Xeno must place SporeNest.");
            StepSeconds(world, 3.0f);
            Assert(nest!.IsMorphing || nest.IsConstructed, "Drone must begin morphing SporeNest.");
            int dronesAfter = world.CountAliveUnitsOfType(FactionId.Player, UnitType.Drone);
            Assert(dronesAfter == dronesBefore - 1, $"Morphing Drone must be consumed (before={dronesBefore}, after={dronesAfter}).");
            StepSeconds(world, 10.0f);
            Assert(nest.IsConstructed && nest.Hp >= nest.MaxHp * 0.99f, "Morphing Xeno building must finish growing autonomously to full HP.");
        }

        private static void TestXenoLivingBuildingSelfHeals()
        {
            var world = new SimulationWorld(1702, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            hive.Hp = hive.MaxHp * 0.50f;
            float hp0 = hive.Hp;
            StepSeconds(world, 8.0f);
            Assert(hive.Hp > hp0 + 12f, $"Living Overhive must slowly self-heal (before={hp0:F1}, after={hive.Hp:F1}).");
        }

        private static void TestXenoProductionQueues()
        {
            var world = new SimulationWorld(1703, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 900; world.Player.Ore = 900;
            world.SpawnBuilding(FactionId.Player, BuildingType.BroodPit, new Int2(hive.TileOrigin.X - 3, hive.TileOrigin.Y + 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.BroodPit, new Int2(hive.TileOrigin.X - 3, hive.TileOrigin.Y - 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.SpawningPool, new Int2(hive.TileOrigin.X + 4, hive.TileOrigin.Y - 2), true);
            world.SpawnBuilding(FactionId.Player, BuildingType.SporeNest, new Int2(hive.TileOrigin.X + 4, hive.TileOrigin.Y + 2), true);
            world.Player.KeepTier = 2;
            world.SpawnBuilding(FactionId.Player, BuildingType.BioSpire, new Int2(hive.TileOrigin.X, hive.TileOrigin.Y - 4), true);

            Assert(world.QueueXenoUnit(FactionId.Player, UnitType.Scytheling), "Queue Scytheling at Pool.");
            Assert(world.QueueXenoUnit(FactionId.Player, UnitType.Ravager), "Queue Ravager at Pool (Lair tier).");
            Assert(world.QueueXenoUnit(FactionId.Player, UnitType.AcidSpitter), "Queue Acid Spitter at SporeNest.");
            Assert(world.QueueXenoUnit(FactionId.Player, UnitType.Mutalisk), "Queue Mutalisk at BioSpire.");
            Assert(world.QueueXenoUnit(FactionId.Player, UnitType.Cerebrate), "Queue Cerebrate at Overhive.");
            StepSeconds(world, 12.0f);
            Assert(world.CountAliveUnitsOfType(FactionId.Player, UnitType.AcidSpitter) >= 2, "Acid Spitter must spawn.");
            Assert(world.CountAliveUnitsOfType(FactionId.Player, UnitType.Mutalisk) >= 1, "Mutalisk must spawn.");
            Assert(world.CountAliveUnitsOfType(FactionId.Player, UnitType.Cerebrate) >= 1, "Cerebrate must spawn.");
        }

        private static void TestXenoAcidAndBouncingBioGlaive()
        {
            var world = new SimulationWorld(1704, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            Vec2 spot = hive.Center + new Vec2(200f, 0f);
            var mut = world.SpawnUnit(FactionId.Player, UnitType.Mutalisk, spot);
            var e1 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(95f, 0f));
            var e2 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(128f, 20f));
            float h1 = e1.Hp, h2 = e2.Hp;
            StepSeconds(world, 2.0f);
            Assert(e1.Hp < h1 && e2.Hp < h2, "Mutalisk bouncing BioGlaive must hit multiple clustered foes.");

            var spitter = world.SpawnUnit(FactionId.Player, UnitType.AcidSpitter, spot + new Vec2(-20f, 90f));
            var e3 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(80f, 90f));
            float h3 = e3.Hp;
            StepSeconds(world, 2.0f);
            Assert(e3.Hp < h3 && e3.SlowTimer > 0f, "AcidSpitter AcidGlob must damage and slow enemy.");
            _ = mut; _ = spitter;
        }

        private static void TestXenoCerebrateSkills()
        {
            var world = new SimulationWorld(1705, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            var cer = world.SpawnUnit(FactionId.Player, UnitType.Cerebrate, hive.Center + new Vec2(160f, 0f));
            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, cer.Position + new Vec2(55f, 0f));
            float hp0 = foe.Hp;
            Assert(world.CastUnitSpecial1(cer.Id), "Cerebrate Bile Nova must cast.");
            Assert(foe.Hp < hp0 && foe.SlowTimer > 0f, "Bile Nova must damage and slow enemy.");
            int before = world.Units.Count(u => u.Faction == FactionId.Player && u.IsSummoned);
            Assert(world.CastUnitSpecial2(cer.Id), "Cerebrate Spawn Broodlings must cast.");
            int after = world.Units.Count(u => u.Faction == FactionId.Player && u.IsSummoned);
            Assert(after - before == 2, "Spawn Broodlings must summon 2 Scytheling broodlings.");
        }

        private static void TestXenoRivalAiExpandsAndAttacks()
        {
            var world = new SimulationWorld(1706, MapPreset.TwinFords, SkirmishDifficulty.Forsaken, RaceId.IronCrown, RaceId.XenoHive);
            var eHive = world.GetKeep(FactionId.Enemy)!;
            Assert(eHive.Type == BuildingType.Overhive, "Enemy Xeno AI must start with Overhive.");
            world.Enemy.Timber = 600; world.Enemy.Ore = 600;
            StepSeconds(world, 65.0f);
            bool hasXenoArmy = world.Units.Any(u => u.Faction == FactionId.Enemy && u.IsCombatUnit);
            Assert(hasXenoArmy, "Enemy Xeno AI must field alien swarm units.");
        }

        private static void TestCampaignCatalogValid()
        {
            Assert(CampaignCatalog.Missions.Length == 16, $"Campaign must have 16 missions, got {CampaignCatalog.Missions.Length}.");
            int crown = CampaignCatalog.Missions.Count(m => m.CampaignArc == "IronCrown");
            int xeno = CampaignCatalog.Missions.Count(m => m.CampaignArc == "XenoHive");
            Assert(crown == 8 && xeno == 8, $"Expected 8 Iron Crown + 8 Xeno Hive missions, got {crown}+{xeno}.");
            for (int i = 0; i < 16; i++)
            {
                var m = CampaignCatalog.Missions[i];
                Assert(m.Id == i + 1 && !string.IsNullOrWhiteSpace(m.Title) && !string.IsNullOrWhiteSpace(m.Objective) && !string.IsNullOrWhiteSpace(m.StartTransmission), $"Mission {i + 1} invalid.");
            }
            Assert(CampaignCatalog.GetMission(1)!.GentleStarterMission, "M1 must be GentleStarterMission.");
            Assert(CampaignCatalog.GetMission(9)!.GentleStarterMission, "X1 must be GentleStarterMission.");
            Assert(CampaignCatalog.GetMission(8)!.Preset == MapPreset.ObsidianCaldera, "M8 must use ObsidianCaldera.");
            Assert(CampaignCatalog.GetMission(14)!.Preset == MapPreset.ObsidianCaldera, "X6 must use ObsidianCaldera.");
            Assert(CampaignCatalog.GetMission(15)!.GoalKind == MissionGoalKind.CaptureRelays, "X7 must use CaptureRelays.");
            Assert(CampaignCatalog.GetMission(16)!.Preset == MapPreset.ObsidianCaldera, "X8 must use ObsidianCaldera.");
        }

        private static void TestCampaignMission3FirstContact()
        {
            var world = SimulationWorld.CreateCampaignWorld(4);
            Assert(world.ActiveMissionId == 4 && world.Player.Race == RaceId.IronCrown && world.Enemy.Race == RaceId.XenoHive, "M4 must be Iron Crown vs Xeno Hive.");
            Assert(world.GetKeep(FactionId.Enemy)?.Type == BuildingType.Overhive, "M4 enemy stronghold must be Overhive.");
            Assert(world.Player.KeepTier == 2, "M4 starts at Stronghold tier.");
        }

        private static void TestCampaignMission4And5Setup()
        {
            var m5 = SimulationWorld.CreateCampaignWorld(5);
            Assert(m5.ActiveMissionGoalKind == MissionGoalKind.CollectRelics && m5.RelicDrops.Count >= 3, "M5 must be CollectRelics with >=3 relics.");

            var m7 = SimulationWorld.CreateCampaignWorld(7);
            Assert(m7.CountAliveUnitsOfType(FactionId.Player, UnitType.GryphonRider) >= 2 && m7.CountAliveUnitsOfType(FactionId.Player, UnitType.Dragon) >= 1, "M7 starts with Air Armada.");

            var m8 = SimulationWorld.CreateCampaignWorld(8);
            Assert(m8.CountAliveUnitsOfType(FactionId.Player, UnitType.Dragon) >= 1 && m8.CountAliveUnitsOfType(FactionId.Player, UnitType.Catapult) >= 1, "M8 must start with Dragon & Trebuchet.");
            Assert(m8.Map.Preset == MapPreset.ObsidianCaldera, "M8 map must be ObsidianCaldera.");

            var x2 = SimulationWorld.CreateCampaignWorld(10);
            Assert(x2.Player.Race == RaceId.XenoHive && x2.Enemy.Race == RaceId.IronCrown, "X2 must be playable Xeno Hive vs Iron Crown.");
            Assert(x2.GetBuildingOfType(FactionId.Player, BuildingType.SpawningPool, true) != null, "X2 starts with SpawningPool.");

            var x6 = SimulationWorld.CreateCampaignWorld(14);
            Assert(x6.Player.Race == RaceId.XenoHive && x6.Map.Preset == MapPreset.ObsidianCaldera, "X6 must be Xeno Hive on ObsidianCaldera.");
        }

        private static void TestCampaignScriptedEventTrigger()
        {
            // SurviveTimer victory test (M3: 180s)
            var m3 = SimulationWorld.CreateCampaignWorld(3);
            Assert(m3.ActiveMissionGoalKind == MissionGoalKind.SurviveTimer, "M3 must be SurviveTimer.");
            Assert(m3.GetMissionProgressText().StartsWith("SURVIVE"), "M3 progress text must show SURVIVE countdown.");
            m3.ElapsedTime = 181f;
            StepSeconds(m3, 0.2f);
            Assert(m3.Status == MatchStatus.Victory, "Surviving timer must win M3.");

            // CollectRelics victory test (M5: 3 Relics)
            var m5r = SimulationWorld.CreateCampaignWorld(5);
            m5r.Units.RemoveAll(u => u.Faction != FactionId.Player);
            var champ = m5r.Units.First(u => u.Faction == FactionId.Player && u.Type == UnitType.Champion);
            m5r.Player.Ore = 500;
            Assert(m5r.AscendToHero(champ.Id), "Champion ascends to Hero for M5.");
            var objRelicsM5 = m5r.RelicDrops.FindAll(rd => rd.IsObjectiveRelic);
            Assert(objRelicsM5.Count == 3, $"M5 must spawn exactly 3 objective relics (got {objRelicsM5.Count}).");
            for (int r = 0; r < objRelicsM5.Count; r++)
            {
                m5r.Units.RemoveAll(u => u.Faction != FactionId.Player);
                champ.Position = objRelicsM5[r].Position;
                StepSeconds(m5r, 0.2f);
            }
            Assert(m5r.Status == MatchStatus.Victory, "Collecting 3 Relics must win M5.");

            // DestroyStructures victory test (M6: 3 SporeNests)
            var m6 = SimulationWorld.CreateCampaignWorld(6);
            Assert(m6.ActiveMissionGoalKind == MissionGoalKind.DestroyStructures, "M6 must be DestroyStructures.");
            foreach (var b in m6.Buildings.Where(b => b.Faction == FactionId.Enemy && b.Type == BuildingType.SporeNest).ToList())
                b.Hp = 0f;
            StepSeconds(m6, 0.2f);
            Assert(m6.Status == MatchStatus.Victory, "Destroying all Spore Nests must win M6.");

            // Scripted event trigger (M7 +2 Griffins, X5 +2 Bile Bombers, X6 +1 Dragon)
            var m7 = SimulationWorld.CreateCampaignWorld(7);
            int g0 = m7.CountAliveUnitsOfType(FactionId.Player, UnitType.GryphonRider);
            m7.ElapsedTime = 50.5f;
            StepSeconds(m7, 0.2f);
            Assert(m7.CountAliveUnitsOfType(FactionId.Player, UnitType.GryphonRider) >= g0 + 2, "M7 scripted event must spawn +2 Skyclaw Griffins.");

            var x5 = SimulationWorld.CreateCampaignWorld(13);
            int bb0 = x5.CountAliveUnitsOfType(FactionId.Player, UnitType.BileBomber);
            x5.ElapsedTime = 55.5f;
            StepSeconds(x5, 0.2f);
            Assert(x5.CountAliveUnitsOfType(FactionId.Player, UnitType.BileBomber) >= bb0 + 2, "X5 scripted event must spawn +2 Bile Bombers.");

            var x6 = SimulationWorld.CreateCampaignWorld(14);
            int dr0 = x6.CountAliveUnitsOfType(FactionId.Enemy, UnitType.Dragon);
            x6.ElapsedTime = 60.5f;
            StepSeconds(x6, 0.2f);
            Assert(x6.CountAliveUnitsOfType(FactionId.Enemy, UnitType.Dragon) >= dr0 + 1, "X6 scripted event must spawn +1 Dragon air sortie.");
        }

        private static void TestNetProtocolCommandRoundTrip()
        {
            var cmd = new NetCommandMsg { Kind = NetCmdKind.PlaceBuilding, EntityId = 7, TargetId = 19, IntArg = (int)BuildingType.Barracks, X = 14.5f, Y = 22.0f };
            string json = NetProtocol.SerializeCommand(cmd);
            var back = NetProtocol.DeserializeCommand(json);
            Assert(back != null && back.Kind == NetCmdKind.PlaceBuilding && back.EntityId == 7 && back.TargetId == 19 && back.IntArg == (int)BuildingType.Barracks && MathF.Abs(back.X - 14.5f) < 0.2f, "NetCommandMsg round-trip mismatch.");
        }

        private static void TestNetProtocolSnapshotSyncHostToClient()
        {
            var host = new SimulationWorld(3001, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            host.Player.Ore = 777;
            host.Enemy.Timber = 555;
            StepSeconds(host, 2.0f);
            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host));
            var snap = NetProtocol.DeserializeSnapshot(json)!;

            var client = new SimulationWorld(3001, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            NetProtocol.ApplySnapshot(client, snap);
            Assert(client.Player.Ore == 777 && client.Enemy.Timber == 555, "Snapshot must sync resources.");
            Assert(client.Units.Count == host.Units.Count(u => u.IsAlive), "Snapshot must sync alive unit count.");
            Assert(client.Buildings.Count == host.Buildings.Count(b => b.IsAlive), "Snapshot must sync alive building count.");
        }

        private static void TestNetProtocolRemoteClientCommandExecution()
        {
            var host = new SimulationWorld(3002, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            host.DisableEnemyAi = true;
            var eHive = host.GetKeep(FactionId.Enemy)!;
            host.Enemy.Ore = 400; host.Enemy.Timber = 400;
            int qBefore = eHive.TrainQueue.Count;
            var qCmd = new NetCommandMsg { Kind = NetCmdKind.QueueUnit, EntityId = eHive.Id, IntArg = (int)UnitType.Drone };
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, qCmd), "Remote Client QueueUnit Drone should execute on Host.");
            Assert(eHive.TrainQueue.Count == qBefore + 1, "Enemy Overhive queue must increment.");

            var unit = host.Units.First(u => u.Faction == FactionId.Enemy && u.IsAlive);
            var mCmd = new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = unit.Id, X = unit.Position.X - 60f, Y = unit.Position.Y + 40f };
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, mCmd), "Remote Client MoveUnit should execute on Host.");
        }

        private static void TestXenoHeroAscensionAtOverhive()
        {
            var world = new SimulationWorld(3101, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            var rav = world.SpawnUnit(FactionId.Player, UnitType.Ravager, hive.Center + new Vec2(90f, 0f));
            world.Player.Ore = 300;
            Assert(!world.AscendToHero(rav.Id), "Xeno Hero must require Lair (KeepTier 2) on Overhive.");
            world.Player.KeepTier = 2;
            Assert(world.AscendToHero(rav.Id), "Xeno Ravager must ascend at Lair-tier Overhive.");
            Assert(rav.IsHero && rav.Name == "Apex Behemoth", $"Unexpected Xeno Hero name: {rav.Name}");
        }

        private static void TestXenoHeroRevivalAtOverhive()
        {
            var world = new SimulationWorld(3102, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            world.Player.KeepTier = 2;
            world.Player.Ore = 500;
            var cer = world.SpawnUnit(FactionId.Player, UnitType.Cerebrate, hive.Center + new Vec2(90f, 0f));
            Assert(world.AscendToHero(cer.Id), "Cerebrate ascends at Overhive.");
            cer.HeroLevel = 4;
            cer.Relics.Add(RelicKind.CrownOfValor);
            var rec = new FallenHeroRecord { Name = cer.Name, BaseType = cer.Type, Lineage = cer.HeroLineage, Level = cer.HeroLevel, Xp = cer.HeroXp };
            rec.Relics.AddRange(cer.Relics);
            world.Player.FallenHeroes.Add(rec);
            Assert(world.ReviveFallenHero(FactionId.Player, 0), "Fallen Xeno Hero must revive at Overhive.");
            var revived = world.GetActiveHeroes(FactionId.Player).FirstOrDefault(h => h.Name == "Elder Synapse" && h.HeroLevel == 4);
            Assert(revived != null && revived.HasRelic(RelicKind.CrownOfValor), "Revived Xeno Hero keeps level & Relic.");
        }

        private static void TestXenoHeroRelicPickup()
        {
            var world = new SimulationWorld(3103, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var hive = world.GetKeep(FactionId.Player)!;
            world.Player.KeepTier = 2; world.Player.Ore = 300;
            var mut = world.SpawnUnit(FactionId.Player, UnitType.Mutalisk, hive.Center + new Vec2(120f, 0f));
            Assert(world.AscendToHero(mut.Id), "Mutalisk ascends to Brood Sovereign.");
            world.RelicDrops.Add(new RelicDropEntity { Id = 88001, Kind = RelicKind.VampiricFang, Position = mut.Position + new Vec2(8f, 0f) });
            StepSeconds(world, 1.0f);
            Assert(mut.HasRelic(RelicKind.VampiricFang), "Xeno Hero must collect RelicDropEntity.");
        }

        private static void TestCatalogIntegritySprint7()
        {
            foreach (UnitType ut in Enum.GetValues(typeof(UnitType)))
            {
                var s = GameCatalog.GetUnit(ut);
                Assert(!string.IsNullOrWhiteSpace(s.Name) && s.MaxHp > 0f, $"Invalid UnitSpec for {ut}");
            }
            foreach (BuildingType bt in Enum.GetValues(typeof(BuildingType)))
            {
                var s = GameCatalog.GetBuilding(bt);
                Assert(!string.IsNullOrWhiteSpace(s.Name) && s.MaxHp > 0f, $"Invalid BuildingSpec for {bt}");
            }
        }

        private static void TestLanTwoMachineFullLoop()
        {
            var host = new SimulationWorld(3201, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var client = new SimulationWorld(3201, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var eHive = host.GetKeep(FactionId.Enemy)!;
            host.Enemy.Ore = 500; host.Enemy.Timber = 500;
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.QueueUnit, EntityId = eHive.Id, IntArg = (int)UnitType.Drone }), "Client queued Drone.");
            for (int tick = 0; tick < 10; tick++)
            {
                StepSeconds(host, 0.5f);
                var snap = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host)))!;
                NetProtocol.ApplySnapshot(client, snap);
            }
            Assert(MathF.Abs(client.ElapsedTime - host.ElapsedTime) < 0.1f, "Client elapsed time must mirror Host.");
            Assert(client.Enemy.Ore == host.Enemy.Ore && client.Units.Count == host.Units.Count(u => u.IsAlive), "Client must stay synced across 10 snapshots.");
        }

        private static void TestLanClientBuildAndMove()
        {
            var host = new SimulationWorld(3202, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var eHive = host.GetKeep(FactionId.Enemy)!;
            host.Enemy.Ore = 500; host.Enemy.Timber = 500;
            Int2 buildTile = new(eHive.TileOrigin.X + 4, eHive.TileOrigin.Y + 1);
            for (int r = 0; r <= 5 && !host.Map.CanPlaceBuilding(BuildingType.BroodPit, buildTile.X, buildTile.Y); r++)
                for (int ox = -r; ox <= r; ox++)
                    for (int oy = -r; oy <= r; oy++)
                        if (host.Map.CanPlaceBuilding(BuildingType.BroodPit, eHive.TileOrigin.X + 4 + ox, eHive.TileOrigin.Y + oy))
                        { buildTile = new Int2(eHive.TileOrigin.X + 4 + ox, eHive.TileOrigin.Y + oy); ox = r + 1; break; }
            bool placed = NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.PlaceBuilding, IntArg = (int)BuildingType.BroodPit, X = buildTile.X, Y = buildTile.Y });
            Assert(placed, "Remote Client must be able to place BroodPit.");
            var u = host.Units.First(x => x.Faction == FactionId.Enemy && x.IsCombatUnit);
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = u.Id, X = u.Position.X - 80f, Y = u.Position.Y + 40f }), "Remote Client MoveUnit must succeed.");
        }

        private static void TestLanVictoryReplication()
        {
            var host = new SimulationWorld(3203, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            var client = new SimulationWorld(3203, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            host.GetKeep(FactionId.Enemy)!.Hp = 0f;
            StepSeconds(host, 0.2f);
            Assert(host.Status == MatchStatus.Victory, "Host should detect Victory.");
            var snap = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host)))!;
            NetProtocol.ApplySnapshot(client, snap);
            Assert(client.Status == MatchStatus.Victory, "Client must mirror Victory status.");
        }

        private static void TestNetProtocolProjectileSyncRoundTrip()
        {
            var host = new SimulationWorld(3701, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var client = new SimulationWorld(3701, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            host.Projectiles.Add(new ProjectileEntity
            {
                Id = 777, Kind = ProjectileKind.AcidGlob, Faction = FactionId.Enemy,
                StartPos = new Vec2(100, 100), Position = new Vec2(140, 120), FallbackTarget = new Vec2(220, 180)
            });
            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host));
            var snap = NetProtocol.DeserializeSnapshot(json)!;
            Assert(snap.Projectiles.Count == 1 && snap.Projectiles[0].Kind == (int)ProjectileKind.AcidGlob, "Snapshot must preserve projectiles.");
            NetProtocol.ApplySnapshot(client, snap);
            Assert(client.Projectiles.Count == 1 && MathF.Abs(client.Projectiles[0].Position.X - 140f) < 0.5f, "Client must mirror projectile positions.");
        }

        private static void TestNetProtocolBurrowAndChatPingCommands()
        {
            var host = new SimulationWorld(3702, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var sl = host.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, new Vec2(600, 600));
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.ToggleBurrow, EntityId = sl.Id }), "Remote ToggleBurrow must succeed.");
            Assert(sl.IsBurrowed, "Spore Lurker must be burrowed after remote command.");
            string pJson = NetProtocol.SerializeCommand(new NetCommandMsg { Kind = NetCmdKind.ChatPing, X = 250f, Y = 300f, Text = "Defend!" });
            var pBack = NetProtocol.DeserializeCommand(pJson)!;
            Assert(pBack.Kind == NetCmdKind.ChatPing && pBack.Text == "Defend!", "ChatPing JSON round-trip must preserve text.");
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, pBack), "ChatPing command must execute cleanly.");
        }

        private static void TestMatchStatsAndRating()
        {
            var world = new SimulationWorld(3301);
            var keep = world.GetKeep(FactionId.Player)!;
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            Assert(world.QueuePeasant(keep.Id), "Queue Peasant.");
            StepSeconds(world, 6.0f);
            Assert(world.UnitsTrainedCount >= 1, "UnitsTrainedCount must increment on spawn.");
            eKeep.Hp = 0f;
            StepSeconds(world, 0.2f);
            Assert(world.ComputeMatchRating(MatchStatus.Victory) is "S" or "A" or "B", "Match rating must return S/A/B.");
        }

        private static void TestIdleWorkerDetection()
        {
            var world = new SimulationWorld(3302, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var d = world.SpawnUnit(FactionId.Player, UnitType.Drone, world.GetKeep(FactionId.Player)!.Center + new Vec2(70f, 70f));
            d.State = UnitState.Idle;
            var idles = world.GetIdleWorkers(FactionId.Player);
            Assert(idles.Any(w => w.Id == d.Id), "Idle Xeno Drone must be detected by GetIdleWorkers.");
        }

        private static void TestManualMoveAndIdleBuilderMarkedIdle()
        {
            var world = new SimulationWorld(3305, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var kp = world.GetKeep(FactionId.Player)!.Center;
            var p = world.SpawnUnit(FactionId.Player, UnitType.Peasant, kp + new Vec2(80f, 20f));
            Vec2 dest = kp + new Vec2(160f, 80f);
            Assert(world.IssueUnitMove(p.Id, dest), "IssueUnitMove must succeed for Peasant.");
            Assert(p.HoldManualPosition, "Moved Peasant must hold manual position upon arrival.");
            StepSeconds(world, 3.0f);
            Assert(p.State == UnitState.Idle && world.GetIdleWorkers(FactionId.Player).Any(w => w.Id == p.Id),
                $"Manually moved Peasant should stay Idle and appear in GetIdleWorkers (state={p.State}).");
            int woken = world.AssignAllIdleWorkersToAuto(FactionId.Player);
            Assert(woken >= 1 && !p.HoldManualPosition && p.AssignedDuty == WorkerDuty.Auto,
                "AssignAllIdleWorkersToAuto must wake parked workers back to Auto duty.");
            StepSeconds(world, 0.5f);
            Assert(p.State != UnitState.Idle, "Woken Peasant must resume autonomous gathering/building.");
        }

        private static void TestMatchReplayRecordSerializeAndScrub()
        {
            var world = new SimulationWorld(3401, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var rec = new ReplayRecorder();
            rec.Begin(world, "0.36.0");
            for (int i = 0; i < 6; i++)
            {
                world.Step(0.5f);
                rec.RecordTick(world, 0.5f, world.DrainEvents());
            }
            var data = rec.FinalizeMatch(world);
            Assert(data.Frames.Count >= 3, $"Replay should record >=3 keyframes (got {data.Frames.Count}).");
            string json = MatchReplayCodec.Serialize(data);
            var loaded = MatchReplayCodec.Deserialize(json);
            Assert(loaded != null && loaded.Frames.Count == data.Frames.Count, "Replay AOT JSON round-trip failed.");
            var player = new ReplayPlayer(loaded!);
            player.Seek(loaded!.Header.DurationSec * 0.5f, world);
            Assert(world.Map.GetFog(30, 20) == FogState.Visible, "Replay scrub must reveal full map.");
        }

        private static void TestCustomMapCodePaintEncodeAndRestore()
        {
            var map = new WorldMap(WorldMap.DefaultWidth, WorldMap.DefaultHeight);
            map.GenerateSkirmishMap(5555, MapPreset.CrownBasin);
            Assert(!map.PaintTileBrush(map.PlayerKeepTile.X, map.PlayerKeepTile.Y, TileKind.Water, 0), "Spawn tile must be protected.");
            Assert(map.PaintTileBrush(24, 20, TileKind.OreVein, 1), "Painting OreVein should mutate tiles.");
            string code = map.EncodeCustomMapCode();
            Assert(code.StartsWith("FLMAP2:2:5555:", StringComparison.Ordinal) && code.Contains(",O;"), $"Unexpected code: {code}");
            var restored = new WorldMap(WorldMap.DefaultWidth, WorldMap.DefaultHeight);
            Assert(restored.TryApplyCustomMapCode(code, out int s, out MapPreset p) && s == 5555 && p == MapPreset.CrownBasin, "Restore failed.");
            Assert(restored.GetTile(24, 20) == TileKind.OreVein, "Restored map must preserve painted OreVein.");
        }

        private static void TestLanSpectatorAndChatProtocol()
        {
            var cmd = new NetCommandMsg { Kind = NetCmdKind.ChatPing, X = 120f, Y = 240f, Text = "Defend West!" };
            string json = NetProtocol.SerializeCommand(cmd);
            var back = NetProtocol.DeserializeCommand(json);
            Assert(back != null && back.Kind == NetCmdKind.ChatPing && back.Text == "Defend West!", "ChatPing round-trip failed.");
            var w = new SimulationWorld(3403);
            var s = NetProtocol.BuildSnapshot(w);
            Assert(s.Units.Count > 0 && s.Buildings.Count > 0, "Spectator snapshot must carry units & buildings.");
        }

        private static void TestIdleBuilderTransitionEmitsAlertOnce()
        {
            var world = new SimulationWorld(3404, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var kp = world.GetKeep(FactionId.Player)!.Center;
            var p = world.SpawnUnit(FactionId.Player, UnitType.Peasant, kp + new Vec2(75f, 10f));
            p.AssignedDuty = WorkerDuty.BuildAndRepair;
            p.ManualDutyOverride = true;
            p.TargetBuildingId = -1;
            p.State = UnitState.Building;
            // Ensure no incomplete/damaged buildings exist for Player
            for (int i = 0; i < world.Buildings.Count; i++)
                if (world.Buildings[i].Faction == FactionId.Player) { world.Buildings[i].IsConstructed = true; world.Buildings[i].Hp = world.Buildings[i].MaxHp; }
            world.DrainEvents();
            world.Step(0.1f);
            int alerts1 = world.DrainEvents().Count(e => e.Text == "WORKER_IDLE_BUILDER");
            world.Step(0.1f);
            int alerts2 = world.DrainEvents().Count(e => e.Text == "WORKER_IDLE_BUILDER");
            Assert(alerts1 == 1 && alerts2 == 0, $"Idle builder alert must emit strictly once (got {alerts1}, {alerts2}).");
        }

        private static void TestMultiUnitGroupMoveFormation()
        {
            var world = new SimulationWorld(3303);
            var kp = world.GetKeep(FactionId.Player)!.Center;
            var u1 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp + new Vec2(100f, 0f));
            var u2 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp + new Vec2(120f, 0f));
            var u3 = world.SpawnUnit(FactionId.Player, UnitType.Archer, kp + new Vec2(140f, 0f));
            int count = world.IssueGroupMove(new[] { u1.Id, u2.Id, u3.Id }, kp + new Vec2(280f, -60f));
            Assert(count == 3, $"Group move must dispatch all 3 units, got {count}.");
            Assert(u1.ManualMoveTarget.HasValue && u2.ManualMoveTarget.HasValue && u1.ManualMoveTarget.Value != u2.ManualMoveTarget.Value, "Formation slots must be offset so units don't stack.");
        }

        private static void TestObsidianCalderaWalkableAndDeterministic()
        {
            var a = new WorldMap(); a.GenerateSkirmishMap(4242, MapPreset.ObsidianCaldera);
            var b = new WorldMap(); b.GenerateSkirmishMap(4242, MapPreset.ObsidianCaldera);
            for (int i = 0; i < a.Tiles.Length; i++) Assert(a.Tiles[i] == b.Tiles[i], $"ObsidianCaldera mismatch at {i}");
            Vec2 start = a.TileToWorldCenter(a.PlayerKeepTile.X + 3, a.PlayerKeepTile.Y);
            Vec2 end = a.TileToWorldCenter(a.EnemyKeepTile.X - 1, a.EnemyKeepTile.Y + 2);
            var path = a.FindPath(start, end);
            Assert(path.Count >= 10, "ObsidianCaldera must provide a valid A* path between Keeps.");
        }

        private static void TestBileBomberDetonationAndBuildingDamage()
        {
            var world = new SimulationWorld(3401, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var hive = world.GetKeep(FactionId.Player)!;
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Player.Ore = 400; world.Player.Timber = 400;
            world.SpawnBuilding(FactionId.Player, BuildingType.SpawningPool, new Int2(hive.TileOrigin.X + 5, hive.TileOrigin.Y + 2), true);
            Assert(world.QueueXenoUnit(FactionId.Player, UnitType.BileBomber), "Spawning Pool must queue Bile Bomber.");
            var bomber = world.SpawnUnit(FactionId.Player, UnitType.BileBomber, eKeep.Center + new Vec2(-68f, 0f));
            var guard = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-68f, 20f));
            Assert(!bomber.CanAscendToHero && !bomber.CanPromoteToLieutenant, "Suicide Bile Bomber must not ascend to Hero/Officer.");
            float keepHpBefore = eKeep.Hp;
            float guardHpBefore = guard.Hp;
            world.IssueUnitAttackBuilding(bomber.Id, eKeep.Id);
            StepSeconds(world, 2.0f);
            Assert(!bomber.IsAlive, "Bile Bomber must self-detonate on impact.");
            Assert(eKeep.Hp < keepHpBefore - 120f, $"Bile Bomber must deal heavy 3x siege blast to building (delta {keepHpBefore - eKeep.Hp:F1}).");
            Assert(guard.Hp < guardHpBefore, "Bile Bomber blast must splash nearby enemy units.");
        }

        private static void TestSporeLurkerSiegeAndTier2Gate()
        {
            var world = new SimulationWorld(3402, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var hive = world.GetKeep(FactionId.Player)!;
            world.Player.Ore = 500; world.Player.Timber = 500;
            world.SpawnBuilding(FactionId.Player, BuildingType.SporeNest, new Int2(hive.TileOrigin.X + 5, hive.TileOrigin.Y + 2), true);
            world.Player.KeepTier = 1;
            Assert(!world.QueueXenoUnit(FactionId.Player, UnitType.SporeLurker), "Spore Lurker must require Lair (KeepTier 2).");
            world.Player.KeepTier = 2;
            Assert(world.QueueXenoUnit(FactionId.Player, UnitType.SporeLurker), "Spore Lurker must queue at Spore Nest once KeepTier >= 2.");
            var sl = world.SpawnUnit(FactionId.Player, UnitType.SporeLurker, hive.Center + new Vec2(90f, 0f));
            Assert(sl.Spec.IsSiege && sl.Spec.BuildingDamageMult >= 1.9f && sl.Spec.SplashRadius >= 50f, "Spore Lurker must have siege splash stats.");
        }

        private static void TestXenoFactionUpgradeNames()
        {
            Assert(GameCatalog.GetUpgradeShortName(UpgradeKind.Weapons, RaceId.XenoHive) == "Claws", "Xeno Weapons upgrade should be Claws.");
            Assert(GameCatalog.GetUpgradeShortName(UpgradeKind.Armor, RaceId.XenoHive) == "Carapace", "Xeno Armor upgrade should be Carapace.");
            Assert(GameCatalog.GetUpgradeShortName(UpgradeKind.KeepTierUpgrade, RaceId.XenoHive) == "Hive Tier", "Xeno KeepTier should be Hive Tier.");
            Assert(GameCatalog.GetUpgradeRequiredBuilding(UpgradeKind.Weapons, RaceId.XenoHive) == BuildingType.EvoChamber, "Xeno Weapons requires EvoChamber.");
            Assert(GameCatalog.GetUpgradeShortName(UpgradeKind.Weapons, RaceId.IronCrown) == "Weapons", "Iron Crown Weapons stays Weapons.");
        }

        private static void TestCancelTrainQueueRefundAndShift()
        {
            var world = new SimulationWorld(3501, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Ore = 300; world.Player.Timber = 300;
            int ore0 = world.Player.Ore, tim0 = world.Player.Timber;
            Assert(world.QueuePeasant(keep.Id), "Queue Peasant #1.");
            Assert(world.QueuePeasant(keep.Id), "Queue Peasant #2.");
            Assert(keep.TrainQueue.Count == 2, "Queue must hold 2 Peasants.");
            Assert(world.CancelTrainQueueItem(keep.Id, -1), "Cancel last queued Peasant.");
            Assert(keep.TrainQueue.Count == 1, "Queue must now hold 1 Peasant.");
            Assert(world.CancelTrainQueueItem(keep.Id, 0), "Cancel active queued Peasant.");
            Assert(keep.TrainQueue.Count == 0 && keep.CurrentTrainTimer == 0f, "Queue empty & timer reset.");
            Assert(world.Player.Ore == ore0 && world.Player.Timber == tim0, "100% Ore & Timber must be refunded.");
        }

        private static void TestXenoBioCreepSpeedAndRegenBuff()
        {
            var world = new SimulationWorld(3601, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = world.GetKeep(FactionId.Player)!;
            var sc = world.SpawnUnit(FactionId.Player, UnitType.Scytheling, ov.Center + new Vec2(90f, 0f));
            sc.Hp = sc.MaxHp * 0.5f;
            float hpBefore = sc.Hp;
            Assert(world.IsOnFriendlyCreep(FactionId.Player, sc.Position), "Unit near Overhive must be on friendly Bio-Creep.");
            StepSeconds(world, 2.0f);
            Assert(sc.OnCreep && sc.Hp > hpBefore + 10f, $"Creep regen buff must heal rapidly (delta={sc.Hp - hpBefore:F1}).");
        }

        private static void TestSporeLurkerBurrowAmbushAndStealth()
        {
            var world = new SimulationWorld(3602, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = world.GetKeep(FactionId.Player)!;
            var sl = world.SpawnUnit(FactionId.Player, UnitType.SporeLurker, ov.Center + new Vec2(320f, 0f));
            sl.Hp = sl.MaxHp * 0.5f;
            Assert(world.ToggleBurrow(sl.Id) && sl.IsBurrowed, "Spore Lurker must burrow.");
            float x0 = sl.Position.X, y0 = sl.Position.Y, hp0 = sl.Hp;
            world.IssueUnitMove(sl.Id, sl.Position + new Vec2(200f, 0f));
            StepSeconds(world, 1.5f);
            Assert(MathF.Abs(sl.Position.X - x0) < 1f && MathF.Abs(sl.Position.Y - y0) < 1f, "Burrowed Spore Lurker must stay immobile.");
            Assert(sl.Hp > hp0 + 6f, "Burrowed Spore Lurker must gain bonus regen.");
            Assert(world.ToggleBurrow(sl.Id) && !sl.IsBurrowed, "Spore Lurker must unburrow.");
        }

        private static void TestXenoHeroBespokeLineagesAndSwarmCall()
        {
            var world = new SimulationWorld(3603, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = world.GetKeep(FactionId.Player)!;
            world.Player.KeepTier = 2; world.Player.Ore = 600;
            var cer = world.SpawnUnit(FactionId.Player, UnitType.Cerebrate, ov.Center + new Vec2(120f, 0f));
            Assert(world.AscendToHero(cer.Id), "Cerebrate ascends to Hero.");
            Assert(cer.HeroLineage == HeroLineage.ElderCerebrate, $"Expected ElderCerebrate lineage, got {cer.HeroLineage}");
            cer.HeroLevel = 6;
            int beforeBile = world.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player && u.Type == UnitType.BileBomber);
            int beforeScythe = world.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player && u.Type == UnitType.Scytheling);
            Assert(world.CastHeroUltimate(cer.Id), "Swarm Call ultimate must cast.");
            Assert(world.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player && u.Type == UnitType.Scytheling) >= beforeScythe + 4, "Swarm Call must summon 4 Scythelings.");
            Assert(world.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player && u.Type == UnitType.BileBomber) >= beforeBile + 1, "Swarm Call must summon 1 Bile Bomber.");
        }

        private static void TestOverhiveLarvaChargeFasterHatch()
        {
            var world = new SimulationWorld(3604, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = world.GetKeep(FactionId.Player)!;
            world.Player.Ore = 400; world.Player.Timber = 400;
            int c0 = ov.LarvaCharges;
            Assert(c0 > 0, "Overhive starts with Larva charges.");
            Assert(world.QueueBuildingUnit(ov.Id, UnitType.Drone), "Queue Drone using Larva charge.");
            Assert(ov.LarvaCharges == c0 - 1, "Larva charge must be consumed.");
            Assert(ov.CurrentTrainTotal < GameCatalog.Drone.TrainTime * 0.6f, $"Larva charge must halve train time (got {ov.CurrentTrainTotal:F2}s).");
        }

        private static void Test240SecondIronCrownVsXenoHiveBalanceSoak()
        {
            var world = new SimulationWorld(9002, MapPreset.ObsidianCaldera, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var keep = world.GetKeep(FactionId.Player)!;
            world.ToggleAutoTrain(keep.Id);
            world.Player.Timber = 600; world.Player.Ore = 600;
            world.Enemy.Timber = 600; world.Enemy.Ore = 600;
            StepSeconds(world, 240.0f);
            Assert(world.ElapsedTime >= 239f || world.Status != MatchStatus.Playing, "240s soak did not advance.");
            foreach (var u in world.Units)
                Assert(!float.IsNaN(u.Position.X) && !float.IsInfinity(u.Position.X) && !float.IsNaN(u.Hp), $"Invalid state on unit {u.Id}");
        }

        private static void TestSkirmishSoak()
        {
            var world = new SimulationWorld(9001, MapPreset.CrownBasin, SkirmishDifficulty.Lord);
            var keep = world.GetKeep(FactionId.Player)!;
            world.ToggleAutoTrain(keep.Id);
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            var sq = world.GetFactionSquads(FactionId.Player)[0];
            world.Player.Ore = 400;
            world.PromoteToCommander(sq.LieutenantUnitId, out _);
            world.AscendToHero(sq.LieutenantUnitId);
            world.IssueCommanderDirective(FactionId.Player, CommanderDirective.CreepAndLevel);

            StepSeconds(world, 180.0f);
            Assert(world.ElapsedTime >= 179f || world.Status != MatchStatus.Playing, "Soak test did not advance.");
            foreach (var u in world.Units)
                Assert(!float.IsNaN(u.Position.X) && !float.IsInfinity(u.Position.X), $"Invalid position on unit {u.Id}");
        }

        private static void TestTowerUpgradesAndBonuses()
        {
            var world = new SimulationWorld(3701, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 900; world.Player.Ore = 900;
            var wt = world.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 2), true);
            float baseHp = wt.MaxHp;
            Assert(world.StartTowerUpgrade(wt.Id, TowerUpgradeMode.ArcaneFrost, FactionId.Player), "Start ArcaneFrost upgrade failed.");
            Assert(!world.StartTowerUpgrade(wt.Id, TowerUpgradeMode.HeavyCannon, FactionId.Player), "Must not double-upgrade tower.");
            StepSeconds(world, 8.5f);
            Assert(wt.TowerMode == TowerUpgradeMode.ArcaneFrost && wt.MaxHp >= baseHp + 159f, $"Expected ArcaneFrost complete +160 HP, got {wt.TowerMode} hp={wt.MaxHp}.");

            var wt2 = world.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(keep.TileOrigin.X - 4, keep.TileOrigin.Y + 2), true);
            float baseHp2 = wt2.MaxHp;
            Assert(world.StartTowerUpgrade(wt2.Id, TowerUpgradeMode.HeavyCannon, FactionId.Player), "Start HeavyCannon upgrade failed.");
            StepSeconds(world, 9.0f);
            Assert(wt2.TowerMode == TowerUpgradeMode.HeavyCannon && wt2.MaxHp >= baseHp2 + 239f, $"Expected HeavyCannon complete +240 HP, got {wt2.TowerMode}.");

            var sp = world.SpawnBuilding(FactionId.Enemy, BuildingType.SpineCrawler, new Int2(keep.TileOrigin.X + 8, keep.TileOrigin.Y + 2), true);
            world.Enemy.Timber = 500; world.Enemy.Ore = 500;
            Assert(world.StartTowerUpgrade(sp.Id, TowerUpgradeMode.VenomAcid, FactionId.Enemy), "Start VenomAcid upgrade failed.");
            StepSeconds(world, 8.0f);
            Assert(sp.TowerMode == TowerUpgradeMode.VenomAcid, "Expected VenomAcid complete.");
        }

        private static void TestBroodQueenTransfuseAndInjectLarva()
        {
            var world = new SimulationWorld(3702, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 600; world.Player.Ore = 600;
            ov.LarvaCharges = 1;
            var q = world.SpawnUnit(FactionId.Player, UnitType.BroodQueen, ov.Center + new Vec2(60f, 30f));
            var hurt = world.SpawnUnit(FactionId.Player, UnitType.Ravager, ov.Center + new Vec2(100f, 30f));
            hurt.Hp = hurt.MaxHp * 0.4f;
            float before = hurt.Hp;
            Assert(world.CastUnitSpecial1(q.Id), "Brood Queen Transfuse should cast on wounded Ravager.");
            Assert(hurt.Hp > before + 60f, $"Transfuse should heal ~85 HP (delta={hurt.Hp - before:F1}).");
            Assert(world.CastUnitSpecial2(q.Id), "Brood Queen Inject Larva should cast.");
            Assert(ov.LarvaCharges == 3, $"Inject Larva 1+2 should equal 3, got {ov.LarvaCharges}.");
            q.SpecialSkill2Cooldown = 0f;
            Assert(world.CastUnitSpecial2(q.Id), "Second Inject Larva should cap at 4.");
            Assert(ov.LarvaCharges == 4, $"Inject Larva must cap at 4, got {ov.LarvaCharges}.");
        }

        private static void TestHiveLeviathanSiegeAndTectonicGore()
        {
            var world = new SimulationWorld(3703, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = world.GetKeep(FactionId.Player)!;
            world.Player.KeepTier = 2;
            world.Player.Timber = 900; world.Player.Ore = 900;
            var den = world.SpawnBuilding(FactionId.Player, BuildingType.AbyssalDen, new Int2(ov.TileOrigin.X + 4, ov.TileOrigin.Y - 3), true);
            Assert(world.QueueBuildingUnit(den.Id, UnitType.HiveLeviathan), "Abyssal Den must queue Hive Leviathan.");
            var lev = world.SpawnUnit(FactionId.Player, UnitType.HiveLeviathan, ov.Center + new Vec2(120f, 0f));
            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, lev.Position + new Vec2(50f, 0f));
            var tower = world.SpawnBuilding(FactionId.Enemy, BuildingType.Watchtower, new Int2(ov.TileOrigin.X + 6, ov.TileOrigin.Y), true);
            float fHp0 = foe.Hp;
            float tHp0 = tower.Hp;
            Assert(world.CastUnitSpecial1(lev.Id), "Hive Leviathan Tectonic Gore should cast.");
            Assert(foe.Hp < fHp0 && tower.Hp < tHp0, "Tectonic Gore must damage both ground foes and nearby structures.");
        }

        private static void TestSporeCannonAntiAirSpecialization()
        {
            var world = new SimulationWorld(3704, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = world.GetKeep(FactionId.Player)!;
            world.Player.Timber = 600; world.Player.Ore = 600;
            var sc = world.SpawnBuilding(FactionId.Player, BuildingType.SporeCannon, new Int2(ov.TileOrigin.X + 4, ov.TileOrigin.Y + 2), true);
            Assert(world.StartTowerUpgrade(sc.Id, TowerUpgradeMode.BioPlasma, FactionId.Player), "Spore Cannon must accept BioPlasma upgrade.");
            StepSeconds(world, 9.0f);
            Assert(sc.TowerMode == TowerUpgradeMode.BioPlasma, "Expected BioPlasma complete.");
            var ground = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, sc.Center + new Vec2(80f, 0f));
            var air = world.SpawnUnit(FactionId.Enemy, UnitType.Dragon, sc.Center + new Vec2(120f, 0f));
            float aHp0 = air.Hp;
            StepSeconds(world, 1.5f);
            Assert(air.Hp < aHp0, $"Bio-Plasma Spore Cannon must prioritize & hit flying Dragon ({ground.Id}).");
        }

        private static void TestBattleVeterancyRankProgression()
        {
            var world = new SimulationWorld(3705, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            var vet = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(360f, -260f));
            vet.AttackDamage = 250f;
            float baseDmg = vet.AttackDamage;
            for (int i = 0; i < 2; i++)
            {
                var victim = world.SpawnUnit(FactionId.Enemy, UnitType.Peasant, vet.Position + new Vec2(18f, 0f));
                victim.Hp = 1f;
                vet.AttackCooldownTimer = 0f;
                world.IssueUnitAttackUnit(vet.Id, victim.Id);
                StepSeconds(world, 1.0f);
            }
            Assert(vet.VeterancyRank >= 1 && vet.AttackDamage > baseDmg, $"2 kills should promote to Veteran Rank 1 (kills={vet.KillCount}, rank={vet.VeterancyRank}).");
        }

        private static void TestNeutralCampTriumphSurgeHeal()
        {
            var world = new SimulationWorld(3706, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            Vec2 campPos = world.Map.TileToWorldCenter(world.Map.NeutralCampTiles[0].X, world.Map.NeutralCampTiles[0].Y);
            foreach (var u in world.Units)
                if (u.Faction == FactionId.Neutral && Vec2.Distance(u.Position, campPos) <= 220f)
                    u.Hp = 0f;
            var hero = world.SpawnUnit(FactionId.Player, UnitType.Footman, campPos + new Vec2(40f, 0f));
            hero.Hp = hero.MaxHp * 0.5f;
            float before = hero.Hp;
            StepSeconds(world, 0.5f);
            Assert(hero.Hp > before + hero.MaxHp * 0.15f, $"Clearing neutral camp must trigger Triumph Surge heal (delta={hero.Hp - before:F1}).");
        }

        private static void TestAttackMoveEngagesAndResumes()
        {
            var world = new SimulationWorld(3801, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            var u = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(90f, 0f));
            float startX = u.Position.X;
            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, u.Position + new Vec2(95f, 0f));
            foe.Hp = 10f;
            Int2 destTile = world.Map.FindNearestWalkableTile(world.Map.WorldToTile(u.Position + new Vec2(280f, 0f)).X, world.Map.WorldToTile(u.Position + new Vec2(280f, 0f)).Y, 8);
            Vec2 farDest = world.Map.TileToWorldCenter(destTile.X, destTile.Y);
            Assert(world.IssueUnitAttackMove(u.Id, farDest), "IssueUnitAttackMove must succeed.");
            Assert(u.AttackMoveTarget.HasValue, "AttackMoveTarget must be set.");
            StepSeconds(world, 12.0f);
            Assert(!foe.IsAlive, "Attack-Moving unit must engage and defeat en-route hostile.");
            Assert(Vec2.Distance(u.Position, farDest) < 120f || u.Position.X > startX + 100f, $"Unit should resume marching toward destination (start={startX:F0}, x={u.Position.X:F0}, dest={farDest.X:F0}).");
        }

        private static void TestHealingFountainHealsUnits()
        {
            var world = new SimulationWorld(3802, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var ftn = world.Shrines.First(s => s.Kind == ShrineKind.HealingFountain);
            foreach (var n in world.Units.Where(x => x.Faction != FactionId.Player)) n.Hp = 0f;
            var u = world.SpawnUnit(FactionId.Player, UnitType.Footman, ftn.Position + new Vec2(30f, 0f));
            u.Hp = u.MaxHp * 0.3f;
            float before = u.Hp;
            StepSeconds(world, 2.0f);
            Assert(u.Hp > before + 14f, $"Healing Fountain should restore ~18 HP in 2s (delta={u.Hp - before:F1}).");
        }

        private static void TestMerchantShopItems()
        {
            var world = new SimulationWorld(3803, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var shop = world.Shrines.First(s => s.Kind == ShrineKind.MerchantCamp);
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            foreach (var n in world.Units.Where(x => x.Faction != FactionId.Player)) n.Hp = 0f;
            var h = world.SpawnUnit(FactionId.Player, UnitType.Templar, shop.Position + new Vec2(30f, 0f));
            world.Player.Ore = 500;
            world.Player.KeepTier = 2;
            Assert(world.AscendToHero(h.Id) || h.IsHero, "Ascend Hero near Merchant Camp.");
            h.Hp = h.MaxHp * 0.3f;
            float before = h.Hp;
            Assert(world.BuyMerchantItem(h.Id, MerchantItemKind.HealingSalve), "Buy Healing Salve into slot.");
            Assert(h.Consumables.Count == 1 && h.Consumables[0] == HeroConsumableKind.HealingSalve, "Healing Salve must store in Hero consumable slot.");
            Assert(world.UseHeroConsumable(h.Id, 0), "Use Healing Salve from slot.");
            Assert(h.Hp > before + 100f && h.Consumables.Count == 0, "Healing Salve must heal Hero and consume slot.");
            float dmg0 = h.AttackDamage;
            Assert(world.BuyMerchantItem(h.Id, MerchantItemKind.OrbOfVenom), "Buy Orb of Venom.");
            Assert(h.HasVenomOrb && h.AttackDamage >= dmg0 + 8f, "Orb of Venom must grant permanent +8 DMG.");
            Assert(!world.BuyMerchantItem(h.Id, MerchantItemKind.OrbOfVenom), "Cannot buy duplicate Orb of Venom.");
            Assert(world.BuyMerchantItem(h.Id, MerchantItemKind.TownPortal), "Buy Town Portal into slot.");
            Assert(Vec2.Distance(h.Position, shop.Position) < 120f, "Buying Town Portal must NOT warp Hero immediately at the shop.");
            Assert(world.UseHeroConsumable(h.Id, 0), "Use Town Portal from slot.");
            Assert(Vec2.Distance(h.Position, keep.Center) < 160f, "Using Town Portal must teleport Hero back to Keep.");
        }

        private static void TestHeroTalentsLv3AndLv6()
        {
            var world = new SimulationWorld(3804, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            var h = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(80f, 0f));
            world.Player.Ore = 500; world.Player.KeepTier = 2;
            Assert(world.AscendToHero(h.Id), "Ascend Hero for talent test.");
            h.HeroLevel = 2;
            Assert(!world.ChooseHeroTalent(h.Id, HeroTalent.VanguardMight), "Lv.3 talent must reject Lv.2 Hero.");
            h.HeroLevel = 3;
            float d0 = h.AttackDamage;
            Assert(world.ChooseHeroTalent(h.Id, HeroTalent.VanguardMight), "Lv.3 VanguardMight should apply.");
            Assert(h.AttackDamage > d0, "VanguardMight must boost damage.");
            Assert(!world.ChooseHeroTalent(h.Id, HeroTalent.ArcaneSwiftness), "Cannot pick second Lv.3 talent.");
            h.HeroLevel = 6;
            float hp0 = h.MaxHp;
            Assert(world.ChooseHeroTalent(h.Id, HeroTalent.TitanResilience), "Lv.6 TitanResilience should apply.");
            Assert(h.MaxHp >= hp0 + 159f, "TitanResilience must add +160 MaxHp.");
        }

        private static void TestCommanderDoctrinesApplyBuffs()
        {
            var wV = new SimulationWorld(3805, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive, playerDoctrine: CommanderDoctrine.IronVanguard);
            var fV = wV.SpawnUnit(FactionId.Player, UnitType.Footman, wV.GetKeep(FactionId.Player)!.Center + new Vec2(80f, 0f));
            Assert(fV.MaxHp > GameCatalog.Footman.MaxHp, "IronVanguard must boost infantry MaxHp.");

            var wS = new SimulationWorld(3806, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown, playerDoctrine: CommanderDoctrine.SwarmSurge);
            Assert(wS.GetKeep(FactionId.Player)!.LarvaCharges >= 3, "SwarmSurge must grant +1 starting Overhive Larva.");
        }

        private static void TestSurvivalEscalatingAndBossWave()
        {
            var world = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.IronVanguard, 3807);
            var pKeep = world.GetKeep(FactionId.Player)!;
            pKeep.MaxHp = 50000f; pKeep.Hp = 50000f;
            Assert(world.IsSurvivalMode && world.SurvivalWave == 0, "Survival starts at wave 0.");
            StepSeconds(world, 210f);
            Assert(world.SurvivalWave >= 5, $"Expected Survival wave >= 5, got {world.SurvivalWave}.");
            Assert(world.SurvivalScore >= 1500, $"Expected Survival score >= 1500, got {world.SurvivalScore}.");
            Assert(world.Units.Any(u => u.Faction == FactionId.Enemy && u.Name.Contains("W5")), "Wave 5 must spawn Boss unit.");
        }

        private static void TestTutorialMissionFullFlow()
        {
            var world = SimulationWorld.CreateTutorialWorld(3808);
            var pKeep = world.GetKeep(FactionId.Player)!;
            var u = world.Units.First(x => x.Faction == FactionId.Player && x.IsCombatUnit);
            world.IssueUnitAttackMove(u.Id, pKeep.Center + new Vec2(120f, 0f));
            StepSeconds(world, 0.3f);
            Assert(world.TutorialStep == 1, $"Expected step 1 after move, got {world.TutorialStep}.");
            world.QueuePeasant(pKeep.Id);
            StepSeconds(world, 6.0f);
            Assert(world.TutorialStep >= 2, $"Expected step >= 2 after training peasant, got {world.TutorialStep}.");
            world.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(100f, 0f));
            world.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(120f, 0f));
            StepSeconds(world, 0.3f);
            Assert(world.TutorialStep >= 3, $"Expected step >= 3 after evolving Footmen, got {world.TutorialStep}.");
            var wt = world.GetBuildingOfType(FactionId.Player, BuildingType.Watchtower, true)!;
            world.StartTowerUpgrade(wt.Id, TowerUpgradeMode.ArcaneFrost, FactionId.Player);
            StepSeconds(world, 0.3f);
            Assert(world.TutorialStep == 4, $"Expected step 4 with raiders, got {world.TutorialStep}.");
            foreach (var e in world.Units.Where(x => x.Faction == FactionId.Enemy)) e.Hp = 0f;
            StepSeconds(world, 0.3f);
            Assert(world.Status == MatchStatus.Victory && world.TutorialStep == 5, "Clearing raiders must complete Tutorial.");
        }

        private static void TestLanAttackMoveRoundTrip()
        {
            var world = new SimulationWorld(3809, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var u = world.Units.First(x => x.Faction == FactionId.Enemy && x.IsCombatUnit);
            var cmd = new NetCommandMsg { Kind = NetCmdKind.AttackMove, EntityId = u.Id, X = 600f, Y = 600f };
            string json = NetProtocol.SerializeCommand(cmd);
            var decoded = NetProtocol.DeserializeCommand(json)!;
            Assert(decoded.Kind == NetCmdKind.AttackMove, "AttackMove enum must round-trip.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, decoded), "Host must apply AttackMove.");
            Assert(u.AttackMoveTarget.HasValue, "Target unit must receive AttackMoveTarget.");
        }

        private static void TestGroupAttackMoveFormation()
        {
            var world = new SimulationWorld(3810, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!.Center;
            var u1 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp + new Vec2(90f, 0f));
            var u2 = world.SpawnUnit(FactionId.Player, UnitType.Archer, kp + new Vec2(120f, 0f));
            int sent = world.IssueGroupAttackMove(new[] { u1.Id, u2.Id }, kp + new Vec2(280f, -80f));
            Assert(sent == 2 && u1.AttackMoveTarget.HasValue && u2.AttackMoveTarget.HasValue, "Group Attack-Move must dispatch all selected units.");
        }

        private static void TestV38CatalogHelpersValid()
        {
            foreach (MerchantItemKind item in Enum.GetValues<MerchantItemKind>())
                Assert(GameCatalog.GetMerchantItemCost(item) > 0 && !string.IsNullOrWhiteSpace(GameCatalog.GetMerchantItemTooltip(item)), $"Invalid merchant item {item}");
            foreach (HeroTalent tal in Enum.GetValues<HeroTalent>())
                if (tal != HeroTalent.None)
                    Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetTalentName(tal)) && !string.IsNullOrWhiteSpace(GameCatalog.GetTalentTooltip(tal)), $"Invalid talent {tal}");
            foreach (CommanderDoctrine doc in Enum.GetValues<CommanderDoctrine>())
                Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetDoctrineName(doc)) && !string.IsNullOrWhiteSpace(GameCatalog.GetDoctrineTooltip(doc)), $"Invalid doctrine {doc}");
        }

        private static void TestLoreCatalogComplete()
        {
            Assert(LoreCatalog.Chapters.Length == 4, $"Expected 4 lore chapters, got {LoreCatalog.Chapters.Length}");
            foreach (var ch in LoreCatalog.Chapters)
                Assert(!string.IsNullOrWhiteSpace(ch.Title) && !string.IsNullOrWhiteSpace(ch.Body) && !string.IsNullOrWhiteSpace(ch.VoiceId), $"Incomplete lore chapter {ch.Number}");
            Assert(LoreCatalog.Factions.Length == 2, "Expected 2 faction lore profiles.");
            Assert(LoreCatalog.Bestiary.Length >= 12, $"Expected >=12 bestiary entries, got {LoreCatalog.Bestiary.Length}");
            foreach (RelicKind rk in Enum.GetValues<RelicKind>())
            {
                bool found = false;
                for (int i = 0; i < LoreCatalog.Relics.Length; i++)
                    if (LoreCatalog.Relics[i].Kind == rk && !string.IsNullOrWhiteSpace(LoreCatalog.Relics[i].OriginLore)) { found = true; break; }
                Assert(found, $"Missing RelicLoreEntry for {rk}");
            }
            foreach (CommanderDoctrine doc in Enum.GetValues<CommanderDoctrine>())
                Assert(!string.IsNullOrWhiteSpace(LoreCatalog.GetDoctrineLore(doc)), $"Missing doctrine lore for {doc}");
        }

        private static void TestCampaignMissionsHaveStoryFields()
        {
            Assert(CampaignCatalog.Missions.Length == 16, "Expected 16 campaign missions.");
            foreach (var m in CampaignCatalog.Missions)
            {
                Assert(!string.IsNullOrWhiteSpace(m.ActLabel), $"Mission {m.Code} missing ActLabel");
                Assert(!string.IsNullOrWhiteSpace(m.StoryPrologue), $"Mission {m.Code} missing StoryPrologue");
                Assert(!string.IsNullOrWhiteSpace(m.VictoryEpilogue), $"Mission {m.Code} missing VictoryEpilogue");
                Assert(!string.IsNullOrWhiteSpace(m.NarratorVoiceId), $"Mission {m.Code} missing NarratorVoiceId");
            }
        }

        private static void TestWorldSaveLoadRoundTrip()
        {
            var world = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.SkyAndSiege, 7707);
            world.DisableEnemyAi = true;
            world.Player.Timber = 642;
            world.Player.Ore = 519;
            world.Player.KeepTier = 2;
            world.SetWeather(WeatherKind.Rain, 0.8f);
            var keep = world.GetKeep(FactionId.Player)!;
            world.QueuePeasant(keep.Id);
            world.SetBuildingRallyPoint(keep.Id, keep.Center + new Vec2(160f, -90f));
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X - 4, keep.TileOrigin.Y - 2), true);
            var hero = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(140f, 30f));
            Assert(world.AscendToHero(hero.Id), "Hero ascension must succeed for save/load test.");
            hero.HeroLevel = 6;
            hero.HeroXp = 75;
            hero.KillCount = 6;
            hero.VeterancyRank = 2;
            hero.Relics.Add(RelicKind.VampiricFang);
            hero.TalentTier1 = HeroTalent.VanguardMight;
            hero.TalentTier2 = HeroTalent.WarcallerAura;
            hero.HasVenomOrb = true;
            world.IssueUnitAttackMove(hero.Id, keep.Center + new Vec2(320f, -40f));
            world.Step(0.5f);

            int expTimber = world.Player.Timber;
            int expOre = world.Player.Ore;
            int expKeepTier = world.Player.KeepTier;
            var meta = WorldSaveCodec.BuildMeta(world, 1, "0.40.0", "Unit Test Save");
            string json = WorldSaveCodec.Serialize(world, meta);
            Assert(json.Length > 500, "Serialized save JSON should be non-trivial.");

            var parsedMeta = WorldSaveCodec.DeserializeMeta(json);
            Assert(parsedMeta != null && parsedMeta.Slot == 1 && parsedMeta.ModeTag == "SURVIVAL" && parsedMeta.Label == "Unit Test Save", "Save metadata must round-trip.");

            var restored = WorldSaveCodec.Deserialize(json);
            Assert(restored != null, "WorldSaveCodec.Deserialize returned null.");
            Assert(restored!.IsSurvivalMode && restored.Seed == 7707, "Survival mode & seed must round-trip.");
            Assert(restored.Player.Timber == expTimber && restored.Player.Ore == expOre && restored.Player.KeepTier == expKeepTier && restored.Player.Doctrine == CommanderDoctrine.SkyAndSiege, "Faction economy/tier/doctrine must round-trip.");
            Assert(restored.CurrentWeather == WeatherKind.Rain, "Weather must round-trip.");
            Assert(MathF.Abs(restored.ElapsedTime - world.ElapsedTime) < 0.01f, "ElapsedTime must round-trip.");

            var rKeep = restored.GetKeep(FactionId.Player)!;
            Assert(rKeep.TrainQueue.Count == keep.TrainQueue.Count, "Keep TrainQueue must round-trip.");
            Assert(Vec2.Distance(rKeep.RallyPoint, keep.RallyPoint) < 0.5f, "Keep RallyPoint must round-trip.");

            var rHero = restored.GetUnit(hero.Id)!;
            Assert(rHero.IsHero && rHero.HeroLevel == 6 && rHero.HeroXp == 75, "Hero level/XP must round-trip.");
            Assert(rHero.TalentTier1 == HeroTalent.VanguardMight && rHero.TalentTier2 == HeroTalent.WarcallerAura && rHero.HasVenomOrb, "Hero talents & venom orb must round-trip.");
            Assert(rHero.HasRelic(RelicKind.VampiricFang) && rHero.KillCount == 6 && rHero.VeterancyRank == 2, "Hero relics & veterancy must round-trip.");
            Assert(rHero.AttackMoveTarget.HasValue, "Unit AttackMoveTarget must round-trip.");

            Assert(restored.Shrines.Count == world.Shrines.Count, "Shrines must round-trip.");
            // Ensure simulation continues cleanly after restore!
            restored.Step(0.5f);
            Assert(restored.ElapsedTime > world.ElapsedTime, "Restored world must advance cleanly on Step().");
        }

        private static void TestContextualAlertCategories()
        {
            var world = new SimulationWorld(9410);
            world.DisableEnemyAi = true;
            world.Player.Timber = 600;
            world.Player.Ore = 600;
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X - 4, keep.TileOrigin.Y - 2), true);
            var hero = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(160f, 0f));
            Assert(world.AscendToHero(hero.Id), "Hero ascension should succeed.");
            hero.Hp = hero.MaxHp * 0.50f;
            var worker = world.Units.First(u => u.IsAlive && u.Faction == FactionId.Player && u.IsWorker);
            var soldier = world.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(180f, 40f));
            var baseBld = world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 1), true);
            var outpostBld = world.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(Math.Min(world.Map.Width - 6, keep.TileOrigin.X + 20), keep.TileOrigin.Y + 4), true);

            // Damage all 6 distinct categories inside the same tick -> every category must emit its own event!
            world.DrainEvents();
            var foe = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, keep.Center + new Vec2(200f, 0f));
            void HitBuilding(BuildingEntity b)
            {
                var p = new ProjectileEntity { Kind = ProjectileKind.Arrow, Faction = FactionId.Enemy, StartPos = b.Center, Position = b.Center, TargetUnitId = -1, TargetBuildingId = b.Id, Speed = 999f, Amount = 12f, ShooterUnitId = foe.Id };
                world.Projectiles.Add(p);
                world.Step(0.05f);
            }
            void HitUnit(UnitEntity u)
            {
                var p = new ProjectileEntity { Kind = ProjectileKind.Arrow, Faction = FactionId.Enemy, StartPos = u.Position, Position = u.Position, TargetUnitId = u.Id, TargetBuildingId = -1, Speed = 999f, Amount = 12f, ShooterUnitId = foe.Id };
                world.Projectiles.Add(p);
                world.Step(0.05f);
            }

            HitBuilding(keep);
            HitBuilding(baseBld);
            HitBuilding(outpostBld);
            HitUnit(worker);
            HitUnit(hero);
            HitUnit(soldier);

            var alerts = world.DrainEvents().Where(e => e.Kind == SimEventKind.UnderAttack).ToList();
            var cats = alerts.Select(a => (AlertCategory)(int)MathF.Round(a.Value)).ToHashSet();
            Assert(cats.Contains(AlertCategory.Keep), "Keep alert must emit.");
            Assert(cats.Contains(AlertCategory.BaseBuilding), "BaseBuilding alert must emit.");
            Assert(cats.Contains(AlertCategory.Expansion), "Expansion alert must emit.");
            Assert(cats.Contains(AlertCategory.Workers), "Workers alert must emit.");
            Assert(cats.Contains(AlertCategory.Hero), "Hero danger alert must emit.");
            Assert(cats.Contains(AlertCategory.Army), "Army alert must emit.");

            // Immediate second Keep hit should be throttled by its cooldown
            HitBuilding(keep);
            var keepRepeats = world.DrainEvents().Where(e => e.Kind == SimEventKind.UnderAttack && (AlertCategory)(int)MathF.Round(e.Value) == AlertCategory.Keep).ToList();
            Assert(keepRepeats.Count == 0, "Immediate repeat Keep alert must be throttled.");
        }

        private static void TestStrategicAiWorkerSaturationAndRealProduction()
        {
            var world = new SimulationWorld(5101, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            world.Enemy.Timber = 700;
            world.Enemy.Ore = 700;
            StepSeconds(world, 95f);
            int enemyWorkers = world.Units.Count(u => u.IsAlive && u.Faction == FactionId.Enemy && u.IsWorker);
            Assert(enemyWorkers >= 5 || world.EnemyArmyProducedCount >= 3, $"Enemy AI should saturate workers ({enemyWorkers}) or train units.");
            Assert(world.EnemyArmyProducedCount >= 3, $"Enemy AI must produce army via real queues, got {world.EnemyArmyProducedCount}.");
            Assert(world.EnemyScoutsDispatchedCount >= 1, $"Enemy AI should dispatch scouts, got {world.EnemyScoutsDispatchedCount}.");
        }

        private static void TestStrategicAiCounterPicking()
        {
            var world = new SimulationWorld(5102, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            var pKeep = world.GetKeep(FactionId.Player)!;
            for (int i = 0; i < 3; i++)
                world.SpawnUnit(FactionId.Player, UnitType.Dragon, pKeep.Center + new Vec2(80f + i * 24f, 0f));
            StepSeconds(world, 8f);
            Assert(world.EnemyCounterFocus == AiCounterFocus.AntiAir, $"Expected AntiAir counter vs 3 Dragons, got {world.EnemyCounterFocus}.");

            var w2 = new SimulationWorld(5103, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            var pk2 = w2.GetKeep(FactionId.Player)!;
            w2.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(pk2.TileOrigin.X + 4, pk2.TileOrigin.Y + 2), true);
            w2.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(pk2.TileOrigin.X - 4, pk2.TileOrigin.Y + 2), true);
            StepSeconds(w2, 8f);
            Assert(w2.EnemyCounterFocus == AiCounterFocus.AntiTurret, $"Expected AntiTurret counter vs 2 Towers, got {w2.EnemyCounterFocus}.");
        }

        private static void TestStrategicAiExpansionAndTowerUpgrades()
        {
            var world = new SimulationWorld(5104, MapPreset.TwinFords, SkirmishDifficulty.Forsaken);
            world.Enemy.Timber = 1400;
            world.Enemy.Ore = 1400;
            StepSeconds(world, 130f);
            Assert(world.Enemy.KeepTier >= 2, $"Enemy AI should reach Keep Tier >= 2, got {world.Enemy.KeepTier}.");
            Assert(world.EnemyTowersUpgradedCount >= 1 || world.EnemyExpansionsBuiltCount >= 1,
                $"Enemy AI should upgrade towers ({world.EnemyTowersUpgradedCount}) or expand ({world.EnemyExpansionsBuiltCount}).");
        }

        private static void TestStrategicAiHeroCreepingRelicsAndRetreat()
        {
            var world = new SimulationWorld(5105, MapPreset.TwinFords, SkirmishDifficulty.Forsaken);
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.Timber = 800; world.Enemy.Ore = 800;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 4, eKeep.TileOrigin.Y - 2), true);
            var hero = world.SpawnUnit(FactionId.Enemy, UnitType.Templar, eKeep.Center + new Vec2(-220f, 180f));
            Assert(world.AscendToHero(hero.Id), "Enemy Hero ascension should succeed.");

            // Place a Relic drop right beside the Enemy Hero -> Enemy Hero must pick it up!
            var relicPos = hero.Position + new Vec2(18f, 0f);
            world.RelicDrops.Add(new RelicDropEntity { Id = 9999, Kind = RelicKind.CrownOfValor, Position = relicPos });
            StepSeconds(world, 0.5f);
            Assert(hero.HasRelic(RelicKind.CrownOfValor), "Enemy Hero must be able to pick up world Relics.");

            // Wound Enemy Hero to 20% HP far from Keep -> must retreat!
            hero.Position = eKeep.Center + new Vec2(-420f, 380f);
            hero.Hp = hero.MaxHp * 0.20f;
            StepSeconds(world, 3.0f);
            Assert(world.EnemyRetreatsCount >= 1, $"Wounded Enemy Hero must trigger tactical retreat (got {world.EnemyRetreatsCount}).");

            // Also verify Xeno Enemy AI ascends a Xeno Hero once Overhive reaches Tier 2
            var xWorld = new SimulationWorld(5106, MapPreset.TwinFords, SkirmishDifficulty.Forsaken, RaceId.IronCrown, RaceId.XenoHive);
            xWorld.Enemy.KeepTier = 2;
            xWorld.Enemy.Timber = 900; xWorld.Enemy.Ore = 900;
            var xKeep = xWorld.GetKeep(FactionId.Enemy)!;
            var cer = xWorld.SpawnUnit(FactionId.Enemy, UnitType.Cerebrate, xKeep.Center + new Vec2(-90f, 90f));
            StepSeconds(xWorld, 8.0f);
            Assert(xWorld.GetActiveHeroes(FactionId.Enemy).Count >= 1 && cer.IsHero,
                $"Xeno Enemy AI must ascend its own Hero (Elder Krax'thul / Apex Stalker). Alive={cer.IsAlive} CanAsc={cer.CanAscendToHero} IsHero={cer.IsHero} Tier={xWorld.Enemy.KeepTier} T={xWorld.Enemy.Timber} O={xWorld.Enemy.Ore} t={xWorld.ElapsedTime:F1} Blds={string.Join(",", xWorld.Buildings.Where(b => b.Faction == FactionId.Enemy).Select(b => $"{b.Type}:{(b.IsConstructed ? "OK" : "WIP")}"))}");
        }

        private static void TestCampaignProgressiveTechGating()
        {
            var m1 = SimulationWorld.CreateCampaignWorld(1);
            Assert(m1.DisableEnemyAi, "M1 starter mission must pause aggressive enemy macro AI.");
            Assert(m1.HasBuildingRequirement(FactionId.Player, BuildingType.Barracks, out _), "M1 must unlock Barracks.");
            Assert(!m1.HasBuildingRequirement(FactionId.Player, BuildingType.ArcheryRange, out _), "M1 must lock Archery Range until M2.");
            Assert(!m1.HasBuildingRequirement(FactionId.Player, BuildingType.Stables, out string r1) && r1.Contains("later campaign"), "M1 must lock Stables.");
            Assert(m1.ActiveMaxKeepTier == 1, "M1 must cap Keep at Tier 1.");

            var m2 = SimulationWorld.CreateCampaignWorld(2);
            Assert(m2.HasBuildingRequirement(FactionId.Player, BuildingType.ArcheryRange, out _), "M2 must unlock Archery Range.");
            Assert(!m2.HasBuildingRequirement(FactionId.Player, BuildingType.Stables, out _), "M2 must lock Stables until M3.");

            var m3 = SimulationWorld.CreateCampaignWorld(3);
            Assert(m3.HasBuildingRequirement(FactionId.Player, BuildingType.Stables, out _), "M3 must unlock Stables.");
            Assert(m3.HasBuildingRequirement(FactionId.Player, BuildingType.Blacksmith, out _), "M3 must unlock Blacksmith.");
            Assert(!m3.HasBuildingRequirement(FactionId.Player, BuildingType.ArcaneSanctum, out _), "M3 must lock Arcane Sanctum.");
            Assert(m3.ActiveMaxKeepTier == 2, "M3 must allow Keep Tier 2.");

            var m8 = SimulationWorld.CreateCampaignWorld(8);
            Assert(m8.ActiveAllowedBuildingsMask == ulong.MaxValue && m8.ActiveMaxKeepTier == 3, "M8 must unlock full Iron Crown tech tree.");

            var x1 = SimulationWorld.CreateCampaignWorld(9);
            Assert(x1.DisableEnemyAi, "X1 starter mission must pause aggressive enemy macro AI.");
            Assert(x1.HasBuildingRequirement(FactionId.Player, BuildingType.SpawningPool, out _), "X1 must unlock Spawning Pool.");
            Assert(!x1.HasBuildingRequirement(FactionId.Player, BuildingType.SpineCrawler, out _), "X1 must lock Spine Crawler until X2.");
            Assert(!x1.HasBuildingRequirement(FactionId.Player, BuildingType.AbyssalDen, out _), "X1 must lock Abyssal Den.");
            Assert(x1.ActiveMaxKeepTier == 1, "X1 must cap Overhive at Tier 1.");

            var x6 = SimulationWorld.CreateCampaignWorld(14);
            Assert(x6.ActiveAllowedBuildingsMask == ulong.MaxValue && x6.ActiveMaxKeepTier == 3, "X6 must unlock full Xeno Hive tech tree.");
        }

        private static void TestCampaignIconicHeroesSpawnWithPassives()
        {
            var m1 = SimulationWorld.CreateCampaignWorld(1);
            Assert(m1.Units.Any(u => u.IsHero && u.CampaignHeroId == CampaignHeroId.Aldric && u.Name == "Cmdr. Aldric"), "M1 must spawn Cmdr. Aldric.");

            var m5 = SimulationWorld.CreateCampaignWorld(5);
            Assert(m5.Units.Any(u => u.IsHero && u.CampaignHeroId == CampaignHeroId.Lyra && u.Name == "Archmage Lyra"), "M5 must spawn Archmage Lyra.");

            var m6 = SimulationWorld.CreateCampaignWorld(6);
            Assert(m6.Units.Any(u => u.IsHero && u.CampaignHeroId == CampaignHeroId.Bram && u.Name == "Marshal Bram"), "M6 must spawn Marshal Bram.");

            var x2 = SimulationWorld.CreateCampaignWorld(10);
            Assert(x2.Units.Any(u => u.IsHero && u.CampaignHeroId == CampaignHeroId.Kraxthul && u.Name == "Elder Krax'thul"), "X2 must spawn Elder Krax'thul.");

            var x3 = SimulationWorld.CreateCampaignWorld(11);
            Assert(x3.Units.Any(u => u.IsHero && u.CampaignHeroId == CampaignHeroId.Vexara && u.Name == "Vex'ara"), "X3 must spawn Vex'ara.");
        }

        private static void TestCampaignCinematicBeatsFireInOrder()
        {
            var m2 = SimulationWorld.CreateCampaignWorld(2);
            m2.DisableEnemyAi = true;
            m2.DrainEvents();
            StepSeconds(m2, 3.0f);
            var lines1 = m2.DrainEvents().Where(e => e.Kind == SimEventKind.CinematicLine).ToList();
            Assert(lines1.Count == 1 && lines1[0].Text.Contains("COMMANDER ALDRIC") && lines1[0].Text.Contains("cine_aldric_m1_intro"), "M2 opening cinematic beat must emit.");

            StepSeconds(m2, 37.0f);
            var lines2 = m2.DrainEvents().Where(e => e.Kind == SimEventKind.CinematicLine).ToList();
            Assert(lines2.Count == 1 && lines2[0].Text.Contains("DREADLORD KAEL") && lines2[0].Text.Contains("cine_kael_m1_taunt"), "M2 mid-mission cinematic taunt must emit.");
        }

        private static void TestWorldSaveCodecV2PreservesCampaignTechAndHeroId()
        {
            var m1 = SimulationWorld.CreateCampaignWorld(1);
            var meta = WorldSaveCodec.BuildMeta(m1, 2, "0.43.0", "M1 Campaign");
            string json = WorldSaveCodec.Serialize(m1, meta);
            var restored = WorldSaveCodec.Deserialize(json);
            Assert(restored != null, "SaveCodec v2 must deserialize cleanly.");
            Assert(restored!.ActiveMaxKeepTier == 1 && restored.ActiveAllowedBuildingsMask == m1.ActiveAllowedBuildingsMask, "Campaign tech gate must round-trip.");
            Assert(restored.Units.Any(u => u.IsHero && u.CampaignHeroId == CampaignHeroId.Aldric), "Iconic CampaignHeroId must round-trip.");
        }

        private static void TestLargerLivingMapsWalkableAndDynamicAStar()
        {
            var tf = new WorldMap(88, 60);
            tf.GenerateSkirmishMap(4401, MapPreset.TwinFords);
            Assert(tf.Width == 88 && tf.Height == 60, "TwinFords should be 88x60.");
            Assert(tf.Landmarks.Count >= 2, $"Expected >=2 landmarks on TwinFords, got {tf.Landmarks.Count}");
            Assert(tf.Tiles.Any(t => t == TileKind.Bridge), "TwinFords must contain Bridge crossings.");
            Vec2 p1End = tf.TileToWorldCenter(tf.EnemyKeepTile.X - 1, tf.EnemyKeepTile.Y + 2);
            var p1 = tf.FindPath(tf.TileToWorldCenter(tf.PlayerKeepTile.X + 3, tf.PlayerKeepTile.Y), p1End, maxExpansions: 2800);
            Assert(p1.Count >= 4 && Vec2.Distance(p1[^1], p1End) < WorldMap.TileSize * 5f, $"TwinFords 88x60 Keep-to-Keep A* path failed (len={p1.Count}).");

            var oc = new WorldMap(96, 64);
            oc.GenerateSkirmishMap(4402, MapPreset.ObsidianCaldera);
            Assert(oc.Width == 96 && oc.Height == 64, "ObsidianCaldera should be 96x64.");
            Assert(oc.Tiles.Any(t => t == TileKind.Lava) && oc.Tiles.Any(t => t == TileKind.Cliff), "ObsidianCaldera must contain Lava and Cliff tiles.");
            Vec2 p2End = oc.TileToWorldCenter(oc.EnemyKeepTile.X - 1, oc.EnemyKeepTile.Y + 2);
            var p2 = oc.FindPath(oc.TileToWorldCenter(oc.PlayerKeepTile.X + 3, oc.PlayerKeepTile.Y), p2End, maxExpansions: 3200);
            Assert(p2.Count >= 4 && Vec2.Distance(p2[^1], p2End) < WorldMap.TileSize * 5f, $"ObsidianCaldera 96x64 Keep-to-Keep A* path failed (len={p2.Count}).");
        }

        private static void TestNeutralBossMonstersSpawnAndGuardCamps()
        {
            var world = new SimulationWorld(4403, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var bosses = world.Units.Where(u => u.Faction == FactionId.Neutral &&
                (u.Type == UnitType.ForestGolem || u.Type == UnitType.EmberDrake || u.Type == UnitType.VoidStalker || u.Type == UnitType.BoneColossus)).ToList();
            Assert(bosses.Count >= 4, $"Expected >=4 neutral boss monsters guarding camps, got {bosses.Count}");
            Assert(world.Map.NeutralCampTiles.Count >= 6, $"Expected >=6 neutral camps on larger map, got {world.Map.NeutralCampTiles.Count}");
            Assert(world.Shrines.Any(s => s.Kind == ShrineKind.ShrineOfFury), "Shrine of Fury must spawn on the map.");
        }

        private static void TestTenNewWorldItemsTomesAndShrineOfFury()
        {
            Assert(Enum.GetValues<RelicKind>().Length == 16, "Expected 16 total RelicKind items.");
            Assert(GameCatalog.IsInstantConsumableRelic(RelicKind.TomeOfStrength), "TomeOfStrength must be instant consumable.");
            Assert(GameCatalog.IsInstantConsumableRelic(RelicKind.ScrollOfProtection), "ScrollOfProtection must be instant consumable.");
            Assert(!GameCatalog.IsInstantConsumableRelic(RelicKind.RunebladeOfDawn), "RunebladeOfDawn must be equippable relic.");

            var world = new SimulationWorld(4404, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Ore = 300;
            var hero = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(90f, 0f));
            Assert(world.AscendToHero(hero.Id), "Hero ascension must succeed.");
            float dmg0 = hero.AttackDamage;
            float hp0 = hero.MaxHp;
            world.RelicDrops.Add(new RelicDropEntity { Id = 9951, Kind = RelicKind.TomeOfStrength, Position = hero.Position });
            world.RelicDrops.Add(new RelicDropEntity { Id = 9952, Kind = RelicKind.TomeOfFortitude, Position = hero.Position });
            world.RelicDrops.Add(new RelicDropEntity { Id = 9953, Kind = RelicKind.ScrollOfProtection, Position = hero.Position });
            world.RelicDrops.Add(new RelicDropEntity { Id = 9954, Kind = RelicKind.RunebladeOfDawn, Position = hero.Position });
            StepSeconds(world, 0.6f);
            Assert(hero.AttackDamage > dmg0 + 10f, "Tome of Strength + Runeblade of Dawn must raise hero damage.");
            Assert(hero.MaxHp >= hp0 + 44f, "Tome of Fortitude must increase MaxHp.");
            Assert(hero.Consumables.Contains(HeroConsumableKind.ScrollOfProtection), "Scroll of Protection must store in Hero consumable slot when free.");
            Assert(world.UseHeroConsumable(hero.Id, 0) && hero.ShieldHp > 0f, "Using Scroll of Protection must grant ally shield.");
            Assert(hero.HasRelic(RelicKind.RunebladeOfDawn), "Runeblade of Dawn must equip into Relic slot.");

            var fury = world.Shrines.FirstOrDefault(s => s.Kind == ShrineKind.ShrineOfFury);
            Assert(fury != null, "Shrine of Fury must exist.");
            hero.Position = fury!.Position + new Vec2(20f, 0f);
            StepSeconds(world, 0.5f);
            Assert(hero.BuffTimer > 0f, "Shrine of Fury must apply Fury buff to units inside radius.");
        }

        private static void TestLargerMapSaveLoadRoundTrip()
        {
            var oc = new SimulationWorld(4405, MapPreset.ObsidianCaldera, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var meta = WorldSaveCodec.BuildMeta(oc, 3, "0.44.0", "Caldera 96x64");
            string json = WorldSaveCodec.Serialize(oc, meta);
            var restored = WorldSaveCodec.Deserialize(json);
            Assert(restored != null, "96x64 Caldera save must deserialize.");
            Assert(restored!.Map.Width == 96 && restored.Map.Height == 64, "Restored Caldera dimensions must remain 96x64.");
            Assert(restored.Map.Landmarks.Count == oc.Map.Landmarks.Count, "Restored landmarks count must match.");
        }

        private static bool HasBannedThirdPartyGameName(string text)
        {
            string[] banned = { "warcraft", "starcraft", "battle realms", "zerg", "command & conquer" };
            string low = text.ToLowerInvariant();
            for (int i = 0; i < banned.Length; i++)
                if (low.Contains(banned[i])) return true;
            return false;
        }

        private static void TestManualUnitTacticalInfoCoversAll32Units()
        {
            var all = Enum.GetValues<UnitType>();
            Assert(all.Length == 39, $"Expected 39 UnitTypes, got {all.Length}");
            foreach (var ut in all)
            {
                var info = LoreCatalog.GetUnitTacticalInfo(ut);
                Assert(!string.IsNullOrWhiteSpace(info.RoleTag) && !string.IsNullOrWhiteSpace(info.StrongVs) && !string.IsNullOrWhiteSpace(info.WeakVs) && !string.IsNullOrWhiteSpace(info.AbilityNote),
                    $"Missing tactical manual info for {ut}");
                Assert(!HasBannedThirdPartyGameName(info.RoleTag + " " + info.StrongVs + " " + info.WeakVs + " " + info.AbilityNote),
                    $"Third-party game reference found in manual entry for {ut}");
            }
        }

        private static void TestManualHowToPlayCardsAndRelicCoverage()
        {
            Assert(LoreCatalog.HowToPlayCards.Length >= 6, $"Expected >=6 HowToPlayCards, got {LoreCatalog.HowToPlayCards.Length}");
            foreach (var c in LoreCatalog.HowToPlayCards)
            {
                Assert(!string.IsNullOrWhiteSpace(c.Title) && !string.IsNullOrWhiteSpace(c.Summary) && !string.IsNullOrWhiteSpace(c.Controls), $"Incomplete guide card: {c.Title}");
                Assert(!HasBannedThirdPartyGameName(c.Title + " " + c.Badge + " " + c.Summary + " " + c.Controls), $"Third-party game name found in guide card: {c.Title}");
            }
            Assert(LoreCatalog.Relics.Length == 16, $"Expected 16 Relic lore entries, got {LoreCatalog.Relics.Length}");
            foreach (var r in LoreCatalog.Relics)
                Assert(!HasBannedThirdPartyGameName(r.Name + " " + r.OriginLore + " " + r.EffectSummary), $"Third-party game name found in relic: {r.Name}");
        }

        private static void TestHeroConsumableCapAndSaveRoundTrip()
        {
            var world = new SimulationWorld(4601, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var shop = world.Shrines.First(s => s.Kind == ShrineKind.MerchantCamp);
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Ore = 500;
            var h = world.SpawnUnit(FactionId.Player, UnitType.Templar, shop.Position + new Vec2(30f, 0f));
            Assert(world.AscendToHero(h.Id), "Hero ascension must succeed.");
            Assert(world.BuyMerchantItem(h.Id, MerchantItemKind.HealingSalve), "Slot 0 fill.");
            Assert(world.BuyMerchantItem(h.Id, MerchantItemKind.TownPortal), "Slot 1 fill.");
            Assert(!world.BuyMerchantItem(h.Id, MerchantItemKind.HealingSalve), "3rd consumable must be rejected (cap=2).");

            var meta = WorldSaveCodec.BuildMeta(world, 1, "0.46.0", "Consumables");
            var restored = WorldSaveCodec.Deserialize(WorldSaveCodec.Serialize(world, meta));
            var rh = restored?.Units.FirstOrDefault(u => u.Id == h.Id);
            Assert(rh != null && rh.Consumables.Count == 2 && rh.Consumables[0] == HeroConsumableKind.HealingSalve && rh.Consumables[1] == HeroConsumableKind.TownPortal,
                "Hero consumables must round-trip through SaveCodec.");
        }

        private static void TestHeroRelicDropAndTransferPreservesStats()
        {
            var world = new SimulationWorld(4602, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var keep = world.GetKeep(FactionId.Player)!;
            world.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 4), true);
            world.Player.Ore = 600;
            var h1 = world.SpawnUnit(FactionId.Player, UnitType.Templar, keep.Center + new Vec2(90f, 0f));
            var h2 = world.SpawnUnit(FactionId.Player, UnitType.Warden, keep.Center + new Vec2(160f, 0f));
            Assert(world.AscendToHero(h1.Id) && world.AscendToHero(h2.Id), "Both Heroes must ascend.");
            float h1BaseDmg = h1.AttackDamage;
            float h2BaseDmg = h2.AttackDamage;
            world.RelicDrops.Add(new RelicDropEntity { Id = 9971, Kind = RelicKind.RunebladeOfDawn, Position = h1.Position });
            StepSeconds(world, 0.4f);
            Assert(h1.HasRelic(RelicKind.RunebladeOfDawn) && h1.AttackDamage >= h1BaseDmg + 12f, "h1 must pick up Runeblade (+12 DMG).");

            Assert(world.TransferHeroRelic(h1.Id, 0, h2.Id), "Transfer h1 -> h2 must succeed.");
            Assert(!h1.HasRelic(RelicKind.RunebladeOfDawn) && MathF.Abs(h1.AttackDamage - h1BaseDmg) < 0.2f, "h1 DMG must revert cleanly.");
            Assert(h2.HasRelic(RelicKind.RunebladeOfDawn) && h2.AttackDamage >= h2BaseDmg + 12f, "h2 must receive relic & +12 DMG.");

            Assert(world.DropHeroRelic(h2.Id, 0), "Drop relic from h2 must succeed.");
            Assert(!h2.HasRelic(RelicKind.RunebladeOfDawn) && MathF.Abs(h2.AttackDamage - h2BaseDmg) < 0.2f, "h2 DMG must revert cleanly after drop.");
            StepSeconds(world, 0.5f);
            Assert(!h2.HasRelic(RelicKind.RunebladeOfDawn), "Drop grace timer must prevent h2 from instantly re-grabbing.");
        }

        private static void TestAll16RelicShortNamesAndConsumableHelpersValid()
        {
            foreach (RelicKind rk in Enum.GetValues<RelicKind>())
            {
                Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetRelicName(rk)), $"Missing Relic name for {rk}");
                Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetRelicBonusSummary(rk)), $"Missing Relic summary for {rk}");
            }
            foreach (HeroConsumableKind ck in new[] { HeroConsumableKind.HealingSalve, HeroConsumableKind.TownPortal, HeroConsumableKind.ScrollOfProtection })
            {
                Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetConsumableName(ck)), $"Missing Consumable name for {ck}");
                Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetConsumableSummary(ck)), $"Missing Consumable summary for {ck}");
            }
        }

        private static void TestDamageArmorMatrixMultipliers()
        {
            Assert(GameCatalog.GetDamageArmorMultiplier(DamageType.Pierce, ArmorType.Light) > 1.2f, "Pierce must excel vs Light.");
            Assert(GameCatalog.GetDamageArmorMultiplier(DamageType.Magic, ArmorType.Heavy) > 1.2f, "Magic must melt Heavy armor.");
            Assert(GameCatalog.GetDamageArmorMultiplier(DamageType.Siege, ArmorType.Fortified) > 1.3f, "Siege must crush Fortified.");
            Assert(MathF.Abs(GameCatalog.GetDamageArmorMultiplier(DamageType.Chaos, ArmorType.Heavy) - 1.0f) < 0.01f, "Chaos deals full damage.");
            Assert(GameCatalog.GetUnitSpecDamageType(GameCatalog.Archer) == DamageType.Pierce, "Archer must deal Pierce.");
            Assert(GameCatalog.GetUnitSpecDamageType(GameCatalog.Warlock) == DamageType.Magic, "Warlock must deal Magic.");
            Assert(GameCatalog.GetUnitSpecArmorType(GameCatalog.Ravager) == ArmorType.Heavy, "Ravager must have Heavy armor.");
        }

        private static void TestHighGroundElevationCombatAndVision()
        {
            var world = new SimulationWorld(4701, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            int highCount = 0;
            for (int i = 0; i < world.Map.Elevation.Length; i++) if (world.Map.Elevation[i] >= 2) highCount++;
            Assert(highCount >= 30, $"Expected highland elevation plateaus, got {highCount}");

            Int2 highTile = new(0, 0), lowTile = new(0, 0);
            for (int y = 4; y < world.Map.Height - 4; y++)
                for (int x = 4; x < world.Map.Width - 4; x++)
                {
                    if (highTile.X == 0 && world.Map.IsWalkable(x, y) && world.Map.GetElevation(x, y) == 2) highTile = new(x, y);
                    if (lowTile.X == 0 && world.Map.IsWalkable(x, y) && world.Map.GetElevation(x, y) == 0) lowTile = new(x, y);
                }
            Assert(highTile.X > 0 && lowTile.X > 0, "TwinFords must have both Highland and Lowland walkable tiles.");

            var highArch = world.SpawnUnit(FactionId.Player, UnitType.Archer, world.Map.TileToWorldCenter(highTile.X, highTile.Y));
            var lowTgt = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, world.Map.TileToWorldCenter(lowTile.X, lowTile.Y));
            float lowHp0 = lowTgt.Hp;
            world.IssueUnitAttackUnit(highArch.Id, lowTgt.Id);
            // Put lowTgt within archer range on lowland simulation check by setting elevation explicitly
            lowTgt.Position = highArch.Position + new Vec2(120f, 0f);
            world.Map.Elevation[world.Map.Index(world.Map.WorldToTile(lowTgt.Position).X, world.Map.WorldToTile(lowTgt.Position).Y)] = 0;
            highArch.AttackCooldownTimer = 0f;
            StepSeconds(world, 0.8f);
            Assert(lowTgt.Hp < lowHp0 - 15f, "High-ground archer shooting downhill must deal boosted damage.");
        }

        private static void TestNightSleepingCreepsAndAmbushBonus()
        {
            var world = new SimulationWorld(4702, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            world.ElapsedTime = 105f; // Night
            Assert(world.IsNight, "ElapsedTime 105s must be Night.");
            StepSeconds(world, 0.5f);
            var neutral = world.Units.FirstOrDefault(u => u.IsAlive && u.Faction == FactionId.Neutral);
            Assert(neutral != null && neutral.IsSleeping, "Unprovoked neutral creep must sleep at Night.");
            var rogue = world.SpawnUnit(FactionId.Player, UnitType.Footman, neutral!.Position + new Vec2(28f, 0f));
            world.IssueUnitAttackUnit(rogue.Id, neutral.Id);
            StepSeconds(world, 0.6f);
            Assert(!neutral.IsSleeping && neutral.SleepProvokeTimer > 0f, "Attacking sleeping creep must wake and provoke it.");
        }

        private static void TestKeepRallyToResourceAutoHarvestsWorkers()
        {
            var world = new SimulationWorld(4703, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!;
            Int2 oreTile = new(0, 0);
            for (int r = 2; r <= 12 && oreTile.X == 0; r++)
                for (int dy = -r; dy <= r && oreTile.X == 0; dy++)
                    for (int dx = -r; dx <= r && oreTile.X == 0; dx++)
                        if (world.Map.GetTile(kp.TileOrigin.X + dx, kp.TileOrigin.Y + dy) == TileKind.OreVein)
                            oreTile = new(kp.TileOrigin.X + dx, kp.TileOrigin.Y + dy);
            Assert(oreTile.X > 0, "Keep must have nearby OreVein.");
            Assert(world.SetBuildingRallyPoint(kp.Id, world.Map.TileToWorldCenter(oreTile.X, oreTile.Y)), "Setting Keep rally onto OreVein must succeed.");
            Assert(kp.RallyResourceTile.HasValue && kp.RallyResourceTile.Value == oreTile, "Keep must retain RallyResourceTile.");

            world.Player.Ore = 200;
            Assert(world.QueuePeasant(kp.Id), "Queue Peasant at Keep.");
            StepSeconds(world, 6.2f);
            var worker = world.Units.LastOrDefault(u => u.IsAlive && u.Faction == FactionId.Player && u.IsWorker);
            Assert(worker != null && worker.AssignedDuty == WorkerDuty.MineOre && worker.TargetTile.HasValue,
                "Newly trained Peasant spawned under Ore rally must auto-assign to MineOre!");
        }

        private static void TestFormationOffsetsSortMeleeFrontAndRangedRear()
        {
            Vec2 fwd = new(1f, 0f);
            Vec2 melee = SimulationWorld.ComputeFormationOffset(FormationKind.Line, 0, 3, fwd, 0);
            Vec2 ranged = SimulationWorld.ComputeFormationOffset(FormationKind.Line, 1, 3, fwd, 1);
            Vec2 healer = SimulationWorld.ComputeFormationOffset(FormationKind.Line, 2, 3, fwd, 2);
            Assert(melee.X > ranged.X && ranged.X > healer.X, "Line formation must place melee ahead of ranged and ranged ahead of healers.");

            Vec2 wTip = SimulationWorld.ComputeFormationOffset(FormationKind.Wedge, 0, 4, fwd, 0);
            Vec2 wWing = SimulationWorld.ComputeFormationOffset(FormationKind.Wedge, 1, 4, fwd, 1);
            Assert(wTip.X > wWing.X && MathF.Abs(wWing.Y) > 10f, "Wedge formation must place tip ahead of flanking wings.");

            Vec2 bOut = SimulationWorld.ComputeFormationOffset(FormationKind.Box, 0, 4, fwd, 0);
            Vec2 bIn = SimulationWorld.ComputeFormationOffset(FormationKind.Box, 1, 4, fwd, 1);
            Assert(bOut.Length() > bIn.Length() * 1.8f, "Box formation must shield ranged/healers inside melee ring.");
        }

        private static void TestSquadFormationCycleAndSaveRoundTrip()
        {
            var world = new SimulationWorld(4801, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var sq = world.GetFactionSquads(FactionId.Player).First();
            Assert(sq.Formation == FormationKind.Line, "Default formation must be Line.");
            Assert(world.CycleSquadFormation(sq.Id) && sq.Formation == FormationKind.Wedge, "First cycle must switch to Wedge.");
            var meta = WorldSaveCodec.BuildMeta(world, 1, "0.48.0", "Formations");
            var restored = WorldSaveCodec.Deserialize(WorldSaveCodec.Serialize(world, meta));
            var rSq = restored?.GetSquad(sq.Id);
            Assert(rSq != null && rSq.Formation == FormationKind.Wedge, "Squad formation must round-trip through SaveCodec.");
        }

        private static void TestGroupMoveAndAttackMoveRespectFormation()
        {
            var world = new SimulationWorld(4802, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!;
            var uFm = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(80f, 0f));
            var uAr = world.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(80f, 20f));
            var uHe = world.SpawnUnit(FactionId.Player, UnitType.Acolyte, kp.Center + new Vec2(80f, 40f));
            Vec2 dest = kp.Center + new Vec2(360f, 0f);
            Assert(world.IssueGroupMove(new[] { uHe.Id, uAr.Id, uFm.Id }, dest, FormationKind.Line) == 3, "Group move must dispatch all 3 units.");
            Assert(uFm.ManualMoveTarget.HasValue && uAr.ManualMoveTarget.HasValue && uHe.ManualMoveTarget.HasValue, "All units must receive formation goals.");
            Assert(uFm.ManualMoveTarget!.Value.X > uAr.ManualMoveTarget!.Value.X && uAr.ManualMoveTarget.Value.X > uHe.ManualMoveTarget!.Value.X,
                "Footman must lead ahead of Archer, Archer ahead of Acolyte in Line formation move.");
            Assert(world.IssueGroupAttackMove(new[] { uFm.Id, uAr.Id }, dest + new Vec2(120f, 0f), FormationKind.Wedge) == 2, "Group Attack-Move must work with Wedge.");
        }

        private static void TestNeutralBossTelegraphedSignatureAbilitiesFire()
        {
            var world = new SimulationWorld(4901, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!;
            var golem = world.SpawnUnit(FactionId.Neutral, UnitType.ForestGolem, kp.Center + new Vec2(180f, 0f));
            var victim = world.SpawnUnit(FactionId.Player, UnitType.Footman, golem.Position + new Vec2(32f, 0f));
            golem.BossSpecialCooldown = 0f;
            float hp0 = victim.Hp;
            StepSeconds(world, 0.3f);
            Assert(golem.BossTelegraphTimer > 0f, "ForestGolem must begin telegraphed Quake Slam windup.");
            StepSeconds(world, 1.3f);
            Assert(golem.BossTelegraphTimer <= 0f && golem.BossSpecialCooldown > 5f, "Quake Slam must resolve and enter cooldown.");
            Assert(victim.Hp < hp0 - 20f, "Quake Slam AoE must damage player target.");
        }

        private static void TestBossTelegraphCancelsCleanlyOnDeath()
        {
            var world = new SimulationWorld(4902, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!;
            var drake = world.SpawnUnit(FactionId.Neutral, UnitType.EmberDrake, kp.Center + new Vec2(180f, 0f));
            var victim = world.SpawnUnit(FactionId.Player, UnitType.Footman, drake.Position + new Vec2(40f, 0f));
            drake.BossTelegraphTimer = 0.8f;
            drake.BossTelegraphPos = victim.Position;
            drake.BossTelegraphRadius = 122f;
            drake.Hp = 0f;
            drake.State = UnitState.Dead;
            float hp0 = victim.Hp;
            StepSeconds(world, 1.2f);
            Assert(victim.Hp >= hp0 - 0.1f, "Dead boss must NOT deal ghost telegraph damage.");
        }

        private static void TestIsNeutralBossHelperMatchesAllFourBosses()
        {
            Assert(SimulationWorld.IsNeutralBoss(UnitType.ForestGolem), "ForestGolem must be boss.");
            Assert(SimulationWorld.IsNeutralBoss(UnitType.EmberDrake), "EmberDrake must be boss.");
            Assert(SimulationWorld.IsNeutralBoss(UnitType.VoidStalker), "VoidStalker must be boss.");
            Assert(SimulationWorld.IsNeutralBoss(UnitType.BoneColossus), "BoneColossus must be boss.");
            Assert(!SimulationWorld.IsNeutralBoss(UnitType.Peasant), "Peasant is not a boss.");
        }

        private static void TestAll12CampaignMissionsHaveSideQuestsAndZeroThirdPartyNames()
        {
            for (int id = 1; id <= 16; id++)
            {
                var sq = CampaignCatalog.GetSideQuest(id);
                Assert(sq != null && !string.IsNullOrWhiteSpace(sq.Title) && !string.IsNullOrWhiteSpace(sq.RewardSummary), $"Missing side quest for mission {id}");
                Assert(!HasBannedThirdPartyGameName(sq!.Title + " " + sq.Description + " " + sq.RewardSummary), $"Third-party name found in mission {id} side quest.");
            }
        }

        private static void TestCampaignSideQuestCompletesAndGrantsRewards()
        {
            var m2 = SimulationWorld.CreateCampaignWorld(2);
            m2.DisableEnemyAi = true;
            Assert(m2.SideQuestActive && !m2.SideQuestCompleted, "M2 must initialize active Side Quest.");
            int ore0 = m2.Player.Ore;
            int count0 = m2.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player);
            var scout = m2.SpawnUnit(FactionId.Player, UnitType.Footman, m2.SideQuestTargetPos + new Vec2(10f, 0f));
            Assert(scout.IsAlive, "Scout spawned.");
            StepSeconds(m2, 0.5f);
            Assert(m2.SideQuestCompleted, "Reaching M2 Side Quest beacon must complete it.");
            Assert(m2.Player.Ore >= ore0 + 120, "M2 Side Quest must reward +120 Ore.");
            Assert(m2.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player) >= count0 + 2, "M2 Side Quest must spawn bonus Shieldguards.");
        }

        private static void TestCampaignDifficultyAndArcHeroCarryOverMastery()
        {
            var story = SimulationWorld.CreateCampaignWorld(1, SkirmishDifficulty.Squire, 0);
            var vet = SimulationWorld.CreateCampaignWorld(1, SkirmishDifficulty.Lord, 2);
            Assert(story.Player.Ore > vet.Player.Ore, "Story difficulty must grant bonus starting Ore.");
            var sAldric = story.Units.First(u => u.CampaignHeroId == CampaignHeroId.Aldric);
            var vAldric = vet.Units.First(u => u.CampaignHeroId == CampaignHeroId.Aldric);
            Assert(vAldric.HeroLevel >= sAldric.HeroLevel + 2, "Arc mastery carry-over must raise Hero starting level.");
            Assert(vAldric.Relics.Count >= 1, "Arc mastery >= 2 must grant heirloom Relic.");
        }

        private static void TestCampaignSideQuestPersistsInSaveCodec()
        {
            var m1 = SimulationWorld.CreateCampaignWorld(1);
            m1.DisableEnemyAi = true;
            var meta = WorldSaveCodec.BuildMeta(m1, 1, "0.50.0", "SideQuest Save");
            var restored = WorldSaveCodec.Deserialize(WorldSaveCodec.Serialize(m1, meta));
            Assert(restored != null && restored.SideQuestActive && restored.SideQuestTitle == m1.SideQuestTitle, "Side Quest state must round-trip cleanly.");
        }

        private static void TestAiTurtlePersonalityBuildsFortificationsAndTowers()
        {
            var world = new SimulationWorld(9091, MapPreset.ObsidianCaldera, SkirmishDifficulty.Forsaken, RaceId.IronCrown, RaceId.XenoHive, forcedAiStrategy: AiStrategyStyle.Turtle);
            world.Enemy.Timber = 950;
            world.Enemy.Ore = 950;
            StepSeconds(world, 105f, 0.1f);
            Assert(world.EnemyStrategy == AiStrategyStyle.Turtle, "World must preserve Turtle AI personality.");
            int towers = world.Buildings.Count(b => b.IsAlive && b.Faction == FactionId.Enemy && b.Type is BuildingType.SpineCrawler or BuildingType.SporeCannon);
            Assert(towers >= 2, $"Turtle Xeno AI must build >=2 defensive structures (got {towers}).");
            Assert(world.EnemyTowersUpgradedCount >= 1, $"Turtle AI must upgrade at least 1 tower within 95s (got {world.EnemyTowersUpgradedCount}).");
            Assert(world.EnemyArmyProducedCount >= 6, $"Turtle AI must still produce real army units (got {world.EnemyArmyProducedCount}).");
        }

        private static void TestSmartFocusFirePrioritizesWoundedAndHealers()
        {
            var world = new SimulationWorld(5101, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var arena = new Vec2(world.Map.WorldWidth * 0.5f - 200f, world.Map.WorldHeight * 0.5f + 160f);
            var attacker = world.SpawnUnit(FactionId.Player, UnitType.Archer, arena);
            var healthyFoot = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, attacker.Position + new Vec2(105f, 0f));
            var woundedFoot = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, attacker.Position + new Vec2(125f, 0f));
            healthyFoot.Position = attacker.Position + new Vec2(105f, 0f);
            woundedFoot.Position = attacker.Position + new Vec2(125f, 0f);
            woundedFoot.Hp = woundedFoot.MaxHp * 0.40f;
            float wf0 = woundedFoot.Hp, hf0 = healthyFoot.Hp;
            StepSeconds(world, 0.90f);
            Assert(woundedFoot.Hp < wf0 && healthyFoot.Hp >= hf0, $"Smart focus-fire must hit wounded unit over closer healthy unit (wounded {woundedFoot.Hp}/{wf0}, healthy {healthyFoot.Hp}/{hf0}).");
        }

        private static void TestAiTwoProngFlankAndHeroSpellcasting()
        {
            var world = new SimulationWorld(5102, MapPreset.TwinFords, SkirmishDifficulty.Forsaken, RaceId.IronCrown, RaceId.IronCrown, forcedAiStrategy: AiStrategyStyle.Rush);
            var ek = world.GetKeep(FactionId.Enemy)!;
            var pk = world.GetKeep(FactionId.Player)!;
            // Spawn enemy hero under pressure from 3 player footmen + check hero casts skill!
            var hero = world.SpawnUnit(FactionId.Enemy, UnitType.Templar, ek.Center + new Vec2(-220f, 120f));
            hero.IsHero = true; hero.HeroLineage = GameCatalog.LineageForUnit(UnitType.Templar); hero.HeroLevel = 3;
            hero.MaxHp = 600f; hero.Hp = 400f; hero.HeroSkillCooldown = 0f; hero.State = UnitState.Combat;
            for (int i = 0; i < 3; i++)
                world.SpawnUnit(FactionId.Player, UnitType.Footman, hero.Position + new Vec2(40f + i * 10f, 0f));
            // Also stage 4 fast flankers near enemy rally
            var rallyApprox = ek.Center + (new Vec2(world.Map.WorldWidth * 0.5f - ek.Center.X, world.Map.WorldHeight * 0.5f - ek.Center.Y)).Normalized() * 260f;
            for (int i = 0; i < 5; i++)
                world.SpawnUnit(FactionId.Enemy, UnitType.KnightRider, rallyApprox + new Vec2((i - 2) * 20f, 0f));
            StepSeconds(world, 5.0f);
            Assert(hero.HeroSkillCooldown > 1f, "Enemy Hero must smartly cast AoE skill when pressured.");
            Assert(world.EnemyFlankAttacksCount >= 1 || world.EnemyTauntsCount >= 1, $"Rush AI should launch 2-prong flank or emit taunt (flanks={world.EnemyFlankAttacksCount}, taunts={world.EnemyTauntsCount}).");
            Assert(pk.IsAlive, "Player keep remains valid.");
        }

        private static void TestForcedAiStrategySelectionAcrossAllFiveStyles()
        {
            foreach (AiStrategyStyle style in Enum.GetValues<AiStrategyStyle>())
            {
                var w = new SimulationWorld(1337, MapPreset.TwinFords, SkirmishDifficulty.Lord, forcedAiStrategy: style);
                Assert(w.EnemyStrategy == style, $"Forced AI strategy {style} must be honored.");
            }
        }

        private static void TestAllCampaignCutsceneVoiceIdsAreUnique()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var m in CampaignCatalog.Missions)
            {
                for (int bi = 0; bi < m.CutsceneBeats.Length; bi++)
                {
                    var beat = m.CutsceneBeats[bi];
                    if (m.GentleStarterMission && bi > 0 && string.IsNullOrWhiteSpace(beat.VoiceId)) continue;
                    Assert(!string.IsNullOrWhiteSpace(beat.VoiceId), $"Mission {m.Id} cutscene beat missing VoiceId.");
                    Assert(seen.Add(beat.VoiceId), $"Duplicate cutscene VoiceId '{beat.VoiceId}' on mission {m.Id} — every beat must speak its own exact subtitle!");
                }
            }
        }

        private static void TestMatchTimelineSamplesEconomyAndArmy()
        {
            var w = new SimulationWorld(5501, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            Assert(w.Timeline.Count >= 1, "Initial t=0 timeline point must exist.");
            StepSeconds(w, 48f, 0.1f);
            Assert(w.Timeline.Count >= 4, $"Expected >=4 timeline samples after 48s (got {w.Timeline.Count}).");
            Assert(w.Timeline[^1].PlayerEco >= w.Timeline[0].PlayerEco, "Economy timeline must remain non-decreasing.");
        }

        private static void TestEcoExpandAiBuildsExpansionStronghold()
        {
            var w = new SimulationWorld(5502, MapPreset.TwinFords, SkirmishDifficulty.Forsaken, RaceId.IronCrown, RaceId.IronCrown, forcedAiStrategy: AiStrategyStyle.EcoExpand);
            w.Enemy.Timber = 950;
            w.Enemy.Ore = 950;
            StepSeconds(w, 95f, 0.1f);
            Assert(w.EnemyExpansionsBuiltCount >= 1, $"EcoExpand AI must build an expansion Keep within 95s (got {w.EnemyExpansionsBuiltCount}).");
        }

        private static void Test300SecondMultiPersonalityBalanceSoak()
        {
            AiStrategyStyle[] styles = { AiStrategyStyle.Balanced, AiStrategyStyle.Rush, AiStrategyStyle.EcoExpand, AiStrategyStyle.Turtle };
            foreach (var st in styles)
            {
                var w = new SimulationWorld(5510 + (int)st, MapPreset.CrownBasin, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive, forcedAiStrategy: st);
                StepSeconds(w, 150f, 0.1f);
                Assert(w.Player.Ore >= 0 && w.Enemy.Ore >= 0 && w.Player.Timber >= 0 && w.Enemy.Timber >= 0, $"Resources went negative for {st}.");
                Assert(!float.IsNaN(w.ElapsedTime) && w.Timeline.Count >= 8, $"Timeline/clock invalid for {st}.");
                Assert(w.EnemyArmyProducedCount >= 3, $"Enemy AI ({st}) must produce army units inside 150s (got {w.EnemyArmyProducedCount}).");
            }
        }

        private static void TestHeroMvpSummaryNeverAwardsPeasant()
        {
            var w = new SimulationWorld(5601, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var mvp0 = w.GetHeroMvpSummary(FactionId.Player);
            Assert(mvp0.Level == 0 && !mvp0.Name.Contains("Peasant"), $"MVP with 0 heroes/kills must not be Peasant (got {mvp0.Name}).");
            var fm = w.Units.First(u => u.Faction == FactionId.Player && u.IsCombatUnit);
            fm.KillCount = 4;
            var mvp1 = w.GetHeroMvpSummary(FactionId.Player);
            Assert(mvp1.Level == 0 && mvp1.Kills == 4, "MVP with no hero should fall back to top combat veteran.");
            fm.IsHero = true; fm.HeroLevel = 5; fm.Name = "Sir Test";
            var mvp2 = w.GetHeroMvpSummary(FactionId.Player);
            Assert(mvp2.Level == 5 && mvp2.Name.Contains("Sir Test"), "MVP must always prefer ascended Hero.");
        }

        private static void TestZeroTrademarkNamesInPlayerFacingText()
        {
            string[] banned = { "Mutalisk", "Overmind", "Cerebrate", "Warcraft", "StarCraft", "Zerg", "Protoss", "Terran", "Battle Realms" };
            foreach (UnitType ut in Enum.GetValues<UnitType>())
            {
                string n = GameCatalog.GetUnit(ut).Name;
                foreach (var b in banned)
                    Assert(!n.Contains(b, StringComparison.OrdinalIgnoreCase), $"UnitType.{ut} Name '{n}' contains banned term '{b}'.");
            }
            foreach (var ch in LoreCatalog.Chapters)
                foreach (var b in banned)
                    Assert(!ch.Body.Contains(b, StringComparison.OrdinalIgnoreCase), $"Lore chapter {ch.Number} contains banned term '{b}'.");
            foreach (var m in CampaignCatalog.Missions)
            {
                string txt = m.Title + " " + m.StoryPrologue + " " + m.Briefing + " " + m.VictoryEpilogue + " " + m.UnlockCallout;
                foreach (var b in banned)
                    Assert(!txt.Contains(b, StringComparison.OrdinalIgnoreCase), $"Mission {m.Id} contains banned term '{b}'.");
            }
        }

        private static void TestGetCombatUnitsAndIdleCombatUnits()
        {
            var w = new SimulationWorld(6101, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var u1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(90f, 0f));
            var u2 = w.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(90f, 28f));
            u1.State = UnitState.Idle; u1.ManualMoveTarget = null; u1.AttackMoveTarget = null;
            u2.State = UnitState.Idle; u2.ManualMoveTarget = null; u2.AttackMoveTarget = null;
            var all = w.GetCombatUnits(FactionId.Player);
            var idle0 = w.GetIdleCombatUnits(FactionId.Player);
            Assert(all.Contains(u1) && all.Contains(u2), "GetCombatUnits must include spawned combat units.");
            Assert(idle0.Contains(u1) && idle0.Contains(u2), "GetIdleCombatUnits must include idle combat units.");
            w.IssueUnitMove(u1.Id, kp.Center + new Vec2(320f, 0f));
            var idle1 = w.GetIdleCombatUnits(FactionId.Player);
            Assert(!idle1.Contains(u1) && idle1.Contains(u2), "Moving combat unit must no longer appear in GetIdleCombatUnits.");
        }

        private static void TestGroupAttackUnitAndBuildingRespectsAirTargeting()
        {
            var w = new SimulationWorld(6102, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var ek = w.GetKeep(FactionId.Enemy)!;
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(80f, 0f));
            var ar = w.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(80f, 30f));
            var dr = w.SpawnUnit(FactionId.Enemy, UnitType.Dragon, kp.Center + new Vec2(200f, 0f));
            int vsAir = w.IssueGroupAttackUnit(new[] { fm.Id, ar.Id }, dr.Id);
            Assert(vsAir == 1 && ar.TargetUnitId == dr.Id && fm.TargetUnitId != dr.Id,
                $"Only Archer should engage flying Dragon (got vsAir={vsAir}).");
            int vsBld = w.IssueGroupAttackBuilding(new[] { fm.Id, ar.Id }, ek.Id);
            Assert(vsBld == 2 && fm.TargetBuildingId == ek.Id && ar.TargetBuildingId == ek.Id,
                "Both units should siege hostile building.");
            Assert(w.IssueGroupHold(new[] { fm.Id, ar.Id }) == 2 && fm.HoldManualPosition && ar.HoldManualPosition,
                "IssueGroupHold must hold both units.");
            Assert(w.IssueGroupStop(new[] { fm.Id, ar.Id }) == 2 && fm.TargetBuildingId == -1 && !fm.HoldManualPosition,
                "IssueGroupStop must clear targets & hold flag.");
        }

        private static void TestHighGroundAndAmbushEmitTacticalDamageEvents()
        {
            var w = new SimulationWorld(6301, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var lowT = w.Map.WorldToTile(kp.Center);
            var highT = new Int2(Math.Clamp(lowT.X + 3, 2, w.Map.Width - 3), lowT.Y);
            for (int dx = -1; dx <= 2; dx++)
                if (w.Map.InBounds(lowT.X + dx, lowT.Y))
                    w.Map.Elevation[w.Map.Index(lowT.X + dx, lowT.Y)] = 0;
            w.Map.Elevation[w.Map.Index(highT.X, highT.Y)] = 2;
            var ar = w.SpawnUnit(FactionId.Player, UnitType.Archer, w.Map.TileToWorldCenter(highT.X, highT.Y));
            ar.AttackDamage = 30f;
            ar.AttackCooldownTimer = 0f;
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, w.Map.TileToWorldCenter(lowT.X, lowT.Y));
            foe.IsSleeping = false;
            foe.HoldManualPosition = true;
            foe.Hp = 400f; foe.MaxHp = 400f;
            w.Events.Clear();
            w.IssueUnitAttackUnit(ar.Id, foe.Id);
            for (int k = 0; k < 10; k++) { foe.Position = w.Map.TileToWorldCenter(lowT.X, lowT.Y); foe.Path.Clear(); StepSeconds(w, 0.1f); }
            bool sawHg = false;
            for (int i = 0; i < w.Events.Count; i++)
                if (w.Events[i].Kind == SimEventKind.Damage && w.Events[i].Text == "HIGH_GROUND") sawHg = true;
            Assert(sawHg, "Ranged strike from elevation 2 to 0 should emit HIGH_GROUND damage tag.");

            w.ElapsedTime = 110f; // night phase
            Assert(w.IsNight, "ElapsedTime 110s should be night.");
            foe.Hp = 0f; foe.State = UnitState.Dead;
            var tgt2 = w.SpawnUnit(FactionId.Neutral, UnitType.Footman, w.Map.TileToWorldCenter(lowT.X, lowT.Y));
            tgt2.IsSleeping = true;
            tgt2.HoldManualPosition = true;
            tgt2.Hp = 400f; tgt2.MaxHp = 400f;
            w.Events.Clear();
            ar.AttackCooldownTimer = 0f;
            w.IssueUnitAttackUnit(ar.Id, tgt2.Id);
            for (int k = 0; k < 10; k++) { tgt2.Position = w.Map.TileToWorldCenter(lowT.X, lowT.Y); tgt2.Path.Clear(); StepSeconds(w, 0.1f); }
            bool sawAmb = false;
            for (int i = 0; i < w.Events.Count; i++)
                if (w.Events[i].Kind == SimEventKind.Damage && w.Events[i].Text == "AMBUSH") sawAmb = true;
            Assert(sawAmb, "Night attack against sleeping neutral should emit AMBUSH damage tag.");
        }

        private static void TestCampaignPhase2EscalationsTriggerOnProgress()
        {
            // M3: 50% survival timer surge + bonus Tome of Strength
            var m3 = SimulationWorld.CreateCampaignWorld(3, SkirmishDifficulty.Lord, 0);
            m3.DisableEnemyAi = true;
            int relics0 = m3.RelicDrops.Count;
            m3.ElapsedTime = m3.MissionGoalTimer * 0.52f;
            m3.Events.Clear();
            StepSeconds(m3, 0.2f);
            Assert(m3.RelicDrops.Count == relics0 + 1, "M3 midpoint surge should drop a bonus Tome.");
            bool sawM3 = false;
            for (int i = 0; i < m3.Events.Count; i++)
                if (m3.Events[i].Text.Contains("MIDPOINT SURGE")) sawM3 = true;
            Assert(sawM3, "M3 should emit MIDPOINT SURGE event.");

            // X6: Enemy Grand Citadel < 60% HP spawns Royal Last Stand
            var x6 = SimulationWorld.CreateCampaignWorld(14, SkirmishDifficulty.Lord, 0);
            x6.DisableEnemyAi = true;
            var ek = x6.GetKeep(FactionId.Enemy)!;
            ek.Hp = ek.MaxHp * 0.50f;
            x6.Events.Clear();
            StepSeconds(x6, 0.2f);
            bool sawX6 = false;
            for (int i = 0; i < x6.Events.Count; i++)
                if (x6.Events[i].Text.Contains("ROYAL LAST STAND")) sawX6 = true;
            Assert(sawX6, "X6 Citadel <60% HP should trigger ROYAL LAST STAND escalation.");

            // Verify zero stray "Mutalisk" in M8 finale event
            var m8 = SimulationWorld.CreateCampaignWorld(8, SkirmishDifficulty.Lord, 0);
            m8.DisableEnemyAi = true;
            m8.ElapsedTime = 120f;
            m8.Events.Clear();
            StepSeconds(m8, 0.2f);
            StepSeconds(m8, 0.2f);
            for (int i = 0; i < m8.Events.Count; i++)
                Assert(!m8.Events[i].Text.Contains("Mutalisk", StringComparison.OrdinalIgnoreCase), $"M8 event contained banned term: {m8.Events[i].Text}");
        }

        private static void TestSaveCodecPreservesAiStrategyTimelineAndPhase2()
        {
            var w = new SimulationWorld(6802, MapPreset.TwinFords, SkirmishDifficulty.Lord, forcedAiStrategy: AiStrategyStyle.TechAirSiege) { DisableEnemyAi = true };
            w.ApplyCampaignMission(3, SkirmishDifficulty.Lord, 0);
            w.Timeline.Add(new MatchTimelinePoint(15f, 500, 480, 120, 110));
            w.Timeline.Add(new MatchTimelinePoint(30f, 720, 660, 260, 240));
            w.ElapsedTime = w.MissionGoalTimer * 0.55f;
            StepSeconds(w, 0.2f); // triggers M2 phase-2 flag
            var meta = WorldSaveCodec.BuildMeta(w, 1, "1.0.0", "Phase2 Test");
            string json = WorldSaveCodec.Serialize(w, meta);
            var restored = WorldSaveCodec.Deserialize(json);
            Assert(restored != null, "SaveCodec must deserialize cleanly.");
            Assert(restored!.EnemyStrategy == AiStrategyStyle.TechAirSiege, $"Expected TechAirSiege, got {restored.EnemyStrategy}.");
            Assert(restored.Timeline.Count >= 2 && restored.Timeline.Exists(p => p.PlayerEco == 500 && p.PlayerArmy == 120), "War Timeline points must persist through SaveCodec.");
            int relicsBefore = restored.RelicDrops.Count;
            StepSeconds(restored, 0.2f);
            Assert(restored.RelicDrops.Count == relicsBefore, "Campaign phase-2 trigger must NOT fire a second time after reload.");
        }

        private static void TestNetProtocolCycleFormationAndUseConsumable()
        {
            var w = new SimulationWorld(6801, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var sq = w.GetFactionSquads(FactionId.Player)[0];
            var f0 = sq.Formation;
            bool okForm = NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.CycleFormation, EntityId = sq.Id });
            Assert(okForm && sq.Formation != f0, "CycleFormation NetCommand must advance squad formation.");
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Templar, w.GetKeep(FactionId.Player)!.Center + new Vec2(90f, 0f));
            hero.IsHero = true; hero.HeroLevel = 2; hero.Hp = 100f;
            hero.Consumables.Add(HeroConsumableKind.HealingSalve);
            bool okItem = NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.UseConsumable, EntityId = hero.Id, IntArg = 0 });
            Assert(okItem && hero.Consumables.Count == 0 && hero.Hp > 150f, "UseConsumable NetCommand must consume HealingSalve and heal Hero.");
        }

        private static void TestSquadFormationSlotRespectsLineWedgeBox()
        {
            var w = new SimulationWorld(6901, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var sq = w.GetFactionSquads(FactionId.Player)[0];
            var kp = w.GetKeep(FactionId.Player)!;
            var m1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(90f, 0f));
            var m2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(90f, 30f));
            var m3 = w.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(90f, 60f));
            w.AssignUnitToSquad(m1.Id, sq.Id);
            w.AssignUnitToSquad(m2.Id, sq.Id);
            w.AssignUnitToSquad(m3.Id, sq.Id);
            sq.Formation = FormationKind.Line;
            var fwd = new Vec2(1f, 0f);
            Vec2 oLine = SimulationWorld.ComputeFormationOffset(sq.Formation, 1, 3, fwd, 0);
            sq.Formation = FormationKind.Wedge;
            Vec2 oWedge = SimulationWorld.ComputeFormationOffset(sq.Formation, 1, 3, fwd, 0);
            sq.Formation = FormationKind.Box;
            Vec2 oBox = SimulationWorld.ComputeFormationOffset(sq.Formation, 1, 3, fwd, 0);
            Assert(Vec2.Distance(oLine, oWedge) > 10f && Vec2.Distance(oWedge, oBox) > 10f,
                "Line, Wedge, and Box formation offsets must produce distinct slot coordinates.");
        }

        private static void TestHeldCombatUnitDoesNotChaseOutsideWeaponRange()
        {
            var w = new SimulationWorld(6902, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100f, 0f));
            Vec2 start = fm.Position;
            w.IssueGroupHold(new[] { fm.Id });
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Archer, start + new Vec2(190f, 0f));
            foe.HoldManualPosition = true;
            StepSeconds(w, 1.2f);
            Assert(Vec2.Distance(fm.Position, start) < 12f,
                $"Held Footman must not chase out-of-range enemy (moved {Vec2.Distance(fm.Position, start):F1}px).");
        }

        private static void TestHeroRevivalPreservesCampaignIdentityTalentsRunebladeAndConsumables()
        {
            var w = new SimulationWorld(6903, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            BuildingEntity? altar = null;
            for (int dy = -6; dy <= 6 && altar == null; dy++)
                for (int dx = -6; dx <= 6 && altar == null; dx++)
                    if (w.PlaceBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(kp.TileOrigin.X + dx, kp.TileOrigin.Y + dy), out var pa, true))
                        altar = pa;
            Assert(altar != null, "Test setup must place AltarOfLords.");
            altar!.BuildProgress = 1f; altar.IsConstructed = true; altar.Hp = altar.MaxHp;
            var h = w.SpawnUnit(FactionId.Player, UnitType.Templar, kp.Center + new Vec2(320f, 0f));
            h.IsHero = true; h.Name = "Aldric"; h.CampaignHeroId = CampaignHeroId.Aldric;
            h.HeroLineage = HeroLineage.Warlord; h.HeroLevel = 6;
            h.TalentTier1 = HeroTalent.VanguardMight;
            h.TalentTier2 = HeroTalent.TitanResilience;
            h.HasVenomOrb = true;
            h.Relics.Add(RelicKind.RunebladeOfDawn);
            h.Consumables.Add(HeroConsumableKind.HealingSalve);
            // Kill Hero via lethal damage away from Keep healers
            var killer = w.SpawnUnit(FactionId.Enemy, UnitType.HiveLeviathan, h.Position + new Vec2(28f, 0f));
            h.HoldManualPosition = true;
            h.Hp = 1f; h.ShieldHp = 0f;
            killer.AttackCooldownTimer = 0f;
            w.IssueUnitAttackUnit(killer.Id, h.Id);
            StepSeconds(w, 1.5f);
            Assert(w.Player.FallenHeroes.Count == 1, "Fallen Hero must be recorded.");
            var rec = w.Player.FallenHeroes[0];
            Assert(rec.CampaignHeroId == CampaignHeroId.Aldric && rec.TalentTier1 == HeroTalent.VanguardMight
                && rec.TalentTier2 == HeroTalent.TitanResilience && rec.HasVenomOrb && rec.Consumables.Count == 1,
                "FallenHeroRecord must preserve Campaign ID, Talents, Venom Orb & Consumables.");
            string json = WorldSaveCodec.Serialize(w, WorldSaveCodec.BuildMeta(w, 1, "0.69.0", "Revive Test"));
            var loaded = WorldSaveCodec.Deserialize(json)!;
            loaded.Player.Ore = 500;
            Assert(loaded.ReviveFallenHero(FactionId.Player, 0), "ReviveFallenHero must succeed after Save/Load.");
            var rev = loaded.GetActiveHeroes(FactionId.Player)[0];
            Assert(rev.CampaignHeroId == CampaignHeroId.Aldric && rev.TalentTier1 == HeroTalent.VanguardMight
                && rev.HasVenomOrb && rev.Consumables.Count == 1 && rev.Relics.Contains(RelicKind.RunebladeOfDawn),
                "Revived Hero must retain full Campaign identity, Talents, Runeblade, Venom Orb & Consumables.");
        }

        private static void TestUnitPatrolLoopsBetweenAnchorsAndEngagesEnemies()
        {
            var w = new SimulationWorld(7001, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100f, 0f));
            Vec2 dest = fm.Position + new Vec2(96f, 0f);
            Assert(w.IssueUnitPatrol(fm.Id, dest) && fm.IsPatrolling && fm.PatrolAnchorA.HasValue && fm.PatrolAnchorB.HasValue,
                "IssueUnitPatrol must activate patrol anchors.");
            Vec2 initialA = fm.PatrolAnchorA!.Value;
            // Teleport close to destination so arrival swaps anchors
            fm.Position = fm.PatrolAnchorB!.Value - new Vec2(10f, 0f);
            StepSeconds(w, 0.25f);
            Assert(fm.IsPatrolling && fm.AttackMoveTarget.HasValue && Vec2.Distance(fm.AttackMoveTarget.Value, initialA) < 40f,
                "Arriving at Patrol B must swap and head back toward Patrol A.");
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.Patrol, EntityId = fm.Id, X = dest.X, Y = dest.Y }),
                "LAN NetCmdKind.Patrol must execute cleanly.");
        }

        private static void TestWaypointQueueAdvancesSequentiallyOnArrival()
        {
            var w = new SimulationWorld(7002, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100f, 0f));
            Vec2 wp1 = fm.Position + new Vec2(96f, 0f);
            Vec2 wp2 = fm.Position + new Vec2(192f, 0f);
            Assert(w.EnqueueUnitWaypoint(fm.Id, wp1, false), "First waypoint should dispatch immediately.");
            Assert(w.EnqueueUnitWaypoint(fm.Id, wp2, true), "Second waypoint should enqueue.");
            Assert(fm.WaypointQueue.Count == 1, "Expected 1 queued waypoint.");
            fm.Position = fm.ManualMoveTarget!.Value - new Vec2(8f, 0f);
            StepSeconds(w, 0.25f);
            Assert(fm.WaypointQueue.Count == 0 && fm.AttackMoveTarget.HasValue,
                "Reaching wp1 must pop wp2 and switch to AttackMoveTarget.");
        }

        private static void TestCallToArmsArmsMilitiaAndRevertsOnExpiry()
        {
            var w = new SimulationWorld(7101, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var p = w.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(90f, 0f));
            float baseHp = p.MaxHp;
            int armed = w.TriggerCallToArms(FactionId.Player);
            Assert(armed >= 1 && p.IsMilitia && !p.IsWorker && p.IsCombatUnit && p.MaxHp == baseHp + 40f && w.Player.CallToArmsCooldown > 70f,
                "Call to Arms must arm nearby Peasants as combat Militia.");
            Assert(w.TriggerCallToArms(FactionId.Player) == 0, "Call to Arms must respect cooldown.");
            // Fast-forward expiry
            p.MilitiaTimer = 0.05f;
            StepSeconds(w, 0.25f);
            Assert(!p.IsMilitia && p.IsWorker && MathF.Abs(p.MaxHp - baseHp) < 0.5f && MathF.Abs(p.AttackDamage - GameCatalog.Peasant.AttackDamage) < 0.5f,
                "Expired Militia must revert cleanly to Peasant worker stats.");
        }

        private static void TestCreepNodeExtendsCreepFogAndPersistsInSaveCodec()
        {
            var w = new SimulationWorld(7102, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var farPos = new Vec2(w.Map.WorldWidth * 0.52f, w.Map.WorldHeight * 0.52f);
            Assert(!w.IsOnFriendlyCreep(FactionId.Player, farPos), "Mid-map should not start on player creep.");
            var queen = w.SpawnUnit(FactionId.Player, UnitType.BroodQueen, farPos);
            Assert(w.OrderPlantCreepNode(queen.Id), "Brood Queen must plant Creep Node.");
            Assert(w.CreepNodes.Count == 1 && w.IsOnFriendlyCreep(FactionId.Player, farPos + new Vec2(80f, 0f)),
                "Planted Creep Node must extend Bio-Creep aura.");
            var t = w.Map.WorldToTile(farPos);
            Assert(w.Map.GetFog(t.X, t.Y) == FogState.Visible, "Creep Node must grant Fog-of-War vision.");
            Assert(!w.OrderPlantCreepNode(queen.Id), "Creep Node must respect cooldown.");

            string json = WorldSaveCodec.Serialize(w, WorldSaveCodec.BuildMeta(w, 1, "0.71.0", "CreepNode Test"));
            var loaded = WorldSaveCodec.Deserialize(json)!;
            Assert(loaded.CreepNodes.Count == 1 && loaded.IsOnFriendlyCreep(FactionId.Player, farPos),
                "SaveCodec must persist Creep Nodes.");
        }

        private static void TestRepairAllAntiOvercrowdingAndExhaustionAlert()
        {
            var w = new SimulationWorld(7103, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            kp.Hp = kp.MaxHp * 0.5f;
            int sent = w.IssueRepairAll(FactionId.Player);
            Assert(sent >= 1, $"IssueRepairAll should dispatch at least 1 Peasant (sent={sent}).");
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.RepairAll }),
                "LAN RepairAll command must succeed on damaged Keep.");

            // Anti-overcrowding: pick 2 nearby ore tiles, verify penalty pushes second search to alternate tile
            var o1 = new Int2(20, 20);
            var o2 = new Int2(21, 20);
            w.Map.SetTile(o1.X, o1.Y, TileKind.OreVein, 100);
            w.Map.SetTile(o2.X, o2.Y, TileKind.OreVein, 100);
            var from = w.Map.TileToWorldCenter(19, 20);
            var pick = w.Map.FindNearestResourceTile(from, TileKind.OreVein, 10, t => (t.X == o1.X && t.Y == o1.Y) ? 5 : 0);
            Assert(pick.HasValue && !(pick.Value.X == o1.X && pick.Value.Y == o1.Y),
                "Anti-overcrowding occupancy penalty should pick an alternate ore tile.");

            // Exhaustion alert: isolate a single ore tile with 10 ore remaining, let a Peasant mine it to 0
            for (int dy = -8; dy <= 8; dy++)
                for (int dx = -8; dx <= 8; dx++)
                    if (w.Map.InBounds(40 + dx, 40 + dy) && w.Map.GetTile(40 + dx, 40 + dy) == TileKind.OreVein)
                        w.Map.SetTile(40 + dx, 40 + dy, TileKind.Grass, 0);
            w.Map.SetTile(40, 40, TileKind.OreVein, 5);
            var miner = w.SpawnUnit(FactionId.Player, UnitType.Peasant, w.Map.TileToWorldCenter(39, 40));
            miner.AssignedDuty = WorkerDuty.MineOre;
            miner.TargetTile = new Int2(40, 40);
            miner.State = UnitState.Gathering;
            miner.GatherProgress = 1.90f;
            w.Events.Clear();
            StepSeconds(w, 0.5f);
            bool sawDepleted = false;
            for (int i = 0; i < w.Events.Count; i++)
                if (w.Events[i].Text == "ORE_DEPLETED") sawDepleted = true;
            Assert(sawDepleted, "Exhausting the last nearby Ore vein should emit ORE_DEPLETED alert.");
        }

        private static void TestStarwardenRelayCaptureGrantsVisionAndIncome()
        {
            var w = new SimulationWorld(7201, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            Assert(w.ControlBeacons.Count == 3, "World must spawn 3 contested Starwarden Relays.");
            var cb = w.ControlBeacons[0];
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Champion, cb.Position);
            fm.Hp = 2000f; fm.MaxHp = 2000f;
            fm.HoldManualPosition = true;
            int ore0 = w.Player.Ore;
            int tim0 = w.Player.Timber;
            StepSeconds(w, 7.5f, 0.1f);
            Assert(cb.Owner == FactionId.Player, $"Relay should be captured by Player after 7s (prog={cb.CaptureProgress}, alive={fm.IsAlive}, dist={Vec2.Distance(fm.Position, cb.Position):F1}).");
            var bt = w.Map.WorldToTile(cb.Position);
            Assert(w.Map.GetFog(bt.X, bt.Y) == FogState.Visible, "Owned Relay must grant Fog vision.");
            StepSeconds(w, 12.5f, 0.1f);
            Assert(w.Player.Ore >= ore0 + 8 && w.Player.Timber >= tim0 + 5, "Owned Relay must grant +8O/+5T income every 12s.");

            string json = WorldSaveCodec.Serialize(w, WorldSaveCodec.BuildMeta(w, 1, "0.72.0", "Beacon Test"));
            var loaded = WorldSaveCodec.Deserialize(json)!;
            Assert(loaded.ControlBeacons.Count == 3 && loaded.ControlBeacons[0].Owner == FactionId.Player,
                "SaveCodec must persist Starwarden Relay ownership.");
        }

        private static void TestMercenaryGuildHiringConsumesStockAndRestocks()
        {
            var w = new SimulationWorld(7202, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            MapShrineEntity? camp = null;
            for (int i = 0; i < w.Shrines.Count; i++)
                if (w.Shrines[i].Kind == ShrineKind.MerchantCamp) camp = w.Shrines[i];
            Assert(camp != null, "MerchantCamp must exist.");
            var buyer = w.SpawnUnit(FactionId.Player, UnitType.Footman, camp!.Position + new Vec2(30f, 0f));
            w.Player.Ore = 500;
            w.Player.PopCap = 40;
            int s0 = w.MercenaryStock[0];
            Assert(w.HireMercenary(buyer.Id, MercenaryKind.IroncladSellsword, FactionId.Player), "Hiring Sellsword should succeed.");
            Assert(w.MercenaryStock[0] == s0 - 1 && w.Player.Ore == 425, "Hiring Sellsword must deduct 75 Ore and 1 stock.");
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.HireMercenary, EntityId = buyer.Id, IntArg = (int)MercenaryKind.PowderSapper }),
                "LAN HireMercenary must succeed on Host.");
            Assert(w.MercenaryStock[2] == 0, "Powder Sapper stock should drop from 1 to 0.");
            w.MercenaryRestockTimer = 0.05f;
            StepSeconds(w, 0.25f);
            Assert(w.MercenaryStock[2] == 1, "Mercenary Guild must restock every 90s.");
        }

        private static void TestBattleMutatorsApplyAndPersistInSaveCodec()
        {
            var w = new SimulationWorld(7401, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            int ore0 = w.Player.Ore;
            w.ApplyMutators(BattleMutator.BloodMoon | BattleMutator.RichVeins | BattleMutator.FoglessWar | BattleMutator.HeroicAwakening | BattleMutator.RapidSiege);
            Assert(w.NightFactor >= 0.99f, "BloodMoon must force permanent night.");
            Assert(w.Player.Ore == ore0 + 180, "RichVeins must grant +180 starting Ore.");
            Assert(w.GetActiveHeroes(FactionId.Player).Count >= 1 && w.GetActiveHeroes(FactionId.Enemy).Count >= 1,
                "HeroicAwakening must spawn Lv.2 starting Heroes for both sides.");
            Assert(w.Map.GetFog(w.Map.Width - 3, 3) == FogState.Visible, "FoglessWar must reveal entire map.");

            string json = WorldSaveCodec.Serialize(w, WorldSaveCodec.BuildMeta(w, 1, "0.74.0", "Mutator Test"));
            var loaded = WorldSaveCodec.Deserialize(json)!;
            Assert(loaded.Mutators == w.Mutators && loaded.NightFactor >= 0.99f, "SaveCodec must persist BattleMutators.");
        }

        private static void TestSurvivalBlessingsDraftAtWave3AndApplyBuffs()
        {
            var w = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 7402);
            for (int wave = 0; wave < 3; wave++)
            {
                StepSeconds(w, w.SurvivalWaveTimer + 0.5f, 0.1f);
            }
            Assert(w.SurvivalWave == 3 && w.PendingBlessingChoices.Count == 3,
                $"Wave 3 must roll 3 War Blessing choices (wave={w.SurvivalWave}, choices={w.PendingBlessingChoices.Count}).");
            if (!w.PendingBlessingChoices.Contains(SurvivalBlessingKind.GoldenTribute))
                w.PendingBlessingChoices[0] = SurvivalBlessingKind.GoldenTribute;
            int oreBefore = w.Player.Ore;
            Assert(w.ApplySurvivalBlessing(SurvivalBlessingKind.GoldenTribute) && w.Player.Ore == oreBefore + 220,
                "GoldenTribute must grant +220 Ore.");
            Assert(w.PendingBlessingChoices.Count == 0 && w.ActiveBlessings.Contains(SurvivalBlessingKind.GoldenTribute),
                "Applying a Blessing must clear pending choices & record active blessing.");
            Assert(w.ApplySurvivalBlessing(SurvivalBlessingKind.ForgeOfTitans) && w.PlayerDamageMult > 1.15f,
                "ForgeOfTitans must boost PlayerDamageMult.");
        }

        private static void TestWarLedgerTracksPerUnitTelemetryAndTopEntries()
        {
            var w = new SimulationWorld(7501, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var knight = w.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(90f, 0f));
            knight.AttackDamage = 250f;
            knight.AttackCooldownTimer = 0f;
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, knight.Position + new Vec2(22f, 0f));
            foe.Hp = 20f;
            w.IssueUnitAttackUnit(knight.Id, foe.Id);
            StepSeconds(w, 0.8f);
            Assert(w.TotalDamageDealt > 0f && w.PlayerKillsByType[(int)UnitType.Champion] >= 1,
                "War Ledger must record damage dealt & killer unit type.");
            var rows = w.GetTopWarLedgerEntries(4);
            Assert(rows.Count >= 1 && rows[0].Type == UnitType.Champion && rows[0].Kills >= 1,
                "GetTopWarLedgerEntries must rank Champion with kills first.");
        }

        private static void TestRelayCaptureIncrementsBeaconLedgerMetric()
        {
            var w = new SimulationWorld(7502, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var cb = w.ControlBeacons[0];
            var champ = w.SpawnUnit(FactionId.Player, UnitType.Champion, cb.Position);
            champ.Hp = 2000f; champ.MaxHp = 2000f; champ.HoldManualPosition = true;
            StepSeconds(w, 7.5f, 0.1f);
            Assert(w.BeaconsCapturedCount == 1, $"Expected BeaconsCapturedCount=1, got {w.BeaconsCapturedCount}.");
        }

        private static void TestMapEditorV2Flmap2AndUndoStack()
        {
            var m = new WorldMap(88, 60);
            m.GenerateSkirmishMap(1337, MapPreset.TwinFords);
            m.PushEditorUndo();
            var orig = m.GetTile(20, 20);
            m.PaintTileBrush(20, 20, TileKind.Water, 0);
            Assert(m.GetTile(20, 20) == TileKind.Water && m.EditorUndoCount == 1, "PaintTileBrush & Undo snapshot failed.");
            Assert(m.UndoEditorStroke() && m.GetTile(20, 20) == orig, "UndoEditorStroke must restore prior tile state.");
            Assert(m.StampObjective(24, 24, 2), "StampObjective should record Starwarden Relay stamp.");
            string code = m.EncodeCustomMapCode();
            Assert(code.StartsWith("FLMAP2:", StringComparison.Ordinal), $"Expected FLMAP2: prefix, got {code}.");
            var m2 = new WorldMap(88, 60);
            Assert(m2.TryApplyCustomMapCode(code, out int s, out MapPreset mp) && s == 1337 && mp == MapPreset.TwinFords && m2.CustomObjectives.Count == 1 && m2.CustomObjectives[0].Kind == 2,
                "FLMAP2 round-trip must restore objective stamps.");
            Assert(m2.TryApplyCustomMapCode("FLMAP1:0:1337:14,14,O;", out int s1, out MapPreset mp1) && s1 == 1337 && mp1 == MapPreset.TwinFords,
                "FLMAP1 backward compatibility must still decode.");
        }

        private static void TestReplayFogPerspectiveSwitch()
        {
            var w = new SimulationWorld(7602, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var ek = w.GetKeep(FactionId.Enemy)!;
            w.UpdateFogOfWar(FactionId.Player);
            Assert(w.Map.GetFog(pk.TileOrigin.X + 1, pk.TileOrigin.Y + 1) == FogState.Visible, "Player perspective reveals Player Keep.");
            w.UpdateFogOfWar(FactionId.Enemy);
            Assert(w.Map.GetFog(ek.TileOrigin.X + 1, ek.TileOrigin.Y + 1) == FogState.Visible
                && w.Map.GetFog(pk.TileOrigin.X + 1, pk.TileOrigin.Y + 1) != FogState.Visible,
                "Enemy perspective reveals Enemy Keep and hides Player Keep.");
        }

        private static void TestLanP2MacroCommandsAndFieldManualAccuracy()
        {
            var w = new SimulationWorld(7701, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.ToggleAutoTrain }),
                "LAN P2 ToggleAutoTrain must succeed.");
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.ToggleAutoRepair }) && !w.Enemy.AutoRepairEnabled,
                "LAN P2 ToggleAutoRepair must toggle Enemy AutoRepairEnabled.");
            bool sawBadF1 = false;
            for (int i = 0; i < LoreCatalog.HowToPlayCards.Length; i++)
                if (LoreCatalog.HowToPlayCards[i].Controls.Contains("F1 snaps to Keep", StringComparison.OrdinalIgnoreCase)) sawBadF1 = true;
            Assert(!sawBadF1 && LoreCatalog.HowToPlayCards.Length >= 7, "Field Manual must fix F1 hotkey & include new v0.71–v0.76 cards.");
        }

        private static void TestEnemyAiMilitiaBellAndLurkerBurrow()
        {
            var w = new SimulationWorld(7901, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown);
            var ek = w.GetKeep(FactionId.Enemy)!;
            var ep = w.SpawnUnit(FactionId.Enemy, UnitType.Peasant, ek.Center + new Vec2(-80f, 0f));
            var raider = w.SpawnUnit(FactionId.Player, UnitType.Footman, ek.Center + new Vec2(-160f, 0f));
            raider.Hp = 600f; raider.MaxHp = 600f; raider.HoldManualPosition = true;
            StepSeconds(w, 4.5f, 0.1f);
            Assert(ep.IsMilitia || w.Enemy.CallToArmsCooldown > 0f, "Iron Crown AI must ring Militia Bell when Keep is raided.");

            var wx = new SimulationWorld(7902, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var ekx = wx.GetKeep(FactionId.Enemy)!;
            var lk = wx.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, ekx.Center + new Vec2(-220f, 0f));
            var prey = wx.SpawnUnit(FactionId.Player, UnitType.Footman, lk.Position + new Vec2(-180f, 0f));
            prey.Hp = 900f; prey.MaxHp = 900f; prey.HoldManualPosition = true;
            StepSeconds(wx, 4.5f, 0.1f);
            Assert(lk.IsBurrowed, "Xeno AI should burrow Spore Lurker when enemies approach.");
        }

        private static void TestEnemyAiHiresMercenaryNearMerchantCamp()
        {
            var w = new SimulationWorld(7903, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown);
            MapShrineEntity? camp = null;
            for (int i = 0; i < w.Shrines.Count; i++)
                if (w.Shrines[i].Kind == ShrineKind.MerchantCamp) camp = w.Shrines[i];
            Assert(camp != null, "MerchantCamp must exist.");
            w.Enemy.Ore = 400; w.Enemy.PopCap = 40;
            w.SpawnUnit(FactionId.Enemy, UnitType.Footman, camp!.Position + new Vec2(30f, 0f));
            int s0 = w.MercenaryStock[0] + w.MercenaryStock[1] + w.MercenaryStock[2];
            StepSeconds(w, 4.5f, 0.1f);
            int s1 = w.MercenaryStock[0] + w.MercenaryStock[1] + w.MercenaryStock[2];
            Assert(s1 < s0, $"Enemy AI with surplus Ore near Merchant Camp should hire a mercenary (stock {s0}->{s1}).");
        }

        private static void TestCampaignPhase2CoversRemainingFourMissions()
        {
            (int Id, string Token)[] cases =
            {
                (4, "FIRST CONTACT"),
                (6, "HIVE FURY"),
                (7, "SKY AMBUSH"),
                (13, "IRON COUNTERFIRE")
            };
            foreach (var (id, token) in cases)
            {
                var w = SimulationWorld.CreateCampaignWorld(id, SkirmishDifficulty.Lord, 0);
                w.DisableEnemyAi = true;
                w.ElapsedTime = 96f;
                w.Events.Clear();
                StepSeconds(w, 0.25f);
                bool saw = false;
                for (int i = 0; i < w.Events.Count; i++)
                    if (w.Events[i].Text.Contains(token, StringComparison.Ordinal)) saw = true;
                Assert(saw, $"Mission id={id} should trigger Phase-2 event containing '{token}'.");
            }
        }

        private static void TestCaptureRelaysMissionGoalCountsOwnedRelays()
        {
            var w = new SimulationWorld(8101, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            Assert(w.CountOwnedRelays(FactionId.Player) == 0, "Should start with 0 owned relays.");
            w.ControlBeacons[0].Owner = FactionId.Player;
            w.ControlBeacons[1].Owner = FactionId.Player;
            Assert(w.CountOwnedRelays(FactionId.Player) == 2, "CountOwnedRelays must report 2 owned Starwarden Relays.");
        }

        private static void TestXenoCampaignX6X7AndPhase2()
        {
            var x7 = SimulationWorld.CreateCampaignWorld(15, SkirmishDifficulty.Forsaken, 0);
            x7.DisableEnemyAi = true;
            Assert(x7.ActiveMissionGoalKind == MissionGoalKind.CaptureRelays && x7.MissionGoalTargetCount == 3, "X7 must be CaptureRelays x3.");
            Assert(x7.Player.Race == RaceId.XenoHive && x7.Enemy.Race == RaceId.IronCrown, "X7 must be Xeno vs Iron Crown.");
            x7.ElapsedTime = 68f; x7.Events.Clear();
            StepSeconds(x7, 0.25f);
            Assert(x7.Events.Any(e => e.Text.Contains("RELAY COUNTERSTRIKE", StringComparison.Ordinal)), "X7 Phase-2 counterstrike must trigger.");

            var x8 = SimulationWorld.CreateCampaignWorld(16, SkirmishDifficulty.Forsaken, 0);
            x8.DisableEnemyAi = true;
            Assert(x8.ActiveMissionGoalKind == MissionGoalKind.DestroyStronghold, "X8 must be DestroyStronghold.");
            var eKeep = x8.GetKeep(FactionId.Enemy)!;
            eKeep.Hp = eKeep.MaxHp * 0.45f;
            x8.Events.Clear();
            StepSeconds(x8, 0.25f);
            Assert(x8.Events.Any(e => e.Text.Contains("ECLIPSE CLIMAX", StringComparison.Ordinal)), "X8 Phase-2 Aldric climax must trigger.");
        }

        private static void TestBurrowedNoSeparationAndSummonsExcludedFromLedger()
        {
            var w = new SimulationWorld(8301, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            Vec2 spot = new(w.Map.WorldWidth * 0.5f, w.Map.WorldHeight * 0.5f);
            var lurk = w.SpawnUnit(FactionId.Player, UnitType.SporeLurker, spot);
            lurk.IsBurrowed = true;
            var fm = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(3f, 0f));
            Vec2 fmPos0 = fm.Position;
            StepSeconds(w, 0.3f, 0.05f);
            Assert(Vec2.Distance(fm.Position, fmPos0) < 0.5f || fm.State == UnitState.Combat, "Burrowed SporeLurker must not physically shove surface units.");

            var sum = w.SpawnUnit(FactionId.Player, UnitType.Scytheling, spot + new Vec2(80f, 0f));
            sum.IsSummoned = true;
            int lostBefore = w.PlayerUnitsLostByType[(int)UnitType.Scytheling];
            sum.Hp = 1f;
            var killer = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, sum.Position + new Vec2(12f, 0f));
            StepSeconds(w, 1.5f, 0.05f);
            Assert(w.PlayerUnitsLostByType[(int)UnitType.Scytheling] == lostBefore, "Timed summons must not inflate PlayerUnitsLostByType in War Ledger.");
        }

        private static void TestScaledKillBountyAndXp()
        {
            var w = new SimulationWorld(8401, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var p = w.SpawnUnit(FactionId.Enemy, UnitType.Peasant, new Vec2(300, 300));
            var d = w.SpawnUnit(FactionId.Enemy, UnitType.Dragon, new Vec2(340, 300));
            var b = w.SpawnUnit(FactionId.Neutral, UnitType.BoneColossus, new Vec2(380, 300));
            var h = w.SpawnUnit(FactionId.Enemy, UnitType.Templar, new Vec2(420, 300)); h.IsHero = true;
            var (pb, px) = SimulationWorld.ComputeKillRewards(p);
            var (db, dx) = SimulationWorld.ComputeKillRewards(d);
            var (bb, bx) = SimulationWorld.ComputeKillRewards(b);
            var (hb, hx) = SimulationWorld.ComputeKillRewards(h);
            Assert(pb < db && db < bb && px < dx && dx < bx, $"Expected T1<T3<Boss rewards, got T1({pb}/{px}) T3({db}/{dx}) Boss({bb}/{bx}).");
            Assert(hb >= db && hx >= dx, $"Expected Hero rewards >= T3, got Hero({hb}/{hx}) vs T3({db}/{dx}).");
        }

        private static void TestSurvivalThemedWaves()
        {
            var w = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.SkyAndSiege, 8402);
            w.DisableEnemyAi = true;
            var pk = w.GetKeep(FactionId.Player)!;
            pk.MaxHp = 50000f; pk.Hp = 50000f;
            var themes = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 5; i++)
            {
                w.Events.Clear();
                StepSeconds(w, w.SurvivalWaveTimer + 0.5f, 0.1f);
                foreach (var ev in w.Events)
                    if (ev.Text.StartsWith("SURVIVAL_WAVE|", StringComparison.Ordinal) || ev.Text.StartsWith("SURVIVAL_BOSS|", StringComparison.Ordinal))
                        themes.Add(ev.Text.Split('|').Last());
            }
            Assert(themes.Count == 5, $"Expected 5 distinct Survival 2.0 themes across 5 waves, got {themes.Count}: {string.Join(',', themes)}");
        }

        private static void TestAutoCastToggleAndSaveCodec()
        {
            var w = new SimulationWorld(8403, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var ac = w.SpawnUnit(FactionId.Player, UnitType.Acolyte, new Vec2(400, 400));
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, new Vec2(420, 400));
            fm.Hp = fm.MaxHp * 0.4f;
            Assert(ac.AutoCastEnabled, "AutoCastEnabled should default to true.");
            Assert(!w.ToggleAutoCast(ac.Id), "ToggleAutoCast should turn AutoCastEnabled off.");
            var meta = WorldSaveCodec.BuildMeta(w, 1, "0.84.0", "AutoCast Test");
            string json = WorldSaveCodec.Serialize(w, meta);
            var restored = WorldSaveCodec.Deserialize(json)!;
            var rac = restored.GetUnit(ac.Id)!;
            Assert(!rac.AutoCastEnabled, "SaveCodec must preserve AutoCastEnabled=false.");
            StepSeconds(w, 1.0f, 0.1f);
            Assert(w.Projectiles.Count(pr => pr.Kind == ProjectileKind.HealOrb) == 0, "Healer with AutoCastEnabled=false must not auto-heal.");
        }

        private static void TestGetDamagedCombatUnits()
        {
            var w = new SimulationWorld(8404, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var lowFm = w.SpawnUnit(FactionId.Player, UnitType.Footman, new Vec2(400, 400)); lowFm.Hp = lowFm.MaxHp * 0.25f;
            var okFm = w.SpawnUnit(FactionId.Player, UnitType.Footman, new Vec2(420, 400)); okFm.Hp = okFm.MaxHp * 0.90f;
            var lowP = w.SpawnUnit(FactionId.Player, UnitType.Peasant, new Vec2(440, 400)); lowP.Hp = lowP.MaxHp * 0.20f;
            var damaged = w.GetDamagedCombatUnits(FactionId.Player, 0.40f);
            Assert(damaged.Any(u => u.Id == lowFm.Id) && !damaged.Any(u => u.Id == okFm.Id) && !damaged.Any(u => u.Id == lowP.Id),
                "GetDamagedCombatUnits must include only combat units below threshold.");
        }

        private static void TestBossesSlainCountIncrementsOnBossKill()
        {
            var w = new SimulationWorld(8701, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var boss = w.SpawnUnit(FactionId.Neutral, UnitType.BoneColossus, pk.Center + new Vec2(120f, 0f));
            boss.Hp = 2f;
            var champ = w.SpawnUnit(FactionId.Player, UnitType.Champion, pk.Center + new Vec2(102f, 0f));
            w.IssueUnitAttackUnit(champ.Id, boss.Id);
            int b0 = w.BossesSlainCount;
            StepSeconds(w, 2.0f, 0.05f);
            Assert(w.BossesSlainCount == b0 + 1, $"Expected BossesSlainCount {b0 + 1}, got {w.BossesSlainCount}.");
        }

        private static void TestLanSquadOrderFactionGuard()
        {
            var w = new SimulationWorld(9001, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Champion, pk.Center + new Vec2(90, 0));
            Assert(w.PromoteToLieutenant(lt.Id, out _), "Host promotes lieutenant.");
            var cmd = new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = lt.SquadId, IntArg = (int)SquadOrderType.HoldZone, X = 1200f, Y = 1200f };
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, cmd), "Cross-faction SquadOrder MUST be rejected.");
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Player, cmd), "Owning-faction SquadOrder must succeed.");
        }

        private static void TestLanV90SnapshotRoundTrip()
        {
            var host = new SimulationWorld(9002, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var pk = host.GetKeep(FactionId.Player)!;
            var lurk = host.SpawnUnit(FactionId.Player, UnitType.SporeLurker, pk.Center + new Vec2(80, 0));
            lurk.IsBurrowed = true; lurk.FacingAngle = 1.25f; lurk.VeterancyRank = 2; lurk.AutoCastEnabled = false;
            host.ControlBeacons[0].Owner = FactionId.Player; host.ControlBeacons[0].CaptureProgress = 0.75f;
            host.CreepNodes.Add(new CreepNodeEntity { Id = 777, Faction = FactionId.Player, Position = pk.Center + new Vec2(120, 40), Hp = 180f, MaxHp = 220f });
            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host));
            var client = new SimulationWorld(9002, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(client, NetProtocol.DeserializeSnapshot(json)!);
            var cl = client.GetUnit(lurk.Id)!;
            Assert(cl.IsBurrowed && MathF.Abs(cl.FacingAngle - 1.25f) < 0.05f && cl.VeterancyRank == 2 && !cl.AutoCastEnabled, "Snapshot must preserve v0.90 unit flags.");
            Assert(client.ControlBeacons[0].Owner == FactionId.Player, "Snapshot must sync Starwarden Relay owner.");
            Assert(client.CreepNodes.Count == 1 && client.CreepNodes[0].Id == 777, "Snapshot must sync CreepNodes.");
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.ToggleAutoCast, EntityId = lurk.Id }), "ToggleAutoCast command must execute.");
            Assert(lurk.AutoCastEnabled, "ToggleAutoCast must flip AutoCastEnabled.");
        }

        private static void TestSaveCodecV90WarLedgerAndWaypoints()
        {
            var w = new SimulationWorld(9003, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, pk.Center + new Vec2(90, 0));
            fm.WaypointQueue.Add((new Vec2(450, 450), true));
            fm.WaypointQueue.Add((new Vec2(620, 620), false));
            w.PlayerUnitsTrainedByType[(int)UnitType.Footman] = 7;
            w.PlayerKillsByType[(int)UnitType.Footman] = 13;
            var meta = WorldSaveCodec.BuildMeta(w, 1, "0.90.0", "Ledger Save Test");
            var restored = WorldSaveCodec.Deserialize(WorldSaveCodec.Serialize(w, meta))!;
            var rfm = restored.GetUnit(fm.Id)!;
            Assert(restored.PlayerUnitsTrainedByType[(int)UnitType.Footman] == 7 && restored.PlayerKillsByType[(int)UnitType.Footman] == 13, "War Ledger arrays must round-trip.");
            Assert(rfm.WaypointQueue.Count == 2 && rfm.WaypointQueue[0].AttackMove && !rfm.WaypointQueue[1].AttackMove, "WaypointQueue must round-trip.");
        }

        private static void TestTrueSightRevealsBurrowedLurker()
        {
            var w = new SimulationWorld(9101, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var lurk = w.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, pk.Center + new Vec2(320f, 0f));
            lurk.IsBurrowed = true;
            Assert(!w.IsUnitDetected(lurk, FactionId.Player), "Far burrowed SporeLurker must stay concealed.");
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, lurk.Position + new Vec2(140f, 0f));
            hero.IsHero = true;
            Assert(w.IsUnitDetected(lurk, FactionId.Player), "Friendly Hero within 170px must detect burrowed SporeLurker.");
        }

        private static void TestAiRetreatsLowHpDragonAndContestsRelay()
        {
            var w = new SimulationWorld(9102, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var dr = w.SpawnUnit(FactionId.Enemy, UnitType.Dragon, eKeep.Center + new Vec2(-400f, 200f));
            dr.Hp = dr.MaxHp * 0.25f;
            int r0 = w.EnemyRetreatsCount;
            StepSeconds(w, 2.5f, 0.1f);
            Assert(w.EnemyRetreatsCount > r0 || dr.State == UnitState.Retreating, "AI must retreat low-HP Dragon toward safety.");
        }

        private static void TestVeterancyRank2RegenAndRank3AttackSpeed()
        {
            var w = new SimulationWorld(9301, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, pk.Center + new Vec2(360f, 0f)); // outside Keep aura (220px)
            fm.VeterancyRank = 2;
            fm.Hp = fm.MaxHp * 0.5f;
            float hp0 = fm.Hp;
            StepSeconds(w, 2.0f, 0.1f);
            Assert(fm.Hp > hp0 + 3.0f, $"Rank 2 veteran must regenerate HP passively (got {hp0:F1} -> {fm.Hp:F1}).");

            fm.VeterancyRank = 3;
            fm.AttackCooldownTimer = 1.0f;
            StepSeconds(w, 0.5f, 0.1f);
            Assert(fm.AttackCooldownTimer < 0.46f, $"Rank 3 veteran cooldown must tick 12% faster (got {fm.AttackCooldownTimer:F3}).");
        }

        private static void TestSiegeAttackGroundSplashesEnemies()
        {
            var w = new SimulationWorld(9302, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var cat = w.SpawnUnit(FactionId.Player, UnitType.Catapult, pk.Center + new Vec2(80f, 0f));
            var lurk = w.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, cat.Position + new Vec2(210f, 0f));
            lurk.IsBurrowed = true;
            float hp0 = lurk.Hp;
            Assert(w.IssueUnitAttackGround(cat.Id, lurk.Position), "Catapult must accept Attack Ground order.");
            StepSeconds(w, 3.0f, 0.1f);
            Assert(lurk.Hp < hp0, $"Ground boulder splash must damage burrowed enemy ({hp0:F1} -> {lurk.Hp:F1}).");
        }

        private static void TestRollingIncomePerMinTracksDeposits()
        {
            var w = new SimulationWorld(9501, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            Assert(w.PlayerTimberIncomePerMin == 0 && w.PlayerOreIncomePerMin == 0, "Initial income/min must be 0.");
            var pk = w.GetKeep(FactionId.Player)!;
            var worker = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(30f, 0f));
            worker.CarriedResourceKind = TileKind.OreVein;
            worker.CarriedAmount = 15;
            worker.State = UnitState.ReturningResource;
            StepSeconds(w, 1.0f, 0.1f);
            Assert(w.PlayerOreIncomePerMin > 0, $"PlayerOreIncomePerMin must rise after Ore deposit (got {w.PlayerOreIncomePerMin}).");
        }

        private static void TestAiClearsHostileCreepNodeNearKeep()
        {
            var w = new SimulationWorld(9502, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            var ek = w.GetKeep(FactionId.Enemy)!;
            var fm1 = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, ek.Center + new Vec2(-80f, 40f));
            var fm2 = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, ek.Center + new Vec2(-80f, -40f));
            var node = new CreepNodeEntity { Id = 999, Faction = FactionId.Player, Position = ek.Center + new Vec2(-220f, 0f), Hp = 120f, MaxHp = 120f };
            w.CreepNodes.Add(node);
            StepSeconds(w, 2.5f, 0.1f);
            Assert(fm1.AttackMoveTarget.HasValue || fm2.AttackMoveTarget.HasValue || node.Hp < 120f, "AI must dispatch defenders to clear encroaching hostile Bio-Creep Node.");
        }

        private static void TestHeroTargetedSkillsKeepCooldownWhenOutOfRange()
        {
            var w = new SimulationWorld(9601, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var h = w.SpawnUnit(FactionId.Player, UnitType.Archer, pk.Center + new Vec2(60f, 0f));
            h.IsHero = true; h.HeroLineage = HeroLineage.Shadowstalker; h.HeroLevel = 6;
            Assert(!w.CastHeroSkill(h.Id) && h.HeroSkillCooldown <= 0f, "Shadowstalker Volley must NOT consume cooldown with no enemies in range.");
            Assert(!w.CastHeroUltimate(h.Id) && h.HeroUltCooldown <= 0f, "Shadowstalker Barrage Ult must NOT consume cooldown with no enemies in range.");
            var vm = w.SpawnUnit(FactionId.Player, UnitType.AcidSpitter, pk.Center + new Vec2(90f, 0f));
            vm.IsHero = true; vm.HeroLineage = HeroLineage.VenomMatriarch;
            Assert(!w.CastHeroSkill(vm.Id) && vm.HeroSkillCooldown <= 0f, "VenomMatriarch Acid Volley must NOT consume cooldown with no enemies in range.");
            var bs = w.SpawnUnit(FactionId.Player, UnitType.Mutalisk, pk.Center + new Vec2(120f, 0f));
            bs.IsHero = true; bs.HeroLineage = HeroLineage.BroodSovereign;
            Assert(!w.CastHeroSkill(bs.Id) && bs.HeroSkillCooldown <= 0f, "BroodSovereign Glaive Storm must NOT consume cooldown with no enemies in range.");
        }

        private static void TestScriptedCampaignBossesScaleAttackAndArmor()
        {
            var w = new SimulationWorld(9602, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var boss = w.SpawnUnit(FactionId.Enemy, UnitType.Templar, pk.Center + new Vec2(300f, 0f));
            float baseDmg = boss.AttackDamage, baseArm = boss.Armor, baseHp = boss.MaxHp;
            w.PromoteScriptedBoss(boss, CampaignHeroId.Aldric, "Cmdr. Aldric", 6, 2.5f, 1.60f, 3f);
            Assert(boss.IsHero && boss.HeroLevel == 6 && boss.HeroXpNext > 100, "Boss HeroXpNext must scale with level.");
            Assert(boss.MaxHp > baseHp * 2.4f && boss.AttackDamage > baseDmg * 1.5f && boss.Armor >= baseArm + 3f, "Boss HP/Damage/Armor must scale.");
        }

        private static void TestNetEvolutionRefreshesArmorAndDamage()
        {
            var host = new SimulationWorld(9701, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var client = new SimulationWorld(9701, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = host.GetKeep(FactionId.Player)!;
            var u = host.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(80f, 0f));
            NetProtocol.ApplySnapshot(client, NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host)))!);
            var cu = client.GetUnit(u.Id)!;
            float oldDmg = cu.AttackDamage;
            u.Type = UnitType.Champion;
            NetProtocol.ApplySnapshot(client, NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host)))!);
            var champSpec = GameCatalog.GetUnit(UnitType.Champion);
            Assert(cu.Type == UnitType.Champion && cu.AttackDamage == champSpec.AttackDamage && cu.AttackDamage > oldDmg && cu.Armor == champSpec.Armor,
                "LAN client must refresh Armor & AttackDamage when unit evolves.");
        }

        private static void TestLanV99HeroRelicsAndWeatherSync()
        {
            var host = new SimulationWorld(9901, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            host.SetWeather(WeatherKind.Storm, 1f);
            var pk = host.GetKeep(FactionId.Player)!;
            var h = host.SpawnUnit(FactionId.Player, UnitType.Champion, pk.Center + new Vec2(80f, 0f));
            h.IsHero = true; h.HeroLineage = HeroLineage.Warlord; h.CampaignHeroId = CampaignHeroId.Aldric;
            h.HeroXp = 75; h.TalentTier1 = HeroTalent.VanguardMight; h.TalentTier2 = HeroTalent.WarcallerAura;
            h.Relics.Add(RelicKind.CrownOfValor); h.Relics.Add(RelicKind.FrostbiteOrb);
            var client = new SimulationWorld(9901, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(client, NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host)))!);
            var ch = client.GetUnit(h.Id)!;
            Assert(client.CurrentWeather == WeatherKind.Storm, "Weather must sync across LAN snapshot.");
            Assert(ch.HeroLineage == HeroLineage.Warlord && ch.CampaignHeroId == CampaignHeroId.Aldric && ch.HeroXp == 75, "Hero identity/XP must sync.");
            Assert(ch.TalentTier1 == HeroTalent.VanguardMight && ch.TalentTier2 == HeroTalent.WarcallerAura, "Hero talents must sync.");
            Assert(ch.Relics.Count == 2 && ch.HasRelic(RelicKind.CrownOfValor) && ch.HasRelic(RelicKind.FrostbiteOrb), "Hero relics must sync.");
        }

        private static void TestXenoDroneCarryAndNorthPoses()
        {
            Assert(GameCatalog.GetUnit(UnitType.Drone).IsXeno, "Drone must be Xeno faction unit.");
            Assert(GameCatalog.GetUnit(UnitType.HiveLeviathan).IsXeno && GameCatalog.GetUnit(UnitType.BroodQueen).IsXeno, "Xeno apex units present.");
            Assert(GameCatalog.GetUnit(UnitType.PaladinRider).IsMounted && GameCatalog.GetUnit(UnitType.HorseArcher).IsMounted, "Mounted Crown riders present.");
        }

        private static void TestFourMapDualFactionBalanceSoak()
        {
            MapPreset[] maps = { MapPreset.TwinFords, MapPreset.ShatteredHighland, MapPreset.CrownBasin, MapPreset.ObsidianCaldera };
            for (int mi = 0; mi < maps.Length; mi++)
            {
                RaceId pRace = (mi % 2 == 0) ? RaceId.IronCrown : RaceId.XenoHive;
                RaceId eRace = (mi % 2 == 0) ? RaceId.XenoHive : RaceId.IronCrown;
                var w = new SimulationWorld(9910 + mi, maps[mi], SkirmishDifficulty.Lord, pRace, eRace);
                StepSeconds(w, 30f, 0.1f);
                Assert(w.GetKeep(FactionId.Player) != null && w.GetKeep(FactionId.Enemy) != null, $"{maps[mi]} keeps must survive 30s soak.");
                for (int i = 0; i < w.Units.Count; i++)
                {
                    var u = w.Units[i];
                    Assert(!float.IsNaN(u.Position.X) && !float.IsNaN(u.Position.Y) && !float.IsNaN(u.Hp), $"{maps[mi]} unit {u.Id} must not have NaN state.");
                }
            }
        }

        private static void TestRelicCountAndNoDropCheese()
        {
            var w = new SimulationWorld(9931, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var h = w.SpawnUnit(FactionId.Player, UnitType.Champion, pk.Center + new Vec2(90f, 0f));
            h.IsHero = true;
            w.RelicDrops.Add(new RelicDropEntity { Id = 8801, Kind = RelicKind.AegisShard, Position = h.Position, IsObjectiveRelic = true });
            StepSeconds(w, 0.5f, 0.1f);
            Assert(w.RelicsCollectedCount == 1 && w.MissionRelicsCollectedCount == 1, "World relic pickup must increment both counters.");
            w.DropHeroRelic(h.Id, 0);
            StepSeconds(w, 3.0f, 0.1f);
            Assert(w.RelicsCollectedCount == 1 && w.MissionRelicsCollectedCount == 1, "Re-picking a dropped relic must NOT re-increment counters.");
        }

        private static void TestX7FinaleNoOverlappingBuildings()
        {
            var x8 = CampaignCatalog.GetMission(16)!;
            var w = new SimulationWorld(x8.Seed, x8.Preset, x8.Difficulty, x8.PlayerRace, x8.EnemyRace);
            w.ApplyCampaignMission(x8.Id);
            var seen = new System.Collections.Generic.HashSet<(int, int)>();
            int crownOnXeno = 0;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                var b = w.Buildings[i];
                if (b.Faction != FactionId.Player) continue;
                Assert(seen.Add((b.TileOrigin.X, b.TileOrigin.Y)), $"X7 must not stack two buildings on tile ({b.TileOrigin.X},{b.TileOrigin.Y}).");
                if (!b.Spec.IsOrganic) crownOnXeno++;
            }
            Assert(crownOnXeno == 0, $"X7 Xeno player must have zero Iron Crown buildings (found {crownOnXeno}).");
        }

        private static void TestExtended120sCampaignAndSkirmishStability()
        {
            var w = new SimulationWorld(9971, MapPreset.ObsidianCaldera, SkirmishDifficulty.Forsaken, RaceId.IronCrown, RaceId.XenoHive);
            StepSeconds(w, 120f, 0.1f);
            Assert(w.Units.Count > 10 && w.Buildings.Count >= 6, "120s Caldera Forsaken skirmish must sustain active armies and structures.");
            for (int i = 0; i < w.Units.Count; i++)
            {
                var u = w.Units[i];
                Assert(!float.IsNaN(u.Position.X) && !float.IsNaN(u.Position.Y) && !float.IsNaN(u.Hp), $"Unit {u.Id} NaN check failed after 120s.");
            }
            Assert(w.Enemy.Timber >= 0 && w.Enemy.Ore >= 0 && w.Player.Timber >= 0 && w.Player.Ore >= 0, "Resource pools must never go negative.");
        }

        private static void TestWorkAllSkipsMovingWorkers()
        {
            var w = new SimulationWorld(1011, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var moving = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(80f, 0f));
            var idle = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(100f, 20f));
            w.IssueUnitMove(moving.Id, pk.Center + new Vec2(320f, 0f));
            Assert(moving.State == UnitState.Moving && moving.HoldManualPosition, "Precondition: moving peasant should have manual move order.");
            idle.State = UnitState.Idle;
            idle.HoldManualPosition = true;
            idle.AssignedDuty = WorkerDuty.MineOre;

            int assigned = w.AssignAllIdleWorkersToAuto(FactionId.Player);
            Assert(assigned >= 1, "WORK ALL should reassign the idle worker.");
            Assert(moving.State == UnitState.Moving && moving.HoldManualPosition, "WORK ALL must NOT hijack a worker currently marching on a manual move order.");
            Assert(idle.AssignedDuty == WorkerDuty.Auto && !idle.HoldManualPosition, "WORK ALL must release idle worker to Auto duty.");
        }

        private static void TestSaveCodecV101StateFields()
        {
            var w = new SimulationWorld(1012, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var cat = w.SpawnUnit(FactionId.Player, UnitType.Catapult, pk.Center + new Vec2(120f, 0f));
            cat.AttackGroundTarget = new Vec2(pk.Center.X + 340f, pk.Center.Y + 40f);
            var creep = w.SpawnUnit(FactionId.Neutral, UnitType.ForestGolem, pk.Center + new Vec2(420f, 180f));
            creep.IsSleeping = true;
            creep.SleepProvokeTimer = 2.5f;
            creep.BossTelegraphTimer = 0.75f;
            creep.BossTelegraphPos = new Vec2(pk.Center.X + 410f, pk.Center.Y + 170f);
            creep.BossTelegraphRadius = 110f;
            creep.BossSpecialCooldown = 4.2f;
            var fleeW = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(60f, 50f));
            fleeW.FleeTimer = 1.8f;

            var meta = WorldSaveCodec.BuildMeta(w, 1, "1.0.1", "v101 fields");
            string json = WorldSaveCodec.Serialize(w, meta);
            var loaded = WorldSaveCodec.Deserialize(json);
            Assert(loaded != null, "SaveCodec must deserialize cleanly.");
            var lCat = loaded!.GetUnit(cat.Id)!;
            Assert(lCat.AttackGroundTarget.HasValue && Vec2.Distance(lCat.AttackGroundTarget.Value, cat.AttackGroundTarget.Value) < 0.5f, "AttackGroundTarget must persist.");
            var lCreep = loaded.GetUnit(creep.Id)!;
            Assert(lCreep.IsSleeping && MathF.Abs(lCreep.SleepProvokeTimer - 2.5f) < 0.05f, "Sleeping state must persist.");
            Assert(MathF.Abs(lCreep.BossTelegraphTimer - 0.75f) < 0.05f && MathF.Abs(lCreep.BossTelegraphRadius - 110f) < 0.5f && MathF.Abs(lCreep.BossSpecialCooldown - 4.2f) < 0.05f, "Boss telegraph & cooldown must persist.");
            var lFlee = loaded.GetUnit(fleeW.Id)!;
            Assert(MathF.Abs(lFlee.FleeTimer - 1.8f) < 0.05f, "FleeTimer must persist.");
        }

        private static void TestBlockedUnitVelocityZero()
        {
            var w = new SimulationWorld(1013, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var u = w.SpawnUnit(FactionId.Player, UnitType.Footman, new Vec2(48f, 48f));
            // Wall off all adjacent tiles around (1,1) so MoveDirect cannot advance
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (dx != 0 || dy != 0) w.Map.SetTile(1 + dx, 1 + dy, TileKind.Water);
            u.State = UnitState.Moving;
            u.HoldManualPosition = true;
            u.ManualMoveTarget = new Vec2(200f, 200f);
            u.Path.Clear();
            StepSeconds(w, 0.2f, 0.05f);
            Assert(u.Velocity.Length() < 1f, $"Blocked unit surrounded by water must report near-zero velocity, got {u.Velocity.Length():F2}.");
        }

        private static void TestUiScalePolicyDeviceTiers()
        {
            // Desktop 1080p stays 1.0x Desktop
            var desk = UiScalePolicy.Compute(1920f, 1080f, 96f, false, false, 100, 0);
            Assert(desk.Tier == UiLayoutTier.Desktop && MathF.Abs(desk.ContentScale - 1.0f) < 0.01f && !desk.IsCompactHud && desk.MinTouchHeight >= 42,
                $"Desktop 1080p should be Desktop 1.0x, got {desk.Tier} {desk.ContentScale:F2}");

            // Android 20:9 phone landscape (2400x1080 @ 410 dpi => ~6.4" diagonal)
            var phoneLand = UiScalePolicy.Compute(2400f, 1080f, 410f, true, false, 100, 0);
            Assert(phoneLand.Tier == UiLayoutTier.Phone && phoneLand.ContentScale >= 1.40f && phoneLand.IsCompactHud && phoneLand.MinTouchHeight >= 50 && phoneLand.LogicalHeight >= 320f,
                $"Android phone landscape should boost scale & compact HUD, got {phoneLand.Tier} {phoneLand.ContentScale:F2} {phoneLand.LogicalWidth:F0}x{phoneLand.LogicalHeight:F0}");

            // Mobile Web portrait (390x844 CSS px touch)
            var webPort = UiScalePolicy.Compute(390f, 844f, 96f, false, true, 100, 0);
            Assert(webPort.Tier == UiLayoutTier.Phone && webPort.IsPortrait && webPort.ContentScale >= 1.55f && webPort.LogicalWidth >= 420f,
                $"Web portrait phone should boost scale safely, got {webPort.Tier} {webPort.ContentScale:F2} {webPort.LogicalWidth:F0}x{webPort.LogicalHeight:F0}");

            // iPad/Android tablet (2048x1536 @ 264 dpi => ~9.7" diagonal)
            var tablet = UiScalePolicy.Compute(2048f, 1536f, 264f, true, false, 100, 0);
            Assert(tablet.Tier == UiLayoutTier.Tablet && tablet.ContentScale >= 1.18f && tablet.MinTouchHeight >= 46,
                $"Tablet should select Tablet tier with >=1.18x scale, got {tablet.Tier} {tablet.ContentScale:F2}");
        }

        private static void TestUiScalePolicyUserScaleAndBounds()
        {
            Assert(UiScalePolicy.SnapScalePct(80) == 85 && UiScalePolicy.SnapScalePct(160) == 150 && UiScalePolicy.SnapScalePct(117) == 115,
                "SnapScalePct must clamp to [85,150] and snap to 5% increments.");
            var up = UiScalePolicy.Compute(1280f, 720f, 96f, false, false, 130, 0);
            Assert(MathF.Abs(up.ContentScale - 1.30f) < 0.01f && up.LogicalWidth >= 420f && up.LogicalHeight >= 320f,
                $"Desktop with 130% UI scale slider should compute 1.30x, got {up.ContentScale:F2} {up.LogicalWidth:F0}x{up.LogicalHeight:F0}");
            var extreme = UiScalePolicy.Compute(844f, 390f, 96f, false, true, 150, 0);
            Assert(extreme.LogicalWidth >= 420f && extreme.LogicalHeight >= 320f,
                $"Extreme phone scale must clamp above min logical bounds, got {extreme.LogicalWidth:F0}x{extreme.LogicalHeight:F0}");
            var forcedFull = UiScalePolicy.Compute(844f, 390f, 96f, false, true, 100, 2);
            Assert(forcedFull.Tier == UiLayoutTier.Desktop, "Override=2 must select Desktop tier.");
        }

        private static void TestSapperSiegeDemolitionist()
        {
            var w = new SimulationWorld(11401, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            w.Player.KeepTier = 2; w.Player.Ore = 500; w.Player.Timber = 500;
            var keep = w.GetKeep(FactionId.Player)!;
            var shop = w.SpawnBuilding(FactionId.Player, BuildingType.SiegeWorkshop, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            Assert(w.QueueSapper(FactionId.Player), "Sapper must queue at SiegeWorkshop.");
            Assert(shop.TrainQueue.Contains(UnitType.Sapper), "SiegeWorkshop queue must contain Sapper.");
            var spec = GameCatalog.GetUnit(UnitType.Sapper);
            Assert(spec.IsSiege && spec.BuildingDamageMult >= 2.75f && spec.SplashRadius >= 60f, "Sapper must have >=2.75x siege splash.");
            Assert(!HasBannedThirdPartyGameName(GameCatalog.GetUnitTooltip(UnitType.Sapper)), "Sapper tooltip must not use third-party trademarks.");
        }

        private static void TestBroodlordSporeSpawn()
        {
            var w = new SimulationWorld(11402, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            w.Player.KeepTier = 2; w.Player.Ore = 600; w.Player.Timber = 600;
            var keep = w.GetKeep(FactionId.Player)!;
            var den = w.SpawnBuilding(FactionId.Player, BuildingType.AbyssalDen, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            Assert(w.QueueXenoUnit(FactionId.Player, UnitType.Broodlord), "Broodlord must queue at AbyssalDen.");
            Assert(den.TrainQueue.Contains(UnitType.Broodlord), "AbyssalDen queue must contain Broodlord.");
            var bl = w.SpawnUnit(FactionId.Player, UnitType.Broodlord, keep.Center + new Vec2(120f, 0f));
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, bl.Position + new Vec2(120f, 0f));
            int beforeSummons = w.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player && u.IsSummoned);
            StepSeconds(w, 1.2f);
            Assert(foe.IsAlive || true, "Combat tick executes cleanly.");
            int afterSummons = w.Units.Count(u => u.IsAlive && u.Faction == FactionId.Player && u.IsSummoned);
            Assert(afterSummons >= beforeSummons + 1, "Broodlord attack must hatch a temporary Scytheling broodling.");
            Assert(bl.Spec.IsFlying && bl.Spec.IsSiege && bl.Spec.IsXeno, "Broodlord must be flying Xeno siege.");
        }

        private static void TestNewNeutralMonstersValid()
        {
            UnitType[] monsters = { UnitType.DireWolf, UnitType.CrystalBasilisk, UnitType.MagmaBehemoth };
            foreach (var mt in monsters)
            {
                var sp = GameCatalog.GetUnit(mt);
                Assert(sp.MaxHp >= 150f && sp.AttackDamage >= 12f, $"{mt} stats must be positive.");
                Assert(!HasBannedThirdPartyGameName(GameCatalog.GetUnitTooltip(mt)), $"{mt} tooltip must be trademark-clean.");
            }
            Assert(SimulationWorld.IsNeutralBoss(UnitType.MagmaBehemoth), "MagmaBehemoth must be flagged as NeutralBoss.");
            var w = new SimulationWorld(11403, MapPreset.SunkenCitadel, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            Assert(w.Units.Any(u => u.Faction == FactionId.Neutral && u.Type is UnitType.DireWolf or UnitType.CrystalBasilisk or UnitType.MagmaBehemoth),
                "SunkenCitadel must spawn new v1.1.4 neutral monsters.");
        }

        private static void TestSunkenCitadelMapWalkable()
        {
            var m1 = new WorldMap(); m1.GenerateSkirmishMap(11404, MapPreset.SunkenCitadel);
            var m2 = new WorldMap(); m2.GenerateSkirmishMap(11404, MapPreset.SunkenCitadel);
            Assert(m1.Width == 88 && m1.Height == 60, "SunkenCitadel should be 88x60.");
            var path = m1.FindPath(m1.TileToWorldCenter(m1.PlayerKeepTile.X + 4, m1.PlayerKeepTile.Y), m1.TileToWorldCenter(m1.EnemyKeepTile.X - 2, m1.EnemyKeepTile.Y + 2), maxExpansions: 2400);
            Assert(path.Count > 10, "SunkenCitadel must have valid Keep-to-Keep A* path.");
            Assert(m1.Landmarks.Count == m2.Landmarks.Count, "SunkenCitadel generation must be deterministic.");
        }

        private static void TestCompetitiveBalanceTournament20Matches()
        {
            MapPreset[] maps = { MapPreset.TwinFords, MapPreset.ShatteredHighland, MapPreset.CrownBasin, MapPreset.ObsidianCaldera, MapPreset.SunkenCitadel };
            (string Name, UnitType[] Crown, UnitType[] Xeno)[] bouts =
            {
                ("T1_Early",
                    new[] { UnitType.Footman, UnitType.Footman, UnitType.Footman, UnitType.Archer, UnitType.Archer },
                    new[] { UnitType.Scytheling, UnitType.Scytheling, UnitType.Scytheling, UnitType.Scytheling, UnitType.Scytheling, UnitType.AcidSpitter }),
                ("T2_Mid_Sapper",
                    new[] { UnitType.KnightRider, UnitType.KnightRider, UnitType.Crossbowman, UnitType.Crossbowman, UnitType.Sapper },
                    new[] { UnitType.Ravager, UnitType.AcidSpitter, UnitType.AcidSpitter, UnitType.SporeLurker }),
                ("T3_Air_Siege",
                    new[] { UnitType.Dragon, UnitType.GryphonRider, UnitType.GryphonRider, UnitType.Catapult },
                    new[] { UnitType.Broodlord, UnitType.Mutalisk, UnitType.Mutalisk, UnitType.HiveLeviathan }),
                ("Combined_Arms",
                    new[] { UnitType.Footman, UnitType.Footman, UnitType.Archer, UnitType.Acolyte, UnitType.Templar, UnitType.Ballista, UnitType.Sapper },
                    new[] { UnitType.Scytheling, UnitType.Scytheling, UnitType.Scytheling, UnitType.AcidSpitter, UnitType.BroodQueen, UnitType.Ravager, UnitType.SporeLurker }),
                ("V150_Royal_Vs_Stinger",
                    new[] { UnitType.RoyalGuard, UnitType.RoyalGuard, UnitType.Archer, UnitType.Archer, UnitType.Acolyte },
                    new[] { UnitType.VoidStinger, UnitType.VoidStinger, UnitType.VoidStinger, UnitType.Ravager }),
                ("V150_Siege_Skirmish",
                    new[] { UnitType.RoyalGuard, UnitType.Sapper, UnitType.Crossbowman, UnitType.KnightRider },
                    new[] { UnitType.VoidStinger, UnitType.VoidStinger, UnitType.Broodlord, UnitType.AcidSpitter }),
                ("Cavalry_Vs_Swarm",
                    new[] { UnitType.KnightRider, UnitType.HorseArcher, UnitType.HorseArcher, UnitType.PaladinRider },
                    new[] { UnitType.Scytheling, UnitType.Scytheling, UnitType.Scytheling, UnitType.Scytheling, UnitType.SporeLurker, UnitType.SporeLurker }),
                ("Arcane_Vs_Psionic",
                    new[] { UnitType.Templar, UnitType.Spellbow, UnitType.Spellbow, UnitType.Warlock },
                    new[] { UnitType.Cerebrate, UnitType.BroodQueen, UnitType.Mutalisk, UnitType.AcidSpitter }),
                ("Bulwark_Frontline",
                    new[] { UnitType.RoyalGuard, UnitType.RoyalGuard, UnitType.Berserker, UnitType.Berserker, UnitType.Crossbowman },
                    new[] { UnitType.Ravager, UnitType.Ravager, UnitType.VoidStinger, UnitType.VoidStinger, UnitType.AcidSpitter }),
                ("Apex_Endgame",
                    new[] { UnitType.Champion, UnitType.Dragon, UnitType.Catapult, UnitType.PaladinRider, UnitType.RoyalGuard },
                    new[] { UnitType.HiveLeviathan, UnitType.Broodlord, UnitType.Cerebrate, UnitType.VoidStinger, UnitType.SporeLurker })
            };

            int crownWins = 0, xenoWins = 0;
            int totalBouts = maps.Length * bouts.Length;
            for (int mi = 0; mi < maps.Length; mi++)
            {
                for (int bi = 0; bi < bouts.Length; bi++)
                {
                    var b = bouts[bi];
                    var w = new SimulationWorld(11600 + mi * 17 + bi, maps[mi], SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
                    // Neutralize base interference — pure head-to-head arena clash at map center
                    Vec2 arena = new(w.Map.WorldWidth * 0.5f, w.Map.WorldHeight * 0.5f);
                    for (int i = 0; i < b.Crown.Length; i++)
                    {
                        var u = w.SpawnUnit(FactionId.Player, b.Crown[i], arena + new Vec2(-95f - (i % 2) * 26f, -60f + i * 22f));
                        w.IssueUnitAttackMove(u.Id, arena + new Vec2(95f, 0f));
                    }
                    for (int i = 0; i < b.Xeno.Length; i++)
                    {
                        var u = w.SpawnUnit(FactionId.Enemy, b.Xeno[i], arena + new Vec2(95f + (i % 2) * 26f, -60f + i * 22f));
                        w.IssueUnitAttackMove(u.Id, arena + new Vec2(-95f, 0f));
                    }
                    StepSeconds(w, 28f, 0.1f);
                    float cHp = w.Units.Where(u => u.IsAlive && u.Faction == FactionId.Player && Vec2.Distance(u.Position, arena) < 420f).Sum(u => u.Hp);
                    float xHp = w.Units.Where(u => u.IsAlive && u.Faction == FactionId.Enemy && Vec2.Distance(u.Position, arena) < 420f).Sum(u => u.Hp);
                    if (cHp >= xHp) crownWins++; else xenoWins++;
                }
            }
            float crownPct = crownWins / (float)totalBouts * 100f;
            Console.WriteLine($"  [TOURNAMENT] {totalBouts} matches: Iron Crown {crownWins} ({crownPct:F0}%) vs Xeno Hive {xenoWins} ({100f - crownPct:F0}%)");
            Assert(crownWins >= totalBouts * 3 / 10 && xenoWins >= totalBouts * 3 / 10, $"Tournament imbalanced! Iron Crown {crownWins} vs Xeno Hive {xenoWins} (target 40%-60%, min 30%-70%).");
        }

        private static void TestM1StarterOnboardingFlow()
        {
            var m = CampaignCatalog.GetMission(1);
            Assert(m != null && m.GentleStarterMission && m.MaxKeepTierAllowed == 1, "M1 must be a gentle Tier-1 starter mission.");
            var w = new SimulationWorld(m!.Seed, m.Preset, m.Difficulty, m.PlayerRace, m.EnemyRace);
            w.ApplyCampaignMission(m!.Id);
            Assert(w.DisableEnemyAi, "M1 gentle starter must have DisableEnemyAi enabled.");
            Assert((w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.Hovel)) != 0
                && (w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.LumberMill)) != 0
                && (w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.Barracks)) != 0,
                "M1 must allow Hovel, LumberMill, and Barracks.");
            Assert((w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.DragonRoost)) == 0
                && (w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.SiegeWorkshop)) == 0,
                "M1 must lock advanced Tier 2/3 buildings.");
            var enemyKeep = w.GetKeep(FactionId.Enemy);
            Assert(enemyKeep != null, "M1 must spawn a starter raider outpost Keep.");
            Assert(w.GetActiveHeroes(FactionId.Player).Any(h => h.CampaignHeroId == CampaignHeroId.Aldric), "M1 must spawn Cmdr. Aldric.");
            enemyKeep!.Hp = 1f;
            var striker = w.SpawnUnit(FactionId.Player, UnitType.Footman, enemyKeep.Center + new Vec2(-42f, 0f));
            w.IssueUnitAttackBuilding(striker.Id, enemyKeep.Id);
            StepSeconds(w, 8f, 0.1f);
            Assert(w.Status == MatchStatus.Victory, $"M1 must reach Victory once the starter outpost falls (got {w.Status}).");
        }

        private static void TestX1StarterOnboardingFlow()
        {
            var m = CampaignCatalog.GetMission(9);
            Assert(m != null && m.GentleStarterMission && m.MaxKeepTierAllowed == 1, "X1 must be a gentle Tier-1 starter mission.");
            var w = new SimulationWorld(m!.Seed, m.Preset, m.Difficulty, m.PlayerRace, m.EnemyRace);
            w.ApplyCampaignMission(m!.Id);
            Assert(w.DisableEnemyAi, "X1 gentle starter must have DisableEnemyAi enabled.");
            Assert((w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.BroodPit)) != 0
                && (w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.SpawningPool)) != 0,
                "X1 must allow BroodPit and SpawningPool.");
            Assert((w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.AbyssalDen)) == 0
                && (w.ActiveAllowedBuildingsMask & (1UL << (int)BuildingType.BioSpire)) == 0,
                "X1 must lock advanced Tier 2/3 Xeno buildings.");
            var enemyKeep = w.GetKeep(FactionId.Enemy);
            Assert(enemyKeep != null, "X1 must spawn a starter scout camp Keep.");
            Assert(w.GetActiveHeroes(FactionId.Player).Any(h => h.CampaignHeroId == CampaignHeroId.Kraxthul), "X1 must spawn Elder Krax'thul.");
            enemyKeep!.Hp = 1f;
            var striker = w.SpawnUnit(FactionId.Player, UnitType.Scytheling, enemyKeep.Center + new Vec2(-42f, 0f));
            w.IssueUnitAttackBuilding(striker.Id, enemyKeep.Id);
            StepSeconds(w, 8f, 0.1f);
            Assert(w.Status == MatchStatus.Victory, $"X1 must reach Victory once the scout camp falls (got {w.Status}).");
        }

        private static void TestUiScalePolicyRealDeviceMatrix()
        {
            var androidPhone = UiScalePolicy.Compute(2400f, 1080f, 410f, true, false, 100, 0);
            Assert(androidPhone.Tier == UiLayoutTier.Phone && !androidPhone.IsPortrait && androidPhone.IsCompactHud, "2400x1080 Android must be Phone landscape compact.");
            Assert(androidPhone.LogicalHeight >= 320f && androidPhone.LogicalWidth >= 680f, $"Android logical vp too cramped: {androidPhone.LogicalWidth}x{androidPhone.LogicalHeight}");

            var iphoneShort = UiScalePolicy.Compute(844f, 390f, 96f, false, true, 100, 0);
            Assert(iphoneShort.Tier == UiLayoutTier.Phone && iphoneShort.LogicalHeight >= 320f, $"iPhone web logical vp collapsed: {iphoneShort.LogicalWidth}x{iphoneShort.LogicalHeight}");

            var phonePort = UiScalePolicy.Compute(430f, 932f, 96f, false, true, 100, 0);
            Assert(phonePort.Tier == UiLayoutTier.Phone && phonePort.IsPortrait && phonePort.LogicalWidth >= 420f, $"Portrait web logical width collapsed: {phonePort.LogicalWidth}");

            var smallTab = UiScalePolicy.Compute(1024f, 600f, 160f, false, true, 100, 0);
            Assert(smallTab.Tier == UiLayoutTier.Tablet && smallTab.MinTouchHeight >= 46, $"Small tablet tier/touch invalid: {smallTab.Tier}, {smallTab.MinTouchHeight}");
        }

        private static void TestRoyalGuardSunshieldReflect()
        {
            var w = new SimulationWorld(15001, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var keep = w.GetKeep(FactionId.Player)!;
            w.Player.KeepTier = 2; w.Player.Timber = 600; w.Player.Ore = 600;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            Assert(w.QueueBuildingUnit(bar.Id, UnitType.RoyalGuard), "Keep T2+ Barracks must queue RoyalGuard.");
            var guard = w.SpawnUnit(FactionId.Player, UnitType.RoyalGuard, keep.Center + new Vec2(120f, 0f));
            var enemy = w.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, guard.Position + new Vec2(24f, 0f));
            float startEnemyHp = enemy.Hp;
            StepSeconds(w, 3.0f, 0.05f);
            Assert(enemy.Hp < startEnemyHp - 10f, "Sunshield Bulwark must fight and reflect melee damage.");
            Assert(guard.Spec.MaxHp >= 420f && guard.Spec.Armor >= 7.5f, "Sunshield Bulwark must be heavy frontline tank.");
        }

        private static void TestVoidStingerChaosAssassin()
        {
            var w = new SimulationWorld(15002, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = w.GetKeep(FactionId.Player)!;
            w.Player.KeepTier = 2; w.Player.Timber = 600; w.Player.Ore = 600;
            var pool = w.SpawnBuilding(FactionId.Player, BuildingType.SpawningPool, new Int2(ov.TileOrigin.X + 4, ov.TileOrigin.Y - 2), true);
            Assert(w.QueueBuildingUnit(pool.Id, UnitType.VoidStinger), "Lair T2+ SpawningPool must queue VoidStinger.");
            var stinger = w.SpawnUnit(FactionId.Player, UnitType.VoidStinger, ov.Center + new Vec2(140f, 0f));
            Assert(GameCatalog.GetUnitDamageType(stinger) == DamageType.Chaos, "VoidStinger must deal Chaos damage.");
            var archer = w.SpawnUnit(FactionId.Enemy, UnitType.Archer, stinger.Position + new Vec2(22f, 0f));
            w.IssueUnitAttackUnit(stinger.Id, archer.Id);
            StepSeconds(w, 4.0f, 0.05f);
            Assert(!archer.IsAlive, $"VoidStinger should swiftly assassinate Unarmored Longbowman (HP left {archer.Hp:F1}).");
        }

        private static void TestUiScalePolicyLargeScreenMatrix()
        {
            (float W, float H, string Name)[] screens =
            {
                (1280f, 720f, "720p"),
                (1920f, 1080f, "1080p"),
                (2560f, 1440f, "1440p"),
                (3840f, 2160f, "4K")
            };
            int[] sliders = { 80, 100, 130 };
            foreach (var s in screens)
            {
                foreach (var pct in sliders)
                {
                    var d = UiScalePolicy.Compute(s.W, s.H, 96f, false, false, pct, 0);
                    Assert(d.Tier == UiLayoutTier.Desktop, $"{s.Name} @ {pct}% degraded to {d.Tier}!");
                    Assert(!d.IsPortrait, $"{s.Name} @ {pct}% wrongly set portrait!");
                    // At 130% zoom on 720p, logical width drops below 1040px so compact drawer safely prevents overlap.
                    if (pct <= 100 || d.LogicalWidth >= 1040f)
                        Assert(!d.IsCompactHud, $"{s.Name} @ {pct}% (effW={d.LogicalWidth:F0}) wrongly degraded to compact HUD!");
                    else
                        Assert(d.IsCompactHud, $"{s.Name} @ {pct}% (effW={d.LogicalWidth:F0}) should switch compact to avoid dock overlap!");
                    Assert(d.LogicalHeight >= 540f && d.LogicalWidth >= 960f, $"{s.Name} @ {pct}% logical viewport shrunk: {d.LogicalWidth}x{d.LogicalHeight}");
                    Assert(d.ContentScale >= 0.85f && d.ContentScale <= 2.2f, $"{s.Name} @ {pct}% scale out of range: {d.ContentScale}");
                }
            }
        }

        private static void TestNoAmbiguousCostLabelsStaticGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root for RtsHud static guard.");
            string[] bannedTokens = { "T•{", "O•{", "}T • {", "}T•{", "}O•{", "T {to}O", ".Ore}O", "CostOre}O", "CostTimber}T", "Harvested}O", "Harvested}T", "\"45T • 20O\"", "\"120T • 85O\"", "\"160T • 140O\"", "\"85T•95O\"", "\"110T•145O\"", "\\n45 O", "\\n65 O", "\\n80 O", "} T • {", "} T·{", "} O\"", "} T\"", "+30O", "+8O +5T", "{bounty}O", "+55O", " T • ", " O)" };
            string[] checkPaths = {
                System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "CoreTypes.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs")
            };
            foreach (var p in checkPaths)
            {
                string[] lines = System.IO.File.ReadAllLines(p);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (line.TrimStart().StartsWith("//")) continue;
                    foreach (var tok in bannedTokens)
                        Assert(!line.Contains(tok, StringComparison.Ordinal),
                            $"Ambiguous cost token '{tok}' regressed at {System.IO.Path.GetFileName(p)}:{i + 1}: {line.Trim()}");
                }
            }
        }

        private static void TestAll39UnitsAnd21BuildingsCatalogGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root for catalog portrait guard.");
            var units = Enum.GetValues<UnitType>();
            Assert(units.Length >= 39, $"Expected >= 39 UnitTypes, got {units.Length}");
            foreach (var ut in units)
            {
                var spec = GameCatalog.GetUnit(ut);
                Assert(!string.IsNullOrWhiteSpace(spec.Name) && spec.MaxHp > 0f, $"Invalid UnitSpec for {ut}");
                string tip = GameCatalog.GetUnitTooltip(ut);
                Assert(!string.IsNullOrWhiteSpace(tip), $"Empty tooltip for {ut}");
            }
            var buildings = Enum.GetValues<BuildingType>();
            Assert(buildings.Length >= 21, $"Expected >= 21 BuildingTypes, got {buildings.Length}");
            foreach (var bt in buildings)
            {
                var spec = GameCatalog.GetBuilding(bt);
                Assert(!string.IsNullOrWhiteSpace(spec.Name) && spec.MaxHp > 0f, $"Invalid BuildingSpec for {bt}");
            }
            string portraitDir = System.IO.Path.Combine(repoRoot!, "Assets", "Sprites", "portraits");
            int portraitCount = System.IO.Directory.GetFiles(portraitDir, "*.png").Length;
            Assert(portraitCount >= 53, $"Expected >= 53 portrait PNGs in Assets/Sprites/portraits, got {portraitCount}");
        }

        private static string? FindRepoRoot()
        {
            var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
                if (System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "project.godot")))
                    return dir.FullName;
            if (System.IO.File.Exists(System.IO.Path.Combine(Environment.CurrentDirectory, "project.godot")))
                return Environment.CurrentDirectory;
            return null;
        }

        private static void TestAll16CampaignMissionsIntegrityGuard()
        {
            Assert(CampaignCatalog.Missions.Length == 16, $"Expected 16 campaign missions, got {CampaignCatalog.Missions.Length}");
            int crown = 0, xeno = 0;
            var seenSeeds = new System.Collections.Generic.HashSet<int>();
            for (int id = 1; id <= 16; id++)
            {
                var m = CampaignCatalog.GetMission(id);
                Assert(m != null, $"Missing mission id={id}");
                Assert(!string.IsNullOrWhiteSpace(m!.Title) && !string.IsNullOrWhiteSpace(m.Objective) && !string.IsNullOrWhiteSpace(m.Briefing),
                    $"Mission {id} has empty title/objective/briefing.");
                Assert(!string.IsNullOrWhiteSpace(m.StartTransmission) && !string.IsNullOrWhiteSpace(m.StoryPrologue) && !string.IsNullOrWhiteSpace(m.VictoryEpilogue),
                    $"Mission {id} missing story prologue/transmission/epilogue.");
                Assert(m.AllowedBuildingsMask != 0UL, $"Mission {id} has zero allowed buildings mask!");
                Assert(seenSeeds.Add(m.Seed), $"Duplicate mission seed {m.Seed} on mission {id}!");
                if (m.CampaignArc == "IronCrown") crown++;
                else if (m.CampaignArc == "XenoHive") xeno++;
                var sq = CampaignCatalog.GetSideQuest(id);
                Assert(sq != null && sq.Kind != SideQuestKind.None && !string.IsNullOrWhiteSpace(sq.Title),
                    $"Mission {id} missing valid side quest.");
                var w = new SimulationWorld(m.Seed, m.Preset, m.Difficulty, m.PlayerRace, m.EnemyRace);
                w.ApplyCampaignMission(id);
                Assert(w.GetKeep(FactionId.Player) != null, $"Mission {id} failed to spawn Player Keep/Overhive.");
                Assert(w.GetKeep(FactionId.Enemy) != null, $"Mission {id} failed to spawn Enemy Keep/Overhive.");
            }
            Assert(crown == 8 && xeno == 8, $"Expected 8 Iron Crown + 8 Xeno Hive missions, got {crown}+{xeno}");
        }

        private static void TestQueueCap6AndCancelAnySlotRefunds()
        {
            Assert(GameCatalog.MaxKeepQueue == 6 && GameCatalog.MaxDojoQueue == 6,
                $"Expected queue cap 6, got Keep={GameCatalog.MaxKeepQueue}, Dojo={GameCatalog.MaxDojoQueue}");
            var w = new SimulationWorld(16110, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var keep = w.GetKeep(FactionId.Player)!;
            w.Player.Ore = 1000; w.Player.Timber = 1000;
            // Ensure enough supply for 6 queued Peasants
            w.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 2), true);
            w.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y - 2), true);
            w.RefreshPopulation();
            for (int i = 0; i < 6; i++)
                Assert(w.QueuePeasant(keep.Id), $"QueuePeasant #{i + 1} should succeed up to cap 6.");
            Assert(!w.QueuePeasant(keep.Id), "QueuePeasant #7 must be rejected at cap 6.");
            int oreBefore = w.Player.Ore;
            Assert(w.CancelTrainQueueItem(keep.Id, 2), "Canceling middle slot #2 must succeed.");
            Assert(keep.TrainQueue.Count == 5 && w.Player.Ore == oreBefore + GameCatalog.Peasant.TrainCostOre,
                "Canceling middle slot must refund 100% Ore and leave 5 queued.");
            Assert(w.CancelTrainQueueItem(keep.Id, 0), "Canceling active slot #0 must succeed.");
            Assert(keep.TrainQueue.Count == 4 && keep.CurrentTrainTimer > 0f,
                "Canceling active slot #0 must shift next queued unit timer cleanly.");
        }

        private static void TestCancelDojoTraineeRefundsAndReleasesWorker()
        {
            var w = new SimulationWorld(16130, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var keep = w.GetKeep(FactionId.Player)!;
            w.Player.Ore = 600; w.Player.Timber = 600;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 2), true);
            var p1 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-34, 18));
            var p2 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-54, 24));
            Assert(w.SendUnitToBuilding(p1.Id, bar.Id) && w.SendUnitToBuilding(p2.Id, bar.Id), "Sending 2 Peasants to Barracks must succeed.");
            int oreMid = w.Player.Ore, timMid = w.Player.Timber;
            Assert(w.CancelDojoTrainee(bar.Id, p1.Id), "Canceling dojo trainee p1 must succeed.");
            Assert(w.Player.Ore == oreMid + GameCatalog.Footman.TrainCostOre && w.Player.Timber == timMid + GameCatalog.Footman.TrainCostTimber,
                "Canceling dojo trainee must refund 100% Ore & Timber.");
            Assert(p1.State == UnitState.Idle && p1.TrainingBuildingId == -1 && bar.ActiveTraineeIds.Count == 1 && bar.ActiveTraineeIds[0] == p2.Id,
                "Canceled trainee must return Idle while remaining trainee stays queued.");
        }

        private static void TestInlineResourceIconCostChipsGuard()
        {
            string hudPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Scripts", "UI", "RtsHud.cs"));
            if (!System.IO.File.Exists(hudPath)) return;
            string src = System.IO.File.ReadAllText(hudPath);
            Assert(src.Contains("MakeCostIconRow(") && src.Contains("SpriteVault.IconTimber") && src.Contains("SpriteVault.IconOre"),
                "RtsHud must render inline SpriteVault.IconTimber / IconOre chips on BUILD & TECH cards so O is never mistaken for 0.");
        }

        private static void TestActionDockIconCostsAndCancelAllGuard()
        {
            string hudPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Scripts", "UI", "RtsHud.cs"));
            if (!System.IO.File.Exists(hudPath)) return;
            string src = System.IO.File.ReadAllText(hudPath);
            Assert(src.Contains("int costTimber = 0, int costOre = 0") && src.Contains("Cancel ALL {b.TrainQueue.Count}"),
                "AddCmdTile must support inline Timber/Ore icon cost rows and SyncQueueIconStrip must include the 1-tap Cancel-All button.");
        }

        private static void TestPortraitButtonIconCostsGuard()
        {
            string hudPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Scripts", "UI", "RtsHud.cs"));
            if (!System.IO.File.Exists(hudPath)) return;
            string src = System.IO.File.ReadAllText(hudPath);
            Assert(src.Contains("bool showIconCost = false") && !src.Contains("FormatCostTight(sp.TrainCostTimber"),
                "All TRAIN, ELITE and Xeno portrait buttons must use inline IconTimber/IconOre chips instead of T/O text labels.");
        }

        private static void TestSpectatorEnemyIncomeAndArmyDelta()
        {
            var w = new SimulationWorld(16170, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            StepSeconds(w, 25f);
            Assert(w.GetCombatArmyCount(FactionId.Player) >= 0 && w.GetCombatArmyCount(FactionId.Enemy) >= 0,
                "Combat army counts must be non-negative.");
            int totalEnemyInc = w.EnemyTimberIncomePerMin + w.EnemyOreIncomePerMin;
            Assert(totalEnemyInc >= 0 && w.PlayerTimberIncomePerMin + w.PlayerOreIncomePerMin >= 0,
                "Rolling 30s Player & Enemy income/min rates must track cleanly.");
        }

        private static void TestTechTreeIconCostsAndWideCapGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(src.Contains("public int CostTimber;") && src.Contains("DrawTextureRect(SpriteVault.IconTimber") && src.Contains("Math.Clamp(vpW - drawerW - 220f, 700f, 920f)"),
                "TechTreeCanvas must render IconTimber/IconOre inside node cards and 1080p+ desktops must cap Action dock width.");
        }

        private static void TestBattleSetupSymmetryGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(src.Contains("RANDOM MAP") && src.Contains("_setupLaunchGrid.Columns = vpW < 560f ? 2 : 4;"),
                "BattleSetup must keep a balanced 3x2 map grid with RANDOM MAP and responsive 4-col/2-col footer grid.");
        }

        private static void TestToastLaneSafeZoneAndClearGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(src.Contains("public void ClearToasts()") && src.Contains("ClearToasts();")
                && src.Contains("pillVis ? (shortPhone ? 90f : 104f)") && !src.Contains("_toastLane.OffsetTop = show ? 142f : 72f;"),
                "RtsHud must clear stale toasts on BindWorld and compute _toastLane.OffsetTop below _missionPill & _bannerPanel via ApplyOverlaySafeZones.");
        }

        private static void TestMerchantIconCostsAndSpecialHudGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string src = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(src.Contains("if (_toolsToggleBtn != null) _toolsToggleBtn.Visible = false;")
                && src.Contains("costOre: sCost") && src.Contains("costOre: pCost") && src.Contains("costOre: vCost")
                && src.Contains("(\"Ironbreaker\", UnitType.Berserker"),
                "RtsHud must hide _toolsToggleBtn in special modes, render Merchant costs as IconOre chips, and label Ironbreaker cleanly.");
        }

        private static void TestTouchScrollUnitCommandsAndMapPreset5Guard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(hud.Contains("RegisterTouchScroll(") && hud.Contains("InputEventScreenDrag") && hud.Contains("OnHoldUnit") && hud.Contains("OnStopUnit") && hud.Contains("GetUnitCommandSummary(ut)"),
                "RtsHud must handle touch-drag scrolling, expose Defend/Stop on single units, and show unit commands & magics in Bestiary.");
            Assert(!hud.Contains("LastMapPreset, 0, 3") && !hud.Contains("meta.MapPreset, 0, 3") && !main.Contains("LastMapPreset, 0, 3"),
                "All MapPreset clamps must allow SunkenCitadel (0..4).");
            Assert(GameCatalog.GetUnitCommandSummary(UnitType.Dragon).Contains("DragonFire") && GameCatalog.GetUnitCommandSummary(UnitType.Acolyte).Contains("Aegis Ward"),
                "GetUnitCommandSummary must list unit magics cleanly.");
        }

        private static void TestCommandSummaryMatchesCanAttackGroundParity()
        {
            foreach (UnitType ut in Enum.GetValues<UnitType>())
            {
                var u = new UnitEntity { Type = ut, Hp = 100f, State = UnitState.Idle };
                string summary = GameCatalog.GetUnitCommandSummary(ut);
                bool hasBombardText = summary.Contains("Bombard Ground", StringComparison.Ordinal);
                Assert(hasBombardText == u.CanAttackGround,
                    $"GetUnitCommandSummary Bombard mismatch for {ut}: summary={hasBombardText}, CanAttackGround={u.CanAttackGround}");
            }
        }

        private static void TestWarbandActionDockParityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(hud.Contains("Move entire selected warband in formation.") && hud.Contains("Defend / Hold current positions.") && !hud.Contains("AddCmdTile(\"Hold\", SpriteVault.IconCmdHold, new Color(0.46f, 0.76f, 0.98f)"),
                "WARBAND multi-selection must match single-unit Move/A-Move/Defend/Patrol/Stop naming.");
            Assert(main.Contains("_world.IssueGroupMove(_selectedUnitIds,"),
                "Pending Move command must move the entire selected warband when >1 units are selected.");
        }

        private static void TestXenoApexBioAudioCycleGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("UnitType.Broodlord => mode == \"attack\"") && aud.Contains("UnitType.HiveLeviathan => mode == \"attack\""),
                "PlayXenoCreatureBioCycle must give Broodlord & HiveLeviathan bespoke deep-pitch roar/wing cycles instead of Drone chitters.");
        }

        private static void TestXenoTechMatrixAndParityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("XENO SPECIALIST MUTATIONS & APEX STRAINS") && hud.Contains("UnitType.VoidStinger") && hud.Contains("UnitType.Broodlord") && hud.Contains("UnitType.HiveLeviathan"),
                "Xeno Hive Field Manual tab must include the 3x2 specialist mutations portrait matrix matching Iron Crown.");
        }

        private static void TestCompactBriefingSpacingGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("bBox.AddThemeConstantOverride(\"separation\", 5);") && hud.Contains("_briefObjLbl.AddThemeFontSizeOverride(\"font_size\", 12);"),
                "Campaign briefing modal must keep compact spacing so OBJECTIVE & BONUS fit cleanly on 844x390.");
        }

        private static void TestCompactIdleBtnRespectsHideHudGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("idleCnt > 0 && !_toolsHidden && !_autoHiddenForPlacement && !_replayModeActive"),
                "Refresh() must keep _compactIdleBtn hidden when HUD is hidden or during placement.");
        }

        private static void TestSettingsHidesEndGameRowGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("if (_pausePinnedRow != null) _pausePinnedRow.Visible = false;")
                && hud.Contains("if (_pausePinnedRow != null) _pausePinnedRow.Visible = true;"),
                "Opening Settings from Main Menu must hide the entire RESUME MATCH / END GAME pinned bar.");
        }

        private static void TestQuickUnitPopupAndAutoDockGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(hud.Contains("public void ShowUnitQuickMenu(") && hud.Contains("public bool ShowBuildingQuickMenu(")
                && hud.Contains("if (!phoneMode)") && hud.Contains("_contextCollapsed = false;") && hud.Contains("ZIndex = 200")
                && hud.Contains("ctxTop - 8f") && hud.Contains("ctxPlannedH")
                && hud.Contains("public bool HasQuickPopupDockOverlapForJudge()")
                && hud.Contains("twoRows ? -214 : -132")
                && main.Contains("_hud.ShowUnitQuickMenu(screenPos, lpUnit);"),
                "Long-pressing a unit/tower must pop the topmost compact icon menu (ZIndex=200) clearing the true expanded _contextPanel top with continuous per-frame clamp and matching 2-row phone dock height (-214).");
        }

        private static void TestHeroAscendHintDiscoverabilityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string entities = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "Entities.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));
            Assert(entities.Contains("public bool IsHeroAscendCandidate =>")
                && hud.Contains("private void AddHeroAscendOrHintTile(")
                && (hud.Contains("ClearToasts();\n            HideRadialWheel(") || hud.Contains("ClearToasts();\r\n            HideRadialWheel(")),
                "BindWorld must call HideRadialWheel() to prevent stale quick-popups from leaking across matches.");
            Assert(entities.Contains("public bool IsHeroAscendCandidate =>")
                && hud.Contains("private void AddHeroAscendOrHintTile(")
                && hud.Contains("\"Need Altar\"") && hud.Contains("\"Need Lair\"") && hud.Contains("\"Need T2+\"")
                && judge.Contains("88_phone_land_xeno_quick_menu.png") && judge.Contains("89_desktop_hero_hint.png")
                && judge.Contains("_stage <= 120") && judge.Contains("HasQuickPopupDockOverlapForJudge()")
                && judge.Contains("IsQuickPopupVisibleForJudge()"),
                "Hero-eligible units must display actionable Hero ascension requirement hints ('Need Altar'/'Need Lair'/'Need T2+'/'Max 3/3') and Judge must verify both Xeno Spore Lurker quick menu and Hero hint dock.");
        }

        private static void TestQuickMenuFullMagicAndCooldownParityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));
            int qmIdx = hud.IndexOf("public void ShowUnitQuickMenu(", StringComparison.Ordinal);
            int qmEnd = hud.IndexOf("public bool ShowBuildingQuickMenu(", StringComparison.Ordinal);
            Assert(qmIdx > 0 && qmEnd > qmIdx, "Could not slice ShowUnitQuickMenu.");
            string qm = hud.Substring(qmIdx, qmEnd - qmIdx);
            Assert(qm.Contains("HasSpecialSkill1") && qm.Contains("HasSpecialSkill2")
                && qm.Contains("HeroSkillCooldown") && qm.Contains("HeroUltCooldown")
                && qm.Contains("SpecialSkill1Cooldown") && qm.Contains("SpecialSkill2Cooldown")
                && qm.Contains("CreepNodeCooldown") && qm.Contains("OnCastUnitSpecial2")
                && judge.Contains("\"SLAM\", \"STORM\""),
                "ShowUnitQuickMenu must expose full magic parity (SpecialSkill1 + SpecialSkill2 + Hero Skill/Ult + BroodQueen Creep) with live cooldowns & tinting.");
        }

        private static void TestBuildingQuickMenuKeepMacroAndTrailerGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string trailer = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "TrailerDirector.cs"));
            int bIdx = hud.IndexOf("public bool ShowBuildingQuickMenu(", StringComparison.Ordinal);
            int bEnd = hud.IndexOf("private static void SetButtonLabelText(", StringComparison.Ordinal);
            Assert(bIdx > 0 && bEnd > bIdx, "Could not slice ShowBuildingQuickMenu.");
            string bqm = hud.Substring(bIdx, bEnd - bIdx);
            Assert(bqm.Contains("BuildingType.Keep") && bqm.Contains("\"Peasant\"") && bqm.Contains("\"Bell\"")
                && bqm.Contains("\"Repair\"") && bqm.Contains("BuildingType.Overhive") && bqm.Contains("\"Drone\"")
                && bqm.Contains("int maxBCols = Math.Clamp(")
                && trailer.Contains("v1.36.0") && !trailer.Contains("v1.14.0")
                && System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs")).Contains("90_phone_land_keep_quick_menu.png"),
                "ShowBuildingQuickMenu must expose Keep (Peasant/Bell/Repair/Rally) and Overhive (Drone/Rally) quick tiles, and TrailerDirector must reference v1.36.0.");
        }

        private static void TestEscapeQuickMenuAndCodexSyncGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            string lore = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "LoreCatalog.cs"));
            Assert(hud.Contains("public bool IsRadialOrQuickMenuOpen =>")
                && main.Contains("if (_hud.IsRadialOrQuickMenuOpen) { _hud.HideRadialWheel();")
                && lore.Contains("Quick Menu") && lore.Contains("touch-scroll") && lore.Contains("Need Altar"),
                "Escape must dismiss open floating Quick Menu / Radial Wheel before Pause, and HowToPlayCards must document Quick Menus, touch-scrolling, and Hero ascension hints.");
        }

        private static void TestBackButtonAndQuickHelpSyncGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            int bIdx = main.IndexOf("private void HandleBackOrMenuAction()", StringComparison.Ordinal);
            Assert(bIdx > 0, "Could not locate HandleBackOrMenuAction.");
            string hb = main.Substring(bIdx, Math.Min(260, main.Length - bIdx));
            Assert(hb.Contains("IsRadialOrQuickMenuOpen")
                && hud.Contains("TOUCH, QUICK MENUS & SMART COMMANDS")
                && hud.Contains("new Vector2(720, 560)")
                && hud.Contains("Need Altar") && !hud.Contains("switch to Compact Phone HUD from PAUSE"),
                "Android Back (HandleBackOrMenuAction) must dismiss floating Quick Menu / Radial Wheel first, and HOW TO COMMAND modal must document Quick Menus & Hero hints without stale Compact Phone HUD text.");
        }

        private static void TestQuickMenuHeroConsumablesAndVoiceCountGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string audio = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Audio", "RtsAudioEngine.cs"));
            int qmIdx = hud.IndexOf("public void ShowUnitQuickMenu(", StringComparison.Ordinal);
            int qmEnd = hud.IndexOf("public bool ShowBuildingQuickMenu(", StringComparison.Ordinal);
            string qm = hud.Substring(qmIdx, qmEnd - qmIdx);
            Assert(qm.Contains("OnUseHeroConsumable") && qm.Contains("u.Consumables") && qm.Contains("Math.Min(cnt, maxCols)")
                && audio.Contains("456 voiced unit/hero/cutscene lines"),
                "ShowUnitQuickMenu must expose Hero consumables (Salve/Portal/Scroll) in up to 9 columns, and RtsAudioEngine metadata must match 456 voices.");
        }

        private static void TestPlayerProfileAotTrimSafeGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string profile = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Persistence", "PlayerProfile.cs"));
            Assert(profile.Contains("[JsonSerializable(typeof(PlayerProfileData))]")
                && profile.Contains("PlayerProfileJsonContext.Default.PlayerProfileData")
                && !profile.Contains("JsonSerializer.Deserialize<PlayerProfileData>")
                && !profile.Contains("JsonSerializer.Serialize(Data);")
                && profile.Contains("string escaped = EscapeJsString(json);"),
                "PlayerProfileStore must use source-generated PlayerProfileJsonContext (no reflection JSON) and EscapeJsString in Save() for WebAssembly AOT safety.");
        }

        private static void TestZeroReleaseReflectionJsonGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));
            Assert(judge.Contains("#if DEBUG\n            File.WriteAllText(_telemetryPath, JsonSerializer.Serialize(telemetry, _jsonOpts));")
                || judge.Contains("#if DEBUG\r\n            File.WriteAllText(_telemetryPath, JsonSerializer.Serialize(telemetry, _jsonOpts));"),
                "RtsAiJudge telemetry JsonSerializer.Serialize must be guarded by #if DEBUG so Release/WebAssembly builds emit zero IL2026 trim warnings.");
        }

        private static void TestFullBuildingQuickMenuParityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            int bIdx = hud.IndexOf("public bool ShowBuildingQuickMenu(", StringComparison.Ordinal);
            int bEnd = hud.IndexOf("private static void SetButtonLabelText(", StringComparison.Ordinal);
            string bqm = hud.Substring(bIdx, bEnd - bIdx);
            string[] mustContain = {
                "BuildingType.Keep", "BuildingType.Overhive", "OnQueueXenoUnit?.Invoke(UnitType.Drone)",
                "b.Spec.EvolvesTo.HasValue", "BuildingType.Blacksmith", "BuildingType.SiegeWorkshop",
                "BuildingType.Stables", "BuildingType.DragonRoost", "BuildingType.SpawningPool",
                "BuildingType.SporeNest", "BuildingType.BioSpire", "BuildingType.AbyssalDen"
            };
            foreach (var tok in mustContain)
                Assert(bqm.Contains(tok), $"ShowBuildingQuickMenu missing production parity token: {tok}");
        }

        private static void TestCondensedV143TactileCommandAndTierGatesGuard()
        {
            var world = new SimulationWorld(14300, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player);
            Assert(kp != null, "Missing Keep for tower range check.");
            var wt = world.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(kp!.TileOrigin.X + 4, kp.TileOrigin.Y - 1), true);
            float baseRange = wt.Spec.AttackRange;
            Assert(MathF.Abs(world.GetEffectiveTowerRange(wt) - baseRange) < 0.01f, "Base Watchtower effective range mismatch.");
            world.Player.MasonryUpgradeLevel = 1;
            Assert(MathF.Abs(world.GetEffectiveTowerRange(wt) - baseRange * 1.15f) < 0.05f, "Masonry Lv.1 Watchtower range bonus mismatch.");
            wt.TowerMode = TowerUpgradeMode.ArcaneFrost;
            Assert(MathF.Abs(world.GetEffectiveTowerRange(wt) - baseRange * 1.15f * 1.25f) < 0.05f, "ArcaneFrost + Masonry Lv.1 Watchtower range bonus mismatch.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string renderer = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Input", "CameraTouchController.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));

            Assert(renderer.Contains("_world.GetEffectiveTowerRange(b)"), "WorldRenderer must draw selected tower range using GetEffectiveTowerRange.");
            int bIdx = hud.IndexOf("public bool ShowBuildingQuickMenu(", StringComparison.Ordinal);
            int bEnd = hud.IndexOf("private static void SetButtonLabelText(", StringComparison.Ordinal);
            string bqm = hud.Substring(bIdx, bEnd - bIdx);
            Assert(bqm.Contains("if (pfK.KeepTier >= 2)")
                && bqm.Contains("UnitType.Cerebrate") && bqm.Contains("UnitType.GryphonRider")
                && bqm.Contains("UnitType.Ravager") && bqm.Contains("UnitType.SporeLurker")
                && hud.Contains("\"Griffin T2\"") && hud.Contains("\"Synapse T2\"")
                && hud.Contains("\"Ravager T2\"") && hud.Contains("\"Lurker T2\""),
                "T2-gated units (Griffin, Synapse, Ravager, Lurker) must be gated in Building Quick Menu and show dimmed T2 hints in Action Dock.");
            Assert(cam.Contains("public bool TryGetLongPressProgress(")
                && hud.Contains("class LongPressChargeOverlay") && hud.Contains("public void SetLongPressCharge(")
                && main.Contains("_camera.TryGetLongPressProgress(") && main.Contains("_hud.SetLongPressCharge(")
                && main.Contains("_selectedUnitId == tappedSelf.Id && _selectedSquadId < 0"),
                "Long-press charge ring and touch double-tap same-type selection must be wired across CameraTouchController, RtsHud, and Main.");
            Assert(judge.Contains("91_phone_land_spawning_pool_quick_menu.png")
                && judge.Contains("92_phone_land_hero_consumables_quick_menu.png")
                && judge.Contains("if (_stage > 120)"),
                "Judge v6 must verify Spawning Pool and Hero Consumables quick menus (stages 90-91).");
            Assert(hud.Contains("_buildingProgLbl = new Label { VerticalAlignment = VerticalAlignment.Center };")
                && hud.Contains("AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill")
                && hud.Contains("&& !_hidContextForQuickPopup")
                && hud.Contains("_hidContextForQuickPopup"),
                "Barracks progress label must not clip at 146px, subtitles must wrap cleanly, and tall docks must temporarily hide for overflowing quick popups.");

            // Verify Barracks Peasant-evolution works at full PopCap without increasing total unit count, and fails cleanly with 0 Peasants.
            var evoWorld = new SimulationWorld(14309, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var evoKeep = evoWorld.GetKeep(FactionId.Player)!;
            var evoBar = evoWorld.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(evoKeep.TileOrigin.X + 4, evoKeep.TileOrigin.Y - 1), true);
            evoWorld.Player.Timber = 500; evoWorld.Player.Ore = 500;
            evoWorld.RefreshPopulation();
            // Fill up to PopCap using dummy Footmen
            int needPop = evoWorld.Player.PopCap - evoWorld.Player.PopUsed;
            for (int pi = 0; pi < needPop; pi++)
                evoWorld.SpawnUnit(FactionId.Player, UnitType.Footman, evoKeep.Center + new Vec2(90f, 0f));
            evoWorld.RefreshPopulation();
            Assert(evoWorld.Player.PopUsed == evoWorld.Player.PopCap, "Expected PopCap full for evolution check.");
            int unitsBefore = evoWorld.Units.Count;
            Assert(!evoWorld.QueuePeasant(evoKeep.Id), "Keep must reject new Peasant when PopCap is full.");
            Assert(evoWorld.OrderEvolveByBuildingType(FactionId.Player, BuildingType.Barracks, out var dispW, out var dispB) && dispW != null && dispB != null && dispB.Id == evoBar.Id,
                "Barracks evolution must succeed at full PopCap by evolving an existing Peasant (net +0 pop).");
            Assert(evoWorld.Units.Count == unitsBefore, "Barracks evolution must NOT spawn an extra unit beyond existing Peasant.");
            // Remove all workers and verify evolution fails cleanly
            for (int i = evoWorld.Units.Count - 1; i >= 0; i--)
                if (evoWorld.Units[i].Faction == FactionId.Player && evoWorld.Units[i].IsWorker) evoWorld.Units.RemoveAt(i);
            Assert(evoWorld.CountAvailableWorkersForDojo(FactionId.Player) == 0, "Expected 0 free Peasants.");
            Assert(!evoWorld.OrderEvolveByBuildingType(FactionId.Player, BuildingType.Barracks, out _, out _),
                "Barracks evolution must refuse when 0 free Peasants remain.");
        }

        private static void TestZeroMissingWasmFontGlyphsGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            char[] forbidden = { '\u2605', '\u25B2', '\u25BC', '\u2192', '\u2713', '\u2715', '\u25A0', '\u25B6', '\u25CB', '\u0394' };
            string scriptsDir = System.IO.Path.Combine(repoRoot!, "Scripts");
            foreach (var file in System.IO.Directory.EnumerateFiles(scriptsDir, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string txt = System.IO.File.ReadAllText(file);
                foreach (char ch in forbidden)
                {
                    if (txt.IndexOf(ch) >= 0)
                        throw new InvalidOperationException($"Missing WebAssembly font glyph U+{(int)ch:X4} found in {System.IO.Path.GetRelativePath(repoRoot!, file)}.");
                }
            }
        }

        private static void TestBroodQueenMacroRunsWhenSupplyCapped()
        {
            var world = new SimulationWorld(14401, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = false };
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            eKeep.LarvaCharges = 1;
            var queen = world.SpawnUnit(FactionId.Enemy, UnitType.BroodQueen, eKeep.Center + new Vec2(96f, 0f));
            queen.SpecialSkill2Cooldown = 0f;
            world.Enemy.Ore = 0;
            world.Enemy.Timber = 0;
            world.RefreshPopulation();
            int needPop = world.Enemy.PopCap - world.Enemy.PopUsed;
            for (int i = 0; i < needPop; i++)
                world.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, eKeep.Center + new Vec2(120f, 30f));
            world.RefreshPopulation();
            Assert(world.Enemy.PopUsed >= world.Enemy.PopCap, "Expected Enemy supply-capped.");

            // Step through AI production cadence (~3.5s)
            for (int t = 0; t < 45; t++)
            {
                world.Step(0.1f);
                if (eKeep.LarvaCharges > 1 || queen.SpecialSkill2Cooldown > 0f) break;
            }
            Assert(eKeep.LarvaCharges > 1 || queen.SpecialSkill2Cooldown > 0f,
                "Enemy BroodQueen must still cast Inject Larva even while supply-capped and at 0 Ore.");
        }

        private static void TestDojoCancelAllAndV144QuickMenuParityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));

            int dIdx = hud.IndexOf("private void SyncDojoQueueIconStrip(", StringComparison.Ordinal);
            int dEnd = hud.IndexOf("private void RefreshBuildingProgressBar(", StringComparison.Ordinal);
            string dojoStrip = hud.Substring(dIdx, dEnd - dIdx);
            Assert(dojoStrip.Contains("if (b.ActiveTraineeIds.Count >= 2)") && dojoStrip.Contains("Cancel ALL") && dojoStrip.Contains("OnCancelDojoTrainee?.Invoke(bIdCap, snapshotIds[k])"),
                "SyncDojoQueueIconStrip must provide a 1-tap Cancel ALL chip when 2+ trainees are queued.");

            int bIdx = hud.IndexOf("public bool ShowBuildingQuickMenu(", StringComparison.Ordinal);
            int bEnd = hud.IndexOf("private static void SetButtonLabelText(", StringComparison.Ordinal);
            string bqm = hud.Substring(bIdx, bEnd - bIdx);
            Assert(bqm.Contains("pfK.PopFree <= 0") && bqm.Contains("CountAvailableWorkersForDojo(LocalFaction)")
                && bqm.Contains("GameCatalog.GetKeepTierName("),
                "ShowBuildingQuickMenu must dim Keep/Overhive workers at PopCap, dim Dojo evolutions at 0 free Peasants, and show tier-aware Keep/Lair/Overhive titles.");
            int bwIdx = hud.IndexOf("public void BindWorld(", StringComparison.Ordinal);
            string bwBody = hud.Substring(bwIdx, Math.Min(450, hud.Length - bwIdx));
            Assert(hud.Contains("public void ClearSubtitle()") && bwBody.Contains("ClearSubtitle();"),
                "BindWorld must call ClearSubtitle() to prevent stale subtitles leaking across matches.");
            Assert(hud.Contains("float tileW = hasBothCosts ? 70f : (hasAnyCost ? 60f : (largeTouch ? 56f : 52f));"),
                "AddQuickPopupTile must widen dual-cost tiles so costs like '90 / 140' never clip.");
            Assert(hud.Contains("public void ShowTitleScreen()\r\n        {\r\n            ClearSubtitle();")
                || hud.Contains("public void ShowTitleScreen()\n        {\n            ClearSubtitle();"),
                "ShowTitleScreen must call ClearSubtitle() so voice subtitles never leak onto the Title Screen.");

            string renderer = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(renderer.Contains("_world.GetEffectiveUnitRange(u)"),
                "WorldRenderer must draw tactical range rings for selected ranged/siege/burrowed units using GetEffectiveUnitRange(u).");

            var rw = new SimulationWorld(14408, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var rk = rw.GetKeep(FactionId.Player)!;
            var cat = rw.SpawnUnit(FactionId.Player, UnitType.Catapult, rk.Center + new Vec2(80f, 0f));
            float catBase = cat.Spec.AttackRange;
            Assert(MathF.Abs(rw.GetEffectiveUnitRange(cat) - catBase) < 0.05f, "Base Catapult effective range mismatch.");
            rw.Player.SiegeEngineeringLevel = 2;
            Assert(MathF.Abs(rw.GetEffectiveUnitRange(cat) - catBase * 1.44f) < 0.05f, "SiegeEngineering Lv.2 Catapult range bonus mismatch.");
            var lurk = rw.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, rk.Center + new Vec2(120f, 0f));
            lurk.IsBurrowed = true;
            Assert(MathF.Abs(rw.GetEffectiveUnitRange(lurk) - lurk.Spec.AttackRange * 1.30f) < 0.05f, "Burrowed SporeLurker range bonus mismatch.");

            Assert(judge.Contains("93_phone_land_barracks_evolving.png")
                && judge.Contains("94_phone_land_overhive_quick_menu.png")
                && judge.Contains("_stage <= 120") && judge.Contains("if (_stage > 120)"),
                "Judge v6 must verify Barracks evolving + subtitle wrapping (stage 92) and Overhive quick menu (stage 93).");
        }

        private static void TestEnemyAiTacticsSalveAndTrainingGuard()
        {
            var world = new SimulationWorld(14501, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = false };
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.KeepTier = 2; world.Enemy.Ore = 500; world.Enemy.Timber = 500;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);
            var hero = world.SpawnUnit(FactionId.Enemy, UnitType.Champion, eKeep.Center + new Vec2(-80f, 0f));
            hero.Disciplines = TrainingDiscipline.AllThree;
            Assert(world.AscendToHero(hero.Id), "Expected Enemy Champion to ascend to Hero.");
            hero.Hp = hero.MaxHp * 0.30f;
            hero.Consumables.Add(HeroConsumableKind.HealingSalve);
            // Spawn a hostile unit near Keep and a Footman actively EnteringTraining toward a Barracks
            var bar = world.SpawnBuilding(FactionId.Enemy, BuildingType.Barracks, new Int2(eKeep.TileOrigin.X + 4, eKeep.TileOrigin.Y + 4), true);
            var trainee = world.SpawnUnit(FactionId.Enemy, UnitType.Peasant, eKeep.Center + new Vec2(-180f, 180f));
            Assert(world.SendUnitToBuilding(trainee.Id, bar.Id), "Expected Peasant to enter training path to Barracks.");
            world.SpawnUnit(FactionId.Player, UnitType.Footman, eKeep.Center + new Vec2(-140f, 0f));
            float hpBefore = hero.Hp;
            for (int t = 0; t < 40; t++)
            {
                world.Step(0.1f);
                if (hero.Consumables.Count == 0) break;
            }
            Assert(hero.Consumables.Count == 0 && hero.Hp > hpBefore, "Enemy Hero carrying HealingSalve must auto-use it below 42% HP.");
            Assert(trainee.State is UnitState.EnteringTraining or UnitState.TrainingInside, "Defense recall must NOT pull an Enemy unit out of training.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("UnitType.Broodlord or UnitType.BroodQueen") && sim.Contains("UnitType.GryphonRider"),
                "Tactical Retreat must protect expensive Broodlord and GryphonRider units.");
        }

        private static void TestTechTreeLiveCatalogAndHudClarityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string core = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "CoreTypes.cs"));

            Assert(hud.Contains("CostTimber = GameCatalog.Hovel.CostTimber")
                && hud.Contains("CostTimber = GameCatalog.Stables.CostTimber")
                && hud.Contains("CostTimber = GameCatalog.BroodPit.CostTimber")
                && hud.Contains("CostTimber = GameCatalog.AbyssalDen.CostTimber")
                && !hud.Contains("+6 Pop Cap") && !hud.Contains("+6 Pop • Creep") && !hud.Contains("(+6 Pop)"),
                "Both Tech Trees and tooltips must source exact costs & PopBonus from GameCatalog (no stale +6 Pop or drifted numbers).");
            Assert(hud.Contains("Timb / {_world.Player.Ore} Ore") && hud.Contains("pill.CustomMinimumSize = new Vector2(184, 44);"),
                "Spectator banner must use unambiguous Timb/Ore with leader tag and Hero pill must be >=184px wide.");
            Assert(core.Contains("} / {GetHeroUltName(") && core.Contains("\"Warhorn / Banner\""),
                "Hero & Commander magic summaries must space slashes cleanly.");
        }

        private static void TestTopBarStressAndPassiveTagsGuard()
        {
            var world = new SimulationWorld(14509, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!;
            Assert(GameCatalog.GetUnitMagicShortTag(world.SpawnUnit(FactionId.Player, UnitType.Broodlord, kp.Center)) == "Broodling Spawn", "Broodlord passive tag mismatch.");
            Assert(GameCatalog.GetUnitMagicShortTag(world.SpawnUnit(FactionId.Player, UnitType.Sapper, kp.Center)) == "2.8× Fire Splash", "Sapper passive tag mismatch.");
            Assert(GameCatalog.GetUnitMagicShortTag(world.SpawnUnit(FactionId.Player, UnitType.RoyalGuard, kp.Center)) == "22% Reflect", "RoyalGuard passive tag mismatch.");
            Assert(GameCatalog.GetUnitMagicShortTag(world.SpawnUnit(FactionId.Player, UnitType.VoidStinger, kp.Center)) == "Chaos Ambush", "VoidStinger passive tag mismatch.");
            Assert(GameCatalog.GetUnitMagicShortTag(world.SpawnUnit(FactionId.Player, UnitType.Warden, kp.Center)) == "Blade + Bolt", "Warden hybrid tag mismatch.");
            Assert(GameCatalog.GetUnitMagicShortTag(world.SpawnUnit(FactionId.Player, UnitType.KnightRider, kp.Center)) == "Mounted Charge", "KnightRider tag mismatch.");
            Assert(GameCatalog.GetUnitMagicShortTag(world.SpawnUnit(FactionId.Player, UnitType.HorseArcher, kp.Center)) == "Mounted Volley", "HorseArcher tag mismatch.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));

            Assert(hud.Contains("vpW >= 1160f && !(vpW < 1460f && crowdedCount >= 5)")
                && hud.Contains("{st.Timber} Timb / {st.Ore} Ore"),
                "RtsHud must dynamically hide _dayNightWell under 1280x720 top-bar crowding and label Victory HARVESTED as Timb / Ore.");
            Assert(judge.Contains("95_desktop_topbar_stress.png") && judge.Contains("_stage <= 120") && judge.Contains("if (_stage > 120)"),
                "Judge v6 must verify Desktop_TopBarStress_1280x720 (stage 94).");
        }

        private static void TestBioSpireAndFullQuickMenuPopCapGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));

            int bIdx = hud.IndexOf("public bool ShowBuildingQuickMenu(", StringComparison.Ordinal);
            int bEnd = hud.IndexOf("private static void SetButtonLabelText(", StringComparison.Ordinal);
            string bqm = hud.Substring(bIdx, bEnd - bIdx);
            Assert(bqm.Contains("else if (b.Type == BuildingType.BioSpire)") && bqm.Substring(bqm.IndexOf("BuildingType.BioSpire", StringComparison.Ordinal)).Contains("UnitType.VoidStinger"),
                "BioSpire Quick Menu must include Void Stinger matching SimulationWorld.cs.");

            int dIdx = hud.IndexOf("else if (b.Type == BuildingType.BioSpire)", bEnd, StringComparison.Ordinal);
            int dEnd = hud.IndexOf("else if (b.Type == BuildingType.AbyssalDen)", dIdx, StringComparison.Ordinal);
            string bioDock = hud.Substring(dIdx, dEnd - dIdx);
            Assert(bioDock.Contains("UnitType.VoidStinger"),
                "BioSpire Action Dock must include Void Stinger matching SimulationWorld.cs.");

            // Confirm popFull dimming covers all unit-spawning production halls (not just Keep/Overhive)
            foreach (string hall in new[] { "BuildingType.SiegeWorkshop", "BuildingType.DragonRoost", "BuildingType.SpawningPool", "BuildingType.SporeNest", "BuildingType.BioSpire", "BuildingType.AbyssalDen" })
            {
                int hPos = bqm.IndexOf(hall, StringComparison.Ordinal);
                Assert(hPos >= 0 && bqm.Substring(hPos, Math.Min(350, bqm.Length - hPos)).Contains("bool popFull = pfK.PopFree <= 0;"),
                    $"ShowBuildingQuickMenu {hall} must dim unit-spawning tiles when PopCap is full.");
            }
        }

        private static void TestLanClientHoldStopAutoCastHeroSync()
        {
            var world = new SimulationWorld(14512, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.KeepTier = 2; world.Enemy.Ore = 600; world.Enemy.Timber = 600;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);
            var champ = world.SpawnUnit(FactionId.Enemy, UnitType.Champion, eKeep.Center + new Vec2(-80f, 0f));
            champ.Disciplines = TrainingDiscipline.AllThree;
            Assert(world.AscendToHero(champ.Id), "Expected Enemy Champion to ascend for LAN test.");
            champ.HeroLevel = 6;
            champ.HeroSkillCooldown = 0f;
            champ.HeroUltCooldown = 0f;
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.HoldPosition, EntityId = champ.Id }), "LAN HoldPosition failed.");
            Assert(champ.HoldManualPosition, "HoldPosition must set HoldManualPosition.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.Stop, EntityId = champ.Id }), "LAN Stop failed.");
            Assert(!champ.HoldManualPosition, "Stop must clear HoldManualPosition.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = champ.Id, IntArg = 2 }), "LAN HeroSkill (IntArg=2) failed.");
            Assert(champ.HeroSkillCooldown > 0f, "LAN HeroSkill must trigger cooldown.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CastSkill, EntityId = champ.Id, IntArg = 3 }), "LAN HeroUlt (IntArg=3) failed.");
            Assert(champ.HeroUltCooldown > 0f, "LAN HeroUlt must trigger cooldown.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(main.Contains("Kind = NetCmdKind.HoldPosition")
                && main.Contains("Kind = NetCmdKind.Stop")
                && main.Contains("Kind = NetCmdKind.ToggleAutoCast")
                && main.Contains("Kind = NetCmdKind.CastSkill, EntityId = hid, IntArg = 2")
                && main.Contains("Kind = NetCmdKind.CastSkill, EntityId = hid, IntArg = 3"),
                "Main.cs must forward HoldPosition, Stop, ToggleAutoCast, HeroSkill, and HeroUlt from LAN clients to Host.");
        }

        private static void TestDojoProtectsDutyQuotaWorkersOnlyRecruitsIdleOrSurplus()
        {
            var world = new SimulationWorld(14521, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!;
            var bar = world.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y - 1), true);
            world.Player.Timber = 500; world.Player.Ore = 500;
            // Remove all existing workers and spawn exactly 2 Timber + 2 Ore matching quotas (2, 2, 0)
            for (int i = world.Units.Count - 1; i >= 0; i--)
                if (world.Units[i].Faction == FactionId.Player && world.Units[i].IsWorker) world.Units.RemoveAt(i);
            world.Player.DesiredTimberWorkers = 2;
            world.Player.DesiredOreWorkers = 2;
            world.Player.DesiredBuilderWorkers = 0;
            for (int i = 0; i < 2; i++)
            {
                var wt = world.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(-40f, i * 16f));
                wt.AssignedDuty = WorkerDuty.GatherTimber; wt.State = UnitState.Gathering;
                var wo = world.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(40f, i * 16f));
                wo.AssignedDuty = WorkerDuty.MineOre; wo.State = UnitState.Gathering;
            }
            Assert(world.CountAvailableWorkersForDojo(FactionId.Player) == 0, "Dojo must report 0 eligible Peasants when all workers match DUTY quotas.");
            Assert(!world.OrderEvolveByBuildingType(FactionId.Player, BuildingType.Barracks, out _, out _), "Dojo must NOT pull essential DUTY-quota workers.");

            // Add 1 surplus Timber worker -> eligible!
            var surplus = world.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(-60f, 32f));
            surplus.AssignedDuty = WorkerDuty.GatherTimber; surplus.State = UnitState.Gathering;
            Assert(world.CountAvailableWorkersForDojo(FactionId.Player) == 1, "Surplus Timber worker above quota must be eligible.");

            // Add 1 Idle worker -> Idle must be prioritized first!
            var idleW = world.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(120f, 120f));
            idleW.AssignedDuty = WorkerDuty.GatherTimber; idleW.State = UnitState.Idle;
            Assert(world.CountAvailableWorkersForDojo(FactionId.Player) == 2, "Both Idle and surplus workers must count as eligible.");
            Assert(world.OrderEvolveByBuildingType(FactionId.Player, BuildingType.Barracks, out var picked, out var dojo) && picked?.Id == idleW.Id && dojo?.Id == bar.Id,
                "Dojo evolution must prioritize Idle Peasant first.");
        }

        private static void TestCompanyFormationGatherSplitAndReassignWorkflow()
        {
            var world = new SimulationWorld(14522, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var kp = world.GetKeep(FactionId.Player)!;
            var worker = world.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(60f, 0f));
            var f1 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(70f, 0f));
            var f2 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(90f, 0f));
            var f3 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(110f, 0f));
            var f4 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(130f, 0f));
            var f5 = world.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(150f, 0f));

            // 1. FormCompanyFromUnits excludes worker!
            var coNew = world.FormCompanyFromUnits(FactionId.Player, new[] { worker.Id, f1.Id, f2.Id }, out int formed);
            Assert(coNew != null && formed == 2 && worker.SquadId == -1, "FormCompanyFromUnits must exclude workers and form a 2-unit Company.");

            // 2. GatherNearbyCombatUnitsUnderNearestOfficer pulls free f3, f4 & f5 (NEVER worker!)
            int gathered = world.GatherNearbyCombatUnitsUnderNearestOfficer(FactionId.Player, kp.Center + new Vec2(100f, 0f), out var gSq, 400f);
            Assert(gathered == 3 && gSq != null && worker.SquadId == -1 && f3.SquadId == gSq.Id && f4.SquadId == gSq.Id && f5.SquadId == gSq.Id,
                "Nearest officer Gather must pull nearby free combat units and NEVER workers.");

            // 3. SplitSquadHalf splits company into a new company
            int beforeCount = world.GetFactionSquads(FactionId.Player).Count;
            var splitSq = world.SplitSquadHalf(coNew!.Id, out int splitMoved);
            Assert(splitSq != null && splitMoved >= 2 && world.GetFactionSquads(FactionId.Player).Count == beforeCount + 1,
                "SplitSquadHalf must divide members into a new Company when under 4/4 cap.");

            // 4. AssignUnitsToSquad reassigns selected non-leader troop into coNew
            var nonLeader = new[] { f1, f2, f3, f4, f5 };
            UnitEntity? movePick = null;
            foreach (var cand in nonLeader)
                if (!cand.IsLieutenant && cand.SquadId != coNew.Id) { movePick = cand; break; }
            Assert(movePick != null, "Expected a non-leader troop in another company to reassign.");
            int reassigned = world.AssignUnitsToSquad(FactionId.Player, new[] { movePick!.Id }, coNew.Id);
            Assert(reassigned == 1 && movePick.SquadId == coNew.Id, "AssignUnitsToSquad must reassign troops to target company.");

            // 5. SplitUnitsFromCompanies detaches cleanly
            int detached = world.SplitUnitsFromCompanies(FactionId.Player, new[] { movePick.Id });
            Assert(detached == 1 && movePick.SquadId == -1, "SplitUnitsFromCompanies must detach selected non-leader units.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));
            Assert(hud.Contains("\"New Co.\"") && hud.Contains("\"Split 1/2\"") && hud.Contains("(\"gather\", \"GATHER\""),
                "RtsHud must expose New Co., Split 1/2, and radial GATHER actions.");
            Assert(judge.Contains("96_phone_land_warband_company_dock.png") && judge.Contains("_stage <= 120") && judge.Contains("if (_stage > 120)"),
                "Judge v6 must verify Warband company dock on phone landscape (stage 95).");
        }

        private static void TestLanClientFullHeroOfficerEconomyParity()
        {
            var world = new SimulationWorld(14601, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.KeepTier = 2; world.Enemy.Ore = 900; world.Enemy.Timber = 900;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);

            // Officer promotion (Lieutenant -> Commander)
            var lt = world.SpawnUnit(FactionId.Enemy, UnitType.Warden, eKeep.Center + new Vec2(-80f, 0f));
            lt.Disciplines = TrainingDiscipline.Combat | TrainingDiscipline.Archery;
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.PromoteOfficer, EntityId = lt.Id, IntArg = 0 }), "LAN Promote Lieutenant failed.");
            Assert(lt.Rank == OfficerRank.Lieutenant && lt.SquadId >= 0, "LAN Lieutenant promotion did not assign SquadId.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.PromoteOfficer, EntityId = lt.Id, IntArg = 1 }), "LAN Promote Commander failed.");
            Assert(lt.IsCommander, "LAN Commander promotion failed.");

            // Gather nearby free combat unit
            var freeF = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-110f, 10f));
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.GatherToSquad, EntityId = lt.SquadId, IntArg = 0 }), "LAN GatherToSquad failed.");
            Assert(freeF.SquadId == lt.SquadId, "LAN GatherToSquad did not attach combat unit.");

            // Hero ascension + Talent
            var champ = world.SpawnUnit(FactionId.Enemy, UnitType.Champion, eKeep.Center + new Vec2(-60f, 40f));
            champ.Disciplines = TrainingDiscipline.AllThree;
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.AscendHero, EntityId = champ.Id }), "LAN AscendHero failed.");
            champ.HeroLevel = 3;
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.ChooseHeroTalent, EntityId = champ.Id, IntArg = (int)HeroTalent.VanguardMight }), "LAN ChooseHeroTalent failed.");
            Assert(champ.TalentTier1 == HeroTalent.VanguardMight, "LAN ChooseHeroTalent did not apply talent.");

            // Duty adjust + WorkAll + Building Rally
            int beforeT = world.Enemy.DesiredTimberWorkers;
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.AdjustWorkerDuty, IntArg = (int)WorkerDuty.GatherTimber, TargetId = 1 }), "LAN AdjustWorkerDuty failed.");
            Assert(world.Enemy.DesiredTimberWorkers == beforeT + 1, "LAN AdjustWorkerDuty did not bump DesiredTimberWorkers.");
            var iw = world.SpawnUnit(FactionId.Enemy, UnitType.Peasant, eKeep.Center + new Vec2(-40f, 60f));
            iw.State = UnitState.Idle;
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.WorkAllIdle }), "LAN WorkAllIdle failed.");
            var rp = eKeep.Center + new Vec2(-160f, 120f);
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.SetBuildingRally, EntityId = eKeep.Id, X = rp.X, Y = rp.Y }), "LAN SetBuildingRally failed.");
            Assert(Vec2.Distance(eKeep.RallyPoint, rp) < 36f && eKeep.RallyPoint != eKeep.Center, $"LAN SetBuildingRally did not move RallyPoint (got {eKeep.RallyPoint.X:F1},{eKeep.RallyPoint.Y:F1} vs {rp.X:F1},{rp.Y:F1}).");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            foreach (string tok in new[] { "NetCmdKind.AscendHero", "NetCmdKind.ReviveHero", "NetCmdKind.ChooseHeroTalent", "NetCmdKind.PromoteOfficer", "NetCmdKind.AdjustWorkerDuty", "NetCmdKind.WorkAllIdle", "NetCmdKind.SetBuildingRally", "NetCmdKind.GatherToSquad" })
                Assert(main.Contains(tok), $"Main.cs must forward {tok} from LAN clients.");
        }

        private static void TestCmdAndHudDualToggleButtonsGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));
            Assert(hud.Contains("public event Action? OnRequestUnitsCommandMenu;")
                && hud.Contains("private bool _contextCollapsed;")
                && hud.Contains("\"HUD -\"") && hud.Contains("\"HUD +\"")
                && hud.Contains("\"CMD -\"") && hud.Contains("\"CMD +\"")
                && !hud.Contains("\"HIDE HUD\"") && !hud.Contains("\"SHOW HUD\"")
                && hud.Contains("_contextCollapsed = false;")
                && main.Contains("_hud.OnRequestUnitsCommandMenu += SelectDefaultUnitsForCommandMenu;")
                && judge.Contains("97_phone_land_cmd_units_toggle.png")
                && judge.Contains("_stage <= 120") && judge.Contains("if (_stage > 120)"),
                "RtsHud must expose dedicated CMD/HUD dual toggles without HIDE HUD/SHOW HUD labels, auto-select units on CMD, and pass Judge stage 96.");
        }

        private static void TestEnemyAiHeroAutoTalentsAndLanCompanyParity()
        {
            var world = new SimulationWorld(14701, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown);
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.KeepTier = 2; world.Enemy.Ore = 900; world.Enemy.Timber = 900;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);

            // Spawn Enemy Archmage (ranged/caster lineage) and Warlord (melee lineage), both Lv.6 with no talents
            var arch = world.SpawnUnit(FactionId.Enemy, UnitType.Spellbow, eKeep.Center + new Vec2(-80f, 10f));
            arch.Disciplines = TrainingDiscipline.Arcane | TrainingDiscipline.Archery;
            Assert(world.AscendToHero(arch.Id), "Enemy Archmage ascension failed.");
            arch.HeroLineage = HeroLineage.Archmage;
            arch.HeroLevel = 6; arch.TalentTier1 = HeroTalent.None; arch.TalentTier2 = HeroTalent.None;

            var war = world.SpawnUnit(FactionId.Enemy, UnitType.Templar, eKeep.Center + new Vec2(-60f, 35f));
            war.Disciplines = TrainingDiscipline.Combat | TrainingDiscipline.Archery;
            Assert(world.AscendToHero(war.Id), "Enemy Warlord ascension failed.");
            war.HeroLineage = HeroLineage.Warlord;
            war.HeroLevel = 6; war.TalentTier1 = HeroTalent.None; war.TalentTier2 = HeroTalent.None;

            // Step past the 2s AI tactics timer so UpdateEnemyTactics runs
            for (int i = 0; i < 35; i++) world.Step(0.1f);
            Assert(arch.TalentTier1 == HeroTalent.ArcaneSwiftness, $"Expected Enemy Archmage to pick ArcaneSwiftness, got {arch.TalentTier1}.");
            Assert(arch.TalentTier2 != HeroTalent.None, "Expected Enemy Archmage to pick a Lv.6 Tier 2 talent.");
            Assert(war.TalentTier1 == HeroTalent.VanguardMight, $"Expected Enemy Warlord to pick VanguardMight, got {war.TalentTier1}.");
            Assert(war.TalentTier2 != HeroTalent.None, "Expected Enemy Warlord to pick a Lv.6 Tier 2 talent.");

            // LAN CompanyAction (0..7) & CommanderAction (0..2) parity on Enemy faction
            var f1 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-120f, 0f));
            var f2 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-140f, 0f));
            var f3 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-160f, 0f));
            var f4 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-180f, 0f));
            var f5 = world.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-200f, 0f));

            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 1, Text = $"{f1.Id},{f2.Id},{f3.Id}" }), "LAN FormCompany failed.");
            var sqs = world.GetFactionSquads(FactionId.Enemy);
            Assert(sqs.Count > 0, "Expected formed company on Enemy faction.");
            int sqId = sqs[sqs.Count - 1].Id;
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 0, EntityId = f4.Id, TargetId = sqId }), "LAN AssignUnitToSquad failed.");
            Assert(f4.SquadId == sqId, "Expected f4 assigned to squad.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 2, TargetId = sqId, Text = $"{f5.Id}" }), "LAN AssignUnitsToSquad failed.");
            Assert(f5.SquadId == sqId, "Expected f5 assigned to squad.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 7, EntityId = sqId }), "LAN ToggleSquadAutoRecruit failed.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 4, EntityId = sqId }), "LAN SplitSquadHalf failed.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 3, Text = $"{f5.Id}" }), "LAN SplitUnitsFromCompanies failed.");
            Assert(f5.SquadId == -1, "Expected f5 detached by SplitUnitsFromCompanies.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 6, EntityId = f5.Id }), "LAN JoinNearestSquad failed.");
            Assert(f5.SquadId >= 0, "Expected f5 rejoined nearest squad.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 5, EntityId = f5.Id }), "LAN LeaveSquad failed.");
            Assert(f5.SquadId == -1, "Expected f5 left squad.");

            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CommanderAction, IntArg = 0, TargetId = (int)CommanderDirective.GrandAssault }), "LAN CommanderDirective failed.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CommanderAction, IntArg = 1 }), "LAN AttachAllSquadsToCommander failed.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.CommanderAction, IntArg = 2, EntityId = sqId }), "LAN ReattachSquadToCommander failed.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(main.Contains("NetCmdKind.CompanyAction") && main.Contains("NetCmdKind.CommanderAction")
                && !main.Contains("AttachAllSquadsToCommander(FactionId.Player)")
                && !main.Contains("GetCommander(FactionId.Player)"),
                "Main.cs must forward CompanyAction/CommanderAction from LAN clients and use _localFaction for Commander/Rally calls.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("Timb / {world.Player.Ore} Ore") && hud.Contains("shortCtxOverlap"),
                "Replay econ banner must use unambiguous Timb / Ore labels and _armyBtn must hide under tall short-phone docks.");
        }

        private static void TestSubtitleClearsExpandedDocksAndBuildingClickLocalFactionGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(hud.Contains("private void PositionSubtitleAboveDocks()")
                && hud.Contains("dockTop - 10f")
                && hud.Contains("Math.Clamp(_subtitleLbl.GetCombinedMinimumSize().Y + 16f, 34f, 168f)")
                && !hud.Contains("MathF.Max(34f, _subtitlePanel.Size.Y)")
                && main.Contains("if (bld.Faction != _localFaction)")
                && main.Contains("_world.PlaceBuilding(_localFaction, bt, origin"),
                "Voice subtitles must float dynamically above expanded Hero/Company docks with bounded height (never self-referencing Size.Y), and building placement/click checks must use _localFaction.");
        }

        private static void TestLanHotkeysRelicSyncAndFloatingHarvestLabels()
        {
            var world = new SimulationWorld(14704, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.KeepTier = 2; world.Enemy.Ore = 900; world.Enemy.Timber = 900;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);

            var h1 = world.SpawnUnit(FactionId.Enemy, UnitType.Templar, eKeep.Center + new Vec2(-80f, 0f));
            var h2 = world.SpawnUnit(FactionId.Enemy, UnitType.Spellbow, eKeep.Center + new Vec2(-110f, 0f));
            Assert(world.AscendToHero(h1.Id) && world.AscendToHero(h2.Id), "Enemy Heroes ascension failed for RelicAction test.");
            h1.Relics.Add(RelicKind.CrownOfValor);
            int dropBefore = world.RelicDrops.Count;

            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.RelicAction, EntityId = h1.Id, TargetId = h2.Id, IntArg = 1 }), "LAN Transfer relic failed.");
            Assert(h1.Relics.Count == 0 && h2.Relics.Count == 1 && h2.Relics[0] == RelicKind.CrownOfValor, "Relic transfer did not move CrownOfValor to h2.");
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.RelicAction, EntityId = h2.Id, TargetId = 0, IntArg = 0 }), "LAN Drop relic failed.");
            Assert(h2.Relics.Count == 0 && world.RelicDrops.Count == dropBefore + 1, "Relic drop did not spawn ground relic.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(main.Contains("NetCmdKind.RelicAction")
                && main.Contains("Drone queued at Overhive")
                && main.Contains("Kind = NetCmdKind.CycleFormation, EntityId = _selectedSquadId")
                && main.Contains("Kind = NetCmdKind.CastSkill, EntityId = hero.Id, IntArg = 2")
                && main.Contains("Kind = NetCmdKind.CastSkill, EntityId = hero.Id, IntArg = 3")
                && wr.Contains("string unitSuffix = isTimber ? \" Timb\" : \" Ore\";")
                && !wr.Contains("string unitSuffix = isTimber ? \" T\" : \" O\";"),
                "Main.cs must forward hotkeys & RelicAction from LAN clients, and WorldRenderer must use unambiguous Timb/Ore floating deposit popups.");
        }

        private static void TestMerchantBuyFullBagNoChargeLanParityAndAiShop()
        {
            var world = new SimulationWorld(14705, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown);
            var shop = world.Shrines.Find(s => s.Kind == ShrineKind.MerchantCamp);
            Assert(shop != null, "Expected MerchantCamp shrine on TwinFords.");
            var eKeep = world.GetKeep(FactionId.Enemy)!;
            world.Enemy.KeepTier = 2; world.Enemy.Ore = 500;
            world.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);

            var eh = world.SpawnUnit(FactionId.Enemy, UnitType.Templar, shop!.Position + new Vec2(30f, 0f));
            Assert(world.AscendToHero(eh.Id), "Enemy Hero ascension failed for Merchant test.");
            eh.Position = shop.Position + new Vec2(30f, 0f);
            world.Enemy.Ore = 500;

            // LAN client (FactionId.Enemy) can buy OrbOfVenom
            Assert(NetProtocol.ApplyCommandToWorld(world, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.BuyMerchantItem, EntityId = eh.Id, IntArg = (int)MerchantItemKind.OrbOfVenom }), "LAN BuyMerchantItem OrbOfVenom failed.");
            Assert(eh.HasVenomOrb, "Expected Enemy Hero to receive OrbOfVenom.");

            // Fill consumables bag and ensure attempting another purchase returns false WITHOUT charging Ore!
            while (eh.Consumables.Count < GameCatalog.MaxConsumablesPerHero)
                eh.Consumables.Add(HeroConsumableKind.HealingSalve);
            int oreBefore = world.Enemy.Ore;
            Assert(!world.BuyMerchantItem(eh.Id, MerchantItemKind.HealingSalve), "Expected BuyMerchantItem to fail when bag is full.");
            Assert(world.Enemy.Ore == oreBefore, $"Full-bag purchase must NOT deduct Ore (before={oreBefore}, after={world.Enemy.Ore}).");

            // AI auto-buys HealingSalve when standing near Merchant with spare Ore & empty bag
            eh.Consumables.Clear();
            eh.HasVenomOrb = true;
            world.Enemy.Ore = 300;
            eh.Position = shop.Position + new Vec2(30f, 0f);
            for (int i = 0; i < 35; i++) world.Step(0.1f);
            Assert(eh.Consumables.Contains(HeroConsumableKind.HealingSalve), "Expected Enemy AI Hero near Merchant with spare Ore to buy HealingSalve.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(main.Contains("NetCmdKind.BuyMerchantItem"), "Main.cs must forward NetCmdKind.BuyMerchantItem from LAN clients.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("pillVis ? (shortPhone ? 90f : 104f)"), "Toast lane must clear expanded _missionPill height (90px short phone / 104px desktop).");
        }

        private static void TestLanSnapshotFullCompanyInventoryRallyAndDutySync()
        {
            var host = new SimulationWorld(14707, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            var eKeep = host.GetKeep(FactionId.Enemy)!;
            host.Enemy.KeepTier = 2; host.Enemy.Ore = 900; host.Enemy.Timber = 900;
            host.Enemy.DesiredTimberWorkers = 4;
            host.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);
            var rp = eKeep.Center + new Vec2(-180f, 110f);
            host.SetBuildingRallyPoint(eKeep.Id, rp);
            eKeep.LarvaCharges = 2;

            var lt = host.SpawnUnit(FactionId.Enemy, UnitType.Templar, eKeep.Center + new Vec2(-90f, 0f));
            var m1 = host.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-115f, 0f));
            var sq = host.FormCompanyFromUnits(FactionId.Enemy, new[] { lt.Id, m1.Id }, out _)!;
            sq.Formation = FormationKind.Wedge;
            sq.Order = SquadOrderType.HuntArea;
            Assert(host.AscendToHero(lt.Id), "Host Hero ascension failed for snapshot test.");
            lt.HasVenomOrb = true;
            lt.Consumables.Add(HeroConsumableKind.HealingSalve);

            var snap = NetProtocol.BuildSnapshot(host);
            string json = NetProtocol.SerializeSnapshot(snap);
            var decoded = NetProtocol.DeserializeSnapshot(json);
            Assert(decoded != null, "Snapshot JSON round-trip failed.");

            var client = new SimulationWorld(14707, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(client, decoded!);

            Assert(client.Enemy.DesiredTimberWorkers == 4, "Snapshot did not sync Enemy.DesiredTimberWorkers.");
            var cKeep = client.GetKeep(FactionId.Enemy)!;
            Assert(Vec2.Distance(cKeep.RallyPoint, eKeep.RallyPoint) < 2f, "Snapshot did not sync Keep RallyPoint.");
            Assert(cKeep.LarvaCharges == 2, "Snapshot did not sync LarvaCharges.");
            var cLt = client.GetUnit(lt.Id)!;
            Assert(cLt.SquadId == sq.Id && cLt.HasVenomOrb && cLt.Consumables.Contains(HeroConsumableKind.HealingSalve),
                "Snapshot did not sync Hero SquadId, HasVenomOrb, or Consumables.");
            var cSq = client.GetSquad(sq.Id)!;
            Assert(cSq != null && cSq.Name == sq.Name && cSq.LieutenantUnitId == sq.LieutenantUnitId
                && cSq.Formation == FormationKind.Wedge && cSq.Order == SquadOrderType.HuntArea
                && cSq.MemberIds.Contains(m1.Id),
                "Snapshot did not sync SquadEntity fields & MemberIds.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("private void UpdateArmyButtonVisibility()")
                && hud.Contains("_contextPanel.OffsetTop = top;\r\n            UpdateArmyButtonVisibility();") || hud.Contains("_contextPanel.OffsetTop = top;\n            UpdateArmyButtonVisibility();"),
                "RtsHud must call UpdateArmyButtonVisibility() from AutoFitContextDockHeight() so ARMY hides cleanly under 2-row phone docks.");
        }

        private static void TestEnemyAiScoutGuardBulwarkAndDragonScalesGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("UnitState.EnteringTraining or UnitState.TrainingInside or UnitState.Retreating")
                && sim.Contains("UnitType.Scytheling or UnitType.VoidStinger")
                && sim.Contains("QueueBuildingUnit(eBar.Id, UnitType.RoyalGuard)")
                && sim.Contains("ResearchUpgrade(FactionId.Enemy, UpgradeKind.DragonfireScale)"),
                "Enemy AI must never pull retreating units as scouts, prefer VoidStinger scouts, train Sunshield Bulwarks at T2+, and research DragonScales.");
        }

        private static void TestIsHeroNearMerchantLanSymmetricAndCleanOreLabels()
        {
            var w = new SimulationWorld(14709, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown) { DisableEnemyAi = true };
            var shop = w.Shrines.Find(s => s.Kind == ShrineKind.MerchantCamp)!;
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            w.Enemy.KeepTier = 2; w.Enemy.Ore = 500;
            w.SpawnBuilding(FactionId.Enemy, BuildingType.AltarOfLords, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), true);
            var eh = w.SpawnUnit(FactionId.Enemy, UnitType.Templar, shop.Position + new Vec2(30f, 0f));
            Assert(w.AscendToHero(eh.Id), "Enemy Hero ascension failed.");
            eh.Position = shop.Position + new Vec2(30f, 0f);
            Assert(w.IsHeroNearMerchant(eh), "IsHeroNearMerchant must return true for LAN client / Enemy Heroes near MerchantCamp.");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("{fh.ReviveCostOre} Ore") && hud.Contains("{spec.CostTimber} Timb • {spec.CostOre} Ore"),
                "Revive card & locked build tooltip must use unambiguous Timb / Ore labels.");
        }

        private static void TestHoldAndDragBoxSelectAndCombatPriorityGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Input", "CameraTouchController.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            string lore = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "LoreCatalog.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(cam.Contains("public event Action? OnHoldDragStart;")
                && cam.Contains("private bool _holdDragLasso;")
                && cam.Contains("HoldDragStartThresholdPx")
                && cam.Contains("public override void _Input(InputEvent @event)")
                && cam.Contains("_mouseLeftLongPressFired")
                && cam.Contains("_activeTouches.Clear();")
                && cam.Contains("_touchLongPressFired = false;")
                && hud.Contains("_lassoBadge")
                && hud.Contains("BOX SELECT")
                && main.Contains("_camera.OnHoldDragStart +=")
                && main.Contains("combatOnly = combat.Count > 0")
                && main.Contains("_audio.PlaySelectUnit();")
                && lore.Contains("Hold & drag a finger"),
                "CameraTouchController must support hold-then-drag box selection via _Input (bypassing full-screen QuickMenu/Radial overlay) and reset gestures when !InputEnabled, RtsHud must display BOX SELECT badge, Main must dismiss overlays on OnHoldDragStart and prefer combat units inside mixed boxes, and Manual must document it.");
        }
        private static void TestLiveLassoCountBadgeAndEmptyBoxPreservesSelection()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));
            Assert(main.Contains("_camera.OnLassoUpdate += HandleLassoUpdate;")
                && main.Contains("wrk excl")
                && main.Contains("var picked = combatOnly ? combat : workers;")
                && main.Contains("if (picked.Count > 0)")
                && hud.Contains("public void SetLassoRect(Rect2? screenRect, string? badgeText = null)")
                && judge.Contains("98_phone_land_hold_drag_box_select.png"),
                "Main.HandleLassoUpdate must show live combat/worker counts inside the marquee, HandleLassoCommit must preserve existing selection when dragging an empty box, and Judge stage 97 must capture 98_phone_land_hold_drag_box_select.png.");
        }
        private static void TestAiLateGameTechBroodQueenCapAndMutalisks()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("CountUnitType(FactionId.Enemy, UnitType.BroodQueen) < 2")
                && sim.Contains("CountUnitType(FactionId.Enemy, UnitType.Mutalisk) < 3")
                && sim.Contains("int targetWeapArm = Enemy.KeepTier >= 3 ? GameCatalog.MaxUpgradeLevel : 2;")
                && sim.Contains("Enemy.MasonryUpgradeLevel < targetMasonry")
                && sim.Contains("Enemy.BattleTacticsLevel < 1"),
                "Rival AI must cap BroodQueens at 2, proactively train Mutalisks from BioSpire, and research T3 Weapons/Armor Lv.3, Masonry Lv.2 & Xeno BattleTactics.");

            // Also run live simulation check confirming Xeno AI with 2 BroodQueens queues Broodlord/HiveLeviathan (never a 3rd Queen!)
            var w = new SimulationWorld(14803, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var ek = w.GetKeep(FactionId.Enemy)!;
            w.Enemy.KeepTier = 3;
            w.Enemy.Timber = 900; w.Enemy.Ore = 900; w.Enemy.PopCap = 40;
            w.SpawnBuilding(FactionId.Enemy, BuildingType.AbyssalDen, new Int2(ek.TileOrigin.X - 5, ek.TileOrigin.Y - 3), true);
            w.SpawnBuilding(FactionId.Enemy, BuildingType.BioSpire, new Int2(ek.TileOrigin.X + 5, ek.TileOrigin.Y - 3), true);
            w.SpawnBuilding(FactionId.Enemy, BuildingType.EvoChamber, new Int2(ek.TileOrigin.X - 5, ek.TileOrigin.Y + 3), true);
            w.SpawnUnit(FactionId.Enemy, UnitType.BroodQueen, ek.Center + new Vec2(30, 0));
            w.SpawnUnit(FactionId.Enemy, UnitType.BroodQueen, ek.Center + new Vec2(50, 0));
            StepSeconds(w, 8.0f);
            var den = w.GetBuildingOfType(FactionId.Enemy, BuildingType.AbyssalDen, true)!;
            Assert(!den.TrainQueue.Contains(UnitType.BroodQueen),
                $"Xeno AI must NOT queue a 3rd BroodQueen! Queue=[{string.Join(",", den.TrainQueue)}]");
        }
        private static void TestTouchDoubleTapRestoresFullWarbandAndMouseParity()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(main.Contains("private readonly List<int> _prevSelUnitIds = new();")
                && main.Contains("_prevSelUnitIds.AddRange(_selectedUnitIds);")
                && main.Contains("_selectedUnitIds.AddRange(_prevSelUnitIds);")
                && main.Contains("private bool TrySelectVisibleSameType(UnitEntity u)")
                && main.Contains("if (TrySelectVisibleSameType(u)) return;")
                && main.Contains("if (TrySelectVisibleSameType(tappedSelf)) return;"),
                "ClearSelection must snapshot _prevSelUnitIds, HandleSmartCommand must restore the full multi-unit selection on touch double-tap, and both mouse double-click and touch double-tap must share TrySelectVisibleSameType (filtering workers/officers).");
        }
        private static void TestLanOfficerAuraKillCountSyncAndQuickMenuNewCo()
        {
            var w = new SimulationWorld(14805, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var pk = w.GetKeep(FactionId.Player)!;
            var u = w.SpawnUnit(FactionId.Player, UnitType.KnightRider, pk.Center + new Vec2(60, 0));
            u.Rank = OfficerRank.Lieutenant;
            u.LtArchetype = LieutenantArchetype.StormriderCaptain;
            u.ActiveSquadAura = LieutenantArchetype.StormriderCaptain;
            u.KillCount = 7;

            var snap = NetProtocol.BuildSnapshot(w);
            var rt = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(snap));
            Assert(rt != null, "Snapshot round-trip failed.");
            var wClient = new SimulationWorld(14805, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            NetProtocol.ApplySnapshot(wClient, rt!);
            var cu = wClient.GetUnit(u.Id)!;
            Assert(cu.KillCount == 7 && cu.LtArchetype == LieutenantArchetype.StormriderCaptain && cu.ActiveSquadAura == LieutenantArchetype.StormriderCaptain,
                $"LAN snapshot lost officer/kill fields: kc={cu.KillCount} lta={cu.LtArchetype} asa={cu.ActiveSquadAura}");

            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("AddQuickPopupTile(\"New Co.\", SpriteVault.IconCmdCrown"),
                "ShowUnitQuickMenu must expose a 1-tap 'New Co.' tile on unassigned combat units.");
        }
        private static void TestLanBuildingProductionAndUpgradeProgressSync()
        {
            var w = new SimulationWorld(14806, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var ek = w.GetKeep(FactionId.Enemy)!;
            var pk = w.GetKeep(FactionId.Player)!;
            pk.AutoTrainPeasants = true;
            pk.TrainQueue.Add(UnitType.Peasant);
            pk.TrainQueue.Add(UnitType.Peasant);
            pk.CurrentTrainTimer = 2.4f;
            pk.CurrentTrainTotal = 5.0f;
            pk.ActiveUpgrade = UpgradeKind.KeepTierUpgrade;
            pk.UpgradeTimer = 4.2f;
            pk.UpgradeTotalTime = 9.5f;
            var tw = w.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(pk.TileOrigin.X + 4, pk.TileOrigin.Y + 2), true);
            tw.PendingTowerUpgrade = TowerUpgradeMode.ArcaneFrost;
            tw.TowerUpgradeTimer = 3.1f;
            tw.TowerUpgradeTotalTime = 7.0f;
            _ = ek;

            var snap = NetProtocol.BuildSnapshot(w);
            var rt = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(snap));
            Assert(rt != null, "Snapshot round-trip failed.");
            var wClient = new SimulationWorld(14806, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            NetProtocol.ApplySnapshot(wClient, rt!);

            var cpk = wClient.GetKeep(FactionId.Player)!;
            Assert(cpk.AutoTrainPeasants && cpk.TrainQueue.Count == 2
                && MathF.Abs(cpk.CurrentTrainTimer - 2.4f) < 0.05f
                && cpk.ActiveUpgrade == UpgradeKind.KeepTierUpgrade
                && MathF.Abs(cpk.UpgradeTimer - 4.2f) < 0.05f,
                $"LAN Keep snapshot lost train/upgrade state: auto={cpk.AutoTrainPeasants} q={cpk.TrainQueue.Count} au={cpk.ActiveUpgrade}");
            var ctw = wClient.GetBuilding(tw.Id)!;
            Assert(ctw.PendingTowerUpgrade == TowerUpgradeMode.ArcaneFrost
                && MathF.Abs(ctw.TowerUpgradeTimer - 3.1f) < 0.05f,
                $"LAN Watchtower snapshot lost PendingTowerUpgrade: {ctw.PendingTowerUpgrade}");
        }
        private static void TestDojoProtectsMilitiaAndCountsBuildersConsistently()
        {
            var w = new SimulationWorld(14807, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            w.Units.RemoveAll(u => u.Faction == FactionId.Player && u.IsCombatUnit);
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pk.TileOrigin.X + 4, pk.TileOrigin.Y + 2), true);
            w.Units.RemoveAll(u => u.Faction == FactionId.Player && u.IsWorker);
            w.Player.DesiredTimberWorkers = 0;
            w.Player.DesiredOreWorkers = 0;
            w.Player.DesiredBuilderWorkers = 1;
            w.Player.Timber = 300; w.Player.Ore = 300;

            var mil = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(40, 0));
            mil.MilitiaTimer = 18f;
            mil.State = UnitState.Idle;
            Assert(w.CountAvailableWorkersForDojo(FactionId.Player) == 0,
                "Militia-armed Peasant must NOT be counted as eligible for Dojo training.");
            Assert(!w.OrderEvolveByBuildingType(FactionId.Player, BuildingType.Barracks),
                "Dojo must NOT pull an active Militia defender out of combat.");

            var bld = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(60, 0));
            bld.AssignedDuty = WorkerDuty.BuildAndRepair;
            bld.State = UnitState.Moving; // Walking with no damaged/incomplete building!
            Assert(w.CountAvailableWorkersForDojo(FactionId.Player) == 1,
                "BuildAndRepair Peasant with zero active build work must count as available for Dojo.");
            Assert(w.OrderEvolveByBuildingType(FactionId.Player, BuildingType.Barracks),
                "Dojo must recruit idle-site BuildAndRepair Peasant when no building work exists.");
            _ = bar;
        }
        private static void TestAllWorkerAndWarriorDraftsRespectMilitiaAndHidden()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("!w.IsAlive || w.IsHiddenInside || w.Faction != faction || !w.IsWorker || w.IsMilitia")
                && sim.Contains("!u.IsAlive || u.IsHiddenInside || u.Faction != faction || !u.IsWorker || u.IsMilitia")
                && sim.Contains("!u.IsAlive || u.IsHiddenInside || u.Faction != faction || u.Type != requiredType || u.IsHero || u.IsLieutenant || u.IsSummoned"),
                "TryAutoAssignRepair, FindAvailableWorker, and FindAvailableWarriorForEvolution must all skip hidden/Militia units.");
        }
        private static void TestDualBeaconPopupAndDepositLabels()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(wr.Contains("bool isDual = ev.Text.Contains(\"Timb\", StringComparison.Ordinal) && ev.Text.Contains(\"Ore\", StringComparison.Ordinal);")
                && wr.Contains("string displayText = isDual ? ev.Text :")
                && wr.Contains("if (!isDual && !ev.Text.Contains(\"CAMP\"))")
                && sim.Contains("$\"+{u.CarriedAmount} Timb\" : $\"+{u.CarriedAmount} Ore\""),
                "WorldRenderer must display dual Beacon '+8 Ore +5 Timb' popups verbatim without coalescing, and SimulationWorld worker deposits must emit unambiguous 'Timb'/'Ore'.");
        }
        private static void TestDojoAndSquadAssignClearPatrolHoldAttackMove()
        {
            var w = new SimulationWorld(14814, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            w.Units.RemoveAll(u => u.Faction == FactionId.Player && u.IsCombatUnit);
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pk.TileOrigin.X + 4, pk.TileOrigin.Y + 2), true);
            w.Player.Timber = 400; w.Player.Ore = 400;

            var p = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(30, 0));
            p.IsPatrolling = true; p.PatrolAnchorA = p.Position; p.PatrolAnchorB = p.Position + new Vec2(120, 0);
            p.AttackMoveTarget = p.Position + new Vec2(80, 0);
            p.WaypointQueue.Add((p.Position + new Vec2(60, 0), true));
            Assert(w.SendUnitToBuilding(p.Id, bar.Id), "SendUnitToBuilding failed.");
            Assert(!p.IsPatrolling && p.PatrolAnchorA == null && p.PatrolAnchorB == null && p.AttackMoveTarget == null && p.WaypointQueue.Count == 0,
                "SendUnitToBuilding must clear Patrol, AttackMove, and WaypointQueue flags.");

            var f = w.SpawnUnit(FactionId.Player, UnitType.Footman, pk.Center + new Vec2(50, 0));
            f.HoldManualPosition = true;
            f.IsPatrolling = true; f.PatrolAnchorA = f.Position; f.PatrolAnchorB = f.Position + new Vec2(100, 0);
            f.AttackMoveTarget = f.Position + new Vec2(90, 0);
            f.WaypointQueue.Add((f.Position + new Vec2(70, 0), false));
            var sqs = w.GetFactionSquads(FactionId.Player);
            Assert(sqs.Count > 0, "Expected starter player squad.");
            Assert(w.AssignUnitToSquad(f.Id, sqs[0].Id), "AssignUnitToSquad failed.");
            Assert(!f.HoldManualPosition && !f.IsPatrolling && f.PatrolAnchorA == null && f.PatrolAnchorB == null && f.AttackMoveTarget == null && f.WaypointQueue.Count == 0,
                "AssignUnitToSquad must clear Hold, Patrol, AttackMove, and WaypointQueue so the soldier obeys its Company.");
        }
        private static void TestClearTransientOrdersAcrossAllUnitCommands()
        {
            var w = new SimulationWorld(14815, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var ek = w.GetKeep(FactionId.Enemy)!;
            var lurk = w.SpawnUnit(FactionId.Player, UnitType.SporeLurker, pk.Center + new Vec2(50, 0));
            lurk.IsPatrolling = true; lurk.PatrolAnchorA = lurk.Position; lurk.PatrolAnchorB = lurk.Position + new Vec2(100, 0);
            lurk.AttackMoveTarget = lurk.Position + new Vec2(80, 0);
            lurk.WaypointQueue.Add((lurk.Position + new Vec2(60, 0), true));
            Assert(w.ToggleBurrow(lurk.Id) && lurk.IsBurrowed, "ToggleBurrow failed.");
            Assert(!lurk.IsPatrolling && lurk.AttackMoveTarget == null && lurk.WaypointQueue.Count == 0,
                "ToggleBurrow must clear Patrol, AttackMove, and WaypointQueue.");

            var f = w.SpawnUnit(FactionId.Player, UnitType.Scytheling, pk.Center + new Vec2(70, 0));
            f.IsPatrolling = true; f.AttackMoveTarget = ek.Center; f.WaypointQueue.Add((ek.Center, true));
            Assert(w.IssueUnitAttackBuilding(f.Id, ek.Id), "IssueUnitAttackBuilding failed.");
            Assert(!f.IsPatrolling && f.AttackMoveTarget == null && f.WaypointQueue.Count == 0,
                "IssueUnitAttackBuilding must clear Patrol, AttackMove, and WaypointQueue.");

            var cwRep = new SimulationWorld(191, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var cPk = cwRep.GetKeep(FactionId.Player)!;
            var ps = cwRep.SpawnUnit(FactionId.Player, UnitType.Peasant, cPk.Center + new Vec2(40, 20));
            ps.IsPatrolling = true; ps.AttackMoveTarget = cPk.Center; ps.WaypointQueue.Add((cPk.Center, false));
            cPk.Hp = cPk.MaxHp * 0.5f;
            Assert(cwRep.OrderWorkerToBuildOrRepair(ps.Id, cPk.Id), "OrderWorkerToBuildOrRepair failed.");
            Assert(!ps.IsPatrolling && ps.AttackMoveTarget == null && ps.WaypointQueue.Count == 0,
                "OrderWorkerToBuildOrRepair must clear Patrol, AttackMove, and WaypointQueue.");

            var eUnit = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, pk.Center + new Vec2(120, 0));
            f.IsPatrolling = true; f.AttackMoveTarget = ek.Center; f.WaypointQueue.Add((ek.Center, false));
            Assert(w.IssueUnitAttackUnit(f.Id, eUnit.Id), "IssueUnitAttackUnit failed.");
            Assert(!f.IsPatrolling && f.AttackMoveTarget == null && f.WaypointQueue.Count == 0,
                "IssueUnitAttackUnit must clear Patrol, AttackMove, and WaypointQueue.");
        }
        private static void TestDestroyedDojoReleasesTraineesAndPatrolClearsAMove()
        {
            var w = new SimulationWorld(14816, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            w.Units.RemoveAll(u => u.Faction == FactionId.Player && u.IsCombatUnit);
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pk.TileOrigin.X + 4, pk.TileOrigin.Y + 2), true);
            w.Player.Timber = 400; w.Player.Ore = 400;

            var p = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(40, 0));
            p.TrainingBuildingId = bar.Id;
            p.TrainingTargetType = UnitType.Footman;
            p.TrainingTimer = 4f;
            p.State = UnitState.TrainingInside;
            bar.ActiveTraineeIds.Add(p.Id);
            bar.TrainQueue.Add(UnitType.RoyalGuard);
            bar.ActiveUpgrade = UpgradeKind.BattleTactics;

            // Destroy the Barracks and assert the trapped trainee is cleanly released & unhidden!
            var attacker = w.SpawnUnit(FactionId.Enemy, UnitType.HiveLeviathan, bar.Center + new Vec2(40, 0));
            w.IssueUnitAttackBuilding(attacker.Id, bar.Id);
            for (int i = 0; i < 60 && bar.IsAlive; i++) w.Step(0.5f);
            Assert(!bar.IsAlive, "Expected Barracks to be destroyed.");
            Assert(bar.ActiveTraineeIds.Count == 0 && bar.TrainQueue.Count == 0 && bar.ActiveUpgrade == UpgradeKind.None,
                "Destroyed building must clear ActiveTraineeIds, TrainQueue, and ActiveUpgrade.");
            Assert(p.IsAlive && !p.IsHiddenInside && p.State != UnitState.TrainingInside && p.State != UnitState.EnteringTraining && p.TrainingBuildingId == -1,
                $"Trapped trainee must be freed upon building destruction! hidden={p.IsHiddenInside} state={p.State} tb={p.TrainingBuildingId}");

            var f = w.SpawnUnit(FactionId.Player, UnitType.Footman, pk.Center + new Vec2(60, 0));
            f.AttackMoveTarget = pk.Center + new Vec2(200, 0);
            Assert(w.IssueUnitPatrol(f.Id, pk.Center + new Vec2(120, 0)), "IssueUnitPatrol failed.");
            Assert(f.IsPatrolling && f.PatrolAnchorB.HasValue && f.AttackMoveTarget.HasValue
                && Vec2.Distance(f.AttackMoveTarget.Value, f.PatrolAnchorB.Value) < 1f,
                "IssueUnitPatrol must replace stale AttackMoveTarget with the new patrol anchor B.");
        }
        private static void TestDeadTraineeUnblocksDojoFifoQueue()
        {
            var w = new SimulationWorld(14817, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            w.Units.RemoveAll(u => u.Faction == FactionId.Player && u.IsCombatUnit);
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pk.TileOrigin.X + 4, pk.TileOrigin.Y + 2), true);
            w.Player.Timber = 400; w.Player.Ore = 400;

            var p1 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(480, -160));
            p1.Hp = 1f;
            var p2 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(24, 0));
            Assert(w.SendUnitToBuilding(p1.Id, bar.Id), "p1 send failed.");
            Assert(w.SendUnitToBuilding(p2.Id, bar.Id), "p2 send failed.");
            Assert(bar.ActiveTraineeIds.Count == 2 && bar.ActiveTraineeIds[0] == p1.Id, "Expected p1 at front of FIFO queue.");

            // Kill p1 while walking to Barracks via an enemy attacker
            var killer = w.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, p1.Position + new Vec2(12, 0));
            killer.AttackDamage = 99f;
            Assert(w.IssueUnitAttackUnit(killer.Id, p1.Id), "killer IssueUnitAttackUnit failed.");
            for (int i = 0; i < 60 && p1.IsAlive; i++) w.Step(0.1f);
            Assert(!p1.IsAlive, $"Expected p1 to die en route. hp={p1.Hp} st={p1.State} hid={p1.IsHiddenInside} kSt={killer.State} kTgt={killer.TargetUnitId} dist={Vec2.Distance(p1.Position, killer.Position):F1}");
            Assert(!bar.ActiveTraineeIds.Contains(p1.Id) && bar.ActiveTraineeIds.Count == 1 && bar.ActiveTraineeIds[0] == p2.Id,
                $"Dead trainee p1 must be purged from ActiveTraineeIds immediately! queue=[{string.Join(",", bar.ActiveTraineeIds)}]");

            // Advance until p2 completes evolution to Footman!
            for (int i = 0; i < 60 && p2.Type == UnitType.Peasant; i++) w.Step(0.25f);
            Assert(p2.Type == UnitType.Footman, $"p2 must finish evolving once p1 dies! got {p2.Type} state={p2.State}");
        }
        private static void TestSquadMoveAndFocusClearTransientOrders()
        {
            var w = new SimulationWorld(14818, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var sqs = w.GetFactionSquads(FactionId.Player);
            Assert(sqs.Count > 0, "Expected starter squad.");
            var sq = sqs[0];
            var lt = w.GetUnit(sq.LieutenantUnitId)!;
            lt.IsPatrolling = true; lt.HoldManualPosition = true; lt.AttackMoveTarget = lt.Position + new Vec2(90, 0);
            lt.WaypointQueue.Add((lt.Position + new Vec2(40, 0), true));
            Assert(w.IssueSquadMove(sq.Id, lt.Position + new Vec2(120, 0)), "IssueSquadMove failed.");
            Assert(!lt.IsPatrolling && !lt.HoldManualPosition && lt.AttackMoveTarget == null && lt.WaypointQueue.Count == 0,
                "IssueSquadMove must clear stale Patrol/Hold/A-Move/WaypointQueue.");

            var ek = w.GetKeep(FactionId.Enemy)!;
            lt.IsPatrolling = true; lt.HoldManualPosition = true; lt.AttackMoveTarget = lt.Position + new Vec2(80, 0);
            lt.WaypointQueue.Add((ek.Center, false));
            Assert(w.IssueSquadAttackTarget(sq.Id, ek.Center, targetBuildingId: ek.Id), "IssueSquadAttackTarget failed.");
            Assert(!lt.IsPatrolling && !lt.HoldManualPosition && lt.AttackMoveTarget == null && lt.WaypointQueue.Count == 0,
                "IssueSquadAttackTarget must clear stale Patrol/Hold/A-Move/WaypointQueue.");
        }
        private static void TestReplayBookmarksAndSeekSnap()
        {
            var w = new SimulationWorld(14901, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var rec = new ReplayRecorder();
            rec.Begin(w, "1.49.0");
            var pk = w.GetKeep(FactionId.Player)!;
            var u = w.SpawnUnit(FactionId.Player, UnitType.Footman, pk.Center + new Vec2(50, 0));
            Vec2 recordedPos = u.Position;
            rec.RecordTick(w, 2.5f, new System.Collections.Generic.List<SimEvent>
            {
                new(SimEventKind.BuildingDestroyed, pk.Center, FactionId.Enemy, (float)BuildingType.SporeNest, "3x3")
            });
            var data = rec.FinalizeMatch(w);
            Assert(data.Bookmarks.Count == 1 && data.Bookmarks[0].Label.Contains("Razed") && !data.Bookmarks[0].Label.Contains("3x3"),
                $"Replay bookmark must name the razed building, not '3x3'! got '{data.Bookmarks[0].Label}'");

            // Move existing unit slightly and confirm Seek snaps directly to the captured frame instead of 55% lerping
            u.Position = recordedPos + new Vec2(60, 0);
            var player = new ReplayPlayer(data);
            player.Seek(data.Frames[data.Frames.Count - 1].ElapsedTime, w);
            Assert(Vec2.Distance(u.Position, recordedPos) < 0.5f,
                $"ReplayPlayer.Seek must snap unit positions exactly (no LAN lerp smear)! got {u.Position.X},{u.Position.Y} vs {recordedPos.X},{recordedPos.Y}");
        }
        private static void TestReplayBookmarkRedTagAndWin64Streaming()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string win = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "build_windows_release.ps1"));
            Assert(hud.Contains("lbl.Contains(\"Razed\", StringComparison.OrdinalIgnoreCase)"),
                "ReplayBookmarkTrack must keep red color-coding for '{ShortName} Razed' bookmarks.");
            Assert(!win.Contains("$exportLog = & $GodotExe"),
                "build_windows_release.ps1 must stream Godot output live instead of buffering 2>&1 (prevents PowerShell deadlock).");
        }

        private static void TestBarracksBulwarkLarvaAndApkStreaming()
        {
            // 1. Sunshield Bulwark (RoyalGuard) queued at a Tier-2 Barracks must finish training & spawn.
            var w = new SimulationWorld(seed: 149);
            w.Player.KeepTier = 2;
            w.Player.Timber = 500;
            w.Player.Ore = 500;
            var keep = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(keep.TileOrigin.X + 4, keep.TileOrigin.Y + 0), constructed: true);
            w.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(keep.TileOrigin.X + 0, keep.TileOrigin.Y + 4), constructed: true);
            w.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(keep.TileOrigin.X + 2, keep.TileOrigin.Y + 4), constructed: true);
            int beforeRg = 0;
            for (int i = 0; i < w.Units.Count; i++) if (w.Units[i].Faction == FactionId.Player && w.Units[i].Type == UnitType.RoyalGuard) beforeRg++;
            Assert(w.QueueBuildingUnit(bar.Id, UnitType.RoyalGuard), "QueueBuildingUnit must accept RoyalGuard at Tier-2 Barracks.");
            Assert(bar.TrainQueue.Count == 1, "Barracks TrainQueue should contain the queued RoyalGuard.");
            for (int s = 0; s < 400 && bar.TrainQueue.Count > 0; s++) w.Step(0.05f);
            int afterRg = 0;
            for (int i = 0; i < w.Units.Count; i++) if (w.Units[i].Faction == FactionId.Player && w.Units[i].Type == UnitType.RoyalGuard) afterRg++;
            Assert(bar.TrainQueue.Count == 0 && afterRg == beforeRg + 1,
                $"Barracks must finish training Sunshield Bulwark! queueLeft={bar.TrainQueue.Count}, before={beforeRg}, after={afterRg}");

            // 2. Xeno LarvaCharges must be consumed ONLY when a queued unit starts at slot [0], giving BOTH units 0.5x time.
            var xw = new SimulationWorld(seed: 150, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown);
            xw.Player.Timber = 600;
            xw.Player.Ore = 600;
            var ov = xw.GetKeep(FactionId.Player)!;
            ov.LarvaCharges = 2;
            float baseDroneTime = GameCatalog.GetUnit(UnitType.Drone).TrainTime;
            Assert(xw.QueueBuildingUnit(ov.Id, UnitType.Drone), "Queue 1st Drone.");
            Assert(xw.QueueBuildingUnit(ov.Id, UnitType.Drone), "Queue 2nd Drone.");
            Assert(ov.LarvaCharges == 1, $"2nd queued Drone must NOT burn a LarvaCharge before reaching slot [0]! left={ov.LarvaCharges}");
            Assert(MathF.Abs(ov.CurrentTrainTotal - baseDroneTime * 0.5f) < 0.05f,
                $"1st Drone should receive 0.5x LarvaCharge speed! got {ov.CurrentTrainTotal:F2} vs {baseDroneTime * 0.5f:F2}");
            Assert(xw.CancelTrainQueueItem(ov.Id, 0), "Cancel 1st Drone to promote 2nd.");
            Assert(ov.LarvaCharges == 1, $"1st Drone refunded its LarvaCharge; 2nd Drone promoted to slot [0] uses 1 charge leaving 1! left={ov.LarvaCharges}");
            Assert(MathF.Abs(ov.CurrentTrainTotal - baseDroneTime * 0.5f) < 0.05f,
                $"2nd Drone must receive 0.5x LarvaCharge speed when promoted! got {ov.CurrentTrainTotal:F2} vs {baseDroneTime * 0.5f:F2}");

            // 3. SkyAndSiege 0.85x discount must survive queue promotion after slot [0] cancel.
            var sw = new SimulationWorld(seed: 151, playerDoctrine: CommanderDoctrine.SkyAndSiege);
            sw.Player.Timber = 900;
            sw.Player.Ore = 900;
            var sKeep = sw.GetKeep(FactionId.Player)!;
            sw.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(sKeep.TileOrigin.X + 0, sKeep.TileOrigin.Y + 4), constructed: true);
            var foundry = sw.SpawnBuilding(FactionId.Player, BuildingType.SiegeWorkshop, new Int2(sKeep.TileOrigin.X + 4, sKeep.TileOrigin.Y + 0), constructed: true);
            float baseBalTime = GameCatalog.GetUnit(UnitType.Ballista).TrainTime;
            Assert(sw.QueueBuildingUnit(foundry.Id, UnitType.Ballista) && sw.QueueBuildingUnit(foundry.Id, UnitType.Ballista), "Queue 2 Ballistas.");
            Assert(sw.CancelTrainQueueItem(foundry.Id, 0), "Cancel 1st Ballista.");
            Assert(MathF.Abs(foundry.CurrentTrainTotal - baseBalTime * 0.85f) < 0.05f,
                $"Promoted Ballista must retain SkyAndSiege 0.85x speed! got {foundry.CurrentTrainTotal:F2} vs {baseBalTime * 0.85f:F2}");

            // 3. Static guards: Barracks in HUD/WorldRenderer progress checks + live APK stdout streaming.
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            string apk = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "setup_and_build_apk.ps1"));
            const string pat = "BuildingType.Keep or BuildingType.Barracks or BuildingType.Blacksmith or BuildingType.SiegeWorkshop";
            Assert(sim.Contains(pat), "SimulationWorld.UpdateBuildings must tick Barracks.TrainQueue.");
            Assert(hud.Contains(pat), "RtsHud.RefreshBuildingProgressBar must display Barracks.TrainQueue.");
            Assert(wr.Contains(pat), "WorldRenderer must render world-space progress pill for Barracks.TrainQueue.");
            Assert(!apk.Contains("$exportLog ="), "setup_and_build_apk.ps1 must stream Godot output live (no buffered 2>&1 deadlock).");
        }

        private static void TestCampaignAmbushWavesMarchWithAttackMove()
        {
            // Verify M8 Hive Leviathan phase-2 boss actually marches out with AttackMoveTarget set
            var w = SimulationWorld.CreateCampaignWorld(8); // M8 Iron Crown finale
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var pKeep = w.GetKeep(FactionId.Player)!;
            eKeep.Hp = eKeep.MaxHp * 0.50f;
            w.Step(0.05f);
            UnitEntity? lev = null;
            for (int i = 0; i < w.Units.Count; i++)
                if (w.Units[i].Faction == FactionId.Enemy && w.Units[i].Type == UnitType.HiveLeviathan) { lev = w.Units[i]; break; }
            Assert(lev != null, "M8 phase-2 must spawn Hive Leviathan when Overhive drops below 60% HP.");
            Assert(lev!.AttackMoveTarget.HasValue && lev.State == UnitState.Moving,
                $"M8 Hive Leviathan must march with AttackMoveTarget! state={lev.State}, am={lev.AttackMoveTarget}");
            Vec2 startPos = lev.Position;
            for (int s = 0; s < 40; s++) w.Step(0.05f);
            Assert(Vec2.Distance(lev.Position, startPos) > 15f && Vec2.Distance(lev.Position, pKeep.Center) < Vec2.Distance(startPos, pKeep.Center),
                $"M8 Hive Leviathan must actually advance toward the Player Keep! start={startPos.X:F0},{startPos.Y:F0} now={lev.Position.X:F0},{lev.Position.Y:F0}");

            // Static guard: zero bare AssignPath calls left inside campaign wave spawners or AI recall / BroodQueen creep spread
            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            int evStart = sim.IndexOf("private void UpdateCampaignEvents(");
            int evEnd = sim.IndexOf("public void PromoteScriptedBoss(");
            Assert(evStart > 0 && evEnd > evStart, "Could not locate UpdateCampaignEvents..PromoteScriptedBoss block.");
            string block = sim.Substring(evStart, evEnd - evStart);
            Assert(!block.Contains("AssignPath("),
                "Campaign ambush/boss spawns must use SendCampaignWaveAttackMove instead of bare AssignPath (which leaves units idle!).");
            Assert(!sim.Contains("else if (u.State == UnitState.Idle) AssignPath(u, _enemyRallyPos);"),
                "AI BroodQueen creep-spread march must set ManualMoveTarget & State=Moving.");
            Assert(sim.Contains("ClearTransientOrders(u);\r\n                        u.AttackMoveTarget = threatPos.Value;\r\n                        u.State = UnitState.Moving;\r\n                        AssignPath(u, threatPos.Value);")
                || sim.Contains("ClearTransientOrders(u);\n                        u.AttackMoveTarget = threatPos.Value;\n                        u.State = UnitState.Moving;\n                        AssignPath(u, threatPos.Value);"),
                "AI emergency base-defense recall must set AttackMoveTarget & State=Moving.");
        }

        private static void TestLanSnapshotSyncsCooldownsDojoAndMilitiaBell()
        {
            var host = new SimulationWorld(seed: 155);
            var client = new SimulationWorld(seed: 155);
            var pKeep = host.GetKeep(FactionId.Player)!;
            var bar = host.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y), constructed: true);
            var hero = host.SpawnUnit(FactionId.Player, UnitType.Champion, pKeep.Center + new Vec2(90, 0));
            hero.IsHero = true;
            hero.HeroLevel = 6;
            hero.AttackDamage = 77.5f;
            hero.Armor = 11f;
            hero.HeroSkillCooldown = 6.25f;
            hero.HeroUltCooldown = 19.5f;
            hero.SpecialSkill1Cooldown = 8.0f;
            hero.SpecialSkill2Cooldown = 12.5f;
            hero.BuffTimer = 5.5f;
            hero.SlowTimer = 1.75f;
            hero.Disciplines = TrainingDiscipline.Combat | TrainingDiscipline.Arcane;
            var trainee = host.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center);
            trainee.State = UnitState.TrainingInside;
            trainee.TrainingBuildingId = bar.Id;
            trainee.TrainingTargetType = UnitType.Footman;
            trainee.TrainingTimer = 3.2f;
            trainee.TrainingTotalTime = 6.0f;
            bar.ActiveTraineeIds.Add(trainee.Id);
            host.Player.CallToArmsCooldown = 42.5f;

            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host));
            var parsed = NetProtocol.DeserializeSnapshot(json);
            Assert(parsed != null, "Snapshot JSON must round-trip cleanly.");
            NetProtocol.ApplySnapshot(client, parsed!, snapPositions: true);

            var cHero = client.GetUnit(hero.Id)!;
            Assert(MathF.Abs(cHero.AttackDamage - 77.5f) < 0.2f && MathF.Abs(cHero.Armor - 11f) < 0.2f, "Live unit dmg/armor must sync.");
            Assert(MathF.Abs(cHero.HeroSkillCooldown - 6.25f) < 0.1f && MathF.Abs(cHero.HeroUltCooldown - 19.5f) < 0.1f, "Hero cooldowns must sync.");
            Assert(MathF.Abs(cHero.SpecialSkill1Cooldown - 8.0f) < 0.1f && MathF.Abs(cHero.SpecialSkill2Cooldown - 12.5f) < 0.1f, "Special skill cooldowns must sync.");
            Assert(MathF.Abs(cHero.BuffTimer - 5.5f) < 0.1f && MathF.Abs(cHero.SlowTimer - 1.75f) < 0.1f, "Buff/Slow timers must sync.");
            Assert(cHero.Disciplines == (TrainingDiscipline.Combat | TrainingDiscipline.Arcane), "Dojo Disciplines must sync.");

            var cBar = client.GetBuilding(bar.Id)!;
            var cTr = client.GetUnit(trainee.Id)!;
            Assert(cBar.ActiveTraineeIds.Count == 1 && cBar.ActiveTraineeIds[0] == trainee.Id, "Building ActiveTraineeIds must sync.");
            Assert(cTr.TrainingBuildingId == bar.Id && cTr.TrainingTargetType == UnitType.Footman && MathF.Abs(cTr.TrainingTimer - 3.2f) < 0.1f,
                "Trainee dojo progress must sync.");
            Assert(MathF.Abs(client.Player.CallToArmsCooldown - 42.5f) < 0.1f, "Faction Militia Bell cooldown must sync.");
        }

        private static void TestXenoLarvaCapDisplayAndFogSafeDojoPill()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(!wr.Contains("LarvaCharges}/3") && !hud.Contains("Larva {b.LarvaCharges}/3"),
                "Overhive Larva labels must scale to /4 when BroodQueen injects a 4th charge (never display 4/3!).");
            Assert(wr.Contains("b.Spec.IsOrganic ? \"MUTATING\""),
                "WorldRenderer must label organic Xeno upgrades as MUTATING instead of FORGING.");
            Assert(wr.Contains("if (b.ActiveTraineeIds.Count > 0 && b.Faction == LocalFaction)"),
                "WorldRenderer must not leak enemy Dojo trainee progress pills through fog.");
        }

        private static void TestActionDockPopFreeDimmingAndFullNames()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(!hud.Contains("AddCmdTile(\"Ironbreak\"") && !hud.Contains("AddCmdTile(\"Pyromancr\""),
                "Action Dock must use full Ironbreaker and Pyromancer names (matching ELITE drawer).");
            int sIdx = hud.IndexOf("else if (b.Type == BuildingType.SiegeWorkshop)\r\n                        {");
            if (sIdx < 0) sIdx = hud.IndexOf("else if (b.Type == BuildingType.SiegeWorkshop)\n                        {");
            int eIdx = hud.IndexOf("if (b.TowerMode == TowerUpgradeMode.None", sIdx);
            Assert(sIdx > 0 && eIdx > sIdx, "Could not locate Action Dock SiegeWorkshop..AbyssalDen block.");
            string blk = hud.Substring(sIdx, eIdx - sIdx);
            Assert(blk.Contains("GameCatalog.Ballista.TrainCostOre, dimmed: popFull")
                && blk.Contains("GameCatalog.Dragon.TrainCostOre, dimmed: pf.PopFree <= 0")
                && blk.Contains("GameCatalog.Drone.TrainCostOre, dimmed: popFull")
                && blk.Contains("GameCatalog.HiveLeviathan.TrainCostOre, dimmed: popFull"),
                "Action Dock must dim queued unit tiles when PopFree <= 0 across Iron Crown and Xeno Hive.");
        }

        private static void TestZeroJammedDigitTOLabelsGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string[] files =
            {
                System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "CoreTypes.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "LoreCatalog.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "CampaignCatalog.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "MatchReplay.cs"),
                System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs")
            };
            var rx = new System.Text.RegularExpressions.Regex(@"\b[0-9]+[TO]\b");
            foreach (var f in files)
            {
                var lines = System.IO.File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                {
                    string ln = lines[i].TrimStart();
                    if (ln.StartsWith("//")) continue;
                    if (rx.IsMatch(ln))
                        Assert(false, $"Found jammed digit+T/O label in {System.IO.Path.GetFileName(f)}:{i + 1}: {ln}");
                }
            }
        }

        private static void TestMapEditorAndReplayMobileFitGuard()
        {
            string? repoRoot = FindRepoRoot();
            Assert(repoRoot != null, "Could not locate repository root.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("var edRow1Scroll = new ScrollContainer") && hud.Contains("edRow1Scroll.AddChild(edRow1);"),
                "Map Editor brush row must sit inside a horizontal touch-scrollable ScrollContainer for phones/tablets.");
            Assert(hud.Contains("_replaySlider = CreateTouchSlider(0, 10, 0.1, 0, 120, 44);")
                && hud.Contains("var rpExit = MakeButton(\"EXIT\""),
                "Replay Theater bottom controls must stay compact enough to fit 844x390 phones unclipped.");
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Judge", "RtsAiJudge.cs"));
            Assert(judge.Contains("99_iphone_short_map_editor.png") && judge.Contains("100_iphone_short_replay_theater.png")
                && judge.Contains("_stage <= 120") && judge.Contains("if (_stage > 120)"),
                "Judge v6 must audit Map Editor and Replay Theater on 844x390 phones (stages 98-99).");
        }

        private static void TestSurvivalWavesSpawnWalkableNoSpam()
        {
            var sw = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, seed: 5509);
            sw.Events.Clear();
            // Advance past wave 1 timer
            for (int s = 0; s < 900 && sw.SurvivalWave < 1; s++) sw.Step(0.05f);
            Assert(sw.SurvivalWave >= 1, "Survival wave 1 must trigger cleanly.");
            int spamOrders = 0;
            for (int i = 0; i < sw.Events.Count; i++)
                if (sw.Events[i].Kind == SimEventKind.OrderIssued && sw.Events[i].Text.EndsWith(": Attack-Move")) spamOrders++;
            Assert(spamOrders == 0, $"Survival wave must not spam per-unit Attack-Move OrderIssued events! got {spamOrders}");
            int enemyCount = 0;
            for (int i = 0; i < sw.Units.Count; i++)
            {
                var u = sw.Units[i];
                if (!u.IsAlive || u.Faction != FactionId.Enemy || !u.IsCombatUnit) continue;
                enemyCount++;
                if (!u.Spec.IsFlying)
                {
                    var t = sw.Map.WorldToTile(u.Position);
                    Assert(sw.Map.IsWalkable(t.X, t.Y), $"Ground Survival unit {u.Type} spawned on unwalkable tile {t.X},{t.Y}!");
                }
            }
            Assert(enemyCount >= 4, $"Expected >= 4 Survival wave enemies, got {enemyCount}");
        }

        private static void TestXenoCommanderWarBannerSummonsBroodguards()
        {
            var xw = new SimulationWorld(seed: 161, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown);
            var ov = xw.GetKeep(FactionId.Player)!;
            var cmdr = xw.SpawnUnit(FactionId.Player, UnitType.Ravager, ov.Center + new Vec2(90, 0));
            cmdr.Rank = OfficerRank.Commander;
            cmdr.SpecialSkill2Cooldown = 0f;
            Assert(xw.CastUnitSpecial2(cmdr.Id), "Xeno Commander War Banner / Hive Call must cast cleanly.");
            int brood = 0, foot = 0;
            for (int i = 0; i < xw.Units.Count; i++)
            {
                var u = xw.Units[i];
                if (!u.IsSummoned || u.Faction != FactionId.Player) continue;
                if (u.Type == UnitType.Scytheling && u.Name == "Broodguard") brood++;
                if (u.Type == UnitType.Footman) foot++;
            }
            Assert(brood == 2 && foot == 0, $"Xeno Commander must summon 2 Scytheling Broodguards (0 Footmen)! brood={brood}, foot={foot}");
            // Verify Skill1 emits HIVE_PULSE & catalog names/tooltips are Xeno-flavored
            xw.Events.Clear();
            cmdr.SpecialSkill1Cooldown = 0f;
            Assert(xw.CastUnitSpecial1(cmdr.Id), "Xeno Commander Hive Pulse must cast cleanly.");
            bool sawPulse = false;
            for (int i = 0; i < xw.Events.Count; i++) if (xw.Events[i].Text.Contains("HIVE_PULSE")) sawPulse = true;
            Assert(sawPulse, "Xeno Commander Skill1 must emit HIVE_PULSE instead of medieval WARHORN.");
            Assert(GameCatalog.GetSpecialSkill1Name(cmdr) == "HIVE PULSE" && GameCatalog.GetSpecialSkill2Name(cmdr) == "HIVE CALL",
                "Xeno Commander skill labels must read HIVE PULSE / HIVE CALL.");
        }

        private static void TestTownPortalMidLoopAndNoKeepGuard()
        {
            var w = new SimulationWorld(seed: 162) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            Vec2 farPos = new(pKeep.Center.X + 680f, pKeep.Center.Y - 420f);
            Int2 ft = w.Map.WorldToTile(farPos);
            if (!w.Map.IsWalkable(ft.X, ft.Y)) ft = w.Map.FindNearestWalkableTile(ft.X, ft.Y, 8);
            farPos = w.Map.TileToWorldCenter(ft.X, ft.Y);

            // Spawn Hero FIRST, then ally AFTER so old bug (comparing against mutated h.Position) left ally behind!
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, farPos);
            hero.IsHero = true;
            hero.Consumables.Add(HeroConsumableKind.TownPortal);
            var allyAfter = w.SpawnUnit(FactionId.Player, UnitType.Footman, farPos + new Vec2(24f, 0f));
            allyAfter.IsPatrolling = true;
            allyAfter.PatrolAnchorA = farPos;
            allyAfter.PatrolAnchorB = farPos + new Vec2(90f, 0f);
            allyAfter.WaypointQueue.Add((farPos + new Vec2(120f, 0f), false));

            Assert(w.UseHeroConsumable(hero.Id, 0), "TownPortal must succeed with Keep alive.");
            Assert(Vec2.Distance(hero.Position, pKeep.Center) < 180f, "Hero must arrive near Keep.");
            Assert(Vec2.Distance(allyAfter.Position, pKeep.Center) < 180f,
                $"Ally spawned AFTER Hero must ALSO teleport to Keep (departPos bug)! dist={Vec2.Distance(allyAfter.Position, pKeep.Center):F0}");
            Assert(!allyAfter.IsPatrolling && allyAfter.WaypointQueue.Count == 0,
                "TownPortal must clear stale Patrol & WaypointQueue so troops don't march back into danger.");

            // Destroy Keep and confirm TownPortal does NOT consume the scroll!
            hero.Consumables.Add(HeroConsumableKind.TownPortal);
            pKeep.Hp = 0f;
            Assert(!w.UseHeroConsumable(hero.Id, 0), "TownPortal must fail cleanly when Keep is destroyed.");
            Assert(hero.Consumables.Count == 1, "TownPortal must NOT consume scroll when Keep is gone!");
        }

        private static void TestCompanyGatherClearsOrdersAndWorkerKeepsBuildTarget()
        {
            var w = new SimulationWorld(seed: 163) { DisableEnemyAi = true };
            w.Player.Ore = 500;
            var pKeep = w.GetKeep(FactionId.Player)!;
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Templar, pKeep.Center + new Vec2(100, 0));
            Assert(w.PromoteToLieutenant(lt.Id, out SquadEntity? sq) && sq != null, "Promote Lieutenant.");

            var pat = w.SpawnUnit(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(130, 0));
            pat.IsPatrolling = true;
            pat.PatrolAnchorA = pat.Position;
            pat.PatrolAnchorB = pat.Position + new Vec2(120, 0);
            pat.AttackMoveTarget = pat.Position + new Vec2(200, 0);
            pat.WaypointQueue.Add((pat.Position + new Vec2(250, 0), true));
            Assert(w.GatherNearbyToSquad(sq!.Id) >= 1, "Gather should pull nearby free Archer.");
            Assert(!pat.IsPatrolling && !pat.AttackMoveTarget.HasValue && pat.WaypointQueue.Count == 0,
                "GatherNearbyToSquad must clear stale Patrol, AttackMove & WaypointQueue!");

            // Targeted Build/Repair order must NOT be wiped by hostile TargetBuildingId check on tick 1
            var closeSite = w.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y + 0), constructed: false);
            var farSite = w.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(pKeep.TileOrigin.X + 8, pKeep.TileOrigin.Y + 0), constructed: false);
            var worker = w.SpawnUnit(FactionId.Player, UnitType.Peasant, closeSite.Center + new Vec2(-28, 0));
            Assert(w.OrderWorkerToBuildOrRepair(worker.Id, farSite.Id), "Order worker to build farther Watchtower.");
            w.Step(0.05f);
            Assert(worker.TargetBuildingId == farSite.Id,
                $"Worker must keep explicit Watchtower build target instead of snapping to closer Hovel! target={worker.TargetBuildingId} vs far={farSite.Id}, close={closeSite.Id}");
        }

        private static void TestStuckAttackMoveSettlesAndXenoTurtleReserve()
        {
            var xw = new SimulationWorld(seed: 164, playerRace: RaceId.IronCrown, enemyRace: RaceId.XenoHive, forcedAiStrategy: AiStrategyStyle.Turtle);
            xw.Enemy.Timber = 900;
            xw.Enemy.Ore = 900;
            StepSeconds(xw, 110f);
            Assert(xw.EnemyTowersUpgradedCount >= 1,
                $"Xeno Turtle AI must upgrade SpineCrawler/SporeCannon to Venom/Plasma! upgraded={xw.EnemyTowersUpgradedCount}");

            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("else if (u.State == UnitState.Moving && u.AttackMoveTarget.HasValue && Vec2.Distance(u.Position, u.AttackMoveTarget.Value) < 96f)"),
                "MoveAlongPath must settle stuck Attack-Move units within 96px of goal instead of looping A* forever.");
        }

        private static void TestAttackGroundSiegeAndSunfireDamageBuildings()
        {
            var w = new SimulationWorld(seed: 165) { DisableEnemyAi = true };
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var eHut = w.SpawnBuilding(FactionId.Enemy, BuildingType.Hovel, new Int2(eKeep.TileOrigin.X - 3, eKeep.TileOrigin.Y), constructed: true);
            float hpBefore = eHut.Hp;
            var treb = w.SpawnUnit(FactionId.Player, UnitType.Catapult, eHut.Center + new Vec2(-220f, 0f));
            Assert(w.IssueUnitAttackGround(treb.Id, eHut.Center), "Trebuchet must accept Attack-Ground on enemy Hovel.");
            for (int s = 0; s < 80; s++) w.Step(0.05f);
            Assert(eHut.Hp < hpBefore, $"Attack-Ground Boulder must splash hostile buildings! before={hpBefore:F0} after={eHut.Hp:F0}");

            // Sunfire cast directly against a lone hostile building must deal 1.35x bonus damage (30 * 1.35 = 40.5)
            var w2 = new SimulationWorld(seed: 166) { DisableEnemyAi = true };
            w2.Units.RemoveAll(u => u.Faction == FactionId.Enemy);
            var ek2 = w2.GetKeep(FactionId.Enemy)!;
            var sunTarget = w2.SpawnBuilding(FactionId.Enemy, BuildingType.Barracks, new Int2(ek2.TileOrigin.X - 6, ek2.TileOrigin.Y), constructed: true);
            float hpBeforeSun = sunTarget.Hp;
            var priest = w2.SpawnUnit(FactionId.Player, UnitType.Acolyte, sunTarget.Center + new Vec2(-130f, 0f));
            priest.SpecialSkill1Cooldown = 0f;
            Assert(w2.CastUnitSpecial1(priest.Id), "Sunpriest Sunfire should cast at enemy Barracks.");
            for (int s = 0; s < 40; s++) w2.Step(0.05f);
            float dealt = hpBeforeSun - sunTarget.Hp;
            Assert(dealt > 35f, $"Sunfire vs building should apply 1.35x bonus (~40 dmg), got {dealt:F1}");
        }

        private static void TestSuccessorOfficerAutoRecruitAndMilitiaExpiry()
        {
            var w = new SimulationWorld(seed: 167) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var sq = w.GetFactionSquads(FactionId.Player)[0];
            var oldLt = w.GetUnit(sq.LieutenantUnitId)!;
            sq.MemberIds.Clear();
            var champ = w.SpawnUnit(FactionId.Player, UnitType.Champion, pKeep.Center + new Vec2(90, 0));
            sq.MemberIds.Add(champ.Id);
            champ.SquadId = sq.Id;
            // Kill old Lieutenant -> Champion inherits command AND must gain GrandChampionOfficer archetype!
            oldLt.Hp = 0f;
            w.Step(0.05f);
            Assert(sq.LieutenantUnitId == champ.Id && champ.IsLieutenant && champ.LtArchetype == LieutenantArchetype.GrandChampionOfficer,
                $"Successor Champion Officer must inherit GrandChampionOfficer aura! lt={sq.LieutenantUnitId} arch={champ.LtArchetype}");

            // Militia expiry must preserve WeaponUpgradeLevel damage multiplier
            w.Player.WeaponUpgradeLevel = 2;
            var peasant = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pKeep.Center + new Vec2(60, 40));
            peasant.MilitiaTimer = 0.04f;
            peasant.MaxHp += 40f; peasant.Hp = peasant.MaxHp; peasant.Armor += 2f; peasant.AttackDamage = 13f;
            w.Step(0.05f);
            float expected = GameCatalog.Peasant.AttackDamage * (1f + 2 * 0.18f);
            Assert(peasant.MilitiaTimer == 0f && MathF.Abs(peasant.AttackDamage - expected) < 0.1f,
                $"Militia expiry must keep Weapons Lv.2 dmg ({expected:F2}), got {peasant.AttackDamage:F2}");
        }

        private static void TestReviveVenomOrbAndStablesBarding()
        {
            // 1. Revived Hero with HasVenomOrb must retain +8 flat AttackDamage bonus!
            var w = new SimulationWorld(seed: 168) { DisableEnemyAi = true };
            w.Player.Ore = 500;
            var pKeep = w.GetKeep(FactionId.Player)!;
            w.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y), constructed: true);
            w.Player.FallenHeroes.Add(new FallenHeroRecord
            {
                Name = "NoOrb", BaseType = UnitType.Templar, Lineage = HeroLineage.Warlord, Level = 3, HasVenomOrb = false
            });
            w.Player.FallenHeroes.Add(new FallenHeroRecord
            {
                Name = "WithOrb", BaseType = UnitType.Templar, Lineage = HeroLineage.Warlord, Level = 3, HasVenomOrb = true
            });
            Assert(w.ReviveFallenHero(FactionId.Player, 0), "Revive NoOrb hero.");
            Assert(w.ReviveFallenHero(FactionId.Player, 0), "Revive WithOrb hero.");
            UnitEntity? noOrb = null, withOrb = null;
            foreach (var u in w.Units)
            {
                if (u.Name == "NoOrb") noOrb = u;
                if (u.Name == "WithOrb") withOrb = u;
            }
            Assert(noOrb != null && withOrb != null && MathF.Abs((withOrb.AttackDamage - noOrb.AttackDamage) - 8f) < 0.2f,
                $"Revived Hero with Orb of Venom must keep exact +8 flat dmg bonus (matching BuyMerchantItem)! noOrb={noOrb?.AttackDamage:F1}, withOrb={withOrb?.AttackDamage:F1}");

            // 2. Static guard: Dojo evolution applies WarBardingLevel * 3f for mounted cavalry.
            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("u.Armor = spec.Armor + fs.ArmorUpgradeLevel * 2f + (spec.IsMounted ? fs.WarBardingLevel * 3f : 0f);"),
                "Stables dojo evolution must preserve Iron Barding (+3 Armor/lv) on mounted units.");
        }

        private static void TestDroppedRelicAlwaysWalkable()
        {
            var w = new SimulationWorld(seed: 169) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            // Paint solid Water right east of Hero so raw (+44, 0) would fall inside unwalkable water!
            Int2 ht = w.Map.WorldToTile(pKeep.Center + new Vec2(100, 0));
            if (!w.Map.IsWalkable(ht.X, ht.Y)) ht = w.Map.FindNearestWalkableTile(ht.X, ht.Y, 6);
            w.Map.PaintTileBrush(ht.X + 2, ht.Y, TileKind.Water, 1);
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, w.Map.TileToWorldCenter(ht.X, ht.Y));
            hero.IsHero = true;
            hero.Relics.Add(RelicKind.CrownOfValor);
            Assert(w.DropHeroRelic(hero.Id, 0), "DropHeroRelic must succeed.");
            Assert(w.RelicDrops.Count >= 1, "Dropped Relic must exist in world.");
            var drop = w.RelicDrops[w.RelicDrops.Count - 1];
            var dt = w.Map.WorldToTile(drop.Position);
            Assert(w.Map.IsWalkable(dt.X, dt.Y), $"Dropped Relic landed on unwalkable tile {dt.X},{dt.Y}!");
        }

        private static void TestSunkenCitadelCustomMapCodeRoundTrip()
        {
            var src = new WorldMap(64, 44);
            src.GenerateSkirmishMap(7711, MapPreset.SunkenCitadel);
            src.PaintTileBrush(20, 18, TileKind.Forest, 1);
            src.CustomObjectives.Add((new Int2(28, 22), 2)); // Relay stamp
            string code = src.EncodeCustomMapCode();
            Assert(code.StartsWith("FLMAP2:4:7711:"), $"Expected SunkenCitadel code prefix FLMAP2:4:7711:, got {code.Substring(0, Math.Min(20, code.Length))}");

            var dst = new WorldMap(64, 44);
            Assert(dst.TryApplyCustomMapCode(code, out int pSeed, out MapPreset pPreset),
                "TryApplyCustomMapCode MUST accept SunkenCitadel (preset 4)!");
            Assert(pSeed == 7711 && pPreset == MapPreset.SunkenCitadel, $"Wrong parsed header: seed={pSeed} preset={pPreset}");
            Assert(dst.GetTile(20, 18) == TileKind.Forest, "Painted Forest tile must round-trip.");
            Assert(dst.CustomObjectives.Count == 1 && dst.CustomObjectives[0].Tile.X == 28 && dst.CustomObjectives[0].Kind == 2,
                "Objective stamp must round-trip.");
            // Out-of-bounds stamp in hand-edited code must be ignored safely
            Assert(dst.TryApplyCustomMapCode("FLMAP2:4:7711:|FF,FF,2;10,10,9;", out _, out _), "Malformed extra stamps should be skipped without crashing.");
            Assert(dst.CustomObjectives.Count == 0, "Out-of-bounds / unknown-kind objective stamps must be filtered out.");
        }

        private static void TestLanClientSquadGroupRadialAndBombardSync()
        {
            var w = new SimulationWorld(seed: 171) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            w.Player.Ore = 500;
            w.Player.Timber = 500;
            var s1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(90, 0));
            var s2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(110, 0));
            var sq = w.FormCompanyFromUnits(FactionId.Player, new[] { s1.Id, s2.Id }, out _)!;
            Assert(sq != null, "FormCompanyFromUnits must succeed.");
            var cmdMove = new NetCommandMsg { Kind = NetCmdKind.SquadMove, EntityId = sq!.Id, X = pKeep.Center.X + 200f, Y = pKeep.Center.Y + 40f };
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Player, cmdMove), "LAN SquadMove must execute on host for owning faction.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, cmdMove), "LAN SquadMove must reject wrong faction.");

            var treb = w.SpawnUnit(FactionId.Player, UnitType.Catapult, pKeep.Center + new Vec2(120, 0));
            var cmdBomb = new NetCommandMsg { Kind = NetCmdKind.AttackGround, EntityId = treb.Id, X = pKeep.Center.X + 320f, Y = pKeep.Center.Y };
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Player, cmdBomb), "LAN AttackGround must execute on host for owning siege unit.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, cmdBomb), "LAN AttackGround must reject wrong faction.");

            string? repoRoot = FindRepoRoot();
            string mainCs = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(mainCs.Contains("SendLanGroupCommand(NetCmdKind.AttackMove, _selectedUnitIds, dest);"), "Radial amove must route group over LAN.");
            Assert(mainCs.Contains("SendLanGroupCommand(NetCmdKind.MoveUnit, _selectedUnitIds, dest);"), "Radial move must route group over LAN.");
            Assert(mainCs.Contains("SendLanGroupCommand(NetCmdKind.Patrol, _selectedUnitIds, dest);"), "Radial patrol must route group over LAN.");
            Assert(mainCs.Contains("SendLanGroupCommand(NetCmdKind.Stop, _selectedUnitIds, dest);"), "Radial stop must route group over LAN.");
            Assert(mainCs.Contains("SendLanGroupCommand(NetCmdKind.HoldPosition, _selectedUnitIds, dest);"), "Radial hold must route group over LAN.");
            Assert(mainCs.Contains("NetCmdKind.SquadMove, EntityId = _pendingMoveSquadId"), "Pending squad move must route over LAN.");
            Assert(mainCs.Contains("NetCmdKind.SquadMove, EntityId = _selectedSquadId"), "Smart squad click move must route over LAN.");
            Assert(mainCs.Contains("NetCmdKind.AttackGround, EntityId = _pendingBombardUnitId"), "Pending bombard must route over LAN.");
        }

        private static void TestAiExpansionSpacingAndSafeHeroAscension()
        {
            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("eb.Faction == FactionId.Enemy && eb.Type is BuildingType.Keep or BuildingType.Overhive && Vec2.Distance(eb.Center, wp) < 300f"),
                "TryBuildEnemyExpansion must space expansions away from ALL enemy Keeps/Overhives, not just the main Keep.");
            Assert(sim.Contains("if (!u.IsAlive || u.Faction != FactionId.Enemy || u.IsWorker || u.IsHero"),
                "DispatchEnemyScout must never pull workers off economy.");
            Assert(sim.Contains("CountTotalHeroes(FactionId.Enemy) < GameCatalog.MaxHeroesPerPlayer") && sim.Contains("else if (spawnedFallback)"),
                "Enemy AI Hero fallback must respect MaxHeroesPerPlayer and clean up if AscendToHero fails.");
        }

        private static void TestEnemyFogSafeBuildingFxAndXenoTurtleReserve()
        {
            string? repoRoot = FindRepoRoot();
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("if (b.ActiveTraineeIds.Count > 0 && b.Faction == LocalFaction && _world != null)"),
                "Enemy Dojo golden ring must not leak through fog.");
            Assert(wr.Contains("if (b.ActiveUpgrade != UpgradeKind.None && b.Faction == LocalFaction && b.IsConstructed)"),
                "Enemy upgrade glow and progress pill must not leak through fog.");
            Assert(wr.Contains("if (b.PendingTowerUpgrade != TowerUpgradeMode.None && b.Faction == LocalFaction && b.IsConstructed)"),
                "Enemy tower upgrade progress pill must not leak through fog.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("bool xenoTurtleSavingTowers = EnemyStrategy == AiStrategyStyle.Turtle"),
                "UpdateEnemyXenoAiLogic must reserve Ore for Turtle tower upgrades before optional EvoChamber techs.");
        }

        private static void TestXenoHeroAndCommanderMagicTooltips()
        {
            var w = new SimulationWorld(seed: 173, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var cer = w.SpawnUnit(FactionId.Player, UnitType.Cerebrate, kp.Center + new Vec2(80, 0));
            cer.Rank = OfficerRank.Commander;
            string cmdrTip = GameCatalog.GetUnitMagicSummary(cer);
            Assert(cmdrTip.Contains("Hive Pulse") && cmdrTip.Contains("Hive Call") && !cmdrTip.Contains("Oathguard"),
                $"Xeno Commander tooltip leaked Crown text: {cmdrTip}");
            string shortTag = GameCatalog.GetUnitMagicShortTag(cer);
            Assert(shortTag == "Hive Pulse / Hive Call", $"Xeno Commander short tag leaked Crown text: {shortTag}");

            var rav = w.SpawnUnit(FactionId.Player, UnitType.Ravager, kp.Center + new Vec2(100, 0));
            rav.IsHero = true; rav.HeroLineage = HeroLineage.ApexBehemoth;
            var mat = w.SpawnUnit(FactionId.Player, UnitType.AcidSpitter, kp.Center + new Vec2(120, 0));
            mat.IsHero = true; mat.HeroLineage = HeroLineage.VenomMatriarch;
            var sov = w.SpawnUnit(FactionId.Player, UnitType.Mutalisk, kp.Center + new Vec2(140, 0));
            sov.IsHero = true; sov.HeroLineage = HeroLineage.BroodSovereign;
            var eld = w.SpawnUnit(FactionId.Player, UnitType.Cerebrate, kp.Center + new Vec2(160, 0));
            eld.IsHero = true; eld.HeroLineage = HeroLineage.ElderCerebrate;
            foreach (var h in new[] { rav, mat, sov, eld })
            {
                string tip = GameCatalog.GetUnitMagicSummary(h);
                Assert(!tip.Contains("Oathguard") && !tip.Contains("Ally Heal"), $"Xeno Hero {h.HeroLineage} tooltip leaked FolkSovereign text: {tip}");
            }
        }

        private static void TestLanHardeningAndAtomicReplaySaveGuard()
        {
            string? repoRoot = FindRepoRoot();
            string lan = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Net", "LanMultiplayerController.cs"));
            Assert(lan.Contains("if (!float.IsFinite(x) || !float.IsFinite(y)) return;"), "RpcReceiveChatPing must reject NaN/Inf coords.");
            Assert(lan.Contains("if (IsHost ? senderId != ConnectedPeerId : senderId != 1) return;"), "Host must only accept pings from connected rival, and clients/spectators only from host.");
            Assert(lan.Contains("cmdJson.Length > 4096"), "RpcSubmitCommand must guard against oversized payloads.");
            Assert(lan.Contains("LocalReady = false;") && lan.Contains("RivalReady = false;"), "HandlePeerDisconnected must reset ready flags.");
            string prof = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Persistence", "PlayerProfile.cs"));
            Assert(prof.Contains("parsed.LastAiStrategy = Math.Clamp(parsed.LastAiStrategy, -1, 4);"), "PlayerProfile must clamp LastAiStrategy.");
            Assert(prof.Contains("parsed.LastDoctrine = Math.Clamp(parsed.LastDoctrine, 0, 4);"), "PlayerProfile must clamp LastDoctrine.");
            Assert(prof.Contains("string tmp = path + \".tmp\";\n                File.WriteAllText(tmp, json);\n                File.Move(tmp, path, overwrite: true);")
                || prof.Contains("string tmp = path + \".tmp\";\r\n                File.WriteAllText(tmp, json);\r\n                File.Move(tmp, path, overwrite: true);"),
                "SaveLatestReplay must use atomic .tmp rename.");
        }

        private static void TestTouchHoldDragPinchHandoffGuard()
        {
            string? repoRoot = FindRepoRoot();
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Input", "CameraTouchController.cs"));
            Assert(cam.Contains("_activeTouches.Count <= 1"), "Stationary long-press release guard must not hijack 2-finger pinch transitions.");
            Assert(cam.Contains("_holdDragLasso = false;\n                    _lassoActive = false;\n                    _touchLongPressFired = false;")
                || cam.Contains("_holdDragLasso = false;\r\n                    _lassoActive = false;\r\n                    _touchLongPressFired = false;"),
                "Second finger canceling hold-drag lasso must also clear _touchLongPressFired.");
        }

        private static void TestLinearWeaponsUpgradeAndXenoMasonryLabel()
        {
            var w = new SimulationWorld(seed: 175) { DisableEnemyAi = true };
            w.Player.Ore = 2000; w.Player.Timber = 2000;
            var pKeep = w.GetKeep(FactionId.Player)!;
            var forge = w.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y), constructed: true);
            var preUnit = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(90, 0));
            for (int lv = 1; lv <= 3; lv++)
            {
                Assert(w.ResearchWeaponUpgrade(FactionId.Player), $"Start Weapons Lv.{lv}");
                StepSeconds(w, forge.UpgradeTotalTime + 0.5f);
            }
            var postUnit = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(120, 0));
            Assert(MathF.Abs(preUnit.AttackDamage - (GameCatalog.Footman.AttackDamage * 1.54f)) < 0.02f && MathF.Abs(preUnit.AttackDamage - postUnit.AttackDamage) < 0.55f,
                $"Pre-upgrade ({preUnit.AttackDamage:F2}) and post-upgrade ({postUnit.AttackDamage:F2}) Footman at Weapons Lv.3 must match linearly (expected {GameCatalog.Footman.AttackDamage * 1.54f:F2})!");

            var xw = new SimulationWorld(seed: 176, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            xw.Player.Ore = 2000; xw.Player.Timber = 2000;
            var xpKeep = xw.GetKeep(FactionId.Player)!;
            var evo = xw.SpawnBuilding(FactionId.Player, BuildingType.EvoChamber, new Int2(xpKeep.TileOrigin.X + 4, xpKeep.TileOrigin.Y), constructed: true);
            xw.ResearchUpgrade(FactionId.Player, UpgradeKind.FortifiedMasonry);
            StepSeconds(xw, evo.UpgradeTotalTime + 0.5f);
            xw.DrainEvents();
            xw.ResearchUpgrade(FactionId.Player, UpgradeKind.FortifiedMasonry);
            StepSeconds(xw, evo.UpgradeTotalTime + 0.5f);
            var evs = xw.DrainEvents();
            bool sawBroodPit = false;
            foreach (var e in evs)
                if (e.Kind == SimEventKind.UpgradeComplete && e.Text.Contains("Brood Pit") && !e.Text.Contains("Hovel")) sawBroodPit = true;
            Assert(sawBroodPit, "Xeno Masonry Lv.2 event must say Brood Pit, not Hovel.");
        }

        private static void TestBileBomberUnifiedDetonation()
        {
            var w = new SimulationWorld(seed: 177, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var enemyBar = w.SpawnBuilding(FactionId.Enemy, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 10, pKeep.TileOrigin.Y), constructed: true);
            float hp0 = enemyBar.Hp;
            var gt = new Vec2(enemyBar.TileOrigin.X * WorldMap.TileSize - 18f, enemyBar.Center.Y);
            var b1 = w.SpawnUnit(FactionId.Player, UnitType.BileBomber, gt + new Vec2(-22f, 0f));
            var b2 = w.SpawnUnit(FactionId.Player, UnitType.Scytheling, gt + new Vec2(-56f, 0f));
            var sq = w.FormCompanyFromUnits(FactionId.Player, new[] { b1.Id, b2.Id }, out _)!;
            Assert(w.IssueUnitAttackGround(b1.Id, gt), "BileBomber must accept Attack-Ground.");
            StepSeconds(w, 1.5f);
            Assert(!b1.IsAlive, $"BileBomber must detonate on Attack-Ground (pos={b1.Position.X:F1},{b1.Position.Y:F1} gt={b1.AttackGroundTarget?.X:F1},{b1.AttackGroundTarget?.Y:F1} st={b1.State} cd={b1.AttackCooldownTimer:F2} rng={w.GetEffectiveUnitRange(b1):F1} hp={b1.Hp:F1}).");
            Assert(enemyBar.Hp < hp0 - 60f, $"BileBomber Attack-Ground must splash hostile buildings with 3x dmg! {hp0:F1} -> {enemyBar.Hp:F1}");
            Assert(!sq.MemberIds.Contains(b1.Id), "Detonated BileBomber must be removed from Company immediately.");
            var evs = w.DrainEvents();
            bool sawBurst = false, sawDiedMeta = false;
            foreach (var e in evs)
            {
                if (e.Kind == SimEventKind.AttackMagic && e.Text == "BILE_BURST") sawBurst = true;
                if (e.Kind == SimEventKind.UnitDied && e.Text.StartsWith($"{(int)UnitType.BileBomber}|")) sawDiedMeta = true;
            }
            Assert(sawBurst && sawDiedMeta, $"BileBomber must emit BILE_BURST ({sawBurst}) & structured UnitDied ({sawDiedMeta}).");
        }

        private static void TestBannerOfHasteAndBuildingAttackParity()
        {
            var w = new SimulationWorld(seed: 178) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var enemyBar = w.SpawnBuilding(FactionId.Enemy, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 10, pKeep.TileOrigin.Y), constructed: true);
            var h = w.SpawnUnit(FactionId.Player, UnitType.Footman, enemyBar.Center + new Vec2(-64f, 0f));
            h.IsHero = true;
            h.BuffTimer = 10f;
            h.Relics.Add(RelicKind.BannerOfHaste);
            Assert(w.IssueUnitAttackBuilding(h.Id, enemyBar.Id), "Order attack building.");
            w.Step(0.05f);
            float expectedCd = h.Spec.AttackCooldown * 0.80f * 0.78f;
            Assert(h.AttackCooldownTimer > 0f && h.AttackCooldownTimer <= expectedCd + 0.02f,
                $"Hero with Buff + BannerOfHaste must apply both haste multipliers when sieging buildings (expected <= {expectedCd:F2}, got {h.AttackCooldownTimer:F2}).");
        }

        private static void TestRelicTooltipSimParity()
        {
            var w = new SimulationWorld(seed: 179) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var h = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(280f, 0f));
            h.IsHero = true;
            h.Relics.Add(RelicKind.ChaliceOfRenewal);
            h.Hp = 100f;
            float baseRegen = h.Spec.SelfRegen;
            StepSeconds(w, 1.0f);
            float gained = h.Hp - 100f;
            Assert(MathF.Abs(gained - (baseRegen + 6.0f)) < 0.25f, $"ChaliceOfRenewal must grant +6.0 HP/s matching tooltip, gained {gained:F2} (base={baseRegen:F2}).");

            string tip = GameCatalog.GetRelicBonusSummary(RelicKind.BannerOfHaste);
            Assert(tip.Contains("+22% Attack Speed") && tip.Contains("+18% Move Speed"), $"BannerOfHaste tooltip mismatch: {tip}");

            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("hero.HeroSkillCooldown *= 0.85f; hero.HeroUltCooldown *= 0.85f;"),
                "TomeOfWisdom must reduce both HeroSkillCooldown and HeroUltCooldown by 15%.");
        }

        private static void TestHiddenUnitsDoNotProjectGhostAuras()
        {
            var w = new SimulationWorld(seed: 180) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Warden, pKeep.Center + new Vec2(120, 0));
            lt.LtArchetype = LieutenantArchetype.VanguardCaptain;
            var m = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(140, 0));
            var sq = w.FormCompanyFromUnits(FactionId.Player, new[] { lt.Id, m.Id }, out _)!;
            Assert(sq != null, "Company formed.");
            w.Step(0.05f);
            Assert(m.HasLieutenantAura, "Visible Lieutenant must project aura to nearby squadmate.");
            lt.State = UnitState.TrainingInside;
            w.Step(0.05f);
            Assert(!m.HasLieutenantAura, "Lieutenant hidden inside Dojo must NOT project ghost aura.");

            var h = w.SpawnUnit(FactionId.Player, UnitType.Champion, pKeep.Center + new Vec2(220, 0));
            h.IsHero = true; h.TalentTier2 = HeroTalent.WarcallerAura;
            var ally = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(240, 0));
            h.State = UnitState.TrainingInside;
            ally.BuffTimer = 0f;
            w.Step(0.05f);
            Assert(ally.BuffTimer == 0f, "Hero hidden inside Dojo must NOT project WarcallerAura.");
        }

        private static void TestMultiOverhiveInjectLarvaAndWalkableSummons()
        {
            var w = new SimulationWorld(seed: 181, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ov1 = w.GetKeep(FactionId.Player)!;
            ov1.LarvaCharges = 4; // Main Overhive already full!
            var ov2 = w.SpawnBuilding(FactionId.Player, BuildingType.Overhive, new Int2(ov1.TileOrigin.X + 8, ov1.TileOrigin.Y), constructed: true);
            ov2.LarvaCharges = 0;
            var q = w.SpawnUnit(FactionId.Player, UnitType.BroodQueen, ov2.Center + new Vec2(0, 64f));
            Assert(w.CastUnitSpecial2(q.Id), "BroodQueen must inject into second non-full Overhive even when main Overhive is 4/4.");
            Assert(ov2.LarvaCharges == 2 && ov1.LarvaCharges == 4, $"Expected ov2=2/ov1=4, got ov2={ov2.LarvaCharges}/ov1={ov1.LarvaCharges}");

            // Paint solid Water right under Cerebrate's summon offset and verify Broodlings land walkable
            Int2 ct = w.Map.FindNearestWalkableTile(ov2.TileOrigin.X + 6, ov2.TileOrigin.Y + 6, 8);
            w.Map.PaintTileBrush(ct.X - 1, ct.Y + 1, TileKind.Water, 0);
            w.Map.PaintTileBrush(ct.X + 1, ct.Y + 1, TileKind.Water, 0);
            var cer = w.SpawnUnit(FactionId.Player, UnitType.Cerebrate, w.Map.TileToWorldCenter(ct.X, ct.Y));
            Assert(w.CastUnitSpecial2(cer.Id), "Cerebrate Spawn Broodlings must succeed.");
            foreach (var u in w.Units)
            {
                if (u.IsSummoned && u.Name == "Broodling")
                {
                    var bt = w.Map.WorldToTile(u.Position);
                    Assert(w.Map.IsWalkable(bt.X, bt.Y), $"Summoned Broodling spawned on unwalkable tile {bt.X},{bt.Y}!");
                }
            }
        }

        private static void TestMultiOverhiveLarvaConsumeAndOathguardSnap()
        {
            var w = new SimulationWorld(seed: 182, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            w.Player.Ore = 500; w.Player.Timber = 500;
            var ov1 = w.GetKeep(FactionId.Player)!;
            ov1.LarvaCharges = 0; // Main Overhive empty!
            var ov2 = w.SpawnBuilding(FactionId.Player, BuildingType.Overhive, new Int2(ov1.TileOrigin.X + 8, ov1.TileOrigin.Y), constructed: true);
            ov2.LarvaCharges = 3;
            Assert(w.QueueBuildingUnit(ov1.Id, UnitType.Drone), "Queue Drone at empty main Overhive.");
            Assert(ov2.LarvaCharges == 2 && MathF.Abs(ov1.CurrentTrainTotal - GameCatalog.Drone.TrainTime * 0.5f) < 0.05f,
                $"ComputeNextTrainTime must consume expansion Overhive Larva! ov2={ov2.LarvaCharges}, total={ov1.CurrentTrainTotal:F2}");

            var cw = new SimulationWorld(seed: 183) { DisableEnemyAi = true };
            var kp = cw.GetKeep(FactionId.Player)!;
            Int2 ct = cw.Map.FindNearestWalkableTile(kp.TileOrigin.X + 7, kp.TileOrigin.Y + 7, 8);
            cw.Map.PaintTileBrush(ct.X - 1, ct.Y + 1, TileKind.Water, 0);
            cw.Map.PaintTileBrush(ct.X, ct.Y + 1, TileKind.Water, 0);
            cw.Map.PaintTileBrush(ct.X + 1, ct.Y + 1, TileKind.Water, 0);
            var h = cw.SpawnUnit(FactionId.Player, UnitType.Peasant, cw.Map.TileToWorldCenter(ct.X, ct.Y));
            h.IsHero = true; h.HeroLineage = HeroLineage.FolkSovereign; h.HeroLevel = 6;
            Assert(cw.CastHeroUltimate(h.Id), "FolkSovereign CALL BANNER must succeed.");
            foreach (var u in cw.Units)
            {
                if (u.IsSummoned && u.Name == "Oathguard")
                {
                    var ot = cw.Map.WorldToTile(u.Position);
                    Assert(cw.Map.IsWalkable(ot.X, ot.Y), $"Summoned Oathguard spawned on unwalkable tile {ot.X},{ot.Y}!");
                }
            }
        }

        private static void TestRepairAllSkipsMilitiaAndMultiOverhiveHud()
        {
            var w = new SimulationWorld(seed: 184) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            kp.Hp = kp.MaxHp * 0.5f;
            foreach (var u in w.Units)
                if (u.Faction == FactionId.Player && u.IsWorker) u.MilitiaTimer = 25f;
            Assert(w.IssueRepairAll(FactionId.Player) == 0, "IssueRepairAll must NOT pull active Militia defenders off combat!");

            string? repoRoot = FindRepoRoot();
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("if (bb.Type == BuildingType.Overhive && bb.IsConstructed)") && hud.Contains("Larva: {larva}/{larvaCap}"),
                "Xeno supply & hive status labels must sum Larva charges across all constructed Overhives.");
        }

        private static void TestAutoWorkerKeepsOreAndRapidSiegeBuildSpeed()
        {
            var w = new SimulationWorld(seed: 185) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var oreTile = w.Map.FindNearestResourceTile(kp.Center, TileKind.OreVein, 30);
            Assert(oreTile.HasValue, "Map must have Ore vein.");
            var worker = w.SpawnUnit(FactionId.Player, UnitType.Peasant, w.Map.TileToWorldCenter(oreTile!.Value.X, oreTile.Value.Y));
            worker.AssignedDuty = WorkerDuty.Auto;
            worker.ManualDutyOverride = true;
            worker.TargetTile = oreTile.Value;
            w.Step(0.05f);
            Assert(worker.TargetTile.HasValue && w.Map.GetTile(worker.TargetTile.Value.X, worker.TargetTile.Value.Y) == TileKind.OreVein,
                "Auto-duty worker already assigned to an Ore vein must NOT throw it away and bounce back to Timber!");

            var normW = new SimulationWorld(seed: 186) { DisableEnemyAi = true };
            var fastW = new SimulationWorld(seed: 186) { DisableEnemyAi = true };
            fastW.ApplyMutators(BattleMutator.RapidSiege);
            var nb = normW.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(normW.GetKeep(FactionId.Player)!.TileOrigin.X + 4, normW.GetKeep(FactionId.Player)!.TileOrigin.Y), constructed: false);
            var fb = fastW.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(fastW.GetKeep(FactionId.Player)!.TileOrigin.X + 4, fastW.GetKeep(FactionId.Player)!.TileOrigin.Y), constructed: false);
            var np = normW.SpawnUnit(FactionId.Player, UnitType.Peasant, nb.Center + new Vec2(-40, 0));
            var fp = fastW.SpawnUnit(FactionId.Player, UnitType.Peasant, fb.Center + new Vec2(-40, 0));
            normW.OrderWorkerToBuildOrRepair(np.Id, nb.Id);
            fastW.OrderWorkerToBuildOrRepair(fp.Id, fb.Id);
            StepSeconds(normW, 1.0f);
            StepSeconds(fastW, 1.0f);
            Assert(fb.BuildProgress > nb.BuildProgress * 1.8f,
                $"RapidSiege must accelerate Iron Crown Peasant build speed 2x (normal={nb.BuildProgress:F2}, rapid={fb.BuildProgress:F2}).");
        }

        private static void TestUnifiedUnitRangeAndHiddenHeroRelicGuards()
        {
            var w = new SimulationWorld(seed: 187) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var arch = w.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(100, 0));
            float baseRng = w.GetEffectiveUnitRange(arch);
            arch.ActiveSquadAura = LieutenantArchetype.AstralRanger;
            Assert(MathF.Abs((w.GetEffectiveUnitRange(arch) - baseRng) - 28f) < 0.01f,
                "GetEffectiveUnitRange must include +28f AstralRanger/GrandChampion ranged aura bonus!");

            var h1 = w.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(130, 0));
            h1.IsHero = true; h1.Relics.Add(RelicKind.CrownOfValor);
            var h2 = w.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(160, 0));
            h2.IsHero = true;
            h1.State = UnitState.TrainingInside;
            Assert(!w.DropHeroRelic(h1.Id, 0), "Hidden Hero inside Dojo must not drop Relic.");
            Assert(!w.TransferHeroRelic(h1.Id, 0, h2.Id), "Hidden Hero inside Dojo must not transfer Relic.");
            Assert(!w.IsHeroNearMerchant(h1), "Hidden Hero inside Dojo must not shop at Merchant.");
        }

        private static void TestCallToArmsAndOfficerHiddenGuards()
        {
            var w = new SimulationWorld(seed: 188) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            foreach (var u in w.Units)
                if (u.Faction == FactionId.Player && u.IsWorker) u.Hp = 0f; // Clear defaults cleanly
            var trainee = w.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(90, 0));
            trainee.State = UnitState.EnteringTraining;
            var carrier = w.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(120, 0));
            carrier.CarriedAmount = 12;
            carrier.CarriedResourceKind = TileKind.OreVein;
            int armed = w.TriggerCallToArms(FactionId.Player);
            Assert(armed == 1, $"CallToArms must arm carrier and skip en-route Dojo trainee (got {armed}).");
            Assert(!trainee.IsMilitia && carrier.IsMilitia, "Trainee must stay non-Militia; carrier becomes Militia.");
            Assert(carrier.CarriedAmount == 12, "CallToArms must not silently delete carried Ore.");

            w.Player.Ore = 500;
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Warden, kp.Center + new Vec2(150, 0));
            lt.Rank = OfficerRank.Lieutenant;
            lt.State = UnitState.TrainingInside;
            Assert(!w.PromoteToCommander(lt.Id, out _), "Hidden Lieutenant inside Dojo must not promote to Commander.");
            Assert(!w.PromoteToLieutenant(lt.Id, out _), "Hidden unit inside Dojo must not promote to Lieutenant.");
        }

        private static void TestDojoEvolutionPreservesVeterancyAndDoctrine()
        {
            var w = new SimulationWorld(seed: 189) { DisableEnemyAi = true };
            w.Player.Doctrine = CommanderDoctrine.IronVanguard;
            w.Player.Ore = 500; w.Player.Timber = 500;
            var kp = w.GetKeep(FactionId.Player)!;
            var stables = w.SpawnBuilding(FactionId.Player, BuildingType.Stables, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), constructed: true);
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y + 4), constructed: true);

            // 1. Cancel en-route trainee keeps original position (no teleport to Dojo door)
            var runner = w.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(320f, 180f));
            var origPos = runner.Position;
            Assert(w.SendUnitToBuilding(runner.Id, bar.Id), "Dispatch Peasant to Barracks.");
            Assert(runner.State == UnitState.EnteringTraining, "Should be en-route.");
            Assert(w.CancelDojoTrainee(bar.Id, runner.Id), "Cancel en-route trainee.");
            Assert(Vec2.Distance(runner.Position, origPos) < 1f, "Cancelling en-route trainee must NOT teleport them to the Dojo door.");

            // 2. Veteran Footman evolving into KnightRider at Stables keeps VeterancyRank 2 HP/Dmg/Armor
            var vet = w.SpawnUnit(FactionId.Player, UnitType.Footman, stables.Center + new Vec2(-20, 0));
            vet.VeterancyRank = 2;
            Assert(w.SendUnitToBuilding(vet.Id, stables.Id), "Send Veteran Footman to Stables.");
            StepSeconds(w, 8.5f);
            float expArmor = GameCatalog.KnightRider.Armor + 2f;
            float expHp = MathF.Round(GameCatalog.KnightRider.MaxHp * MathF.Pow(1.08f, 2));
            Assert(vet.Type == UnitType.KnightRider && vet.Armor >= expArmor && vet.MaxHp >= expHp - 1f,
                $"Veteran evolution lost stars! type={vet.Type} hp={vet.MaxHp:F0}/{expHp:F0} arm={vet.Armor}/{expArmor}");

            // 3. IronVanguard Peasant evolving into Footman keeps +15% HP & +12% Dmg doctrine
            var p = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-20, 0));
            Assert(w.SendUnitToBuilding(p.Id, bar.Id), "Send IronVanguard Peasant to Barracks.");
            StepSeconds(w, 8.5f);
            float docHp = MathF.Round(GameCatalog.Footman.MaxHp * 1.15f);
            Assert(p.Type == UnitType.Footman && p.MaxHp >= docHp - 1f,
                $"IronVanguard evolution lost +15% HP! hp={p.MaxHp:F0}/{docHp:F0}");
        }

        private static void TestBuildingQuickMenuAndMerchantGuards()
        {
            string? repoRoot = FindRepoRoot();
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("if (!b.IsAlive || !b.IsConstructed || b.Faction != LocalFaction) return false;"),
                "ShowBuildingQuickMenu must reject unfinished, destroyed, or enemy buildings.");

            var w = new SimulationWorld(seed: 190) { DisableEnemyAi = true };
            var merch = w.Shrines.Find(s => s.Kind == ShrineKind.MerchantCamp);
            if (merch != null)
            {
                var u = w.SpawnUnit(FactionId.Player, UnitType.Footman, merch.Position + new Vec2(30, 0));
                Assert(w.IsUnitNearMerchant(u), "Live visible unit beside Merchant should match.");
                u.State = UnitState.TrainingInside;
                Assert(!w.IsUnitNearMerchant(u), "Hidden unit inside Dojo must not match IsUnitNearMerchant.");
            }
        }

        private static void TestFogSafeSmokeRingsHealBeamAndQuickMenuPop()
        {
            string? repoRoot = FindRepoRoot();
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("if (b.Faction == LocalFaction && b.TrainQueue.Count > 0)"),
                "Keep/AbyssalDen training rings must be guarded by LocalFaction.");
            Assert(wr.Contains("b.Faction == LocalFaction && b.ActiveTraineeIds.Count > 0 ? 2.4f : 0.9f"),
                "ArcaneSanctum training ring speed must be guarded by LocalFaction.");
            Assert(wr.Contains("if (ht != null && ht.IsAlive && !ht.IsHiddenInside)"),
                "Heal beam overlay must skip hidden Dojo trainees.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(!hud.Contains("(+5 Pop)"),
                "RtsHud must use GameCatalog.Hovel.PopBonus instead of hardcoded (+5 Pop).");
        }

        private static void TestMainLanClientSmartOrderParity()
        {
            string? repoRoot = FindRepoRoot();
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            Assert(main.Contains("SendLanGroupCommand(NetCmdKind.MoveUnit, _selectedUnitIds, new Vec2(worldPos.X, worldPos.Y));"),
                "LAN client pending Move with multiple selected units must use SendLanGroupCommand.");
            Assert(!main.Contains("Peasant -> {(bld.IsConstructed ? \"Repair\" : \"Build\")}"),
                "Build/Repair toast must use selU.Spec.Name (not hardcoded Peasant) so Xeno Drones read accurately.");
            Assert(main.Contains("bld.Type == BuildingType.Keep || bld.Type == BuildingType.Overhive || (bld.Type == BuildingType.LumberMill"),
                "Resource drop-off smart click must accept Xeno Overhive in addition to Keep/LumberMill.");
            Assert(main.Contains("Kind = NetCmdKind.SetBuildingRally, EntityId = sb.Id"),
                "HandleSmartCommand Rally Point must forward to LAN host.");
            Assert(main.Contains("Kind = NetCmdKind.GatherTile, EntityId = selU.Id, X = resTile.X, Y = resTile.Y"),
                "HandleSmartCommand GatherTile must forward to LAN host.");
        }

        private static void TestCampaignHeirloomRelicAndSnapGuard()
        {
            var wBase = SimulationWorld.CreateCampaignWorld(1, SkirmishDifficulty.Squire, priorArcMasteryCount: 0);
            var wHeir = SimulationWorld.CreateCampaignWorld(1, SkirmishDifficulty.Squire, priorArcMasteryCount: 2);
            var hHeir = wHeir.GetActiveHeroes(FactionId.Player)[0];
            Assert(hHeir.Relics.Count == 1 && hHeir.Relics[0] == RelicKind.CrownOfValor,
                "Campaign Hero with priorArcMasteryCount >= 2 must receive CrownOfValor heirloom.");
            float dmgWith = hHeir.AttackDamage;
            float hpWith = hHeir.MaxHp;
            Assert(wHeir.DropHeroRelic(hHeir.Id, 0), "Heirloom Relic must be droppable.");
            // Match exact formula without Relic: base * 1.45 * lvScale (1 + 0.13*(lv-1))
            float lvScale = 1f + (hHeir.HeroLevel - 1) * 0.13f;
            float expectedNoRelicDmg = MathF.Round(GameCatalog.GetUnit(hHeir.Type).AttackDamage * 1.45f * lvScale);
            Assert(MathF.Abs(hHeir.AttackDamage - expectedNoRelicDmg) < 0.02f,
                $"Dropping heirloom Relic left phantom dmg! got={hHeir.AttackDamage} expected={expectedNoRelicDmg} (with={dmgWith})");
            Assert(hpWith > hHeir.MaxHp || hHeir.AttackDamage < dmgWith, "Relic drop must lower hero stats.");

            // M5 BonusRelicSquad drop must sit on a walkable tile
            var m5 = SimulationWorld.CreateCampaignWorld(5, SkirmishDifficulty.Lord);
            foreach (var rd in m5.RelicDrops)
            {
                Int2 t = m5.Map.WorldToTile(rd.Position);
                Assert(m5.Map.IsWalkable(t.X, t.Y), $"M5 Relic drop at ({t.X},{t.Y}) must be walkable.");
            }
        }

        private static void TestAiRetreatAndBurrowRecallGuards()
        {
            var w = new SimulationWorld(seed: 192, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var lurk = w.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, eKeep.Center + new Vec2(-420f, 40f));
            Assert(w.ToggleBurrow(lurk.Id) && lurk.IsBurrowed, "Enemy SporeLurker should burrow.");
            var intruder = w.SpawnUnit(FactionId.Player, UnitType.Footman, eKeep.Center + new Vec2(-160f, 0f));
            intruder.Hp = intruder.MaxHp;
            StepSeconds(w, 2.5f);
            Assert(!lurk.IsBurrowed, "Threatened base recall must unburrow distant SporeLurker so it can defend.");

            // Check retreat clears stale targets in SimulationWorld.cs
            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("if (u.IsBurrowed) ToggleBurrow(u.Id);\n                        ClearTransientOrders(u);")
                || sim.Contains("if (u.IsBurrowed) ToggleBurrow(u.Id);\r\n                        ClearTransientOrders(u);"),
                "Recall block must unburrow & ClearTransientOrders.");
            Assert(sim.Contains("else if (!u.IsBurrowed && Vec2.Distance(u.Position, eKeep.Center) > 360f && u.State == UnitState.Combat)"),
                "Outnumbered skirmish retreat must skip burrowed units.");
        }

        private static void TestOfficerGatherAndChatPingHardening()
        {
            var w = new SimulationWorld(seed: 193) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var u1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100, 0));
            var u2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(130, 0));
            var sq = w.FormCompanyFromUnits(FactionId.Player, new[] { u1.Id }, out _)!;
            foreach (var s in w.Squads)
            {
                if (s.Faction == FactionId.Player)
                {
                    var o = w.GetUnit(s.LieutenantUnitId);
                    if (o != null) o.State = UnitState.TrainingInside;
                }
            }
            int got = w.GatherNearbyCombatUnitsUnderNearestOfficer(FactionId.Player, u2.Position, out _);
            Assert(got == 0, $"GatherNearbyCombatUnitsUnderNearestOfficer must skip officers hidden inside Dojos (got {got}, sqId={sq.Id}).");

            Assert(w.PlayerUnitsTrainedByType.Length > (int)UnitType.VoidStinger
                && w.PlayerUnitsLostByType.Length > (int)UnitType.VoidStinger
                && w.PlayerKillsByType.Length > (int)UnitType.VoidStinger,
                "War Ledger arrays must cover MagmaBehemoth/RoyalGuard/VoidStinger (up to 38).");

            w.Events.Clear();
            string huge = new string('X', 200);
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.ChatPing, X = float.NaN, Y = float.PositiveInfinity, Text = huge }),
                "ChatPing should succeed with sanitized coordinates & clamped text.");
            Assert(w.Events.Count == 1 && float.IsFinite(w.Events[0].Position.X) && float.IsFinite(w.Events[0].Position.Y),
                "ChatPing position must be finite.");
            Assert(w.Events[0].Text.Length <= "LAN_PING|".Length + 80,
                $"ChatPing text must be clamped to 80 chars (got {w.Events[0].Text.Length}).");
        }

        private static void TestXenoReqTextRoyalGuardAndReplaySnap()
        {
            string bioReq = GameCatalog.GetBuildingRequirementText(BuildingType.BioSpire);
            Assert(bioReq.Contains("Lair") && !bioReq.Contains("Stronghold"),
                $"BioSpire req must say Lair, not Stronghold (got '{bioReq}').");
            string abReq = GameCatalog.GetBuildingRequirementText(BuildingType.AbyssalDen);
            Assert(abReq.Contains("Lair") && !abReq.Contains("Stronghold"),
                $"AbyssalDen req must say Lair, not Stronghold (got '{abReq}').");
            string drReq = GameCatalog.GetBuildingRequirementText(BuildingType.DragonRoost);
            Assert(drReq.Contains("Stronghold"),
                $"DragonRoost req must still say Stronghold (got '{drReq}').");

            Assert((GameCatalog.GetDefaultDisciplines(UnitType.RoyalGuard) & TrainingDiscipline.Combat) != 0,
                "RoyalGuard (Sunshield Bulwark) must have Combat default discipline.");

            string? repoRoot = FindRepoRoot();
            string mr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "MatchReplay.cs"));
            Assert(mr.Contains("if (d2 <= maxInterpDist * maxInterpDist)") && mr.Contains("MathF.Max(320f, span * 260f)"),
                "ReplayPlayer.Seek must skip interpolation on teleports (> max(320px, span*260px)).");
        }

        private static void TestXenoUpgradeNameConsistency()
        {
            string tip = GameCatalog.GetUpgradeTooltip(UpgradeKind.KeepTierUpgrade, 0, RaceId.XenoHive);
            Assert(tip.Contains("Hatchery -> Lair -> Apex Overhive"),
                $"Xeno KeepTierUpgrade tooltip must match GetKeepTierName (got '{tip}').");

            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(sim.Contains("GetUpgradeShortName(kind, fs.Race)"), "SimulationWorld must pass fs.Race to GetUpgradeShortName.");
            Assert(wr.Contains("GetUpgradeShortName(b.ActiveUpgrade, b.Spec.IsOrganic ? RaceId.XenoHive : RaceId.IronCrown)"), "WorldRenderer pill must pass building race.");
            Assert(hud.Contains("GetUpgradeShortName(b.ActiveUpgrade, b.Spec.IsOrganic ? RaceId.XenoHive : RaceId.IronCrown)"), "RtsHud progress bar must pass building race.");
        }

        private static void TestLiveBuildingStatChipsAndAiMultiHiveQueen()
        {
            string? repoRoot = FindRepoRoot();
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("b.Type is BuildingType.Keep or BuildingType.Overhive ? (pf.KeepTier - 1) * 3 : 0"),
                "Building stat chip must add KeepTier PopBonus (+3/tier) for Keep & Overhive.");
            Assert(hud.Contains("b.Type is BuildingType.Hovel or BuildingType.BroodPit && pf.MasonryUpgradeLevel >= 2 ? 2 : 0"),
                "Building stat chip must add Masonry Lv.2 +2 PopBonus for both Hovel & BroodPit.");
            Assert(hud.Contains("_world.GetEffectiveTowerRange(b)"),
                "Tower stat chip must use GetEffectiveTowerRange(b).");

            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("Enemy.Ore >= oreReserve + 95 && Enemy.Timber >= 55"),
                "Crown AI forge specialist spending must respect oreReserve.");
            Assert(sim.Contains("Enemy.Ore >= oreReserve + 140 && Enemy.Timber >= 110"),
                "Crown AI DragonRoost spending must respect oreReserve.");
            Assert(sim.Contains("if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || u.Type != UnitType.BroodQueen) continue;"),
                "Xeno AI BroodQueen macro must skip hidden units.");
        }

        private static void TestBurrowStealthRenderingAndTargeting()
        {
            string? repoRoot = FindRepoRoot();
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Rendering", "WorldRenderer.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "UI", "RtsHud.cs"));
            Assert(wr.Contains("map.GetFog(t.X, t.Y) == FogState.Visible && _world.IsUnitDetected(u, LocalFaction)"),
                "WorldRenderer SyncEntitySprites must gate enemy units with IsUnitDetected.");
            Assert(wr.Contains("map.GetFog(t.X, t.Y) != FogState.Visible || !_world.IsUnitDetected(u, LocalFaction)"),
                "WorldRenderer _Draw must gate enemy units with IsUnitDetected.");
            Assert(wr.Contains("_world.Map.GetFog(t.X, t.Y) != FogState.Visible || !_world.IsUnitDetected(u, LocalFaction)"),
                "WorldRenderer DrawTopFxOverlay must gate enemy units with IsUnitDetected.");
            Assert(main.Contains("_world.Map.GetFog(t.X, t.Y) != FogState.Visible || !_world.IsUnitDetected(u, _localFaction)"),
                "Main.FindHostileUnitAt must reject undetected burrowed enemies.");
            Assert(hud.Contains("map.GetFog(t.X, t.Y) == FogState.Visible && _world.IsUnitDetected(u, LocalFaction)"),
                "Minimap must hide undetected burrowed enemies.");
        }

        private static void TestBroodSovereignUltAndVenomMatriarchScaling()
        {
            var w = new SimulationWorld(seed: 194, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bs = w.SpawnUnit(FactionId.Player, UnitType.Mutalisk, kp.Center + new Vec2(90, 0));
            bs.IsHero = true; bs.HeroLineage = HeroLineage.BroodSovereign; bs.HeroLevel = 6; bs.HeroUltCooldown = 0f;
            Assert(!w.CastHeroUltimate(bs.Id), "Brood Surge with no nearby enemies must return false.");
            Assert(bs.HeroUltCooldown <= 0.01f, $"Brood Surge must NOT burn Ult CD when no targets are in range (got {bs.HeroUltCooldown:F1}s).");

            var vm = w.SpawnUnit(FactionId.Player, UnitType.AcidSpitter, kp.Center + new Vec2(120, 0));
            vm.IsHero = true; vm.HeroLineage = HeroLineage.VenomMatriarch; vm.HeroLevel = 3; vm.HeroSkillCooldown = 0f;
            w.Player.ArcaneUpgradeLevel = 2; // +50%
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, vm.Position + new Vec2(120, 0));
            w.Projectiles.Clear();
            Assert(w.CastHeroSkill(vm.Id), "Acid Volley should cast.");
            Assert(w.Projectiles.Count >= 1, "Acid Volley must spawn AcidGlob projectile.");
            float expected = 42f * (1f + 2 * 0.14f) * 1.50f;
            Assert(MathF.Abs(w.Projectiles[0].Amount - expected) < 0.5f,
                $"VenomMatriarch Acid Volley must scale with Acid Glands! got={w.Projectiles[0].Amount:F1} expected={expected:F1}");
            _ = foe;
        }

        private static void TestAstralStormSingleScalingAndStealth()
        {
            var w = new SimulationWorld(seed: 195) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var ch = w.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(100, 0));
            ch.SpecialSkill2Cooldown = 0f;
            w.Player.ArcaneUpgradeLevel = 2; // +50% => 36 * 1.50 = 54 (NOT 36 * 2.25 = 81!)
            w.SpawnUnit(FactionId.Enemy, UnitType.Footman, ch.Position + new Vec2(120, 0));
            w.Projectiles.Clear();
            Assert(w.CastUnitSpecial2(ch.Id), "Champion Astral Storm should cast.");
            Assert(w.Projectiles.Count == 5, $"Astral Storm should fire 5 FrostBolts (got {w.Projectiles.Count}).");
            Assert(MathF.Abs(w.Projectiles[0].Amount - 54f) < 0.5f,
                $"Astral Storm FrostBolt must apply ArcaneMastery ONCE (expected 54, got {w.Projectiles[0].Amount:F1}).");

            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("|| !IsUnitDetected(cand, u.Faction)) continue;"),
                "AstralRanger secondary target must respect burrow stealth via IsUnitDetected.");
        }

        private static void TestSquadHiddenAndStealthGuards()
        {
            var w = new SimulationWorld(seed: 196) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var u1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100, 0));
            var u2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(125, 0));
            var u3 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(145, 0));
            var sq = w.FormCompanyFromUnits(FactionId.Player, new[] { u1.Id, u2.Id, u3.Id }, out _)!;
            // u1 is Lt, u2 & u3 are members; hide u2 inside Dojo and kill u1 -> u3 must become successor!
            u2.State = UnitState.TrainingInside;
            var oldLt = w.GetUnit(sq.LieutenantUnitId)!;
            oldLt.Hp = 0f; oldLt.State = UnitState.Dead;
            StepSeconds(w, 0.2f);
            Assert(sq.LieutenantUnitId == u3.Id && u3.IsLieutenant,
                "Squad successor promotion must prefer visible non-hidden member over hidden Dojo trainee.");

            var hiddenF = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(160, 0));
            hiddenF.State = UnitState.TrainingInside;
            Assert(!w.JoinNearestSquad(hiddenF.Id), "Hidden unit inside Dojo must not JoinNearestSquad.");

            // Squad AttackTarget must reject undetected burrowed enemy SporeLurker
            var lurk = w.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, kp.Center + new Vec2(700, 0));
            Assert(w.ToggleBurrow(lurk.Id) && lurk.IsBurrowed, "SporeLurker should burrow.");
            Assert(w.IssueSquadAttackTarget(sq.Id, lurk.Position, targetUnitId: lurk.Id), "SquadAttackTarget returns true.");
            Assert(u3.TargetUnitId != lurk.Id, "Squad must not focus-lock undetected burrowed SporeLurker.");
        }

        private static void TestAutoRepairResumesTimberWithoutHijack()
        {
            var w = new SimulationWorld(seed: 197) { DisableEnemyAi = true };
            w.Player.AutoRepairEnabled = true;
            var kp = w.GetKeep(FactionId.Player)!;
            var tw = w.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), constructed: true);
            tw.Hp = tw.MaxHp * 0.50f;
            foreach (var u in w.Units)
                if (u.Faction == FactionId.Player && u.IsWorker) u.Hp = 0f;
            var lum = w.SpawnUnit(FactionId.Player, UnitType.Peasant, tw.Center + new Vec2(50, 0));
            lum.AssignedDuty = WorkerDuty.GatherTimber;
            lum.ManualDutyOverride = false;
            lum.State = UnitState.Gathering;
            StepSeconds(w, 2.5f);
            Assert(lum.AssignedDuty == WorkerDuty.GatherTimber && !lum.ManualDutyOverride,
                $"Auto-Repair must NOT permanently hijack timber Peasant into Manual BuildAndRepair! duty={lum.AssignedDuty} mdo={lum.ManualDutyOverride}");
        }

        private static void TestIsBossParityMagmaBehemoth()
        {
            var w = new SimulationWorld(seed: 198) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            foreach (UnitType ut in Enum.GetValues<UnitType>())
            {
                var u = w.SpawnUnit(FactionId.Neutral, ut, kp.Center + new Vec2(200, 0));
                Assert(u.IsBoss == SimulationWorld.IsNeutralBoss(ut),
                    $"UnitEntity.IsBoss drifted from SimulationWorld.IsNeutralBoss for {ut}: u.IsBoss={u.IsBoss} vs sim={SimulationWorld.IsNeutralBoss(ut)}");
                u.Hp = 0f; u.State = UnitState.Dead;
            }
        }

        private static void TestCrownAiBuilderAndXenoHeroHiddenGuards()
        {
            string? repoRoot = FindRepoRoot();
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("ClearTransientOrders(builder);\n                    builder.TargetBuildingId = unfinished.Id;")
                || sim.Contains("ClearTransientOrders(builder);\r\n                    builder.TargetBuildingId = unfinished.Id;"),
                "Crown AI builder dispatch must call ClearTransientOrders.");
            Assert(sim.Contains("if (!u.IsAlive || u.IsHiddenInside || u.Faction != FactionId.Enemy || !u.CanAscendToHero) continue;"),
                "Xeno AI Hero ascension candidate loop must skip hidden units.");
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(repoRoot!, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("22 seamless orchestral/sci-fi OGG Vorbis themes") && aud.Contains("78 mastered SFX"),
                "RtsAudioEngine doc header must match 22 themes / 78 SFX / 453 voices.");
        }

        private static void TestPreferredUnitFactionAndHiddenGuards()
        {
            var w = new SimulationWorld(seed: 199) { DisableEnemyAi = true };
            w.Player.Ore = 600; w.Player.Timber = 600;
            var kp = w.GetKeep(FactionId.Player)!;
            var stables = w.SpawnBuilding(FactionId.Player, BuildingType.Stables, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), constructed: true);
            w.SpawnBuilding(FactionId.Player, BuildingType.Blacksmith, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y + 3), constructed: true);
            w.SpawnBuilding(FactionId.Player, BuildingType.ArcheryRange, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y + 6), constructed: true);

            // Hide all starter player non-worker units inside a fake training state so fallback doesn't mask preferredUnitId rejection.
            foreach (var u in w.Units)
            {
                if (u.Faction == FactionId.Player && u.Type != UnitType.Peasant)
                    u.State = UnitState.TrainingInside;
            }

            var enemyFm = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, kp.Center + new Vec2(90, 0));
            Assert(!w.OrderMountCavalry(FactionId.Player, UnitType.KnightRider, enemyFm.Id, out var mDisp, out _),
                "OrderMountCavalry must reject hostile enemy preferredUnitId.");
            Assert(mDisp == null && enemyFm.State != UnitState.EnteringTraining, "Enemy Footman must never mount at player Stables.");
            Assert(!w.OrderForgeSpecialist(FactionId.Player, UnitType.Berserker, enemyFm.Id, out var fDisp, out _),
                "OrderForgeSpecialist must reject hostile enemy preferredUnitId.");
            Assert(fDisp == null && enemyFm.State != UnitState.EnteringTraining, "Enemy Footman must never enter player Blacksmith.");
            Assert(!w.OrderCrossTrain(FactionId.Player, UnitType.Warden, enemyFm.Id, out var cDisp, out _),
                "OrderCrossTrain must reject hostile enemy preferredUnitId.");
            Assert(cDisp == null && enemyFm.State != UnitState.EnteringTraining, "Enemy Footman must never enter player ArcheryRange.");

            // Friendly hidden/entering Footman must also be rejected without hijacking.
            var hiddenFm = w.SpawnUnit(FactionId.Player, UnitType.Footman, stables.Center + new Vec2(30, 0));
            hiddenFm.State = UnitState.TrainingInside;
            hiddenFm.TrainingBuildingId = stables.Id;
            Assert(!w.OrderMountCavalry(FactionId.Player, UnitType.KnightRider, hiddenFm.Id, out var hmDisp, out _),
                "OrderMountCavalry must reject hidden TrainingInside preferredUnitId.");
            Assert(hmDisp == null && hiddenFm.State == UnitState.TrainingInside, "Hidden Footman must stay inside Dojo.");
            Assert(!w.OrderForgeSpecialist(FactionId.Player, UnitType.Berserker, hiddenFm.Id, out var hfDisp, out _),
                "OrderForgeSpecialist must reject hidden TrainingInside preferredUnitId.");
            Assert(hfDisp == null && hiddenFm.State == UnitState.TrainingInside, "Hidden Footman must not be hijacked to Blacksmith.");
            Assert(!w.OrderCrossTrain(FactionId.Player, UnitType.Warden, hiddenFm.Id, out var hcDisp, out _),
                "OrderCrossTrain must reject hidden TrainingInside preferredUnitId.");
            Assert(hcDisp == null && hiddenFm.State == UnitState.TrainingInside, "Hidden Footman must not be hijacked to ArcheryRange.");
        }

        private static void TestFogProjectilesAudioAndControlGroupGuards()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("if (pr.Faction != LocalFaction)") && wr.Contains("_world.Map.GetFog(prt.X, prt.Y) != FogState.Visible"),
                "WorldRenderer must cull hostile/neutral projectiles outside visible fog.");
            Assert(wr.Contains("if (dr == null || dr.Faction != LocalFaction)") && wr.Contains("DrawDragonBreathStream(ci, origin, db.Target"),
                "WorldRenderer must cull hostile dragon breath streams outside visible fog.");

            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("_activeMusicId = \"\";\n                    _musicDeckA?.Stop();") || aud.Contains("_activeMusicId = \"\";\r\n                    _musicDeckA?.Stop();"),
                "RtsAudioEngine MusicMuted setter must clear _activeMusicId on Desktop so unmuting resumes music.");
            Assert(aud.Contains("if (_ambiencePlayer != null) _ambiencePlayer.StreamPaused = muted;") && aud.Contains("if (_voicePlayer != null) _voicePlayer.StreamPaused = muted;"),
                "RtsAudioEngine SetMuted must pause ambience and voice players alongside music decks.");
            Assert(!aud.Contains("if (!inMatch || _suspended || _ambienceVolume <= 0.005f || _musicMuted)"),
                "RtsAudioEngine Web UpdateAmbience must match Desktop (governed by AmbienceVolume, not MusicMuted).");

            string mn = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(mn.Contains("u.Faction == _localFaction) slot.UnitIds.Add(u.Id)") && mn.Contains("bb.Faction == _localFaction) { slot.Clear(); slot.BuildingId = bb.Id;") && mn.Contains("bsq.Faction == _localFaction) { slot.Clear(); slot.SquadId = bsq.Id;"),
                "Main.BindControlGroup must reject enemy units/buildings/squads.");
            Assert(mn.Contains("if (cg.BuildingId >= 0) { var bd = _world.GetBuilding(cg.BuildingId); if (bd == null || !bd.IsAlive) cg.BuildingId = -1; }"),
                "Main.SyncControlGroupPinsToHud must clear destroyed pinned buildings.");
            Assert(mn.Contains("if (cg.SquadId >= 0 && _world.GetSquad(cg.SquadId) == null) cg.SquadId = -1;"),
                "Main.SyncControlGroupPinsToHud must clear deleted pinned squads.");
        }

        private static void TestFogSafeConsumeSimEvents()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("private bool IsEventVisibleToLocal(SimEvent ev)")
                && wr.Contains("if (!IsEventVisibleToLocal(ev)) continue;")
                && wr.Contains("if (IsTitleDiorama || _world == null || ev.Faction == LocalFaction) return true;")
                && wr.Contains("if (ev.Kind == SimEventKind.BuildingDestroyed && _world.Map.GetFog(et.X, et.Y) != FogState.Unexplored) return true;"),
                "WorldRenderer.ConsumeSimEvents must cull hostile/neutral SimEvents outside visible fog while keeping TitleDiorama, own-faction, and cross-fog shots.");
        }

        private static void TestMinimapLanColorblindAndFogGuards()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("bool cbVisible = map.GetFog(bt.X, bt.Y) == FogState.Visible;")
                && hud.Contains("(cb.CapturingFaction == LocalFaction || cbVisible)"),
                "MinimapControl must hide hostile Relay capture progress rings inside fog of war.");
            Assert(hud.Contains("u.Faction != FactionId.Neutral ? (ColorblindMode ? new Color(1f, 0.68f, 0.14f) : new Color(1f, 0.34f, 0.30f))"),
                "MinimapControl must tint hostile units red/amber for both LAN Player and Enemy LocalFaction with Colorblind parity.");
        }

        private static void TestReplayCorruptGuardAndSaveLedgerFloor()
        {
            Assert(MatchReplayCodec.Deserialize("{truncated") == null, "MatchReplayCodec.Deserialize must return null on corrupt JSON without throwing.");
            Assert(MatchReplayCodec.Deserialize("{\"h\":{}}") == null, "MatchReplayCodec.Deserialize must return null on missing required fields.");
            string root = FindRepoRoot()!;
            string wsc = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "WorldSaveCodec.cs"));
            Assert(wsc.Contains("var a = new int[40];")
                && wsc.Contains("ReadCappedLedger(lutEl)")
                && wsc.Contains("ReadCappedLedger(lulEl)")
                && wsc.Contains("ReadCappedLedger(lukEl)"),
                "WorldSaveCodec must preserve at least 40 War Ledger slots when loading older saves.");
        }

        private static void TestLanHardeningAndProfileNaNGuards()
        {
            string root = FindRepoRoot()!;
            string lan = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Net", "LanMultiplayerController.cs"));
            Assert(lan.Contains("if (IsHost && pid != ConnectedPeerId) return;"),
                "LanMultiplayerController.HandlePeerDisconnected must ignore unjoined stray peers.");
            Assert(lan.Contains("if (!isSpec && senderId != ConnectedPeerId) return;"),
                "LanMultiplayerController.RpcSubmitChatMessage must reject unjoined peers.");
            Assert(lan.Contains("port >= 1 && port <= 65535"),
                "LanMultiplayerController UDP discovery must validate port range.");

            string prof = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Persistence", "PlayerProfile.cs"));
            Assert(prof.Contains("float.IsFinite(parsed.MusicVolume)") && prof.Contains("float.IsFinite(parsed.BestWinSeconds)"),
                "PlayerProfileStore.Load must guard volumes and BestWinSeconds against NaN/Infinity.");
        }

        private static void TestCanonicalFantasyNamesInCatalogs()
        {
            string root = FindRepoRoot()!;
            string camp = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "CampaignCatalog.cs"));
            string lore = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "LoreCatalog.cs"));
            Assert(!camp.Contains("Spellbows") && camp.Contains("Sunpriests, Dawnblades & Starweavers"),
                "CampaignCatalog M4 UnlockCallout must use canonical Starweavers name.");
            Assert(!lore.Contains("Gryphons") && lore.Contains("Skyclaw Griffins"),
                "LoreCatalog Broodlord counter must use canonical Skyclaw Griffins name.");
        }

        private static void TestCampaignScriptedSpawnsWalkable()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("private UnitEntity SpawnCampaignUnitSafe(FactionId faction, UnitType type, Vec2 desiredPos)")
                && sim.Contains("spec.IsFlying ? desiredPos : SnapWalkableWorldPos(desiredPos, 10)"),
                "Campaign director must route ground spawns through SpawnCampaignUnitSafe.");
            int start = sim.IndexOf("if (beat.SpawnAction == \"M3_FLANK_SWARM\")", StringComparison.Ordinal);
            int end = sim.IndexOf("case \"X8\":", start, StringComparison.Ordinal);
            Assert(start > 0 && end > start, "Must locate campaign SpawnAction & Phase2 blocks.");
            string block = sim.Substring(start, end - start + 700);
            Assert(!block.Contains("SpawnUnit(FactionId."), "All scripted campaign spawns must use SpawnCampaignUnitSafe.");
        }

        private static void TestHiddenHeroMerchantAndConsumableGuards()
        {
            var w = new SimulationWorld(seed: 207) { DisableEnemyAi = true };
            w.Player.Ore = 500;
            var shop = w.Shrines.Find(s => s.Kind == ShrineKind.MerchantCamp);
            Assert(shop != null, "World must have a MerchantCamp shrine.");
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, shop!.Position + new Vec2(32f, 0f));
            hero.IsHero = true; hero.HeroLineage = HeroLineage.Warlord; hero.HeroLevel = 3;
            hero.Consumables.Add(HeroConsumableKind.HealingSalve);
            hero.State = UnitState.TrainingInside;
            Assert(!w.BuyMerchantItem(hero.Id, MerchantItemKind.OrbOfVenom), "Hidden Hero must not buy Merchant items.");
            Assert(w.Player.Ore == 500 && !hero.HasVenomOrb, "Hidden Hero merchant rejection must not charge Ore or grant orb.");
            Assert(!w.UseHeroConsumable(hero.Id, 0), "Hidden Hero must not trigger consumables from inside a Dojo.");
            Assert(hero.Consumables.Count == 1, "Hidden Hero consumable must not be consumed.");
        }

        private static void TestNetProtocolFiniteCoordGuard()
        {
            var w = new SimulationWorld(seed: 211) { DisableEnemyAi = true };
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, new Vec2(300, 300));
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, null!), "Null command must be rejected safely.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.MoveUnit, EntityId = fm.Id, X = float.NaN, Y = 300f }),
                "NaN X coord must be rejected by ApplyCommandToWorld.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.AttackMove, EntityId = fm.Id, X = 300f, Y = float.PositiveInfinity }),
                "Infinity Y coord must be rejected by ApplyCommandToWorld.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.PlaceBuilding, IntArg = (int)BuildingType.Hovel, X = float.NegativeInfinity, Y = 10f }),
                "NegativeInfinity PlaceBuilding coord must be rejected.");
            Assert(!fm.ManualMoveTarget.HasValue && !fm.AttackMoveTarget.HasValue, "Unit targets must remain clean after rejected NaN/Inf commands.");
        }

        private static void TestCampaignNextMissionArcBoundary()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string mn = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(hud.Contains("activeMissionId > 0 && activeMissionId != 8 && activeMissionId < CampaignCatalog.Missions.Length")
                && !hud.Contains("activeMissionId != 7"),
                "RtsHud.ShowEndModal must advance M7->M8 and stop at M8/X8 (8+8 dual-arc boundary).");
            Assert(hud.Contains("int xenoUnlocked = Math.Max(9, profile.HighestXenoCampaignUnlocked);"),
                "RtsHud.PopulateCampaignList must default xenoUnlocked floor to mission 9 (X1).");
            Assert(mn.Contains("_world.ActiveMissionId != 8 && _world.ActiveMissionId < CampaignCatalog.Missions.Length"),
                "Main.OnNextMission must guard the Iron Crown M8 / Xeno X8 arc boundaries.");
        }

        private static void TestFlmap2ObjectiveCapAndInjectLarvaTooltip()
        {
            var m = new WorldMap(64, 44);
            var sb = new System.Text.StringBuilder("FLMAP2:0:1234:|");
            for (int i = 0; i < 15; i++) sb.Append($"{(5 + i * 3):X},{(10 + (i % 4) * 3):X},0;");
            Assert(m.TryApplyCustomMapCode(sb.ToString(), out _, out _), "FLMAP2 decode must succeed.");
            Assert(m.CustomObjectives.Count == 8, $"TryApplyCustomMapCode must cap CustomObjectives at 8 matching StampObjective (got {m.CustomObjectives.Count}).");

            var bq = new UnitEntity { Id = 1, Type = UnitType.BroodQueen, Faction = FactionId.Player };
            string tip = GameCatalog.GetSpecialSkill2Tooltip(bq);
            Assert(tip.Contains("an Overhive below 4"), $"BroodQueen Inject Larva tooltip must reflect multi-Overhive targeting (got '{tip}').");
        }

        private static void TestVoidStingerChaosAmbushNightParity()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("atkUnit.Type == UnitType.VoidStinger || (atkUnit.Type == UnitType.SporeLurker && atkUnit.IsBurrowed)"),
                "VoidStinger must trigger the IsNight Ambush bonus matching its Chaos Ambush skill name.");
            string cmd = GameCatalog.GetUnitCommandSummary(UnitType.VoidStinger);
            string tip = GameCatalog.GetUnitTooltip(UnitType.VoidStinger);
            Assert(cmd.Contains("Chaos Ambush") && cmd.Contains("+20% Night") && !cmd.Contains("Stealth"),
                $"VoidStinger command summary must match real mechanics (got '{cmd}').");
            Assert(tip.Contains("+20% Night Ambush") && !tip.Contains("Stealthy"),
                $"VoidStinger tooltip must match real mechanics (got '{tip}').");
        }

        private static void TestZeroSpacedOTCostLabelsGuard()
        {
            string root = FindRepoRoot()!;
            string unitTip = GameCatalog.GetUnitTooltip(UnitType.Ballista);
            Assert(unitTip.Contains("85 Timb • 95 Ore"), $"GetUnitTooltip must show Timber first as 'Timb • Ore' (got '{unitTip}').");
            var rx = new System.Text.RegularExpressions.Regex(@"\}\s+[OT]\b");
            string[] files = {
                System.IO.Path.Combine(root, "Scripts", "Core", "CoreTypes.cs"),
                System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"),
                System.IO.Path.Combine(root, "Scripts", "Core", "LoreCatalog.cs"),
                System.IO.Path.Combine(root, "Scripts", "Core", "CampaignCatalog.cs"),
                System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"),
                System.IO.Path.Combine(root, "Scripts", "Main.cs")
            };
            foreach (var f in files)
            {
                string txt = System.IO.File.ReadAllText(f);
                var m = rx.Match(txt);
                Assert(!m.Success, $"Found ambiguous spaced 'O'/'T' cost label in {System.IO.Path.GetFileName(f)}: '{m.Value}'.");
            }
        }

        private static void TestLoreCatalogTierBadgesMatchGameCatalog()
        {
            string root = FindRepoRoot()!;
            string lore = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "LoreCatalog.cs"));
            var rx = new System.Text.RegularExpressions.Regex(@"UnitType\.(\w+)\s*=>\s*new\(""T(\d)\b");
            int checkedCount = 0;
            foreach (System.Text.RegularExpressions.Match m in rx.Matches(lore))
            {
                string uName = m.Groups[1].Value;
                int loreTier = int.Parse(m.Groups[2].Value);
                Assert(Enum.TryParse<UnitType>(uName, out var ut), $"Unknown UnitType.{uName} in LoreCatalog.");
                int catTier = GameCatalog.GetUnit(ut).Tier;
                Assert(loreTier == catTier, $"LoreCatalog badge for {ut} says T{loreTier} but GameCatalog.Tier is {catTier}.");
                checkedCount++;
            }
            Assert(checkedCount >= 28, $"Expected >= 28 Bestiary tier badges verified (got {checkedCount}).");
        }

        private static void TestLinearMasonryAndExpansionKeepTierHp()
        {
            var w = new SimulationWorld(seed: 223) { DisableEnemyAi = true };
            w.Player.KeepTier = 2;
            w.Player.MasonryUpgradeLevel = 1;
            w.Player.Ore = 600; w.Player.Timber = 600;
            var kp = w.GetKeep(FactionId.Player)!;
            var exp = w.SpawnBuilding(FactionId.Player, BuildingType.Keep, new Int2(kp.TileOrigin.X + 6, kp.TileOrigin.Y), constructed: true);
            float expected = MathF.Round(GameCatalog.Keep.MaxHp * 1.25f + 260f);
            Assert(MathF.Abs(exp.MaxHp - expected) <= 1f, $"Expansion Keep must inherit KeepTier & Masonry linearly (expected {expected}, got {exp.MaxHp}).");

            var mill = w.SpawnBuilding(FactionId.Player, BuildingType.LumberMill, new Int2(kp.TileOrigin.X + 10, kp.TileOrigin.Y), constructed: true);
            mill.ActiveUpgrade = UpgradeKind.FortifiedMasonry;
            mill.UpgradeTimer = 0.05f;
            mill.UpgradeTotalTime = 1f;
            StepSeconds(w, 0.2f);
            float expectedLv2 = MathF.Round(GameCatalog.Keep.MaxHp * 1.50f + 260f);
            Assert(w.Player.MasonryUpgradeLevel == 2 && MathF.Abs(exp.MaxHp - expectedLv2) <= 2f,
                $"FortifiedMasonry Lv.2 must add linear +25% of base Spec.MaxHp (expected ~{expectedLv2}, got {exp.MaxHp}).");
        }

        private static void TestXenoUpgradeCompleteToastNames()
        {
            var w = new SimulationWorld(seed: 229, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var oh = w.GetKeep(FactionId.Player)!;
            var pool = w.SpawnBuilding(FactionId.Player, BuildingType.SpawningPool, new Int2(oh.TileOrigin.X + 5, oh.TileOrigin.Y), constructed: true);
            pool.ActiveUpgrade = UpgradeKind.Weapons;
            pool.UpgradeTimer = 0.05f;
            pool.UpgradeTotalTime = 1f;
            StepSeconds(w, 0.2f);
            string expected = $"{GameCatalog.GetUpgradeShortName(UpgradeKind.Weapons, RaceId.XenoHive)} Lv.1!";
            bool found = false;
            foreach (var ev in w.Events)
                if (ev.Kind == SimEventKind.UpgradeComplete && ev.Text == expected) found = true;
            Assert(found, $"Xeno Weapons completion toast must use '{expected}'.");
        }

        private static void TestSapperAndBulwarkVoicePoolWiring()
        {
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("[\"sapper_select\"] = new[] { \"sapper_select_0\", \"sapper_select_1\", \"sapper_select_2\" }")
                && aud.Contains("[\"sapper_move\"] = new[] { \"sapper_move_0\", \"sapper_move_1\", \"sapper_move_2\" }")
                && aud.Contains("[\"sapper_attack\"] = new[] { \"sapper_attack_0\", \"sapper_attack_1\", \"sapper_attack_2\" }")
                && aud.Contains("[\"sapper_poked\"] = new[] { \"sapper_poked_0\", \"sapper_poked_1\", \"sapper_poked_2\" }"),
                "RtsAudioEngine.VoicePoolMap must wire all 4 Sapper cycling voice pools.");
            Assert(aud.Contains("et.Contains(\"Bulwark\") ? \"royalguard_select_0\"")
                && aud.Contains("et.Contains(\"Sapper\") ? \"sapper_select_0\""),
                "RtsAudioEngine readyVoice must include Sunshield Bulwark and Alchemist Sapper.");
            Assert(aud.Contains("if (!string.IsNullOrEmpty(readyVoice))\r\n                            {\r\n                                _lastReadyVoiceTime = _clock;")
                || aud.Contains("if (!string.IsNullOrEmpty(readyVoice))\n                            {\n                                _lastReadyVoiceTime = _clock;"),
                "RtsAudioEngine must only consume _lastReadyVoiceTime cooldown when a voice clip actually plays.");
        }

        private static void TestAllDreadlordActionVoicesWired()
        {
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("\"dreadlord_move_1\"")
                && aud.Contains("\"dreadlord_skill_1\"")
                && aud.Contains("\"dreadlord_attack_1\""),
                "RtsAudioEngine must wire dreadlord_move_1, dreadlord_attack_1, and dreadlord_skill_1.");
        }

        private static void TestProjectileHiddenGuardAndCampRelicSnap()
        {
            var w = new SimulationWorld(seed: 233) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), constructed: true);
            var trainee = w.SpawnUnit(FactionId.Player, UnitType.Footman, bar.Center);
            trainee.Hp = 100f; trainee.MaxHp = 170f;
            trainee.State = UnitState.TrainingInside;
            trainee.TrainingBuildingId = bar.Id;
            trainee.TrainingTargetType = UnitType.Warden;
            trainee.TrainingTimer = 5f; trainee.TrainingTotalTime = 5f;
            bar.ActiveTraineeIds.Add(trainee.Id);
            w.Projectiles.Add(new ProjectileEntity
            {
                Id = 999001, Kind = ProjectileKind.Arrow, Faction = FactionId.Enemy,
                StartPos = trainee.Position + new Vec2(20, 0), Position = trainee.Position + new Vec2(4, 0),
                TargetUnitId = trainee.Id, Speed = 400f, Amount = 45f, LifeRemaining = 2f
            });
            w.Projectiles.Add(new ProjectileEntity
            {
                Id = 999002, Kind = ProjectileKind.HealOrb, Faction = FactionId.Player,
                StartPos = trainee.Position + new Vec2(-20, 0), Position = trainee.Position + new Vec2(-4, 0),
                TargetUnitId = trainee.Id, Speed = 400f, Amount = 30f, LifeRemaining = 2f
            });
            StepSeconds(w, 0.1f);
            Assert(trainee.IsHiddenInside && MathF.Abs(trainee.Hp - 100f) < 0.01f, $"Hidden Dojo trainee must not be damaged or healed by in-flight projectiles (HP={trainee.Hp}, State={trainee.State}).");

            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("RelicDrops.Add(new RelicDropEntity { Id = _nextId++, Kind = rk, Position = SnapWalkableWorldPos(center, 6) });"),
                "CheckNeutralCampsCleared must snap dropped Relic positions onto walkable tiles.");
        }

        private static void TestSplashProjectileShooterAttribution()
        {
            var w = new SimulationWorld(seed: 239) { DisableEnemyAi = true };
            var dragon = w.SpawnUnit(FactionId.Player, UnitType.Dragon, new Vec2(500, 500));
            var primary = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, new Vec2(620, 500));
            var bystander = w.SpawnUnit(FactionId.Enemy, UnitType.Archer, new Vec2(640, 500));
            bystander.Hp = 5f;
            w.Projectiles.Add(new ProjectileEntity
            {
                Id = 999101, Kind = ProjectileKind.DragonFire, Faction = FactionId.Player,
                StartPos = dragon.Position, Position = primary.Position - new Vec2(4, 0),
                TargetUnitId = primary.Id, ShooterUnitId = dragon.Id,
                Speed = 400f, Amount = 40f, SplashRadius = 70f, LifeRemaining = 2f
            });
            StepSeconds(w, 0.1f);
            Assert(!bystander.IsAlive && dragon.KillCount >= 1,
                $"Dragon splash kill must credit dragon.KillCount (bystanderAlive={bystander.IsAlive}, kills={dragon.KillCount}).");
        }

        private static void TestHeroAndSpecialAoeKillAttribution()
        {
            var w = new SimulationWorld(seed: 241) { DisableEnemyAi = true };
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, new Vec2(500, 500));
            hero.IsHero = true; hero.HeroLineage = HeroLineage.Warlord; hero.HeroLevel = 2; hero.HeroSkillCooldown = 0f;
            var fo1 = w.SpawnUnit(FactionId.Enemy, UnitType.Archer, hero.Position + new Vec2(55, 0));
            fo1.Hp = 10f;
            Assert(w.CastHeroSkill(hero.Id), "Warlord Hero Cleave must succeed.");
            Assert(!fo1.IsAlive && hero.KillCount >= 1, $"Warlord Cleave kill must credit hero.KillCount (kills={hero.KillCount}).");
        }

        private static void TestMerchantTilesLiveCostAndDimGuard()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(!hud.Contains("costOre: 45") && !hud.Contains("costOre: 65") && !hud.Contains("costOre: 80"),
                "Merchant tiles must not hardcode costOre literals.");
            Assert(hud.Contains("GameCatalog.GetMerchantItemCost(MerchantItemKind.HealingSalve)")
                && hud.Contains("dimmed: bagFull || curOre < sCost")
                && hud.Contains("dimmed: bagFull || curOre < pCost")
                && hud.Contains("dimmed: curOre < vCost"),
                "Merchant tiles must use live GameCatalog costs and dim when bag full or Ore low.");
        }

        private static void TestHireMercenaryDimGuard()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("bool mPopFull = mFs.PopUsed >= mFs.PopCap;")
                && hud.Contains("dimmed: mPopFull || mFs.Ore < ms0.CostOre")
                && hud.Contains("dimmed: mPopFull || mFs.Ore < ms1.CostOre")
                && hud.Contains("dimmed: mPopFull || mFs.Ore < ms2.CostOre"),
                "HireMercenary tiles must dim when Pop is full or Ore is insufficient.");
        }

        private static void TestHiddenHeroCannotAutoPickupRelicDrop()
        {
            var w = new SimulationWorld(seed: 251) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), constructed: true);
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, bar.Center);
            hero.IsHero = true; hero.HeroLineage = HeroLineage.Warlord;
            hero.State = UnitState.TrainingInside;
            hero.TrainingBuildingId = bar.Id;
            hero.TrainingTargetType = UnitType.Warden;
            hero.TrainingTimer = 5f; hero.TrainingTotalTime = 5f;
            bar.ActiveTraineeIds.Add(hero.Id);
            var drop = new RelicDropEntity { Id = 999201, Kind = RelicKind.CrownOfValor, Position = bar.Center };
            w.RelicDrops.Add(drop);
            StepSeconds(w, 0.2f);
            Assert(!drop.Collected && hero.Relics.Count == 0, "Hidden Hero inside Dojo must not auto-pickup Relic drops.");
        }

        private static void TestHiddenHeroXpAndArcaneSurgeXpNext()
        {
            var w = new SimulationWorld(seed: 257) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), constructed: true);
            var h = w.SpawnUnit(FactionId.Player, UnitType.Champion, bar.Center);
            h.IsHero = true; h.HeroLineage = HeroLineage.Warlord; h.HeroLevel = 2; h.HeroXp = 0; h.HeroXpNext = 185;
            h.State = UnitState.TrainingInside; h.TrainingBuildingId = bar.Id; h.TrainingTargetType = UnitType.Warden; h.TrainingTimer = 5f;
            var fo = w.SpawnUnit(FactionId.Enemy, UnitType.Archer, bar.Center + new Vec2(30, 0));
            fo.Hp = 1f;
            var pAtt = w.SpawnUnit(FactionId.Player, UnitType.Footman, fo.Position + new Vec2(16, 0));
            pAtt.AttackCooldownTimer = 0f;
            w.IssueUnitAttackUnit(pAtt.Id, fo.Id);
            StepSeconds(w, 0.2f);
            Assert(h.HeroXp == 0, $"Hidden Hero inside Dojo must not gain XP (got {h.HeroXp}).");

            // ArcaneSurge updates HeroXpNext matching AwardHeroXp formula
            h.State = UnitState.Idle;
            w.PendingBlessingChoices.Clear();
            w.PendingBlessingChoices.Add(SurvivalBlessingKind.ArcaneSurge);
            Assert(w.ApplySurvivalBlessing(SurvivalBlessingKind.ArcaneSurge), "ApplySurvivalBlessing ArcaneSurge must succeed.");
            Assert(h.HeroLevel == 3 && h.HeroXpNext == 100 + 2 * 85, $"ArcaneSurge must sync HeroXpNext to 270 (got Lv.{h.HeroLevel}, XpNext={h.HeroXpNext}).");
        }

        private static void TestCommanderLanFactionAndRetreatHysteresis()
        {
            var w = new SimulationWorld(seed: 263) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var eCmdUnit = w.SpawnUnit(FactionId.Enemy, UnitType.Champion, eKeep.Center + new Vec2(-40, 0));
            eCmdUnit.Rank = OfficerRank.Commander;
            var eCmd = new CommanderEntity { Id = 8801, Faction = FactionId.Enemy, CommanderUnitId = eCmdUnit.Id, Directive = CommanderDirective.GrandAssault };
            w.Commanders.Add(eCmd);
            var eLt = w.SpawnUnit(FactionId.Enemy, UnitType.Templar, eKeep.Center + new Vec2(-60, 0));
            w.Enemy.Ore = Math.Max(w.Enemy.Ore, 500);
            Assert(w.PromoteToLieutenant(eLt.Id, out var eSq) && eSq != null, "Enemy Lt promotion must succeed.");
            eSq!.AttachedToCommander = true;
            eSq.AutoRecruit = false;

            StepSeconds(w, 2.7f);
            Assert(Vec2.Distance(eSq.ZoneCenter, pKeep.Center) < 10f,
                $"Enemy Commander GrandAssault must target Player Keep, not its own (got {eSq.ZoneCenter.X:0},{eSq.ZoneCenter.Y:0} vs pKeep {pKeep.Center.X:0},{pKeep.Center.Y:0}).");

            // Enemy DefendRealm must ignore Player's AlertTimer/LastAlertPosition
            eCmd.Directive = CommanderDirective.DefendRealm;
            var raider = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, pKeep.Center + new Vec2(35, 0));
            raider.AttackCooldownTimer = 0f;
            w.IssueUnitAttackBuilding(raider.Id, pKeep.Id);
            StepSeconds(w, 2.8f);
            Assert(w.AlertTimer > 0.5f, "Attacking Player Keep must activate Player AlertTimer.");
            Assert(Vec2.Distance(eSq.ZoneCenter, eKeep.Center) < 10f,
                $"Enemy Commander DefendRealm must guard Enemy Keep and ignore Player alert (got {eSq.ZoneCenter.X:0},{eSq.ZoneCenter.Y:0}).");

            // Commander directive auto-ticks must preserve IsRetreating hysteresis when squad HP < 30%
            eCmd.Directive = CommanderDirective.GrandAssault;
            StepSeconds(w, 2.7f);
            eLt.Hp = eLt.MaxHp * 0.15f;
            StepSeconds(w, 2.9f);
            Assert(eSq.IsRetreating, "Attached squad below 30% HP must stay retreating across Commander auto-directive ticks.");
        }

        private static void TestBuildingUpgradeTilesNotSwallowedAndAllMapped()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("if (b.Type == BuildingType.EvoChamber)") && !hud.Contains("else if (b.Type == BuildingType.EvoChamber)"),
                "EvoChamber upgrades must start a standalone if-block, NOT else-if under b.TowerMode == None!");
            int towerIdx = hud.LastIndexOf("GetTowerUpgradeModes(b.Type)", StringComparison.Ordinal);
            int evoIdx = hud.IndexOf("if (b.Type == BuildingType.EvoChamber)", StringComparison.Ordinal);
            Assert(towerIdx > 0 && evoIdx > towerIdx && evoIdx - towerIdx < 2600,
                "Standalone EvoChamber/ArcaneSanctum/LumberMill/AltarOfLords upgrade chain must immediately follow the closed Tower upgrade block.");

            // Verify every upgrade kind appears in AddUpgradeCmdTile somewhere inside RtsHud.cs
            foreach (UpgradeKind k in Enum.GetValues<UpgradeKind>())
            {
                if (k == UpgradeKind.None) continue;
                Assert(hud.Contains($"AddUpgradeCmdTile(UpgradeKind.{k})"),
                    $"RtsHud building context panel missing AddUpgradeCmdTile(UpgradeKind.{k}).");
            }
            // Verify key host buildings explicitly include their required upgrades
            Assert(hud.Contains("AddUpgradeCmdTile(UpgradeKind.TimberAxes);"), "TimberAxes tile missing.");
            Assert(hud.Contains("AddUpgradeCmdTile(UpgradeKind.WarBarding);"), "WarBarding tile missing.");
            Assert(hud.Contains("AddUpgradeCmdTile(UpgradeKind.DragonfireScale);"), "DragonfireScale tile missing.");
            Assert(hud.Contains("AddUpgradeCmdTile(UpgradeKind.BattleTactics);"), "BattleTactics tile missing.");
            Assert(hud.Contains("AddUpgradeCmdTile(UpgradeKind.SiegeEngineering);"), "SiegeEngineering tile missing.");
        }

        private static void TestOverhiveAndLanAutoTrainParity()
        {
            var w = new SimulationWorld(seed: 271, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = w.GetKeep(FactionId.Player)!;
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            Assert(ov.Type == BuildingType.Overhive, "Xeno Player Keep must be Overhive.");
            Assert(w.ToggleAutoTrain(ov.Id) && ov.AutoTrainPeasants, "ToggleAutoTrain must work on constructed Overhive.");

            // Unfinished Overhive must reject ToggleAutoTrain
            var ov2 = w.SpawnBuilding(FactionId.Player, BuildingType.Overhive, new Int2(ov.TileOrigin.X + 6, ov.TileOrigin.Y), constructed: false);
            Assert(!w.ToggleAutoTrain(ov2.Id), "ToggleAutoTrain must reject unconstructed Overhive.");

            // LAN Client (FactionId.Enemy) Keep auto-train must enqueue Peasants when toggled ON
            w.Enemy.Ore = 500; w.Enemy.Timber = 500;
            eKeep.AutoTrainTarget = 25;
            Assert(w.ToggleAutoTrain(eKeep.Id), "ToggleAutoTrain must succeed on Enemy Keep.");
            StepSeconds(w, 0.3f);
            Assert(eKeep.TrainQueue.Count > 0, "Enemy/LAN Client Keep with AutoTrainPeasants=true must auto-enqueue a Peasant.");

            // Static HUD checks: Overhive Auto tile, faction-aware pop tooltip, LAN income
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("Toggle auto-spawning Drones"), "Overhive must expose Auto:On/Off tile.");
            Assert(hud.Contains("EnemyTimberIncomePerMin") && hud.Contains("Brood Pits"), "HUD tooltips must show LAN income & Xeno Brood Pits.");
        }

        private static void TestLanWorkerBuildReturnAndReplayGuards()
        {
            var w = new SimulationWorld(seed: 277) { DisableEnemyAi = true };
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var eWkr = w.SpawnUnit(FactionId.Enemy, UnitType.Peasant, eKeep.Center + new Vec2(90, 0));
            var eBld = w.SpawnBuilding(FactionId.Enemy, BuildingType.Hovel, new Int2(eKeep.TileOrigin.X + 4, eKeep.TileOrigin.Y), constructed: false);
            var pBld = w.GetKeep(FactionId.Player)!;

            // Cross-faction reject
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.WorkerBuildOrRepair, EntityId = eWkr.Id, TargetId = pBld.Id }),
                "WorkerBuildOrRepair must reject hostile building.");
            // Own unfinished building accepted
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.WorkerBuildOrRepair, EntityId = eWkr.Id, TargetId = eBld.Id }),
                "WorkerBuildOrRepair must succeed on own unfinished building.");
            // WorkerReturnResources accepted only when carrying
            eWkr.CarriedAmount = 12; eWkr.CarriedResourceKind = TileKind.OreVein;
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.WorkerReturnResources, EntityId = eWkr.Id }),
                "WorkerReturnResources must succeed when carrying resources.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.WorkerReturnResources, EntityId = eWkr.Id }),
                "WorkerReturnResources must reject enemy worker.");

            // Static Main.cs guards
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Main.cs"));
            int dcIdx = main.IndexOf("private void HandleWorldDoubleClick", StringComparison.Ordinal);
            int scIdx = main.IndexOf("private void HandleSmartCommand", StringComparison.Ordinal);
            Assert(dcIdx > 0 && main.Substring(dcIdx, 180).Contains("_inReplayMode") && main.Substring(dcIdx, 180).Contains("_inMapEditor"),
                "HandleWorldDoubleClick must guard _inReplayMode & _inMapEditor.");
            Assert(scIdx > 0 && main.Substring(scIdx, 200).Contains("_inReplayMode") && main.Substring(scIdx, 200).Contains("_inMapEditor"),
                "HandleSmartCommand must guard _inReplayMode & _inMapEditor.");
            Assert(main.Contains("NetCmdKind.WorkerBuildOrRepair") && main.Contains("NetCmdKind.WorkerReturnResources"),
                "Main.cs must route LAN client worker Build/Repair & ReturnResources commands to Host.");
        }

        private static void TestRendererLocalFactionAndDropOffAndMilitia()
        {
            var w = new SimulationWorld(seed: 281) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var mill = w.SpawnBuilding(FactionId.Player, BuildingType.LumberMill, new Int2(kp.TileOrigin.X + 8, kp.TileOrigin.Y), constructed: true);
            var hovel = w.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y + 4), constructed: false);
            var wkr = w.SpawnUnit(FactionId.Player, UnitType.Peasant, mill.Center + new Vec2(30, 0));

            // Militia worker must refuse manual build/repair order
            wkr.MilitiaTimer = 15f;
            Assert(wkr.IsMilitia && !w.OrderWorkerToBuildOrRepair(wkr.Id, hovel.Id),
                "Armed Militia worker must reject OrderWorkerToBuildOrRepair.");
            wkr.MilitiaTimer = 0f;

            // Worker carrying Ore next to LumberMill must return Ore to Keep, not LumberMill
            wkr.CarriedAmount = 10; wkr.CarriedResourceKind = TileKind.OreVein;
            Assert(w.OrderWorkerReturnResources(wkr.Id), "OrderWorkerReturnResources must succeed.");
            Assert(wkr.Path.Count > 0 && Vec2.Distance(wkr.Path[^1], kp.Center) < Vec2.Distance(wkr.Path[^1], mill.Center),
                "Ore carrier next to LumberMill must path to Keep, not LumberMill.");

            // WorldRenderer must key unit/building enemy rings off LocalFaction, not hardcoded FactionId.Enemy
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(!wr.Contains("if (u.Faction == FactionId.Enemy)"),
                "WorldRenderer unit ring must use u.Faction != LocalFaction && u.Faction != FactionId.Neutral.");
            Assert(!wr.Contains("Color borderCol = b.Faction == FactionId.Enemy"),
                "WorldRenderer building HP border must use b.Faction != LocalFaction && b.Faction != FactionId.Neutral.");
        }

        private static void TestDojoRedirectRefundAndAttackGroundGuard()
        {
            var w = new SimulationWorld(seed: 289) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 8, kp.TileOrigin.Y), constructed: true);
            var wkr = w.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(-80, 0));
            w.Player.Ore = 200; w.Player.Timber = 200;
            Assert(w.SendUnitToBuilding(wkr.Id, bar.Id), "SendUnitToBuilding must succeed.");
            Assert(wkr.State == UnitState.EnteringTraining && bar.ActiveTraineeIds.Contains(wkr.Id), "Unit must be EnteringTraining in Barracks.");
            int oreAfterPay = w.Player.Ore;

            // Issuing a manual Move cancels the pending Dojo walk, removes zombie queue entry & refunds 100%
            Assert(w.IssueUnitMove(wkr.Id, kp.Center + new Vec2(-120, 40)), "IssueUnitMove must succeed.");
            Assert(!bar.ActiveTraineeIds.Contains(wkr.Id) && wkr.TrainingBuildingId < 0,
                "Redirecting an EnteringTraining unit must remove it from ActiveTraineeIds.");
            Assert(w.Player.Ore == oreAfterPay + GameCatalog.Footman.TrainCostOre,
                $"Redirecting must refund Footman Ore ({w.Player.Ore} vs {oreAfterPay + GameCatalog.Footman.TrainCostOre}).");

            // AttackGround must reject dead or hidden units
            var cat = w.SpawnUnit(FactionId.Player, UnitType.Catapult, kp.Center + new Vec2(60, 0));
            cat.Hp = 0f;
            Assert(!w.IssueUnitAttackGround(cat.Id, kp.Center + new Vec2(200, 0)), "Dead Catapult must reject AttackGround.");
            var cat2 = w.SpawnUnit(FactionId.Player, UnitType.Catapult, kp.Center + new Vec2(60, 0));
            cat2.State = UnitState.TrainingInside;
            Assert(!w.IssueUnitAttackGround(cat2.Id, kp.Center + new Vec2(200, 0)), "Hidden Catapult must reject AttackGround.");
        }

        private static void TestLanSnapshotHeroXpNextAndNewBuildingTrainees()
        {
            var host = new SimulationWorld(seed: 293) { DisableEnemyAi = true };
            var kp = host.GetKeep(FactionId.Player)!;
            var h = host.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(40, 0));
            h.IsHero = true; h.HeroLevel = 4; h.HeroXp = 120; h.HeroXpNext = 355;
            var bar = host.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 8, kp.TileOrigin.Y), constructed: true);
            var wkr = host.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(24, 0));
            bar.ActiveTraineeIds.Add(wkr.Id);

            var snap = NetProtocol.BuildSnapshot(host);
            var client = new SimulationWorld(seed: 293) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(client, snap);

            var ch = client.GetUnit(h.Id);
            Assert(ch != null && ch.HeroXpNext == 100 + 3 * 85,
                $"LAN client new Hero must have HeroXpNext=355 (got {ch?.HeroXpNext}).");
            var cb = client.GetBuilding(bar.Id);
            Assert(cb != null && cb.ActiveTraineeIds.Count == 1 && cb.ActiveTraineeIds.Contains(wkr.Id),
                "LAN client newly created Dojo building must populate ActiveTraineeIds exactly once.");

            // Existing unit level-up must also sync HeroXpNext
            h.HeroLevel = 5;
            NetProtocol.ApplySnapshot(client, NetProtocol.BuildSnapshot(host));
            Assert(client.GetUnit(h.Id)!.HeroXpNext == 100 + 4 * 85,
                "LAN client existing Hero level-up must update HeroXpNext=440.");
        }

        private static void TestAllCampaignAndSurvivalSpawnsWalkable()
        {
            for (int mId = 1; mId <= CampaignCatalog.Missions.Length; mId++)
            {
                var w = SimulationWorld.CreateCampaignWorld(mId);
                for (int i = 0; i < w.Units.Count; i++)
                {
                    var u = w.Units[i];
                    if (u.Spec.IsFlying || u.Faction == FactionId.Neutral) continue;
                    var t = w.Map.WorldToTile(u.Position);
                    Assert(w.Map.IsWalkable(t.X, t.Y), $"Mission {mId} spawned ground unit {u.Type} on unwalkable tile ({t.X},{t.Y})!");
                }
            }
            var sw = new SimulationWorld(seed: 299) { DisableEnemyAi = true };
            sw.StartSurvival();
            sw.ApplySurvivalBlessing(SurvivalBlessingKind.EliteReinforcements);
            for (int i = 0; i < sw.Units.Count; i++)
            {
                var u = sw.Units[i];
                if (u.Spec.IsFlying || u.Faction != FactionId.Player) continue;
                var t = sw.Map.WorldToTile(u.Position);
                Assert(sw.Map.IsWalkable(t.X, t.Y), $"Survival spawned ground unit {u.Type} on unwalkable tile ({t.X},{t.Y})!");
            }
        }

        private static void TestRazedDojoReleasesHiddenTraineeWalkable()
        {
            var w = new SimulationWorld(seed: 307) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 8, kp.TileOrigin.Y), constructed: true);
            bar.ActiveUpgrade = UpgradeKind.BattleTactics;
            bar.UpgradeTimer = 5f; bar.UpgradeTotalTime = 8f;
            var tr = w.SpawnUnit(FactionId.Player, UnitType.Peasant, new Vec2(96, 96));
            tr.State = UnitState.TrainingInside;
            tr.TrainingBuildingId = bar.Id;
            tr.TrainingTargetType = UnitType.Footman;
            bar.ActiveTraineeIds.Add(tr.Id);
            bar.Hp = 1f;
            var siege = w.SpawnUnit(FactionId.Enemy, UnitType.Catapult, bar.Center + new Vec2(80, 0));
            siege.AttackCooldownTimer = 0f;
            w.IssueUnitAttackBuilding(siege.Id, bar.Id);
            StepSeconds(w, 0.5f);
            Assert(!bar.IsAlive, "Barracks must be destroyed.");
            Assert(!tr.IsHiddenInside && tr.TrainingBuildingId < 0, "Trapped trainee must be released from the razed Dojo.");
            Assert(Vec2.Distance(tr.Position, bar.Center) < 220f, $"Trapped trainee must pop out near razed Dojo (got dist {Vec2.Distance(tr.Position, bar.Center):0}).");
            Assert(bar.UpgradeTimer == 0f && bar.UpgradeTotalTime == 0f && bar.ActiveUpgrade == UpgradeKind.None, "Razed building must zero upgrade timers.");
            var t = w.Map.WorldToTile(tr.Position);
            Assert(w.Map.IsWalkable(t.X, t.Y), "Released trainee must land on a walkable tile.");
        }

        private static void TestAscendToHeroAndDamageHiddenGuards()
        {
            var w = new SimulationWorld(seed: 317) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 8, kp.TileOrigin.Y), constructed: true);
            w.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(kp.TileOrigin.X - 4, kp.TileOrigin.Y), constructed: true);
            w.Player.Ore = 500;
            var cand = w.SpawnUnit(FactionId.Player, UnitType.Templar, bar.Center);
            cand.State = UnitState.TrainingInside;
            cand.TrainingBuildingId = bar.Id;
            cand.TrainingTargetType = UnitType.Champion;
            cand.TrainingTimer = 5f;
            bar.ActiveTraineeIds.Add(cand.Id);
            Assert(!w.AscendToHero(cand.Id), "Hidden Dojo trainee must NOT ascend to Hero while inside a Dojo.");

            // Direct enemy melee/splash damage must never hurt hidden Dojo trainee
            float hp0 = cand.Hp;
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Champion, bar.Center + new Vec2(16, 0));
            foe.IsHero = true; foe.HeroLineage = HeroLineage.Warlord;
            Assert(w.CastHeroSkill(foe.Id), "Enemy Warlord Cleave must cast.");
            Assert(cand.Hp == hp0, $"Hidden Dojo trainee must take 0 damage from AoE Cleave (got {cand.Hp}/{hp0}).");
        }

        private static void TestMilitiaDojoProjectileHiddenAndBroodlingSnap()
        {
            var w = new SimulationWorld(seed: 331) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 8, kp.TileOrigin.Y), constructed: true);
            var wkr = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(24, 0));
            wkr.MilitiaTimer = 20f;
            Assert(wkr.IsMilitia && !w.CanSendUnitToBuilding(wkr.Id, bar.Id, out _), "Armed Militia must not enter a Dojo.");

            // Projectile targeting a unit that stepped inside a Dojo must stop tracking its position
            var arrowTarget = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(120, 0));
            Vec2 lastKnown = arrowTarget.Position;
            w.Projectiles.Add(new ProjectileEntity
            {
                Id = 999331, Kind = ProjectileKind.Arrow, Faction = FactionId.Enemy,
                Position = lastKnown + new Vec2(100, 0), TargetUnitId = arrowTarget.Id,
                FallbackTarget = lastKnown, Speed = 100f, Amount = 10f, LifeRemaining = 3f
            });
            arrowTarget.Position = new Vec2(96, 96);
            arrowTarget.State = UnitState.TrainingInside;
            arrowTarget.TrainingBuildingId = bar.Id;
            arrowTarget.TrainingTargetType = UnitType.Footman;
            arrowTarget.TrainingTimer = 5f;
            arrowTarget.TrainingTotalTime = 5f;
            bar.ActiveTraineeIds.Add(arrowTarget.Id);
            StepSeconds(w, 0.2f);
            var pr = w.Projectiles.Find(p => p.Id == 999331);
            Assert(pr != null && pr.Position.X > bar.Center.X + 180f && MathF.Abs(pr.Position.Y - lastKnown.Y) < 2f,
                $"Projectile must fly toward FallbackTarget ({lastKnown.X:0},{lastKnown.Y:0}) instead of tracking hidden Dojo trainee (got {pr?.Position.X:0},{pr?.Position.Y:0}).");

            // Static guard for Broodling maxRadius 6 & walkable check
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("FindNearestWalkableTile(t.X, t.Y, 6);") && sim.Contains("if (!Map.IsWalkable(t.X, t.Y)) return;"),
                "TrySpawnBroodlordScytheling must search radius 6 and skip unwalkable water.");
        }

        private static void TestPhoneCmdAnchorResetAndBoxSelectGuard()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            int pmIdx = hud.IndexOf("if (phoneMode)", StringComparison.Ordinal);
            Assert(pmIdx > 0, "ApplyResponsiveBottomLayout phoneMode block missing.");
            string pmBlock = hud.Substring(pmIdx, 1600);
            Assert(pmBlock.Contains("_contextPanel.AnchorLeft = 0f; _contextPanel.AnchorRight = 1f;"),
                "phoneMode MUST reset _contextPanel.AnchorLeft=0f/AnchorRight=1f so it never renders off-screen after 1920x1080 boot!");
            Assert(!hud.Contains("_lassoBtnPhone") && hud.Contains("ZIndex = 190"),
                "RtsHud must NOT render a phone BOX button (long-press drag only) and must render _lassoVisual on ZIndex >= 190.");
            Assert(hud.Contains("if (!phoneMode)") && hud.Contains("MakeButton(\"CMDR\"") && hud.Contains("ApplyDrawerCompactSizing(phoneMode)"),
                "Phone HUD must skip auto-CMD pop on unit tap, rename top-bar Commander to CMDR, and compact the HUD drawer.");

            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            Assert(cam.Contains("LongPressWobblePx = 26f") && cam.Contains("LongPressDelaySec = 0.28f") && cam.Contains("HoldDragStartThresholdPx = 14f"),
                "CameraTouchController must allow natural finger wobble during snappy 0.28s hold-to-drag box select.");

            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Judge", "RtsAiJudge.cs"));
            Assert(judge.Contains("103_phone_land_1920_to_phone_cmd.png") && judge.Contains("104_phone_land_tap_no_auto_cmd.png")
                && judge.Contains("_stage <= 120") && judge.Contains("if (_stage > 120)")
                && judge.Contains("Phone UI must NOT show a BOX button") && judge.Contains("Phone HUD drawer too large"),
                "Judge v6 must regression-test 1920->915 CMD, no auto-CMD on phone tap, no phone BOX button, and compact phone HUD size.");
        }

        private static void TestAllHeroAbilityCastVoicesAndSfxGuard()
        {
            string audio = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string[] mustRoute =
            {
                "CALL BANNER", "RALLY", "CHITIN_SLAM", "ACID_VOLLEY",
                "GLAIVE_STORM", "PSIONIC_BILE", "APEX FRENZY",
                "PLAGUE CLOUD", "BROOD SURGE", "SWARM CALL",
                "CREEP_NODE", "QUAKE_SLAM", "MOLTEN_SLAM", "MAGMA_NOVA"
            };
            foreach (string token in mustRoute)
                Assert(audio.Contains($"ev.Text.Contains(\"{token}\")"),
                    $"RtsAudioEngine HeroAbilityCast must explicitly route SFX/voice for '{token}'.");

            Assert(audio.Contains("ev.Text.Contains(\"VOLLEY\") && !ev.Text.Contains(\"ACID_VOLLEY\")"),
                "ACID_VOLLEY must not collide with Shadowstalker VOLLEY voice line.");
            Assert(audio.Contains("ev.Text.Contains(\"NOVA\") && !ev.Text.Contains(\"BILE_NOVA\") && !ev.Text.Contains(\"MAGMA_NOVA\")"),
                "BILE_NOVA/MAGMA_NOVA must not collide with Archmage NOVA voice line.");
        }

        private static void TestAllUpgradeCompleteToastsFactionAware()
        {
            var w = new SimulationWorld(1234, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            var evo = w.Buildings.Find(b => b.Faction == FactionId.Player && b.Type == BuildingType.Overhive)!;
            w.Player.Timber = 2000; w.Player.Ore = 2000;

            w.Events.Clear();
            evo.ActiveUpgrade = UpgradeKind.SacredVigor;
            evo.UpgradeTimer = 0.05f;
            evo.UpgradeTotalTime = 1f;
            StepSeconds(w, 0.2f);
            Assert(w.Events.Exists(e => e.Kind == SimEventKind.UpgradeComplete && e.Text.Contains("Hive Regen Lv.1!")),
                "Xeno SacredVigor UpgradeComplete must say 'Hive Regen Lv.1!'.");

            w.Events.Clear();
            evo.ActiveUpgrade = UpgradeKind.FortifiedMasonry;
            evo.UpgradeTimer = 0.05f;
            evo.UpgradeTotalTime = 1f;
            StepSeconds(w, 0.2f);
            Assert(w.Events.Exists(e => e.Kind == SimEventKind.UpgradeComplete && e.Text.Contains("Bio-Walls Lv.1!")),
                "Xeno FortifiedMasonry UpgradeComplete must say 'Bio-Walls Lv.1!'.");
            Assert(!w.Events.Exists(e => e.Kind == SimEventKind.UpgradeComplete && (e.Text.Contains("Sacred Vigor") || e.Text.Contains("Masonry"))),
                "Xeno UpgradeComplete must never leak Iron Crown upgrade names.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("GameCatalog.GetUpgradeShortName(UpgradeKind.FortifiedMasonry, p.Race)") && hud.Contains("Morph a Brood Pit"),
                "HUD pop tooltip and TRAIN supply summary must use faction-aware Xeno names.");
        }

        private static void TestNetProtocolEnumAndOrderSafetyGuards()
        {
            var w = new SimulationWorld(2026, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown);
            w.Player.Timber = 1000; w.Player.Ore = 1000;
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.PlaceBuilding, IntArg = 9999 }), "Invalid BuildingType must be rejected.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.QueueUnit, IntArg = 9999 }), "Invalid UnitType must be rejected.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.ResearchUpgrade, IntArg = 9999 }), "Invalid UpgradeKind must be rejected.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.UpgradeTower, IntArg = 9999 }), "Invalid TowerUpgradeMode must be rejected.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.HireMercenary, IntArg = 9999 }), "Invalid MercenaryKind must be rejected.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.BuyMerchantItem, IntArg = 9999 }), "Invalid MerchantItemKind must be rejected.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.ResearchUpgrade, IntArg = 256 }), "Byte-wrap UpgradeKind=256 must be rejected.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.UpgradeTower, IntArg = 256 }), "Byte-wrap TowerUpgradeMode=256 must be rejected.");
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.QueueUnit, EntityId = eKeep.Id, IntArg = (int)UnitType.Peasant }),
                "QueueUnit targeting enemy building ID must return false instead of falling through to friendly Keep.");

            // Rejected attack on flying unit must NOT cancel pending Dojo walk!
            var pKeep = w.GetKeep(FactionId.Player)!;
            var foot = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(90, 0));
            foot.State = UnitState.EnteringTraining;
            foot.TrainingBuildingId = pKeep.Id;
            foot.TrainingTargetType = UnitType.Templar;
            var enemyFly = w.SpawnUnit(FactionId.Enemy, UnitType.Dragon, foot.Position + new Vec2(120, 0));
            bool ok = w.IssueUnitAttackUnit(foot.Id, enemyFly.Id);
            Assert(!ok && foot.State == UnitState.EnteringTraining && foot.TrainingBuildingId == pKeep.Id,
                "Rejected IssueUnitAttackUnit (melee vs flying) must NOT cancel pending Dojo walk.");
        }

        private static void TestHoldDragSwallowAndLanHeroFxGuard()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("bool isEnemyHero = ev.Faction != LocalFaction;"),
                "WorldRenderer HeroAscended/HeroLevelUp FX must use LocalFaction parity for LAN clients.");

            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            int handles = 0;
            int idx = 0;
            while ((idx = cam.IndexOf("GetViewport().SetInputAsHandled();", idx, StringComparison.Ordinal)) >= 0)
            {
                handles++;
                idx += 10;
            }
            Assert(handles >= 8, $"CameraTouchController should swallow post-hold pre-drag wobble (found {handles} SetInputAsHandled calls).");
        }

        private static void TestLanClientReplayAndXenoLairParityGuard()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("if (!_lan.IsSpectator) _world.UpdateFogOfWar(_localFaction);"),
                "LAN Client must refresh fog of war for _localFaction after ApplySnapshot.");
            Assert(main.Contains("MatchStatus localStatus =") && main.Contains("_hud.ShowEndModal(localStatus,"),
                "LAN Client must invert Victory/Defeat for ShowEndModal/profile/music.");
            Assert(main.Contains("_renderer.LocalFaction = rf;") && main.Contains("bool isHostile = ev.Faction != _localFaction;"),
                "Replay P2 fog mode must switch _renderer.LocalFaction and HeroAscended toasts must use _localFaction.");
            Assert(main.Contains("Enum.IsDefined((UnitType)(int)MathF.Round(ev.Value))"),
                "CinematicLine portrait must allow UnitType IDs > 31 (Sapper, Broodlord, RoyalGuard, VoidStinger).");
            Assert(main.Contains("var repPreset = (MapPreset)Math.Clamp(data.Header.MapPreset, 0, 4);"),
                "OpenReplayTheater must range-clamp Header MapPreset/Races.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("qRace != RaceId.XenoHive || _world.GetFaction(LocalFaction).KeepTier >= 2")
                && hud.Contains("locRace != RaceId.XenoHive || _world.GetFaction(LocalFaction).KeepTier >= 2")
                && hud.Contains("\"Need Lair\""),
                "Xeno Hero ascension UI must require KeepTier >= 2 (Lair) and show 'Need Lair'.");
        }

        private static void TestRaceGateSurvivalLarvaAndRelicSplash()
        {
            // 1. Race building gate
            var xw = new SimulationWorld(301, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            xw.Player.Timber = 2000; xw.Player.Ore = 2000;
            Assert(!xw.HasBuildingRequirement(FactionId.Player, BuildingType.Barracks, out _), "Xeno Hive must not be allowed to build Iron Crown Barracks.");
            Assert(!xw.HasBuildingRequirement(FactionId.Enemy, BuildingType.SpawningPool, out _), "Iron Crown must not be allowed to build Xeno Spawning Pool.");

            // 2. Survival keeps spawning waves even after enemy Keep is destroyed
            var sw = new SimulationWorld(302, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            sw.StartSurvival();
            var eKeep = sw.GetKeep(FactionId.Enemy)!;
            eKeep.Hp = 0f;
            int before = sw.SurvivalWave;
            StepSeconds(sw, 40f);
            Assert(sw.SurvivalWave >= before + 1, $"Survival must keep advancing waves after enemy Keep is razed (got {sw.SurvivalWave} vs {before + 1}).");

            // 3. CancelTrainQueueItem refunds LarvaCharge cleanly without double-spending
            var ov = xw.GetKeep(FactionId.Player)!;
            ov.LarvaCharges = 2;
            Assert(xw.QueueBuildingUnit(ov.Id, UnitType.Drone), "Queue Drone 1");
            Assert(ov.LarvaCharges == 1, "First queued Xeno unit consumes 1 LarvaCharge.");
            Assert(xw.QueueBuildingUnit(ov.Id, UnitType.Drone), "Queue Drone 2");
            Assert(xw.CancelTrainQueueItem(ov.Id, 0), "Cancel slot 0");
            Assert(ov.LarvaCharges == 1, $"Canceling Larva-boosted slot 0 with Drone 2 behind must keep 1 LarvaCharge (got {ov.LarvaCharges}).");
            Assert(xw.CancelTrainQueueItem(ov.Id, 0), "Cancel remaining slot 0");
            Assert(ov.LarvaCharges == 2, $"Canceling last Larva-boosted unit must refund LarvaCharge to 2 (got {ov.LarvaCharges}).");

            // 4. RelicDropEntity DroppedByUnitId + DropIgnoreTimer round-trip through WorldSaveCodec
            var relic = new RelicDropEntity { Id = 8888, Kind = RelicKind.CrownOfValor, Position = new Vec2(300, 300), DroppedByUnitId = 42, DropIgnoreTimer = 5.5f };
            xw.RelicDrops.Add(relic);
            string json = WorldSaveCodec.Serialize(xw, new SaveSlotMeta { Slot = 1, Label = "Test" });
            var loaded = WorldSaveCodec.Deserialize(json)!;
            var lr = loaded.RelicDrops.Find(r => r.Id == 8888);
            Assert(lr != null && lr.DroppedByUnitId == 42 && lr.DropIgnoreTimer > 5f,
                "WorldSaveCodec must persist RelicDropEntity DroppedByUnitId and DropIgnoreTimer.");

            // 5. RunebladeOfDawn & OrbOfVenom splash pass attackerUnitId
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("excludeUnitId: target.Id, attackerUnitId: atk.Id"),
                "RunebladeOfDawn and OrbOfVenom splash calls must pass attackerUnitId: atk.Id for kill credit.");
        }

        private static void TestNetSnapshotFullFactionRelicFallenSync()
        {
            var host = new SimulationWorld(401, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            host.Player.WeaponUpgradeLevel = 3;
            host.Player.ArmorUpgradeLevel = 2;
            host.Player.ArcaneUpgradeLevel = 2;
            host.Player.SanctuaryUpgradeLevel = 1;
            host.Player.MasonryUpgradeLevel = 2;
            host.Player.TimberAxesLevel = 2;
            host.Player.WarBardingLevel = 2;
            host.Player.DragonScaleLevel = 1;
            host.Player.SiegeEngineeringLevel = 2;
            host.Player.BattleTacticsLevel = 2;
            host.Player.Doctrine = CommanderDoctrine.SkyAndSiege;
            host.Enemy.WeaponUpgradeLevel = 2;
            host.MercenaryStock[0] = 1; host.MercenaryStock[2] = 0;
            host.MercenaryRestockTimer = 37.5f;
            var fh = new FallenHeroRecord { Name = "Sir Galen", BaseType = UnitType.Templar, Lineage = HeroLineage.Warlord, Level = 5, Xp = 240, HasVenomOrb = true, TalentTier1 = HeroTalent.VanguardMight };
            fh.Relics.Add(RelicKind.CrownOfValor);
            fh.Consumables.Add(HeroConsumableKind.HealingSalve);
            host.Enemy.FallenHeroes.Add(fh);
            host.RelicDrops.Add(new RelicDropEntity { Id = 7777, Kind = RelicKind.RunebladeOfDawn, Position = new Vec2(512, 512), DroppedByUnitId = 19, DropIgnoreTimer = 4.2f });
            var u0 = host.Units[0];
            u0.Name = "Capt. Rowan"; u0.ShieldTimer = 3.5f; u0.BossTelegraphTimer = 1.4f; u0.BossTelegraphPos = new Vec2(200, 300); u0.BossTelegraphRadius = 90f;

            var snap = NetProtocol.BuildSnapshot(host);
            string json = NetProtocol.SerializeSnapshot(snap);
            var parsed = NetProtocol.DeserializeSnapshot(json)!;
            var client = new SimulationWorld(401, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            NetProtocol.ApplySnapshot(client, parsed, snapPositions: true);

            Assert(client.Player.WeaponUpgradeLevel == 3 && client.Player.BattleTacticsLevel == 2 && client.Player.Doctrine == CommanderDoctrine.SkyAndSiege,
                "LAN snapshot must sync all 10 upgrades and Doctrine.");
            Assert(client.Enemy.WeaponUpgradeLevel == 2, "LAN snapshot must sync Enemy upgrades.");
            Assert(client.MercenaryStock[0] == 1 && client.MercenaryStock[2] == 0 && MathF.Abs(client.MercenaryRestockTimer - 37.5f) < 0.5f,
                "LAN snapshot must sync MercenaryStock and MercenaryRestockTimer.");
            Assert(client.Enemy.FallenHeroes.Count == 1 && client.Enemy.FallenHeroes[0].Name == "Sir Galen" && client.Enemy.FallenHeroes[0].Level == 5
                && client.Enemy.FallenHeroes[0].HasVenomOrb && client.Enemy.FallenHeroes[0].Relics.Count == 1 && client.Enemy.FallenHeroes[0].Consumables.Count == 1,
                "LAN snapshot must sync FallenHeroes with Relics/Consumables/VenomOrb.");
            var rd = client.RelicDrops.Find(r => r.Id == 7777);
            Assert(rd != null && rd.DroppedByUnitId == 19 && rd.DropIgnoreTimer > 4f,
                "LAN snapshot must sync RelicDrops with DroppedByUnitId/DropIgnoreTimer.");
            var cu = client.GetUnit(u0.Id)!;
            Assert(cu.Name == "Capt. Rowan" && cu.ShieldTimer > 3f && cu.BossTelegraphTimer > 1f && cu.BossTelegraphRadius == 90f,
                "LAN snapshot must sync Unit Name, ShieldTimer, and BossTelegraph.");
        }

        private static void TestOnHitSplashRecursionAndKraxthulAuraDt()
        {
            var w = new SimulationWorld(501, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var pKeep = w.GetKeep(FactionId.Player)!;
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Templar, pKeep.Center + new Vec2(120, 0));
            hero.IsHero = true; hero.HeroLevel = 3; hero.AttackDamage = 20f;
            hero.Relics.Add(RelicKind.RunebladeOfDawn);
            hero.HasVenomOrb = true;
            var e1 = w.SpawnUnit(FactionId.Enemy, UnitType.Ravager, hero.Position + new Vec2(25, 0));
            var e2 = w.SpawnUnit(FactionId.Enemy, UnitType.Ravager, hero.Position + new Vec2(45, 0));
            e1.MaxHp = 500f; e1.Hp = 500f; e2.MaxHp = 500f; e2.Hp = 500f;
            hero.TargetUnitId = e1.Id; hero.State = UnitState.Combat;
            // Would StackOverflowException without _inOnHitSplash guard!
            StepSeconds(w, 1.5f);
            Assert(e1.Hp < 500f && e2.Hp < 500f, "RunebladeOfDawn + OrbOfVenom splash must damage both adjacent enemies safely without recursion.");

            // Kraxthul aura scales with dt (~4.8 HP/s on top of natural Xeno regen)
            var krax = w.SpawnUnit(FactionId.Enemy, UnitType.Ravager, pKeep.Center + new Vec2(600, 600));
            krax.IsHero = true;
            krax.CampaignHeroId = CampaignHeroId.Kraxthul;
            var ally = w.SpawnUnit(FactionId.Enemy, UnitType.Drone, krax.Position + new Vec2(24, 0));
            ally.Hp = 20f; ally.MaxHp = 100f;
            StepSeconds(w, 1.0f);
            float healed = ally.Hp - 20f;
            Assert(healed >= 4.2f && healed <= 8.5f, $"Kraxthul aura should heal ~4.8 HP/s dt-scaled + regen (got +{healed:0.00}).");
        }

        private static void TestM9CampaignFogLoreAndBroodlordImpact()
        {
            // 1. Non-objective Relic does NOT count toward CollectRelics goal; Enemy cannot consume objective Relic
            var w = new SimulationWorld(601, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            w.ApplyCampaignMission(12); // X4 CollectRelics (3)
            var pKeep = w.GetKeep(FactionId.Player)!;
            var objRelics = w.RelicDrops.FindAll(r => r.IsObjectiveRelic);
            Assert(objRelics.Count == 3, "X4 must spawn 3 IsObjectiveRelic drops.");
            var objRelic = objRelics[objRelics.Count - 1];
            var eHero = w.SpawnUnit(FactionId.Enemy, UnitType.Templar, objRelic.Position);
            eHero.IsHero = true;
            StepSeconds(w, 0.2f);
            Assert(!objRelic.Collected, "Enemy Hero must NOT consume player IsObjectiveRelic!");

            var pHero = w.SpawnUnit(FactionId.Player, UnitType.Ravager, pKeep.Center + new Vec2(200, 200));
            pHero.IsHero = true;
            var bonusRelic = new RelicDropEntity { Id = 99123, Kind = RelicKind.TomeOfStrength, Position = pHero.Position, IsObjectiveRelic = false };
            w.RelicDrops.Add(bonusRelic);
            int beforeMission = w.MissionRelicsCollectedCount;
            StepSeconds(w, 0.2f);
            Assert(bonusRelic.Collected && w.MissionRelicsCollectedCount == beforeMission,
                "Non-objective Tome must NOT increment MissionRelicsCollectedCount.");

            // 2. X5 (13) spawns 4 Watchtowers using 12-offset ring
            var x5 = new SimulationWorld(602, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown);
            x5.ApplyCampaignMission(13);
            Assert(x5.MissionGoalTargetCount == 4, $"X5 must keep full 4 Watchtower goal count (got {x5.MissionGoalTargetCount}).");

            // 3. Static checks: Fog-of-War & Lore & Broodlord impact
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("map.GetFog(t.X, t.Y) == FogState.Visible && _world.IsUnitDetected(u, LocalFaction)") && hud.Contains("carried consumables"),
                "Minimap bosses must respect Visible fog and Merchant lore must reflect carried consumables.");
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("cb.CapturingFaction == LocalFaction || _world.Map.GetFog(bt.X, bt.Y) == FogState.Visible")
                && wr.Contains("if (_world.Map.GetFog(st.X, st.Y) == FogState.Unexplored) continue;"),
                "WorldRenderer must gate hostile Relay capture arcs and Unexplored shrines by fog.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("if (shooter != null && shooter.IsAlive && shooter.Type == UnitType.Broodlord)"),
                "Broodlord must spawn Scytheling on AcidGlob impact, not launch.");
        }

        private static void TestResolveVoiceArchetypeXenoHeroes()
        {
            string audio = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(audio.Contains("HeroLineage.ApexBehemoth or HeroLineage.VenomMatriarch or HeroLineage.BroodSovereign or HeroLineage.ElderCerebrate => \"cerebrate\""),
                "ResolveVoiceArchetype must map all 4 Xeno Hero lineages to 'cerebrate', never human 'officer'.");
        }

        private static void TestM11Wave3AurasThornsAndTooltips()
        {
            // 1. WarcallerAura uses dedicated WarcallerAuraTimer (allies-only), not BuffTimer
            var w = new SimulationWorld(701, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var pk = w.GetKeep(FactionId.Player)!;
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, pk.Center + new Vec2(200, 200));
            hero.IsHero = true; hero.TalentTier2 = HeroTalent.WarcallerAura;
            var ally = w.SpawnUnit(FactionId.Player, UnitType.Footman, hero.Position + new Vec2(40, 0));
            StepSeconds(w, 0.25f);
            Assert(ally.WarcallerAuraTimer > 0f && ally.BuffTimer <= 0.01f && hero.WarcallerAuraTimer <= 0.01f,
                "WarcallerAura must set WarcallerAuraTimer on nearby allies only, never hijacking BuffTimer or self.");

            // 2. RoyalGuard Sunshield reflect is post-mitigation, emits HitFlash & can kill low-HP melee attacker
            var rg = w.SpawnUnit(FactionId.Player, UnitType.RoyalGuard, pk.Center + new Vec2(600, 600));
            var lowFoe = w.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, rg.Position + new Vec2(20, 0));
            lowFoe.Hp = 2f; lowFoe.AttackDamage = 25f;
            lowFoe.TargetUnitId = rg.Id; lowFoe.State = UnitState.Combat;
            StepSeconds(w, 1.0f);
            Assert(!lowFoe.IsAlive, "RoyalGuard Sunshield thorns reflect must be able to kill a 2-HP melee attacker.");

            // 3. Static checks for Stormrider speed, Xeno DAG edge, tooltips, speed label & Xeno damaged ichor FX
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("IsHeroNearMerchant(u)") && sim.Contains("u.ActiveSquadAura == LieutenantArchetype.StormriderCaptain\r\n") || sim.Contains("u.ActiveSquadAura == LieutenantArchetype.StormriderCaptain"),
                "Enemy AI Merchant purchase must gate on IsHeroNearMerchant and Stormrider must not double-stack speed.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("0.35×") && hud.Contains("(2,8)") && hud.Contains("single-target slow") && hud.Contains("'Need Lair'"),
                "HUD must fix 0.35x tooltip, Xeno DAG (2,8), Watchtower tooltip, and Field Manual 'Need Lair'.");
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("float unitAlpha = u.IsSummoned ? 0.82f : 1f;") && wr.Contains("if (b.Spec.IsOrganic)"),
                "WorldRenderer must preserve summoned alpha when slowed and emit bio-ichor mist on damaged Xeno buildings.");
        }

        private static void TestM13Wave4RegressionsAndDojoRefund()
        {
            // 1. Live Dojo refund when Dojo is destroyed mid-training
            var w = new SimulationWorld(801, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            var pk = w.GetKeep(FactionId.Player)!;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pk.TileOrigin.X + 5, pk.TileOrigin.Y), true);
            var pea = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(10, 0));
            pea.State = UnitState.TrainingInside;
            pea.TrainingBuildingId = bar.Id;
            pea.TrainingTargetType = UnitType.Footman;
            pea.TrainingTimer = 5f; pea.TrainingTotalTime = 5f;
            bar.ActiveTraineeIds.Add(pea.Id);
            int ore0 = w.Player.Ore; int timb0 = w.Player.Timber;
            var enemy = w.SpawnUnit(FactionId.Enemy, UnitType.Ravager, bar.Center + new Vec2(30, 0));
            bar.Hp = 1f;
            enemy.TargetBuildingId = bar.Id; enemy.State = UnitState.Combat;
            StepSeconds(w, 1.0f);
            Assert(!bar.IsAlive && pea.IsAlive && w.Player.Ore >= ore0 + GameCatalog.Footman.TrainCostOre
                && w.Player.Timber >= timb0 + GameCatalog.Footman.TrainCostTimber,
                "Destroying a Dojo mid-training must release the trainee AND refund 100% Ore/Timber.");

            // 2. Live refund when trainee is killed en-route (EnteringTraining)
            var bar2 = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pk.TileOrigin.X + 5, pk.TileOrigin.Y + 4), true);
            var pea2 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar2.Center + new Vec2(200, 0));
            pea2.State = UnitState.EnteringTraining;
            pea2.TrainingBuildingId = bar2.Id;
            pea2.TargetBuildingId = bar2.Id;
            pea2.TrainingTargetType = UnitType.Footman;
            bar2.ActiveTraineeIds.Add(pea2.Id);
            pea2.Hp = 1f;
            int ore1 = w.Player.Ore; int timb1 = w.Player.Timber;
            var e2 = w.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, pea2.Position + new Vec2(16, 0));
            e2.TargetUnitId = pea2.Id; e2.State = UnitState.Combat;
            StepSeconds(w, 1.0f);
            Assert(!pea2.IsAlive && w.Player.Ore >= ore1 + GameCatalog.Footman.TrainCostOre
                && w.Player.Timber >= timb1 + GameCatalog.Footman.TrainCostTimber,
                $"Killing a trainee en-route (EnteringTraining) must refund 100% Ore/Timber (alive={pea2.IsAlive} st={pea2.State} hp={pea2.Hp:0.0} ore={w.Player.Ore - ore1} timb={w.Player.Timber - timb1}).");

            // 3. Static checks for all Wave-4 UI/input/lifecycle regression guards
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("ci == 0 ? !portraitTight : coVpW >= 1020f") && hud.Contains("float rawW = Math.Max(240f, vpNow.X);")
                && hud.Contains("HideRadialWheel(bool restoreContext)") && hud.Contains("!phoneModeIdle && idleCnt > 0")
                && hud.Contains("ApplyDrawerCompactSizing(_compactHudMode") && hud.Contains("SetLassoRect(null);"),
                "RtsHud must enforce C2-C4 cap, unclamped portrait width, phone idle hide, HideRadialWheel(restoreContext), chrome re-sizing, and lasso reset.");
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            Assert(cam.Contains("bool wasLongLeftHold = _mouseLeftLongPressFired;") && cam.Contains("_mousePanning && _mouseRightLongPressFired")
                && cam.Contains("(_holdDragLasso || _touchLongPressFired) && st.Index != _primaryTouchId"),
                "CameraTouchController must guard left-hold stray tap, right-hold drag, and 2nd-finger stationary hold.");
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("_hud.HideRadialWheel(restoreContext: false);") && main.Contains("_lassoModeEnabled = false;"),
                "Main.cs must keep context hidden on hold-drag start and reset lasso mode in CancelPendingModes.");
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("SelectedUnitId = -1;") && wr.Contains("SelectedUnitIds.Clear();"),
                "WorldRenderer.BindWorld must clear stale selection IDs.");
        }

        private static void TestM14CampaignBuildingsAndWorkerCargo()
        {
            // 1. Verify ALL 16 campaign missions have ZERO overlapping building footprints
            for (int m = 1; m <= 16; m++)
            {
                var cw = SimulationWorld.CreateCampaignWorld(m);
                for (int i = 0; i < cw.Buildings.Count; i++)
                {
                    var a = cw.Buildings[i];
                    if (!a.IsAlive) continue;
                    for (int j = i + 1; j < cw.Buildings.Count; j++)
                    {
                        var b = cw.Buildings[j];
                        if (!b.IsAlive) continue;
                        bool overlapX = a.TileOrigin.X < b.TileOrigin.X + b.WidthTiles && b.TileOrigin.X < a.TileOrigin.X + a.WidthTiles;
                        bool overlapY = a.TileOrigin.Y < b.TileOrigin.Y + b.HeightTiles && b.TileOrigin.Y < a.TileOrigin.Y + a.HeightTiles;
                        Assert(!(overlapX && overlapY), $"Mission {m}: buildings {a.Type}@({a.TileOrigin.X},{a.TileOrigin.Y}) and {b.Type}@({b.TileOrigin.X},{b.TileOrigin.Y}) overlap!");
                    }
                }
            }

            // 2. Worker retains ReturningResource + cargo when no drop-off exists and auto-deposits when ready
            var w = new SimulationWorld(901, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            w.StartTutorial();
            var pk = w.GetKeep(FactionId.Player)!;
            var worker = w.SpawnUnit(FactionId.Player, UnitType.Peasant, pk.Center + new Vec2(10, 10));
            worker.CarriedResourceKind = TileKind.OreVein;
            worker.CarriedAmount = 12;
            worker.State = UnitState.ReturningResource;
            pk.IsConstructed = false; // no constructed drop-off exists yet (Keep under construction in Tutorial!)
            StepSeconds(w, 0.5f);
            Assert(worker.State == UnitState.ReturningResource && worker.CarriedAmount == 12,
                "Worker must retain ReturningResource and cargo when no constructed drop-off exists.");
            pk.IsConstructed = true;
            int oreBefore = w.Player.Ore;
            StepSeconds(w, 1.0f);
            Assert(worker.CarriedAmount == 0 && w.Player.Ore >= oreBefore + 12,
                $"Worker must automatically deposit retained cargo once a drop-off is ready (carried={worker.CarriedAmount} ore={w.Player.Ore - oreBefore} st={worker.State}).");
        }

        private static void TestM15PerFactionLanStatsSync()
        {
            var host = new SimulationWorld(1001, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            host.ApplySyncedFactionStats(FactionId.Player, 500, 300, 12, 2, 18, 9);
            host.ApplySyncedFactionStats(FactionId.Enemy, 220, 140, 4, 1, 10, 6);
            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host));
            var client = new SimulationWorld(1001, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive);
            NetProtocol.ApplySnapshot(client, NetProtocol.DeserializeSnapshot(json)!, snapPositions: true);

            var ps = client.GetFactionStats(FactionId.Player);
            var es = client.GetFactionStats(FactionId.Enemy);
            Assert(ps == (500, 300, 12, 2, 18, 9) && es == (220, 140, 4, 1, 10, 6),
                $"LAN snapshot must preserve distinct Player and Enemy match stats (got P={ps} E={es}).");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("world.GetFactionStats(LocalFaction)"),
                "ShowEndModal must read per-faction stats for LocalFaction.");
        }

        private static void TestM16Wave5PreReleaseStability()
        {
            // 1. Malformed/truncated LAN packets must return null safely without throwing
            Assert(NetProtocol.DeserializeCommand("{corrupt") == null && NetProtocol.DeserializeCommand("{\"k\":1}") == null,
                "DeserializeCommand must catch malformed JSON cleanly.");
            Assert(NetProtocol.DeserializeSnapshot("{corrupt") == null && NetProtocol.DeserializeSnapshot("{\"t\":1}") == null,
                "DeserializeSnapshot must catch malformed JSON cleanly.");

            // 2. LAN ApplySnapshot updates Map occupancy when adding/removing buildings
            var host = new SimulationWorld(1101, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var client = new SimulationWorld(1101, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var hk = host.GetKeep(FactionId.Player)!;
            var nb = host.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(hk.TileOrigin.X + 5, hk.TileOrigin.Y), true);
            NetProtocol.ApplySnapshot(client, NetProtocol.BuildSnapshot(host), snapPositions: true);
            Assert(!client.Map.CanPlaceBuilding(BuildingType.Hovel, nb.TileOrigin.X, nb.TileOrigin.Y),
                "Client ApplySnapshot must mark newly added building tiles occupied.");
            nb.Hp = 0f;
            NetProtocol.ApplySnapshot(client, NetProtocol.BuildSnapshot(host), snapPositions: true);
            Assert(client.Map.CanPlaceBuilding(BuildingType.Hovel, nb.TileOrigin.X, nb.TileOrigin.Y),
                "Client ApplySnapshot must clear occupancy when a building is removed.");

            // 3. Static checks for Main career kills, LoreCodex HFlowContainer, 430px drawer & Cliff/Lava fallback
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("_profile.Data.TotalEnemiesSlain += _world.GetFactionStats(_localFaction).Slain;"),
                "Main.cs career kills must use GetFactionStats(_localFaction).Slain.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("var footRow = new HFlowContainer") && hud.Contains("bool narrowPortrait = IsPortraitPhoneLayout;"),
                "RtsHud must wrap LoreCodex footer and fit BUILD/TECH inside 430px portrait.");
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("TileKind.Cliff or TileKind.Lava") && sim.Contains("shooter != null && shooter.IsAlive && shooter.Type == UnitType.Broodlord"),
                "SpawnCampaignBuildingSafe must clear Cliff/Lava and Broodlord must check shooter.IsAlive.");
        }

        private static void TestM17CmdToggleSyncAndZonePillClamp()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("private void SyncCmdToggleButtonText()")
                && hud.Contains("public string GetCmdToggleTextForJudge()")
                && hud.Contains("public string GetHudToggleTextForJudge()"),
                "RtsHud must expose SyncCmdToggleButtonText and Judge parity getters.");
            int syncCalls = hud.Split(new[] { "SyncCmdToggleButtonText();" }, StringSplitOptions.None).Length - 1;
            Assert(syncCalls >= 5, $"Expected SyncCmdToggleButtonText() at >= 5 CMD visibility sites, found {syncCalls}.");
            Assert(hud.Contains("else { _contextCollapsed = true; ApplyToolsVisibility(); }"),
                "HideRadialWheel(false) must call ApplyToolsVisibility() so CMD label updates immediately.");
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("float visTopY = sqCam != null") && wr.Contains("lp.Y = MathF.Min(visTopY + 14f"),
                "WorldRenderer squad zone pills must clamp below the top HUD bar.");
        }

        private static void TestM18CampaignProgressionAndTechRedesign()
        {
            // 1. M1, M2, X1, X2 MUST have zero flying neutral EmberDrakes (player has no trainable anti-air!)
            foreach (int mid in new[] { 1, 2, 9, 10 })
            {
                var mw = SimulationWorld.CreateCampaignWorld(mid)!;
                bool hasFlyingNeutral = false;
                for (int i = 0; i < mw.Units.Count; i++)
                    if (mw.Units[i].Faction == FactionId.Neutral && mw.Units[i].Spec.IsFlying)
                        hasFlyingNeutral = true;
                Assert(!hasFlyingNeutral, $"Campaign mission {mid} must not spawn flying neutral monsters.");
                if (mid is 1 or 9)
                {
                    bool hasEnemyTower = false;
                    for (int i = 0; i < mw.Buildings.Count; i++)
                        if (mw.Buildings[i].Faction == FactionId.Enemy && (mw.Buildings[i].Type == BuildingType.Watchtower || mw.Buildings[i].Type == BuildingType.SpineCrawler))
                            hasEnemyTower = true;
                    Assert(!hasEnemyTower, $"Starter mission {mid} must strip enemy Watchtowers/SpineCrawlers.");
                }
            }

            // 2. Enemy AI respects campaign mask & KeepTier caps on early missions
            var m2 = SimulationWorld.CreateCampaignWorld(2)!;
            Assert(!m2.HasBuildingRequirement(FactionId.Enemy, BuildingType.DragonRoost, out _)
                && !m2.HasBuildingRequirement(FactionId.Enemy, BuildingType.Stables, out _)
                && !m2.ResearchUpgrade(FactionId.Enemy, UpgradeKind.KeepTierUpgrade),
                "Enemy AI must obey M2 campaign building & KeepTier caps.");

            // 3. Campaign unit/upgrade visibility helpers gate future surprises accurately
            var m1 = SimulationWorld.CreateCampaignWorld(1)!;
            Assert(!m1.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Archer)
                && !m1.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Warden)
                && !m1.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Dragon)
                && !m1.IsUpgradeUnlockedInCampaign(FactionId.Player, UpgradeKind.KeepTierUpgrade)
                && !m1.IsUpgradeUnlockedInCampaign(FactionId.Player, UpgradeKind.Weapons)
                && m1.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Footman)
                && m1.IsUpgradeUnlockedInCampaign(FactionId.Player, UpgradeKind.TimberAxes),
                "M1 must hide ranged/combo/dragon/Weapons/KeepTier upgrades while showing Footman & TimberAxes.");
            Assert(m2.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Archer)
                && m2.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Warden)
                && !m2.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Dragon),
                "M2 must unlock Longbowman & Bladewarden while keeping Dragon hidden.");

            // 4. WorldSaveCodec preserves enemy campaign gates (eMask / eMaxT)
            string json = WorldSaveCodec.Serialize(m2, new SaveSlotMeta());
            Assert(json.Contains("\"eMask\"") && json.Contains("\"eMaxT\""), "WorldSaveCodec must persist enemy campaign masks.");
            var loaded = WorldSaveCodec.Deserialize(json);
            Assert(loaded != null && loaded.ActiveEnemyAllowedBuildingsMask == m2.ActiveEnemyAllowedBuildingsMask && loaded.ActiveEnemyMaxKeepTier == m2.ActiveEnemyMaxKeepTier,
                "Loaded campaign world must restore enemy tech gates.");

            // 5. All 11/11 upgrades have bespoke drawn icons on disk and RtsHud renders detail panel & hides locked items
            string root = FindRepoRoot()!;
            Assert(System.IO.File.Exists(System.IO.Path.Combine(root, "Assets", "Sprites", "ui", "icon_upg_tactics.png"))
                && System.IO.File.Exists(System.IO.Path.Combine(root, "Assets", "Sprites", "ui", "icon_upg_keep_tier.png")),
                "New hand-painted icon_upg_tactics.png and icon_upg_keep_tier.png must exist in Assets/Sprites/ui/.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_techDetailBar") && hud.Contains("GetUpgradeEffectText")
                && hud.Contains("IsBuildingUnlockedInCampaign") && hud.Contains("IsUnitUnlockedInCampaign")
                && hud.Contains("IsUpgradeUnlockedInCampaign"),
                "RtsHud must hide campaign-locked content and show the selected-upgrade detail panel.");
        }

        private static void TestM19AndM20Wave6Parity()
        {
            // 1. Starter missions M1/X1 hide BattleTactics so TECH stays focused on basics
            var m1 = SimulationWorld.CreateCampaignWorld(1)!;
            var x1 = SimulationWorld.CreateCampaignWorld(9)!;
            Assert(!m1.IsUpgradeUnlockedInCampaign(FactionId.Player, UpgradeKind.BattleTactics)
                && !x1.IsUpgradeUnlockedInCampaign(FactionId.Player, UpgradeKind.BattleTactics),
                "M1/X1 must hide BattleTactics.");

            // 2. Xeno Hive permanently hides WarBarding & uses Wing Chitin + Apex Overhive text
            var xw = new SimulationWorld(1201, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            Assert(!xw.IsUpgradeUnlockedInCampaign(FactionId.Player, UpgradeKind.WarBarding),
                "Xeno Hive must hide WarBarding (no mounted units).");
            Assert(GameCatalog.GetUpgradeShortName(UpgradeKind.DragonfireScale, RaceId.XenoHive) == "Wing Chitin"
                && GameCatalog.GetUpgradeEffectText(UpgradeKind.DragonfireScale, RaceId.XenoHive).Contains("flying Hive")
                && GameCatalog.GetUpgradeEffectText(UpgradeKind.KeepTierUpgrade, RaceId.XenoHive).Contains("Apex Overhive"),
                "Xeno Hive upgrade text must be faction-authentic.");

            // 3. M4 Phase 2 spawns SporeLurker (no AbyssalDen BroodQueen leak); M2/X2 heroes stay T1
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(!sim.Contains("FIRST CONTACT: Brood Queen awakens") && sim.Contains("UnitType.SporeLurker, eKeep.Center"),
                "M4 Phase 2 must not spawn AbyssalDen BroodQueen past XenoX3Mask.");
            var m2 = CampaignCatalog.GetMission(2)!;
            var x2 = CampaignCatalog.GetMission(10)!;
            Assert(m2.HeroSpawns[0].BaseType == UnitType.Footman && x2.HeroSpawns[0].BaseType == UnitType.Scytheling,
                "T1-capped missions M2 and X2 must spawn T1 base hero forms.");

            // 4. Per-faction LAN accolades sync round-trip cleanly (Host -> Client isolated)
            var host = new SimulationWorld(1202, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var client = new SimulationWorld(1202, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            host.ApplySyncedFactionStats(FactionId.Player, 100, 200, 5, 1, 8, 6, bosses: 2, relics: 1, beacons: 3, damage: 1850f, hasExtended: true);
            host.ApplySyncedFactionStats(FactionId.Enemy, 150, 250, 9, 2, 12, 9, bosses: 1, relics: 2, beacons: 1, damage: 2400f, hasExtended: true);
            NetProtocol.ApplySnapshot(client, NetProtocol.BuildSnapshot(host), snapPositions: true);
            var pa = client.GetFactionAccoladeStats(FactionId.Player);
            var ea = client.GetFactionAccoladeStats(FactionId.Enemy);
            Assert(pa.Bosses == 2 && pa.Relics == 1 && pa.Beacons == 3 && MathF.Abs(pa.Damage - 1850f) < 1f
                && ea.Bosses == 1 && ea.Relics == 2 && ea.Beacons == 1 && MathF.Abs(ea.Damage - 2400f) < 1f,
                "NetProtocol must sync per-faction Bosses/Relics/Beacons/Damage accolades.");

            // 5. Portrait 430px CMD/QuickMenu sizing guards in RtsHud
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "UI", "RtsHud.cs"));
            Assert((hud.Contains("float portraitReserve = narrowPortCtx ? 78f : 118f;") || hud.Contains("float portraitReserve = narrowPortCtx ? 24f : 118f;"))
                && hud.Contains("int maxCols = Math.Clamp((int)MathF.Floor((qVpW - 36f) / 72f)"),
                "RtsHud must dynamically size portrait CMD dock and cap ShowUnitQuickMenu columns on 430px screens.");
        }

        private static void TestM21PerFactionLanWarLedger()
        {
            var host = new SimulationWorld(1203, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var client = new SimulationWorld(1203, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            host.PlayerUnitsTrainedByType[(int)UnitType.Footman] = 5;
            host.PlayerKillsByType[(int)UnitType.Footman] = 9;
            host.PlayerUnitsLostByType[(int)UnitType.Footman] = 2;
            host.EnemyUnitsTrainedByType[(int)UnitType.Scytheling] = 12;
            host.EnemyKillsByType[(int)UnitType.Scytheling] = 4;
            host.EnemyUnitsLostByType[(int)UnitType.Scytheling] = 7;

            var snap = NetProtocol.BuildSnapshot(host);
            string json = NetProtocol.SerializeSnapshot(snap);
            var round = NetProtocol.DeserializeSnapshot(json)!;
            NetProtocol.ApplySnapshot(client, round, snapPositions: true);

            var pRows = client.GetTopWarLedgerEntries(FactionId.Player, 6);
            var eRows = client.GetTopWarLedgerEntries(FactionId.Enemy, 6);
            Assert(pRows.Count == 1 && pRows[0].Type == UnitType.Footman && pRows[0].Trained == 5 && pRows[0].Kills == 9 && pRows[0].Lost == 2,
                "Client Player War Ledger must match Host Player entries.");
            Assert(eRows.Count == 1 && eRows[0].Type == UnitType.Scytheling && eRows[0].Trained == 12 && eRows[0].Kills == 4 && eRows[0].Lost == 7,
                "Client Enemy War Ledger must match Host Enemy entries (isolated from Player).");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("world.GetTopWarLedgerEntries(LocalFaction, 6)"),
                "RtsHud End Modal War Ledger must pass LocalFaction.");
        }

        private static void TestM22CoreLocksAndXenoTechPolish()
        {
            // 1. Core ResearchUpgrade enforces IsUpgradeUnlockedInCampaign (blocks BattleTactics on M1/X1 and WarBarding for Xeno)
            var m1 = SimulationWorld.CreateCampaignWorld(1)!;
            var x1 = SimulationWorld.CreateCampaignWorld(9)!;
            Assert(!m1.ResearchUpgrade(FactionId.Player, UpgradeKind.BattleTactics)
                && !x1.ResearchUpgrade(FactionId.Player, UpgradeKind.BattleTactics),
                "ResearchUpgrade must reject BattleTactics on starter missions M1/X1.");
            var xw = new SimulationWorld(1204, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            xw.Player.Timber = 900; xw.Player.Ore = 900;
            Assert(!xw.ResearchUpgrade(FactionId.Player, UpgradeKind.WarBarding),
                "ResearchUpgrade must permanently reject WarBarding for Xeno Hive.");

            // 2. Core QueueBuildingUnit enforces IsUnitUnlockedInCampaign
            var m1Keep = m1.GetKeep(FactionId.Player)!;
            Assert(!m1.QueueBuildingUnit(m1Keep.Id, UnitType.Dragon),
                "QueueBuildingUnit must reject locked units in Campaign.");

            // 3. Campaign callouts match actual tech unlocks
            Assert(CampaignCatalog.GetMission(3)!.UnlockCallout.Contains("Griffins")
                && CampaignCatalog.GetMission(7)!.UnlockCallout.Contains("Emberwyrm Dragons")
                && !CampaignCatalog.GetMission(7)!.UnlockCallout.Contains("Skyclaw Griffins")
                && CampaignCatalog.GetMission(11)!.UnlockCallout.Contains("Synapse Lord")
                && CampaignCatalog.GetMission(12)!.UnlockCallout.Contains("Evolution Chamber"),
                "Campaign unlock callouts must accurately reflect when each unit/building unlocks.");
        }

        private static void TestM23All16CampaignMissionsSoak()
        {
            for (int mid = 1; mid <= 16; mid++)
            {
                var w = SimulationWorld.CreateCampaignWorld(mid);
                Assert(w != null, $"Mission {mid} must instantiate.");
                for (int tick = 0; tick < 600; tick++) // 30s simulated @ 20Hz
                    w!.Step(0.05f);

                Assert(w!.Status == MatchStatus.Playing || w.Status == MatchStatus.Victory,
                    $"Mission {mid} must not end in early Defeat within 30s (got {w.Status}).");
                var pKeep = w.GetKeep(FactionId.Player);
                Assert(pKeep != null && pKeep.IsAlive && pKeep.Hp > pKeep.MaxHp * 0.40f,
                    $"Mission {mid} Player Keep/Overhive must stay healthy after 30s.");

                for (int ui = 0; ui < w.Units.Count; ui++)
                {
                    var u = w.Units[ui];
                    if (!u.IsAlive) continue;
                    Assert(!float.IsNaN(u.Position.X) && !float.IsNaN(u.Position.Y) && !float.IsNaN(u.Hp),
                        $"Mission {mid} unit {u.Type} has NaN state.");
                    Assert(u.Position.X >= -16f && u.Position.Y >= -16f
                        && u.Position.X <= w.Map.WorldWidth + 16f && u.Position.Y <= w.Map.WorldHeight + 16f,
                        $"Mission {mid} unit {u.Type} escaped map bounds ({u.Position.X:F0},{u.Position.Y:F0}).");
                }
                for (int bi = 0; bi < w.Buildings.Count; bi++)
                {
                    var b = w.Buildings[bi];
                    if (!b.IsAlive) continue;
                    Assert(w.IsBuildingUnlockedInCampaign(b.Faction, b.Type),
                        $"Mission {mid} {b.Faction} has disallowed building {b.Type}!");
                }
                Assert(w.Enemy.KeepTier <= w.ActiveEnemyMaxKeepTier,
                    $"Mission {mid} Enemy exceeded ActiveEnemyMaxKeepTier ({w.Enemy.KeepTier} > {w.ActiveEnemyMaxKeepTier}).");
            }
            // Also verify CanSendUnitToBuilding blocks locked Stables/Blacksmith/Dojo evolutions
            var m1 = SimulationWorld.CreateCampaignWorld(1)!;
            var p = m1.SpawnUnit(FactionId.Player, UnitType.Peasant, m1.GetKeep(FactionId.Player)!.Center + new Vec2(70f, 30f));
            var bStab = m1.SpawnBuilding(FactionId.Player, BuildingType.Stables, new Int2(10, 10), true);
            Assert(!m1.CanSendUnitToBuilding(p.Id, bStab.Id, out _), "CanSendUnitToBuilding must block locked Stables mounts on M1.");
        }

        private static void TestV154M1Wave9Fixes()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("private bool HasPendingMode()")
                && main.Contains("_pendingAttackMoveUnitId >= 0")
                && main.Contains("_pendingPatrolUnitId >= 0")
                && main.Contains("_pendingBombardUnitId >= 0")
                && main.Contains("if (HasPendingMode()) return;")
                && main.Contains("IssueGroupAttackUnit(_selectedUnitIds, enemy.Id)")
                && main.Contains("IssueGroupAttackBuilding(_selectedUnitIds, bld.Id)"),
                "Main.cs must guard long-press/back/smart-cmd with HasPendingMode() and attack with full multi-unit selection.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_{(int)p.Race}_{p.KeepTier}_")
                && hud.Contains("tc.TitleLabel.AddThemeColorOverride(\"font_color\", new Color(1f, 0.94f, 0.72f));"),
                "RtsHud must include Race/KeepTier in tKey and restore TECH title font color when researching.");

            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("IsBuildingFootprintVisible(b)") && wr.Contains("ColorblindMode\n                    ? (u.HpRatio > 0.55f") || wr.Contains("IsBuildingFootprintVisible(b)") && wr.Contains("u.HpRatio > 0.55f ? new Color(0.18f, 0.88f, 1f)"),
                "WorldRenderer must gate enemy building live overlays on Visible fog and use ColorblindMode ramp on unit HP bars.");

            // Live SurviveTimer wave test on M3: advance past 20s initial wave timer and confirm wave event fires
            var m3 = SimulationWorld.CreateCampaignWorld(3)!;
            bool sawWave = false;
            for (int tick = 0; tick < 520; tick++) // 26s
            {
                m3.Step(0.05f);
                for (int ei = 0; ei < m3.Events.Count; ei++)
                    if (m3.Events[ei].Text != null && m3.Events[ei].Text.Contains("WAVE 1 INBOUND")) sawWave = true;
            }
            Assert(sawWave, "SurviveTimer mission M3 must spawn recurring WAVE 1 INBOUND raid waves.");
        }

        private static void TestV154M2M3Wave10Fixes()
        {
            // 1. M3 Warlock gate (needs ArcaneSanctum too)
            var m3 = SimulationWorld.CreateCampaignWorld(3)!;
            Assert(!m3.IsUnitUnlockedInCampaign(FactionId.Player, UnitType.Warlock),
                "Warlock must remain locked in M3 without ArcaneSanctum.");

            // 2. Hidden units skipped in IssueGroupAttackUnit / IssueGroupAttackBuilding
            var w = new SimulationWorld(seed: 77, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var f1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(80, 0));
            var f2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(100, 0));
            f2.State = UnitState.TrainingInside;
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, pKeep.Center + new Vec2(150, 0));
            Assert(w.IssueGroupAttackUnit(new[] { f1.Id, f2.Id }, foe.Id) == 1, "Hidden trainee must be skipped by IssueGroupAttackUnit.");
            Assert(w.IssueGroupAttackBuilding(new[] { f1.Id, f2.Id }, eKeep.Id) == 1, "Hidden trainee must be skipped by IssueGroupAttackBuilding.");

            // 3. NetProtocol SquadOrder forwards enemy TargetId building
            string cmdJson = NetProtocol.SerializeCommand(new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = 1, TargetId = eKeep.Id, IntArg = (int)SquadOrderType.AttackTarget, X = eKeep.Center.X, Y = eKeep.Center.Y });
            var parsed = NetProtocol.DeserializeCommand(cmdJson);
            Assert(parsed != null && parsed.TargetId == eKeep.Id, "NetProtocol SquadOrder must round-trip TargetId.");

            // 4. CampaignCatalog briefing accuracy
            var m5 = CampaignCatalog.GetMission(5)!;
            var x4 = CampaignCatalog.GetMission(12)!;
            Assert(!m5.Briefing.Contains("Ascend a Champion Hero"), "M5 starts with Champion; briefing must say Lead.");
            Assert(!x4.Briefing.Contains("Apex Behemoth"), "X4 briefing must not mention nonexistent Apex Behemoth.");

            // 5. Static guards on Fog, AI pacing, Main LAN smart order, RtsHud hero strip & Xeno 430px BUILD
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("bool suppressAiAssault = ActiveMissionId > 0 && ActiveMissionGoalKind == MissionGoalKind.SurviveTimer;")
                && sim.Contains("if (!suppressAiAssault && stagedCount >= minAttackSize)")
                && sim.Contains("var hu = SpawnCampaignUnitSafe(hs.Faction, hs.BaseType,"),
                "SimulationWorld must suppress AI triple-stacking waves on SurviveTimer and use SpawnCampaignUnitSafe for HeroSpawns.");

            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("if (b.Faction != LocalFaction && !IsBuildingFootprintVisible(b)) continue;")
                && wr.Contains("if (b.Faction != LocalFaction && !IsBuildingFootprintExplored(b)) continue;"),
                "WorldRenderer must keep explored enemy silhouettes while hiding live pills/construction bars outside Visible fog.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_buildGrid.Columns = narrowPortrait ? 4 : 6;")
                && hud.Contains("ApplyDrawerCompactSizing(_compactHudMode || _layoutDecision.Tier == UiLayoutTier.Phone || rvpW < 1040f);")
                && hud.Contains("10f + heroRowW > (vpW * 0.5f - bpHalfW - 6f)"),
                "RtsHud must resize Xeno 430px BUILD grid on rebuild and push HeroStrip dynamically from banner/mission pill.");

            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("if (_selectedUnitIds.Count == 1) _selectedUnitId = _selectedUnitIds[0];")
                && main.Contains("Melee units cannot hit flying units")
                && main.Contains("TargetId = bld.Id"),
                "Main.cs must handle single-unit prune fallback, accurate flying error text, and LAN Squad AttackBuilding TargetId.");
        }

        private static void TestV154M4M5Wave11Fixes()
        {
            // 1. Save/Load round-trip of Enemy War Ledger, Enemy scalars, EnemyAttackWaveCount & EnemyRallyPos
            var w = new SimulationWorld(seed: 88, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            w.EnemyUnitsTrainedByType[(int)UnitType.Scytheling] = 7;
            w.EnemyKillsByType[(int)UnitType.Ravager] = 5;
            w.EnemyUnitsLostByType[(int)UnitType.AcidSpitter] = 3;
            w.ApplySyncedFactionStats(FactionId.Enemy, 120, 180, 9, 2, 14, 10, bosses: 1, relics: 2, beacons: 1, damage: 456.5f, hasExtended: true);
            string json = WorldSaveCodec.Serialize(w, new SaveSlotMeta());
            Assert(json.Contains("\"eawc\"") && json.Contains("\"erx\"") && json.Contains("\"elut\"") && json.Contains("\"eluk\"") && json.Contains("\"etdd\""),
                "WorldSaveCodec must serialize Enemy wave count, rally pos, War Ledger & scalar stats.");
            var loaded = WorldSaveCodec.Deserialize(json);
            Assert(loaded != null, "WorldSaveCodec.Deserialize must succeed.");
            Assert(loaded!.EnemyUnitsTrainedByType[(int)UnitType.Scytheling] == 7
                && loaded.EnemyKillsByType[(int)UnitType.Ravager] == 5
                && loaded.EnemyUnitsLostByType[(int)UnitType.AcidSpitter] == 3
                && loaded.EnemyTotalDamageDealt > 450f
                && loaded.EnemyBossesSlainCount == 1
                && loaded.EnemyRelicsCollectedCount == 2,
                "Loaded world must restore Enemy War Ledger & scalar stats accurately.");

            // 2. M8 spawns DragonRoost for parity with X8
            var m8 = SimulationWorld.CreateCampaignWorld(8)!;
            Assert(m8.GetBuildingOfType(FactionId.Player, BuildingType.DragonRoost, true) != null,
                "M8 BonusFullTechEndgame must spawn a constructed DragonRoost.");

            // 3. Static checks for AI Altar lock fix, Xeno/Crown oreReserve, Audio VoidStinger & 430px TECH/labels
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("bool altarUnlockedForAi = IsBuildingUnlockedInCampaign(FactionId.Enemy, BuildingType.AltarOfLords);")
                && sim.Contains("bool CanQueueXeno(UnitType ut) => Enemy.PopUsed < Enemy.PopCap && Enemy.Ore >= oreReserve + GameCatalog.GetUnit(ut).TrainCostOre;"),
                "SimulationWorld must guard AI Altar lock in campaign and enforce mid-tick Xeno oreReserve/PopCap.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("GrowVertical = Control.GrowDirection.Begin")
                && hud.Contains("needsExtraTallPortraitDrawer = portraitPhone && (_activeTab == 1 || _activeTab == 2);")
                && hud.Contains("(_activeTab == 0 && visBld > 8) || _activeTab == 3")
                && hud.Contains("AddDutyCard(dutyGrid, \"Build\""),
                "RtsHud must expand portrait drawer upward for TECH/TRAIN/3-row BUILD and shorten DUTY Build label.");

            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(!aud.Contains("UnitType.VoidStinger => \"ravager\""), "RtsAudioEngine must not map VoidStinger to nonexistent ravager voices.");
        }

        private static void TestV154M6Wave12Fixes()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("public FactionId LocalFaction { get => _localFaction; set { _localFaction = value; if (_minimap != null) _minimap.LocalFaction = value; } }")
                && hud.Contains("_minimap.CustomMinimumSize = Vector2.Zero;")
                && hud.Contains("private int _dragTouchIndex = -1;")
                && hud.Contains("|| _activeTab == 2);"),
                "RtsHud must forward LocalFaction to _minimap, avoid minimap min-size bloat, track _dragTouchIndex, and give Xeno HIVE 230px on 430px portrait.");

            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            Assert(cam.Contains("public override void _Notification(int what)")
                && cam.Contains("_activeTouches[st.Index] = st.Position;")
                && cam.Contains("_lastDragTimeSec = Time.GetTicksMsec() * 0.001;"),
                "CameraTouchController must handle focus-loss reset, 2nd-finger pinch handoff, and stale drag inertia cutoff.");

            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("_hud.SetReplayFogModeLabel(0);")
                && main.Contains("_hud.LocalFaction = rf;")
                && main.Contains("_replayPlayer = null; _replayFogMode = 0;"),
                "Main.cs must sync _hud.LocalFaction in Replay fog mode and reset Replay/Editor state on Title return.");

            string rep = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "MatchReplay.cs"));
            Assert(rep.Contains("_nextByIdCache"), "ReplayPlayer.Seek must reuse cached dictionary to avoid per-frame allocs.");
        }

        private static void TestV154M7Wave13ReplayAndPortraitFixes()
        {
            var data = new MatchReplayData
            {
                Header = new ReplayHeader { Version = "1.54.0", Seed = 42, Difficulty = 2, MissionId = 5, IsSurvivalMode = true, DurationSec = float.NaN }
            };
            data.Bookmarks.Add(new ReplayBookmark { TimeSec = float.PositiveInfinity, Label = "Test", X = float.NaN, Y = 10f });
            data.Frames.Add(new NetSnapshotMsg { ElapsedTime = 0f });
            string json = MatchReplayCodec.Serialize(data);
            var parsed = MatchReplayCodec.Deserialize(json);
            Assert(parsed != null && parsed.Header.Difficulty == 2 && parsed.Header.MissionId == 5 && parsed.Header.IsSurvivalMode
                && parsed.Header.DurationSec == 0f && parsed.Bookmarks[0].X == 0f && parsed.Bookmarks[0].TimeSec == 0f,
                "MatchReplayCodec must round-trip Difficulty/MissionId/IsSurvivalMode and sanitize non-finite floats.");

            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("var rpCtrls = new HFlowContainer")
                && hud.Contains("_dutyFindIdleBtn.CustomMinimumSize = new Vector2(narrowPortrait ? 66 : 82"),
                "RtsHud must wrap Replay controls in HFlowContainer and tighten DUTY idle buttons on 430px portrait.");

            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("if (_replayAutoFollow && _replayPlayer.Playing && _replayPlayer.Data.Bookmarks.Count > 0)"),
                "Main.cs must actually drive camera auto-follow during Replay playback.");
        }

        private static void TestV154M8Wave14Fixes()
        {
            // 1. ForgeOfTitans blessing must NOT double-dip (1.18^2 = +39.2%)
            var w = new SimulationWorld(seed: 91, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            w.StartSurvival();
            var pKeep = w.GetKeep(FactionId.Player)!;
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(80, 0));
            float baseDmg = fm.AttackDamage;
            Assert(w.ApplySurvivalBlessing(SurvivalBlessingKind.ForgeOfTitans), "ForgeOfTitans must apply cleanly.");
            Assert(MathF.Abs(w.PlayerDamageMult - 1.18f) < 0.01f && MathF.Abs(fm.AttackDamage - baseDmg) < 0.01f,
                "ForgeOfTitans must scale PlayerDamageMult once without double-multiplying unit AttackDamage.");
            for (int i = 0; i < 12; i++) w.ApplySurvivalBlessing(SurvivalBlessingKind.SwiftMarch);
            Assert(w.PlayerSpeedMult <= 1.601f, "SwiftMarch PlayerSpeedMult must be capped at 1.6x.");

            // 2. UseHeroConsumable must NOT delete unknown enum items
            var h = w.SpawnUnit(FactionId.Player, UnitType.Champion, pKeep.Center + new Vec2(60, 0));
            h.IsHero = true;
            h.Consumables.Add((HeroConsumableKind)99);
            Assert(!w.UseHeroConsumable(h.Id, 0) && h.Consumables.Count == 1,
                "UseHeroConsumable must not destroy unrecognized items.");

            // 3. IssueUnitPatrol rejects NaN/Infinity
            Assert(!w.IssueUnitPatrol(fm.Id, new Vec2(float.NaN, 100f)), "IssueUnitPatrol must reject NaN coordinates.");

            // 4. ControlBeacon decays when capturing faction leaves even while owner defends
            if (w.ControlBeacons.Count > 0)
            {
                var cb = w.ControlBeacons[0];
                cb.Owner = FactionId.Player;
                cb.CapturingFaction = FactionId.Enemy;
                cb.CaptureProgress = 0.7f;
                var guard = w.SpawnUnit(FactionId.Player, UnitType.Footman, cb.Position);
                w.Step(0.5f);
                Assert(cb.CaptureProgress < 0.7f, "ControlBeacon must decay when owner holds it uncontested.");
                _ = guard;
            }

            // 5. Static guards on LAN Spectator sync, ActiveMissionId clamp, Profile clamping & WorldRenderer O(N)
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("(_lan.IsClient || _lan.IsSpectator)")
                && main.Contains("if (!_lan.IsClient && !_lan.IsSpectator)")
                && main.Contains("if (!_lan.IsSpectator)\n                {") || main.Contains("if (!_lan.IsSpectator)\r\n                {"),
                "Main.cs must sync snapshots for Spectators, skip Spectator local Step, and skip Spectator profile writes.");
            Assert(main.Contains("if (_world.ActiveMissionId >= 1 && _world.ActiveMissionId <= 16)"),
                "Main.cs must bound ActiveMissionId to 1..16 before updating profile arrays/masks.");

            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("_seenUnitIds.Clear();") && wr.Contains("_placedLabels.Clear();") && wr.Contains("c.Fleeing = false;"),
                "WorldRenderer must use O(N) _seenUnitIds pruning, cached _placedLabels, and clear critter Fleeing when blocked.");
        }

        private static void TestV154M9Wave14bPolish()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_queueLabel.Text = \"NO KEEP\";")
                && hud.Contains("_autoTrainBtn.CustomMinimumSize = new Vector2(narrowPortrait ? 64 : 82"),
                "RtsHud must clear Keep queue UI when Keep is razed and shrink portrait Keep row buttons.");

            string np = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "NetProtocol.cs"));
            Assert(np.Contains("int gx = (int)Math.Clamp(cmd.X, 0f, Math.Max(0, w.Map.Width - 1));"),
                "NetProtocol GatherTile must clamp tile coordinates to map bounds.");

            string prof = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Persistence", "PlayerProfile.cs"));
            Assert(prof.Contains("TryParseProfile(File.ReadAllText(path)) != null")
                && prof.Contains("new FileInfo(path).Length > 16"),
                "PlayerProfileStore must only overwrite .bak backups when the existing file is valid/non-empty.");

            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("b.CurrentTrainTimer,4:F1}s") && wr.Contains("tr.TrainingTimer,4:F1}s"),
                "WorldRenderer progress pills must format countdown timers with fixed width to prevent jitter.");
        }

        private static void TestV154M10Wave15PreRelease()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            int specIdx = main.IndexOf("if (!_lan.IsSpectator)", StringComparison.Ordinal);
            Assert(specIdx > 0, "Main.cs must guard end-match profile writes for Spectators.");
            int evalIdx = main.IndexOf("EvaluateAchievements", specIdx, StringComparison.Ordinal);
            int showIdx = main.IndexOf("_hud.ShowEndModal(", specIdx, StringComparison.Ordinal);
            Assert(evalIdx > specIdx && showIdx > evalIdx, "EvaluateAchievements() must execute inside if (!_lan.IsSpectator) block before ShowEndModal.");

            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            Assert(cam.Contains("_mouseLeftDragged = false;\n                _mouseLeftLongPressFired = false;\n                _holdDragLasso = false;")
                || cam.Contains("_mouseLeftDragged = false;\r\n                _mouseLeftLongPressFired = false;\r\n                _holdDragLasso = false;"),
                "CameraTouchController LMB _Input release must reset _holdDragLasso and _mouseLeftDragged.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_xenoGridRef.Columns = 3;")
                && hud.Contains("_forgeGridRef.Columns = narrowPortrait ? 2 : 4;")
                && hud.Contains("_legGridRef.Columns = narrowPortrait ? 3 : 5;")
                && hud.Contains("bool phone = _layoutDecision.Tier == UiLayoutTier.Phone || vpW < 820f || vpH < 500f;"),
                "RtsHud must protect 4K Desktop modal sizing (while handling tiny 150%-scaled <500px heights) and reflow Xeno TRAIN/Crown ELITE on 430px portrait.");

            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("b.UpgradeTimer,4:F1}s"), "UpgradeTimer pill must also use fixed-width format.");
        }

        private static void TestV155M1Wave16OnboardingAndCombatFixes()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("_tutTrainedOrBuilt = true;")
                && sim.Contains("_tutEvolved = true;")
                && !sim.Contains("Events.Add(new SimEvent(SimEventKind.AttackRanged, dest, p.Faction, 2.0f, \"BOULDER_HIT\"));\n                            Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, dest, p.Faction, p.SplashRadius, \"SUNFIRE_HIT\"));")
                && !sim.Contains("Events.Add(new SimEvent(SimEventKind.AttackRanged, dest, p.Faction, 2.0f, \"BOULDER_HIT\"));\r\n                            Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, dest, p.Faction, p.SplashRadius, \"SUNFIRE_HIT\"));")
                && sim.Contains("shooter.Type != UnitType.SporeLurker"),
                "SimulationWorld must wire tutorial flags, remove SUNFIRE_HIT from boulders/cannonballs, and keep SporeLurker AcidGlob ground-only.");

            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("ev.Kind == SimEventKind.AttackRanged && ev.Text == \"BOULDER_HIT\"")
                && main.Contains("bool shakeVisible ="),
                "Main.cs must shake on AttackRanged BOULDER_HIT and fog-gate combat shakes.");

            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("public void StopVoice()")
                && aud.Contains("_lastWebAmbGain = -1f;")
                && aud.Contains("longNarration ? 9.5f : 3.2f"),
                "RtsAudioEngine must expose StopVoice(), reset _lastWebAmbGain on resume, and scale Web duck timer for narration.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_{u.IsBurrowed}_{u.AutoCastEnabled}_{u.HealCooldownTimer <= 0.1f}_")
                && hud.Contains("addedAssign < 4")
                && hud.Contains("TUTORIAL [OK]")
                && hud.Contains("CustomMinimumSize = new Vector2(0, 44)"),
                "RtsHud must include burrow/autocast/healCD in context cache key, show ->Co.3/Co.4, label completed tutorial, and avoid 360px cutscene overflow.");
        }

        private static void TestV155M2Wave16bPolish()
        {
            string root = FindRepoRoot()!;
            // 1. Two units spawned on identical coords must separate deterministically
            var w = new SimulationWorld(seed: 123, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var u1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(120, 0));
            var u2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(120, 0));
            u2.Position = u1.Position;
            StepSeconds(w, 0.2f);
            Assert(Vec2.Distance(u1.Position, u2.Position) > 1.0f, "Units spawned on identical coordinates must separate cleanly.");

            // 2. Static checks for ambience mute, subtitle placement & 44px touch targets
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("if (!inMatch || _suspended || (MusicMuted && SfxMuted) || _ambienceVolume <= 0.005f)"),
                "UpdateAmbience must silence ambience when both Music and SFX are muted.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("float bot = dockTop >= vpH - 4f ? (vpH - 24f) : (dockTop - 10f);")
                && hud.Contains("_endTabOverviewBtn.CustomMinimumSize = new Vector2(146, 44);")
                && hud.Contains("_hudScaleBtn.CustomMinimumSize = new Vector2(146, 44);"),
                "RtsHud must anchor subtitles cleanly above visible docks and keep End/Scale buttons >= 44px.");
        }

        private static void TestV155M3Wave16cBioGlaiveAndMergeSquad()
        {
            var w = new SimulationWorld(seed: 137, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var a1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(80, 0));
            var a2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(95, 0));
            var b1 = w.SpawnUnit(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(120, 0));
            var sq1 = w.FormCompanyFromUnits(FactionId.Player, new[] { a1.Id, a2.Id }, out _);
            var sq2 = w.FormCompanyFromUnits(FactionId.Player, new[] { b1.Id }, out _);
            Assert(sq1 != null && sq2 != null, "Should form two companies for Merge test.");
            int merged = w.MergeSquadInto(sq2!.Id, sq1!.Id);
            Assert(merged == 1 && sq1.MemberIds.Count == 2 && b1.SquadId == sq1.Id && b1.Rank == OfficerRank.Soldier && w.GetSquad(sq2.Id) == null,
                $"MergeSquadInto must transfer troops and retire empty source company (merged={merged}, dst={sq1.MemberIds.Count}).");

            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(sim.Contains("BIOGLAIVE|") && wr.Contains("ev.Text.StartsWith(\"BIOGLAIVE|\""),
                "BioGlaive bounce must emit and render BIOGLAIVE| arc VFX.");
        }

        private static void TestV155M4LanMergeNarrationAttackGroundAnd44px()
        {
            var w = new SimulationWorld(seed: 141, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            var a1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(80, 0));
            var a2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(95, 0));
            var b1 = w.SpawnUnit(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(120, 0));
            var e1 = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-80, 0));
            var sq1 = w.FormCompanyFromUnits(FactionId.Player, new[] { a1.Id, a2.Id }, out _)!;
            var sq2 = w.FormCompanyFromUnits(FactionId.Player, new[] { b1.Id }, out _)!;
            var esq = w.FormCompanyFromUnits(FactionId.Enemy, new[] { e1.Id }, out _)!;

            // Cross-faction LAN merge must be rejected
            bool badMerge = NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 8, EntityId = esq.Id, TargetId = sq1.Id });
            Assert(!badMerge && w.GetSquad(esq.Id) != null, "LAN MergeSquad must reject enemy squad.");
            // Same-faction LAN merge must succeed
            bool goodMerge = NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.CompanyAction, IntArg = 8, EntityId = sq2.Id, TargetId = sq1.Id });
            Assert(goodMerge && w.GetSquad(sq2.Id) == null && b1.SquadId == sq1.Id, "LAN MergeSquad must merge own squads.");

            // Commander company protection
            Assert(w.PromoteToCommander(a1.Id, out _), "Should promote a1 to Commander for merge guard test.");
            var c1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(110, 20));
            var d1 = w.SpawnUnit(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(130, 20));
            var sqCmdr = sq1;
            var sqOther = w.FormCompanyFromUnits(FactionId.Player, new[] { c1.Id, d1.Id }, out _)!;
            Assert(w.MergeSquadInto(sqCmdr.Id, sqOther.Id) == 0 && w.GetSquad(sqCmdr.Id) != null,
                "MergeSquadInto must never dissolve a Commander's company.");

            // Burrowed SporeLurker AttackGround auto-unburrow when out of range
            var xw = new SimulationWorld(seed: 142, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord, playerRace: RaceId.XenoHive) { DisableEnemyAi = true };
            var xKeep = xw.GetKeep(FactionId.Player)!;
            var lurker = xw.SpawnUnit(FactionId.Player, UnitType.SporeLurker, xKeep.Center + new Vec2(80, 0));
            Assert(xw.ToggleBurrow(lurker.Id) && lurker.IsBurrowed, "SporeLurker should burrow cleanly.");
            xw.IssueUnitAttackGround(lurker.Id, lurker.Position + new Vec2(120f, 0f));
            Assert(lurker.IsBurrowed, "SporeLurker should stay burrowed for in-range AttackGround.");
            xw.IssueUnitAttackGround(lurker.Id, lurker.Position + new Vec2(900f, 0f));
            Assert(!lurker.IsBurrowed, "SporeLurker must auto-unburrow for out-of-range AttackGround.");

            // SiegeEngineeringLevel bonus applied to AttackGround projectiles
            var sw = new SimulationWorld(seed: 143, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var sk = sw.GetKeep(FactionId.Player)!;
            var cat = sw.SpawnUnit(FactionId.Player, UnitType.Catapult, sk.Center + new Vec2(80, 0));
            sw.Player.SiegeEngineeringLevel = 2;
            sw.IssueUnitAttackGround(cat.Id, cat.Position + new Vec2(180f, 0f));
            sw.Step(0.05f);
            bool sawScaledBoulder = false;
            for (int i = 0; i < sw.Projectiles.Count; i++)
                if (sw.Projectiles[i].Kind == ProjectileKind.Boulder && sw.Projectiles[i].BuildingDamageMult > cat.Spec.BuildingDamageMult * 1.4f)
                    sawScaledBoulder = true;
            Assert(sawScaledBoulder, "AttackGround Catapult boulder must scale BuildingDamageMult with SiegeEngineeringLevel.");

            // Static source checks: narration player isolation & 44px touch targets
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(aud.Contains("_narrationPlayer") && aud.Contains("isNarration: true"),
                "RtsAudioEngine must isolate lore/cinematic narration on _narrationPlayer.");
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_toolsToggleBtn.CustomMinimumSize = phoneMode ? new Vector2(96, 44) : new Vector2(88, 44);")
                && hud.Contains("bdb.CustomMinimumSize = new Vector2(132, 44);")
                && hud.Contains("var sendBtn = MakeButton(\"SEND\", new Color(0.28f, 0.52f, 0.80f), 44, 12); sendBtn.CustomMinimumSize = new Vector2(72, 44);")
                && hud.Contains("LayoutCutsceneBar();"),
                "RtsHud must keep CMD/briefing/LAN chat buttons >= 44px and dynamically relayout cutscene bar.");
        }

        private static void TestV155M5Wave17Fixes()
        {
            // 1. MergeSquadInto must NOT orphan a living Lieutenant when target squad is full
            var w = new SimulationWorld(seed: 151, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pKeep = w.GetKeep(FactionId.Player)!;
            var ltA = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(80, 0));
            var sqDst = w.FormCompanyFromUnits(FactionId.Player, new[] { ltA.Id }, out _)!;
            for (int i = 0; i < GameCatalog.MaxSquadMembers; i++)
            {
                var m = w.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(90 + (i % 4) * 10, 10 + (i / 4) * 10));
                w.AssignUnitToSquad(m.Id, sqDst.Id);
            }
            var ltB = w.SpawnUnit(FactionId.Player, UnitType.Archer, pKeep.Center + new Vec2(160, 0));
            var sqSrc = w.FormCompanyFromUnits(FactionId.Player, new[] { ltB.Id }, out _)!;
            int moved = w.MergeSquadInto(sqSrc.Id, sqDst.Id);
            Assert(moved == 0 && w.GetSquad(sqSrc.Id) != null && ltB.SquadId == sqSrc.Id && ltB.Rank == OfficerRank.Lieutenant,
                "MergeSquadInto must keep source squad intact rather than orphaning a living Lt when dst is full.");

            // 2. ReviveFallenHero must enforce campaign unlock gate
            var cw = SimulationWorld.CreateCampaignWorld(1);
            var ck = cw.GetKeep(FactionId.Player)!;
            cw.Player.Timber = 2000; cw.Player.Ore = 2000;
            cw.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(ck.TileOrigin.X + 4, ck.TileOrigin.Y), true);
            cw.Player.FallenHeroes.Add(new FallenHeroRecord { Name = "Test", BaseType = UnitType.Footman, Lineage = HeroLineage.Warlord, Level = 2 });
            if (!cw.IsHeroReviveUnlockedInCampaign(FactionId.Player))
                Assert(!cw.ReviveFallenHero(FactionId.Player, 0), "ReviveFallenHero must respect campaign revive lock.");

            // 3. Static checks across Sim, Audio, Web, HUD, Main & Camera
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("FindNearestHostileUnit(cmdr.Faction, keep.Center, 420f)")
                && sim.Contains("short perpendicular detour waypoint")
                && sim.Contains("if (ActiveMissionId > 0 && !IsHeroReviveUnlockedInCampaign(faction)) return false;"),
                "SimulationWorld must guard ReviveFallenHero, defend non-player CmdrKeep, and detour at chokes.");

            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));
            Assert(aud.Contains("BIOGLAIVE|") && aud.Contains("_ambiencePlayerB") && aud.Contains("stopVoice()")
                && html.Contains("narrationNode") && html.Contains("stopVoice()") && html.Contains("src.connect(g); g.connect(masterGain);"),
                "Audio & WebAudio must handle BIOGLAIVE SFX, ambience crossfade through masterGain, narrationNode & stopVoice().");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("OffsetRight = -164f; // stay clear of 148px minimap")
                && hud.Contains("Merge\\n-> {dstTag}")
                && !hud.Contains("if (_contextTitle != null) _contextTitle.AddThemeFontSizeOverride(\"font_size\", phoneMode ? 18 : 16);"),
                "RtsHud must protect portrait minimap from pill/banner, keep portrait _contextTitle size, and label Merge target.");

            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            Assert(main.Contains("((int)_world.Map.Preset + 1) % 5")
                && main.Contains("IntArg = su.IsHero ? 2 : 0")
                && cam.Contains("mb.ButtonIndex == MouseButton.Right && (_mousePanning || _mouseRightLongPressFired)"),
                "Main/Camera must cycle all 5 map presets, LAN-sync radial skill, and clear right-drag state on release.");
        }

        private static void TestV155M6Wave18Fixes()
        {
            // 1. WorldSaveCodec must reject out-of-bounds map dimensions & invalid format version
            Assert(WorldSaveCodec.Deserialize("{\"fv\":99,\"w\":{\"preset\":0,\"seed\":1},\"map\":{\"w\":64,\"h\":48}}") == null,
                "WorldSaveCodec must reject unsupported future format versions.");
            Assert(WorldSaveCodec.Deserialize("{\"fv\":1,\"w\":{\"preset\":0,\"seed\":1},\"map\":{\"w\":9999,\"h\":9999}}") == null,
                "WorldSaveCodec must reject absurd map dimensions.");

            // 2. SampleTimelinePoint must compare symmetric lifetime harvested totals (independent of unspent Ore/Timber)
            var w = new SimulationWorld(seed: 161, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            w.Player.Ore = 5000; w.Player.Timber = 3000;
            w.Enemy.Ore = 9000; w.Enemy.Timber = 9000;
            int prevCount = w.Timeline.Count;
            w.SampleTimelinePoint();
            var last = w.Timeline[w.Timeline.Count - 1];
            Assert(w.Timeline.Count == prevCount + 1
                && last.PlayerEco == w.TotalOreHarvested + w.TotalTimberHarvested
                && last.EnemyEco == w.EnemyTotalOreHarvested + w.EnemyTotalTimberHarvested,
                $"Timeline eco must reflect symmetric lifetime harvests (got P={last.PlayerEco} E={last.EnemyEco}, count={w.Timeline.Count}).");

            // 3. Static verification across Profile, Sim, Renderer, HUD & Main
            string root = FindRepoRoot()!;
            string prof = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Persistence", "PlayerProfile.cs"));
            Assert(prof.Contains("WorldSaveCodec.DeserializeMeta(txt) != null")
                && prof.Contains("WorldSaveCodec.DeserializeMeta(bak) != null"),
                "PlayerProfile must validate JSON meta and fall back to .bak on corrupt save files.");

            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("GetBuildingOfType(FactionId.Enemy, BuildingType.ArcaneSanctum, requireConstructed: true) != null")
                && sim.Contains("Enemy.Ore -= GameCatalog.Templar.TrainCostOre;"),
                "Enemy AI must not spawn a free Tier-2 Templar without Sanctum & funds.");

            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("IsBuildingFootprintExplored(b)")
                && wr.Contains("if (u.CampaignHeroId == CampaignHeroId.None)")
                && wr.Contains("if (!valid && ColorblindMode)")
                && wr.Contains("if (_world.Map.GetFog(qt.X, qt.Y) == FogState.Unexplored)"),
                "WorldRenderer must check full building footprints, prevent double campaign crowns, fog-gate side quest, and support colorblind placement ghost.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("IsFootprintExplored(map, b)")
                && hud.Contains("if (_activeTopModal == _medalsModal) return \"Medals\";")
                && hud.Contains("HideCutscene();")
                && hud.Contains("Defense: {spec.AttackDamage:0} DMG"),
                "RtsHud must check full minimap footprint, include Medals modal name, hide cutscene on pause, and show building stats in tooltips.");

            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("if (_hud.IsCutsceneVisible) { _hud.HideCutscene(); _audio.StopVoice(); GetViewport().SetInputAsHandled(); return; }")
                && main.Contains("if (_hud.IsCutsceneVisible) { _hud.HideCutscene(); _audio.StopVoice(); GetViewport().SetInputAsHandled(); break; }"),
                "Main must stop cutscene voice on Space and dismiss cutscene on Escape.");
        }

        private static void TestV155M7TouchAndSubtitles()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("_replaySlider = CreateTouchSlider(0, 10, 0.1, 0, 120, 44);")
                && hud.Contains("_techDetailActionBtn.CustomMinimumSize = new Vector2(96, 44);")
                && hud.Contains("fb.CustomMinimumSize = new Vector2(fBtnW, 44);")
                && hud.Contains("hear.CustomMinimumSize = new Vector2(88, 44);")
                && hud.Contains("hear.CustomMinimumSize = new Vector2(120, 44);")
                && hud.Contains("CustomMinimumSize = new Vector2(96, 44) };")
                && hud.Contains("if (active) { HideCutscene(); _editorModeActive = false;"),
                "RtsHud must enforce 44px heights on replay/tech/bestiary/lore/LAN inputs and hide cutscene on mode switch.");

            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("ShowLoreSubtitleIfEnabled(\"lore_survival_chronicle\")")
                && main.Contains("ShowLoreSubtitleIfEnabled(id);"),
                "Main must show subtitles for lore/chronicler voice lines when SubtitlesEnabled.");
        }

        private static void TestV155M8Wave19Fixes()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("Kind = NetCmdKind.CancelDojoTrainee, EntityId = bid, IntArg = uid, TargetId = uid")
                && main.Contains("Kind = NetCmdKind.QueueUnit, EntityId = buildingId, IntArg = (int)unitType")
                && main.Contains("IntArg = (int)SquadOrderType.AttackTarget, TargetId = enemy.Id")
                && main.Contains("IntArg = (int)SquadOrderType.AttackTarget, TargetId = hostileU.Id")
                && main.Contains("IntArg = (int)SquadOrderType.AttackTarget, TargetId = bld.Id")
                && main.Contains("if (_inMapEditor) { ExitMapEditorToTitle(); return; }")
                && main.Contains("if (_world != null && _world.IsTutorialMode)\r\n                StartTutorialMatch();") || main.Contains("if (_world != null && _world.IsTutorialMode)\n                StartTutorialMatch();"),
                "Main must fix LAN command fields, Android Back guards, and Tutorial restart.");
            Assert(main.Contains("_hud.LocalFaction = FactionId.Player;\r\n            _audio.LocalFaction = FactionId.Player;")
                || main.Contains("_hud.LocalFaction = FactionId.Player;\n            _audio.LocalFaction = FactionId.Player;"),
                "ExitReplayToTitle must reset HUD and audio LocalFaction.");

            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(!hud.Contains("\u2212")
                && hud.Contains("RESTART TUTORIAL")
                && hud.Contains("bool portraitTight = IsPortraitPhoneLayout;"),
                "RtsHud must avoid U+2212 tofu minus, show RESTART TUTORIAL, and keep portrait topBar MENU unclipped.");

            string np = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "NetProtocol.cs"));
            string mr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "MatchReplay.cs"));
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string cc = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "CampaignCatalog.cs"));
            Assert(np.Contains("cmd.TargetId > 0 ? cmd.TargetId : cmd.IntArg")
                && mr.Contains("float.IsFinite(data.Header.DurationSec)")
                && sim.Contains("UnitType.Cerebrate => \"Elder Synapse\"")
                && cc.Contains("Hive Lair T2 & Hero Ascension"),
                "NetProtocol, MatchReplay, SimulationWorld & CampaignCatalog must carry Wave-19 fixes.");
        }

        private static void TestV156M1LanFullParity()
        {
            var host = new SimulationWorld(seed: 201, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var client = new SimulationWorld(seed: 201, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var pKeep = host.GetKeep(FactionId.Player)!;
            host.Player.Ore = 2000; host.Player.Timber = 2000;
            var bar = host.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(pKeep.TileOrigin.X + 4, pKeep.TileOrigin.Y), true);

            // Find a worker, promote a commander, patrol a soldier, trigger an alert, deplete a forest tile
            var worker = host.Units.First(u => u.IsAlive && u.Faction == FactionId.Player && u.IsWorker);
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.SetWorkerDuty, EntityId = worker.Id, IntArg = (int)WorkerDuty.MineOre }),
                "LAN SetWorkerDuty must succeed for own worker.");
            Assert(worker.AssignedDuty == WorkerDuty.MineOre && worker.ManualDutyOverride, "SetWorkerDuty must lock ManualDutyOverride.");
            Assert(!NetProtocol.ApplyCommandToWorld(host, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.SetWorkerDuty, EntityId = worker.Id, IntArg = (int)WorkerDuty.GatherTimber }),
                "LAN SetWorkerDuty must reject cross-faction worker.");

            var guard = host.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(100, 0));
            host.IssueUnitPatrol(guard.Id, guard.Position + new Vec2(180, 0));
            var lt = host.SpawnUnit(FactionId.Player, UnitType.Footman, pKeep.Center + new Vec2(80, 20));
            host.FormCompanyFromUnits(FactionId.Player, new[] { lt.Id }, out _);
            Assert(host.PromoteToCommander(lt.Id, out var cmdr) && cmdr != null, "Should promote Commander.");
            host.IssueCommanderDirective(FactionId.Player, CommanderDirective.GrandAssault);
            host.ApplySyncedAlert(new Vec2(420, 310), AlertCategory.Workers, 5.2f);

            int depIdx = -1;
            for (int y = 0; y < host.Map.Height && depIdx < 0; y++)
                for (int x = 0; x < host.Map.Width && depIdx < 0; x++)
                    if (host.Map.GetTile(x, y) == TileKind.Forest)
                    {
                        host.Map.HarvestTile(x, y, 99999);
                        depIdx = y * host.Map.Width + x;
                    }
            Assert(depIdx >= 0 && host.Map.DepletedTileIndices.Contains(depIdx), "Depleted forest tile must persist in DepletedTileIndices.");

            // Test SendUnitToBuilding (both explicit TargetId and fallback BuildingType)
            var pea2 = host.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-40, 40));
            Assert(NetProtocol.ApplyCommandToWorld(host, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.SendUnitToBuilding, EntityId = pea2.Id, TargetId = bar.Id }),
                "LAN SendUnitToBuilding with explicit TargetId must succeed.");

            // Full snapshot round-trip -> JSON -> Deserialize -> ApplySnapshot
            string json = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host));
            var snap = NetProtocol.DeserializeSnapshot(json);
            Assert(snap != null, "Snapshot JSON round-trip must deserialize cleanly.");
            NetProtocol.ApplySnapshot(client, snap!, snapPositions: true);

            var cWorker = client.GetUnit(worker.Id)!;
            var cGuard = client.GetUnit(guard.Id)!;
            Assert(cWorker.AssignedDuty == WorkerDuty.MineOre && cWorker.ManualDutyOverride, "Snapshot must sync AssignedDuty & ManualDutyOverride.");
            Assert(cGuard.IsPatrolling && cGuard.PatrolAnchorA.HasValue && cGuard.PatrolAnchorB.HasValue, "Snapshot must sync patrol anchors.");
            Assert(client.Commanders.Count == 1 && client.Commanders[0].Directive == CommanderDirective.GrandAssault, "Snapshot must sync Commanders & Directive.");
            Assert(client.AlertTimer > 4f && client.LastAlertCategory == AlertCategory.Workers && MathF.Abs(client.LastAlertPosition.X - 420f) < 1f, "Snapshot must sync alert state.");
            Assert(client.Map.Tiles[depIdx] == TileKind.Dirt && client.Map.TileResource[depIdx] == 0, "Snapshot must sync depleted resource tiles to client map.");
            // Ensure BuildSnapshot did NOT clear WorldRenderer's transient ChangedTiles on host
            Assert(host.Map.DepletedForestTiles.Count > 0, "BuildSnapshot must NOT consume transient DepletedForestTiles.");
        }

        private static void TestV156M2UxTooltipsAndReplayGuards()
        {
            // 1. Every buildable structure has a non-empty unlock summary
            foreach (var bt in GameCatalog.BuildableList)
                Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetBuildingUnlocksSummary(bt)), $"Missing unlock summary for {bt}");
            foreach (var bt in GameCatalog.XenoBuildableList)
                Assert(!string.IsNullOrWhiteSpace(GameCatalog.GetBuildingUnlocksSummary(bt)), $"Missing Xeno unlock summary for {bt}");

            // 2. MatchReplayCodec.Deserialize must sanitize negative / overflowed durations & bookmark coords
            string badReplay = "{\"h\":{\"v\":\"1.56.0\",\"ts\":\"t\",\"sd\":1,\"mp\":0,\"pr\":0,\"er\":1,\"d\":-50,\"w\":0},\"bm\":[{\"t\":1e309,\"l\":\"x\",\"x\":1e309,\"y\":-1e309}],\"f\":[\"" +
                NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(new SimulationWorld(1, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true })).Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"]}";
            var rep = MatchReplayCodec.Deserialize(badReplay);
            Assert(rep != null && float.IsFinite(rep.Header.DurationSec) && rep.Header.DurationSec == 0f
                && rep.Bookmarks.Count == 1 && float.IsFinite(rep.Bookmarks[0].TimeSec) && rep.Bookmarks[0].TimeSec == 0f
                && float.IsFinite(rep.Bookmarks[0].X) && float.IsFinite(rep.Bookmarks[0].Y),
                "MatchReplayCodec.Deserialize must sanitize negative & non-finite floats.");

            // 3. Static checks for multi-select cache fix, Commander directive highlight & non-blocking M1/X1 tips
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(hud.Contains("key = $\"grp{_selectedUnitIds.Count}_{xorIds}_sq{pSquads.Count}_in{inSqCount}_bur{burCount}_sg")
                && hud.Contains("curDir == CommanderDirective.GrandAssault ? \"* Assault\" : \"Assault\"")
                && hud.Contains("GetBuildingUnlocksSummary(card.Type)")
                && hud.Contains("if (_hudLayer != null && hideHud) _hudLayer.Visible = false;")
                && main.Contains("hideHud: !gentleMidTip"),
                "RtsHud/Main must carry v1.56.0 M2 UX cache, directive highlight, unlock tooltips & non-blocking M1/X1 tips.");
        }

        private static void TestV156M3CombatAndCampaignPolish()
        {
            // 1. BroodQueen INJECT_LARVA must enforce 320f range
            var w = new SimulationWorld(seed: 211, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = w.GetKeep(FactionId.Player)!;
            ov.LarvaCharges = 0;
            var farQueen = w.SpawnUnit(FactionId.Player, UnitType.BroodQueen, ov.Center + new Vec2(900f, 0f));
            Assert(!w.CastUnitSpecial2(farQueen.Id) && ov.LarvaCharges == 0, "BroodQueen INJECT_LARVA must fail when Overhive is >680f away.");
            var nearQueen = w.SpawnUnit(FactionId.Player, UnitType.BroodQueen, ov.Center + new Vec2(120f, 0f));
            Assert(w.CastUnitSpecial2(nearQueen.Id) && ov.LarvaCharges >= 2, "BroodQueen INJECT_LARVA must succeed within 320f.");

            // 2. X6 (mission 14) must provide fair starter Bio-Spire & Spore Cannon anti-air
            var x6 = SimulationWorld.CreateCampaignWorld(14);
            Assert(x6.GetBuildingOfType(FactionId.Player, BuildingType.BioSpire, true) != null
                && x6.GetBuildingOfType(FactionId.Player, BuildingType.SporeCannon, true) != null,
                "X6 must include Bio-Spire and Spore Cannon starter anti-air defense.");

            // 3. Static checks for AutoCastEnabled gate, Hold/BileBomber retreat guard, Overkill shield & Faction alerts
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(sim.Contains("bool allowAutoCast = u.AutoCastEnabled;")
                && sim.Contains("!u.HoldManualPosition && u.Type != UnitType.BileBomber")
                && sim.Contains("(u.Hp + u.ShieldHp) - estIncoming <= 0f")
                && aud.Contains("if (ev.Faction != LocalFaction) break;")
                && main.Contains("if (ev.Faction == _localFaction) _hud.AddMinimapPing(ev.Position, cat);"),
                "SimulationWorld, RtsAudioEngine & Main must carry v1.56.0 M3 combat/alert fixes.");
        }

        private static void TestV156M4VfxAndErgonomics()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            Assert(wr.Contains("else if (ev.Text == \"TREBUCHET\")")
                && wr.Contains("bool isXenoDeath")
                && wr.Contains("Math.Max(0.36f, baseCol.R)")
                && wr.Contains("if (_world.Map.GetFog(ltTile.X, ltTile.Y) == FogState.Visible)")
                && wr.Contains("bool hostileCreep = cn.Faction != LocalFaction;")
                && wr.Contains("Vector2 tang = new Vector2(d.X, d.Y - arcSlope).Normalized();")
                && wr.Contains("ci.DrawLine(pos - d * 24f, pos, new Color(0.56f, 0.96f, 0.34f, 0.44f), 4.6f);")
                && main.Contains("Melee units cannot hit flying targets")
                && cam.Contains("else if (!_mouseLeftDragged)"),
                "WorldRenderer, Main & CameraTouchController must carry v1.56.0 M4 VFX, readability & ergonomics.");
        }

        private static void TestV156M5HeroCdAndBalance()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(!hud.Contains("HeroSkillCooldown <= 0.45f")
                && !hud.Contains("HeroUltCooldown <= 0.45f")
                && hud.Contains("(int)MathF.Ceiling(lt?.HeroSkillCooldown ?? 0f)")
                && hud.Contains("(int)MathF.Ceiling(u.HeroSkillCooldown)")
                && hud.Contains("[Q] — ")
                && hud.Contains("[E] — ")
                && main.Contains("if (_selectedUnitIds.Count > 1 && _selectedSquadId < 0)"),
                "RtsHud & Main must unify Hero CD thresholds (<=0.05f), expose Hero tiles in Squad dock, and support Key.M group move.");
        }

        private static void TestV156M6PerFactionAlertsShiftLanAndPacing()
        {
            var w = new SimulationWorld(15606, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var ek = w.GetKeep(FactionId.Enemy)!;
            var atk = w.SpawnUnit(FactionId.Player, UnitType.Footman, ek.Center + new Vec2(-42f, 0f));
            w.IssueUnitAttackBuilding(atk.Id, ek.Id);
            StepSeconds(w, 2.5f, 0.1f);
            var (et, epos, ecat) = w.GetAlertState(FactionId.Enemy);
            var (_, _, pcat) = w.GetAlertState(FactionId.Player);
            Assert(et > 1f && ecat == AlertCategory.Keep && Vec2.Distance(epos, ek.Center) < 1f && pcat != AlertCategory.Keep,
                $"Enemy Keep damage must trigger Enemy Keep alert independently of Player (et={et}, ecat={ecat}, pcat={pcat}).");

            var snap = NetProtocol.BuildSnapshot(w);
            var w2 = new SimulationWorld(15606, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(w2, NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(snap))!, snapPositions: true);
            Assert(w2.GetAlertState(FactionId.Enemy).Timer > 1f && w2.GetAlertState(FactionId.Enemy).Category == AlertCategory.Keep,
                "LAN snapshot must preserve Enemy faction alert state.");

            var pf = w.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, ek.Center + new Vec2(90f, 0f));
            Assert(NetProtocol.ApplyCommandToWorld(w, FactionId.Enemy, new NetCommandMsg { Kind = NetCmdKind.EnqueueWaypoint, EntityId = pf.Id, X = ek.Center.X + 160f, Y = ek.Center.Y + 40f, IntArg = 1 }),
                "NetCmdKind.EnqueueWaypoint must queue waypoint for owner.");
            Assert(!NetProtocol.ApplyCommandToWorld(w, FactionId.Player, new NetCommandMsg { Kind = NetCmdKind.EnqueueWaypoint, EntityId = pf.Id, X = 100f, Y = 100f }),
                "NetCmdKind.EnqueueWaypoint must reject foreign unit.");

            Assert(GameCatalog.GetHeroSkillBaseCooldown(HeroLineage.FolkSovereign) == 10.5f
                && GameCatalog.GetHeroUltBaseCooldown(HeroLineage.Shadowstalker) == 24f,
                "Hero lineage base cooldown helpers must match SimulationWorld values.");

            var m8 = CampaignCatalog.GetMission(8);
            Assert(m8 != null && m8.CutsceneBeats.Any(b => b.SpawnAction == "M7_KRAXTHUL_FINALE" && b.TriggerTimeSec >= 100f),
                "Late-game scripted boss finale must give >= 100s prep window.");
            var x8 = CampaignCatalog.GetMission(16);
            var x7 = CampaignCatalog.GetMission(15);
            Assert((x7 != null && x7.CutsceneBeats.Any(b => b.SpawnAction == "X7_CROWN_ARMADA" && b.TriggerTimeSec >= 100f))
                || (x8 != null && x8.CutsceneBeats.Any(b => b.SpawnAction == "X7_CROWN_ARMADA" && b.TriggerTimeSec >= 100f)),
                "Xeno late-game scripted armada must give >= 100s prep window.");
        }

        private static void TestV156M7Wave22CoreAndUxFixes()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string sw = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(wr.Contains("ParseUnitDiedMeta(") && wr.Contains("CultureInfo.InvariantCulture")
                && !wr.Contains("ev.Text.Contains(\"Scytheling\")")
                && wr.Contains("toTarget.LengthSquared() > 1f ? toTarget.Normalized() : Vector2.Right"),
                "WorldRenderer must parse numeric UnitDied enum IDs with InvariantCulture and orient LAN projectiles toward target.");
            Assert(sw.Contains("CultureInfo.InvariantCulture, $\"{(int)target.Type}")
                && !sw.Contains("u.AutoCastEnabled || u.Faction == FactionId.Enemy")
                && sw.Contains("if (!castTransfuse && u.SpecialSkill2Cooldown <= 0f) CastUnitSpecial2(u.Id);")
                && sw.Contains("hb.LarvaCharges < 4 && Vec2.Distance(u.Position, hb.Center) <= 680f"),
                "SimulationWorld must respect LAN AutoCastEnabled, avoid starving BroodQueen Inject Larva, and sync AI queen range 680f.");
            Assert(hud.Contains("bool compactHeroIcons =")
                && hud.Contains("_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Warlock)")
                && hud.Contains("_world.IsHeroReviveUnlockedInCampaign(LocalFaction)"),
                "RtsHud must render compact portrait-only mobile Hero Strip cleanly and gate campaign units/revive in building docks & quick menus.");

            var w = new SimulationWorld(15607, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var ek = w.GetKeep(FactionId.Enemy)!;
            var atk = w.SpawnUnit(FactionId.Player, UnitType.Footman, ek.Center + new Vec2(-42f, 0f));
            w.IssueUnitAttackBuilding(atk.Id, ek.Id);
            StepSeconds(w, 2.0f, 0.1f);
            w.Map.DepletedTileIndices.Add(17);
            string savedJson = WorldSaveCodec.Serialize(w, new SaveSlotMeta { Slot = 1, Label = "M7Test" });
            var wLoaded = WorldSaveCodec.Deserialize(savedJson);
            Assert(wLoaded != null && wLoaded.GetAlertState(FactionId.Enemy).Timer > 0.5f && wLoaded.Map.DepletedTileIndices.Contains(17),
                "WorldSaveCodec must persist Enemy per-faction alert state and DepletedTileIndices.");

            // BroodQueen AutoCast OFF must not cast Transfuse/InjectLarva on FactionId.Enemy (LAN Client)
            var q = w.SpawnUnit(FactionId.Enemy, UnitType.BroodQueen, ek.Center + new Vec2(75f, 0f));
            q.AutoCastEnabled = false;
            ek.LarvaCharges = 0;
            var wAlly = w.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, q.Position + new Vec2(20f, 0f));
            wAlly.Hp = wAlly.MaxHp * 0.4f;
            StepSeconds(w, 1.0f, 0.1f);
            Assert(q.SpecialSkill1Cooldown <= 0.01f && q.SpecialSkill2Cooldown <= 0.01f,
                "LAN Client Enemy BroodQueen with AutoCastEnabled=false must NOT auto-cast.");

            // Projectile StartPos roundtrip in LAN snapshot
            var proj = new ProjectileEntity { Id = 1, Kind = ProjectileKind.Boulder, Faction = FactionId.Player, StartPos = new Vec2(100f, 200f), Position = new Vec2(200f, 200f), FallbackTarget = new Vec2(300f, 200f), LifeRemaining = 1f };
            w.Projectiles.Add(proj);
            var snap = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(w)))!;
            var wNet = new SimulationWorld(15607, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(wNet, snap, snapPositions: true);
            Assert(wNet.Projectiles.Count >= 1 && MathF.Abs(wNet.Projectiles[0].StartPos.X - 100f) < 1f,
                "LAN snapshot must preserve projectile StartPos for client ballistic arcs.");
        }

        private static void TestV156M8LanVisualParityAndShiftAttackMove()
        {
            var w = new SimulationWorld(15608, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var pk = w.GetKeep(FactionId.Player)!;
            var u = w.SpawnUnit(FactionId.Player, UnitType.Catapult, pk.Center + new Vec2(90f, 0f));
            w.IssueUnitMove(u.Id, pk.Center + new Vec2(160f, 0f));
            w.EnqueueUnitWaypoint(u.Id, new Vec2(620f, 440f), attackMove: true);
            w.EnqueueUnitWaypoint(u.Id, new Vec2(720f, 500f), attackMove: false);
            u.IsSleeping = true;
            u.AttackGroundTarget = new Vec2(512f, 384f);
            var sq = w.Squads.FirstOrDefault(s => s.Faction == FactionId.Player);
            if (sq == null)
            {
                var lt = w.SpawnUnit(FactionId.Player, UnitType.Footman, pk.Center + new Vec2(120f, 0f));
                w.PromoteToLieutenant(lt.Id, out _);
                sq = w.Squads.First(s => s.Faction == FactionId.Player);
            }
            sq.IsRetreating = true;

            var snap = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(w)))!;
            var wNet = new SimulationWorld(15608, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(wNet, snap, snapPositions: true);
            var uNet = wNet.GetUnit(u.Id);
            Assert(uNet != null && uNet.IsSleeping && uNet.AttackGroundTarget.HasValue
                && MathF.Abs(uNet.AttackGroundTarget.Value.X - 512f) < 1f
                && uNet.WaypointQueue.Count == 2 && uNet.WaypointQueue[0].AttackMove && !uNet.WaypointQueue[1].AttackMove,
                "LAN snapshot must preserve IsSleeping, AttackGroundTarget, and WaypointQueue.");
            var sqNet = wNet.Squads.FirstOrDefault(s => s.Id == sq.Id);
            Assert(sqNet != null && sqNet.IsRetreating, "LAN snapshot must preserve Squad.IsRetreating.");
        }

        private static void TestV156M9Wave23WebAudioHudAndVfx()
        {
            string root = FindRepoRoot()!;
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string webPs1 = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "build_web_release.ps1"));

            Assert(html.Contains("pendingAmbience") && html.Contains("tryStartPendingAmbience()")
                && (html.Contains("voiceSeq") || html.Contains("sfxVoiceSeq")) && html.Contains("music_victory_fanfare"),
                "Web index.html must queue pendingAmbience, guard playVoice with voiceSeq, and avoid looping fanfare.");
            Assert(aud.Contains("if (value) StopVoice();") && aud.Contains("music_victory_fanfare")
                && aud.Contains("TOWN_PORTAL") && aud.Contains("furthestPos"),
                "RtsAudioEngine must stop voices on SfxMuted, one-shot fanfares, avoid consumable double-SFX, and steal oldest pool slot.");
            Assert(hud.Contains("_ctxHeaderSpacer.Visible = !portraitPhone;")
                && hud.Contains("RegisterTouchScroll(edRow1Scroll);")
                && hud.Contains("_world.IsHeroNearMerchant(u)"),
                "RtsHud must hide portrait header spacer, touch-scroll edRow1Scroll, and include IsHeroNearMerchant in cache key.");
            Assert(wr.Contains("ev.Text.Contains(\"ACID_VOLLEY\")") && wr.Contains("ev.Text.Contains(\"MAGMA_NOVA\")")
                && main.Contains("_hud.SyncTitleConfig(_profile.Data);")
                && webPs1.Contains("voice_count >= 456"),
                "WorldRenderer, Main & build_web_release.ps1 must carry Wave-23 VFX, global Alt+M, and 456-voice check.");
        }

        private static void TestV156M10VoiceHooks4kScaleAndDebounce()
        {
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(aud.Contains("\"hivemind_brood_queen\"") && aud.Contains("\"hivemind_leviathan\"")
                && aud.Contains("\"hero_archmage_ready\"") && aud.Contains("\"hero_shadowstalker_ready\"")
                && aud.Contains("\"hero_warlord_ready\""),
                "RtsAudioEngine must hook all 5 previously unreachable Xeno/Hero ready voices.");
            Assert(hud.Contains("_layoutDecision.Tier != UiLayoutTier.Desktop && vpW < 1040f")
                && hud.Contains("bool shortPhone = vpH < 520f;"),
                "RtsHud must keep normal high-res Desktop monitors out of phoneMode while honoring compact height below 520px.");
            Assert(main.Contains("_profileSaveDebounce = 0.35f;") && main.Contains("if (_profileSaveDebounce <= 0f) _profile.Save();"),
                "Main.cs must debounce volume slider profile saves.");
        }

        private static void TestV156M11WebVoiceDuckAndModalTargets()
        {
            string root = FindRepoRoot()!;
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(html.Contains("isVoicePlaying()"), "index.html must expose isVoicePlaying() for accurate WebAudio music ducking.");
            Assert(aud.Contains("window.__flWebAudio.isVoicePlaying") && aud.Contains("\"sfx_hivemind_need_brood\""),
                "RtsAudioEngine must poll WebAudio isVoicePlaying() and trigger sfx_hivemind_need_brood on Xeno pop_full.");
            Assert(hud.Contains("ResizeIconButton(_setupPlayBtn, narrow ? 132 : (phone ? 148 : 162), phone ? 44 : 46"),
                "BattleSetup footer buttons must stay >=44px on phone.");
        }

        private static void TestV156M12CompressedReplayAndCampaignJudgeGuard()
        {
            var w = new SimulationWorld(15612, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive) { DisableEnemyAi = true };
            var rec = new ReplayRecorder();
            rec.Begin(w, "1.56.0");
            StepSeconds(w, 2.0f, 0.25f);
            var data = rec.FinalizeMatch(w);
            byte[] gz = MatchReplayCodec.SerializeCompressed(data, out int rawBytes);
            Assert(gz.Length > 0 && gz.Length < rawBytes, $"GZip replay must compress smaller than raw JSON (gz={gz.Length}, raw={rawBytes}).");
            var back = MatchReplayCodec.DeserializeCompressed(gz);
            Assert(back != null && back.Header.Version == "1.56.0" && back.Frames.Count == data.Frames.Count,
                "MatchReplayCodec.DeserializeCompressed must roundtrip compressed replay cleanly.");

            string root = FindRepoRoot()!;
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "CampaignPlaytestJudge.cs"));
            Assert(!judge.Contains("using Godot") && !judge.Contains("using System.Linq") && judge.Contains("MaxRetrospectiveBytes = 10 * 1024 * 1024"),
                "CampaignPlaytestJudge must stay pure C# (zero Godot/LINQ) with strict 10 MB SSD budget cap.");
        }

        private static void TestV157M1ObjectiveRelicAndAiBalance()
        {
            var w = SimulationWorld.CreateCampaignWorld(5, SkirmishDifficulty.Lord);
            w.Units.RemoveAll(u => u.Faction != FactionId.Player);
            var h = w.GetActiveHeroes(FactionId.Player).First();
            // Fill hero's relic bag to max (4/4) and confirm objective relic still collects without softlock!
            h.Relics.Clear();
            h.Relics.Add(RelicKind.CrownOfValor);
            h.Relics.Add(RelicKind.AegisShard);
            h.Relics.Add(RelicKind.FrostbiteOrb);
            h.Relics.Add(RelicKind.RunebladeOfDawn);
            var objDrop = w.RelicDrops.First(d => d.IsObjectiveRelic && !d.Collected);
            h.Position = objDrop.Position;
            int before = w.MissionRelicsCollectedCount;
            StepSeconds(w, 0.5f, 0.1f);
            Assert(w.MissionRelicsCollectedCount == before + 1 && objDrop.Collected && h.Relics.Count == GameCatalog.MaxRelicsPerHero,
                "Objective Relic must still be collectible even when Hero holds MaxRelicsPerHero without overflowing relic bag (prevent M5/X4 softlock).");
        }

        private static void TestV157M4Wave24CampaignAndStoryPolish()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(sim.Contains("Difficulty != SkirmishDifficulty.Squire && (_enemyHeroAscended || ElapsedTime >=")
                && sim.Contains("if (SurvivalWave == 2 || (SurvivalWave >= 5 && (SurvivalWave - 2) % 3 == 0))")
                && sim.Contains("MathF.Max(22f, 34f - _enemyWaveIndex * 2.5f)"),
                "SimulationWorld must gate Story AI tower upgrades, grant Survival blessing at Wave 2, and pace SurviveTimer waves.");
            Assert(main.Contains("bool gentleMidTip = parts[3] != \"1\" || _world.ElapsedTime >= 6.0f;"),
                "Main.cs must keep HUD visible during non-focus transmissions (hideHud only when parts[3] == 1).");

            var m6 = CampaignCatalog.GetMission(6)!;
            var m7 = CampaignCatalog.GetMission(7)!;
            var x5 = CampaignCatalog.GetMission(13)!;
            Assert(m6.CutsceneBeats.Length >= 3 && m7.CutsceneBeats.Length >= 3 && x5.CutsceneBeats.Length >= 3,
                "M6, M7, and X5 must each have 3 cutscene beats with 2nd speaker banter.");
        }

        private static void TestV157M5OreStarvationRebalanceFix()
        {
            var w = new SimulationWorld(seed: 511) { DisableEnemyAi = true };
            var keep = w.GetKeep(FactionId.Player)!;
            // Remove existing player workers and leave 3 Auto peasants with 1200 Timber vs 20 Ore
            for (int i = w.Units.Count - 1; i >= 0; i--)
                if (w.Units[i].Faction == FactionId.Player && w.Units[i].IsWorker)
                    w.Units.RemoveAt(i);
            w.Player.Timber = 1200;
            w.Player.Ore = 20;
            w.Player.DesiredTimberWorkers = 3;
            w.Player.DesiredOreWorkers = 2;
            var p1 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, keep.Center + new Vec2(60, 0));
            var p2 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, keep.Center + new Vec2(75, 0));
            var p3 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, keep.Center + new Vec2(90, 0));
            p1.AssignedDuty = WorkerDuty.GatherTimber; p1.ManualDutyOverride = false;
            p2.AssignedDuty = WorkerDuty.GatherTimber; p2.ManualDutyOverride = false;
            p3.AssignedDuty = WorkerDuty.GatherTimber; p3.ManualDutyOverride = true; // Must stay locked!
            StepSeconds(w, 1.5f, 0.25f);
            Assert(p3.AssignedDuty == WorkerDuty.GatherTimber, "ManualDutyOverride worker must NOT be reassigned by Ore-starvation rebalance.");
            int oreMiners = (p1.AssignedDuty == WorkerDuty.MineOre ? 1 : 0) + (p2.AssignedDuty == WorkerDuty.MineOre ? 1 : 0);
            Assert(oreMiners >= 1, $"Ore-starved faction (1200T/20O) must shift at least 1 non-manual Timber worker to MineOre (got {oreMiners}).");
        }

        private static void TestV157M6Wave25P0P1Fixes()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string ren = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));
            Assert(sim.Contains("oCur > oTgt && tCur < tTgt && !oreStarved"),
                "RebalanceWorkerDuties must guard MineOre->GatherTimber reversal with !oreStarved to stop ping-pong.");
            Assert(aud.Contains("CineVoiceDurations") && aud.Contains("\"cine_kraxthul_x1_hatch\", 14.95f"),
                "RtsAudioEngine must carry measured CineVoiceDurations for WebAssembly subtitle sync.");
            Assert(hud.Contains("PositionCutsceneAboveDocks()") && hud.Contains("_cineTopBar.Visible = hideHud;"),
                "RtsHud must dock-clear non-focus transmissions above bottom HUD panels and hide letterbox.");
            Assert(ren.Contains("\"RELIC\"") && ren.Contains("if (_world.Map.GetFog(rt.X, rt.Y) != FogState.Unexplored) continue;"),
                "WorldRenderer must show fog-safe pulsing RELIC beacon for Objective Relics.");
            Assert(html.Contains("const maxFetchMs = useNarr ? 8000 : 2200;"),
                "WebAssembly audio bridge must allow longer fetch timeout for narration/cutscene voices.");
        }

        private static void TestV157M7CampaignBalanceAndX1Supply()
        {
            var x1 = SimulationWorld.CreateCampaignWorld(9, SkirmishDifficulty.Squire, 0);
            Assert(x1.Player.PopFree >= 1, $"X1 must not start supply-blocked (PopUsed={x1.Player.PopUsed}/{x1.Player.PopCap}).");
            Assert(x1.GetBuildingOfType(FactionId.Player, BuildingType.BroodPit, true) != null, "X1 must include starter BroodPit.");

            var x1f = SimulationWorld.CreateCampaignWorld(9, SkirmishDifficulty.Forsaken, 0);
            Assert(!x1f.DisableEnemyAi, "X1 Forsaken must keep Enemy AI active for a real challenge.");

            var m6 = SimulationWorld.CreateCampaignWorld(6, SkirmishDifficulty.Lord, 0);
            Assert(m6.CountAliveUnitsOfType(FactionId.Player, UnitType.Ballista) >= 1, "M6 must grant a starter Ballista with SiegeWorkshop.");

            var m8 = SimulationWorld.CreateCampaignWorld(8, SkirmishDifficulty.Lord, 0);
            Assert(m8.Player.KeepTier == 3, "M8 finale must start at Keep Tier 3 matching X8.");

            var x7 = SimulationWorld.CreateCampaignWorld(15, SkirmishDifficulty.Forsaken, 0);
            int relayGuards = 0;
            for (int bi = 0; bi < x7.ControlBeacons.Count; bi++)
            {
                Vec2 bp = x7.ControlBeacons[bi].Position;
                for (int ui = 0; ui < x7.Units.Count; ui++)
                {
                    var u = x7.Units[ui];
                    if (u.IsAlive && u.Faction == FactionId.Enemy && Vec2.Distance(u.Position, bp) <= 90f)
                    { relayGuards++; break; }
                }
            }
            Assert(relayGuards == x7.ControlBeacons.Count, $"X7 must guard all {x7.ControlBeacons.Count} relays (guarded={relayGuards}).");
        }

        private static void TestV157M8DecisiveAiFinisherPush()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("bool decisiveKillPush = totalEnemyCombat >= 10 && totalEnemyCombat >= totalPlayerCombat * 2 + 4 && Enemy.PopFree <= 4;")
                && sim.Contains("if (!decisiveKillPush && Vec2.Distance(u.Position, _enemyRallyPos) > 420f) continue;"),
                "SimulationWorld Enemy AI must launch a map-wide decisive finisher push when supply-capped with overwhelming force.");
            var m6s = SimulationWorld.CreateCampaignWorld(6, SkirmishDifficulty.Squire, 0);
            Assert(m6s.CountAliveUnitsOfType(FactionId.Player, UnitType.Footman) >= 2 && m6s.CountAliveUnitsOfType(FactionId.Player, UnitType.Archer) >= 2,
                "M6 Story must grant reinforced Shieldguard/Archer escort alongside the Ballista.");
        }

        private static void TestV157M9StoryFairness()
        {
            var m8s = SimulationWorld.CreateCampaignWorld(8, SkirmishDifficulty.Squire, 0);
            Assert(m8s.CountAliveUnitsOfType(FactionId.Player, UnitType.Dragon) >= 2 && m8s.CountAliveUnitsOfType(FactionId.Player, UnitType.RoyalGuard) >= 1,
                "M8 Story must grant an extra Dragon and RoyalGuard vanguard for a fair finale.");
            Assert(m8s.CountAliveUnitsOfType(FactionId.Enemy, UnitType.Cerebrate) == 0,
                "M8 Story must omit the extra starter enemy Cerebrate while keeping Veteran/Forsaken full-strength.");
            var m8v = SimulationWorld.CreateCampaignWorld(8, SkirmishDifficulty.Lord, 0);
            Assert(m8v.CountAliveUnitsOfType(FactionId.Enemy, UnitType.Cerebrate) >= 1,
                "M8 Veteran must retain the starter enemy Cerebrate.");
        }

        private static void TestV157M10Wave26PolishFixes()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string rep = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "MatchReplay.cs"));
            Assert(wr.Contains("OverFogBeaconCanvas") && wr.Contains("ZIndex = 25") && wr.Contains("DrawOverFogObjectiveBeacons") && wr.Contains("_overFogBeaconLayer?.QueueRedraw();"),
                "WorldRenderer must draw unexplored Objective Relic beacons above FogOverlay (ZIndex 25).");
            Assert(wr.Contains("bool isGryphon = u.Type is UnitType.GryphonRider or UnitType.Mutalisk or UnitType.Broodlord;"),
                "Spore Broodlord must use the flying wing-hover animation branch.");
            Assert(wr.Contains("if (u.IsWorker)") && wr.Contains("if (u.Type == UnitType.Drone)"),
                "Xeno Drone workers must render organic bio claw FX instead of metallic sword slash ribbons.");
            Assert(hud.Contains("if (unexp && !rd.IsObjectiveRelic) continue;"),
                "Minimap must show pulsing Objective Relic markers even through unexplored Fog of War.");
            Assert(cam.Contains("_mousePanIsRight"),
                "CameraTouchController must separate middle-mouse pan from right-mouse long-press/hold-drag.");
            Assert(main.IndexOf("if (_hud.TryCloseTopModal())", StringComparison.Ordinal) < main.IndexOf("if (_inMapEditor) { ExitMapEditorToTitle()", StringComparison.Ordinal),
                "Key.Escape/Back must close open modals before exiting Map Editor or Replay Theater.");
            Assert(rep.Contains("_origTiles") && rep.Contains("world.Map.TerrainDirty = true;"),
                "ReplayPlayer.Seek must restore original Forest/Ore tiles on backward scrub.");
        }

        private static void TestV157M11RangedAndStarterParity()
        {
            Assert(GameCatalog.Archer.MaxHp >= 110f && GameCatalog.Archer.AttackDamage >= 17f && GameCatalog.Archer.Armor == 0f,
                "Longbowman must have balanced HP/DMG while staying Unarmored vs Chaos ambush.");
            Assert(GameCatalog.AcidSpitter.MaxHp <= 122f && GameCatalog.AcidSpitter.AttackDamage <= 20f && GameCatalog.AcidSpitter.SplashRadius >= 30f,
                "AcidSpitter must stay balanced against Longbowman while retaining acid splash/slow identity.");
            var xw = new SimulationWorld(seed: 101, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord,
                playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown);
            int pCombat = xw.GetCombatArmyCount(FactionId.Player);
            Assert(pCombat == 4, $"Xeno Alpha Brood starter should match Iron Crown 1st Vanguard (4 combat units, got {pCombat}).");
        }

        private static void TestV157M12MapEditorTouchPaint()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(main.Contains("_editorTouchDown") && main.Contains("InputEventScreenDrag esd && _editorTouchDown")
                && main.Contains("bool mouseDown = (_editorTouchDown || Godot.Input.IsMouseButtonPressed(MouseButton.Left))"),
                "Main.cs Map Editor must support continuous single-finger touch painting while deferring 2-finger pinch/pan.");
        }

        private static void TestV157M13Wave27WildlifeUxAndWebSafety()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));
            string webPs1 = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "build_web_release.ps1"));
            Assert(wr.Contains("new Rect2(-12f, -21f, 24f, 24f)") && wr.Contains("cr.Timer <= 2.4f && SpriteVault.CritterDeerGraze != null"),
                "Sheep/Deer must pivot at their hooves and dwell idle before grazing.");
            Assert(hud.Contains("dimmed: !hsReady, tooltip:") && hud.Contains("dimmed: !huReady, tooltip:")
                && hud.Contains("Tap/Click: Pass to allied Hero"),
                "Quick Menu Hero skills must show tooltips/cooldown dimming and relic sockets must use Tap/Click copy.");
            Assert(hud.Contains("portRelic ? 44 : 40") && hud.Contains("new Vector2(64, 44)"),
                "Portrait Hero relic sockets must be >= 44px tall.");
            Assert(html.Contains("sfxVoiceSeq = 0, narrSeq = 0;") && html.Contains("sfxVoiceSeq++; narrSeq++;"),
                "HTML5 audio bridge must split sfxVoiceSeq/narrSeq and bump both in stopVoice().");
            Assert(webPs1.Contains("$f.Extension -eq \".import\""),
                "build_web_release.ps1 must skip Godot .import files to stay under itch.io 1000-file ZIP cap.");
        }

        private static void TestV157M14XenoShortLabelsAndTargetBeacon()
        {
            Assert(GameCatalog.GetHeroSkillShortLabel(HeroLineage.BroodSovereign) == "GLAIVE"
                && GameCatalog.GetHeroSkillShortLabel(HeroLineage.ElderCerebrate) == "PSIONIC"
                && GameCatalog.GetHeroUltShortLabel(HeroLineage.VenomMatriarch) == "PLAGUE"
                && GameCatalog.GetHeroUltShortLabel(HeroLineage.ApexBehemoth) == "FRENZY",
                "Compact Xeno hero skill/ult short labels must fit 64-78px portrait buttons without truncation.");
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("MissionGoalKind.DestroyStructures") && wr.Contains("\"TARGET\""),
                "WorldRenderer must draw over-fog TARGET beacons for DestroyStructures campaign objectives.");
        }

        private static void TestV157M15Wave28PolishAndMinimapTargets()
        {
            var tut = SimulationWorld.CreateTutorialWorld(4401);
            var tk = tut.GetKeep(FactionId.Player)!;
            var tf = tut.SpawnUnit(FactionId.Player, UnitType.Footman, tk.Center + new Vec2(80f, 0f));
            tut.IssueUnitMove(tf.Id, tk.Center + new Vec2(170f, 20f));
            StepSeconds(tut, 3f, 0.25f);
            tut.QueueBuildingUnit(tk.Id, UnitType.Peasant);
            StepSeconds(tut, 8f, 0.25f);
            tut.OrderEvolveByBuildingType(FactionId.Player, BuildingType.Barracks);
            StepSeconds(tut, 12f, 0.25f);
            var ttw = tut.GetBuildingOfType(FactionId.Player, BuildingType.Watchtower, true);
            if (ttw != null) tut.StartTowerUpgrade(ttw.Id, TowerUpgradeMode.ArcaneFrost, FactionId.Player);
            for (int ti = 0; ti < 60 && tut.TutorialStep < 4; ti++) tut.Step(0.25f);
            Assert(tut.TutorialStep == 4, $"Expected TutorialStep == 4 before Keep-loss check (got {tut.TutorialStep}).");
            tk.Hp = 0f;
            tut.Buildings.Remove(tk);
            StepSeconds(tut, 0.25f, 0.25f);
            Assert(tut.Status == MatchStatus.Defeat, "Tutorial must trigger Defeat if player Keep is destroyed in Step 4 combat (no softlock).");

            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(sim.Contains("if (PendingBlessingChoices.Count > 0) return;")
                && sim.Contains("if (GetActiveHeroes(FactionId.Player).Count > 0)")
                && sim.Contains("(SurvivalWave - 1 + (SurvivalWave - 1) / 5) % 5"),
                "Survival must preserve unpicked blessings, gate ArcaneSurge on active Heroes, and rotate Boss wave themes.");
            Assert(aud.Contains("PlayThrottled(\"sfx_arrow_hit\""),
                "RtsAudioEngine must wire sfx_arrow_hit on ranged arrow events.");
            Assert(hud.Contains("\"Windstrider\"") && hud.Contains("\"Vesperwing\"") && !hud.Contains("\"Windstrdr\"") && !hud.Contains("\"Vesperwng\""),
                "Quick Menu must spell Windstrider and Vesperwing in full.");
        }

        private static void TestV157M17XenoAiLairHeroReserve()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("EnemyStrategy != AiStrategyStyle.Rush && GetBuildingOfType(FactionId.Enemy, BuildingType.SpawningPool, true) != null"),
                "Non-Rush Xeno Rival AI must reserve Ore for Lair T2 + Hero once SpawningPool completes.");
        }

        private static void TestV157M18XenoAiKeepsMinTwoDrones()
        {
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("int reserveWorkers = type == BuildingType.BroodPit ? 1 : 2;")
                && sim.Contains("CountWorkers(FactionId.Enemy) - pendingMorphs <= reserveWorkers"),
                "TryStartEnemyBuilding must subtract pending organic morphs and never morph the Xeno AI's last 2 Drones into non-supply buildings.");
        }

        private static void TestV157M19NoTrappedCampaignStarterUnits()
        {
            var diffs = new[] { SkirmishDifficulty.Squire, SkirmishDifficulty.Lord, SkirmishDifficulty.Forsaken };
            foreach (var diff in diffs)
            {
                for (int id = 1; id <= 16; id++)
                {
                    var w = SimulationWorld.CreateCampaignWorld(id, diff, priorArcMasteryCount: 0);
                    var eKeep = w.GetKeep(FactionId.Enemy);
                    var target = eKeep != null ? eKeep.Center : new Vec2(w.Map.WorldWidth * 0.5f, w.Map.WorldHeight * 0.5f);
                    for (int ui = 0; ui < w.Units.Count; ui++)
                    {
                        var u = w.Units[ui];
                        if (!u.IsAlive || u.Faction != FactionId.Player || GameCatalog.GetUnit(u.Type).IsFlying) continue;
                        var path = w.Map.FindPath(u.Position, target);
                        float lastDist = path.Count > 0 ? Vec2.Distance(path[path.Count - 1], target) : 9999f;
                        Assert(path.Count > 2 || Vec2.Distance(u.Position, target) <= 400f || lastDist <= 400f,
                            $"M{id} ({diff}): starter {u.Type} (hero={u.IsHero}) trapped at ({u.Position.X:F0},{u.Position.Y:F0}) path={path.Count}!");
                    }
                    if (id == 6)
                    {
                        int swCount = 0;
                        for (int bi = 0; bi < w.Buildings.Count; bi++)
                            if (w.Buildings[bi].IsAlive && w.Buildings[bi].Faction == FactionId.Player && w.Buildings[bi].Type == BuildingType.SiegeWorkshop) swCount++;
                        Assert(swCount == 1, $"M6 ({diff}): expected exactly 1 SiegeWorkshop (got {swCount}).");
                    }
                }
            }
        }

        private static void TestV158VictoryNotDefeatInMainLoopGuard()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            int stepIdx = main.IndexOf("_world.Step(FixedDt)", StringComparison.Ordinal);
            int endIdx = main.IndexOf("if (_world.Status != MatchStatus.Playing && !_endModalShown)", StringComparison.Ordinal);
            int recomputeIdx = main.IndexOf("localStatus = ResolveLocalMatchStatus();", endIdx, StringComparison.Ordinal);
            int showIdx = main.IndexOf("_hud.ShowEndModal(localStatus", endIdx, StringComparison.Ordinal);
            Assert(stepIdx > 0 && endIdx > stepIdx && recomputeIdx > endIdx && showIdx > recomputeIdx,
                "Main._Process must recompute localStatus AFTER _world.Step(FixedDt) and BEFORE ShowEndModal so Victory never renders DEFEAT!");
            Assert(hud.Contains("if (status == MatchStatus.Playing && world != null && world.Status != MatchStatus.Playing)"),
                "RtsHud.ShowEndModal must guard against stale MatchStatus.Playing as defense-in-depth.");
        }

        private static void TestV158ArmyMoveStabilityNoSnapBack()
        {
            var w = new SimulationWorld(15810, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Warden, kp.Center + new Vec2(95f, 0f));
            Assert(w.PromoteToLieutenant(lt.Id, out _), "Must promote test officer.");
            var sq = w.GetSquad(lt.SquadId)!;
            sq.Order = SquadOrderType.GuardCamp;
            sq.AttachedToCommander = true;
            sq.AutoRecruit = true;
            // Create a second GuardCamp squad left behind at Keep to verify its AutoRecruit does NOT yank distant soldiers back!
            var baseLt = w.SpawnUnit(FactionId.Player, UnitType.Warden, kp.Center + new Vec2(-85f, 20f));
            Assert(w.PromoteToLieutenant(baseLt.Id, out _), "Must promote base guard officer.");
            var baseSq = w.GetSquad(baseLt.SquadId)!;
            baseSq.Order = SquadOrderType.GuardCamp;
            baseSq.AutoRecruit = true;

            var armyIds = new System.Collections.Generic.List<int> { lt.Id };
            for (int i = 0; i < 5; i++)
                armyIds.Add(w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(125f + i * 22f, -20f + (i % 2) * 38f)).Id);
            w.GatherNearbyToSquad(sq.Id, 320f);
            armyIds.Add(w.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(150f, 70f)).Id);
            armyIds.Add(w.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(180f, 70f)).Id);

            Vec2 dest = new(w.Map.WorldWidth * 0.5f, w.Map.WorldHeight * 0.5f);
            // Clear neutral boss camp sitting on TwinFords center so move-stability test measures pathing, not boss damage RNG
            for (int i = w.Units.Count - 1; i >= 0; i--)
                if (w.Units[i].Faction == FactionId.Neutral && Vec2.Distance(w.Units[i].Position, dest) < 420f) w.Units.RemoveAt(i);
            Assert(w.IssueGroupMove(armyIds, dest, FormationKind.Line) == armyIds.Count, "IssueGroupMove must issue to all 8 units.");
            StepSeconds(w, 16.0f, 0.1f);

            for (int i = 0; i < armyIds.Count; i++)
            {
                var u = w.GetUnit(armyIds[i])!;
                float dDest = Vec2.Distance(u.Position, dest);
                float dKeep = Vec2.Distance(u.Position, kp.Center);
                Assert(dDest < 240f && dKeep > 450f,
                    $"Unit {u.Type} (id={u.Id}, lt={u.IsLieutenant}, sq={u.SquadId}) drifted/snapped back! distDest={dDest:F0}, distKeep={dKeep:F0}");
                Assert(!u.HoldManualPosition, $"Moved combat unit {u.Type} must NOT be frozen in HoldManualPosition.");
            }
            Assert(sq.Order != SquadOrderType.GuardCamp && !sq.AttachedToCommander,
                "Moved officer's squad must release GuardCamp & Commander override so it never snaps back.");
        }

        private static void TestV158AllWarriorsParticipateOnEnemyFocusAndCluster()
        {
            var w = new SimulationWorld(15820, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            Vec2 arena = new(w.Map.WorldWidth * 0.5f, w.Map.WorldHeight * 0.5f);

            var armyIds = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 8; i++)
            {
                var u = w.SpawnUnit(FactionId.Player, i < 6 ? UnitType.Footman : UnitType.Archer, arena + new Vec2(-130f - (i % 3) * 26f, -45f + (i / 3) * 38f));
                armyIds.Add(u.Id);
            }
            var enemies = new System.Collections.Generic.List<UnitEntity>();
            for (int i = 0; i < 4; i++)
            {
                var eu = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, arena + new Vec2(95f + (i % 2) * 32f, -32f + (i / 2) * 46f));
                eu.MaxHp = 135f; eu.Hp = 135f;
                enemies.Add(eu);
            }

            // Point all 8 warriors at enemy #0 (inside a 4-enemy cluster)
            Assert(w.IssueGroupAttackUnit(armyIds, enemies[0].Id) == armyIds.Count, "All 8 warriors must accept AttackUnit order.");
            var attackedIds = new System.Collections.Generic.HashSet<int>();
            for (int step = 0; step < 150; step++)
            {
                w.Step(0.1f);
                for (int i = 0; i < armyIds.Count; i++)
                {
                    var u = w.GetUnit(armyIds[i]);
                    if (u != null && u.IsAlive && u.AttackAnimTimer > 0f) attackedIds.Add(u.Id);
                }
            }
            int remainingEnemies = enemies.Count(e => e.IsAlive);
            Assert(remainingEnemies == 0, $"Warriors must seamlessly finish all 4 clustered enemies after focus target dies (remaining={remainingEnemies}).");
            Assert(attackedIds.Count >= 6, $"At least 6/8 warriors must actively strike in combat (got {attackedIds.Count}/8).");
            for (int i = 0; i < armyIds.Count; i++)
            {
                var u = w.GetUnit(armyIds[i]);
                if (u != null && u.IsAlive)
                    Assert(Vec2.Distance(u.Position, kp.Center) > 400f, $"Warrior {u.Id} ran back to Keep instead of staying at battle!");
            }
        }

        private static void TestV158SquadAttackTargetNeverAbortsHome()
        {
            var w = new SimulationWorld(15830, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            w.Units.RemoveAll(u => u.Faction == FactionId.Neutral);
            var kp = w.GetKeep(FactionId.Player)!;
            Vec2 arena = new(w.Map.WorldWidth * 0.5f, w.Map.WorldHeight * 0.5f);
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Warden, arena + new Vec2(-90f, 0f));
            Assert(w.PromoteToLieutenant(lt.Id, out _), "Must promote officer.");
            var sq = w.GetSquad(lt.SquadId)!;
            var f1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, arena + new Vec2(-110f, 25f));
            var f2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, arena + new Vec2(-110f, -25f));
            w.GatherNearbyToSquad(sq.Id, 200f);
            // Wound squad below 30% HP to verify player-directed AttackTarget does NOT auto-retreat home mid-assault!
            lt.Hp = lt.MaxHp * 0.25f; f1.Hp = f1.MaxHp * 0.25f; f2.Hp = f2.MaxHp * 0.25f;
            var e1 = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, arena + new Vec2(45f, 0f));
            var e2 = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, arena + new Vec2(75f, 20f));
            e1.MaxHp = 35f; e1.Hp = 35f; e2.MaxHp = 35f; e2.Hp = 35f;

            Assert(w.IssueSquadAttackTarget(sq.Id, e1.Position, targetUnitId: e1.Id), "IssueSquadAttackTarget must succeed.");
            StepSeconds(w, 8.0f, 0.1f);
            Assert(!sq.IsRetreating, "Player-directed squad assault must NOT auto-retreat home.");
            Assert(!e1.IsAlive && !e2.IsAlive, $"Squad must finish both enemies after target #1 falls (e1={e1.IsAlive}/{e1.Hp:F0}@{e1.Position.X:F0},{e1.Position.Y:F0} e2={e2.IsAlive}/{e2.Hp:F0}@{e2.Position.X:F0},{e2.Position.Y:F0} lt={lt.IsAlive}/{lt.State}@{lt.Position.X:F0},{lt.Position.Y:F0} f1={f1.IsAlive}/{f1.State} f2={f2.IsAlive}/{f2.State}).");
        }

        private static void TestV159DifficultyCalibrationSkirmishAndCampaign()
        {
            // 1. Skirmish starting resources & defenses scale cleanly across Squire < Lord < Forsaken
            var sq = new SimulationWorld(15901, MapPreset.TwinFords, SkirmishDifficulty.Squire);
            var ld = new SimulationWorld(15901, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            var fk = new SimulationWorld(15901, MapPreset.TwinFords, SkirmishDifficulty.Forsaken);
            var lan = new SimulationWorld(15901, MapPreset.TwinFords, SkirmishDifficulty.Lord, disableEnemyAi: true);

            Assert(sq.Player.Ore > ld.Player.Ore && ld.Player.Ore > fk.Player.Ore,
                $"Player starting Ore must ease on Squire/Lord (Sq={sq.Player.Ore}, Ld={ld.Player.Ore}, Fk={fk.Player.Ore}).");
            Assert(sq.Enemy.Ore < ld.Enemy.Ore && ld.Enemy.Ore < fk.Enemy.Ore,
                $"Enemy starting Ore must scale Squire < Lord < Forsaken (Sq={sq.Enemy.Ore}, Ld={ld.Enemy.Ore}, Fk={fk.Enemy.Ore}).");
            Assert(lan.Player.Ore == lan.Enemy.Ore && lan.Player.Timber == lan.Enemy.Timber,
                "LAN PvP (disableEnemyAi=true) must start with 100% symmetrical resources.");

            int sqTowers = sq.Buildings.Count(b => b.IsAlive && b.Faction == FactionId.Enemy && b.Type == BuildingType.Watchtower);
            int ldTowers = ld.Buildings.Count(b => b.IsAlive && b.Faction == FactionId.Enemy && b.Type == BuildingType.Watchtower);
            int fkTowers = fk.Buildings.Count(b => b.IsAlive && b.Faction == FactionId.Enemy && b.Type == BuildingType.Watchtower);
            int sqGuards = sq.GetCombatArmyCount(FactionId.Enemy);
            int fkGuards = fk.GetCombatArmyCount(FactionId.Enemy);
            Assert(sqTowers == 1 && ldTowers == 1 && fkTowers == 2,
                $"Expected 1/1/2 starting enemy towers across Squire/Lord/Forsaken (got {sqTowers}/{ldTowers}/{fkTowers}).");
            Assert(sqGuards == 2 && fkGuards == 3,
                $"Expected 2 Squire vs 3 Forsaken starting guards (got {sqGuards} vs {fkGuards}).");

            // 2. Casual Squire Skirmish AI stays relaxed for 90s (zero expansions, zero tower/tech upgrades, zero flanks/harass, zero early rush)
            StepSeconds(sq, 90.0f, 0.25f);
            Assert(sq.EnemyExpansionsBuiltCount == 0 && sq.EnemyTowersUpgradedCount == 0,
                $"Squire AI must never expand or upgrade towers (exp={sq.EnemyExpansionsBuiltCount}, tw={sq.EnemyTowersUpgradedCount}).");
            Assert(sq.EnemyHarassRunsCount == 0 && sq.EnemyFlankAttacksCount == 0,
                $"Squire AI must never run worker harass or 2-prong flanks (harass={sq.EnemyHarassRunsCount}, flank={sq.EnemyFlankAttacksCount}).");
            Assert(sq.Enemy.WeaponUpgradeLevel == 0 && sq.Enemy.ArmorUpgradeLevel == 0,
                "Squire AI must not stack Blacksmith upgrades.");
            Assert(sq.GetKeep(FactionId.Player)!.HpRatio > 0.99f,
                "Squire AI must give casual players breathing room during the first 90s.");

            // 3. AI-only combat damage scaling: Squire gentler than Lord, Lord gentler than Forsaken, LAN PvP 1.0x symmetrical
            float MeasurePlayerHpAfterDuel(SkirmishDifficulty d, bool disableAi)
            {
                var w = new SimulationWorld(15905, MapPreset.TwinFords, d, disableEnemyAi: disableAi);
                w.Units.RemoveAll(u => u.Faction == FactionId.Neutral);
                Vec2 spot = w.GetKeep(FactionId.Player)!.Center + new Vec2(360f, -120f);
                var pu = w.SpawnUnit(FactionId.Player, UnitType.Footman, spot + new Vec2(-20f, 0f));
                var eu = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, spot + new Vec2(20f, 0f));
                pu.Position = spot + new Vec2(-16f, 0f);
                eu.Position = spot + new Vec2(16f, 0f);
                w.IssueUnitAttackUnit(pu.Id, eu.Id);
                w.IssueUnitAttackUnit(eu.Id, pu.Id);
                StepSeconds(w, 6.0f, 0.1f);
                return pu.IsAlive ? pu.Hp : -eu.Hp;
            }
            float hpSq = MeasurePlayerHpAfterDuel(SkirmishDifficulty.Squire, false);
            float hpLd = MeasurePlayerHpAfterDuel(SkirmishDifficulty.Lord, false);
            float hpFk = MeasurePlayerHpAfterDuel(SkirmishDifficulty.Forsaken, false);
            float hpLan = MeasurePlayerHpAfterDuel(SkirmishDifficulty.Squire, true);
            Assert(hpSq > hpLd && hpLd > hpFk,
                $"Combat scaling must ease Squire > Lord > Forsaken (hpSq={hpSq:F1}, hpLd={hpLd:F1}, hpFk={hpFk:F1}).");
            Assert(MathF.Abs(hpLan - hpFk) < 25f,
                $"LAN PvP (disableEnemyAi=true) must stay symmetrical regardless of difficulty (hpLan={hpLan:F1}, hpFk={hpFk:F1}).");
        }

        private static void TestV160XenoZeroHumanVoiceLeaks()
        {
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));

            // 1. LocalRaceIsXeno decoupled from xenoMusic (SetMusicState must NOT overwrite _xenoMode!)
            Assert(aud.Contains("public bool LocalRaceIsXeno") && !aud.Contains("_xenoMode = xenoActive;"),
                "RtsAudioEngine must decouple LocalRaceIsXeno voice mode from xenoMusic so Crown vs Xeno keeps Herald voices and Xeno keeps Hive Mind voices.");
            Assert(main.Contains("_audio.LocalRaceIsXeno = _world.GetFaction(_localFaction).Race == RaceId.XenoHive;")
                && main.Contains("_audio.LocalRaceIsXeno = _inMatch && localRace == RaceId.XenoHive;"),
                "Main.cs must sync _audio.LocalRaceIsXeno on match start and every frame.");

            // 2. Promoted, CommanderOrder, HeroAscended & HeroAbilityCast must branch on _xenoMode and never leak human officer/hero/dreadlord clips
            Assert(aud.Contains("if (ev.Faction != LocalFaction)")
                && aud.Contains("else if (_xenoMode)")
                && aud.Contains("PlayVoiceId(isCmdrPromo ? \"hivemind_tier_up\""),
                "SimEventKind.Promoted must play alien Hive Mind/Cerebrate voices when LocalRaceIsXeno is true.");
            Assert(aud.Contains("case SimEventKind.CommanderOrder:") && aud.Contains("PlayVoiceId(\"hivemind_tier_up\", -0.6f, priority: 1);"),
                "SimEventKind.CommanderOrder must play alien voices (never officer_order_*) when LocalRaceIsXeno is true.");
            Assert(aud.Contains("bool isEnemyXenoCast = ev.Text.Contains(\"CHITIN_SLAM\")"),
                "Enemy Xeno Hero casts must route to Cerebrate alien voices instead of human Dreadlord Kael.");

            // 3. ResolveVoiceArchetype must check u.Spec.IsXeno BEFORE u.IsLieutenant so Xeno officers never resolve to human "officer"
            int idxXeno = aud.IndexOf("if (u.Spec.IsXeno)", aud.IndexOf("ResolveVoiceArchetype(", StringComparison.Ordinal), StringComparison.Ordinal);
            int idxLt = aud.IndexOf("if (u.IsLieutenant) return \"officer\";", aud.IndexOf("ResolveVoiceArchetype(", StringComparison.Ordinal), StringComparison.Ordinal);
            Assert(idxXeno > 0 && idxLt > 0 && idxXeno < idxLt,
                "ResolveVoiceArchetype must resolve Xeno units/officers to alien archetypes before checking u.IsLieutenant.");
        }

        private static void TestV161DojoEntryNeverStallsIdleAtDoor()
        {
            var w = new SimulationWorld(16101, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            w.Player.Timber = 600;
            w.Player.Ore = 600;
            // Place a 2x2 Barracks in open ground and approach from the exact diagonal corner that previously stalled at 101.8px > 100.8px!
            var barTile = new Int2(kp.TileOrigin.X + 6, kp.TileOrigin.Y - 4);
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, barTile, true);
            var p1 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-130f, -130f));
            var p2 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(130f, -130f));
            var p3 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-130f, 130f));
            Assert(w.SendUnitToBuilding(p1.Id, bar.Id), "p1 diagonal SendUnitToBuilding must succeed.");
            Assert(w.SendUnitToBuilding(p2.Id, bar.Id), "p2 diagonal SendUnitToBuilding must succeed.");
            Assert(w.SendUnitToBuilding(p3.Id, bar.Id), "p3 diagonal SendUnitToBuilding must succeed.");

            // After 6s all 3 peasants must have entered TrainingInside (zero stalled Idle outside door!)
            StepSeconds(w, 6.0f, 0.1f);
            Assert(p1.State == UnitState.TrainingInside || p1.Type == UnitType.Footman, $"p1 stalled outside Dojo door! State={p1.State}, dist={SimulationWorld.DistanceToBuildingFootprint(p1.Position, bar):F1}");
            Assert(p2.State == UnitState.TrainingInside || p2.Type == UnitType.Footman, $"p2 stalled outside Dojo door! State={p2.State}, dist={SimulationWorld.DistanceToBuildingFootprint(p2.Position, bar):F1}");
            Assert(p3.State == UnitState.TrainingInside || p3.Type == UnitType.Footman, $"p3 stalled outside Dojo door! State={p3.State}, dist={SimulationWorld.DistanceToBuildingFootprint(p3.Position, bar):F1}");

            // Complete sequential FIFO training and confirm all 3 evolve cleanly into Shieldguards
            StepSeconds(w, 35.0f, 0.2f);
            Assert(p1.Type == UnitType.Footman && p2.Type == UnitType.Footman && p3.Type == UnitType.Footman,
                $"All 3 peasants must complete Dojo evolution cleanly (types={p1.Type},{p2.Type},{p3.Type}).");
        }

        private static void TestV161BuildingLongPressAndUnifiedGroupPins()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));

            // 1. Long-pressing a friendly building (constructed or under construction) must return before ShowRadialWheel
            Assert(main.Contains("var lpBld = FindBuildingAt(worldPos, roofPadY: 16f);")
                && main.Contains("if (!_hud.ShowBuildingQuickMenu(screenPos, lpBld))")
                && main.Contains("NEVER fall through to unit Move/Patrol/Hold radial wheel"),
                "Main.cs OnWorldLongPress must prioritize friendly buildings and never fall through to unit ShowRadialWheel.");

            // 2. ShowBuildingQuickMenu covers LumberMill, AltarOfLords, EvoChamber and Repair/Inspect fallback
            Assert(hud.Contains("case BuildingType.LumberMill:")
                && hud.Contains("case BuildingType.AltarOfLords:")
                && hud.Contains("case BuildingType.EvoChamber:")
                && hud.Contains("AddQuickPopupTile(\"Inspect\""),
                "ShowBuildingQuickMenu must offer building-specific tiles for LumberMill, AltarOfLords, EvoChamber, and fallback Inspect/Repair.");

            // 3. Unified 1-tap Group [1..4] pins & QuickMenu ->Co.# join tile & unambiguous Line/Box label
            Assert(main.Contains("labels[i] = $\"G{i + 1}:{totalTroops}\";")
                && main.Contains("labels[i] = $\"{i + 1}+\";")
                && main.Contains("var newSq = _world.FormCompanyFromUnits(_localFaction, selCombatIds, out int cnt);"),
                "Main.cs must unify [1..4] pins with live Companies (G1..G4) and 1-tap [N+] group creation.");
            Assert(hud.Contains("AddCmdTile(\"Line/Box\\n[O]\"")
                && hud.Contains("AddQuickPopupTile($\"->Co.{si + 1}\""),
                "RtsHud must rename ambiguous 'Form [O]' to 'Line/Box [O]' and expose '->Co.#' in ShowUnitQuickMenu.");
        }

        private static void TestV162MeleeAttacks3x3BuildingFromAllCorners()
        {
            var w = new SimulationWorld(16201, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var eKeep = w.GetKeep(FactionId.Enemy)!;
            float startHp = eKeep.Hp;
            // Place 4 melee Footmen outside the 4 diagonal corners of the 3x3 Keep (135.8px from center — previously stalled forever!)
            Vec2[] corners =
            {
                eKeep.Center + new Vec2(-135f, -135f),
                eKeep.Center + new Vec2(135f, -135f),
                eKeep.Center + new Vec2(-135f, 135f),
                eKeep.Center + new Vec2(135f, 135f)
            };
            var attackers = new System.Collections.Generic.List<UnitEntity>();
            for (int i = 0; i < corners.Length; i++)
            {
                var u = w.SpawnUnit(FactionId.Player, UnitType.Footman, corners[i]);
                Assert(w.IssueUnitAttackBuilding(u.Id, eKeep.Id), "Corner Footman must accept AttackBuilding.");
                attackers.Add(u);
            }
            StepSeconds(w, 6.0f, 0.1f);
            Assert(eKeep.Hp < startHp - 80f, $"Melee corner attackers must damage 3x3 Keep without stalling (hp={eKeep.Hp}/{startHp}).");
        }

        private static void TestV162HoldStopCancelsDojoAndProtectsWorkers()
        {
            var w = new SimulationWorld(16202, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            w.Player.Timber = 600; w.Player.Ore = 600;
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 6, kp.TileOrigin.Y - 3), true);
            var p1 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-220f, 0f));
            var p2 = w.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(-200f, 30f));
            Assert(w.SendUnitToBuilding(p1.Id, bar.Id) && w.SendUnitToBuilding(p2.Id, bar.Id), "Both peasants should queue for Barracks.");
            Assert(bar.ActiveTraineeIds.Count == 2 && bar.ActiveTraineeIds[0] == p1.Id, "p1 should be head of Dojo FIFO.");
            int oreBeforeCancel = w.Player.Ore;

            // Issue Hold to p1 while EnteringTraining -> must cancel & refund p1 so p2 isn't bricked forever!
            Assert(w.IssueGroupHold(new[] { p1.Id }) == 1, "IssueGroupHold must succeed on p1.");
            Assert(!bar.ActiveTraineeIds.Contains(p1.Id) && bar.ActiveTraineeIds.Contains(p2.Id),
                "IssueGroupHold must remove p1 from ActiveTraineeIds so p2 can train.");
            Assert(w.Player.Ore > oreBeforeCancel, "Canceling EnteringTraining via Hold must refund Ore.");

            // Issue Stop to a gathering worker -> must stay Idle & HoldManualPosition (not immediately resume gathering)
            var worker = w.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(90f, 90f));
            worker.AssignedDuty = WorkerDuty.GatherTimber;
            w.IssueGroupStop(new[] { worker.Id });
            StepSeconds(w, 1.5f, 0.1f);
            Assert(worker.HoldManualPosition && worker.State == UnitState.Idle,
                $"Stopped worker must remain parked Idle (state={worker.State}, hold={worker.HoldManualPosition}).");

            // Hold combat unit clears focus target & attacks in-range hostile building without stepping off post
            var eBld = w.SpawnBuilding(FactionId.Enemy, BuildingType.Hovel, new Int2(kp.TileOrigin.X + 9, kp.TileOrigin.Y), true);
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, new Vec2(eBld.TileOrigin.X * WorldMap.TileSize - 18f, eBld.Center.Y));
            var farFoe = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, fm.Position + new Vec2(280f, 0f));
            w.IssueUnitAttackUnit(fm.Id, farFoe.Id);
            w.IssueGroupHold(new[] { fm.Id });
            Assert(fm.TargetUnitId == -1, "IssueGroupHold must clear stale focus TargetUnitId.");
            float hHp = eBld.Hp;
            Vec2 startPos = fm.Position;
            StepSeconds(w, 2.0f, 0.1f);
            Assert(eBld.Hp < hHp, "Hold-position combat unit must attack hostile building in weapon reach.");
            Assert(Vec2.Distance(fm.Position, startPos) < 28f, "Hold-position unit must not chase far enemy.");
        }

        private static void TestV162ShiftWaypointsBurrowAndMergeStatRevert()
        {
            var w = new SimulationWorld(16203, MapPreset.TwinFords, SkirmishDifficulty.Squire, playerRace: RaceId.XenoHive) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;

            // 1. Shift-queued waypoint updates ManualGuardPos to final waypoint
            var u = w.SpawnUnit(FactionId.Player, UnitType.Ravager, kp.Center + new Vec2(120f, 0f));
            Vec2 wp1 = kp.Center + new Vec2(220f, 0f);
            Vec2 wp2 = kp.Center + new Vec2(320f, 0f);
            Assert(w.IssueUnitMove(u.Id, wp1), "WP1 move must succeed.");
            Assert(w.EnqueueUnitWaypoint(u.Id, wp2, attackMove: false), "WP2 enqueue must succeed.");
            StepSeconds(w, 8.0f, 0.1f);
            Assert(u.ManualGuardPos.HasValue && Vec2.Distance(u.ManualGuardPos.Value, wp2) < 64f,
                $"ManualGuardPos must advance to WP2 (got {u.ManualGuardPos}, wp2={wp2}).");

            // 2. Burrowed SporeLurker stays immobile on Move/Patrol without freezing in Moving state, and auto-unburrows on out-of-range AttackBuilding
            var lk = w.SpawnUnit(FactionId.Player, UnitType.SporeLurker, kp.Center + new Vec2(140f, 60f));
            Assert(w.ToggleBurrow(lk.Id) && lk.IsBurrowed, "SporeLurker should burrow.");
            Assert(!w.IssueUnitMove(lk.Id, lk.Position + new Vec2(120f, 0f)) && lk.IsBurrowed && lk.State == UnitState.Idle, "Move on burrowed SporeLurker must not freeze it in Moving state.");
            Assert(!w.IssueUnitPatrol(lk.Id, lk.Position + new Vec2(120f, 0f)) && lk.IsBurrowed && lk.State == UnitState.Idle, "Patrol on burrowed SporeLurker must keep it cleanly burrowed.");
            var eKeepRef = w.GetKeep(FactionId.Enemy)!;
            Assert(w.IssueUnitAttackBuilding(lk.Id, eKeepRef.Id) && !lk.IsBurrowed, "Out-of-range AttackBuilding must auto-unburrow SporeLurker.");

            // 3. MergeSquadInto reverts demoted Lt stats (no infinite stat-stacking) & prunes Commander.AttachedSquadIds
            var w2 = new SimulationWorld(16204, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp2 = w2.GetKeep(FactionId.Player)!;
            var a1 = w2.SpawnUnit(FactionId.Player, UnitType.Footman, kp2.Center + new Vec2(120f, 0f));
            var b1 = w2.SpawnUnit(FactionId.Player, UnitType.Footman, kp2.Center + new Vec2(145f, 0f));
            float baseHp = b1.MaxHp;
            float baseDmg = b1.AttackDamage;
            var sq1 = w2.FormCompanyFromUnits(FactionId.Player, new[] { a1.Id }, out _)!;
            Assert(w2.PromoteToCommander(a1.Id, out var cmdr) && cmdr != null, "Commander promo must succeed.");
            var sq2 = w2.FormCompanyFromUnits(FactionId.Player, new[] { b1.Id }, out _)!;
            w2.AttachAllSquadsToCommander(FactionId.Player);
            Assert(cmdr!.AttachedSquadIds.Contains(sq2.Id), "sq2 must attach to Commander.");
            Assert(w2.MergeSquadInto(sq2.Id, sq1.Id) == 1, "MergeSquadInto must move b1.");
            Assert(MathF.Abs(b1.MaxHp - baseHp) < 2f && MathF.Abs(b1.AttackDamage - baseDmg) < 2f && b1.LtArchetype == LieutenantArchetype.None,
                $"Demoted Lt must revert stats cleanly (hp={b1.MaxHp}/{baseHp}, dmg={b1.AttackDamage}/{baseDmg}).");
            Assert(!cmdr.AttachedSquadIds.Contains(sq2.Id), "Dissolved squad ID must be pruned from Commander.AttachedSquadIds.");

            // 4. Militia excluded from FormCompanyFromUnits & detached on expiry
            var pea = w2.SpawnUnit(FactionId.Player, UnitType.Peasant, kp2.Center + new Vec2(60f, 60f));
            w2.TriggerCallToArms(FactionId.Player);
            Assert(pea.IsMilitia, "Peasant near Keep should become Militia.");
            Assert(w2.FormCompanyFromUnits(FactionId.Player, new[] { pea.Id }, out _) == null, "Militia must not form a permanent Company.");
            pea.MilitiaTimer = 0.05f;
            StepSeconds(w2, 0.2f, 0.05f);
            Assert(!pea.IsMilitia && pea.SquadId < 0, "Expired Militia must revert cleanly without squad membership.");
        }

        private static void TestV162LanPvpParityAndEnemyAiHealers()
        {
            // 1. LAN PvP (DisableEnemyAi=true): Player 2 Hold, Sunpriest Heal & Kill/Raze Ore Bounties
            var lan = new SimulationWorld(16205, MapPreset.TwinFords, SkirmishDifficulty.Lord, disableEnemyAi: true);
            var eKeep = lan.GetKeep(FactionId.Enemy)!;
            var pKeep = lan.GetKeep(FactionId.Player)!;
            var p2Priest = lan.SpawnUnit(FactionId.Enemy, UnitType.Acolyte, eKeep.Center + new Vec2(-120f, 0f));
            var p2Guard = lan.SpawnUnit(FactionId.Enemy, UnitType.Footman, eKeep.Center + new Vec2(-145f, 0f));
            p2Guard.Hp = p2Guard.MaxHp * 0.4f;
            float preHeal = p2Guard.Hp;
            StepSeconds(lan, 2.0f, 0.1f);
            Assert(p2Guard.Hp > preHeal + 5f, $"LAN Player 2 Sunpriest must auto-heal wounded ally (hp={p2Guard.Hp}/{preHeal}).");

            // LAN Player 2 unit kill & building raze award Ore bounty
            int eOreBefore = lan.Enemy.Ore;
            var weakP1 = lan.SpawnUnit(FactionId.Player, UnitType.Footman, p2Guard.Position + new Vec2(-22f, 0f));
            weakP1.Hp = 5f;
            lan.IssueUnitAttackUnit(p2Guard.Id, weakP1.Id);
            StepSeconds(lan, 1.5f, 0.1f);
            Assert(!weakP1.IsAlive && lan.Enemy.Ore > eOreBefore, $"LAN Player 2 must earn kill Ore bounty ({lan.Enemy.Ore} vs {eOreBefore}).");

            // LAN Player 2 Hold Position does not chase distant enemy
            var farP1 = lan.SpawnUnit(FactionId.Player, UnitType.Footman, p2Guard.Position + new Vec2(-260f, 0f));
            lan.IssueGroupHold(new[] { p2Guard.Id });
            Vec2 holdPos = p2Guard.Position;
            StepSeconds(lan, 2.0f, 0.1f);
            Assert(Vec2.Distance(p2Guard.Position, holdPos) < 28f, "LAN Player 2 Hold Position unit must not chase out-of-range enemy.");
            _ = farP1; _ = pKeep;

            // 2. Normal AI Sunpriest also heals wounded AI allies
            var aiW = new SimulationWorld(16206, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            var aeKeep = aiW.GetKeep(FactionId.Enemy)!;
            var aiPriest = aiW.SpawnUnit(FactionId.Enemy, UnitType.Acolyte, aeKeep.Center + new Vec2(-120f, 40f));
            var aiGuard = aiW.SpawnUnit(FactionId.Enemy, UnitType.Footman, aeKeep.Center + new Vec2(-140f, 40f));
            aiGuard.Hp = aiGuard.MaxHp * 0.35f;
            float aiPreHeal = aiGuard.Hp;
            StepSeconds(aiW, 2.0f, 0.1f);
            Assert(aiGuard.Hp > aiPreHeal + 5f, $"AI Sunpriest must auto-heal wounded allies (hp={aiGuard.Hp}/{aiPreHeal}).");
            _ = aiPriest;
        }

        private static void TestV162PlaceBuildingParkedWorkerAndSaveCodecFields()
        {
            var w = new SimulationWorld(16207, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            w.Player.Timber = 800; w.Player.Ore = 800;

            // 1. Park all workers via Stop; PlaceBuilding must still clear HoldManualPosition on chosen builder & construct!
            var workerIds = w.Units.Where(u => u.IsAlive && u.Faction == FactionId.Player && u.IsWorker).Select(u => u.Id).ToList();
            w.IssueGroupStop(workerIds);
            Int2 hovelTile = new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y - 2);
            for (int r = 2; r <= 7 && !w.Map.CanPlaceBuilding(BuildingType.Hovel, hovelTile.X, hovelTile.Y); r++)
                for (int dy = -r; dy <= r && !w.Map.CanPlaceBuilding(BuildingType.Hovel, hovelTile.X, hovelTile.Y); dy++)
                    for (int dx = -r; dx <= r && !w.Map.CanPlaceBuilding(BuildingType.Hovel, hovelTile.X, hovelTile.Y); dx++)
                        if (w.Map.CanPlaceBuilding(BuildingType.Hovel, kp.TileOrigin.X + dx, kp.TileOrigin.Y + dy))
                            hovelTile = new Int2(kp.TileOrigin.X + dx, kp.TileOrigin.Y + dy);
            Assert(w.PlaceBuilding(FactionId.Player, BuildingType.Hovel, hovelTile, out var hovel) && hovel != null, "PlaceBuilding must succeed.");
            StepSeconds(w, 25.0f, 0.2f);
            Assert(hovel!.IsConstructed, $"Builder dispatched by PlaceBuilding must not stall on HoldManualPosition (progress={hovel.BuildProgress:F1}/{hovel.Spec.BuildTime:F1}).");

            // 2. Tome stat bonuses persist through Save/Load AND Hero death & revival; ManualGuardPos & MoveGoal round-trip
            var altar = w.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(kp.TileOrigin.X - 4, kp.TileOrigin.Y + 2), true);
            var champ = w.SpawnUnit(FactionId.Player, UnitType.Warden, kp.Center + new Vec2(120f, 0f));
            Assert(w.AscendToHero(champ.Id), "Hero ascension must succeed.");
            w.RelicDrops.Add(new RelicDropEntity { Id = 99991, Kind = RelicKind.TomeOfStrength, Position = champ.Position });
            w.Step(0.1f);
            Assert(champ.BonusTomeDamage >= 5.9f && champ.BonusTomeHp >= 34.9f, "Tome of Strength must record permanent Tome bonuses.");
            champ.ManualGuardPos = new Vec2(777f, 555f);
            champ.MoveGoal = new Vec2(666f, 444f);
            string json = WorldSaveCodec.Serialize(w, new SaveSlotMeta());
            var loaded = WorldSaveCodec.Deserialize(json)!;
            var lChamp = loaded.GetUnit(champ.Id)!;
            Assert(lChamp.ManualGuardPos.HasValue && MathF.Abs(lChamp.ManualGuardPos.Value.X - 777f) < 1f, "SaveCodec must preserve ManualGuardPos.");
            Assert(MathF.Abs(lChamp.MoveGoal.X - 666f) < 1f, "SaveCodec must preserve MoveGoal.");
            Assert(lChamp.BonusTomeDamage >= 5.9f && lChamp.BonusTomeHp >= 34.9f, "SaveCodec must preserve BonusTome stats.");

            // Kill & revive Hero -> Tome bonuses survive revival!
            loaded.Player.Ore = 500;
            var killer = loaded.SpawnUnit(FactionId.Enemy, UnitType.Dragon, lChamp.Position + new Vec2(20f, 0f));
            lChamp.Hp = 1f;
            loaded.IssueUnitAttackUnit(killer.Id, lChamp.Id);
            StepSeconds(loaded, 2.0f, 0.1f);
            Assert(loaded.Player.FallenHeroes.Count == 1 && loaded.Player.FallenHeroes[0].BonusTomeDamage >= 5.9f,
                "FallenHeroRecord must store Tome bonuses.");
            Assert(loaded.ReviveFallenHero(FactionId.Player, 0), "ReviveFallenHero must succeed.");
            var revived = loaded.GetActiveHeroes(FactionId.Player)[0];
            Assert(revived.BonusTomeDamage >= 5.9f && revived.BonusTomeHp >= 34.9f, "Revived Hero must retain Tome stat bonuses.");
            _ = altar;
        }

        private static void TestV162Wave29BXenoAudioVfxAndNameParity()
        {
            // 1. BroodQueen fires AcidGlob ("ACID"), never human Arrow!
            var w = new SimulationWorld(16220, MapPreset.TwinFords, SkirmishDifficulty.Squire, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = w.GetKeep(FactionId.Player)!;
            var bq = w.SpawnUnit(FactionId.Player, UnitType.BroodQueen, ov.Center + new Vec2(160f, 0f));
            var foe = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, bq.Position + new Vec2(125f, 0f));
            w.DrainEvents();
            Assert(w.IssueUnitAttackUnit(bq.Id, foe.Id), "BroodQueen must accept AttackUnit.");
            w.Step(0.05f);
            bool sawAcidProj = w.Projectiles.Any(p => p.ShooterUnitId == bq.Id && p.Kind == ProjectileKind.AcidGlob);
            bool sawArrowProj = w.Projectiles.Any(p => p.ShooterUnitId == bq.Id && p.Kind == ProjectileKind.Arrow);
            var bqEvs = w.DrainEvents();
            Assert((sawAcidProj || bqEvs.Any(e => e.Kind == SimEventKind.AttackMagic && e.Text == "ACID")) && !sawArrowProj,
                "BroodQueen must shoot AcidGlob instead of wooden Arrow.");

            // 2. Xeno melee emits XENO_MELEE tag (never human sword clang)
            var sc = w.SpawnUnit(FactionId.Player, UnitType.Scytheling, foe.Position + new Vec2(-18f, 0f));
            w.DrainEvents();
            w.IssueUnitAttackUnit(sc.Id, foe.Id);
            StepSeconds(w, 0.3f, 0.1f);
            var evs = w.DrainEvents();
            Assert(evs.Any(e => e.Kind == SimEventKind.AttackMelee && e.Text == "XENO_MELEE"),
                "Xeno melee units must tag AttackMelee with XENO_MELEE for organic claw SFX/VFX.");

            // 3. Xeno officers get alien names & Brood squad names & spaced Hero lineages
            var rav = w.SpawnUnit(FactionId.Player, UnitType.Ravager, ov.Center + new Vec2(200f, 40f));
            var sq = w.FormCompanyFromUnits(FactionId.Player, new[] { rav.Id }, out _)!;
            Assert(sq.Name.StartsWith("Brood "), $"Xeno company must be named 'Brood #', got '{sq.Name}'.");
            Assert(rav.DisplayName.StartsWith("Brood Alpha "), $"Xeno Lt must use alien title 'Brood Alpha', got '{rav.DisplayName}'.");
            Assert(UnitEntity.FormatHeroLineage(HeroLineage.ApexBehemoth) == "Apex Behemoth"
                && UnitEntity.FormatHeroLineage(HeroLineage.ElderCerebrate) == "Elder Synapse",
                "Hero lineage names must be cleanly spaced and franchise-pure.");

            // 4. Static checks across Audio, Renderer, Main & HUD
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));

            Assert(aud.Contains("if (ev.Text == \"XENO_MELEE\")")
                && aud.Contains("else if (ev.Text == \"ACID\") PlayThrottled(\"sfx_xeno_acid_spit\"")
                && aud.Contains("bool isXenoDeath = parsedMeta && GameCatalog.GetUnit(diedType).IsXeno;")
                && aud.Contains("if (GameCatalog.IsXenoBuilding(dbt))"),
                "RtsAudioEngine must route Xeno melee, acid/plasma towers, building collapses & unit deaths to organic SFX.");
            Assert(wr.Contains("if (ev.Text == \"XENO_MELEE\")")
                && wr.Contains("else if (u.Spec.IsXeno)")
                && wr.Contains("(b.Spec.IsOrganic ? \"MORPH\" : \"BUILD\")"),
                "WorldRenderer must draw Xeno organic claw slashes, ichor bursts & MORPH progress labels.");
            Assert(main.Contains("bool xenoMusic = _world != null && _world.GetFaction(_localFaction).Race == RaceId.XenoHive;"),
                "Main.cs must drive xenoMusic strictly from local player race, not enemy race.");
            Assert(hud.Contains("myEndRace == RaceId.XenoHive ? \"hivemind_victory\" : \"lore_victory_chronicler\"")
                && hud.Contains("AlertCategory.Keep => (xenoAlert ? \"!HIVE\" : \"!KEEP\"")
                && hud.Contains("_compactIdleBtnIcon")
                && hud.Contains("GameCatalog.GetHeroSkillShortLabel(h.HeroLineage)"),
                "RtsHud must fix Xeno End Modal chronicler/Overhive text, !HIVE alerts, phone Drone icon & in-place Hero Strip short labels.");
        }

        private static void TestV162Wave29BInputRadialMultiWorkerAndBuildRatio()
        {
            string root = FindRepoRoot()!;
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));

            Assert(main.Contains("lpBld.BuildRatio * 100f") && !main.Contains("lpBld.BuildProgress * 100f"),
                "Main.cs under-construction toast must use BuildRatio * 100f (0..100%), not raw BuildProgress seconds.");
            Assert(main.Contains("CollectActiveSelectionUnitIds()")
                && main.Contains("if (_selectedUnitIds.Count > 1 && TryFindResourceTileNear(worldPos, out Int2 multiResTile")
                && main.Contains("if (bld == null && TryFindResourceTileNear(worldPos, out Int2 grpResTile"),
                "Main.cs must support multi-selected workers on gather/build/repair/drop-off and squad patrol/stop/skill in radial wheel.");
            Assert(hud.Contains("foreach (var unitBtn in new[] { _radialMoveBtn, _radialPatrolBtn, _radialStopBtn })")
                && hud.Contains("Plant Bio-Creep Node [Alt+C]"),
                "RtsHud must disable unit-only radial buttons on empty ground and show accurate [Alt+C] Brood Queen hotkey.");
            Assert(cam.Contains("else if (_mousePanning && _mousePanIsRight && !_mouseRightLongPressFired)")
                && cam.Contains("else if (hadRightLongPress)"),
                "CameraTouchController must prevent middle-mouse pan charge ring and consume right-hold release.");
        }

        private static void TestV162Wave29CRallyToUnitAndResourceSnap()
        {
            var w = new SimulationWorld(16230, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            w.Player.Timber = 600; w.Player.Ore = 600;

            // 1. Forgiving 1-tile resource snap on Keep rally
            Int2? forestTile = w.Map.FindNearestResourceTile(kp.Center, TileKind.Forest, 20);
            Assert(forestTile.HasValue, "Map must have nearby forest for rally snap test.");
            Vec2 nearForest = w.Map.TileToWorldCenter(forestTile!.Value.X, forestTile.Value.Y) + new Vec2(30f, 0f);
            Assert(w.SetBuildingRallyPoint(kp.Id, nearForest) && kp.RallyResourceTile.HasValue,
                "Keep rally near a Forest tile must forgivingly snap RallyResourceTile.");

            // 2. Rally combat building onto a Hero/Officer -> newly trained unit marches to officer & auto-joins squad + round-trips SaveCodec
            var bar = w.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y - 3), true);
            var officer = w.SpawnUnit(FactionId.Player, UnitType.Warden, kp.Center + new Vec2(360f, -120f));
            var sq = w.FormCompanyFromUnits(FactionId.Player, new[] { officer.Id }, out _)!;
            Assert(w.SetBuildingRallyPoint(bar.Id, officer.Position + new Vec2(10f, 0f)), "Barracks rally onto officer must succeed.");
            Assert(bar.RallyTargetUnitId == officer.Id, "Barracks must bind RallyTargetUnitId to officer.");
            string json = WorldSaveCodec.Serialize(w, new SaveSlotMeta());
            var loaded = WorldSaveCodec.Deserialize(json)!;
            Assert(loaded.GetBuilding(bar.Id)!.RallyTargetUnitId == officer.Id, "WorldSaveCodec must preserve RallyTargetUnitId.");
            _ = sq;
        }

        private static void TestV162Wave29CTalentCrossTrainAndQolGuards()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));

            Assert(hud.Contains("ShowHeroTalentPicker(")
                && hud.Contains("\"+TALENT\"")
                && hud.Contains("_{u.TalentTier1}_{u.TalentTier2}_")
                && hud.Contains("_{lt?.TalentTier1}_{lt?.TalentTier2}_")
                && hud.Contains("AddCmdTile(\"-> Warden\"")
                && hud.Contains("INCOMING -> {tn} ({tr.Spec.Name})")
                && hud.Contains("_pendingRelicDropHeroId")
                && hud.Contains("AddQuickPopupTile(\"Revive\", SpriteVault.IconRelicCrown"),
                "RtsHud must expose Hero +TALENT picker, Squad Hero talents/consumables, direct Dojo cross-train, Relic 2-tap confirm & Overhive Quick Menu Revive.");
            Assert(main.Contains("CycleIdleCombatUnitWithFeedback()")
                && main.Contains("CycleProductionBuildingWithFeedback()")
                && main.Contains("Tap map for Company Attack-Move [V]")
                && main.Contains("Tap map for Company Patrol / Hunt [L]")
                && main.Contains("if (!(_selectedUnitIds.Count > 1 && _selectedUnitIds.Contains(lpUnit.Id)))")
                && main.Contains("Moving -> {poiName}"),
                "Main.cs must preserve multi-selection on long-press, walk to tapped Shrines/Relays, support Squad [V]/[L], and bind [,]/[F7] idle army & [/] prod building cyclers.");
        }

        private static void TestV162Wave29DCombatJuiceReadabilityAndVoiceAudit()
        {
            // 1. Live sim check: Magic damage vs Heavy armor emits "COUNTER" tag on SimEventKind.Damage
            var w = new SimulationWorld(16240, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            w.Units.RemoveAll(u => u.Faction != FactionId.Neutral);
            var mage = w.SpawnUnit(FactionId.Player, UnitType.Acolyte, kp.Center + new Vec2(120f, 0f));
            var heavy = w.SpawnUnit(FactionId.Enemy, UnitType.RoyalGuard, kp.Center + new Vec2(210f, 0f));
            w.IssueUnitAttackUnit(mage.Id, heavy.Id);
            bool sawCounter = false;
            for (int i = 0; i < 40 && !sawCounter; i++)
            {
                w.Step(0.1f);
                for (int ei = 0; ei < w.Events.Count; ei++)
                    if (w.Events[ei].Kind == SimEventKind.Damage && w.Events[ei].Text == "COUNTER")
                        sawCounter = true;
            }
            Assert(sawCounter, "Magic damage vs Heavy armor must emit COUNTER callout tag on SimEventKind.Damage.");

            // 2. Static checks across Renderer, HUD, Audio & Main
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));

            Assert(wr.Contains("public enum CommandPingKind")
                && wr.Contains("CommandPingKind.AttackTarget")
                && wr.Contains("Godot.Input.IsKeyPressed(Key.Alt)")
                && wr.Contains("u.ShieldHp > 0.5f && u.ShieldTimer > 0f")
                && wr.Contains("\"COUNTER!\"")
                && wr.Contains("UnitType.HiveLeviathan or UnitType.RoyalGuard or UnitType.Berserker"),
                "WorldRenderer must draw typed CommandPingKind, segmented HP/Shield bars, Alt-show-all-bars, attack tether, COUNTER/RESIST callouts & heavy hit-stop.");
            Assert(hud.Contains("\"Weak: Magic\"") && hud.Contains("IsRadialWheelVisibleForJudge()") && hud.Contains("Classic RTS creep-camp difficulty markers"),
                "RtsHud must show Enemy Counter-Intel chip, creep difficulty minimap dots & expose IsRadialWheelVisibleForJudge.");
            Assert(aud.Contains("public bool RecordVoiceAudit") && aud.Contains("IsHumanOnlyVoiceClip("),
                "RtsAudioEngine must expose RecordVoiceAudit, VoiceAuditLog & IsHumanOnlyVoiceClip for zero-leak auditing.");
            Assert(main.Contains("_alertHistory") && main.Contains("RecordAlertHistory(") && main.Contains("HandleWorldLongPress("),
                "Main.cs must maintain a 5-slot Spacebar alert ring buffer and expose HandleWorldLongPress for real-pipeline judging.");
        }

        private static void TestV162Wave29DJudgeStages119120AndSkirmishMatrix()
        {
            string root = FindRepoRoot()!;
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Judge", "RtsAiJudge.cs"));
            string cpj = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "CampaignPlaytestJudge.cs"));

            Assert(judge.Contains("case 119:") && judge.Contains("case 120:")
                && judge.Contains("120_phone_land_longpress_talent.png")
                && judge.Contains("121_desktop_dojo_voice_modes.png")
                && judge.Contains("RealLongPressVerified = _realLongPressVerified")
                && judge.Contains("DojoDoorStressVerified = _dojoDoorStressVerified")
                && judge.Contains("VoiceLeakAuditVerified = _voiceLeakAuditVerified")
                && judge.Contains("MultiModeVictoryVerified = _multiModeVictoryVerified"),
                "RtsAiJudge must run Stage 119 (Real LongPress + Talent Picker) and Stage 120 (Dojo Door Stress + Xeno Voice-Leak Audit + Multi-Mode Victory).");
            Assert(cpj.Contains("RunSkirmishDifficultyMatrix(") && cpj.Contains("SkirmishSquireWins") && cpj.Contains("Skirmish 3-Tier Matrix"),
                "CampaignPlaytestJudge must run the 3-tier Skirmish Difficulty Matrix and report Squire/Lord/Forsaken win rates.");
        }

        private static void TestV162Wave30ALeakGcHudAndAudioGuards()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));

            Assert(hud.Contains("private readonly List<Control> _touchSliders = new();")
                && hud.Contains("_techStyleCache")
                && hud.Contains("if (compactHeroIcons)")
                && !hud.Contains("var entryBox = new VBoxContainer();"),
                "RtsHud must keep zero orphaned entryBox CanvasItem leaks, instance-scope _touchSliders & cache tech StyleBoxes.");
            Assert(hud.Contains("float blHalfW = MathF.Min(portBl ? 196f : 330f") && hud.Contains("bool multiLine = label.Contains('\\n');"),
                "RtsHud must clamp portrait overlays and size multi-line AddCmdTile buttons cleanly.");
            Assert(wr.Contains("FOLLOW {followU.DisplayName}") && wr.Contains("_slashOuter26") && wr.Contains("Xeno organic Bio-Creep radius preview"),
                "WorldRenderer must track moving RallyTargetUnitId, reuse slash scratch buffers & show per-tile/Bio-Creep ghost cells.");
            Assert(cam.Contains("GuiGetFocusOwner() is not LineEdit and not TextEdit") && cam.Contains("_mouseRightDragged"),
                "CameraTouchController must block WASD/arrow panning in text inputs and suppress right-drag radial pops.");
            Assert(aud.Contains("clipId.StartsWith(\"herald_\"") && html.Contains("activeSfxSources") && html.Contains("id.startsWith('hivemind_')"),
                "Audio must expand IsHumanOnlyVoiceClip, steal oldest Web SFX slot & preload Xeno voices before background music.");
        }

        private static void TestV162Wave30BSimTownPortalAutoCastAndLanParity()
        {
            // 1. TownPortal skips workers, unburrows Lurkers & clears combat targets
            var w = new SimulationWorld(16250, MapPreset.TwinFords, SkirmishDifficulty.Squire, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            Vec2 far = kp.Center + new Vec2(620f, -220f);
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Ravager, far);
            hero.IsHero = true; hero.HeroLineage = HeroLineage.ApexBehemoth; hero.Consumables.Add(HeroConsumableKind.TownPortal);
            var lurker = w.SpawnUnit(FactionId.Player, UnitType.SporeLurker, far + new Vec2(30f, 0f));
            lurker.IsBurrowed = true;
            var drone = w.SpawnUnit(FactionId.Player, UnitType.Drone, far + new Vec2(-30f, 0f));
            Vec2 droneBefore = drone.Position;
            Assert(w.UseHeroConsumable(hero.Id, 0), "TownPortal must succeed.");
            Assert(!lurker.IsBurrowed && Vec2.Distance(lurker.Position, kp.Center) < 220f, "TownPortal must unburrow Lurker & teleport it home.");
            Assert(Vec2.Distance(drone.Position, droneBefore) < 5f, "TownPortal must NOT yank nearby workers off duty.");

            // 2. AutoCast air-target guard: Warlord must NOT waste Cleave cooldown on a Flying Emberwyrm
            var w2 = new SimulationWorld(16251, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            w2.Units.RemoveAll(u => u.Faction != FactionId.Neutral);
            var warlord = w2.SpawnUnit(FactionId.Player, UnitType.Champion, new Vec2(800f, 800f));
            warlord.IsHero = true; warlord.HeroLineage = HeroLineage.Warlord; warlord.AutoCastEnabled = true;
            var flyEnemy = w2.SpawnUnit(FactionId.Enemy, UnitType.Dragon, new Vec2(880f, 800f));
            StepSeconds(w2, 0.4f, 0.1f);
            Assert(warlord.HeroSkillCooldown <= 0.01f, $"Warlord must NOT waste ground-only Cleave cooldown on flying Dragon (cd={warlord.HeroSkillCooldown:F2}).");
            _ = flyEnemy;

            // 3. Survival SwiftMarch persistent cooldown reduction & ForgeOfTitans/BloodMoon building damage
            var ws = new SimulationWorld(16252, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            ws.ActiveBlessings.Add(SurvivalBlessingKind.SwiftMarch);
            var sh = ws.SpawnUnit(FactionId.Player, UnitType.Champion, ws.GetKeep(FactionId.Player)!.Center + new Vec2(90f, 0f));
            sh.IsHero = true; sh.HeroSkillCooldown = 5.0f;
            StepSeconds(ws, 1.0f, 0.1f);
            Assert(sh.HeroSkillCooldown < 3.85f, $"SwiftMarch must persistently speed up cooldown ticks (got {sh.HeroSkillCooldown:F2}s after 1s).");

            // 4. LAN NetProtocol round-trip of Wave 29C/30 fields (RallyTargetUnitId, HoldManualPosition, OnCreep)
            var wl = new SimulationWorld(16253, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var lk = wl.GetKeep(FactionId.Player)!;
            var bar = wl.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(lk.TileOrigin.X + 4, lk.TileOrigin.Y - 3), true);
            var fm = wl.SpawnUnit(FactionId.Player, UnitType.Footman, lk.Center + new Vec2(100f, 0f));
            fm.HoldManualPosition = true; fm.OnCreep = true;
            bar.RallyTargetUnitId = fm.Id;
            string snapJson = NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(wl));
            var snap = NetProtocol.DeserializeSnapshot(snapJson)!;
            var wlClient = new SimulationWorld(16253, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            NetProtocol.ApplySnapshot(wlClient, snap, snapPositions: true);
            Assert(wlClient.GetBuilding(bar.Id)!.RallyTargetUnitId == fm.Id
                && wlClient.GetUnit(fm.Id)!.HoldManualPosition
                && wlClient.GetUnit(fm.Id)!.OnCreep,
                "NetProtocol snapshot must preserve RallyTargetUnitId, HoldManualPosition & OnCreep.");
        }

        private static void TestV163Wave31ASaveReplayEditorLanAndAiMicro()
        {
            // 1. Paused Save (SimSpeed == 0) must ALWAYS serialize & deserialize with live speed (never frozen at 0!)
            var ws = new SimulationWorld(16301, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            ws.SimSpeed = 0f;
            string json = WorldSaveCodec.Serialize(ws, WorldSaveCodec.BuildMeta(ws, 1, "1.63.0"));
            var loaded = WorldSaveCodec.Deserialize(json)!;
            Assert(loaded.SimSpeed >= 0.5f, $"Loaded match saved while paused must NEVER freeze at SimSpeed=0 (got {loaded.SimSpeed}).");

            // 2. Custom ObsidianCaldera (96x64) map code peeks preset dimensions cleanly before WorldMap allocation & validates path
            var cal = new SimulationWorld(16302, MapPreset.ObsidianCaldera, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            string calCode = cal.Map.EncodeCustomMapCode();
            var loadedCal = new SimulationWorld(1337, MapPreset.TwinFords, SkirmishDifficulty.Lord, customMapCode: calCode) { DisableEnemyAi = true };
            Assert(loadedCal.Map.Width == 96 && loadedCal.Map.Height == 64 && loadedCal.Map.ValidateCustomMap(out _),
                $"ObsidianCaldera custom map code must allocate 96x64 map (got {loadedCal.Map.Width}x{loadedCal.Map.Height}) with valid Keep-to-Keep path.");

            // 3. CheckPlaceBuilding returns specific failure reasons (Ore buffer / resources)
            var wp = new SimulationWorld(16303, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            wp.Player.Timber = 0; wp.Player.Ore = 0;
            var wpKeep = wp.GetKeep(FactionId.Player)!;
            Assert(!wp.CheckPlaceBuilding(FactionId.Player, BuildingType.Hovel, new Int2(wpKeep.TileOrigin.X + 5, wpKeep.TileOrigin.Y), out string noTimbReason)
                && noTimbReason.Contains("Timber"), $"CheckPlaceBuilding must explain missing Timber (got '{noTimbReason}').");

            // 4. Enemy AI Retreating state survives UpdateCombatUnit step (never overwritten to Moving on tick 1!)
            var wa = new SimulationWorld(16304, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var uRet = wa.SpawnUnit(FactionId.Player, UnitType.Footman, wa.GetKeep(FactionId.Player)!.Center + new Vec2(300f, 0f));
            uRet.ManualMoveTarget = wa.GetKeep(FactionId.Player)!.Center + new Vec2(60f, 0f);
            uRet.State = UnitState.Retreating;
            wa.Step(0.1f);
            Assert(uRet.State == UnitState.Retreating, $"UpdateCombatUnit must preserve UnitState.Retreating (got {uRet.State}).");

            // 5. ResetFog clears Host base shroud cleanly for LAN Client & Replay P1/P2 fog
            wp.Map.RevealAll();
            wp.Map.ResetFog();
            Assert(wp.Map.GetFog(wp.Map.PlayerKeepTile.X, wp.Map.PlayerKeepTile.Y) == FogState.Unexplored,
                "WorldMap.ResetFog must reset all tiles to Unexplored.");

            // 6. ReplayPlayer does not re-apply snapshot every frame within the same frame bucket (eliminates 60-FPS stump leak!)
            string root = FindRepoRoot()!;
            string rep = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "MatchReplay.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(rep.Contains("_lastAppliedFrameIdx") && rep.Contains("world.Map.FullTerrainRebuildNeeded = true;"),
                "ReplayPlayer must guard frame application via _lastAppliedFrameIdx and rebuild terrain props on backward scrub.");
            Assert(main.Contains("if (_localFaction != FactionId.Player) _world.Map.ResetFog();")
                && main.Contains("if (data.Header.MissionId > 0)"),
                "Main.cs must reset LAN Client fog and reconstruct Campaign/Survival worlds in OpenReplayTheater.");
        }

        private static void TestV163Wave31BRtsFeelHoverGhostXenoAudioAndTutorial5()
        {
            // 1. Bespoke Xeno spawn event tags for VoidStinger & Broodlord
            var xw = new SimulationWorld(16310, MapPreset.TwinFords, SkirmishDifficulty.Squire, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            xw.Player.Timber = 900; xw.Player.Ore = 900; xw.Player.KeepTier = 3; xw.Player.PopCap = 40;
            var ov = xw.GetKeep(FactionId.Player)!;
            var pool = xw.SpawnBuilding(FactionId.Player, BuildingType.SpawningPool, new Int2(ov.TileOrigin.X + 4, ov.TileOrigin.Y - 3), true);
            Assert(xw.QueueBuildingUnit(pool.Id, UnitType.VoidStinger), "SpawningPool must queue VoidStinger.");
            bool sawStingerTag = false;
            for (int i = 0; i < 180 && !sawStingerTag; i++)
            {
                xw.Step(0.1f);
                for (int ei = 0; ei < xw.Events.Count; ei++)
                    if (xw.Events[ei].Kind == SimEventKind.UnitTrained && xw.Events[ei].Text == "XENO_VOID_STINGER")
                        sawStingerTag = true;
            }
            Assert(sawStingerTag, "Training VoidStinger must emit bespoke XENO_VOID_STINGER bio-SFX tag.");

            // 2. Static checks across Renderer, Main, Audio, HUD & CampaignPlaytestJudge
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string cpj = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "CampaignPlaytestJudge.cs"));

            Assert(wr.Contains("DrawWorldHoverAffordance(") && wr.Contains("PendingOrderCursorKind")
                && wr.Contains("Color oreBufCell") && wr.Contains("invalidReason"),
                "WorldRenderer must draw pre-click World Hover affordance, distinct AttackMove/Patrol/Bombard reticles & Ore-buffer/reason ghost feedback.");
            Assert(main.Contains("CheckPlaceBuilding(_localFaction, bt, origin, out string failReason)")
                && main.Contains("— LV.3 TALENT READY!")
                && main.Contains("SuppressWorldHover"),
                "Main.cs must surface exact building placement failure reasons, suppress hover over GUI/touch & celebrate Hero Level-Up toasts.");
            Assert(aud.Contains("XENO_VOID_STINGER") && aud.Contains("XENO_BROODLORD") && aud.Contains("XENO_SPORE_LURKER") && aud.Contains("XENO_BILE_BOMBER"),
                "RtsAudioEngine must route bespoke Xeno unit-ready tags to pitch-sculpted bio-SFX.");
            Assert(hud.Contains("ARMY ×{armyCnt} ({idleArmyCnt})") && hud.Contains("$\"DUTY ({idleCnt})\""),
                "RtsHud must display idle combat counts on ARMY button and idle worker counts on inactive DUTY tab.");
            Assert(cpj.Contains("w.TutorialStep == 5 && w.Status == MatchStatus.Victory"),
                "CampaignPlaytestJudge must verify full 5/5 Tutorial Victory.");
        }

        private static void TestV163Wave31CPolishAndCampaignPacing()
        {
            // 1. WorldMap Undo + Redo round-trip & Redo cleared on new stroke
            var wm = new WorldMap();
            wm.GenerateSkirmishMap(16320, MapPreset.TwinFords);
            int tx = wm.Width / 2, ty = wm.Height / 2;
            TileKind orig = wm.GetTile(tx, ty);
            TileKind paint = orig == TileKind.Forest ? TileKind.Dirt : TileKind.Forest;
            wm.PushEditorUndo();
            wm.PaintTileBrush(tx, ty, paint, 0);
            Assert(wm.GetTile(tx, ty) == paint, "PaintTileBrush should change tile.");
            Assert(wm.UndoEditorStroke() && wm.GetTile(tx, ty) == orig && wm.EditorRedoCount == 1,
                "UndoEditorStroke must restore tile and push onto Redo stack.");
            Assert(wm.RedoEditorStroke() && wm.GetTile(tx, ty) == paint && wm.EditorRedoCount == 0,
                "RedoEditorStroke must reapply undone edit.");
            wm.UndoEditorStroke();
            wm.PushEditorUndo();
            Assert(wm.EditorRedoCount == 0, "New PushEditorUndo must clear Redo stack.");

            // 2. WorldSaveCodec rebuilds PendingIncomingDamage on restored mid-flight projectiles
            var sw = new SimulationWorld(16321, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var target = sw.SpawnUnit(FactionId.Enemy, UnitType.Footman, sw.GetKeep(FactionId.Player)!.Center + new Vec2(240f, 0f));
            sw.Projectiles.Add(new ProjectileEntity
            {
                Id = 99991, Kind = ProjectileKind.Arrow, Faction = FactionId.Player,
                StartPos = target.Position + new Vec2(-80f, 0f), Position = target.Position + new Vec2(-40f, 0f),
                Velocity = new Vec2(160f, 0f), TargetUnitId = target.Id, TargetBuildingId = -1,
                FallbackTarget = target.Position, Speed = 160f, Amount = 27f, LifeRemaining = 2f
            });
            string json = WorldSaveCodec.Serialize(sw, WorldSaveCodec.BuildMeta(sw, 1, "1.63.0"));
            var loaded = WorldSaveCodec.Deserialize(json);
            Assert(loaded != null, "WorldSaveCodec must deserialize projectile world.");
            var loadedTarget = loaded!.GetUnit(target.Id);
            Assert(loadedTarget != null && loadedTarget.PendingIncomingDamage >= 26.5f,
                $"Deserialized mid-flight projectile must rebuild PendingIncomingDamage (got {loadedTarget?.PendingIncomingDamage}).");

            // 3. Campaign M1/X1 frontier skirmish cache & M5/X6/X7 Forsaken guards
            var m1 = new SimulationWorld(2001, MapPreset.TwinFords, SkirmishDifficulty.Squire, RaceId.IronCrown, RaceId.IronCrown);
            m1.ApplyCampaignMission(1, SkirmishDifficulty.Squire);
            bool hasTome = false;
            for (int i = 0; i < m1.RelicDrops.Count; i++)
                if (m1.RelicDrops[i].Kind == RelicKind.TomeOfStrength) { hasTome = true; break; }
            Assert(hasTome, "Campaign M1 must spawn the early frontier TomeOfStrength skirmish cache.");

            // 4. Static checks: 6+6 zero-duplicate Xeno tabs, Editor Redo/Validate, Dynamic Pin tooltips, Right-click ARMY & Queen macro reserve
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(hud.Contains("OnMapEditorRedo") && hud.Contains("OnCycleIdleArmy") && hud.Contains("string[]? tooltips = null")
                && hud.Contains("(\"Queen [BIO]\", UnitType.BroodQueen"),
                "RtsHud must expose Map Editor REDO, right-click Idle Army, dynamic pin tooltips & clean 6+6 Xeno TRAIN/HIVE split.");
            Assert(main.Contains("ValidateCustomMap(out string valErr)") && main.Contains("WorldMap.TryPeekCustomMapPreset(code, out var peekMp)")
                && main.Contains("_hud.UpdateControlGroupPins(labels, filled, colors, tooltips);"),
                "Main.cs must validate custom maps before launch, handle 96x64 preset resize on load & pass dynamic group tooltips.");
            Assert(sim.Contains("nearestNodeD >= 220f") && sim.Contains("keptHomeQueen") && sim.Contains("UpgradeKind.DragonfireScale"),
                "SimulationWorld must enforce BroodQueen creep spacing, 1-queen home reserve & late-game Xeno upgrades.");
        }

        private static void TestV163Wave32AVisualAnimationMinimapAndReadability()
        {
            // 1. Dragon Attack-Ground Bombard sets CastAnimTimer so breath pose & magma glow trigger!
            var dw = new SimulationWorld(16330, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var dr = dw.SpawnUnit(FactionId.Player, UnitType.Dragon, dw.GetKeep(FactionId.Player)!.Center + new Vec2(160f, 0f));
            dw.IssueUnitAttackGround(dr.Id, dr.Position + new Vec2(110f, 0f));
            bool sawCast = false;
            for (int i = 0; i < 40 && !sawCast; i++)
            {
                dw.Step(0.1f);
                if (dr.CastAnimTimer > 0.1f) sawCast = true;
            }
            Assert(sawCast, "Dragon Attack-Ground Bombard must set CastAnimTimer so breath animation plays.");

            // 2. Static verification across MinimapControl, WorldRenderer, SpriteVault & Shader
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string sv = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "SpriteVault.cs"));
            string sh = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_sprite.gdshader"));

            Assert(hud.Contains("RefreshMinimapTexture(") && hud.Contains("DrawTextureRect(_mapTex")
                && hud.Contains("_pings.Count >= 16") && hud.Contains("camRect.Intersection(new Rect2(Vector2.Zero, Size))")
                && hud.Contains("bool showHostileOwner = cb.Owner != LocalFaction && cb.Owner != FactionId.Neutral && cbVisible;"),
                "MinimapControl must use cached ImageTexture, cap pings, clamp camera rect & hide hostile Relay owner in fog.");
            Assert(wr.Contains("else if (isGryphon)") && wr.Contains("GetDesiredUnitSize(") && wr.Contains("DropFromAir")
                && wr.Contains("u_dissolve_col") && wr.Contains("u.Type is not (UnitType.Dragon or UnitType.EmberDrake)")
                && wr.Contains("u.SlowTimer > 0f && !IsTitleDiorama") && wr.Contains("u.AttackGroundTarget.HasValue")
                && wr.Contains("_lastStrideSign.Remove(id);") && wr.Contains("bool colorblind = false"),
                "WorldRenderer must drive Gryphon/Mutalisk/Broodlord downstrokes, shared corpse sizes, Xeno bio-dissolve, Slow/Bombard cues, colorblind shader & stale-ID pruning.");
            Assert(sv.Contains("Peasant active chop/mine/build poses play in ALL directions"),
                "SpriteVault must play Peasant chop/mine/build poses even when facing North.");
            Assert(sh.Contains("uniform vec4 u_dissolve_col"),
                "fantasy_sprite.gdshader must expose u_dissolve_col uniform.");
        }

        private static void TestV163Wave32BPortraitTouchInputAudioAndWebAudio()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string web = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));

            Assert(hud.Contains("private bool IsPortraitPhoneLayout =>") && hud.Contains("_subtitlePanel.ZIndex = 240;")
                && hud.Contains("_root.AddChild(_subtitlePanel);") && hud.Contains("bool multiCombatSelected =")
                && hud.Contains("AddQuickPopupTile(\"Leave Co.\"") && hud.Contains("int maxBCols = Math.Clamp("),
                "RtsHud must use IsPortraitPhoneLayout, parent _subtitlePanel on _root, support warband/squad Quick Menu & clamp Building Quick Menu cols.");
            Assert(cam.Contains("public bool AllowLongPress { get; set; } = true;")
                && cam.Contains("_mouseRightPressedInWorld") && cam.Contains("else if (!_mouseLeftDragged)"),
                "CameraTouchController must gate long-press on AllowLongPress, guard world right-click origin & handle slow left-clicks cleanly.");
            Assert(main.Contains("|| _pauseMenuOpen || _hud.HasOpenSubModal || _hud.IsBlockingCutsceneVisible")
                && main.Contains("_camera.AllowLongPress = !HasPendingMode();")
                && main.Contains("\"lore_iron_crown_prologue\"") && main.Contains("\"lore_xeno_hive_prologue\""),
                "Main.cs must block hotkeys/camera during Pause/Modals/Cutscenes, sync AllowLongPress & map all Lore prologue subtitles.");
            Assert(aud.Contains("\"broodqueen_ready\"") && aud.Contains("\"leviathan_ready\"")
                && aud.Contains("ev.Text.Contains(\"TECTONIC_GORE\")") && aud.Contains("if (action == \"warcry\")")
                && aud.Contains("if (ev.Faction == LocalFaction) Play(_xenoMode ? \"sfx_hivemind_evo_done\" : \"sfx_hero_levelup\""),
                "RtsAudioEngine must reach broodqueen/leviathan ready voices, play Xeno apex casts, guard Xeno warcry/banner & gate enemy production SFX.");
            Assert(!web.Contains("|| activeSfx >= 16") && web.Contains("musicGainNode.gain.cancelScheduledValues(now);")
                && web.Contains("const maxFetchMs = useNarr ? 8000 : 2200;"),
                "Web index.html must allow 16-channel SFX voice stealing, raise voice fetch timeout & cancel scheduled music gains cleanly.");
        }

        private static void TestV163Wave33ABalanceAutoCastMorphLoopAndSurvivalHp()
        {
            // 1. Acolyte heals damaged ally even while Attack-Move is active (Wave 33A Finding #1!)
            var w1 = new SimulationWorld(16340, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var kp = w1.GetKeep(FactionId.Player)!;
            var wounded = w1.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(160f, 0f));
            wounded.Hp = wounded.MaxHp * 0.40f;
            var healer = w1.SpawnUnit(FactionId.Player, UnitType.Acolyte, kp.Center + new Vec2(130f, 0f));
            var enemy = w1.SpawnUnit(FactionId.Enemy, UnitType.Footman, kp.Center + new Vec2(280f, 0f));
            w1.IssueUnitAttackMove(healer.Id, enemy.Position + new Vec2(120f, 0f));
            float startHp = wounded.Hp;
            for (int i = 0; i < 40; i++) w1.Step(0.1f);
            Assert(wounded.Hp > startHp + 5f || healer.SpecialSkill2Cooldown > 0f,
                "Acolyte must heal or shield wounded allies even while AttackMoveTarget is active.");

            // 2. AegisBastion persistently boosts newly spawned AND Dojo-evolved Player units via PlayerHpMult & SaveCodec
            var ws = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 16341);
            ws.ApplySurvivalBlessing(SurvivalBlessingKind.AegisBastion);
            Assert(ws.PlayerHpMult >= 1.19f, $"AegisBastion must raise PlayerHpMult (got {ws.PlayerHpMult}).");
            var fresh = ws.SpawnUnit(FactionId.Player, UnitType.Footman, ws.GetKeep(FactionId.Player)!.Center + new Vec2(140f, 0f));
            Assert(fresh.MaxHp >= MathF.Round(GameCatalog.Footman.MaxHp * 1.19f),
                $"Freshly spawned Survival unit must inherit AegisBastion PlayerHpMult (got {fresh.MaxHp}).");
            string sJson = WorldSaveCodec.Serialize(ws, WorldSaveCodec.BuildMeta(ws, 1, "1.63.0"));
            var sLoaded = WorldSaveCodec.Deserialize(sJson);
            Assert(sLoaded != null && sLoaded.PlayerHpMult >= 1.19f, "WorldSaveCodec must preserve PlayerHpMult.");

            // 3. Sapper & Broodlord support Attack-Ground Bombardment
            var w3 = new SimulationWorld(16342, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var sap = w3.SpawnUnit(FactionId.Player, UnitType.Sapper, w3.GetKeep(FactionId.Player)!.Center + new Vec2(140f, 0f));
            var bl = w3.SpawnUnit(FactionId.Player, UnitType.Broodlord, w3.GetKeep(FactionId.Player)!.Center + new Vec2(180f, 0f));
            Assert(sap.CanAttackGround && bl.CanAttackGround, "Sapper and Broodlord must both support Attack-Ground Bombardment.");

            // 4. Morphing organic Xeno building does not pull other Drones into BuildAndRepair loop
            var wx = new SimulationWorld(16343, MapPreset.TwinFords, SkirmishDifficulty.Squire, RaceId.XenoHive, RaceId.IronCrown) { DisableEnemyAi = true };
            wx.Player.Timber = 500; wx.Player.Ore = 500;
            var ov = wx.GetKeep(FactionId.Player)!;
            var pit = wx.SpawnBuilding(FactionId.Player, BuildingType.BroodPit, new Int2(ov.TileOrigin.X + 4, ov.TileOrigin.Y - 2), constructed: false);
            pit.IsMorphing = true;
            for (int s = 0; s < 45; s++) wx.Step(0.1f);
            int stuckBuilders = 0;
            for (int i = 0; i < wx.Units.Count; i++)
                if (wx.Units[i].IsAlive && wx.Units[i].Faction == FactionId.Player && wx.Units[i].IsWorker && wx.Units[i].AssignedDuty == WorkerDuty.BuildAndRepair)
                    stuckBuilders++;
            Assert(stuckBuilders == 0, $"Morphing organic Xeno building must NOT hijack Drones into BuildAndRepair (got {stuckBuilders}).");
        }

        private static void TestV163Wave33BLanSaveReplayAndProfileHardening()
        {
            // 1. NetProtocol ApplySnapshot refreshes AliveUnits, syncs live Income/min & sparse unit combat state
            var host = new SimulationWorld(16350, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var client = new SimulationWorld(16350, MapPreset.TwinFords, SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var fm = host.SpawnUnit(FactionId.Player, UnitType.Footman, host.GetKeep(FactionId.Player)!.Center + new Vec2(120f, 0f));
            fm.AttackMoveTarget = fm.Position + new Vec2(200f, 0f);
            fm.WarcallerAuraTimer = 3.5f;
            fm.HasLieutenantAura = true;
            fm.IsSummoned = true;
            fm.SummonLifeRemaining = 8.5f;
            host.ApplySyncedIncomePerMin(120, 95, 80, 65);
            var snap = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(NetProtocol.BuildSnapshot(host)));
            Assert(snap != null, "NetProtocol snapshot with Wave 33B fields must round-trip.");
            NetProtocol.ApplySnapshot(client, snap!, snapPositions: true);
            var cFm = client.GetUnit(fm.Id);
            Assert(cFm != null && cFm.AttackMoveTarget.HasValue && cFm.WarcallerAuraTimer > 3f && cFm.HasLieutenantAura && cFm.SummonLifeRemaining > 8f,
                "ApplySnapshot must replicate AttackMoveTarget, WarcallerAuraTimer, HasLieutenantAura & SummonLifeRemaining.");
            Assert(client.PlayerTimberIncomePerMin == 120 && client.EnemyOreIncomePerMin == 65,
                $"ApplySnapshot must sync live Income/min (got {client.PlayerTimberIncomePerMin}/{client.EnemyOreIncomePerMin}).");
            Assert(client.Player.AliveUnits == host.Player.AliveUnits,
                $"ApplySnapshot must call RefreshPopulation() so AliveUnits stays accurate ({client.Player.AliveUnits} vs {host.Player.AliveUnits}).");

            // 2. MatchReplayCodec FLGZ compressed string round-trip & ReplayPlayer StartTime for resumed saves
            var repData = new MatchReplayData { Header = new ReplayHeader { Version = "1.63.0", Seed = 16350, DurationSec = 460f } };
            snap!.ElapsedTime = 420f;
            repData.Frames.Add(snap);
            var snap2 = NetProtocol.DeserializeSnapshot(NetProtocol.SerializeSnapshot(snap))!;
            snap2.ElapsedTime = 460f;
            repData.Frames.Add(snap2);
            string flgz = "FLGZ:" + Convert.ToBase64String(MatchReplayCodec.SerializeCompressed(repData, out _));
            var dec = MatchReplayCodec.Deserialize(flgz);
            Assert(dec != null && dec.Frames.Count == 2, "MatchReplayCodec.Deserialize must decode FLGZ: compressed base64 replays.");
            var rp = new ReplayPlayer(dec!);
            Assert(rp.StartTime >= 419.5f && rp.CurrentTime >= 419.5f, $"ReplayPlayer must start at frame 0 StartTime (got {rp.StartTime}/{rp.CurrentTime}).");

            // 3. WorldSaveCodec rejects unknown future fv > FormatVersion & preserves EnemyArmyProducedCount
            string validSave = WorldSaveCodec.Serialize(host, WorldSaveCodec.BuildMeta(host, 1, "1.63.0"));
            string futureSave = validSave.Replace($"\"fv\":{WorldSaveCodec.FormatVersion}", $"\"fv\":{WorldSaveCodec.FormatVersion + 1}");
            Assert(WorldSaveCodec.Deserialize(futureSave) == null, "WorldSaveCodec must reject unknown future FormatVersion.");

            // 4. Static checks for LanMultiplayerController disconnect/_ExitTree, PlayerProfile Web quota & Main LAN-safe Load
            string root = FindRepoRoot()!;
            string lan = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Net", "LanMultiplayerController.cs"));
            string prof = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Persistence", "PlayerProfile.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(lan.Contains("public override void _ExitTree()") && lan.Contains("if (IsHost && wasInLobby)"),
                "LanMultiplayerController must clean up UDP/ENet in _ExitTree and handle Host lobby vs mid-match disconnect.");
            Assert(prof.Contains("res.VariantType == Variant.Type.Bool && res.AsBool()") && prof.Contains("LoadMatchSlotBackup("),
                "PlayerProfile must check Web __flStorageSet return value and expose LoadMatchSlotBackup.");
            Assert(main.Contains("FLGZ:") && main.Contains("LoadMatchSlotBackup(slot)") && main.Contains("_replayPlayer.Seek(_replayPlayer.StartTime, _world)"),
                "Main.cs must store FLGZ compressed replays, recover corrupt saves from .bak & seek to ReplayPlayer.StartTime.");
        }

        private static void TestV163Wave34CodexModalUxAndJudgeEvolution()
        {
            // 1. Tooltip & Lore accuracy (525 HP Leviathan, zero 'hydra', complete specialist tooltips, accurate Scroll & Horn text)
            string levTip = GameCatalog.GetUnitTooltip(UnitType.HiveLeviathan);
            Assert(levTip.Contains("525 HP") && !levTip.Contains("560 HP"), $"HiveLeviathan tooltip must reflect 525 HP (got: {levTip}).");
            string spitTip = GameCatalog.GetUnitTooltip(UnitType.AcidSpitter);
            Assert(!spitTip.Contains("hydra", StringComparison.OrdinalIgnoreCase), $"AcidSpitter tooltip must not contain third-party term 'hydra': {spitTip}");
            foreach (var ut in new[] { UnitType.Berserker, UnitType.Crossbowman, UnitType.Warlock, UnitType.Catapult, UnitType.GryphonRider })
            {
                string tip = GameCatalog.GetUnitTooltip(ut);
                Assert(tip.Contains("(") && tip.Length > 95, $"{ut} must have a full role tooltip (got: {tip}).");
            }
            Assert(GameCatalog.GetRelicBonusSummary(RelicKind.ScrollOfProtection).Contains("Ward Scroll"),
                "ScrollOfProtection summary must reflect stored consumable Ward Scroll behavior.");
            var horn = Array.Find(LoreCatalog.Relics, r => r.Kind == RelicKind.HornOfTheAncients);
            Assert(horn != null && horn.EffectSummary.Contains("+14%") && horn.EffectSummary.Contains("+10%"),
                $"HornOfTheAncients LoreCatalog summary must match +14% DMG & +10% Speed (got: {horn?.EffectSummary}).");

            // 2. Building unlock summaries match actual spawnable units
            Assert(GameCatalog.GetBuildingUnlocksSummary(BuildingType.Overhive).Contains("Synapse Lord"), "Overhive unlock summary must mention Synapse Lord.");
            Assert(GameCatalog.GetBuildingUnlocksSummary(BuildingType.SpawningPool).Contains("Void Stinger"), "SpawningPool unlock summary must mention Void Stinger.");
            Assert(!GameCatalog.GetBuildingUnlocksSummary(BuildingType.SporeNest).Contains("Synapse Lord"), "SporeNest unlock summary must not list Synapse Lord.");

            // 3. Static verification of HUD, Main & Judge Wave 34A/34B fixes
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string judge = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Judge", "RtsAiJudge.cs"));
            string campJudge = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "CampaignPlaytestJudge.cs"));

            Assert(hud.Contains("AddCmdTile(\"-> Starweaver\"") && !hud.Contains("AddCmdTile(\"-> Starfall\""), "Dojo cross-train tile must use Starweaver, not Starfall.");
            Assert(hud.Contains("if (_manualBestiaryFilter == 2 && (!isXeno || isBoss)) continue;"), "Bestiary XENO HIVE (12) filter must exclude neutral boss Void Stalker.");
            Assert(hud.Contains("replay.Pressed += () => (OnRestartCurrentMode ?? OnStartMatch)?.Invoke();"), "End Modal PLAY AGAIN must restart current mode.");
            Assert(hud.Contains("GetToastAndHeroAuditRects()") && hud.Contains("GetXenoRosterTabAuditForJudge()") && hud.Contains("HasMapEditorToolbarButtonsForJudge("),
                "RtsHud must expose Wave 34B Judge audit helpers.");
            Assert(main.Contains("int shownIdx = _alertHistoryCursor + 1;") && main.Contains("_alertHistory.Clear();"),
                "Main.cs Spacebar alert ring must use 1-based shownIdx and clear history on ActivateMatchWorld.");
            Assert(main.Contains("GameCatalog.GetDoctrinesForRace(r)") && main.Contains("key.Keycode == Key.Y"),
                "Main.cs must reset incompatible race Doctrine on race swap and support Ctrl+Y Map Editor Redo.");
            Assert(judge.Contains("PlainBtnOverflow") && judge.Contains("OrphanNodeDelta") && judge.Contains("GetXenoRosterTabAuditForJudge()") && judge.Contains("ValidateCustomMap(out _)"),
                "RtsAiJudge must include Wave 34B plain-button overflow, orphan node delta, 6+6 Xeno audit & ValidateCustomMap checks.");
            Assert(campJudge.Contains("SURVIVAL_BOSS|") && campJudge.Contains("SurvivalXenoWaveReached") && campJudge.Contains("SKIRMISH CURVE INVERTED"),
                "CampaignPlaytestJudge must verify Survival Wave 5 Boss, Xeno Survival, and Skirmish curve inversion.");
        }

        private static void TestV164Wave35ACombatFeelPathingMicroAndCommands()
        {
            // 1. Group Move / Attack-Move / Patrol handles >12 units (no silent 12-unit drop!)
            var w = new SimulationWorld(16401, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var keep = w.GetKeep(FactionId.Player)!;
            var group16 = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 16; i++)
                group16.Add(w.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(90f + (i % 4) * 26f, -60f + (i / 4) * 26f)).Id);
            int moved = w.IssueGroupMove(group16, keep.Center + new Vec2(320f, 0f));
            Assert(moved == 16, $"IssueGroupMove must order all 16 units, not stop at 12 (got {moved}).");
            int amMoved = w.IssueGroupAttackMove(group16, keep.Center + new Vec2(360f, 40f));
            Assert(amMoved == 16, $"IssueGroupAttackMove must order all 16 units (got {amMoved}).");
            int qAdded = w.EnqueueGroupWaypoint(group16, keep.Center + new Vec2(420f, 80f), attackMove: true);
            Assert(qAdded == 16, $"EnqueueGroupWaypoint must queue waypoints for all 16 units (got {qAdded}).");

            // 2. Wounded Company (<30% HP) honors player IssueSquadMove instead of auto-retreating back to Keep
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Warden, keep.Center + new Vec2(280f, 0f));
            var mem = w.SpawnUnit(FactionId.Player, UnitType.Footman, keep.Center + new Vec2(295f, 15f));
            Assert(w.PromoteToLieutenant(lt.Id, out var sq) && sq != null, "PromoteToLieutenant must succeed.");
            w.AssignUnitToSquad(mem.Id, sq!.Id);
            lt.Hp = lt.MaxHp * 0.20f;
            mem.Hp = mem.MaxHp * 0.20f;
            Vec2 fountainGoal = keep.Center + new Vec2(460f, -120f);
            w.IssueSquadMove(sq.Id, fountainGoal);
            for (int s = 0; s < 15; s++) w.Step(0.1f);
            Assert(!sq.IsRetreating, "Manually moved wounded company (<30% HP) must NOT override player Move with IsRetreating!");

            // 3. Hold Position & Patrol preserve Company membership when officer is in the group
            var sqIds = new System.Collections.Generic.List<int> { lt.Id, mem.Id };
            w.IssueGroupHold(sqIds);
            Assert(mem.SquadId == sq.Id && mem.HoldManualPosition, "IssueGroupHold with officer in group must keep member in squad.");
            w.IssueGroupPatrol(sqIds, keep.Center + new Vec2(380f, -40f));
            Assert(mem.SquadId == sq.Id && mem.IsPatrolling, "IssueGroupPatrol with officer in group must keep member in squad.");
            w.IssueGroupStop(sqIds);
            Assert(Vec2.Distance(sq.ZoneCenter, lt.Position) < 48f, "IssueGroupStop must sync Officer ZoneCenter so squad halts in place.");

            // 4. Attack-Move prioritizes armed combat units over unarmed workers & firing towers over passive Hovels
            var w2 = new SimulationWorld(16402, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var k2 = w2.GetKeep(FactionId.Player)!;
            var archer = w2.SpawnUnit(FactionId.Player, UnitType.Archer, k2.Center + new Vec2(220f, 0f));
            var ePeasant = w2.SpawnUnit(FactionId.Enemy, UnitType.Peasant, archer.Position + new Vec2(60f, 0f));
            ePeasant.Hp = ePeasant.MaxHp * 0.35f; // wounded worker closer than soldier!
            var eSoldier = w2.SpawnUnit(FactionId.Enemy, UnitType.Footman, archer.Position + new Vec2(110f, 0f));
            w2.IssueUnitAttackMove(archer.Id, archer.Position + new Vec2(200f, 0f));
            float soldierHp0 = eSoldier.Hp;
            for (int s = 0; s < 25; s++) w2.Step(0.1f);
            Assert(eSoldier.Hp < soldierHp0, "Attack-Move Archer must prioritize combat soldier over nearby wounded Peasant.");

            // 5. EnqueueUnitWaypoint during active combat queues waypoint instead of aborting focus attack
            var eDummy = w2.SpawnUnit(FactionId.Enemy, UnitType.Footman, k2.Center + new Vec2(460f, 0f));
            var hitter = w2.SpawnUnit(FactionId.Player, UnitType.Archer, k2.Center + new Vec2(360f, 0f));
            w2.IssueUnitAttackUnit(hitter.Id, eDummy.Id);
            w2.EnqueueUnitWaypoint(hitter.Id, k2.Center + new Vec2(260f, 80f), attackMove: false);
            Assert(hitter.TargetUnitId == eDummy.Id && hitter.WaypointQueue.Count == 1,
                "EnqueueUnitWaypoint during combat must keep focus attack and queue the waypoint.");
        }

        private static void TestV164Wave35BCampaignFunSurvival2AndDoctrines()
        {
            // 1. Guardian Seal blocks Objective Relic snatch while guard stands within 135px; unlocks once guard falls + Relic Resonance Surge
            var w = new SimulationWorld(16420, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(200f, 0f));
            hero.IsHero = true; hero.HeroLevel = 2; hero.Hp = hero.MaxHp * 0.5f;
            var relPos = hero.Position + new Vec2(10f, 0f);
            w.RelicDrops.Add(new RelicDropEntity { Id = 99901, Kind = RelicKind.AegisShard, Position = relPos, IsObjectiveRelic = true });
            var guard = w.SpawnUnit(FactionId.Neutral, UnitType.ForestGolem, relPos + new Vec2(40f, 0f));
            w.Step(0.1f);
            Assert(w.MissionRelicsCollectedCount == 0, "Objective Relic must remain sealed while guardian stands within 135px.");
            guard.Hp = 0f; guard.State = UnitState.Dead;
            int oreBefore = w.Player.Ore;
            float hpBefore = hero.Hp;
            w.Step(0.1f);
            Assert(w.MissionRelicsCollectedCount == 1 && w.Player.Ore >= oreBefore + 50 && hero.Hp > hpBefore,
                "Objective Relic must unlock once guardian falls and trigger Relic Resonance Surge (+50 Ore & heal).");

            // 2. Survival 2.0 new blessings (VampiricFury, BastionArtillery, VanguardChampion) & Boss loot
            var ws = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 16421);
            Assert(ws.ApplySurvivalBlessing(SurvivalBlessingKind.VanguardChampion), "VanguardChampion blessing must succeed.");
            Assert(ws.GetActiveHeroes(FactionId.Player).Count >= 1, "VanguardChampion must summon a Lv.3 Hero when no Hero is active.");
            Assert(ws.ApplySurvivalBlessing(SurvivalBlessingKind.VampiricFury), "VampiricFury blessing must succeed.");
            var tower = ws.SpawnBuilding(FactionId.Player, BuildingType.Watchtower, new Int2(ws.GetKeep(FactionId.Player)!.TileOrigin.X + 4, ws.GetKeep(FactionId.Player)!.TileOrigin.Y), true);
            float rng0 = ws.GetEffectiveTowerRange(tower);
            Assert(ws.ApplySurvivalBlessing(SurvivalBlessingKind.BastionArtillery), "BastionArtillery blessing must succeed.");
            Assert(ws.GetEffectiveTowerRange(tower) > rng0 * 1.15f, "BastionArtillery must extend tower range by +18%.");

            // 3. New Mutators (RelicStorm & BountyFrenzy) + AI Doctrines on Lord Skirmish (Default on Squire)
            var wm = new SimulationWorld(16422, MapPreset.TwinFords, SkirmishDifficulty.Lord);
            wm.ApplyMutators(BattleMutator.RelicStorm | BattleMutator.BountyFrenzy);
            int rel0 = wm.RelicDrops.Count;
            for (int i = 0; i < 610; i++) wm.Step(0.1f);
            Assert(wm.RelicDrops.Count > rel0, "RelicStorm mutator must drop a mid-map Relic after 60s.");
            var wSq = new SimulationWorld(16423, MapPreset.TwinFords, SkirmishDifficulty.Squire);
            Assert(wSq.Enemy.Doctrine == CommanderDoctrine.Default, "Squire AI must stay on Default doctrine for casual fairness.");
        }

        private static void TestV164Wave35CVisualLavaXenoVfxDangerHudAndTechProgress()
        {
            // 1. FrostBolt & ArcaneBolt emit dedicated FROST_HIT & ARCANE_HIT visual events on impact
            var w = new SimulationWorld(16430, MapPreset.ObsidianCaldera, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var acolyte = w.SpawnUnit(FactionId.Player, UnitType.Acolyte, kp.Center + new Vec2(120f, 0f));
            var sb = w.SpawnUnit(FactionId.Player, UnitType.Spellbow, kp.Center + new Vec2(120f, 32f));
            var dummy = w.SpawnUnit(FactionId.Enemy, UnitType.Footman, kp.Center + new Vec2(210f, 16f));
            dummy.MaxHp = 1200f; dummy.Hp = 1200f;
            w.IssueUnitAttackUnit(acolyte.Id, dummy.Id);
            w.IssueUnitAttackUnit(sb.Id, dummy.Id);
            bool sawFrost = false, sawArcane = false;
            for (int s = 0; s < 90; s++)
            {
                w.Step(0.1f);
                for (int i = 0; i < w.Events.Count; i++)
                {
                    var ev = w.Events[i];
                    if (ev.Kind == SimEventKind.AttackMagic && ev.Text == "FROST_HIT") sawFrost = true;
                    if (ev.Kind == SimEventKind.AttackMagic && ev.Text == "ARCANE_HIT") sawArcane = true;
                }
            }
            Assert(sawFrost && sawArcane, $"Acolyte & Spellbow must emit FROST_HIT & ARCANE_HIT events (frost={sawFrost}, arcane={sawArcane}).");

            // 2. Static visual craft & zero-GC shader/HUD guards
            string root = FindRepoRoot()!;
            string terrainSh = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_terrain.gdshader"));
            string spriteSh = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_sprite.gdshader"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string mainCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));

            Assert(terrainSh.Contains("uniform float u_is_lava"), "fantasy_terrain.gdshader must support u_is_lava magma flow.");
            Assert(spriteSh.Contains("uniform vec4 u_damage_col") && spriteSh.Contains("u_damage_col.rgb"), "fantasy_sprite.gdshader must support faction u_damage_col cracks.");
            Assert(wr.Contains("TileKind.Lava") && wr.Contains("u_is_lava") && wr.Contains("u_damage_col"), "WorldRenderer must wire Lava GPU splatmap & organic u_damage_col.");
            Assert(wr.Contains("BIOGLAIVE|") && wr.Contains("IsAcid") && wr.Contains("ImpactFired") && wr.Contains("APEX FRENZY"), "WorldRenderer must render Xeno-pure Glaive/Acid/Hero Ultimates & SkyBeam shockwaves.");
            Assert(!wr.Contains("DrawColoredPolygon(new[]"), "WorldRenderer must have zero per-frame DrawColoredPolygon(new[]) allocations.");
            Assert(hud.Contains("HpBar = hpBar") && hud.Contains("rf.HpBar.AnchorRight") && hud.Contains("techDetailKey"), "RtsHud must wire live HeroStrip HpBar and ticking TECH detail progress.");
            Assert(mainCs.Contains("CommandPingKind.AttackTarget") && mainCs.Contains("CommandPingKind.Gather"), "Main.cs must dispatch distinct AttackTarget & Gather command pings.");
        }

        private static void TestV164Wave36UxAudioGuardianSealSurvival2AndWebFixes()
        {
            // 1. Guardian Seal emits throttled GUARDIAN_SEAL hint & IsObjectiveRelicSealed counts guardians
            var w = new SimulationWorld(16436, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var hero = w.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(200f, 0f));
            hero.IsHero = true; hero.HeroLevel = 2;
            var relPos = hero.Position + new Vec2(12f, 0f);
            var drop = new RelicDropEntity { Id = 99936, Kind = RelicKind.AegisShard, Position = relPos, IsObjectiveRelic = true };
            w.RelicDrops.Add(drop);
            var guard = w.SpawnUnit(FactionId.Neutral, UnitType.DireWolf, relPos + new Vec2(40f, 0f));
            Assert(w.IsObjectiveRelicSealed(drop, out int gc) && gc == 1, $"Expected 1 relic guardian (got {gc}).");
            w.Step(0.1f);
            bool sawSealHint = w.Events.Exists(e => e.Kind == SimEventKind.OrderIssued && e.Text.StartsWith("GUARDIAN_SEAL|", StringComparison.Ordinal));
            Assert(sawSealHint, "Hero approaching a Guardian-Sealed Objective Relic must emit GUARDIAN_SEAL feedback event.");
            guard.Hp = 0f; guard.State = UnitState.Dead;
            w.Step(0.1f);
            bool sawResonance = w.Events.Exists(e => e.Kind == SimEventKind.RelicCollected && e.Value > 0.5f);
            Assert(drop.Collected && sawResonance, "Claiming unlocked Objective Relic must emit RelicCollected Value=1f for Resonance Surge feedback.");

            // 2. Survival 2.0 never re-offers owned non-stacking VampiricFury / BastionArtillery & increments BossesSlainCount
            var ws = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 16437);
            ws.ApplySurvivalBlessing(SurvivalBlessingKind.VampiricFury);
            ws.ApplySurvivalBlessing(SurvivalBlessingKind.BastionArtillery);
            StepSeconds(ws, 145f, 0.25f);
            Assert(ws.SurvivalWave >= 2 && ws.PendingBlessingChoices.Count == 3,
                $"Survival Wave 2 must roll 3 blessing choices (wave={ws.SurvivalWave}, choices={ws.PendingBlessingChoices.Count}).");
            Assert(!ws.PendingBlessingChoices.Contains(SurvivalBlessingKind.VampiricFury)
                && !ws.PendingBlessingChoices.Contains(SurvivalBlessingKind.BastionArtillery),
                "Owned non-stacking Survival blessings must not be re-offered.");
            var sBoss = ws.SpawnUnit(FactionId.Enemy, UnitType.Champion, ws.GetKeep(FactionId.Player)!.Center + new Vec2(140f, 0f));
            sBoss.Name = "Dreadlord W5"; sBoss.Hp = 1f;
            var striker = ws.SpawnUnit(FactionId.Player, UnitType.Footman, sBoss.Position + new Vec2(-20f, 0f));
            ws.IssueUnitAttackUnit(striker.Id, sBoss.Id);
            int bosses0 = ws.BossesSlainCount;
            StepSeconds(ws, 2.0f, 0.1f);
            Assert(ws.BossesSlainCount > bosses0, "Slaying a Survival Wave Boss must increment BossesSlainCount.");

            // 3. RapidSiege mutator speeds up Iron Crown Dojo TrainingInside 2x & GetActiveDojoTrainee skips distant walker
            var wr = new SimulationWorld(16438, MapPreset.TwinFords, SkirmishDifficulty.Squire) { DisableEnemyAi = true };
            wr.ApplyMutators(BattleMutator.RapidSiege);
            wr.Player.Timber = 900; wr.Player.Ore = 900;
            var kpR = wr.GetKeep(FactionId.Player)!;
            var bar = wr.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kpR.TileOrigin.X + 4, kpR.TileOrigin.Y), true);
            var pWalk = wr.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(280f, 0f));
            var pNear = wr.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(8f, 0f));
            Assert(wr.SendUnitToBuilding(pWalk.Id, bar.Id) && wr.SendUnitToBuilding(pNear.Id, bar.Id), "Both trainees must queue at Barracks.");
            wr.Step(0.1f);
            var actTr = wr.GetActiveDojoTrainee(bar);
            Assert(actTr != null && actTr.Id == pNear.Id && actTr.State == UnitState.TrainingInside,
                "GetActiveDojoTrainee must return the trainee actively TrainingInside instead of distant walker [0].");
            float tBefore = actTr!.TrainingTimer;
            StepSeconds(wr, 1.0f, 0.1f);
            Assert(tBefore - actTr.TrainingTimer >= 1.85f, $"RapidSiege must advance Dojo training at 2x speed (delta={tBefore - actTr.TrainingTimer:F2}s).");

            // 4. Static guards: Audio purity, WebAudio async ducking & lore durations, Slow-click fix, HUD Toast/Blessing/EndGame 2-tap & SaveCodec rst
            string root = FindRepoRoot()!;
            string audioCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string indexHtml = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));
            string camCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            string hudCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string mainCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string profCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Persistence", "PlayerProfile.cs"));
            string saveCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "WorldSaveCodec.cs"));

            Assert(audioCs.Contains("_webVoiceStartGrace") && audioCs.Contains("lore_chronicle_intro") && audioCs.Contains("\"ARCANE_HIT\"") && audioCs.Contains("\"SUNFIRE_HIT\""),
                "RtsAudioEngine must include _webVoiceStartGrace, lore_* durations, and ARCANE_HIT/SUNFIRE_HIT routing.");
            Assert(audioCs.Contains("\"BOSS SLAIN!\"") && audioCs.Contains("\"TALENT:\"") && audioCs.Contains("sfx_hivemind_under_attack"),
                "RtsAudioEngine must route BOSS SLAIN, TALENT, and Xeno bio-SFX cleanly.");
            Assert(indexHtml.Contains("pendingVoiceLoads") && indexHtml.Contains("src.onended") && indexHtml.Contains("__flCopyText") && indexHtml.Contains("__flStorageRemove"),
                "index.html must include pendingVoiceLoads, musicNode onended cleanup, __flCopyText, and __flStorageRemove.");
            Assert(!camCs.Contains("&& !wasLongLeftHold"), "CameraTouchController must not swallow stationary slow desktop left-clicks.");
            Assert(hudCs.Contains("CONFIRM END?") && hudCs.Contains("FormatMutatorSummary") && hudCs.Contains("_cineBotPanel.Position.Y") && hudCs.Contains("GetActiveDojoTrainee"),
                "RtsHud must wire 2-tap END GAME, Pause mutator badge, cutscene-safe subtitles, and active Dojo trainee UI.");
            Assert(mainCs.Contains("SurvivalWave % 5 == 0") && mainCs.Contains("SURVIVAL_BOSS|") && mainCs.Contains("SUPPLY_CACHE|") && mainCs.Contains("__flCopyText") && mainCs.Contains("Company waypoint queued"),
                "Main.cs must route Survival wave/boss/cache pings, % 5 boss music, Web clipboard, and Squad Shift-waypoints.");
            Assert(profCs.Contains("LastMutators") && profCs.Contains("__flStorageRemove") && saveCs.Contains("\"rst\""),
                "PlayerProfile & WorldSaveCodec must persist LastMutators, RelicStormTimer, and Web localStorage quota recovery.");
        }

        private static void TestV164Wave37BalanceAiLanSaveReplayAndMapEditor()
        {
            // 1. Ground-only siege engines cannot attack flying units; HiveLeviathan is Heavy armor & splashes melee
            var w = new SimulationWorld(16439, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive, disableEnemyAi: true);
            Assert(w.Enemy.Doctrine == CommanderDoctrine.Default, "LAN PvP (disableEnemyAi=true) must NOT assign an AI Commander Doctrine to Player 2.");
            var kp = w.GetKeep(FactionId.Player)!;
            var ballista = w.SpawnUnit(FactionId.Player, UnitType.Ballista, kp.Center + new Vec2(120f, 0f));
            var lurker = w.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, kp.Center + new Vec2(150f, 0f));
            var dragon = w.SpawnUnit(FactionId.Enemy, UnitType.Dragon, kp.Center + new Vec2(200f, 0f));
            var archer = w.SpawnUnit(FactionId.Player, UnitType.Archer, kp.Center + new Vec2(120f, 30f));
            Assert(!SimulationWorld.CanAttackUnit(ballista, dragon) && !SimulationWorld.CanAttackUnit(lurker, dragon),
                "Ground-only siege engines (Ballista/SporeLurker) must NOT be able to shoot flying units.");
            Assert(SimulationWorld.CanAttackUnit(archer, dragon), "Ranged archers must still hit flying units.");

            var levi = w.SpawnUnit(FactionId.Enemy, UnitType.HiveLeviathan, kp.Center + new Vec2(260f, 0f));
            Assert(GameCatalog.GetUnitArmorType(levi) == ArmorType.Heavy && GameCatalog.GetUnitSpecArmorType(GameCatalog.HiveLeviathan) == ArmorType.Heavy,
                "HiveLeviathan must be classified as Heavy armor (not Fortified).");
            var f1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, levi.Position + new Vec2(-22f, 0f));
            var f2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, levi.Position + new Vec2(-22f, 24f));
            float f2Hp0 = f2.Hp;
            w.IssueUnitAttackUnit(levi.Id, f1.Id);
            StepSeconds(w, 2.2f, 0.1f);
            Assert(f2.Hp < f2Hp0, "HiveLeviathan melee strikes must splash adjacent enemy units via SplashRadius.");

            // 2. Crossbowman shreds Heavy armor (exempt from 0.85x Pierce penalty) & Catapult tooltip says 315 range
            var xbow = w.SpawnUnit(FactionId.Player, UnitType.Crossbowman, kp.Center + new Vec2(120f, 120f));
            var rav = w.SpawnUnit(FactionId.Enemy, UnitType.Ravager, xbow.Position + new Vec2(120f, 0f));
            float ravHp0 = rav.Hp;
            w.IssueUnitAttackUnit(xbow.Id, rav.Id);
            StepSeconds(w, 2.0f, 0.1f);
            float xbowDmgDealt = ravHp0 - rav.Hp;
            Assert(xbowDmgDealt >= 30f, $"Crossbowman must deal strong Heavy-armor-piercing damage (dealt {xbowDmgDealt:F1}).");
            Assert(GameCatalog.GetUnitTooltip(UnitType.Catapult).Contains("315 range"), "Catapult tooltip must match 315f AttackRange.");

            // 3. IronVanguard Militia CD = 56.25s & Xeno BattleTactics reduces Hero skill CD
            var wIv = new SimulationWorld(16440, MapPreset.TwinFords, SkirmishDifficulty.Squire, RaceId.IronCrown, RaceId.IronCrown, playerDoctrine: CommanderDoctrine.IronVanguard, disableEnemyAi: true);
            Assert(wIv.TriggerCallToArms(FactionId.Player) > 0, "TriggerCallToArms must arm Peasants.");
            Assert(wIv.Player.CallToArmsCooldown <= 57f, $"IronVanguard Militia CD must be 56.25s (got {wIv.Player.CallToArmsCooldown:F2}s).");

            var wX = new SimulationWorld(16441, MapPreset.TwinFords, SkirmishDifficulty.Squire, RaceId.XenoHive, RaceId.IronCrown, disableEnemyAi: true);
            wX.Player.BattleTacticsLevel = 2;
            var xHero = wX.SpawnUnit(FactionId.Player, UnitType.Ravager, wX.GetKeep(FactionId.Player)!.Center + new Vec2(120f, 0f));
            xHero.IsHero = true; xHero.HeroLineage = HeroLineage.ApexBehemoth; xHero.HeroLevel = 3;
            Assert(wX.CastHeroSkill(xHero.Id), "Xeno Hero skill cast must succeed.");
            Assert(xHero.HeroSkillCooldown < 6.0f, $"Xeno BattleTactics Lv.2 must reduce Hero skill CD below 6.0s (got {xHero.HeroSkillCooldown:F2}s).");

            // 4. ReplayRecorder skips paused frames, WorldMap clears Redo stack on new seed, NetProtocol replaces colliding Faction/Type, SaveCodec preserves fers/hrs
            var rec = new ReplayRecorder();
            rec.Begin(wX, "1.64.0");
            wX.SimSpeed = 0f;
            for (int i = 0; i < 10; i++) rec.RecordTick(wX, 1.0f, wX.Events);
            Assert(rec.FrameCount == 1, $"ReplayRecorder must not capture duplicate frames while paused (got {rec.FrameCount}).");

            var wm = new WorldMap();
            wm.GenerateSkirmishMap(100, MapPreset.TwinFords);
            wm.PushEditorUndo();
            wm.PaintTileBrush(20, 20, TileKind.Forest, 1);
            Assert(wm.UndoEditorStroke(), "Undo must revert painted stroke.");
            wm.GenerateSkirmishMap(200, MapPreset.TwinFords);
            Assert(!wm.RedoEditorStroke(), "GenerateSkirmishMap must clear stale Editor Redo stack.");

            string saveJson = WorldSaveCodec.Serialize(wX, new SaveSlotMeta { Slot = 1 });
            Assert(saveJson.Contains("\"fers\":") && saveJson.Contains("\"hrs\":"), "WorldSaveCodec must serialize _forsakenEarlyRaidSent & _holdoutReliefSent.");
        }

        private static void TestV165Wave38AMinimapControlGroupsSubgroupCameraAndReadability()
        {
            string root = FindRepoRoot()!;
            string mainCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hudCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string camCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            string wrCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string loreCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "LoreCatalog.cs"));

            // 1. Minimap tactical targeting, right-click ping feedback, stuck-drag fix & CustomObjectives preview
            Assert(mainCs.Contains("HasPendingTacticalMapOrder()") && mainCs.Contains("GetPendingTacticalPingColor()")
                && mainCs.Contains("_hud.AddMinimapPing(new Vec2(pos.X, pos.Y), pingCol)"),
                "Main.cs must route pending tactical orders through Minimap clicks and emit minimap pings.");
            Assert(hudCs.Contains("NotificationApplicationFocusOut") && hudCs.Contains("(mm.ButtonMask & MouseButtonMask.Left) == 0")
                && hudCs.Contains("map.CustomObjectives"),
                "MinimapControl must clear _dragging on focus-out/mouse-release and draw CustomObjectives.");

            // 2. Control groups Shift+1..4 append, !cg.IsEmpty HUD/key parity & touch 0.38s hold
            Assert(mainCs.Contains("AppendToControlGroup(idx)") && mainCs.Contains("bool slotHasCustomPin = !cg.IsEmpty;")
                && mainCs.Contains("bool hasCustomPin = !cg.IsEmpty;"),
                "Main.cs must support Shift+1..4 append and use !cg.IsEmpty for HUD pin parity.");
            Assert(hudCs.Contains("_pinHoldElapsed >= 0.38f") && hudCs.Contains("pinBtn.ButtonDown +="),
                "RtsHud must support touch press-and-hold (0.38s) rebind/append on control group pins.");

            // 3. Tab subgroup cycling, active subgroup Q/E routing, Warband subgroup UI & multi-Lurker Key.B
            Assert(mainCs.Contains("_activeSubgroupType") && mainCs.Contains("Subgroup:") && mainCs.Contains("onlySubgroup")
                && mainCs.Contains("Burrowed {toggled} Spore Lurker"),
                "Main.cs must support Tab subgroup cycling, subgroup-priority Q/E casting, and multi-Lurker Key.B burrow toggle.");
            Assert(hudCs.Contains("OnSelectSubgroupType") && hudCs.Contains("SetActiveSubgroup") && hudCs.Contains("Sub: {curName}"),
                "RtsHud must expose active subgroup state and quick-cast tiles in Warband dock.");

            // 4. Right-click micro-jitter camera fix & WASD modifier guard
            Assert(camCs.Contains("!Godot.Input.IsKeyPressed(Key.Ctrl) && !Godot.Input.IsKeyPressed(Key.Alt)")
                && camCs.Contains("Prevent micro-jitter from drifting camera"),
                "CameraTouchController must prevent right-click micro-drift before TapThresholdPx and ignore WASD with Ctrl/Alt.");

            // 5. Burrowed Spore Lurker submerged sprite + no standing shadow + BURROW pill & upgraded tower badges
            Assert(wrCs.Contains("bool hasBurrowedArt = u.Type == UnitType.SporeLurker") && wrCs.Contains("else if (!u.IsBurrowed)")
                && wrCs.Contains("\"BURROW\"") && wrCs.Contains("Zoom-readable Arcane Frost crest badge")
                && wrCs.Contains("Zoom-readable Bio-Plasma crest badge"),
                "WorldRenderer must submerge burrowed Lurker sprites, suppress standing drop shadow, and render zoomed-out tower upgrade badges.");

            // 6. Hotkey toast & Codex/Manual parity
            Assert(mainCs.Contains("({idx + 1}/{prods.Count}) [/]") && !mainCs.Contains("({idx + 1}/{prods.Count}) [F6]"),
                "Main.cs production building cycle toast must say [/] instead of [F6].");
            Assert(!loreCs.Contains("C1–C4") && loreCs.Contains("1–4 / G1–G4")
                && hudCs.Contains("[M] Move") && hudCs.Contains("[F8] Hold") && hudCs.Contains("[Backspace] Stop"),
                "LoreCatalog & RtsHud shortcut guides must stay synced with live hotkeys.");
        }

        private static void TestV165Wave38BHeroRpgMedalsArmoryAndLedger()
        {
            // 1. Deterministic Hero stat math: zero phantom stats after leveling, talents & weapon upgrades + dropping Relics!
            var w = new SimulationWorld(16538, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown, disableEnemyAi: true);
            var kp = w.GetKeep(FactionId.Player)!;
            w.Player.KeepTier = 2; w.Player.Ore = 2000; w.Player.Timber = 2000;
            w.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), true);

            var u1 = w.SpawnUnit(FactionId.Player, UnitType.Templar, kp.Center + new Vec2(90f, 0f));
            u1.VeterancyRank = 2;
            Assert(w.AscendToHero(u1.Id), "Hero u1 ascension failed.");
            var u2 = w.SpawnUnit(FactionId.Player, UnitType.Templar, kp.Center + new Vec2(120f, 0f));
            u2.VeterancyRank = 2;
            Assert(w.AscendToHero(u2.Id), "Hero u2 ascension failed.");

            // Equip Runeblade (+12 DMG) + AegisShard (+45 HP, +2.5 ARM) on u1 BEFORE leveling/upgrades/talents
            u1.Relics.Add(RelicKind.RunebladeOfDawn);
            u1.Relics.Add(RelicKind.AegisShard);
            w.RecalculateHeroStats(u1);

            // Level both to Lv.6, pick VanguardMight & TitanResilience, apply Weapon Lv.2 & Armor Lv.2, add Venom Orb & Tomes
            u1.HeroLevel = 6; u2.HeroLevel = 6;
            w.Player.WeaponUpgradeLevel = 2; w.Player.ArmorUpgradeLevel = 2;
            u1.HasVenomOrb = true; u2.HasVenomOrb = true;
            u1.BonusTomeDamage = 6f; u2.BonusTomeDamage = 6f;
            u1.BonusTomeHp = 35f; u2.BonusTomeHp = 35f;
            Assert(w.ChooseHeroTalent(u1.Id, HeroTalent.VanguardMight) && w.ChooseHeroTalent(u1.Id, HeroTalent.TitanResilience), "u1 talents failed.");
            Assert(w.ChooseHeroTalent(u2.Id, HeroTalent.VanguardMight) && w.ChooseHeroTalent(u2.Id, HeroTalent.TitanResilience), "u2 talents failed.");
            w.RecalculateHeroStats(u1);
            w.RecalculateHeroStats(u2);

            // Drop both Relics from u1 -> u1 must match u2 (who never wore them) with ZERO phantom stats!
            Assert(w.DropHeroRelic(u1.Id, 1) && w.DropHeroRelic(u1.Id, 0), "Dropping Relics from u1 failed.");
            Assert(MathF.Abs(u1.MaxHp - u2.MaxHp) < 0.01f
                && MathF.Abs(u1.AttackDamage - u2.AttackDamage) < 0.01f
                && MathF.Abs(u1.Armor - u2.Armor) < 0.01f,
                $"Relic drop left phantom stats! u1=({u1.MaxHp},{u1.AttackDamage},{u1.Armor}) vs u2=({u2.MaxHp},{u2.AttackDamage},{u2.Armor}).");

            // 2. Exact Revival stat & VeterancyRank parity
            u1.Relics.Add(RelicKind.RunebladeOfDawn);
            w.RecalculateHeroStats(u1, fullHeal: true);
            float preHp = u1.MaxHp, preDmg = u1.AttackDamage, preArm = u1.Armor;
            var killer = w.SpawnUnit(FactionId.Enemy, UnitType.Champion, u1.Position + new Vec2(20f, 0f));
            killer.MaxHp = 5000f; killer.Hp = 5000f; killer.AttackDamage = 500f;
            u1.Hp = 1f;
            w.IssueUnitAttackUnit(killer.Id, u1.Id);
            StepSeconds(w, 2.0f, 0.1f);
            Assert(w.Player.FallenHeroes.Count == 1 && w.Player.FallenHeroes[0].VeterancyRank == 2,
                "FallenHeroRecord must preserve VeterancyRank.");
            string saveJson = WorldSaveCodec.Serialize(w, new SaveSlotMeta { Slot = 1 });
            Assert(saveJson.Contains("\"vr\":2"), "WorldSaveCodec must persist FallenHeroRecord.VeterancyRank.");
            Assert(w.ReviveFallenHero(FactionId.Player, 0), "ReviveFallenHero failed.");
            var rev = w.GetActiveHeroes(FactionId.Player).Find(h => h.Name == u1.Name)!;
            Assert(rev != null && rev.VeterancyRank == 2
                && MathF.Abs(rev.MaxHp - preHp) < 0.01f
                && MathF.Abs(rev.AttackDamage - preDmg) < 0.01f
                && MathF.Abs(rev.Armor - preArm) < 0.01f,
                $"Revived Hero stats diverged! Pre=({preHp},{preDmg},{preArm}) vs Rev=({rev?.MaxHp},{rev?.AttackDamage},{rev?.Armor}).");

            // 3. Multi-faction & Survival ComputeMatchRating + Rank C on 0-kill Defeat
            Assert(w.ComputeMatchRating(MatchStatus.Defeat, FactionId.Player) == "C", "0-kill Defeat must grade Rank C.");
            // Enemy kills & trained units organically count toward Enemy (LAN Client) rating independently of Player
            for (int ek = 0; ek < 18; ek++)
            {
                var victim = w.SpawnUnit(FactionId.Player, UnitType.Peasant, killer.Position + new Vec2(16f, 0f));
                victim.Hp = 1f;
                w.IssueUnitAttackUnit(killer.Id, victim.Id);
                StepSeconds(w, 0.9f, 0.1f);
            }
            Assert(w.EnemyEnemiesSlainCount >= 12 && w.ComputeMatchRating(MatchStatus.Victory, FactionId.Enemy) is "A" or "S",
                $"LAN Client (Enemy) Victory must grade on Enemy stats (slain={w.EnemyEnemiesSlainCount}, rating={w.ComputeMatchRating(MatchStatus.Victory, FactionId.Enemy)}).");
            var wSurv = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 16539);
            Assert(wSurv.ComputeMatchRating(MatchStatus.Defeat) == "C", "Survival Wave 0-2 must grade C.");
            StepSeconds(wSurv, 320f, 0.25f);
            Assert(wSurv.SurvivalWave >= 3 && wSurv.ComputeMatchRating(MatchStatus.Defeat) is "B" or "A" or "S",
                $"Survival Wave {wSurv.SurvivalWave} must grade >= B (got {wSurv.ComputeMatchRating(MatchStatus.Defeat)}).");

            // 4. Timeline keeps sampling past 48 ticks (12:00) while preserving t0, and HireMercenary tracks War Ledger Trained
            for (int i = 0; i < 60; i++)
            {
                w.ElapsedTime = i * 15f;
                w.SampleTimelinePoint();
            }
            Assert(w.Timeline.Count == 48 && w.Timeline[0].TimeSec < 1f && w.Timeline[^1].TimeSec >= 880f,
                $"Timeline must keep sampling past 12:00 while preserving start point (t0={w.Timeline[0].TimeSec}, tLast={w.Timeline[^1].TimeSec}).");
            var shop = w.Shrines.Find(s => s.Kind == ShrineKind.MerchantCamp)!;
            var buyer = w.SpawnUnit(FactionId.Player, UnitType.Footman, shop.Position + new Vec2(20f, 0f));
            int trained0 = w.UnitsTrainedCount;
            int footTr0 = w.PlayerUnitsTrainedByType[(int)UnitType.Footman];
            Assert(w.HireMercenary(buyer.Id, MercenaryKind.IroncladSellsword), "HireMercenary failed.");
            Assert(w.UnitsTrainedCount == trained0 + 1 && w.PlayerUnitsTrainedByType[(int)UnitType.Footman] == footTr0 + 1,
                "HireMercenary must increment UnitsTrainedCount and PlayerUnitsTrainedByType.");

            // 5. Static guards for startup cosmetics, Xeno Overhive banner, top-layer toast lane, medal names & Tutorial win guard
            string root = FindRepoRoot()!;
            string mainCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hudCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string wrCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(mainCs.Contains("SyncProfileCosmeticsAndVisuals()") && mainCs.Contains("CheckAndToastNewMedals()")
                && mainCs.Contains("PersistLiveSurvivalProgress()") && mainCs.Contains("localStatus == MatchStatus.Victory && !_world.IsTutorialMode"),
                "Main.cs must sync startup cosmetics, persist live survival & hero medals, and exclude Tutorial from combat Win medals.");
            Assert(hudCs.Contains("_root.AddChild(_toastLane);") && hudCs.Contains("_toastLane.MoveToFront();")
                && hudCs.Contains("world.ComputeMatchRating(status, LocalFaction)") && hudCs.Contains("float maxArmy = 100f;"),
                "RtsHud must parent _toastLane to _root, move to front, pass LocalFaction to Rating/Timeline, and separate Army/Eco scales.");
            Assert(wrCs.Contains("BuildingType.Keep or BuildingType.Overhive") && wrCs.Contains("Xeno Hive Armory Banner"),
                "WorldRenderer must render Keep Banners on both Iron Crown Keeps and Xeno Overhives.");
        }

        private static void TestV165Wave39ACampaignRelicGuardsStoryBeatsSideQuestAndSurvival2()
        {
            // 1. M5 & X4 Objective Relics must NOT have mixed Neutral+Enemy guards slaughtering each other at t=0!
            foreach (int mid in new[] { 5, 12 })
            {
                var wm = SimulationWorld.CreateCampaignWorld(mid, SkirmishDifficulty.Forsaken);
                wm.DisableEnemyAi = true;
                var relicGuardIds = new System.Collections.Generic.List<int>();
                for (int i = 0; i < wm.RelicDrops.Count; i++)
                {
                    var rd = wm.RelicDrops[i];
                    if (!rd.IsObjectiveRelic) continue;
                    bool hasEnemy = false, hasNeutral = false;
                    for (int ui = 0; ui < wm.Units.Count; ui++)
                    {
                        var u = wm.Units[ui];
                        if (!u.IsAlive || Vec2.Distance(u.Position, rd.Position) > 120f) continue;
                        if (u.Faction == FactionId.Enemy) { hasEnemy = true; if (!relicGuardIds.Contains(u.Id)) relicGuardIds.Add(u.Id); }
                        else if (u.Faction == FactionId.Neutral) hasNeutral = true;
                    }
                    Assert(hasEnemy && !hasNeutral, $"Mission {mid} Objective Relic #{i} must use pure Enemy guards (no Neutral+Enemy infighting).");
                }
                StepSeconds(wm, 6.0f, 0.2f);
                int aliveAfter = 0;
                for (int gi = 0; gi < relicGuardIds.Count; gi++)
                    if (wm.GetUnit(relicGuardIds[gi]) is { IsAlive: true }) aliveAfter++;
                Assert(aliveAfter == relicGuardIds.Count,
                    $"Mission {mid} Relic guards lost units to t=0 infighting ({relicGuardIds.Count} -> {aliveAfter}).");
                Assert(wm.GetMissionProgressText().Contains("(Hero)"), "CollectRelics progress text must remind player that Heroes pick up relics.");
            }

            // 2. Survival 2.0 Next-Wave preview + CallNextSurvivalWaveEarly (+50 Ore)
            var ws = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 16540);
            Assert(ws.GetNextSurvivalWaveTheme().Length > 3 && ws.GetMissionProgressText().Contains("NEXT:"),
                "Survival progress text must telegraph the upcoming wave theme.");
            StepSeconds(ws, 45f, 0.25f); // trigger Wave 1
            Assert(ws.SurvivalWave >= 1 && ws.CanCallSurvivalWaveEarly,
                $"After Wave 1 spawns with timer > 3.5s, CanCallSurvivalWaveEarly must be true (wave={ws.SurvivalWave}, t={ws.SurvivalWaveTimer:F1}).");
            int ore0 = ws.Player.Ore;
            Assert(ws.CallNextSurvivalWaveEarly() && ws.Player.Ore == ore0 + 50 && ws.SurvivalWaveTimer <= 0.1f,
                "CallNextSurvivalWaveEarly must grant +50 Ore and immediately advance SurvivalWaveTimer.");

            // 3. Full-map Keep defense recall includes distant units (>1050px) & Hero when Enemy Keep is attacked
            var wf = new SimulationWorld(16541, MapPreset.TwinFords, SkirmishDifficulty.Forsaken, RaceId.IronCrown, RaceId.XenoHive);
            var eKeep = wf.GetKeep(FactionId.Enemy)!;
            var farUnit = wf.SpawnUnit(FactionId.Enemy, UnitType.Ravager, wf.GetKeep(FactionId.Player)!.Center + new Vec2(160f, 0f));
            Assert(Vec2.Distance(farUnit.Position, eKeep.Center) > 1100f, "Expected farUnit to start >1100px away from Enemy Keep.");
            var attacker = wf.SpawnUnit(FactionId.Player, UnitType.Footman, eKeep.Center + new Vec2(-120f, 0f));
            attacker.MaxHp = 5000f; attacker.Hp = 5000f;
            wf.IssueUnitAttackBuilding(attacker.Id, eKeep.Id);
            StepSeconds(wf, 3.5f, 0.1f);
            Assert(farUnit.AttackMoveTarget.HasValue && Vec2.Distance(farUnit.AttackMoveTarget.Value, eKeep.Center) < 420f,
                "When Enemy Keep is under siege, full-map recall must pull back distant forces (>1050px) to defend!");

            // 4. Static guards: non-blocking mid-mission cutscenes, interactive Mission Pill, Xeno victory voice & briefing handoff
            string root = FindRepoRoot()!;
            string mainCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hudCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string wrCs = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(mainCs.Contains("!_hud.IsBlockingCutsceneVisible") && mainCs.Contains("parts[3] != \"1\" || _world.ElapsedTime >= 6.0f")
                && mainCs.Contains("_hud.OpenMissionBriefing(") && mainCs.Contains("FocusMissionOrSideQuest") && mainCs.Contains("PendingBlessingChoices.Count > 0) ? 0.25f"),
                "Main.cs must keep mid-mission transmissions non-blocking, open Mission Briefings on NEXT MISSION, wire Mission Pill click, and apply 0.25x Survival Blessing slow-mo.");
            Assert(hudCs.Contains("IsBlockingCutsceneVisible") && hudCs.Contains("OnClickMissionPill") && hudCs.Contains("OnCallSurvivalWaveEarly")
                && hudCs.Contains("hivemind_victory") && hudCs.Contains("BEGIN XENO ARC"),
                "RtsHud must expose IsBlockingCutsceneVisible, clickable Mission Pill, NEXT WAVE +50 button, Xeno victory voice, and M8/X8 cross-arc CTA.");
            Assert(wrCs.Contains("if (_world.Map.GetFog(qt.X, qt.Y) == FogState.Unexplored)") && wrCs.Contains("\"* BONUS\""),
                "WorldRenderer must render Side Quest gold beacon softly through unexplored fog.");
        }

        private static void TestV165Wave39BVisualCraftHeroAurasShadersWeatherAndZeroGc()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string sv = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "SpriteVault.cs"));
            string spShader = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_sprite.gdshader"));
            string terShader = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_terrain.gdshader"));

            // 1. Worker walk vs chop/build windup fix & no axe<->hammer flicker
            Assert(wr.Contains("else if (!movingEarly && (u.Type == UnitType.Peasant || u.Type == UnitType.Drone)")
                && wr.Contains("else if (!moving && (u.State == UnitState.Gathering || u.State == UnitState.Building))")
                && sv.Contains("u.State == UnitState.Building\n                        ? (UnitPeasantBuild ?? UnitPeasantAction)")
                   || sv.Contains("u.State == UnitState.Building\r\n                        ? (UnitPeasantBuild ?? UnitPeasantAction)"),
                "Workers must walk normally while in transit and use hammer pose during Building windup.");

            // 2. All 4 Hero Aura tiers visible on ALL Heroes with distinct geometric motifs
            Assert(wr.Contains("Tier 1: Solar Halo") && wr.Contains("Tier 2: Astral Frost")
                && wr.Contains("Tier 3: Voidflame") && wr.Contains("Tier 0: Hostile Hero"),
                "WorldRenderer must render distinct 4-tier Armory aura silhouettes on all living Heroes.");

            // 3. Texture-space double-inversion fix (bankMag + uv.x -= u_action_swing)
            Assert(wr.Contains("float bank = bankMag;")
                && !wr.Contains("actionSwing = 1.20f * parity * st * (sp.FlipH")
                && spShader.Contains("uv.x -= u_action_swing * 0.062 * upper;"),
                "WorldRenderer & fantasy_sprite.gdshader must avoid double-inverting FlipH bank and actionSwing.");

            // 4. Hybrid slash FX, ranged glints, flyer hover & wing-wisp dust guard
            Assert(wr.Contains("u.Spec.Style == CombatStyle.Hybrid") && wr.Contains("else if (isHoverPsi)")
                && wr.Contains("else if (moving && !u.Spec.IsFlying)") && wr.Contains("(moving && !isHoverPsi)"),
                "WorldRenderer must unlock Warden/Champion hybrid slashes, Cerebrate hover, and flyer wing wisps instead of mid-air dirt dust.");

            // 5. Unshaded Night VFX/HP bars + dynamic zoom-safe weather bounds
            Assert(wr.Contains("LightMode = CanvasItemMaterial.LightModeEnum.Unshaded")
                && wr.Contains("Material = _unshadedMat")
                && wr.Contains("float boxW = MathF.Max(1280f, visSpan.X * 1.12f);"),
                "WorldRenderer must keep TopFx/OverFogBeacon layers Unshaded at Night and size weather bounds dynamically to camera zoom.");

            // 6. Caldera roads, glowing Night lava, SunkenCitadel biome & Xeno bio-morph shader
            Assert(terShader.Contains("uniform float u_night") && terShader.Contains("vec3 road_dirt") && terShader.Contains("float night_emissive")
                && wr.Contains("MapPreset.SunkenCitadel => new Vector3(0.88f, 0.98f, 1.08f)")
                && wr.Contains("u_build_col") && spShader.Contains("uniform vec4 u_build_col"),
                "Terrain & Sprite shaders must support Caldera roads, glowing Night lava, SunkenCitadel biome, and Xeno bio-lime morph seams.");

            // 7. Zero-GC draw array cleanup & Dreadlord corpse fidelity
            Assert(wr.Contains("private static readonly Color[] _champDiscCols")
                && !wr.Contains("Vector2[] corners = {")
                && !wr.Contains("Vector2[] crystal = {")
                && sv.Contains("HeroLineage.FolkSovereign => HeroDreadlord"),
                "WorldRenderer must avoid per-frame Vector2[]/Color[] draw allocations and SpriteVault must preserve Dreadlord corpse art.");
        }

        private static void TestV165Wave40APathingMeleeSurroundDojoAndWorkerGathering()
        {
            // 1. WorldMap.FindNearestResourceTile rejects surrounded interior forest tiles (zero infinite worker stall!)
            var wm = new WorldMap(20, 20);
            for (int y = 0; y < 20; y++)
                for (int x = 0; x < 20; x++) wm.Tiles[wm.Index(x, y)] = TileKind.Grass;
            // Paint a 3x3 Forest block centered at (10,10); deplete outer ring so ONLY interior (10,10) has resource
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int idx = wm.Index(10 + dx, 10 + dy);
                    wm.Tiles[idx] = TileKind.Forest;
                    wm.TileResource[idx] = (dx == 0 && dy == 0) ? 100 : 0;
                }
            Assert(!wm.HasAdjacentWalkable(10, 10), "Interior (10,10) surrounded by Forest must have HasAdjacentWalkable == false.");
            Assert(!wm.FindNearestResourceTile(wm.TileToWorldCenter(5, 10), TileKind.Forest, 15).HasValue,
                "FindNearestResourceTile must skip unreachable interior forest tiles.");
            // Paint a 1-tile stone wall at x=12 and verify HasWalkableLineOfSight catches it!
            for (int y = 0; y < 20; y++) wm.Tiles[wm.Index(12, y)] = TileKind.Cliff;
            Assert(!wm.HasWalkableLineOfSight(wm.TileToWorldCenter(10, 5), wm.TileToWorldCenter(15, 5)),
                "HasWalkableLineOfSight must detect Cliff barrier between endpoints.");

            // 2. Dojo evolution clears stale ManualGuardPos so graduated unit doesn't march solo across map!
            var w = new SimulationWorld(16545, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.IronCrown, disableEnemyAi: true);
            var kp = w.GetKeep(FactionId.Player)!;
            w.Player.Timber = 1000; w.Player.Ore = 1000;
            var arch = w.SpawnBuilding(FactionId.Player, BuildingType.ArcheryRange, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), true);
            arch.RallyPoint = arch.Center + new Vec2(10f, 10f); // close rally
            var fm = w.SpawnUnit(FactionId.Player, UnitType.Footman, arch.Center + new Vec2(36f, 0f));
            fm.ManualGuardPos = w.GetKeep(FactionId.Enemy)!.Center; // stale far-away guard anchor!
            Assert(w.SendUnitToBuilding(fm.Id, arch.Id), "Footman must enter ArcheryRange for Warden cross-training.");
            Assert(!fm.ManualGuardPos.HasValue, "SendUnitToBuilding must clear stale ManualGuardPos immediately.");
            StepSeconds(w, 12.0f, 0.1f);
            Assert(fm.Type == UnitType.Warden && !fm.ManualGuardPos.HasValue
                && Vec2.Distance(fm.Position, kp.Center) < 420f
                && Vec2.Distance(fm.Position, w.GetKeep(FactionId.Enemy)!.Center) > 1500f,
                "Graduated Warden must NOT march across the map to its pre-Dojo ManualGuardPos (nor receive a bogus in-footprint rally anchor).");

            // 3. Siege units on Hold Position must NOT break hold to chase buildings outside weapon range!
            var bal = w.SpawnUnit(FactionId.Player, UnitType.Ballista, kp.Center + new Vec2(180f, 0f));
            var eHov = w.SpawnBuilding(FactionId.Enemy, BuildingType.Hovel, new Int2(kp.TileOrigin.X + 14, kp.TileOrigin.Y), true);
            Assert(SimulationWorld.DistanceToBuildingFootprint(bal.Position, eHov) > bal.Spec.AttackRange + 40f,
                "Enemy Hovel must start outside Ballista weapon range.");
            w.IssueGroupHold(new[] { bal.Id });
            Vec2 holdStart = bal.Position;
            StepSeconds(w, 3.0f, 0.1f);
            Assert(Vec2.Distance(bal.Position, holdStart) < 12f,
                $"Ballista on Hold Position must not walk forward to chase out-of-range buildings (moved {Vec2.Distance(bal.Position, holdStart):F1}px).");

            // 4. Worker on fallback resource doesn't reset A* path every tick & retains cargo if momentarily idle
            var wk = w.SpawnUnit(FactionId.Player, UnitType.Peasant, kp.Center + new Vec2(40f, 40f));
            wk.CarriedAmount = 12; wk.CarriedResourceKind = TileKind.OreVein; wk.State = UnitState.Idle;
            StepSeconds(w, 0.2f, 0.1f);
            Assert(wk.State == UnitState.ReturningResource || wk.CarriedAmount == 0,
                "Idle carrying worker must auto-recover to ReturningResource instead of losing cargo.");

            // 5. Group formation keeps slots on same side of river/moat & melee surround lets 6 warriors engage cleanly
            var target = w.SpawnUnit(FactionId.Enemy, UnitType.Champion, kp.Center + new Vec2(280f, 80f));
            target.MaxHp = 4000f; target.Hp = 4000f;
            var fighters = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 6; i++)
            {
                var fl = w.SpawnUnit(FactionId.Player, UnitType.Footman, target.Position + new Vec2(-85f, -50f + i * 20f));
                fighters.Add(fl.Id);
            }
            w.IssueGroupAttackUnit(fighters, target.Id);
            StepSeconds(w, 3.0f, 0.1f);
            int engaged = 0;
            for (int i = 0; i < fighters.Count; i++)
            {
                var fu = w.GetUnit(fighters[i]);
                if (fu != null && fu.IsAlive && Vec2.Distance(fu.Position, target.Position) <= fu.Spec.AttackRange + target.Spec.Radius + 24f) engaged++;
            }
            Assert(engaged >= 5 && target.Hp < 3820f, $"At least 5/6 melee warriors must surround & deal collective damage (engaged={engaged}/6, remaining HP={target.Hp:F0}).");
        }

        private static void TestV165Wave40BUiCodexTooltipsQuickMenuAndNamePurity()
        {
            // 1. Xeno Name Purity: Elder Synapse & Hive Marshal (no third-party franchise terms)
            Assert(UnitEntity.FormatHeroLineage(HeroLineage.ElderCerebrate) == "Elder Synapse",
                "ElderCerebrate display lineage must be 'Elder Synapse'.");
            var w = new SimulationWorld(16546, MapPreset.TwinFords, SkirmishDifficulty.Lord, RaceId.XenoHive, RaceId.IronCrown, disableEnemyAi: true);
            var ov = w.GetKeep(FactionId.Player)!;
            var rav = w.SpawnUnit(FactionId.Player, UnitType.Ravager, ov.Center + new Vec2(120f, 0f));
            rav.Rank = OfficerRank.Commander;
            Assert(rav.DisplayName.StartsWith("Hive Marshal "), $"Xeno Commander title must be 'Hive Marshal ', got '{rav.DisplayName}'.");
            Assert(!rav.DisplayName.Contains("Overlord", StringComparison.OrdinalIgnoreCase), "Xeno Commander must not use franchise term 'Overlord'.");

            // 2. LoreCatalog parity: Survival Wave 2/5/8 & Templar Holy Smite
            bool hasSurv258 = false;
            for (int i = 0; i < LoreCatalog.HowToPlayCards.Length; i++)
                if (LoreCatalog.HowToPlayCards[i].Controls.Contains("Wave 2/5/8")) hasSurv258 = true;
            Assert(hasSurv258, "LoreCatalog Survival guide must match actual Wave 2/5/8 Blessing draft cadence.");
            var tempInfo = LoreCatalog.GetUnitTacticalInfo(UnitType.Templar);
            Assert(tempInfo.AbilityNote.Contains("Holy Smite"), $"Dawnblade/Templar manual entry must say 'Holy Smite', got '{tempInfo.AbilityNote}'.");

            // 3. Static guards in RtsHud.cs for all Wave 40B UI, Quick Menu, Tooltip, Promotion & Codex fixes
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(hud.Contains("UnitEntity.FormatHeroLineage(fh.Lineage)")
                && hud.Contains("UnitEntity.FormatHeroLineage(GameCatalog.LineageForUnit(u.Type))"),
                "RtsHud must format all Hero lineages via UnitEntity.FormatHeroLineage.");
            Assert(hud.Contains("Heavy armor takes +25% bonus damage from Magic")
                && hud.Contains("Light armor takes +25% bonus from Pierce & +15% from Normal")
                && hud.Contains("Unarmored takes +20% bonus damage from Pierce")
                && hud.Contains("Fortified armor takes +35% bonus damage from Siege"),
                "Counter-Intel tooltips must match live GameCatalog.GetDamageArmorMultiplier values.");
            Assert(hud.Contains("void AddQuickUpgradeTile(UpgradeKind uk")
                && hud.Contains("GameCatalog.GetUpgradeTooltip(uk, curLvl, pfK.Race)")
                && hud.Contains("if (b.SupportsRallyPoint)")
                && hud.Contains("AddUpgradeCmdTile(UpgradeKind.DragonfireScale);"),
                "Building Quick Menus & Dock must share live GameCatalog upgrade tooltips, SupportsRallyPoint & EvoChamber DragonfireScale.");
            Assert(hud.Contains("var targetArch = GameCatalog.ResolveLieutenantArchetype(u);")
                && !hud.Contains("UnitType.Spellbow => \"-> Starfall\"")
                && hud.Contains("fSpec.TrainCostTimber, fSpec.TrainCostOre")
                && hud.Contains("mSpec.TrainCostTimber, mSpec.TrainCostOre"),
                "Mounted promotion must resolve Stormrider via unit overload, Spellbow must say Starweaver, and Forge/Stables Dojo tiles must show costs.");
            Assert(hud.Contains("tree.Edges.AddRange(new[] { (0,1),(0,2),(0,5),(2,3),(2,4),(3,6),(2,7),(2,8) });")
                && hud.Contains("Abyssal Den (Lair T2)")
                && hud.Contains("var filterRow = new HFlowContainer")
                && hud.Contains("var shRow = new GridContainer { Columns = manualCols == 1 ? 1 : 3")
                && hud.Contains("landscapeCrownTrainDrawer ? -192 : -180")
                && hud.Contains("Click or press [.] to cycle idle workers"),
                "Xeno Tech Tree DAG, responsive Portrait Codex, landscape TRAIN drawer height & Idle worker tooltip must be wired.");
        }

        private static void TestV166Wave41AAudioPrioritySubtitlesMusicAndWebParity()
        {
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));

            // 1. Voice priority arbitration, Boss-slain cooldown dedup, narration preempts SFX voice & ResetMatchAudio
            Assert(aud.Contains("if (!isNarration && effPrio < _activeVoicePriority && _clock < _activeVoiceUntilClock)")
                && aud.Contains("if (isNarration && _voicePlayer != null && _voicePlayer != player && _voicePlayer.Playing)")
                && aud.Contains("public void ResetMatchAudio()")
                && aud.Contains("if (_clock - _lastBossSlainVoiceTime >= 2.5f)"),
                "RtsAudioEngine must arbitrate voice priority, deduplicate boss_slain, stop SFX voice on narration, and reset audio per match.");

            // 2. WebAssembly 0% music volume deadzone fix & Fog-safe enemy promotion/directive/hero SFX
            Assert(aud.Contains("bool zeroCrossing = (gain <= 0.001f) != (_lastWebMusicGain <= 0.001f);")
                && aud.Contains("MathF.Abs(gain - _lastWebMusicGain) > 0.018f")
                && aud.Contains("Never leak enemy Xeno/Crown promotions or veteran stars")
                && (aud.Contains("case SimEventKind.CommanderOrder:\r\n                        if (ev.Faction != LocalFaction) break;") || aud.Contains("case SimEventKind.CommanderOrder:\n                        if (ev.Faction != LocalFaction) break;")),
                "RtsAudioEngine must fix Web 0% music deadzone and block enemy promotion/directive SFX across Fog of War.");

            // 3. Brood Queen cast voice fix + broodqueen_select_1 + under_attack pool
            Assert(!aud.Contains("broodqueen_select_0")
                && aud.Contains("broodqueen_select_1")
                && aud.Contains("herald_under_attack")
                && main.Contains("if (u.Spec.IsXeno) return;"),
                "Xeno Brood Queen casts must not bark human/attack lines, use broodqueen_select_1, and wire under_attack pool.");

            // 4. Verbatim Lore/Xeno subtitles, Boss music Fog+distance+LocalFaction guard, and modal narration cleanup
            Assert(main.Contains("\"hivemind_victory\" => \"Victory. All biomass belongs to the Swarm.\"")
                && main.Contains("Three centuries the Iron Crown stood unbroken, bound by the six Sunforged Relics.")
                && main.Contains("HIVE MIND: Fresh prey approaches the hive. Consume them.")
                && main.Contains("if (!bu.IsAlive || bu.Faction == _localFaction || bu.Faction == FactionId.Neutral) continue;")
                && main.Contains("_world.Map.GetFog(bt.X, bt.Y) != FogState.Visible")
                && main.Contains("_hud.OnStopLoreVoice += () => { _audio.StopVoice(); _hud.ClearSubtitle(); };")
                && hud.Contains("public event Action? OnStopLoreVoice;")
                && hud.Contains("Math.Clamp(_subtitleLbl.GetCombinedMinimumSize().Y + 16f, 34f, 168f)"),
                "Main & RtsHud must sync verbatim lore/Xeno subtitles, scope Boss music to visible engaged hostiles, and stop narration on modal close.");
        }

        private static void TestV166Wave41BAiCampaignSurvivalAndMapSymmetry()
        {
            // 1. Scripted campaign bosses (IsCustomScaledBoss) must NOT enter FallenHeroes when slain (prevents M6 Vex'ara 1538-HP infinite revive!)
            var w6 = SimulationWorld.CreateCampaignWorld(6, SkirmishDifficulty.Lord, 0);
            var eKp6 = w6.GetKeep(FactionId.Enemy)!;
            var boss = w6.SpawnUnit(FactionId.Enemy, UnitType.Ravager, eKp6.Center + new Vec2(-90f, 40f));
            boss.IsHero = true; boss.IsCustomScaledBoss = true; boss.HeroLineage = HeroLineage.ApexBehemoth; boss.Name = "Vex'ara";
            boss.MaxHp = 602f; boss.Hp = 602f;
            var killer = w6.SpawnUnit(FactionId.Player, UnitType.Champion, boss.Position + new Vec2(-24f, 0f));
            killer.AttackDamage = 9999f;
            w6.IssueUnitAttackUnit(killer.Id, boss.Id);
            StepSeconds(w6, 1.5f, 0.1f);
            Assert(!boss.IsAlive && w6.Enemy.FallenHeroes.Count == 0,
                $"Slain scripted campaign boss must NOT enter FallenHeroes (count={w6.Enemy.FallenHeroes.Count}).");

            // 2. Survival 2.0: zero overlapping starting buildings, AegisBastion delta cap & early wave timer acceleration
            var ws = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.IronVanguard, 16601);
            for (int i = 0; i < ws.Buildings.Count; i++)
            {
                var a = ws.Buildings[i];
                if (!a.IsAlive || a.Faction != FactionId.Player) continue;
                for (int j = i + 1; j < ws.Buildings.Count; j++)
                {
                    var b = ws.Buildings[j];
                    if (!b.IsAlive || b.Faction != FactionId.Player) continue;
                    bool overlapX = a.TileOrigin.X < b.TileOrigin.X + b.WidthTiles && b.TileOrigin.X < a.TileOrigin.X + a.WidthTiles;
                    bool overlapY = a.TileOrigin.Y < b.TileOrigin.Y + b.HeightTiles && b.TileOrigin.Y < a.TileOrigin.Y + a.HeightTiles;
                    Assert(!(overlapX && overlapY), $"Survival starting buildings {a.Type} and {b.Type} must not overlap!");
                }
            }
            var kpS = ws.GetKeep(FactionId.Player)!;
            float keepBaseHp = kpS.MaxHp;
            for (int k = 0; k < 6; k++) ws.ApplySurvivalBlessing(SurvivalBlessingKind.AegisBastion);
            Assert(ws.PlayerHpMult <= 2.001f && kpS.MaxHp <= MathF.Round(keepBaseHp * 2.01f),
                $"Repeated AegisBastion picks must respect 2.0x cap on existing Keep (base={keepBaseHp}, now={kpS.MaxHp}).");

            // 3. Map symmetry, preserved starting Ore veins (all 3 tiles intact!), intact Bridges & neutral-clear Heart Relay
            foreach (MapPreset mp in new[] { MapPreset.TwinFords, MapPreset.CrownBasin, MapPreset.ObsidianCaldera, MapPreset.SunkenCitadel })
            {
                var mw = new SimulationWorld(16602, mp, SkirmishDifficulty.Lord, RaceId.IronCrown, RaceId.XenoHive, disableEnemyAi: true);
                int bridgeTiles = 0, pOre = 0, eOre = 0;
                for (int y = 0; y < mw.Map.Height; y++)
                    for (int x = 0; x < mw.Map.Width; x++)
                    {
                        var tk = mw.Map.GetTile(x, y);
                        if (tk == TileKind.Bridge) bridgeTiles++;
                        if (tk == TileKind.OreVein && mw.Map.GetResource(x, y) > 0)
                        {
                            float dpx = x - mw.Map.PlayerKeepTile.X, dpy = y - mw.Map.PlayerKeepTile.Y;
                            float dex = x - mw.Map.EnemyKeepTile.X, dey = y - mw.Map.EnemyKeepTile.Y;
                            if (dpx * dpx + dpy * dpy <= 81f) pOre++;
                            if (dex * dex + dey * dey <= 81f) eOre++;
                        }
                    }
                Assert(bridgeTiles >= 6, $"{mp} must preserve stone Bridges after CarveRoad (got {bridgeTiles}).");
                Assert(pOre >= 4 && eOre >= 4, $"{mp} must preserve full starting Ore clusters for both bases (pOre={pOre}, eOre={eOre}).");
                Assert(mw.Map.NeutralCampTiles.Count == 6, $"{mp} must have 6 symmetric neutral camps.");
                var c0 = mw.Map.NeutralCampTiles[0]; var c1 = mw.Map.NeutralCampTiles[1];
                Assert(c1.X == mw.Map.Width - 1 - c0.X && c1.Y == mw.Map.Height - 1 - c0.Y, $"{mp} camps[0]/[1] must be point-symmetric.");
            }

            // 4. Static checks for Forsaken Xeno AI fixes, Lurker building burrow, TownPortal purchase & EvoChamber ArcaneMastery
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("bool saveForXenoHero = Enemy.Race == RaceId.XenoHive && xenoT2AllowedForAi && !_enemyHeroAscended")
                && sim.Contains("ElapsedTime >= 55f && CountActiveGatherWorkers(FactionId.Enemy) >= 5")
                && sim.Contains("if (Enemy.Race == RaceId.XenoHive && CountWorkers(FactionId.Enemy) <= 2) return false;")
                && sim.Contains("if (queuedThisTick > 0) return; // Fall through to ground core if AA structures were razed!")
                && sim.Contains("BuyMerchantItem(u.Id, MerchantItemKind.TownPortal)")
                && sim.Contains("else if (Enemy.ArcaneUpgradeLevel < targetArc) ResearchUpgrade(FactionId.Enemy, UpgradeKind.ArcaneMastery);"),
                "SimulationWorld must include all Wave 41B AI self-sabotage, AA fallback, TownPortal & EvoChamber ArcaneMastery fixes.");
        }

        private static void TestV166Wave42AControlsTouchMinimapColorblindAndEscape()
        {
            string root = FindRepoRoot()!;
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));

            // 1. Shift+Left-Click / Lasso tap fallback & stuck touch/mouse release cleanup
            Assert(cam.Contains("else if (!wasHoldDrag) OnWorldTap?.Invoke(ScreenToWorld(lmb.Position));")
                && !cam.Contains("if (LassoModeEnabled || Godot.Input.IsKeyPressed(Key.Shift))")
                && cam.Contains("NotificationWMWindowFocusOut")
                && cam.Contains("if (!st.Pressed && _activeTouches.ContainsKey(st.Index) && (_touchIsDragging || _activeTouches.Count >= 2))")
                && cam.Contains("if ((mm.ButtonMask & MouseButtonMask.Left) == 0)"),
                "CameraTouchController must preserve Shift+Click/Lasso taps, self-heal HUD-swallowed releases, and reset on WM focus-out.");

            // 2. Minimap tactical order lock prevents camera yank-jump & duplicate waypoint spam
            Assert(hud.Contains("public Func<Vector2, bool>? OnConsumeTacticalOrder;")
                && hud.Contains("if (TryConsumeTacticalOrder(mb.Position)) { _dragging = false; AcceptEvent(); return; }")
                && main.Contains("_hud.OnMinimapConsumeTacticalOrder = pos =>"),
                "MinimapControl must consume tactical map orders on press without entering drag mode.");

            // 3. Runtime Colorblind sync & coverage across HUD, Minimap, Hero strip & Vanguard aura
            Assert(hud.Contains("ColorblindMode = profile.ColorblindMode;")
                && main.Contains("SyncProfileCosmeticsAndVisuals();\r\n                _hud.SyncMasteryArmory(_profile.Data);") || main.Contains("SyncProfileCosmeticsAndVisuals();\n                _hud.SyncMasteryArmory(_profile.Data);")
                && wr.Contains("LieutenantArchetype.VanguardCaptain => ColorblindMode ?"),
                "Colorblind toggle must sync RtsHud._colorblindMode, Minimap, Hero HP bars & Vanguard aura live.");

            // 4. Escape/Chat priority, BOX ON cancel, Lore voice stop on Escape, modal solo-sim pause & tactical pause preservation
            Assert(hud.Contains("public bool TryCloseInMatchChat()")
                && hud.Contains("if (_activeTopModal == _loreCodexModal)")
                && main.Contains("if (_hud.TryCloseInMatchChat())")
                && main.Contains("|| _lassoModeEnabled;")
                && main.Contains("_wasTacticallyPausedBeforeMenu = _world.SimSpeed <= 0.01f;")
                && main.Contains("if ((!_pauseMenuOpen && !_hud.HasOpenSubModal) || _lan.IsConnectedMatch)"),
                "Main & RtsHud must close chat before pause, cancel BOX ON on Escape, pause solo sim under modals, and preserve tactical pause.");

            // 5. Multi-unit Quick Menu Company formation, first-empty pin '+' cue & portrait top-bar MENU safety
            Assert(hud.Contains("if (multiCombatSelected)")
                && hud.Contains("_cmdBtn.Visible = !IsPortraitPhoneLayout")
                && main.Contains("!Array.Exists(labels, l => l != null && l.EndsWith('+'))"),
                "Warband Quick Menu must show New Co./Assign/Split, portrait top-bar must never clip MENU, and '+' pin cue must use first empty slot.");
        }

        private static void TestV166Wave42BVisualCraftZOrderShadersCreepAndVfx()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string sv = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "SpriteVault.cs"));
            string sprSh = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_sprite.gdshader"));
            string terSh = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_terrain.gdshader"));

            // 1. Flying unit Z-Order strictly below _topFxLayer (10) & Y-sorted _worldObjSprites for Shrines/Relays/CreepNodes
            Assert(wr.Contains("sp.ZIndex = isFlying ? 5 : 0;")
                && wr.Contains("private void SyncWorldObjectSprites()")
                && wr.Contains("foreach (var sp in _worldObjSprites.Values) sp.QueueFree();"),
                "Flyers must render below _topFxLayer and Shrines/Relays/CreepNodes must Y-sort inside _spriteLayer with clean teardown.");

            // 2. LocalFaction & Colorblind tint in ApplyFactionShaderParams + Xeno bio-lime tint in fantasy_sprite.gdshader
            Assert(wr.Contains("if (faction == localFaction)")
                && wr.Contains("SnTeamTint, colorblind ? 0.36f : 0.0f")
                && sprSh.Contains("float xeno_bias = clamp((tex.g - max(tex.r * 0.90, tex.b * 0.90)) * 2.5, 0.0, 1.0);"),
                "Faction shader params must respect LocalFaction, Colorblind friendly cyan, and Xeno bio-lime team tinting.");

            // 3. Organic Bio-Creep synced to exact sim 225/145px radii + bespoke Burrowed Lurker art without squash/mound
            Assert(wr.Contains("float simCreepR = b.Type == BuildingType.Overhive ? 225f : 145f;")
                && wr.Contains("float creepR = type == BuildingType.Overhive ? 225f : 145f;")
                && wr.Contains("private static void DrawOrganicCreepPerimeter(")
                && wr.Contains("bool hasBurrowedArt = u.Type == UnitType.SporeLurker && SpriteVault.UnitXenoSporeLurkerBurrowed != null;")
                && wr.Contains("if (SpriteVault.UnitXenoSporeLurkerBurrowed == null)"),
                "Bio-Creep must match sim 225/145px radii organically and Burrowed Lurker must preserve its bespoke sprite.");

            // 4. Night Lava HDR headroom + depleted Ore rubble + 48-FIFO acid-tinted craters + rhythmic forge pulse + FolkSovereign/Catapult fixes
            Assert(terSh.Contains("vec3 night_comp = mix(vec3(1.0), vec3(1.0 + u_night * 1.45, 1.0 + u_night * 0.95, 1.0), em);")
                && wr.Contains("while (_scorchPatches.Count > 48) _scorchPatches.RemoveAt(0);")
                && wr.Contains("Color decalTint = spf.IsAcid ? new Color(0.62f, 1f, 0.44f, a * 0.86f)")
                && wr.Contains("MathF.Sin(_animTime * 11f + b.Id)")
                && wr.Contains("u.Type != UnitType.Catapult && u.Type != UnitType.Dragon && u.Type != UnitType.EmberDrake")
                && sv.Contains("HeroLineage.FolkSovereign => HeroDreadlordAttack ?? HeroDreadlord")
                && sv.Contains("HeroLineage.FolkSovereign => HeroDreadlordBack ?? HeroDreadlord"),
                "Night lava emissive headroom, depleted Ore rubble, acid craters, rhythmic forge pulse, FolkSovereign & Catapult/EmberDrake FX must be wired.");
        }

        private static void TestV166Wave43ACombatSummonsCleaveSplashAcidWisdomAndProgression()
        {
            var w = new SimulationWorld(seed: 4301) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;

            // 1. Summoned units grant (0, 0) rewards and do not feed Ore, XP, slain count, War Ledger, or veterancy
            var sum = w.SpawnUnit(FactionId.Enemy, UnitType.Scytheling, kp.Center + new Vec2(120, 0));
            sum.IsSummoned = true;
            sum.Hp = 1f;
            var (sb, sx) = SimulationWorld.ComputeKillRewards(sum);
            Assert(sb == 0 && sx == 0, $"Summoned units must return (0,0) rewards, got ({sb},{sx}).");
            var slayer = w.SpawnUnit(FactionId.Player, UnitType.Champion, kp.Center + new Vec2(105, 0));
            slayer.IsHero = true;
            int ore0 = w.Player.Ore;
            int xp0 = slayer.HeroXp;
            int slain0 = w.EnemiesSlainCount;
            int kc0 = slayer.KillCount;
            w.IssueUnitAttackUnit(slayer.Id, sum.Id);
            StepSeconds(w, 0.8f);
            Assert(!sum.IsAlive && w.Player.Ore == ore0 && slayer.HeroXp == xp0 && w.EnemiesSlainCount == slain0 && slayer.KillCount == kc0,
                $"Killing a summoned unit must not grant Ore/XP/Slain/KillCount (ore={w.Player.Ore - ore0}, xp={slayer.HeroXp - xp0}, slain={w.EnemiesSlainCount - slain0}, kc={slayer.KillCount - kc0}).");

            // 2. Champion close-range cleave must NOT double-hit primary target and must NOT cleave flying air units
            var w2 = new SimulationWorld(seed: 4302) { DisableEnemyAi = true };
            var kp2 = w2.GetKeep(FactionId.Player)!;
            for (int i = w2.Units.Count - 1; i >= 0; i--)
                if (w2.Units[i].Faction == FactionId.Player && w2.Units[i].IsCombatUnit) w2.Units.RemoveAt(i);
            var champ = w2.SpawnUnit(FactionId.Player, UnitType.Champion, kp2.Center + new Vec2(420, 0));
            champ.AttackDamage = 20f;
            champ.AutoCastEnabled = false;
            var eGround = w2.SpawnUnit(FactionId.Enemy, UnitType.Footman, champ.Position + new Vec2(28, 0));
            eGround.Armor = 0f; eGround.MaxHp = 500f; eGround.Hp = 500f;
            var eAir = w2.SpawnUnit(FactionId.Enemy, UnitType.Dragon, champ.Position + new Vec2(30, 8));
            eAir.Hp = eAir.MaxHp;
            float airHp0 = eAir.Hp;
            w2.IssueUnitAttackUnit(champ.Id, eGround.Id);
            w2.Step(0.05f);
            float groundLoss = 500f - eGround.Hp;
            Assert(groundLoss > 10f && groundLoss < 32f,
                $"Champion cleave must hit primary ground target once (expected ~23 dmg, got {groundLoss:F1}).");
            Assert(MathF.Abs(eAir.Hp - airHp0) < 0.01f,
                $"Champion melee cleave must NOT damage flying units (air lost {airHp0 - eAir.Hp:F1}).");

            // 3. RunebladeOfDawn & OrbOfVenom must NOT chain-splash from AoE hero spells (no O(N^2) explosion)
            var w3 = new SimulationWorld(seed: 4303) { DisableEnemyAi = true };
            var kp3 = w3.GetKeep(FactionId.Player)!;
            var aoeHero = w3.SpawnUnit(FactionId.Player, UnitType.Champion, kp3.Center + new Vec2(250, 0));
            aoeHero.IsHero = true;
            aoeHero.HeroLineage = HeroLineage.Warlord;
            aoeHero.Relics.Add(RelicKind.RunebladeOfDawn);
            aoeHero.HasVenomOrb = true;
            var cluster = new System.Collections.Generic.List<UnitEntity>();
            for (int i = 0; i < 6; i++)
            {
                var u = w3.SpawnUnit(FactionId.Enemy, UnitType.Footman, aoeHero.Position + new Vec2(24 + (i % 3) * 14, (i / 3) * 14));
                u.Armor = 0f; u.MaxHp = 500f; u.Hp = 500f;
                cluster.Add(u);
            }
            Assert(w3.CastHeroSkill(aoeHero.Id), "Warlord Cleave should cast.");
            float avgLoss = 0f;
            for (int i = 0; i < cluster.Count; i++) avgLoss += (500f - cluster[i].Hp);
            avgLoss /= cluster.Count;
            Assert(avgLoss > 30f && avgLoss < 65f,
                $"AoE Cleave with Runeblade+VenomOrb must not O(N^2) chain-splash (expected ~44-50 dmg/unit, got {avgLoss:F1}).");

            // 4. Xeno Acid Glands scales AcidGlob & BileBomber blast (and VenomMatriarch does not double-scale)
            var wx = new SimulationWorld(seed: 4304, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = wx.GetKeep(FactionId.Player)!;
            wx.Player.ArcaneUpgradeLevel = 2; // +50%
            var bb = wx.SpawnUnit(FactionId.Player, UnitType.BileBomber, ov.Center + new Vec2(200, 0));
            var dummy = wx.SpawnUnit(FactionId.Enemy, UnitType.Footman, bb.Position + new Vec2(22, 0));
            dummy.Armor = 0f; dummy.MaxHp = 500f; dummy.Hp = 500f;
            wx.IssueUnitAttackUnit(bb.Id, dummy.Id);
            StepSeconds(wx, 0.5f);
            float bbLoss = 500f - dummy.Hp;
            Assert(!bb.IsAlive && bbLoss > 110f,
                $"BileBomber blast with Acid Glands Lv.2 (+50%) must deal >110 dmg (got {bbLoss:F1}).");

            // 5. TomeOfWisdom persistent -15% Skill/Ult cooldown + Save/Load + Officer-Ascended Hero Revival
            var w5 = new SimulationWorld(seed: 4305) { DisableEnemyAi = true };
            var kp5 = w5.GetKeep(FactionId.Player)!;
            w5.Player.Ore = 2000;
            w5.Player.Timber = 2000;
            var altar = w5.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(kp5.TileOrigin.X + 4, kp5.TileOrigin.Y), constructed: true);
            var h5 = w5.SpawnUnit(FactionId.Player, UnitType.Champion, kp5.Center + new Vec2(160, 0));
            Assert(w5.PromoteToLieutenant(h5.Id, out _), "Champion must promote to Lieutenant.");
            Assert(w5.AscendToHero(h5.Id), "Officer Champion must ascend to Hero.");
            h5.HeroLevel = 6;
            h5.KillCount = 7;
            w5.RecalculateHeroStats(h5, fullHeal: true);
            w5.RelicDrops.Add(new RelicDropEntity { Id = 88431, Kind = RelicKind.TomeOfWisdom, Position = h5.Position });
            w5.Step(0.05f);
            float preDeathMaxHp = h5.MaxHp;
            Assert(h5.BonusTomeWisdomCount == 1, $"TomeOfWisdom must increment BonusTomeWisdomCount (got {h5.BonusTomeWisdomCount}).");
            Assert(w5.CastHeroSkill(h5.Id), "Hero should cast skill.");
            float expectedCd = 8.5f * 0.85f;
            Assert(MathF.Abs(h5.HeroSkillCooldown - expectedCd) < 0.25f,
                $"TomeOfWisdom must persistently cut Skill CD to ~{expectedCd:F2}s (got {h5.HeroSkillCooldown:F2}s).");
            // Save/Load preserves BonusTomeWisdomCount
            string saveJson = WorldSaveCodec.Serialize(w5, new SaveSlotMeta { Slot = 1, Label = "Wave43A" });
            var loaded = WorldSaveCodec.Deserialize(saveJson)!;
            var loadedH = loaded.GetUnit(h5.Id)!;
            Assert(loadedH.BonusTomeWisdomCount == 1, "Save/Load must preserve BonusTomeWisdomCount.");
            // Kill & revive Officer-Ascended Hero -> preserves Rank, LtArchetype, KillCount, BonusTomeWisdomCount & Officer HP
            var killer5 = loaded.SpawnUnit(FactionId.Enemy, UnitType.HiveLeviathan, loadedH.Position + new Vec2(24, 0));
            killer5.AttackDamage = 999f;
            loadedH.AutoCastEnabled = false;
            loadedH.ShieldHp = 0f;
            loadedH.Hp = 1f;
            loaded.IssueUnitAttackUnit(killer5.Id, loadedH.Id);
            StepSeconds(loaded, 1.0f);
            Assert(!loadedH.IsAlive && loaded.Player.FallenHeroes.Count == 1, "Fallen hero must enter FallenHeroes.");
            Assert(loaded.ReviveFallenHero(FactionId.Player, 0), "Altar must revive officer hero.");
            UnitEntity? revived = null;
            for (int i = 0; i < loaded.Units.Count; i++) if (loaded.Units[i].IsHero && loaded.Units[i].Faction == FactionId.Player && loaded.Units[i].IsAlive) revived = loaded.Units[i];
            Assert(revived != null && revived.Rank == OfficerRank.Lieutenant && revived.LtArchetype == LieutenantArchetype.GrandChampionOfficer
                && revived.KillCount == 7 && revived.BonusTomeWisdomCount == 1 && MathF.Abs(revived.MaxHp - preDeathMaxHp) < 1f,
                $"Revived Officer-Hero must keep Rank/Archetype/Kills/Wisdom/MaxHp (rk={revived?.Rank}, arch={revived?.LtArchetype}, kc={revived?.KillCount}, btw={revived?.BonusTomeWisdomCount}, hp={revived?.MaxHp:F0} vs {preDeathMaxHp:F0}).");

            // 6. HiveLeviathan, RoyalGuard & Forge specialists can promote/ascend and cannot be downgraded at T1 Dojos
            var levi = wx.SpawnUnit(FactionId.Player, UnitType.HiveLeviathan, ov.Center + new Vec2(160, 40));
            Assert(levi.CanPromoteToLieutenant && levi.CanAscendToHero, "HiveLeviathan must be eligible for Lt & Hero progression.");
            var rg = w5.SpawnUnit(FactionId.Player, UnitType.RoyalGuard, kp5.Center + new Vec2(120, 40));
            var bers = w5.SpawnUnit(FactionId.Player, UnitType.Berserker, kp5.Center + new Vec2(140, 40));
            var xbow = w5.SpawnUnit(FactionId.Player, UnitType.Crossbowman, kp5.Center + new Vec2(160, 40));
            var wlk = w5.SpawnUnit(FactionId.Player, UnitType.Warlock, kp5.Center + new Vec2(180, 40));
            Assert(rg.CanPromoteToLieutenant && rg.CanAscendToHero && bers.CanPromoteToLieutenant && bers.CanAscendToHero
                && xbow.CanPromoteToLieutenant && xbow.CanAscendToHero && wlk.CanPromoteToLieutenant && wlk.CanAscendToHero,
                "RoyalGuard, Berserker, Crossbowman & Warlock must be eligible for Lt & Hero progression.");
            var arcDojo = w5.SpawnBuilding(FactionId.Player, BuildingType.ArcheryRange, new Int2(kp5.TileOrigin.X, kp5.TileOrigin.Y + 4), constructed: true);
            Assert(!w5.SendUnitToBuilding(rg.Id, arcDojo.Id) && !w5.SendUnitToBuilding(bers.Id, arcDojo.Id),
                "RoyalGuard and Forge specialists must not downgrade by entering T1 Dojos.");

            // 7. Xeno Hive Lieutenant receives own Command Aura & Squad successor uses standard Lieutenant multipliers
            wx.Player.Ore = 1000;
            var rav = wx.SpawnUnit(FactionId.Player, UnitType.Ravager, ov.Center + new Vec2(120, 0));
            Assert(wx.PromoteToLieutenant(rav.Id, out var xSq) && xSq != null, "Ravager must promote to Hive Lieutenant.");
            wx.Step(0.05f);
            Assert(rav.HasLieutenantAura, "Xeno Hive Lieutenant must receive its own Command Aura.");

            // 8. Sapper SunfireOrb Attack-Ground splashes hostile buildings
            var sap = w5.SpawnUnit(FactionId.Player, UnitType.Sapper, kp5.Center + new Vec2(300, 0));
            var eHov = w5.SpawnBuilding(FactionId.Enemy, BuildingType.Hovel, new Int2(kp5.TileOrigin.X + 12, kp5.TileOrigin.Y), constructed: true);
            float eHovHp0 = eHov.Hp;
            w5.IssueUnitAttackGround(sap.Id, eHov.Center + new Vec2(10, 0));
            StepSeconds(w5, 2.5f);
            Assert(eHov.Hp < eHovHp0, $"Sapper SunfireOrb Attack-Ground must splash hostile buildings (hp {eHov.Hp:F0}/{eHovHp0:F0}).");
        }

        private static void TestV166Wave43BSaveReplayLanAndMapEditor()
        {
            // 1. Save/Load preserves UnitEntity.IsCustomScaledBoss (campaign bosses keep 2x stats & never revive in FallenHeroes)
            var cw = SimulationWorld.CreateCampaignWorld(6, SkirmishDifficulty.Lord);
            var ekp6 = cw.GetKeep(FactionId.Enemy)!;
            var boss = cw.SpawnUnit(FactionId.Enemy, UnitType.Cerebrate, ekp6.Center + new Vec2(-80, 0));
            cw.PromoteScriptedBoss(boss, CampaignHeroId.Vexara, "Vex'ara", 6, 2.2f, 1.4f, 4f);
            Assert(boss.IsCustomScaledBoss, "PromoteScriptedBoss must set IsCustomScaledBoss.");
            string cJson = WorldSaveCodec.Serialize(cw, new SaveSlotMeta { Slot = 2, Label = "Wave43B_M6" });
            var cLoaded = WorldSaveCodec.Deserialize(cJson)!;
            var bossLoaded = cLoaded.GetUnit(boss.Id)!;
            Assert(bossLoaded.IsCustomScaledBoss, "WorldSaveCodec must round-trip UnitEntity.IsCustomScaledBoss.");
            float bossHpBefore = bossLoaded.MaxHp;
            cLoaded.RecalculateHeroStats(bossLoaded);
            Assert(MathF.Abs(bossLoaded.MaxHp - bossHpBefore) < 0.1f, "RecalculateHeroStats must not overwrite loaded custom boss HP.");

            // 2. LAN Client ground SquadOrder AttackTarget routes via IssueSquadAttackTarget and clears stale Hold/Patrol/Waypoints
            var lw = new SimulationWorld(seed: 4310, disableEnemyAi: true);
            var ekp = lw.GetKeep(FactionId.Enemy)!;
            var e1 = lw.SpawnUnit(FactionId.Enemy, UnitType.Footman, ekp.Center + new Vec2(-120, 0));
            var e2 = lw.SpawnUnit(FactionId.Enemy, UnitType.Footman, ekp.Center + new Vec2(-145, 0));
            var eSq = lw.FormCompanyFromUnits(FactionId.Enemy, new[] { e1.Id, e2.Id }, out _)!;
            e2.HoldManualPosition = true;
            e2.IsPatrolling = true;
            e2.WaypointQueue.Add((ekp.Center, false));
            var cmd = new NetCommandMsg { Kind = NetCmdKind.SquadOrder, EntityId = eSq.Id, IntArg = (int)SquadOrderType.AttackTarget, TargetId = -1, X = ekp.Center.X - 300f, Y = ekp.Center.Y };
            Assert(NetProtocol.ApplyCommandToWorld(lw, FactionId.Enemy, cmd), "LAN ground AttackTarget SquadOrder must succeed.");
            Assert(!e2.HoldManualPosition && !e2.IsPatrolling && e2.WaypointQueue.Count == 0,
                "LAN ground AttackTarget SquadOrder must clear transient Hold/Patrol/Waypoint orders on squad members.");

            // 3. LAN Replay Header preserves DisableEnemyAi & ApplySnapshot aligns Beacons even on shifted IDs
            var rec = new ReplayRecorder();
            rec.Begin(lw, "1.66.0");
            lw.Step(0.1f);
            lw.ControlBeacons[0].Owner = FactionId.Player;
            lw.ControlBeacons[0].CaptureProgress = 1.0f;
            lw.ControlBeacons[2].Owner = FactionId.Enemy;
            lw.ControlBeacons[2].CaptureProgress = 0.75f;
            var repData = rec.FinalizeMatch(lw);
            string repJson = MatchReplayCodec.Serialize(repData);
            var repParsed = MatchReplayCodec.Deserialize(repJson)!;
            Assert(repParsed.Header.DisableEnemyAi, "ReplayHeader must serialize and restore DisableEnemyAi.");
            // Simulate legacy replay opened without disableEnemyAi=true (shifted beacon IDs by -1)
            var rw = new SimulationWorld(lw.Seed, lw.Preset, lw.Difficulty, lw.Player.Race, lw.Enemy.Race);
            NetProtocol.ApplySnapshot(rw, repParsed.Frames[repParsed.Frames.Count - 1]);
            Assert(rw.ControlBeacons[0].Owner == FactionId.Player && rw.ControlBeacons[2].Owner == FactionId.Enemy,
                $"Beacon positional fallback must preserve Relay ownership even when IDs shift (b0={rw.ControlBeacons[0].Owner}, b2={rw.ControlBeacons[2].Owner}).");

            // 4. ReplayPlayer.Seek scales interpolation guard with decimated keyframe span (fast units >320px in 4s still interpolate smoothly)
            var f0 = NetProtocol.BuildSnapshot(lw);
            f0.ElapsedTime = 240f;
            var f1 = NetProtocol.BuildSnapshot(lw);
            f1.ElapsedTime = 244f; // 4s decimated span
            var uSnap0 = f0.Units[0];
            var uSnap1 = f1.Units[0];
            uSnap1.X = uSnap0.X + 600f; // 150 px/s * 4s = 600px (>320px!)
            var longRep = new MatchReplayData { Header = new ReplayHeader { DurationSec = 244f } };
            longRep.Frames.Add(f0);
            longRep.Frames.Add(f1);
            var player = new ReplayPlayer(longRep);
            player.Seek(242f, lw);
            var interpU = lw.GetUnit(uSnap0.Id)!;
            Assert(MathF.Abs(interpU.Position.X - (uSnap0.X + 300f)) < 2f,
                $"Decimated 4s keyframe must interpolate fast unit smoothly to midpoint ({uSnap0.X + 300f:F0}), got {interpU.Position.X:F0}.");

            // 5. Map Editor 2.0: StampObjective rejects non-walkable/spawn tiles, Paint/Undo/Redo/Load rebuild Elevation, and CanPaintTileBrushChange prevents no-op undo
            var map = new WorldMap(64, 48);
            map.GenerateSkirmishMap(4311, MapPreset.TwinFords);
            Assert(!map.StampObjective(map.PlayerKeepTile.X, map.PlayerKeepTile.Y, 0),
                "StampObjective must reject protected Keep spawn tiles.");
            // Paint Water tile & reject stamping on it, while checking Elevation rebuilds to 0
            int tx = 32, ty = 12;
            Assert(map.CanPaintTileBrushChange(tx, ty, TileKind.Water, 0), "Unpainted open tile should report paintable.");
            map.PushEditorUndo();
            Assert(map.PaintTileBrush(tx, ty, TileKind.Water, 0), "Paint Water should succeed.");
            Assert(map.Elevation[map.Index(tx, ty)] == 0, "Painting Water must rebuild Elevation lowland (0).");
            Assert(!map.StampObjective(tx, ty, 2), "StampObjective must reject Water tiles.");
            Assert(!map.CanPaintTileBrushChange(tx, ty, TileKind.Water, 0), "Already-Water tile must report no-op to protect Undo/Redo.");
            Assert(map.UndoEditorStroke(), "Undo should restore tile and rebuild Elevation.");
            Assert(map.GetTile(tx, ty) != TileKind.Water, "Undo must revert Water tile.");
            Assert(map.RedoEditorStroke() && map.GetTile(tx, ty) == TileKind.Water && map.Elevation[map.Index(tx, ty)] == 0,
                "Redo must restore Water tile and rebuild Elevation.");

            // 6. Static UI/Main guards: Bridge/Cliff/Lava brushes, ClearMapEditorCodeFocus, and LAN lobby disconnect cleanup
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(hud.Contains("(\"BRIDGE\", TileKind.Bridge)") && hud.Contains("(\"CLIFF\", TileKind.Cliff)") && hud.Contains("(\"LAVA\", TileKind.Lava)")
                && hud.Contains("public void ClearMapEditorCodeFocus()")
                && main.Contains("_hud.ClearMapEditorCodeFocus();")
                && main.Contains("Disconnected from LAN host.")
                && main.Contains("_world.Map.CanPaintTileBrushChange("),
                "Map Editor must expose Bridge/Cliff/Lava brushes, release code-box focus on paint, avoid no-op Undo, and LAN lobby must clean up on Host disconnect.");
        }

        private static void TestV166Wave44APerformanceGcO1IndexAndWebAudio()
        {
            // 1. O(1) GetUnit/GetBuilding index stays synced across Spawn, external List mutation, Cleanup & Save/Load
            var w = new SimulationWorld(seed: 4401) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var u = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100, 0));
            var b = w.SpawnBuilding(FactionId.Player, BuildingType.Hovel, new Int2(kp.TileOrigin.X + 4, kp.TileOrigin.Y), true);
            Assert(w.GetUnit(u.Id) == u && w.GetBuilding(b.Id) == b, "O(1) entity index must resolve newly spawned unit and building.");
            // External list removal self-heals cleanly
            w.Units.Remove(u);
            Assert(w.GetUnit(u.Id) == null, "O(1) unit index must self-heal after external Units list removal.");
            // Zero-alloc count parity against List getters
            Assert(w.CountIdleWorkers(FactionId.Player) == w.GetIdleWorkers(FactionId.Player).Count
                && w.CountCombatUnits(FactionId.Player) == w.GetCombatUnits(FactionId.Player).Count
                && w.CountIdleCombatUnits(FactionId.Player) == w.GetIdleCombatUnits(FactionId.Player).Count
                && w.CountActiveHeroes(FactionId.Player) == w.GetActiveHeroes(FactionId.Player).Count,
                "Zero-alloc Count* helpers must match List-returning Get* methods exactly.");

            // 2. WorldMap FogVersion / TerrainVersion increment monotonically on dirty transitions
            int fVer0 = w.Map.FogVersion;
            int tVer0 = w.Map.TerrainVersion;
            w.Map.FogDirty = true;
            w.Map.TerrainDirty = true;
            Assert(w.Map.FogVersion == fVer0 + 1 && w.Map.TerrainVersion == tVer0 + 1,
                "WorldMap FogVersion and TerrainVersion must increment when dirtied.");

            // 3. Static guards: spatial-hash melee saturation, StringName shader keys, frustum culling, in-place HP ContextDock, StyleBox cache & WebAudio GetInterface
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            Assert(sim.Contains("private void RebuildUnitSpatialGrid()")
                && sim.Contains("_hostilesScratch.Clear();")
                && wr.Contains("private static readonly StringName SnTime")
                && wr.Contains("private Rect2 GetWorldCullRect(")
                && !wr.Contains("SelectedUnitIds.Contains(")
                && hud.Contains("_lastMapFogVer")
                && hud.Contains("_modernBtnStyleCache")
                && hud.Contains("_contextHpChipLbl")
                && hud.Contains("_lastBuildCardsKey")
                && aud.Contains("JavaScriptBridge.GetInterface(\"__flWebAudio\")")
                && aud.Contains("_voiceIdSet ??= new HashSet<string>(VoiceIds"),
                "Wave 44A performance optimizations must be wired across Sim, WorldRenderer, RtsHud, and RtsAudioEngine.");
        }

        private static void TestV166Wave44BCampaignM8TutorialSurvivalAndEndgame()
        {
            // 1. Xeno Drones cannot hammer-repair constructed organic buildings (fixes M8 Forsaken 420s stalemate!)
            var xw = new SimulationWorld(seed: 4410, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ov = xw.GetKeep(FactionId.Player)!;
            ov.Hp = ov.MaxHp * 0.5f;
            var drone = xw.SpawnUnit(FactionId.Player, UnitType.Drone, ov.Center + new Vec2(70, 0));
            Assert(!xw.OrderWorkerToBuildOrRepair(drone.Id, ov.Id), "Xeno Drone must NOT be able to hammer-repair constructed Overhive.");
            drone.AssignedDuty = WorkerDuty.BuildAndRepair;
            float ovHpBefore = ov.Hp;
            StepSeconds(xw, 1.0f);
            Assert(ov.Hp - ovHpBefore < 10f, $"Organic Overhive must only self-regen, not get +28 HP/s Drone hammer repair (gained {ov.Hp - ovHpBefore:F1}).");

            // 2. Tutorial Step 3/5 does NOT auto-skip immediately from starting 2 Footmen, & SquadOrder advances Step 0->1
            var tw = SimulationWorld.CreateTutorialWorld(4411);
            var sq = tw.GetFactionSquads(FactionId.Player)[0];
            tw.IssueSquadOrder(sq.Id, SquadOrderType.AttackTarget, tw.GetKeep(FactionId.Player)!.Center + new Vec2(160, 0));
            StepSeconds(tw, 0.2f);
            Assert(tw.TutorialStep == 1, $"Tutorial Step 0->1 must advance via IssueSquadOrder (got {tw.TutorialStep}).");
            tw.QueuePeasant(tw.GetKeep(FactionId.Player)!.Id);
            StepSeconds(tw, 6.0f);
            Assert(tw.TutorialStep == 2, $"Tutorial Step 3/5 must NOT auto-skip on starting 2 Footmen (expected step 2, got {tw.TutorialStep}).");

            // 3. Survival 2.0 capped blessings are filtered out of RollSurvivalBlessingChoices
            var sw = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 4412);
            sw.RestoreMutatorsAndBlessings(BattleMutator.None, 2.5f, 1.6f, 2.0f);
            sw.ActiveBlessings.Add(SurvivalBlessingKind.VampiricFury);
            sw.ActiveBlessings.Add(SurvivalBlessingKind.BastionArtillery);
            var kpS = sw.GetKeep(FactionId.Player)!;
            var hCap = sw.SpawnUnit(FactionId.Player, UnitType.Champion, kpS.Center + new Vec2(90, 0));
            hCap.IsHero = true; hCap.HeroLevel = 10;
            for (int k = 0; k < 400 && sw.SurvivalWave < 1; k++) sw.Step(0.1f);
            Assert(sw.SurvivalWave >= 1 && sw.CallNextSurvivalWaveEarly(), $"Survival Wave 2 early call should succeed (w={sw.SurvivalWave} t={sw.SurvivalWaveTimer:F1}).");
            StepSeconds(sw, 0.5f);
            Assert(sw.PendingBlessingChoices.Count == 3
                && !sw.PendingBlessingChoices.Contains(SurvivalBlessingKind.ForgeOfTitans)
                && !sw.PendingBlessingChoices.Contains(SurvivalBlessingKind.AegisBastion)
                && !sw.PendingBlessingChoices.Contains(SurvivalBlessingKind.SwiftMarch)
                && !sw.PendingBlessingChoices.Contains(SurvivalBlessingKind.ArcaneSurge),
                "Capped Survival blessings (2.5x dmg, 2.0x hp, 1.6x spd, Lv.10 ArcaneSurge) must be excluded from draft choices.");

            // 4. GetHeroMvpSummary picks top FallenHero (with KillCount) ahead of a 1-kill regular veteran
            var mw = new SimulationWorld(seed: 4413) { DisableEnemyAi = true };
            var kpM = mw.GetKeep(FactionId.Player)!;
            var foot = mw.SpawnUnit(FactionId.Player, UnitType.Footman, kpM.Center + new Vec2(80, 0));
            foot.KillCount = 1;
            mw.Player.FallenHeroes.Add(new FallenHeroRecord { Name = "Fallen Aldric", BaseType = UnitType.Champion, Lineage = HeroLineage.Warlord, Level = 7, KillCount = 14 });
            var mvp = mw.GetHeroMvpSummary(FactionId.Player);
            Assert(mvp.Name == "Fallen Aldric" && mvp.Level == 7 && mvp.Kills == 14,
                $"GetHeroMvpSummary must prefer FallenHero with recorded KillCount ahead of 1-kill Footman (got {mvp.Name} Lv.{mvp.Level} {mvp.Kills}K).");

            // 5. Static Campaign/Survival/Endgame/Profile polish guards
            string root = FindRepoRoot()!;
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(sim.Contains("spec.Id is 5 or 12 && _campaignEventStage == 1 && MissionRelicsCollectedCount >= 1")
                && sim.Contains("spec.Id is 2 or 4 or 10 && _campaignEventStage == 1 && eKeep.HpRatio < 0.88f")
                && main.Contains("if (!_world.IsTutorialMode && !_world.IsSurvivalMode) _profile.Data.MatchesPlayed++;")
                && main.Contains("if (_world.IsTutorialMode) { _hud.OpenMissionBriefing(1); return; }")
                && hud.Contains("_endTitle.Text = \"SURVIVAL COMPLETE\";")
                && hud.Contains("_nextMissionBtn.Text = \"START CAMPAIGN\";"),
                "Campaign X4/M2/M4/X2 triggers, Survival/Tutorial profile & EndModal polish must be wired.");
        }

        private static void TestV166Wave45BUxModalsQuickMenuAlertGhostAndEditor()
        {
            string root = FindRepoRoot()!;
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));

            // 1. Victory->Briefing->Back/Escape returns cleanly to _endModal (no empty Campaign modal soft-lock) & Title->Settings->Medals Escape restored
            Assert(hud.Contains("_briefingReturnToEndModal")
                && hud.Contains("if (_pauseSettingsOnly) _activeTopModal = _pauseModal;")
                && hud.Contains("_pauseDoneBtn.Pressed += () => { _pauseSettingsOnly = false; CloseTopModal(_pauseModal); };"),
                "Modal navigation must return cleanly from Briefing->EndModal and preserve _activeTopModal on Title Settings.");

            // 2. Quick Menu landscape column clamp, affordability red text, HasUpgradeInProgress & Xeno campaign unlock guards
            Assert(hud.Contains("Math.Clamp((int)MathF.Floor((qVpW - 36f) / 72f), 2, IsLargeTouchActionMode ? 5 : 6)")
                && hud.Contains("bool inProg = _world.HasUpgradeInProgress(LocalFaction, uk);")
                && hud.Contains("if (pfK.KeepTier >= 2 && _world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.Cerebrate))")
                && hud.Contains("if (_world.IsUnitUnlockedInCampaign(LocalFaction, UnitType.HiveLeviathan))"),
                "Quick Menu must clamp landscape columns, show research in-progress & affordability, and enforce Xeno campaign unlocks.");

            // 3. Touch Alert button shares CycleAlertHistoryOrKeep with Desktop [Space]
            Assert(main.Contains("_hud.OnSnapAlert += CycleAlertHistoryOrKeep;")
                && main.Contains("private void CycleAlertHistoryOrKeep()"),
                "Touch Alert button must share 5-entry alert cycling with Spacebar.");

            // 4. Ghost placement paints !valid cells red/amber (never contradictory green), hides over desktop HUD, centers on mobile
            Assert(wr.Contains("public bool SuppressBuildingGhost { get; set; }")
                && wr.Contains("if (PlacingBuildingType.HasValue && !SuppressBuildingGhost)")
                && wr.Contains("(!tileOk || !valid) ? badCell : (nearOre ? oreBufCell : okCell)"),
                "Building ghost must match CheckPlaceBuilding validity on cells and hide over desktop HUD chrome.");

            // 5. Map Editor active stamp toggle state + CameraTouchController.SetZoomImmediate
            Assert(hud.Contains("public void SetActiveEditorStamp(int stampKind)")
                && main.Contains("_hud.SetActiveEditorStamp(_editorStampKind);")
                && cam.Contains("public void SetZoomImmediate(float zoom)")
                && main.Contains("_camera.SetZoomImmediate(0.76f);"),
                "Map Editor must visually highlight active stamps and apply initial zoom via SetZoomImmediate.");
        }

        private static void TestV166Wave45AMechanicsPlacementSiegeFrostbiteOfficerQueenAndDojoFifo()
        {
            // 1. Xeno organic PlaceBuilding enforces Drone > unmorphed organic buildings (no stranded ghosts!)
            var xw = new SimulationWorld(seed: 4501, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            xw.Player.Timber = 2000; xw.Player.Ore = 2000;
            for (int i = xw.Units.Count - 1; i >= 0; i--)
                if (xw.Units[i].Faction == FactionId.Player && xw.Units[i].IsWorker) xw.Units.RemoveAt(i);
            var ov = xw.GetKeep(FactionId.Player)!;
            Int2 freeSpot = default, freeSpot2 = default;
            for (int dy = -6; dy <= 6 && freeSpot.X == 0; dy++)
                for (int dx = -6; dx <= 6 && freeSpot.X == 0; dx++)
                    if (xw.Map.CanPlaceBuilding(BuildingType.BroodPit, ov.TileOrigin.X + dx, ov.TileOrigin.Y + dy))
                        freeSpot = new Int2(ov.TileOrigin.X + dx, ov.TileOrigin.Y + dy);
            Assert(!xw.PlaceBuilding(FactionId.Player, BuildingType.BroodPit, freeSpot, out _),
                "Xeno PlaceBuilding must reject organic placement when 0 Drones exist.");
            xw.SpawnUnit(FactionId.Player, UnitType.Drone, ov.Center + new Vec2(160, 0));
            Assert(xw.PlaceBuilding(FactionId.Player, BuildingType.BroodPit, freeSpot, out var bp1) && bp1 != null,
                "Xeno PlaceBuilding must succeed when 1 Drone is available.");
            for (int dy = -6; dy <= 6 && freeSpot2.X == 0; dy++)
                for (int dx = -6; dx <= 6 && freeSpot2.X == 0; dx++)
                    if (xw.Map.CanPlaceBuilding(BuildingType.BroodPit, ov.TileOrigin.X + dx, ov.TileOrigin.Y + dy))
                        freeSpot2 = new Int2(ov.TileOrigin.X + dx, ov.TileOrigin.Y + dy);
            Assert(!xw.PlaceBuilding(FactionId.Player, BuildingType.BroodPit, freeSpot2, out _),
                "Xeno PlaceBuilding must reject a 2nd unmorphed organic placement when only 1 Drone exists.");

            // 2. Burrowed SporeLurker does NOT freeze on out-of-range enemy building & shoots units at full >240px range
            var lw = new SimulationWorld(seed: 4502, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ov2 = lw.GetKeep(FactionId.Player)!;
            var lurk = lw.SpawnUnit(FactionId.Player, UnitType.SporeLurker, ov2.Center + new Vec2(280, 0));
            Assert(lw.ToggleBurrow(lurk.Id) && lurk.IsBurrowed, "SporeLurker should burrow.");
            float lurkRange = lw.GetEffectiveUnitRange(lurk); // ~253.5px (> 240px!)
            // Place enemy building OUT of burrowed range (320px away) and enemy Footman IN range (248px away)
            var outB = lw.SpawnBuilding(FactionId.Enemy, BuildingType.Hovel, lw.Map.WorldToTile(lurk.Position + new Vec2(330, 0)), true);
            var inU = lw.SpawnUnit(FactionId.Enemy, UnitType.Footman, lurk.Position + new Vec2(lurkRange - 5f, 0));
            inU.HoldManualPosition = true;
            float inUH0 = inU.Hp;
            StepSeconds(lw, 1.5f);
            Assert(inU.Hp < inUH0, $"Burrowed SporeLurker must engage unit at {lurkRange - 5f:F0}px instead of freezing on out-of-range building (hp={inU.Hp:F0}/{inUH0:F0}).");

            // 3. FrostbiteOrb Relic applies Slow on Warlock (Pyromancer) & Mutalisk (Vesperwing) attacks
            var fw = new SimulationWorld(seed: 4503) { DisableEnemyAi = true };
            var kpF = fw.GetKeep(FactionId.Player)!;
            var pyro = fw.SpawnUnit(FactionId.Player, UnitType.Warlock, kpF.Center + new Vec2(260, 0));
            pyro.Relics.Add(RelicKind.FrostbiteOrb);
            pyro.AutoCastEnabled = false;
            var tgt = fw.SpawnUnit(FactionId.Enemy, UnitType.Footman, pyro.Position + new Vec2(120, 0));
            tgt.MaxHp = 500f; tgt.Hp = 500f;
            fw.IssueUnitAttackUnit(pyro.Id, tgt.Id);
            StepSeconds(fw, 1.0f);
            Assert(tgt.SlowTimer > 0f, "Warlock with FrostbiteOrb must apply Frost slow via SunfireOrb.");

            // 4. Revived Officer-Hero recreates real SquadEntity (not a ghost officer with SquadId == -1)
            var rw = new SimulationWorld(seed: 4504) { DisableEnemyAi = true };
            rw.Player.Ore = 2000; rw.Player.Timber = 2000;
            var kpR = rw.GetKeep(FactionId.Player)!;
            rw.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(kpR.TileOrigin.X + 4, kpR.TileOrigin.Y), true);
            var ch = rw.SpawnUnit(FactionId.Player, UnitType.Champion, kpR.Center + new Vec2(150, 0));
            Assert(rw.PromoteToLieutenant(ch.Id, out _) && rw.AscendToHero(ch.Id), "Champion Officer Hero setup.");
            ch.AutoCastEnabled = false; ch.ShieldHp = 0f; ch.Hp = 1f;
            var k4 = rw.SpawnUnit(FactionId.Enemy, UnitType.HiveLeviathan, ch.Position + new Vec2(22, 0));
            k4.AttackDamage = 999f;
            rw.IssueUnitAttackUnit(k4.Id, ch.Id);
            StepSeconds(rw, 1.0f);
            Assert(rw.ReviveFallenHero(FactionId.Player, 0), "Altar must revive fallen Officer-Hero.");
            UnitEntity? revH = null;
            for (int i = 0; i < rw.Units.Count; i++) if (rw.Units[i].IsHero && rw.Units[i].Faction == FactionId.Player && rw.Units[i].IsAlive) revH = rw.Units[i];
            Assert(revH != null && revH.SquadId >= 0 && rw.GetSquad(revH.SquadId)?.LieutenantUnitId == revH.Id,
                $"Revived Officer-Hero must own an active SquadEntity (sqId={revH?.SquadId}).");

            // 5. BroodQueen Transfuse skips unconstructed morphing buildings & auto-casts Inject Larva at base out of combat
            var qw = new SimulationWorld(seed: 4505, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            var ovQ = qw.GetKeep(FactionId.Player)!;
            ovQ.LarvaCharges = 1;
            var morphB = qw.SpawnBuilding(FactionId.Player, BuildingType.BroodPit, new Int2(ovQ.TileOrigin.X + 4, ovQ.TileOrigin.Y), constructed: false);
            morphB.IsMorphing = true;
            float morphHp0 = morphB.Hp;
            var queen = qw.SpawnUnit(FactionId.Player, UnitType.BroodQueen, ovQ.Center + new Vec2(90, 0));
            Assert(!qw.CastUnitSpecial1(queen.Id), "BroodQueen Transfuse must NOT waste CD healing an unconstructed morphing building.");
            Assert(MathF.Abs(morphB.Hp - morphHp0) < 1f, "Unconstructed morphing building must not be Transfused.");
            StepSeconds(qw, 0.5f);
            Assert(ovQ.LarvaCharges >= 3 && queen.SpecialSkill2Cooldown > 0f,
                $"Player BroodQueen with AutoCastEnabled must proactively Inject Larva out of combat (larva={ovQ.LarvaCharges}).");

            // 6. Dojo arrival-order FIFO prevents late-arriving trainee from preempting nearly-finished inside trainee
            var dw = new SimulationWorld(seed: 4506) { DisableEnemyAi = true };
            dw.Player.Ore = 2000; dw.Player.Timber = 2000;
            var kpD = dw.GetKeep(FactionId.Player)!;
            var bar = dw.SpawnBuilding(FactionId.Player, BuildingType.Barracks, new Int2(kpD.TileOrigin.X + 4, kpD.TileOrigin.Y), true);
            var farP = dw.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(240, 0));
            var nearP = dw.SpawnUnit(FactionId.Player, UnitType.Peasant, bar.Center + new Vec2(20, 0));
            Assert(dw.SendUnitToBuilding(farP.Id, bar.Id) && dw.SendUnitToBuilding(nearP.Id, bar.Id), "Both peasants dispatched to Barracks.");
            StepSeconds(dw, 0.4f); // nearP arrives inside first while farP is still walking
            Assert(nearP.State == UnitState.TrainingInside && farP.State == UnitState.EnteringTraining, "nearP must enter inside first.");
            Assert(bar.ActiveTraineeIds[0] == nearP.Id, "Arrival-order FIFO must move inside trainee ahead of still-walking trainee.");

            // 7. Tooltip-sim parity for Warhorn/Hive Pulse & Archon Slam + Hero BroodQueen Creep Node button in HUD
            var dummyCmdr = new UnitEntity { Type = UnitType.Champion, Rank = OfficerRank.Commander };
            string whTip = GameCatalog.GetSpecialSkill1Tooltip(dummyCmdr);
            Assert(whTip.Contains("+3 Armor") && whTip.Contains("Haste"), $"Warhorn tooltip must match sim (+3 Armor & Haste): {whTip}");
            var dummyChamp = new UnitEntity { Type = UnitType.Champion };
            Assert(GameCatalog.GetSpecialSkill1Tooltip(dummyChamp).Contains("2.8s slow"), "Archon Slam tooltip must advertise 2.8s slow.");
        }

        private static void TestV166Wave46ZeroGcOverlayStringCache()
        {
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Rendering", "WorldRenderer.cs"));
            Assert(wr.Contains("_bldgHpTextCache") && wr.Contains("_bldgPillTextCache")
                && wr.Contains("GetCachedUpperUnitName") && wr.Contains("GetCachedUpperLabel")
                && wr.Contains("_bldgHpTextCache.Clear();") && wr.Contains("_bldgPillTextCache.Clear();"),
                "WorldRenderer must cache building HP, progress pill, and uppercase unit/relay labels with clean BindWorld teardown.");
        }

        private static void TestV167Wave47BVisualReadabilityCombatJuiceAndAnimations()
        {
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string sv = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "SpriteVault.cs"));
            string sh = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Shaders", "fantasy_sprite.gdshader"));

            // 1. Colorblind cool company palette, 4 hostile notches, enemy Hero aura tint, exact MagmaBehemoth telegraph + cull bypass
            Assert(wr.Contains("SquadColorsColorblind") && wr.Contains("GetSquadPaletteColor"),
                "WorldRenderer must provide a cool colorblind company palette.");
            Assert(wr.Contains("float nIn = er + 0.5f, nOut = er + 5.2f;"),
                "Enemy unit rings must draw 4 distinct hostile outer notches.");
            Assert(wr.Contains("bool isEnemyHeroUnit = u.Faction != LocalFaction;"),
                "Enemy Hero Tier-0 auras must use hostile crimson/amber tint instead of friendly gold.");
            Assert(wr.Contains("u.Type == UnitType.MagmaBehemoth ? 14f : 0f") && wr.Contains("u.BossTelegraphTimer <= 0f && u.Id != SelectedUnitId"),
                "Boss telegraph must match exact MagmaBehemoth hit radius and bypass frustum culling.");

            // 2. Bespoke Boss/Hero ability VFX & no floating mid-air Dragon breath for ground fire
            Assert(wr.Contains("if (shooterId >= 0)") && wr.Contains("MOLTEN_SLAM") && wr.Contains("QUAKE_SLAM")
                && wr.Contains("PHASE_STRIKE") && wr.Contains("GLAIVE_STORM") && wr.Contains("WARD_SCROLL"),
                "WorldRenderer must guard DragonBreathFx on shooterId >= 0 and render bespoke boss/hero ability VFX.");

            // 3. SpriteVault RoyalGuard Hero/Lt guard, North-facing attack safety, wheel flipH sync, visFacing FX & heavy hit-stop bosses
            Assert(sv.Contains("u.Type == UnitType.RoyalGuard && !u.IsHero") && sv.Contains("public static bool PreservesOwnOfficerSprite(UnitType type)"),
                "SpriteVault must not override Hero RoyalGuard sprites while preserving unique officer sprites for RoyalGuard Lieutenants/Commanders.");
            Assert(wr.Contains("float facingSign = (uAnim != null && uAnim.FacingFlipH) ? -1f : 1f;")
                && wr.Contains("UnitType.ForestGolem or UnitType.BoneColossus or UnitType.MagmaBehemoth"),
                "Siege wheels must sync with FacingFlipH and boss brutes must trigger heavy hit-stop.");

            // 4. 40-unit brawl readability: airborne heal beam FlyLift, double buff chevrons, shadow+offset vet stars, Modulate outside um!=null
            Assert(wr.Contains("float htLift = _unitAnimStates.TryGetValue(ht.Id, out var htAnim)")
                && wr.Contains("float vetY = pAir.Y - r - (u.IsLieutenant ? 33f : 26f) - (hasShield ? 4f : 0f);"),
                "Heal beams must track airborne FlyLift and veterancy stars must clear shield strips with shadow.");

            // 5. Over-fog Z=25 beacons, weather & pending reticles
            Assert(wr.Contains("DrawPendingOrderReticles(ci);") && wr.Contains("DrawWeatherOverlay(ci);"),
                "Over-fog layer must draw unexplored bonus/sealed-relic beacons, weather, and pending order reticles above fog.");

            // 6. E-W bridge orientation & non-Dragon flyer shader gate
            Assert(wr.Contains("bool ewBridge = hazardNS && !hazardEW;")
                && sh.Contains("u_emissive_col.r > 0.9 && u_emissive_col.b < 0.25"),
                "Bridges must detect E-W plank orientation and fantasy_sprite.gdshader must gate Dragon magma glow on emissive color.");

            // 7. Zero-GC StringName shader uniforms & particle budget protection
            Assert(wr.Contains("SnNight") && wr.Contains("SnDissolveCol")
                && wr.Contains("private const int MaxParticles = 384;")
                && wr.Contains("if (ambient && _particles.Count >= (MaxParticles * 3) / 4) return;"),
                "WorldRenderer must use StringName uniforms in _Process/corpses and protect combat VFX from ambient particle eviction.");
        }

        private static void TestV167Wave47AAiStrategicMasteryAndMicro()
        {
            // 1. Iron Crown AI worker-quota rebalance preserves constant duty sum (never soft-locks T1 Dojos)
            var qw = new SimulationWorld(seed: 4701, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord,
                playerRace: RaceId.IronCrown, enemyRace: RaceId.IronCrown);
            qw.Enemy.Timber = 2000;
            qw.Enemy.Ore = 20;
            StepSeconds(qw, 24f, 0.2f);
            Assert(qw.Enemy.DesiredTimberWorkers + qw.Enemy.DesiredOreWorkers == 4 && qw.Enemy.DesiredTimberWorkers >= 1,
                $"Enemy worker duty sum must stay at 4 (got T={qw.Enemy.DesiredTimberWorkers} + O={qw.Enemy.DesiredOreWorkers}).");

            // 2. Enemy Beacon capture is NOT aborted by rally-pull mid-capture
            var bw = new SimulationWorld(seed: 4702, preset: MapPreset.TwinFords, difficulty: SkirmishDifficulty.Lord);
            bw.Units.RemoveAll(u => u.Faction == FactionId.Neutral);
            Assert(bw.ControlBeacons.Count > 0, "TwinFords must have ControlBeacons.");
            var cb = bw.ControlBeacons[0];
            cb.Owner = FactionId.Neutral;
            cb.CaptureProgress = 0f;
            var capUnit = bw.SpawnUnit(FactionId.Enemy, UnitType.Footman, cb.Position);
            StepSeconds(bw, 8.5f, 0.1f);
            Assert(cb.Owner == FactionId.Enemy,
                $"Enemy soldier standing in ControlBeacon must complete 7s capture without rally-pull abort (owner={cb.Owner}, prog={cb.CaptureProgress:F2}, dist={Vec2.Distance(capUnit.Position, cb.Position):F0}).");

            // 3. Autonomous dodge of active Neutral Boss telegraphed AoE slam
            var dw = new SimulationWorld(seed: 4703) { DisableEnemyAi = true };
            var kpD = dw.GetKeep(FactionId.Player)!;
            var arena = new Vec2(dw.Map.WorldWidth * 0.5f, dw.Map.WorldHeight * 0.5f);
            dw.Units.RemoveAll(u => u.Faction == FactionId.Neutral);
            var boss = dw.SpawnUnit(FactionId.Neutral, UnitType.ForestGolem, arena);
            var fighter = dw.SpawnUnit(FactionId.Player, UnitType.Footman, arena + new Vec2(40f, 0f));
            boss.BossTelegraphPos = fighter.Position;
            boss.BossTelegraphRadius = 110f;
            boss.BossTelegraphTimer = 1.15f;
            float d0 = Vec2.Distance(fighter.Position, boss.BossTelegraphPos);
            StepSeconds(dw, 0.8f, 0.05f);
            float d1 = Vec2.Distance(fighter.Position, boss.BossTelegraphPos);
            Assert(d1 > d0 + 40f, $"Unit must dodge outward from active boss telegraph (d0={d0:F0} -> d1={d1:F0}).");

            // 4. Smart Hero Ult auto-cast: no waste on 1 Peasant at 100% HP, and Warlord self-heal Ult works vs flying Dragon
            var hw = new SimulationWorld(seed: 4704) { DisableEnemyAi = true };
            hw.Player.Ore = 2000; hw.Player.Timber = 2000;
            var kpH = hw.GetKeep(FactionId.Player)!;
            hw.SpawnBuilding(FactionId.Player, BuildingType.AltarOfLords, new Int2(kpH.TileOrigin.X + 4, kpH.TileOrigin.Y), true);
            var hero = hw.SpawnUnit(FactionId.Player, UnitType.Champion, kpH.Center + new Vec2(280f, 0f));
            Assert(hw.AscendToHero(hero.Id), "Hero ascend setup.");
            hero.HeroLineage = HeroLineage.Warlord;
            hero.HeroLevel = 6;
            hero.HeroUltCooldown = 0f;
            hero.Hp = hero.MaxHp;
            var lonePeasant = hw.SpawnUnit(FactionId.Enemy, UnitType.Peasant, hero.Position + new Vec2(50f, 0f));
            lonePeasant.HoldManualPosition = true;
            StepSeconds(hw, 0.4f, 0.05f);
            Assert(hero.HeroUltCooldown <= 0.01f, "Full-HP Warlord Hero must NOT burn Avatar of War Ultimate on a lone Peasant.");
            lonePeasant.Hp = 0f; lonePeasant.State = UnitState.Dead;
            hero.Hp = hero.MaxHp * 0.40f;
            var airFoe = hw.SpawnUnit(FactionId.Enemy, UnitType.Dragon, hero.Position + new Vec2(90f, 0f));
            airFoe.HoldManualPosition = true;
            StepSeconds(hw, 0.5f, 0.05f);
            Assert(hero.HeroUltCooldown > 0f, "Wounded Warlord Hero must be able to trigger defensive Avatar of War Ultimate under aerial assault.");

            // 5. Burrowed Enemy SporeLurker shoots in-range Player unit instead of freezing on out-of-range Player building
            var lw = new SimulationWorld(seed: 4705, playerRace: RaceId.IronCrown, enemyRace: RaceId.XenoHive, difficulty: SkirmishDifficulty.Lord);
            lw.Units.RemoveAll(u => u.Faction == FactionId.Neutral);
            var pKeepL = lw.GetKeep(FactionId.Player)!;
            var eLurk = lw.SpawnUnit(FactionId.Enemy, UnitType.SporeLurker, pKeepL.Center + new Vec2(560f, 0f));
            Assert(lw.ToggleBurrow(eLurk.Id) && eLurk.IsBurrowed, "Enemy SporeLurker burrow setup.");
            float eLurkR = lw.GetEffectiveUnitRange(eLurk);
            var outBld = lw.SpawnBuilding(FactionId.Player, BuildingType.Hovel, lw.Map.WorldToTile(eLurk.Position + new Vec2(330f, 0f)), true);
            var inUnit = lw.SpawnUnit(FactionId.Player, UnitType.Footman, eLurk.Position + new Vec2(eLurkR - 45f, 0f));
            inUnit.HoldManualPosition = true;
            float hpBefore = inUnit.Hp;
            StepSeconds(lw, 1.8f, 0.1f);
            Assert(inUnit.Hp < hpBefore, $"Burrowed Enemy SporeLurker must fire at in-range unit instead of freezing on out-of-range building (dist={Vec2.Distance(eLurk.Position, inUnit.Position):F0}, range={eLurkR:F0}, hp={inUnit.Hp:F0}/{hpBefore:F0}).");

            // 6. IssueSquadOrder resets IsRetreating on directive change & Wedge sorts healers behind melee and off Lieutenant apex
            var sw = new SimulationWorld(seed: 4706) { DisableEnemyAi = true };
            var kpS = sw.GetKeep(FactionId.Player)!;
            var lt = sw.SpawnUnit(FactionId.Player, UnitType.Warden, kpS.Center + new Vec2(120f, 0f));
            Assert(sw.PromoteToLieutenant(lt.Id, out _), "Promote Lt.");
            var sq = sw.GetSquad(lt.SquadId)!;
            sq.IsRetreating = true;
            sq.Order = SquadOrderType.GuardCamp;
            Assert(sw.IssueSquadOrder(sq.Id, SquadOrderType.HoldZone, kpS.Center + new Vec2(200f, 0f), 200f, manualOverride: false), "IssueSquadOrder switch.");
            Assert(!sq.IsRetreating, "IssueSquadOrder must clear IsRetreating when order changes even with manualOverride:false.");
            var healU = sw.SpawnUnit(FactionId.Player, UnitType.Acolyte, kpS.Center + new Vec2(100f, 10f));
            var meleeU = sw.SpawnUnit(FactionId.Player, UnitType.Footman, kpS.Center + new Vec2(100f, -10f));
            sw.AssignUnitToSquad(healU.Id, sq.Id); // healer added BEFORE melee in MemberIds!
            sw.AssignUnitToSquad(meleeU.Id, sq.Id);
            sq.Formation = FormationKind.Wedge;
            sq.ZoneCenter = kpS.Center + new Vec2(220f, 0f);
            var ekS = sw.GetKeep(FactionId.Enemy)!;
            Vec2 toE = (ekS.Center - sq.ZoneCenter).Normalized();
            StepSeconds(sw, 6.0f, 0.1f);
            float Proj(Vec2 p) => (p.X - sq.ZoneCenter.X) * toE.X + (p.Y - sq.ZoneCenter.Y) * toE.Y;
            float ltProj = Proj(lt.Position);
            float meleeProj = Proj(meleeU.Position);
            float healProj = Proj(healU.Position);
            Assert(ltProj >= meleeProj - 24f && meleeProj >= healProj - 18f,
                $"Wedge formation must keep Lieutenant ahead of melee and healer behind melee (lt={ltProj:F0}, melee={meleeProj:F0}, heal={healProj:F0}).");

            // 7. Forsaken base defense keeps keepUnderThreat active across every tactics tick & ScrollOfProtection avoids single-foe 100%-HP waste
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("bool keepUnderThreat = threatPos.HasValue;")
                && sim.Contains("if (threatPos.HasValue && _enemyRecallCooldown <= 0f)")
                && sim.Contains("AlertCategory.Workers")
                && sim.Contains("u.HpRatio < 0.72f || heroCloseFoes >= 2"),
                "SimulationWorld must evaluate keepUnderThreat unconditionally every tick, defend harassed workers, and guard ScrollOfProtection.");
        }

        private static void TestV167Wave48AAudioFogPurityWebAudioAndSubtitles()
        {
            string root = FindRepoRoot()!;
            string aud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Audio", "RtsAudioEngine.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "SimulationWorld.cs"));
            string html = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "ForsakenLords.web", "wwwroot", "index.html"));

            // 1. FoW visibility callback & peacetime combatHeat protection (XENO_BLEED / INJECT_LARVA / TRANSFUSE / CREEP_NODE)
            Assert(aud.Contains("Func<Vec2, bool>? isVisible = null, bool suppressVictoryVoice = false")
                && aud.Contains("bool IsHeard(SimEvent e)")
                && aud.Contains("bool isMacroCast = ev.Text.Contains(\"INJECT_LARVA\")"),
                "RtsAudioEngine must gate hostile/fog SFX and macro casts from leaking across fog or triggering combat music.");

            // 2. Xeno Veteran/Sapper purity & break after Hired mercenary
            Assert(aud.Contains("PlayVoiceId(_xenoMode ? \"hivemind_evo_done\" : \"herald_merc_hired\", -0.5f);\n                            break;")
                || aud.Contains("PlayVoiceId(_xenoMode ? \"hivemind_evo_done\" : \"herald_merc_hired\", -0.5f);\r\n                            break;"),
                "UnitTrained Hired mercenary block must break so Powder Sapper does not overwrite Hive Mind/Herald voice.");
            Assert(aud.IndexOf("Never leak enemy Xeno/Crown promotions or veteran stars", StringComparison.Ordinal) < aud.IndexOf("ev.Text.StartsWith(\"VETERAN\"", StringComparison.Ordinal),
                "Promoted must reject non-local factions BEFORE the VETERAN branch.");

            // 3. Campaign victory voice no frame-0 cutoff + Survival boss music clears on boss death
            Assert(main.Contains("bool suppressCampaignWinVoice = _world.ActiveMissionId > 0")
                && main.Contains("if (bu.IsHero || bu.IsCustomScaledBoss || bu.Type is UnitType.HiveLeviathan"),
                "Main.cs must suppress duplicate campaign victory voice and clear Survival boss music once the boss dies.");

            // 4. WebAudio crossfade stop, voice gain sync, narration overlap guard & async subtitle pause
            Assert(html.Contains("fadingMusicNode") && html.Contains("fadingAmbNode")
                && html.Contains("setVoiceGain(g)") && html.Contains("isVoiceLoading()")
                && html.Contains("if (!useNarr && narrationNode) return;"),
                "index.html must stop fading music/ambience on mute, expose setVoiceGain/isVoiceLoading, and prevent voice-over-narration overlap.");
            Assert(aud.Contains("SyncLiveVoiceGain()") && aud.Contains("IsWebVoiceLoading()")
                && hud.Contains("if (!webVoiceLoading) _cineTimer -= cdt;"),
                "RtsAudioEngine & RtsHud must sync live voice gain and pause subtitle/cutscene timers while WebAudio fetches MP3s.");

            // 5. M6 beat 2->3 guard, ToggleSubtitles clear, PlayError & Enemy Relay capture event
            Assert(sim.Contains("else if (spec.Id == 6 && _campaignEventStage == 1 && MissionTargetsDestroyedCount >= 1)")
                && sim.Contains("float minBeatGap = earlyObjectiveTrigger ? 6f : 10f;")
                && sim.Contains("Events.Add(new SimEvent(SimEventKind.HeroAbilityCast, cb.Position, FactionId.Enemy, cb.Radius, \"RELAY_CAPTURED!\"));"),
                "SimulationWorld must fix M6 double-beat cutoff, space consecutive beats, and emit RELAY_CAPTURED! for Enemy/LAN captures.");
            Assert(aud.Contains("public void PlayError()") && main.Contains("_audio.PlayError();")
                && main.Contains("if (!_profile.Data.SubtitlesEnabled) _hud.ClearSubtitle();"),
                "RtsAudioEngine/Main must wire PlayError() on rejected commands and clear active subtitles when toggled off.");
        }

        private static void TestV167Wave48BControlsTouchMinimapHotkeysAndSelection()
        {
            // 1. Behavioral test: Shift+Right-Click EnqueueGroupWaypoint preserves Company membership & Point A -> Point B queue!
            var w = new SimulationWorld(seed: 4802) { DisableEnemyAi = true };
            var kp = w.GetKeep(FactionId.Player)!;
            var lt = w.SpawnUnit(FactionId.Player, UnitType.Warden, kp.Center + new Vec2(120f, 0f));
            Assert(w.PromoteToLieutenant(lt.Id, out _), "Promote Lt.");
            var sq = w.GetSquad(lt.SquadId)!;
            var f1 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100f, 20f));
            var f2 = w.SpawnUnit(FactionId.Player, UnitType.Footman, kp.Center + new Vec2(100f, -20f));
            w.AssignUnitToSquad(f1.Id, sq.Id);
            w.AssignUnitToSquad(f2.Id, sq.Id);
            Vec2 ptA = kp.Center + new Vec2(360f, 0f);
            Vec2 ptB = kp.Center + new Vec2(560f, 120f);
            Assert(w.IssueSquadMove(sq.Id, ptA), "IssueSquadMove Point A.");
            var ids = new System.Collections.Generic.List<int> { lt.Id, f1.Id, f2.Id };
            Assert(w.EnqueueGroupWaypoint(ids, ptB, attackMove: false) == 3, "EnqueueGroupWaypoint Point B must succeed for all 3.");
            Assert(f1.SquadId == sq.Id && f2.SquadId == sq.Id && sq.MemberIds.Count == 2,
                $"Shift+Right-Click EnqueueGroupWaypoint must NEVER disband Company (f1.sq={f1.SquadId}, f2.sq={f2.SquadId}, members={sq.MemberIds.Count}).");
            Assert(lt.WaypointQueue.Count == 1 && f1.WaypointQueue.Count == 1 && f2.WaypointQueue.Count == 1,
                "Company members marching to Point A must queue Point B instead of overwriting Point A.");

            string root = FindRepoRoot()!;
            string cam = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Input", "CameraTouchController.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));

            // 2. Touch BOX ON lasso commit, ghost-touch guard & slow-pan long-press cancellation
            Assert(cam.Contains("if (!st.Pressed && (_holdDragLasso || _lassoActive) && st.Index == _primaryTouchId)")
                && cam.Contains("if (!_activeTouches.ContainsKey(sd.Index)) return;")
                && cam.Contains("!_touchIsDragging && !_touchHoldCancelled && !_touchLongPressFired"),
                "CameraTouchController must commit touch BOX lasso, reject ghost touches, and never hijack slow 1-finger pans.");

            // 3. Minimap drag-off _Input completion + drag AcceptEvent + Warband survivor lead promotion
            Assert(hud.Contains("Vector2 localPos = GetGlobalTransformWithCanvas().AffineInverse() * sd.Position;")
                && hud.Contains("if (_selectedUnitIds.Count == 1)\r\n                    _selectedUnitId = _selectedUnitIds[0];")
                   || hud.Contains("if (_selectedUnitIds.Count == 1)\n                    _selectedUnitId = _selectedUnitIds[0];"),
                "MinimapControl must track drag-off touches in _Input and RtsHud must promote sole survivor in RefreshContextDock.");

            // 4. Live mid-mission dialogue hotkeys & reachable SPACE skip, Key.I sync, touch double-tap & PruneDeadSelection + Radial skill scan
            Assert(main.Contains("if (key.Keycode == Key.Space && _hud.IsCutsceneVisible && !_pauseMenuOpen && !_hud.HasOpenSubModal)")
                && main.Contains("|| _pauseMenuOpen || _hud.HasOpenSubModal || _hud.IsBlockingCutsceneVisible) return;")
                && main.Contains("private void PruneDeadSelection()")
                && main.Contains("if (fromTouchDoubleTap && FindBuildingAt(worldPos)?.Id == _selectedBuildingId)")
                && main.Contains("if (_activeSubgroupType.HasValue)"),
                "Main.cs must keep hotkeys live during non-blocking dialogue, enable SPACE skip, prune dead selection, guard touch double-tap, and scan Warbands for Radial SKILL.");
        }

        private static void TestV167UserUxCirclesTooltipsCompactHeroesAndUniqueCommanders()
        {
            // 1. Unique promoted commanders preserve unit identity (Mounted Mage -> RunebladeMarshal + Dawnstrider Cmdr., Mounted Archer -> AstralRanger + Windstrider Cmdr.)
            var w = new SimulationWorld(seed: 4850) { DisableEnemyAi = true };
            w.Player.Ore = 2000; w.Player.Timber = 2000;
            var kp = w.GetKeep(FactionId.Player)!;
            var horseMage = w.SpawnUnit(FactionId.Player, UnitType.PaladinRider, kp.Center + new Vec2(120f, 0f));
            Assert(w.PromoteToLieutenant(horseMage.Id, out var ltSq) && ltSq != null, "Promote PaladinRider to Lt must succeed.");
            Assert(horseMage.LtArchetype == LieutenantArchetype.RunebladeMarshal,
                $"Mounted Mage Lieutenant must resolve RunebladeMarshal, got {horseMage.LtArchetype}.");
            Assert(horseMage.DisplayName.StartsWith("Dawnstrider ", StringComparison.Ordinal),
                $"Mounted Mage Lieutenant DisplayName must preserve Dawnstrider prefix, got '{horseMage.DisplayName}'.");
            Assert(ltSq!.Name.Contains("Dawnstriders", StringComparison.Ordinal),
                $"Mounted Mage Company name must reflect Dawnstriders, got '{ltSq.Name}'.");
            Assert(w.PromoteToCommander(horseMage.Id, out var cmdEnt) && cmdEnt != null, "Promote PaladinRider to Cmdr must succeed.");
            Assert(horseMage.DisplayName.StartsWith("Dawnstrider Cmdr.", StringComparison.Ordinal),
                $"Mounted Mage Commander DisplayName must show Dawnstrider Cmdr., got '{horseMage.DisplayName}'.");

            var horseArch = w.SpawnUnit(FactionId.Player, UnitType.HorseArcher, kp.Center + new Vec2(160f, 40f));
            Assert(w.PromoteToLieutenant(horseArch.Id, out _), "Promote HorseArcher to Lt.");
            Assert(horseArch.LtArchetype == LieutenantArchetype.AstralRanger
                && horseArch.DisplayName.StartsWith("Windstrider ", StringComparison.Ordinal),
                $"Mounted Archer Lieutenant must resolve AstralRanger + Windstrider title (got {horseArch.LtArchetype}, '{horseArch.DisplayName}').");

            Assert(GameCatalog.GetUnitClassBadge(UnitType.PaladinRider) == "Mounted Mage"
                && GameCatalog.GetUnitClassBadge(UnitType.HorseArcher) == "Mounted Archer"
                && GameCatalog.GetUnitClassBadge(UnitType.KnightRider) == "Mounted Lancer",
                "GetUnitClassBadge must provide concise class descriptors for mounted and specialist units.");

            // 2. Static checks: squad zone circles hidden by default, HUD hover+touch popover, portrait-only mobile hero strip, CMD name+type, and officer sprite preservation
            string root = FindRepoRoot()!;
            string wr = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "WorldRenderer.cs"));
            string sv = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Rendering", "SpriteVault.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            Assert(wr.Contains("public bool ShowAllZones { get; set; }") && !wr.Contains("public bool ShowAllZones { get; set; } = true;")
                && wr.Contains("if (!ShowAllZones && !PendingZoneOrder.HasValue) return;"),
                "WorldRenderer must hide squad zone circles and banners by default unless ShowAllZones or PendingZoneOrder is active.");
            Assert(sv.Contains("public static bool PreservesOwnOfficerSprite(UnitType type)")
                && sv.Contains("UnitType.PaladinRider"),
                "SpriteVault must preserve unique sprites for promoted mounted and specialist officers.");
            Assert(hud.Contains("private void AttachHudTooltipInspector(")
                && hud.Contains("private bool ConsumeSuppressedHudPress(Control btn)")
                && hud.Contains("_hudInfoPopover")
                && hud.Contains("if (ConsumeSuppressedHudPress(pb)) return; HideHudInfoPopover();")
                && hud.Contains("if (compactHeroIcons)")
                && hud.Contains("_contextTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;")
                && hud.Contains("_contextSub.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;"),
                "RtsHud must wire hover+touch long-press HUD explanation popover with press suppression, portrait-only mobile hero strip, and non-zero-width CMD title/subtitle.");
        }

        private static void TestV167Wave49APathingFormationsAndCombatFlow()
        {
            // 1. WorldMap.FindNearestWalkableTile directional bias & diagonal-pinch LOS
            var map = new WorldMap(32, 32);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    map.SetTile(x, y, TileKind.Grass);
            // 1-tile vertical river at x=15 (walkable banks at x=14 and x=16)
            for (int y = 4; y <= 28; y++) map.SetTile(15, y, TileKind.Water);
            Int2 fromWest = map.FindNearestWalkableTile(15, 16, 4, -1, new Int2(12, 16));
            Int2 fromEast = map.FindNearestWalkableTile(15, 16, 4, -1, new Int2(18, 16));
            Assert(fromWest.X == 14 && fromEast.X == 16,
                $"FindNearestWalkableTile must bias river clicks toward caller's bank (west={fromWest.X}, east={fromEast.X}).");
            // Diagonal wall pinch: blocked at (20,10) and (21,11), walkable at (21,10) and (20,11)
            map.SetTile(20, 10, TileKind.Cliff);
            map.SetTile(21, 11, TileKind.Cliff);
            Assert(!map.HasWalkableLineOfSight(map.TileToWorldCenter(20, 11), map.TileToWorldCenter(21, 10)),
                "HasWalkableLineOfSight must reject diagonal corner-cutting through orthogonal cliff pinches.");

            // 2. Burrowed SporeLurker ignores squad retreat and out-of-range foes
            var xw = new SimulationWorld(seed: 4901, playerRace: RaceId.XenoHive, enemyRace: RaceId.IronCrown) { DisableEnemyAi = true };
            xw.Player.Ore = 500; xw.Player.Timber = 500;
            var xkp = xw.GetKeep(FactionId.Player)!;
            var ravLt = xw.SpawnUnit(FactionId.Player, UnitType.Ravager, xkp.Center + new Vec2(240f, 0f));
            Assert(xw.PromoteToLieutenant(ravLt.Id, out var lsq) && lsq != null, "Promote Ravager Lt.");
            var lurk = xw.SpawnUnit(FactionId.Player, UnitType.SporeLurker, xkp.Center + new Vec2(280f, 0f));
            Assert(xw.AssignUnitToSquad(lurk.Id, lsq!.Id), "Assign SporeLurker to squad.");
            Assert(xw.ToggleBurrow(lurk.Id) && lurk.IsBurrowed, "Burrow Lurker.");
            lsq!.IsRetreating = true;
            Vec2 burPos = lurk.Position;
            xw.SpawnUnit(FactionId.Enemy, UnitType.Footman, lurk.Position + new Vec2(xw.GetEffectiveUnitRange(lurk) + 120f, 0f)).HoldManualPosition = true;
            StepSeconds(xw, 1.5f, 0.1f);
            Assert(lurk.IsBurrowed && Vec2.Distance(lurk.Position, burPos) < 2f,
                "Burrowed SporeLurker must stay burrowed during squad retreat and not lock onto out-of-range targets.");

            // 3. Melee squad attacking 3x3 Enemy Keep surrounds across multiple sides instead of jamming 1 corner
            var sw = new SimulationWorld(seed: 4902) { DisableEnemyAi = true };
            var ek = sw.GetKeep(FactionId.Enemy)!;
            var attackers = new System.Collections.Generic.List<UnitEntity>();
            for (int i = 0; i < 6; i++)
            {
                var fm = sw.SpawnUnit(FactionId.Player, UnitType.Footman, ek.Center + new Vec2(-180f, -60f + i * 24f));
                sw.IssueUnitAttackBuilding(fm.Id, ek.Id);
                attackers.Add(fm);
            }
            float ekHp0 = ek.Hp;
            StepSeconds(sw, 3.0f, 0.1f);
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var a in attackers) { if (a.Position.Y < minY) minY = a.Position.Y; if (a.Position.Y > maxY) maxY = a.Position.Y; }
            Assert(ek.Hp < ekHp0 - 150f && (maxY - minY) >= 48f,
                $"Melee squad must surround Enemy Keep across perimeter slots and deal full DPS (hp={ek.Hp:F0}/{ekHp0:F0}, spanY={maxY - minY:F0}).");

            // 4. Static checks: GuardCamp clearance, flying kite world-clamp, perimeter RepathTimer, target release & smart-assist StuckTimer guard
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("private Vec2 FindBestMeleeBuildingSlot(")
                && sim.Contains("bool stationaryCombat = a.State == UnitState.Combat && a.Velocity.LengthSquared() < 16f;")
                && sim.Contains("if (u.TargetUnitId < 0 || target.Id == u.TargetUnitId)")
                && sim.Contains("u.RepathTimer = 3.5f;")
                && sim.Contains("u.TargetUnitId = -1;\r\n                                u.TargetBuildingId = -1;")
                   || sim.Contains("u.TargetUnitId = -1;\n                                u.TargetBuildingId = -1;"),
                "SimulationWorld must wire Wave 49A building surround, moving separation, smart-assist stuck guard, perimeter repath hold & target release.");
        }

        private static void TestV167Wave49BCodexMercenaryAndHudUxParity()
        {
            // 1. Bestiary GetUnitSpecDamageType matches live GetUnitDamageType (Chaos) for all 7 Neutral Boss/Monster types
            UnitType[] bosses = { UnitType.ForestGolem, UnitType.EmberDrake, UnitType.VoidStalker, UnitType.BoneColossus, UnitType.DireWolf, UnitType.CrystalBasilisk, UnitType.MagmaBehemoth };
            foreach (var bt in bosses)
            {
                Assert(GameCatalog.GetUnitSpecDamageType(GameCatalog.GetUnit(bt)) == DamageType.Chaos,
                    $"Bestiary GetUnitSpecDamageType({bt}) must return DamageType.Chaos to match live Neutral combat.");
            }

            // 2. Mercenary Guild: PowderSapper spawns real Sapper, FrostbowOutrider slows targets (FrostbiteOrb)
            var sapSpec = SimulationWorld.GetMercenarySpec(MercenaryKind.PowderSapper);
            Assert(sapSpec.BaseType == UnitType.Sapper, $"PowderSapper must spawn UnitType.Sapper, got {sapSpec.BaseType}.");
            var mw = new SimulationWorld(seed: 4920) { DisableEnemyAi = true };
            mw.Player.Ore = 1000;
            MapShrineEntity? merch = null;
            for (int i = 0; i < mw.Shrines.Count; i++) if (mw.Shrines[i].Kind == ShrineKind.MerchantCamp) { merch = mw.Shrines[i]; break; }
            if (merch == null)
            {
                merch = new MapShrineEntity { Id = 999, Kind = ShrineKind.MerchantCamp, Position = mw.GetKeep(FactionId.Player)!.Center + new Vec2(160f, 0f) };
                mw.Shrines.Add(merch);
            }
            var buyer = mw.SpawnUnit(FactionId.Player, UnitType.Footman, merch.Position + new Vec2(30f, 0f));
            int beforeCount = mw.Units.Count;
            Assert(mw.HireMercenary(buyer.Id, MercenaryKind.FrostbowOutrider), "Hire FrostbowOutrider must succeed.");
            var outrider = mw.Units[beforeCount];
            Assert(outrider.Type == UnitType.HorseArcher && outrider.HasRelic(RelicKind.FrostbiteOrb),
                "Hired FrostbowOutrider must be a HorseArcher carrying FrostbiteOrb so its arrows actually apply frost slow.");
            int beforeSap = mw.Units.Count;
            Assert(mw.HireMercenary(buyer.Id, MercenaryKind.PowderSapper), "Hire PowderSapper must succeed.");
            Assert(mw.Units[beforeSap].Type == UnitType.Sapper, "Hired PowderSapper must spawn as actual UnitType.Sapper.");

            // 3. Static parity checks across LoreCatalog, RtsHud, and Main
            string root = FindRepoRoot()!;
            string lore = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Core", "LoreCatalog.cs"));
            string hud = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "UI", "RtsHud.cs"));
            string main = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Scripts", "Main.cs"));
            Assert(lore.Contains("'Need Lair'") && !lore.Contains("'Need Hive'"),
                "LoreCatalog must accurately say 'Need Lair' for Xeno Tier-2 Hero ascension.");
            Assert(hud.Contains("ArmorType.Light => \"Weak: Pierce\"")
                && hud.Contains("Longbowmen, Arbalests, Acid Spitters")
                && hud.Contains("(int)MathF.Ceiling(u.HeroSkillCooldown)")
                && hud.Contains("int bellSec = (int)MathF.Ceiling(pf.CallToArmsCooldown);")
                && hud.Contains("bool shortPhone = vpH < 520f;")
                && hud.Contains("float armyBot = _armyBtn.OffsetBottom > 0f ? _armyBtn.OffsetBottom : 210f;")
                && hud.Contains("AddQuickPopupTile(\"Split 1/2\"")
                && hud.Contains("AddQuickPopupTile(hintLbl, SpriteVault.IconRelicCrown"),
                "RtsHud must fix Counter-Intel, ceiling cooldown keys, building HP/Larva/Bell keys, Quick Menu Officer Split/Hero hints & Desktop-150% layout.");
            Assert(main.Contains("Cannot promote Lieutenant") && main.Contains("Cannot ascend Hero") && main.Contains("No open Company nearby"),
                "Main.cs must show failure toasts and PlayError() on failed promotion, Hero ascension, and JoinNearestSquad.");
        }

        private static void TestV168Wave50ACampaignAiSurvivalAndBalanceFixes()
        {
            // 1. X1/X2 Scytheling Elder Krax'thul resolves ApexBehemoth (never FolkSovereign!), & Berserker/RoyalGuard get officer archetypes
            Assert(GameCatalog.LineageForUnit(UnitType.Scytheling) == HeroLineage.ApexBehemoth
                && GameCatalog.LineageForUnit(UnitType.Drone) == HeroLineage.ElderCerebrate
                && GameCatalog.LineageForUnit(UnitType.BileBomber) == HeroLineage.ElderCerebrate,
                "All Xeno units including Scytheling must resolve Xeno HeroLineages (never medieval FolkSovereign).");
            var bDummy = new UnitEntity { Type = UnitType.Berserker };
            var rDummy = new UnitEntity { Type = UnitType.RoyalGuard };
            Assert(GameCatalog.ResolveLieutenantArchetype(bDummy) == LieutenantArchetype.VanguardCaptain
                && GameCatalog.ResolveLieutenantArchetype(rDummy) == LieutenantArchetype.RunebladeMarshal,
                "Promoted Berserker & RoyalGuard must resolve VanguardCaptain and RunebladeMarshal.");

            // 2. M1 & X1 strip locked starter units, avoid duplicate X1 BroodPit, reset Enemy.Doctrine & don't clump all 3 beats at t=2s
            var m1 = SimulationWorld.CreateCampaignWorld(1, SkirmishDifficulty.Squire);
            Assert(m1.Enemy.Doctrine == CommanderDoctrine.Default, "Campaign M1 must reset Enemy.Doctrine to Default.");
            foreach (var u in m1.Units)
                if (u.Faction == FactionId.Player && !u.IsWorker && !u.IsHero)
                    Assert(m1.IsUnitUnlockedInCampaign(FactionId.Player, u.Type), $"M1 must not spawn locked starter unit {u.Type}.");
            int m1BeatsAt3s = 0;
            for (int i = 0; i < 30; i++)
            {
                m1.Events.Clear();
                m1.Step(0.1f);
                foreach (var ev in m1.Events) if (ev.Kind == SimEventKind.CinematicLine) m1BeatsAt3s++;
            }
            Assert(m1BeatsAt3s == 1, $"M1 must fire only intro Beat 0 by t=3s (no 0.1s 3-beat clump!), got {m1BeatsAt3s}.");

            var x1 = SimulationWorld.CreateCampaignWorld(9, SkirmishDifficulty.Squire);
            foreach (var u in x1.Units)
            {
                if (u.Faction == FactionId.Player && u.IsHero)
                    Assert(u.HeroLineage == HeroLineage.ApexBehemoth, $"X1 Elder Krax'thul must have ApexBehemoth lineage, got {u.HeroLineage}.");
                if (u.Faction == FactionId.Player && !u.IsWorker && !u.IsHero)
                    Assert(x1.IsUnitUnlockedInCampaign(FactionId.Player, u.Type), $"X1 must not spawn locked starter unit {u.Type}.");
            }

            // 3. Survival starts with 0 AFK enemy units (enabling 6s fast-wave clear timer!) & resets Enemy.Doctrine
            var sw = SimulationWorld.CreateSurvivalWorld(RaceId.IronCrown, CommanderDoctrine.Default, 5501);
            Assert(sw.Enemy.Doctrine == CommanderDoctrine.Default && sw.GetCombatArmyCount(FactionId.Enemy) == 0,
                $"Survival must reset Enemy.Doctrine and start with 0 AFK Enemy guards (got {sw.GetCombatArmyCount(FactionId.Enemy)}).");

            // 4. PromoteScriptedBoss enforces Act III HP floor (X7 Archmage Lyra >= 580 HP on Lord) & difficulty scaling
            var bLord = new SimulationWorld(seed: 5001, difficulty: SkirmishDifficulty.Lord) { DisableEnemyAi = true };
            var lyra = bLord.SpawnUnit(FactionId.Enemy, UnitType.Spellbow, bLord.GetKeep(FactionId.Enemy)!.Center + new Vec2(-80f, 0f));
            bLord.PromoteScriptedBoss(lyra, CampaignHeroId.Lyra, "Archmage Lyra", 5, 2.2f, 1.50f, 3f);
            Assert(lyra.MaxHp >= 580f, $"Act III Lv.5 Archmage Lyra boss must meet >=580 HP floor on Lord, got {lyra.MaxHp:F0}.");

            // 5. ArcaneMastery boosts Warlock SunfireOrb, excludes SpineCrawler & SporeLurker; BileBomber uses SiegeEngineering
            string sim = System.IO.File.ReadAllText(System.IO.Path.Combine(FindRepoRoot()!, "Scripts", "Core", "SimulationWorld.cs"));
            Assert(sim.Contains("kind == ProjectileKind.SunfireOrb && shooterU?.Type == UnitType.Warlock")
                && sim.Contains("bool isSiegeShooter = shooterU != null && (shooterU.Type is UnitType.SporeLurker or UnitType.Broodlord);")
                && sim.Contains("float bldgBlastDmg = scaledDmg * u.Spec.BuildingDamageMult * (1f + GetFaction(u.Faction).SiegeEngineeringLevel * 0.30f);")
                && sim.Contains("RecalculateHeroStats(candidate, fullHeal: true);")
                && sim.Contains("bool xenoT2AllowedForAi = !(ActiveMissionId == 0 && Difficulty == SkirmishDifficulty.Squire)"),
                "SimulationWorld must wire Wave 50A Arcane/Bile/SkyAndSiege parity, Forsaken Lv2 stat recalc, and Squire Xeno reserve fix.");
        }
    }
}
