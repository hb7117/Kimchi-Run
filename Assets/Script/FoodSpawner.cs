using UnityEngine;

public class FoodSpawner : MonoBehaviour
{
    public GameObject[] foodPrefabs;
    public float minSpawnDelay = 3.5f;
    public float maxSpawnDelay = 4.5f;
    public float minSpawnY = -2.5f;
    public float maxSpawnY = -1.9f;

    private int nextFoodIndex = 0;
    private static FoodSpawner instance;

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static GameObject GetFoodPrefab(FoodItem.FoodType type)
    {
        if (instance == null || instance.foodPrefabs == null) return null;
        int index = (int)type;
        if (index < 0 || index >= instance.foodPrefabs.Length) return null;
        return instance.foodPrefabs[index];
    }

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
            GameObject foodPrefab = foodPrefabs[nextFoodIndex % foodPrefabs.Length];
            nextFoodIndex++;

            Vector3 position = transform.position;
            position.y = Random.Range(minSpawnY, maxSpawnY);
            Instantiate(foodPrefab, position, Quaternion.identity);
        }

        ScheduleNextSpawn();
    }
}