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
        Invoke(nameof(Spawn), GetNextSpawnDelay());
    }

    void Spawn()
    {
        if (Mover.GameplaySuspended)
        {
            Invoke(nameof(Spawn), 0.25f);
            return;
        }
        if (Mover.SpawnBlockRemaining > 0f)
        {
            Invoke(nameof(Spawn), Mover.SpawnBlockRemaining);
            return;
        }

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

        // Keep the next building at least one building-width behind this one.
        float nextSpawnDelay = GetNextSpawnDelay();
        if (randomObject.GetComponent<Destroyer>() != null)
        {
            SpriteRenderer buildingRenderer = randomObject.GetComponent<SpriteRenderer>();
            Mover buildingMover = randomObject.GetComponent<Mover>();
            float buildingWidth = buildingRenderer != null ? buildingRenderer.bounds.size.x : 3.53f;
            float buildingSpeed = (buildingMover != null ? Mathf.Abs(buildingMover.moveSpeed) : 5f) * Mover.SpeedMultiplier;
            float safeBuildingDelay = buildingWidth / Mathf.Max(buildingSpeed, 0.01f) + 0.08f;
            nextSpawnDelay = Mathf.Max(nextSpawnDelay, safeBuildingDelay);
        }

        Invoke(nameof(Spawn), nextSpawnDelay);
    }

    float GetNextSpawnDelay()
    {
        float delay = Random.Range(minSpawnDelay, maxSpawnDelay) / 3f;
        return delay * Mover.SpawnIntervalMultiplier;
    }

    bool HasObstacleAtSpawnPoint(Vector3 position, GameObject objectToSpawn)
    {
        if (!objectToSpawn.CompareTag("Hazard")) return false;

        // Keep hazards apart even after their colliders begin moving toward each other.
        Collider2D[] nearby = Physics2D.OverlapBoxAll(position, new Vector2(2.6f, 2.0f), 0f);
        foreach (Collider2D hit in nearby)
        {
            if (hit != null && hit.transform.root.CompareTag("Hazard"))
                return true;
        }

        return false;
    }

    bool HasPickupAtSpawnPoint(Vector3 position)
    {
        Collider2D[] nearby = Physics2D.OverlapBoxAll(position, new Vector2(2.6f, 2.0f), 0f);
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
