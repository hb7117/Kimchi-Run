using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FoodCounter : MonoBehaviour
{
    public Sprite baechuSprite;
    public Sprite garlicSprite;
    public Sprite gochuSprite;
    public Sprite goldBaechuSprite;

    private int baechuCount;
    private int garlicCount;
    private int gochuCount;
    private bool bossEventTriggered;

    // Cumulative collected totals unlock the special golden baechu.
    private int totalBaechuCollected;
    private int totalGarlicCollected;
    private int totalGochuCollected;
    public bool GoldBaechuUnlocked =>
        totalBaechuCollected >= 3 && totalGarlicCollected >= 3 && totalGochuCollected >= 3;

    private Text[] countTexts;
    private Text comboText;
    private int comboCount;
    private float comboResetTime;
    private const float ComboWindow = 0.35f;

    void Awake()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu")
        {
            CreateUI();
            UpdateUI();
            if (GetComponent<KimchiBossEvent>() == null)
                gameObject.AddComponent<KimchiBossEvent>();
        }
    }

    void Update()
    {
        if (comboCount > 0 && Time.time >= comboResetTime)
        {
            comboCount = 0;
            if (comboText != null) comboText.gameObject.SetActive(false);
        }

        // Keep the combo label just above the player's head as the player moves and jumps.
        if (comboText != null && comboText.gameObject.activeSelf)
        {
            Camera followCamera = Camera.main;
            if (followCamera != null)
            {
                SpriteRenderer playerSprite = GetComponent<SpriteRenderer>();
                float headY = playerSprite != null
                    ? playerSprite.bounds.max.y + 0.55f
                    : transform.position.y + 1.6f;
                Vector3 screenPosition = followCamera.WorldToScreenPoint(
                    new Vector3(transform.position.x, headY, transform.position.z));
                if (screenPosition.z > 0f)
                    comboText.rectTransform.position = screenPosition;
            }
        }
    }

    void RegisterCombo()
    {
        if (Time.time > comboResetTime) comboCount = 0;
        comboCount++;
        comboResetTime = Time.time + ComboWindow;

        if (comboText == null) return;
        if (comboCount < 2)
        {
            comboText.gameObject.SetActive(false);
            return;
        }

        comboText.gameObject.SetActive(true);
        comboText.text = "COMBO x" + comboCount + "!";
        comboText.rectTransform.localScale = Vector3.one * 1.2f;
        CancelInvoke(nameof(ResetComboTextScale));
        Invoke(nameof(ResetComboTextScale), 0.08f);
    }

    void ResetComboTextScale()
    {
        if (comboText != null) comboText.rectTransform.localScale = Vector3.one;
    }

    public void Collect(FoodItem.FoodType type)
    {
        RegisterCombo();
        switch (type)
        {
            case FoodItem.FoodType.Baechu:
                baechuCount++;
                totalBaechuCollected++;
                break;
            case FoodItem.FoodType.Garlic:
                garlicCount++;
                totalGarlicCollected++;
                break;
            case FoodItem.FoodType.Gochu:
                gochuCount++;
                totalGochuCollected++;
                break;
        }

        UpdateUI();

        // Every batch of 10 carried ingredients starts another boss encounter.
        // FinishBattle resets the carried counts and this flag, so the cycle repeats indefinitely.
        const int ingredientsPerBossBattle = 10;
        if (!bossEventTriggered && !KimchiBossEvent.IsBattleActive &&
            baechuCount + garlicCount + gochuCount >= ingredientsPerBossBattle)
        {
            KimchiBossEvent bossEvent = GetComponent<KimchiBossEvent>();
            if (bossEvent != null)
            {
                bossEventTriggered = true;
                bossEvent.BeginBossBattle(this);
            }
        }
    }

    public void ResetAfterBossBattle()
    {
        baechuCount = 0;
        garlicCount = 0;
        gochuCount = 0;
        bossEventTriggered = false;
        UpdateUI();
    }

    public void DropRandomItem()
    {
        List<FoodItem.FoodType> availableTypes = new List<FoodItem.FoodType>();
        if (baechuCount > 0) availableTypes.Add(FoodItem.FoodType.Baechu);
        if (garlicCount > 0) availableTypes.Add(FoodItem.FoodType.Garlic);
        if (gochuCount > 0) availableTypes.Add(FoodItem.FoodType.Gochu);

        if (availableTypes.Count == 0) return;

        FoodItem.FoodType droppedType = availableTypes[Random.Range(0, availableTypes.Count)];
        GameObject prefab = FoodSpawner.GetFoodPrefab(droppedType);
        if (prefab == null) return;

        switch (droppedType)
        {
            case FoodItem.FoodType.Baechu: baechuCount--; break;
            case FoodItem.FoodType.Garlic: garlicCount--; break;
            case FoodItem.FoodType.Gochu: gochuCount--; break;
        }
        UpdateUI();

        Vector3 dropPosition = transform.position + new Vector3(-0.9f, 0.45f, 0f);
        GameObject droppedItem = Instantiate(prefab, dropPosition, Quaternion.identity);
        FoodItem droppedFood = droppedItem.GetComponent<FoodItem>();
        if (droppedFood != null)
            droppedFood.SetCollectDelay(2f);
        StartCoroutine(DropAnimation(droppedItem));
    }

    IEnumerator DropAnimation(GameObject droppedItem)
    {
        if (droppedItem == null) yield break;

        Transform item = droppedItem.transform;
        Vector3 start = item.position;
        Vector3 startScale = item.localScale;
        Vector3 end = start + new Vector3(1.8f, 1.35f, 0f);
        SpriteRenderer sprite = droppedItem.GetComponentInChildren<SpriteRenderer>();
        Color startColor = sprite != null ? sprite.color : Color.white;
        float duration = 0.65f;
        float elapsed = 0f;

        while (elapsed < duration && droppedItem != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 position = Vector3.Lerp(start, end, t);
            position.y += Mathf.Sin(t * Mathf.PI) * 0.65f;
            item.position = position;
            item.Rotate(0f, 0f, -720f * Time.deltaTime);

            float dissolve = Mathf.Clamp01((t - 0.45f) / 0.55f);
            item.localScale = startScale * Mathf.Lerp(1f, 0.05f, dissolve);

            if (sprite != null)
            {
                Color color = startColor;
                color.a = Mathf.Lerp(1f, 0f, dissolve);
                sprite.color = color;
            }

            yield return null;
        }

        if (droppedItem != null)
            Destroy(droppedItem);
    }

    void CreateUI()
    {
        GameObject canvasObject = new GameObject("Food Counter UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject comboObject = new GameObject("Combo Display");
        comboObject.transform.SetParent(canvasObject.transform, false);
        comboText = comboObject.AddComponent<Text>();
        comboText.font = LifeSystem.UIFont != null ? LifeSystem.UIFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        comboText.fontSize = 54;
        comboText.fontStyle = FontStyle.Bold;
        comboText.alignment = TextAnchor.MiddleCenter;
        comboText.color = new Color(1f, 0.88f, 0.22f, 1f);
        comboText.text = "";
        RectTransform comboRect = comboText.rectTransform;
        // The combo follows the player in world space instead of staying near the top of the screen.
        comboRect.anchorMin = new Vector2(0.5f, 0.5f);
        comboRect.anchorMax = new Vector2(0.5f, 0.5f);
        comboRect.pivot = new Vector2(0.5f, 0.5f);
        comboRect.sizeDelta = new Vector2(500f, 90f);
        comboRect.anchoredPosition = Vector2.zero;
        Outline comboOutline = comboObject.AddComponent<Outline>();
        comboOutline.effectColor = new Color(0.12f, 0.06f, 0f, 0.95f);
        comboOutline.effectDistance = new Vector2(3f, -3f);
        comboObject.AddComponent<Shadow>().effectDistance = new Vector2(4f, -4f);
        comboObject.SetActive(false);

        Sprite[] sprites = { baechuSprite, garlicSprite, gochuSprite };
        string[] labels = { "BAECHU", "GARLIC", "GOCHU" };
        countTexts = new Text[3];
        Font counterFont = LifeSystem.UIFont != null ? LifeSystem.UIFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        for (int i = 0; i < 3; i++)
        {
            GameObject row = new GameObject(labels[i] + " Counter");
            row.transform.SetParent(canvasObject.transform, false);
            Image background = row.AddComponent<Image>();
            background.color = new Color(0.04f, 0.07f, 0.08f, 0.82f);

            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(1, 1);
            rowRect.anchorMax = new Vector2(1, 1);
            rowRect.pivot = new Vector2(1, 1);
            rowRect.anchoredPosition = new Vector2(-24, -24 - i * 60);
            rowRect.sizeDelta = new Vector2(220, 52);

            GameObject iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(row.transform, false);
            Image icon = iconObject.AddComponent<Image>();
            icon.sprite = sprites[i];
            icon.preserveAspect = true;
            icon.color = Color.white;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0, 0.5f);
            iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f);
            iconRect.anchoredPosition = new Vector2(6, 0);
            iconRect.sizeDelta = new Vector2(42, 42);

            GameObject textObject = new GameObject("Count");
            textObject.transform.SetParent(row.transform, false);
            Text countText = textObject.AddComponent<Text>();
            countText.font = counterFont;
            countText.fontSize = 26;
            countText.fontStyle = FontStyle.Bold;
            countText.alignment = TextAnchor.MiddleLeft;
            countText.color = Color.white;
            countText.text = labels[i] + "  x0";
            countTexts[i] = countText;

            RectTransform textRect = countText.rectTransform;
            textRect.anchorMin = new Vector2(0, 0);
            textRect.anchorMax = new Vector2(1, 1);
            textRect.offsetMin = new Vector2(56, 0);
            textRect.offsetMax = new Vector2(-6, 0);
        }
    }

    void UpdateUI()
    {
        if (countTexts == null || countTexts.Length < 3) return;
        if (countTexts[0] != null) countTexts[0].text = "BAECHU  x" + baechuCount;
        if (countTexts[1] != null) countTexts[1].text = "GARLIC  x" + garlicCount;
        if (countTexts[2] != null) countTexts[2].text = "GOCHU  x" + gochuCount;
    }
}