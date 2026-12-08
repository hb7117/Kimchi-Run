using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FoodCounter : MonoBehaviour
{
    public Sprite baechuSprite;
    public Sprite garlicSprite;
    public Sprite gochuSprite;

    private int baechuCount;
    private int garlicCount;
    private int gochuCount;
    private Text[] countTexts;

    void Awake()
    {
        CreateUI();
        UpdateUI();
    }

    public void Collect(FoodItem.FoodType type)
    {
        switch (type)
        {
            case FoodItem.FoodType.Baechu: baechuCount++; break;
            case FoodItem.FoodType.Garlic: garlicCount++; break;
            case FoodItem.FoodType.Gochu: gochuCount++; break;
        }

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
            droppedFood.SetCollectDelay(1f);
        StartCoroutine(DropAnimation(droppedItem.transform));
    }

    IEnumerator DropAnimation(Transform item)
    {
        Vector3 start = item.position;
        Vector3 end = start + new Vector3(0f, -0.65f, 0f);
        float duration = 0.35f;
        float elapsed = 0f;

        while (elapsed < duration && item != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            item.position = Vector3.Lerp(start, end, t);
            yield return null;
        }

        if (item != null) item.position = end;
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

        Sprite[] sprites = { baechuSprite, garlicSprite, gochuSprite };
        string[] labels = { "BAECHU", "GARLIC", "GOCHU" };
        countTexts = new Text[3];
        Font counterFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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