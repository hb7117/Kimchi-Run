using UnityEngine;

public class Mover : MonoBehaviour
{
    public static bool GameplaySuspended { get; set; }
    public static int DifficultyLevel => Mathf.FloorToInt(Time.timeSinceLevelLoad / 30f);
    public static float SpeedMultiplier => 1f + DifficultyLevel * 0.5f;
    // Each 30-second stage increases spawn frequency by 30% (interval is divided by 1.3, 1.6, 1.9...).
    public static float SpawnIntervalMultiplier => 1f / (1f + DifficultyLevel * 0.3f);
    private static float spawnBlockedUntil;
    public static float SpawnBlockRemaining => Mathf.Max(0f, spawnBlockedUntil - Time.timeSinceLevelLoad);

    public static void BlockSpawnsFor(float seconds)
    {
        spawnBlockedUntil = Mathf.Max(spawnBlockedUntil, Time.timeSinceLevelLoad + Mathf.Max(0f, seconds));
    }

    // Scene reload starts a fresh run, so clear static spawn/pause state left by the previous run.
    public static void ResetRunState()
    {
        GameplaySuspended = false;
        spawnBlockedUntil = 0f;
    }
    [Header("Settings")]
    public float moveSpeed;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (GameplaySuspended) return;
        transform.position += Vector3.left * moveSpeed * SpeedMultiplier * Time.deltaTime;
    }
}
