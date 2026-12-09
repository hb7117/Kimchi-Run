using UnityEngine;

public class Mover : MonoBehaviour
{
    public static bool GameplaySuspended { get; set; }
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
        transform.position += Vector3.left * moveSpeed * Time.deltaTime;
    }
}
