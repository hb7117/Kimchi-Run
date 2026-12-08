using UnityEngine;

public class FoodSpawner : MonoBehaviour
{
    public GameObject[] foodPrefabs;
    public float minSpawnDelay = 3.5f;
    public float maxSpawnDelay = 4.5f;
    public float minSpawnY = -2.25f;
    public float maxSpawnY = -1.65f;

    private int nextFoodIndex = 0;

    void Start()
    {
        ScheduleNextSpawn();
    }

    void ScheduleNextSpawn()
    {
        Invoke(nameof(SpawnFood), Random.Range(minSpawnDelay, maxSpawnDelay));
    }

    void SpawnFood()
    {
        if (foodPrefabs != null && foodPrefabs.Length > 0)
        {
            // Cycle through all three foods so each type appears regularly.
            GameObject foodPrefab = foodPrefabs[nextFoodIndex % foodPrefabs.Length];
            nextFoodIndex++;

            Vector3 position = transform.position;
            position.y = Random.Range(minSpawnY, maxSpawnY);
            Instantiate(foodPrefab, position, Quaternion.identity);
        }

        ScheduleNextSpawn();
    }
}