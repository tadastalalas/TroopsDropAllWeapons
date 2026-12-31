using System;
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

            MatrixFrame frame = GetSpawnFrame(mission, agent, slot, primaryWeapon.IsShield, spawned, out string place);
            SpawnedItemEntity? copy = DropRules.SpawnDeathDrop(mission, weapon, frame);
            if (copy == null) continue;

            copies.BySlot[(int)slot] = copy;
            spawned++;
            // up: 1 or -1 = the weapon starts upright, 0 = it starts flat. height: above the troop's position.
            log?.Append(' ').Append(slot).Append('=').Append(weapon.Item?.StringId).Append(" (").Append(place)
                .Append(FormattableString.Invariant($", up={frame.rotation.u.z:F2}, height={frame.origin.z - agent.Position.z:F2})"));
        }

        if (log != null && spawned > 0) TdawLog.Debug($"Death drop agent={agent.Index}: copied{log}");
    }

    // Starts where the weapon hangs on the body, like the engine's drops; otherwise next to the feet. Everything but shields
    // is laid flat: our copies get no push from the engine, so a steep one could stay standing. Why: Docs\WeaponDrops.md.
    private static MatrixFrame GetSpawnFrame(Mission mission, Agent agent, EquipmentIndex slot, bool isShield, int dropIndex, out string place)
    {
        Vec3 feet = agent.Position;
        if (TryGetFrameOnBody(agent, slot, out MatrixFrame frame))
        {
            place = "from body";
            if (isShield) return frame;

            frame.rotation = GetFlatRotation(mission, agent);
            // A flat weapon this low would start inside the ground.
            frame.origin.z = Math.Max(frame.origin.z, feet.z + Balance.DeathDropHeight);
            return frame;
        }

        place = "at feet";
        frame = MatrixFrame.Identity;
        if (!isShield) frame.rotation = GetFlatRotation(mission, agent);
        frame.origin = feet + frame.rotation.s * (Balance.DeathDropSpacing * dropIndex) + Vec3.Up * Balance.DeathDropHeight;
        return frame;
    }

    private static bool TryGetFrameOnBody(Agent agent, EquipmentIndex slot, out MatrixFrame frame)
    {
        frame = MatrixFrame.Identity;
        WeakGameEntity onBody = agent.GetWeaponEntityFromEquipmentSlot(slot);
        if (!onBody.IsValid) return false;

        frame = onBody.GetGlobalFrame();
        // Written so that an invalid (NaN) position is refused too.
        if (!(frame.origin.Distance(agent.Position) <= Balance.MaxOnBodyDistance)) return false;

        if (!frame.rotation.IsOrthonormal()) frame.rotation.Orthonormalize();
        return true;
    }

    // Weapon models stand along their up axis: without a rotation they start with the tip to the sky and can stay so.
    // Here that axis points where the troop faced, along the slope of the terrain.
    private static Mat3 GetFlatRotation(Mission mission, Agent agent)
    {
        Vec3 normal = mission.Scene.GetNormalAt(agent.Position.AsVec2);
        if (!(normal.z > 0f)) normal = Vec3.Up;
        normal.Normalize();

        Vec3 facing = agent.GetMovementDirection().ToVec3();
        Vec3 along = facing - normal * Vec3.DotProduct(facing, normal);
        along.Normalize();
        Vec3 side = Vec3.CrossProduct(normal, along);
        return new Mat3(in side, in normal, in along);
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