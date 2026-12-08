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

    public static GameObject SpawnHealthPickup(Sprite healthSprite, LifeSystem owner)
    {
        if (instance == null || instance.foodPrefabs == null || instance.foodPrefabs.Length == 0 || healthSprite == null)
            return null;

        // Reuse the exact food prefab so size, collider and horizontal movement match normal food.
        Vector3 position = instance.transform.position;
        position.y = Random.Range(instance.minSpawnY, instance.maxSpawnY);
        GameObject pickup = Instantiate(instance.foodPrefabs[0], position, Quaternion.identity);

        FoodItem foodItem = pickup.GetComponent<FoodItem>();
        if (foodItem != null)
        {
            foodItem.enabled = false;
            Destroy(foodItem);
        }

        SpriteRenderer renderer = pickup.GetComponent<SpriteRenderer>();
        if (renderer != null)
            renderer.sprite = healthSprite;

        HealthPickup healthPickup = pickup.AddComponent<HealthPickup>();
        healthPickup.Initialize(owner);
        pickup.name = "Health Pickup";
        return pickup;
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