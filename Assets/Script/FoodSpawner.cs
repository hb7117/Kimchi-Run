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
    private bool bossBattleActive;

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

        if (Mover.GameplaySuspended || Mover.SpawnBlockRemaining > 0f) return null;

        Vector3 position = instance.transform.position;
        bool clearPositionFound = false;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            position.y = Random.Range(instance.minSpawnY, instance.maxSpawnY);
            if (!instance.HasHazardOrPickupAtSpawnPoint(position))
            {
                clearPositionFound = true;
                break;
            }
        }

        if (!clearPositionFound) return null;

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

    public static void SetBossBattleActive(bool active)
    {
        if (instance == null) return;
        instance.bossBattleActive = active;
        if (active)
            instance.CancelInvoke(nameof(SpawnFood));
        else
            instance.ScheduleNextSpawn();
    }

    void ScheduleNextSpawn()
    {
        if (bossBattleActive) return;
        CancelInvoke(nameof(SpawnFood));
        float delay = Random.Range(minSpawnDelay, maxSpawnDelay) * Mover.SpawnIntervalMultiplier;
        delay = Mathf.Max(delay, Mover.SpawnBlockRemaining);
        Invoke(nameof(SpawnFood), delay);
    }

    void SpawnFood()
    {
        if (bossBattleActive || Mover.GameplaySuspended)
        {
            if (!bossBattleActive) ScheduleNextSpawn();
            return;
        }
        if (Mover.SpawnBlockRemaining > 0f)
        {
            ScheduleNextSpawn();
            return;
        }
        if (foodPrefabs != null && foodPrefabs.Length > 0)
        {
            GameObject foodPrefab = foodPrefabs[nextFoodIndex % foodPrefabs.Length];
            nextFoodIndex++;

            Vector3 position = transform.position;
            bool clearPositionFound = false;

            // Try several heights so food never spawns inside a hazard.
            for (int attempt = 0; attempt < 12; attempt++)
            {
                position.y = Random.Range(minSpawnY, maxSpawnY);
                if (!HasHazardOrPickupAtSpawnPoint(position))
                {
                    clearPositionFound = true;
                    break;
                }
            }

            if (clearPositionFound)
                Instantiate(foodPrefab, position, Quaternion.identity);
        }

        ScheduleNextSpawn();
    }

    bool HasHazardOrPickupAtSpawnPoint(Vector3 position)
    {
        // Keep every food/recovery pickup separated from hazards and from other pickups.
        Collider2D[] nearby = Physics2D.OverlapBoxAll(position, new Vector2(2.2f, 1.9f), 0f);
        foreach (Collider2D hit in nearby)
        {
            if (hit == null) continue;
            Transform root = hit.transform.root;
            if (root.CompareTag("Hazard") ||
                root.GetComponent<FoodItem>() != null ||
                root.GetComponent<HealthPickup>() != null ||
                root.GetComponent<GoldBaechuPickup>() != null)
                return true;
        }

        return false;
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
            while (bossBattleActive || Mover.GameplaySuspended || Mover.SpawnBlockRemaining > 0f)
                yield return null;

            if (!firstSpawn)
                yield return new WaitForSeconds(goldBaechuSpawnInterval);

            firstSpawn = false;

            if (activeGoldBaechu == null && goldBaechuSprite != null &&
                foodPrefabs != null && foodPrefabs.Length > 0)
            {
                Vector3 position = transform.position;
                bool clearPositionFound = false;

                for (int attempt = 0; attempt < 12; attempt++)
                {
                    position.y = Random.Range(minSpawnY, maxSpawnY);
                    if (!HasHazardOrPickupAtSpawnPoint(position))
                    {
                        clearPositionFound = true;
                        break;
                    }
                }

                if (!clearPositionFound)
                    continue;

                if (Mover.GameplaySuspended || Mover.SpawnBlockRemaining > 0f)
                    continue;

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