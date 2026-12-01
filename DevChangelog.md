## TDAW v1.5.7.2

- Death drops moved from `Mission.OnAgentRemoved` to the `Mission.OnItemDrop` event (subscribed in `SubModule.OnMissionBehaviorInitialize`, new `Core\DeathDrops.cs`). A Postfix on `Mission.SpawnWeaponAsDropFromAgent` was never called in game.
  - First engine drop of a dying troop (not active or health 0): copies the other allowed slots with `SpawnWeaponWithNewEntityAux` (`hasLifeTime: true`) at the slot's weapon mesh frame (`GetWeaponEntityFromEquipmentSlot`), feet + `Balance.DeathDropHeight` as fallback.
  - Later engine drop: our copies of slots that are now empty: `RequestDeletionOnNextTick` on our copy. Vanilla drops are never changed. Troops are tracked in a `ConditionalWeakTable<Agent, …>`.
  - `OnAgentRemoved` log Postfix removed. Log (LoggingEnabled): one line per troop given copies, one per copy removed. Drops by living troops (banner pickup, ArtemCore) are ignored. A troop that drops nothing at death (it already dropped everything while alive) gets no copies.
- Save compatibility: none (the mod saves nothing).
- Test: `..\Build-AllVersions.ps1`; large field battle with every drop setting on, no crash; holstered weapons on the ground next to dead troops, disappearing after 180 s.

## TDAW v1.5.7.1

- Harmony id `TroopsDropAllWeapons` → `TroopsDropAllWeapons.Harmony` (`Core\ModInfo.cs` `HarmonyId` = `ModuleId + ".Harmony"`).
  - Why: `Bannerlord.ModuleLoader.TroopsDropAllWeapons` patches under the ModuleId; `UnpatchAll(ModInfo.HarmonyId)` in `SubModule.OnGameEnd` removed the loader's patches too, so a second save loaded in the same session got no `OnGameStart` (no settings reload) and no patches.
  - `PatchAll(typeof(SubModule).Assembly)` was already explicit: unchanged. `SubModule.cs`, `Compat\ArtemCoreCompat.cs` already use `ModInfo.HarmonyId`: unchanged.
  - No other mod in `My Mod Creation` references the old id.
- Defaults `DropBowsCrossbows`, `DropMeleeWeapons`, `DropShields` false → true (`Data\ModConfiguration.cs`, `_Module\ModConfiguration.xml`; MCM uses the same constants).
  - Hints `TDAW_z1A2b3C`, `TDAW_h7I8j9K`, `TDAW_p4Q5r6S`: `[Default: disabled]` → `[Default: enabled]` in `Core\Texts.cs`, English + 12 languages (ids unchanged). `NexusDescription.txt` defaults updated.
  - Existing MCM saves (`TroopsDropAllWeaponsSettings`) keep their stored values.
- Save compatibility: none (the mod saves nothing).
- Test: `..\Build-AllVersions.ps1`; Release build, load a save, troops drop bows/melee/shields; load another save without restarting, drops still work; delete `ModConfiguration.xml` → recreated with the new defaults.

## TDAW v1.5.7.0

- Migrated to the standard mod layout. No gameplay change; save compatibility: none (the mod saves nothing).
- csproj: `Bannerlord.BuildResourcesLite.Sdk/1.2.3.41`, `netstandard2.0`, one DLL per game version (`$(ModuleId).v$(GameVersion)`) loaded by `Bannerlord.ModuleLoader.Injector` 1.0.1.50.
  - `<Version>` 1.4.0 → 1.5.7.0. `ModuleName` → `Troops Drop All Weapons`.
  - Removed `net472;net6` targets, game `HintPath` references, `Bannerlord.BuildResources`, `Nullable`, `IsExternalInit`, `Harmony.Extensions` (unused).
  - `Bannerlord.MCM` `5.*` → `5.13.1`: the SDK copies the version text into `$mcmversion$`, `v5.*` is not a valid version.
  - Kept `Lib.Harmony` 2.4.2 and `BUTR.Harmony.Analyzer` 1.0.1.50.
- `_Module\SubModule.xml`: single `Bannerlord Module Loader` SubModule entry; Harmony first via `$harmonyversion$`; MCM optional (`DependedModuleMetadata` with `$mcmversion$`, no longer in `DependedModules`).
  - Dropped the `StoryMode` and `CustomBattle` dependencies: no code uses them.
- Files moved/split (namespace = folder, file-scoped):
  - `MissionDropWeaponsPatch.cs` (`DropWeaponPatch`) → `Patches\MissionPatch.cs` `MissionOnAgentRemovedPatch`; drop rules → `Core\DropRules.cs`.
  - `RuntimeIdAllocatorPatch.cs` → `Patches\MissionPatch.cs` `MissionGetFreeRuntimeMissionObjectIdPatch`, `MissionReturnRuntimeMissionObjectIdPatch`, `MissionRemoveSpawnedMissionObjectsPatch`; id queue → `Core\RuntimeIdPool.cs`. Method-level `[HarmonyPatch]`/`[HarmonyPrefix]` replaced by class-level attributes.
  - `MissionDiagnosticsPatch.cs` → `Patches\MissionPatch.cs` `MissionOnTickPatch` + `Diagnostics\MissionDiagnostics.cs`. Unused `_emptyRuntimeMissionObjectIds` FieldInfo removed; high-water read via `RuntimeIdPool.HighWater`.
  - `VanillaEmptyAmmoDropPatch.cs` → `Patches\AgentPatch.cs` `AgentPatch` (unused `pickedUpItemType` param removed).
  - `ArtemCoreCompatibilityPatch.cs` → `Compat\ArtemCoreCompat.cs`: `AccessTools.TypeByName("ArtemCore.ArtemCore")` + `AccessTools.Method` (public static check kept), logs found/not found. Prefix renamed `Prefix`.
  - `MCMSettings.cs` → `Data\MCMSettings.cs`.
- Literals → `Core\Balance.cs`: `RuntimeIdCap` 8191, `RuntimeIdReuseCooldownSeconds` 30, `FreedRuntimeIdQueueCapacity` 1024, `DiagnosticsIntervalSeconds` 10, `ExhaustedFreedIdThreshold` 64.
- `SubModule`: `ModSettings.Reload()` in `OnGameStart` (every game, campaign and custom battle). `PatchAll` still in `OnGameInitializationFinished`, `UnpatchAll` in `OnGameEnd`, Harmony id unchanged (`ModInfo.HarmonyId` = `TroopsDropAllWeapons`); assembly now passed explicitly to `PatchAll` (module loader).
- Settings: MCM when loaded, else `_Module\ModConfiguration.xml` (`Core\ModSettings.cs`, `Data\ModConfiguration.cs`). Sections `RangedAmmo`, `RangedWeapons`, `MeleeWeapons`, `Shields`, `Scope`, `TechnicalSettings`; keys = the old MCM property names.
  - Before: MCM `Instance == null` made every weapon class drop and disabled the vanilla empty-ammo patch; now the xml defaults apply.
  - MCM `EnableDiagnostics` ("Debug" group) replaced by `LoggingEnabled` ("Technical settings", GroupOrder 5, default false).
  - MCM Id `TroopsDropAllWeaponsSettings` kept (released).
- Logging: `Diagnostics\TdawLog.cs` → `Modules\TroopsDropAllWeapons\logs\TroopsDropAllWeapons_<date>.log`.
  - Mission counters: were `TDAW_diagnostics.log` + on-screen `InformationManager` messages; now `TdawLog.Debug` only.
  - DropItem failure: was `Debug.Print` once; now `TdawLog.Error` once.
- Texts: `Core\Texts.cs`; all `{=…}` literals moved there. Added `TDAW_Vk3qZ8w` Technical settings, `TDAW_mT6xR2j` Logging for debugging, `TDAW_H9cLp4u` its hint (English + 12 languages). Dropped the never-translated `TDAW_q1W2e3R`, `TDAW_t5Y6u7I`, `TDAW_o8P9a0S` (old diagnostics option). English xml re-indented with tabs.
- Verified against 1.5.7 source, all unchanged, no `#if`: `Mission.OnAgentRemoved(Agent, Agent, AgentState, KillingBlow)` (internal), `Mission.OnTick(float dt, …)`, `Mission.GetFreeRuntimeMissionObjectId()`, `Mission.ReturnRuntimeMissionObjectId(int id)` (private), `Mission.RemoveSpawnedMissionObjects()` (private), fields `_lastRuntimeMissionObjectIdCount`, `_spawnedItemEntitiesCreatedAtRuntime`, `Agent.DropItem(EquipmentIndex, WeaponClass)`, `Agent.RemoveEquippedWeapon`, `SandBox.Missions.MissionLogics.Arena.ArenaPracticeFightMissionController`, `SandBox.Tournaments.MissionLogics.TournamentFightMissionController`, `WeaponClass.Cartridge/Pistol/Musket`.
  - String-named targets (not compiler-checked): `OnAgentRemoved`, `ReturnRuntimeMissionObjectId`, `RemoveSpawnedMissionObjects`, the two field names, `ArtemCore.ArtemCore.DropAllWeapons(Agent)`.
- No changelog existed: created `_Module\Changelog.txt`, this file, `FEATURES.md`, `.github\copilot-instructions.md`; rewrote `NexusDescription.txt` in the template style.
- Test: `..\Build-AllVersions.ps1`; with and without MCM: battle drops per setting, Arena Only, empty quivers, ArtemCore (if available), `ModConfiguration.xml` missing/broken/partial, `logs\` file with Logging for debugging on.
