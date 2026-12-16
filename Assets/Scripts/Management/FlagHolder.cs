using UnityEngine;
using System.Collections.Generic; // Needed for Dictionaries and Lists

// This is a Singleton that persists across scenes to hold game state.
public class FlagHolder : MonoBehaviour
{
    // The static instance that can be accessed from anywhere.
    public static FlagHolder Instance { get; private set; }

    // --- 1. ORIGINAL FLAG ---
    // This bool tracks if the *permanent* path-blocking enemy is defeated.
    public bool isSpecialEnemyDefeated = false;

    // --- 2. NEW COOLDOWN SYSTEM ---

    // This is a custom class that will let you define cooldowns
    // in the Inspector for each boss.
    [System.Serializable]
    public class BossCooldownConfig
    {
        public string bossId; // Must be a unique name, e.g., "GoblinKing"
        public float cooldownInSeconds = 3600f; // Default 1 hour
    }

    // You can drag/drop and set up all your bosses here in the Inspector.
    [Header("Boss Respawn Cooldowns")]
    public List<BossCooldownConfig> bossCooldowns = new List<BossCooldownConfig>();

    // These dictionaries are for fast lookup.
    // Maps bossId -> cooldown duration
    private Dictionary<string, float> bossCooldownMap = new Dictionary<string, float>();
    // Maps bossId -> time of defeat
    private Dictionary<string, float> bossDefeatTimestamps = new Dictionary<string, float>();


    void Awake()
    {
        // --- Singleton Pattern ---
        if (Instance == null)
        {
            Instance = this;
            if (!transform.parent) DontDestroyOnLoad(gameObject);

            // --- New: Populate the cooldown map ---
            InitializeCooldownMap();
        }
        else
        {
            // Each scene carries its own Managers prefab. Only the first survives,
            // so keep the boss timers that this later scene configures.
            Instance.AddCooldowns(bossCooldowns);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Converts the public list into a fast-lookup dictionary.
    /// </summary>
    public void CaptureTimers(out string[] ids, out float[] remaining)
    {
        ids = new string[bossDefeatTimestamps.Count];
        remaining = new float[ids.Length];
        int i = 0;
        foreach (var entry in bossDefeatTimestamps)
        {
            ids[i] = entry.Key;
            remaining[i++] = Mathf.Max(0f, bossCooldownMap[entry.Key] - (Time.realtimeSinceStartup - entry.Value));
        }
    }

    public void RestoreTimers(string[] ids, float[] remaining)
    {
        bossDefeatTimestamps.Clear();
        if (ids == null || remaining == null) return;
        for (int i = 0; i < Mathf.Min(ids.Length, remaining.Length); i++)
            if (!string.IsNullOrEmpty(ids[i]) && bossCooldownMap.TryGetValue(ids[i], out float limit) && remaining[i] > 0f)
                bossDefeatTimestamps[ids[i]] = Time.realtimeSinceStartup - limit + Mathf.Min(limit, remaining[i]);
    }

    // The Managers prefab that survives from Lantern Wood has an empty list, and a save
    // is restored before the keeps load. Track the original keeps from the start
    // with the cooldowns set in their scenes.
    private static readonly (string id, float seconds)[] DefaultCooldowns =
        { ("CrystalKnight", 120f), ("GrapeBoss", 30f), ("SpiderBoss", 120f) };

    private void AddCooldowns(List<BossCooldownConfig> configs)
    {
        if (configs == null) return;
        foreach (var config in configs)
            if (config != null && !string.IsNullOrEmpty(config.bossId) && !bossCooldownMap.ContainsKey(config.bossId))
                bossCooldownMap.Add(config.bossId, config.cooldownInSeconds);
    }

    private void InitializeCooldownMap()
    {
        bossCooldownMap.Clear();
        foreach (var config in bossCooldowns)
        {
            if (!bossCooldownMap.ContainsKey(config.bossId))
            {
                bossCooldownMap.Add(config.bossId, config.cooldownInSeconds);
            }
            else
            {
                Debug.LogWarning($"Duplicate bossId found in FlagHolder: {config.bossId}");
            }
        }
        foreach (var (id, seconds) in DefaultCooldowns)
            if (!bossCooldownMap.ContainsKey(id)) bossCooldownMap.Add(id, seconds);
    }

    // --- NEW METHODS FOR COOLDOWN SYSTEM ---

    /// <summary>
    /// Called by a FlagRaiser when its boss is destroyed.
    /// Records the time of defeat.
    /// </summary>
    public void RecordBossDefeat(string bossId)
    {
        if (bossCooldownMap.ContainsKey(bossId))
        {
            // We use realtimeSinceStartup as it's not affected by
            // Time.timeScale (pausing) and persists across scene loads.
            float defeatTime = Time.realtimeSinceStartup;
            bossDefeatTimestamps[bossId] = defeatTime;
            Debug.Log($"Recorded defeat for '{bossId}' at time {defeatTime}. Cooldown started.");
        }
        else
        {
            Debug.LogWarning($"RecordBossDefeat called with unknown bossId: {bossId}");
        }
    }

    /// <summary>
    /// Called by a BossSpawner to check if a boss is allowed to respawn.
    /// </summary>
    public bool CanBossSpawn(string bossId)
    {
        // 1. Do we even track this boss?
        if (!bossCooldownMap.ContainsKey(bossId))
        {
            Debug.LogWarning($"CanBossSpawn check for untracked bossId: {bossId}. Allowing spawn.");
            return true; // Not a tracked boss, so let it spawn.
        }

        // 2. Has this boss been defeated before?
        if (!bossDefeatTimestamps.ContainsKey(bossId))
        {
            return true; // Never been defeated, so let it spawn.
        }

        // 3. If defeated, has the cooldown expired?
        float lastDefeatTime = bossDefeatTimestamps[bossId];
        float cooldownDuration = bossCooldownMap[bossId];
        float timePassed = Time.realtimeSinceStartup - lastDefeatTime;

        if (timePassed >= cooldownDuration)
        {
            Debug.Log($"Cooldown for '{bossId}' has ended. Allowing spawn.");
            return true; // Cooldown is over.
        }
        else
        {
            // Cooldown is still active.
            float timeLeft = cooldownDuration - timePassed;
            Debug.Log($"Cooldown for '{bossId}' is still active. {timeLeft:F0}s remaining.");
            return false;
        }
    }
}
