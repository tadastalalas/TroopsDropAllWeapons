using TroopsDropAllWeapons.Core;
using TroopsDropAllWeapons.Data;

namespace TroopsDropAllWeapons.Mcm;

// Created by McmBridge.Load. Reads the live values, players change them in the middle of a game.
internal sealed class McmSettingsReader : McmBridge
{
    internal override bool HasSettings() => MCMSettings.Instance != null;

    internal override bool DropArrowsBolts() => MCMSettings.Instance?.DropArrowsBolts ?? ModConfiguration.DropArrowsBoltsDefault;

    internal override bool DropThrowingWeapons() => MCMSettings.Instance?.DropThrowingWeapons ?? ModConfiguration.DropThrowingWeaponsDefault;

    internal override bool DoNotDropEmptyAmmo() => MCMSettings.Instance?.DoNotDropEmptyAmmo ?? ModConfiguration.DoNotDropEmptyAmmoDefault;

    internal override bool ApplyEmptyAmmoCheckToVanilla() => MCMSettings.Instance?.ApplyEmptyAmmoCheckToVanilla ?? ModConfiguration.ApplyEmptyAmmoCheckToVanillaDefault;

    internal override bool DropBowsCrossbows() => MCMSettings.Instance?.DropBowsCrossbows ?? ModConfiguration.DropBowsCrossbowsDefault;

    internal override bool DropMeleeWeapons() => MCMSettings.Instance?.DropMeleeWeapons ?? ModConfiguration.DropMeleeWeaponsDefault;

    internal override bool DropShields() => MCMSettings.Instance?.DropShields ?? ModConfiguration.DropShieldsDefault;

    internal override bool ArenaOnly() => MCMSettings.Instance?.ArenaOnly ?? ModConfiguration.ArenaOnlyDefault;

    internal override bool LoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;
}
