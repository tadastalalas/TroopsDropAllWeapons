namespace TroopsDropAllWeapons.Core;

// Gameplay numbers (not player settings). Values = the mod's released behavior.
internal static class Balance
{
    // Highest runtime mission object id the engine hands out (vanilla Mission.GetFreeRuntimeMissionObjectId). Never change.
    internal const int RuntimeIdCap = 8191;

    // A freed runtime id is reused only after this many seconds, unless no new id is left below RuntimeIdCap.
    internal const float RuntimeIdReuseCooldownSeconds = 30f;

    // Starting capacity of the freed runtime id queue.
    internal const int FreedRuntimeIdQueueCapacity = 1024;

    // While "Logging for debugging" is on, the mission counters are written to the log this often.
    internal const float DiagnosticsIntervalSeconds = 10f;

    // Runtime ids at RuntimeIdCap and fewer freed ids than this: the log reports the id pool as exhausted.
    internal const int ExhaustedFreedIdThreshold = 64;
    
    // Gap between weapons spawned for one dead troop, so their physics bodies do not start inside each other.
    internal const float DeathDropSpacing = 0.3f;

    // Lowest start of a death-drop weapon above the troop's position, and its height if it has no usable place on the body.
    // Shields that hang lower on the body start where they hang.
    internal const float DeathDropHeight = 0.5f;

    // A weapon on the body farther than this from the troop's position has no usable place (a rider's weapons are well inside).
    internal const float MaxOnBodyDistance = 4f;
}
