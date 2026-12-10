using UnityEngine;

public class Mover : MonoBehaviour
{
    public static bool GameplaySuspended { get; set; }
    public static int DifficultyLevel => Mathf.FloorToInt(Time.timeSinceLevelLoad / 30f);
    public static float SpeedMultiplier => 1f + DifficultyLevel * 0.5f;
    public static float SpawnIntervalMultiplier => Mathf.Pow(0.7f, DifficultyLevel);
    private static float spawnBlockedUntil;
    public static float SpawnBlockRemaining => Mathf.Max(0f, spawnBlockedUntil - Time.timeSinceLevelLoad);

    public static void BlockSpawnsFor(float seconds)
    {
        spawnBlockedUntil = Mathf.Max(spawnBlockedUntil, Time.timeSinceLevelLoad + Mathf.Max(0f, seconds));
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
