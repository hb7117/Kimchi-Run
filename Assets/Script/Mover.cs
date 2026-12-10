using UnityEngine;

public class Mover : MonoBehaviour
{
    public static bool GameplaySuspended { get; set; }
    public static bool IsSpeedUpActive => Time.timeSinceLevelLoad >= 30f;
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
        float speedMultiplier = IsSpeedUpActive ? 1.5f : 1f;
        transform.position += Vector3.left * moveSpeed * speedMultiplier * Time.deltaTime;
    }
}
