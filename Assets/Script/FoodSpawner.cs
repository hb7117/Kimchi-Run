using UnityEngine;

public class FoodSpawner : MonoBehaviour
{
    public GameObject[] foodPrefabs;
    public float minSpawnDelay = 3.5f;
    public float maxSpawnDelay = 4.5f;
    public float minSpawnY = -1.8f;
    public float maxSpawnY = -1.2f;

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
            GameObject food = foodPrefabs[Random.Range(0, foodPrefabs.Length)];
            Vector3 position = transform.position;
            position.y = Random.Range(minSpawnY, maxSpawnY);
            Instantiate(food, position, Quaternion.identity);
        }

        ScheduleNextSpawn();
    }
}
