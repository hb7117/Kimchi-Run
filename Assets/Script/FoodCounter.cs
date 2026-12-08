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

    void CreateUI()
    {
        GameObject canvasObject = new GameObject("Food Counter UI");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 101;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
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
            background.color = new Color(0.04f, 0.07f, 0.08f, 0.72f);

            RectTransform rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(1, 1);
            rowRect.anchorMax = new Vector2(1, 1);
            rowRect.pivot = new Vector2(1, 1);
            rowRect.anchoredPosition = new Vector2(-24, -24 - i * 48);
            rowRect.sizeDelta = new Vector2(190, 40);

            GameObject iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(row.transform, false);
            Image icon = iconObject.AddComponent<Image>();
            icon.sprite = sprites[i];
            icon.preserveAspect = true;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = new Vector2(0, 0.5f);
            iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f);
            iconRect.anchoredPosition = new Vector2(8, 0);
            iconRect.sizeDelta = new Vector2(30, 30);

            GameObject textObject = new GameObject("Count");
            textObject.transform.SetParent(row.transform, false);
            Text countText = textObject.AddComponent<Text>();
            countText.font = counterFont;
            countText.fontSize = 22;
            countText.fontStyle = FontStyle.Bold;
            countText.alignment = TextAnchor.MiddleLeft;
            countText.color = Color.white;
            countText.text = labels[i] + "  0";
            countTexts[i] = countText;

            RectTransform textRect = countText.rectTransform;
            textRect.anchorMin = new Vector2(0, 0);
            textRect.anchorMax = new Vector2(1, 1);
            textRect.offsetMin = new Vector2(46, 0);
            textRect.offsetMax = new Vector2(-6, 0);
        }
    }

    void UpdateUI()
    {
        if (countTexts == null || countTexts.Length < 3) return;

        if (countTexts[0] != null) countTexts[0].text = "BAECHU  " + baechuCount;
        if (countTexts[1] != null) countTexts[1].text = "GARLIC  " + garlicCount;
        if (countTexts[2] != null) countTexts[2].text = "GOCHU  " + gochuCount;
    }
}
