using System.Collections.Generic;
using UnityEngine;

// Runs a lightweight animated scene preview while the main menu pauses gameplay.
public class MainMenuPreview : MonoBehaviour
{
    private class PreviewObject
    {
        public Transform transform;
        public float speed;
    }

    private readonly List<PreviewObject> movingObjects = new List<PreviewObject>();
    private Spawner obstacleSpawner;
    private FoodSpawner foodSpawner;
    private Player player;
    private Animator playerAnimator;
    private Rigidbody2D playerBody;
    private Collider2D[] playerColliders;
    private LifeSystem lifeSystem;
    private FoodCounter foodCounter;
    private Vector3 playerOriginalPosition;
    private AnimatorUpdateMode originalAnimatorUpdateMode;
    private int originalSortingOrder;
    private bool playerScriptWasEnabled;
    private bool lifeSystemWasEnabled;
    private bool foodCounterWasEnabled;
    private bool spawnerWasEnabled;
    private bool foodSpawnerWasEnabled;
    private Vector3 playerOriginalScale;
    private Canvas[] hiddenHudCanvases;
    private bool[] hudCanvasWasEnabled;
    private float nextSpawnTime;

    public void BeginPreview()
    {
        obstacleSpawner = FindFirstObjectByType<Spawner>();
        foodSpawner = FindFirstObjectByType<FoodSpawner>();
        player = FindFirstObjectByType<Player>();

        if (obstacleSpawner != null)
        {
            spawnerWasEnabled = obstacleSpawner.enabled;
            obstacleSpawner.enabled = false;
        }

        if (foodSpawner != null)
        {
            foodSpawnerWasEnabled = foodSpawner.enabled;
            foodSpawner.enabled = false;
        }

        HideGameplayHud();

        if (player != null)
        {
            playerOriginalPosition = player.transform.position;
            playerOriginalScale = player.transform.localScale;
            player.transform.localScale = playerOriginalScale * 0.5f;
            playerScriptWasEnabled = player.enabled;
            player.enabled = false;

            playerBody = player.GetComponent<Rigidbody2D>();
            if (playerBody != null)
                playerBody.simulated = false;

            playerColliders = player.GetComponents<Collider2D>();
            foreach (Collider2D playerCollider in playerColliders)
                playerCollider.enabled = false;

            lifeSystem = player.GetComponent<LifeSystem>();
            if (lifeSystem != null)
            {
                lifeSystemWasEnabled = lifeSystem.enabled;
                lifeSystem.enabled = false;
            }

            foodCounter = player.GetComponent<FoodCounter>();
            if (foodCounter != null)
            {
                foodCounterWasEnabled = foodCounter.enabled;
                foodCounter.enabled = false;
            }

            playerAnimator = player.GetComponent<Animator>();
            if (playerAnimator != null)
            {
                originalAnimatorUpdateMode = playerAnimator.updateMode;
                playerAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                playerAnimator.speed = 1f;
            }

            SpriteRenderer sprite = player.GetComponent<SpriteRenderer>();
            if (sprite != null)
            {
                originalSortingOrder = sprite.sortingOrder;
                sprite.sortingOrder = 40;
            }

            // Keep the runner visibly sprinting just above the title logo.
            player.transform.position = new Vector3(0f, 2.75f, playerOriginalPosition.z);
        }

        nextSpawnTime = Time.unscaledTime + 0.35f;
    }

    void Update()
    {
        if (Time.unscaledTime >= nextSpawnTime)
        {
            SpawnPreviewObject();
            nextSpawnTime = Time.unscaledTime + Random.Range(1.35f, 2.15f);
        }

        float delta = Time.unscaledDeltaTime;
        for (int i = movingObjects.Count - 1; i >= 0; i--)
        {
            PreviewObject item = movingObjects[i];
            if (item.transform == null)
            {
                movingObjects.RemoveAt(i);
                continue;
            }

            item.transform.position += Vector3.left * item.speed * delta;
            if (item.transform.position.x < -14f)
            {
                Destroy(item.transform.gameObject);
                movingObjects.RemoveAt(i);
            }
        }
    }


    void HideGameplayHud()
    {
        hiddenHudCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        hudCanvasWasEnabled = new bool[hiddenHudCanvases.Length];

        for (int i = 0; i < hiddenHudCanvases.Length; i++)
        {
            Canvas canvas = hiddenHudCanvases[i];
            hudCanvasWasEnabled[i] = canvas.enabled;
            if (canvas.name == "Life UI" || canvas.name == "Food Counter UI")
                canvas.enabled = false;
        }
    }

    void RestoreGameplayHud()
    {
        if (hiddenHudCanvases == null || hudCanvasWasEnabled == null) return;

        for (int i = 0; i < hiddenHudCanvases.Length; i++)
        {
            if (hiddenHudCanvases[i] != null)
                hiddenHudCanvases[i].enabled = hudCanvasWasEnabled[i];
        }
    }

    void SpawnPreviewObject()
    {
        if (obstacleSpawner == null || obstacleSpawner.gameObjects == null ||
            obstacleSpawner.gameObjects.Length == 0)
            return;

        List<GameObject> buildings = new List<GameObject>();
        List<GameObject> hazards = new List<GameObject>();

        foreach (GameObject prefab in obstacleSpawner.gameObjects)
        {
            if (prefab == null) continue;
            if (prefab.CompareTag("Hazard")) hazards.Add(prefab);
            else buildings.Add(prefab);
        }

        bool spawnHazard = hazards.Count > 0 && (buildings.Count == 0 || Random.value < 0.28f);
        List<GameObject> choices = spawnHazard ? hazards : buildings;
        if (choices.Count == 0) return;

        GameObject selected = choices[Random.Range(0, choices.Count)];
        Vector3 position = obstacleSpawner.transform.position;
        float speed = 2.5f;

        if (spawnHazard)
        {
            position.y = -3.10f;
            speed = 3.1f;
        }
        else
        {
            position.y = -3.58f;
        }

        GameObject spawned = Instantiate(selected, position, Quaternion.identity);
        Mover mover = spawned.GetComponent<Mover>();
        if (mover != null) mover.enabled = false;

        ObstacleAnimation obstacleAnimation = spawned.GetComponent<ObstacleAnimation>();
        if (obstacleAnimation != null) obstacleAnimation.enabled = false;

        DeliveryExhaust exhaust = spawned.GetComponent<DeliveryExhaust>();
        if (exhaust != null) exhaust.enabled = false;

        Collider2D obstacleCollider = spawned.GetComponent<Collider2D>();
        if (obstacleCollider != null) obstacleCollider.enabled = false;

        movingObjects.Add(new PreviewObject { transform = spawned.transform, speed = speed });
    }

    public void EndPreview()
    {
        foreach (PreviewObject item in movingObjects)
        {
            if (item.transform != null)
                Destroy(item.transform.gameObject);
        }
        movingObjects.Clear();

        if (player != null)
        {
            player.transform.position = playerOriginalPosition;
            player.transform.localScale = playerOriginalScale;

            if (playerAnimator != null)
                playerAnimator.updateMode = originalAnimatorUpdateMode;

            SpriteRenderer sprite = player.GetComponent<SpriteRenderer>();
            if (sprite != null)
                sprite.sortingOrder = originalSortingOrder;

            if (playerBody != null)
                playerBody.simulated = true;

            if (playerColliders != null)
            {
                foreach (Collider2D playerCollider in playerColliders)
                    if (playerCollider != null) playerCollider.enabled = true;
            }

            if (lifeSystem != null) lifeSystem.enabled = lifeSystemWasEnabled;
            if (foodCounter != null) foodCounter.enabled = foodCounterWasEnabled;
            player.enabled = playerScriptWasEnabled;
        }

        RestoreGameplayHud();

        if (obstacleSpawner != null) obstacleSpawner.enabled = spawnerWasEnabled;
        if (foodSpawner != null) foodSpawner.enabled = foodSpawnerWasEnabled;
    }
}
