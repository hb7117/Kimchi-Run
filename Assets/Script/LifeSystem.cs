using UnityEngine;
using UnityEngine.UI;

public class LifeSystem : MonoBehaviour
{
    [Header("Health")]
    public int maxLives = 5;
    public Sprite heartOn;
    public Sprite heartOff;
    public float damageCooldown = 1f;

    private int currentLives;
    private float nextDamageTime;
    private Image[] heartImages;

    void Awake()
    {
        currentLives = maxLives;
        CreateHeartUI();
        UpdateHearts();
    }

    public void TakeDamage()
    {
        if (Time.time < nextDamageTime || currentLives <= 0) return;

        nextDamageTime = Time.time + damageCooldown;
        currentLives = Mathf.Max(0, currentLives - 1);
        UpdateHearts();

        if (currentLives == 0)
        {
            Debug.Log("Game Over");
            Time.timeScale = 0f;
        }
    }

    void CreateHeartUI()
    {
        GameObject canvasObject = new GameObject("Life UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObject.AddComponent<GraphicRaycaster>();

        heartImages = new Image[maxLives];
        for (int i = 0; i < maxLives; i++)
        {
            GameObject heartObject = new GameObject("Heart " + (i + 1));
            heartObject.transform.SetParent(canvasObject.transform, false);
            Image image = heartObject.AddComponent<Image>();
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(24 + i * 42, -24);
            rect.sizeDelta = new Vector2(34, 32);
            heartImages[i] = image;
        }
    }

    void UpdateHearts()
    {
        if (heartImages == null) return;
        for (int i = 0; i < heartImages.Length; i++)
        {
            heartImages[i].sprite = i < currentLives ? heartOn : heartOff;
            heartImages[i].enabled = heartImages[i].sprite != null;
        }
    }

    void OnDestroy()
    {
        if (currentLives <= 0) Time.timeScale = 1f;
    }
}
