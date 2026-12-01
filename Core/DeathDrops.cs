using System.Runtime.CompilerServices;
using System.Text;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TroopsDropAllWeapons.Diagnostics;

namespace TroopsDropAllWeapons.Core;

// The engine drops some slots of a dying troop; each drop raises Mission.OnItemDrop after the slot was emptied.
// On the first drop this mod copies the other slots its settings allow. If the engine drops one of those slots
// later, our copy is removed, so no weapon lies on the ground twice. The engine's own drops are never changed.
internal static class DeathDrops
{
    private sealed class Copies
    {
        internal readonly SpawnedItemEntity?[] BySlot = new SpawnedItemEntity?[(int)EquipmentIndex.ExtraWeaponSlot];
    }

    // Keyed by the troop object, not its index: indexes can be reused by later troops.
    private static readonly ConditionalWeakTable<Agent, Copies> HandledAgents = new();

    internal static void OnItemDrop(Agent agent, SpawnedItemEntity droppedItem)
    {
        Mission? mission = Mission.Current;
        if (GameNetwork.IsClientOrReplay || mission == null || agent == null || !agent.IsHuman) return;
        // Living troops drop on their own (banner pickup, ArtemCore animations): not ours.
        if (agent.IsActive() && agent.Health > 0f) return;
        if (DropRules.IsBlockedByArenaOnly(mission)) return;

        if (HandledAgents.TryGetValue(agent, out Copies? copies))
        {
            RemoveCopiesOfDroppedSlots(agent, copies);
            return;
        }

        copies = new Copies();
        HandledAgents.Add(agent, copies);
        SpawnCopies(mission, agent, copies);
    }

    private static void SpawnCopies(Mission mission, Agent agent, Copies copies)
    {
        StringBuilder? log = ModSettings.LoggingEnabled ? new StringBuilder() : null;
        int spawned = 0;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.ExtraWeaponSlot; slot++)
        {
            MissionWeapon weapon = agent.Equipment[slot];
            if (weapon.IsEmpty) continue;

            WeaponComponentData? primaryWeapon = weapon.Item?.PrimaryWeapon;
            if (primaryWeapon == null) continue;
            if (!DropRules.ShouldDrop(primaryWeapon.WeaponClass)) continue;
            if (DropRules.IsSkippedEmptyAmmo(primaryWeapon, weapon)) continue;
            if (DropRules.IsBurningAreaWeapon(primaryWeapon)) continue;

            SpawnedItemEntity? copy = DropRules.SpawnDeathDrop(mission, weapon, GetSpawnFrame(agent, slot, spawned));
            if (copy == null) continue;

            copies.BySlot[(int)slot] = copy;
            spawned++;
            log?.Append(' ').Append(slot).Append('=').Append(weapon.Item?.StringId);
        }

        if (log != null && spawned > 0) TdawLog.Debug($"Death drop agent={agent.Index}: copied{log}");
    }

    // Where the weapon hangs on the body, like the engine's drops; next to the feet if the body has no mesh for the slot.
    private static MatrixFrame GetSpawnFrame(Agent agent, EquipmentIndex slot, int dropIndex)
    {
        //WeakGameEntity onBody = agent.GetWeaponEntityFromEquipmentSlot(slot);
        //if (onBody.IsValid) return onBody.GetGlobalFrame();

        MatrixFrame frame = MatrixFrame.Identity;
        frame.origin = agent.Position + new Vec3(Balance.DeathDropSpacing * dropIndex, 0f, Balance.DeathDropHeight);
        return frame;
    }

    // The engine empties a slot when it drops it: a copied slot that is empty now was dropped by the engine.
    private static void RemoveCopiesOfDroppedSlots(Agent agent, Copies copies)
    {
        for (int i = 0; i < copies.BySlot.Length; i++)
        {
            SpawnedItemEntity? copy = copies.BySlot[i];
            if (copy == null || !agent.Equipment[(EquipmentIndex)i].IsEmpty) continue;

            copies.BySlot[i] = null;
            copy.RequestDeletionOnNextTick();
            if (ModSettings.LoggingEnabled)
                TdawLog.Debug($"Death drop agent={agent.Index}: the game dropped {(EquipmentIndex)i} too, our copy removed");
        }
    }
}