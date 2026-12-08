using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class LifeSystem : MonoBehaviour
{
    [Header("Health")]
    public int maxLives = 5;
    public Sprite heartOn;
    public Sprite heartOff;
    public float damageCooldown = 1f;

    [Header("Death")]
    public float deathBounceForce = 5f;
    public float pauseAfterLanding = 0.15f;

    private int currentLives;
    private float nextDamageTime;
    private Image[] heartImages;
    private bool isDead;
    private bool hasLandedAfterDeath;
    private Rigidbody2D playerBody;
    private Collider2D playerCollider;
    private SpriteRenderer playerRenderer;

    void Awake()
    {
        currentLives = maxLives;
        playerBody = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        playerRenderer = GetComponent<SpriteRenderer>();
        CreateHeartUI();
        UpdateHearts();
    }

    public bool TakeDamage()
    {
        if (isDead || Time.time < nextDamageTime || currentLives <= 0) return false;

        nextDamageTime = Time.time + damageCooldown;
        currentLives = Mathf.Max(0, currentLives - 1);
        UpdateHearts();

        if (currentLives == 0)
        {
            isDead = true;
            ShowGameOver(); // Show immediately when the final heart is lost.
            StartCoroutine(DeathSequence());
        }

        return true;
    }

    IEnumerator DeathSequence()
    {
        Player player = GetComponent<Player>();
        if (player != null) player.enabled = false;

        if (playerBody != null)
        {
            playerBody.simulated = true;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.AddForce(Vector2.up * deathBounceForce, ForceMode2D.Impulse);
        }

        // Wait for the upward bounce and the first landing on the floor.
        float elapsed = 0f;
        while (!hasLandedAfterDeath && elapsed < 3f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (hasLandedAfterDeath)
            yield return new WaitForSeconds(pauseAfterLanding);

        // Only after the floor impact, disable collision so the character falls away.
        if (playerCollider != null) playerCollider.enabled = false;

        elapsed = 0f;
        while (transform.position.y > -7f && elapsed < 3f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (playerRenderer != null) playerRenderer.enabled = false;
        if (playerBody != null) playerBody.simulated = false;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead && collision.gameObject.name == "Platform")
            hasLandedAfterDeath = true;
    }

    void ShowGameOver()
    {
        GameObject canvasObject = new GameObject("Game Over Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObject.AddComponent<GraphicRaycaster>();

        // Ensure the Restart button can receive clicks even if the scene has no EventSystem.
        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject panel = new GameObject("Game Over Panel");
        panel.transform.SetParent(canvasObject.transform, false);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.78f);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        CreateText(panel.transform, "GAME OVER", font, 86,
            new Vector2(0.5f, 0.58f), new Vector2(800, 140));

        GameObject buttonObject = new GameObject("Restart Button");
        buttonObject.transform.SetParent(panel.transform, false);
        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(0.85f, 0.2f, 0.12f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.38f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.38f);
        buttonRect.sizeDelta = new Vector2(360, 100);
        buttonRect.anchoredPosition = Vector2.zero;
        CreateText(buttonObject.transform, "RESTART", font, 42,
            new Vector2(0.5f, 0.5f), new Vector2(340, 90));
        button.onClick.AddListener(RestartGame);
    }

    void CreateText(Transform parent, string value, Font font, int fontSize,
        Vector2 anchor, Vector2 size)
    {
        GameObject textObject = new GameObject(value + " Text");
        textObject.transform.SetParent(parent, false);
        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
}
