using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Settings")]
    public float minSpawnDelay;
    public float maxSpawnDelay;

    [Header("References")]
    public GameObject[] gameObjects;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Invoke(nameof(Spawn), Random.Range(minSpawnDelay, maxSpawnDelay) / 3f);
    }

    void Spawn()
    {
        GameObject randomObject = gameObjects[Random.Range(0, gameObjects.Length)];
        Vector3 spawnPosition = transform.position;
        if (randomObject.CompareTag("Hazard"))
        {
            spawnPosition.y = -3.10f;
        }
        // Keep hazards from appearing on top of food or recovery pickups.
        if (!HasPickupAtSpawnPoint(spawnPosition) &&
            !HasObstacleAtSpawnPoint(spawnPosition, randomObject))
            Instantiate(randomObject, spawnPosition, Quaternion.identity);

        // Twice the previous spawn frequency; the original interval is divided by three.
        Invoke(nameof(Spawn), Random.Range(minSpawnDelay, maxSpawnDelay) / 3f);
    }

    bool HasObstacleAtSpawnPoint(Vector3 position, GameObject objectToSpawn)
    {
        if (!objectToSpawn.CompareTag("Hazard")) return false;

        Collider2D[] nearby = Physics2D.OverlapBoxAll(position, new Vector2(1.15f, 1.15f), 0f);
        foreach (Collider2D hit in nearby)
        {
            if (hit != null && hit.transform.root.CompareTag("Hazard"))
                return true;
        }

        return false;
    }

    bool HasPickupAtSpawnPoint(Vector3 position)
    {
        Collider2D[] nearby = Physics2D.OverlapBoxAll(position, new Vector2(1.6f, 1.8f), 0f);
        foreach (Collider2D hit in nearby)
        {
            if (hit == null) continue;
            Transform root = hit.transform.root;
            if (root.GetComponent<FoodItem>() != null ||
                root.GetComponent<HealthPickup>() != null ||
                root.GetComponent<GoldBaechuPickup>() != null)
                return true;
        }

        return false;
    }
}
