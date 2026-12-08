using System.Collections;
using UnityEngine;

public class FoodSpawner : MonoBehaviour
{
    public GameObject[] foodPrefabs;
    public Sprite goldBaechuSprite;
    public float minSpawnDelay = 3.5f;
    public float maxSpawnDelay = 4.5f;
    public float minSpawnY = -2.5f;
    public float maxSpawnY = -1.9f;
    public float goldBaechuSpawnInterval = 30f;

    private int nextFoodIndex = 0;
    private static FoodSpawner instance;
    private GameObject activeGoldBaechu;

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
        StartCoroutine(GoldBaechuSpawnRoutine());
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

    IEnumerator GoldBaechuSpawnRoutine()
    {
        FoodCounter counter = FindFirstObjectByType<FoodCounter>();
        while (counter == null || !counter.GoldBaechuUnlocked)
        {
            counter = FindFirstObjectByType<FoodCounter>();
            yield return null;
        }

        // Spawn immediately when the collection requirement is met, then wait 30 seconds between spawns.
        bool firstSpawn = true;
        while (true)
        {
            if (!firstSpawn)
                yield return new WaitForSeconds(goldBaechuSpawnInterval);

            firstSpawn = false;

            if (activeGoldBaechu == null && goldBaechuSprite != null &&
                foodPrefabs != null && foodPrefabs.Length > 0)
            {
                Vector3 position = transform.position;
                position.y = Random.Range(minSpawnY, maxSpawnY);
                activeGoldBaechu = Instantiate(foodPrefabs[0], position, Quaternion.identity);

                FoodItem ordinaryFood = activeGoldBaechu.GetComponent<FoodItem>();
                if (ordinaryFood != null)
                {
                    ordinaryFood.enabled = false;
                    Destroy(ordinaryFood);
                }

                SpriteRenderer renderer = activeGoldBaechu.GetComponent<SpriteRenderer>();
                if (renderer != null)
                    renderer.sprite = goldBaechuSprite;

                GoldBaechuPickup specialPickup = activeGoldBaechu.AddComponent<GoldBaechuPickup>();
                specialPickup.Initialize(12f);
                activeGoldBaechu.name = "Gold Baechu";
            }
        }
    }
}