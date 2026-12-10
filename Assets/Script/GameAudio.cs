using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using System.Collections;

// Generates lightweight arcade-style music and impact SFX at runtime.
public class GameAudio : MonoBehaviour
{
    private static GameAudio instance;

    [Range(0f, 1f)] public float musicVolume = 0.2f;
    [Range(0f, 1f)] public float damageVolume = 0.65f;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioSource gameOverSource;
    private AudioClip damageClip;
    private AudioClip gameOverClip;
    private AudioClip jumpClip;
    private AudioClip pickupClip;
    private AudioClip healthPickupClip;
    private AudioClip goldGrowClip;
    private AudioClip goldFullPowerClip;
    private AudioClip goldShrinkClip;
    private AudioClip obstacleSmashClip;
    private AudioClip gameplayMusicClip;
    private AudioClip buttonHoverClip;
    private AudioClip buttonClickClip;
    private GameObject menuCanvas;
    private MainMenuPreview menuPreview;
    private GameObject instructionPanel;
    private int selectedInfoTab;

    public static bool IsMainMenuActive { get; private set; }
    public static Sprite RestartButtonSprite { get; private set; }

    public static void EnsureCreated()
    {
        if (instance != null) return;

        GameObject audioObject = new GameObject("Game Audio");
        audioObject.AddComponent<GameAudio>();
    }

    public static void PlayDamage()
    {
        if (instance != null && instance.sfxSource != null && instance.damageClip != null)
            instance.sfxSource.PlayOneShot(instance.damageClip, instance.damageVolume);
    }

    public static void PlayGameOver()
    {
        if (instance == null || instance.gameOverSource == null || instance.gameOverClip == null) return;
        instance.gameOverSource.Stop();
        instance.gameOverSource.PlayOneShot(instance.gameOverClip);
    }

    public static void PlayJump()
    {
        if (instance != null && instance.sfxSource != null && instance.jumpClip != null)
            instance.sfxSource.PlayOneShot(instance.jumpClip, 0.7f);
    }

    public static void PlayPickup()
    {
        if (instance != null && instance.sfxSource != null && instance.pickupClip != null)
            instance.sfxSource.PlayOneShot(instance.pickupClip, 0.8f);
    }

    public static void PlayHealthPickup()
    {
        if (instance != null && instance.sfxSource != null && instance.healthPickupClip != null)
            instance.sfxSource.PlayOneShot(instance.healthPickupClip, 0.9f);
    }

    public static void PlayGoldGrow()
    {
        if (instance != null && instance.sfxSource != null && instance.goldGrowClip != null)
            instance.sfxSource.PlayOneShot(instance.goldGrowClip, 0.9f);
    }

    public static void PlayGoldFullPower()
    {
        if (instance != null && instance.sfxSource != null && instance.goldFullPowerClip != null)
            instance.sfxSource.PlayOneShot(instance.goldFullPowerClip, 1f);
    }

    public static void PlayGoldShrink()
    {
        if (instance != null && instance.sfxSource != null && instance.goldShrinkClip != null)
            instance.sfxSource.PlayOneShot(instance.goldShrinkClip, 0.85f);
    }

    public static void PlayObstacleSmash()
    {
        if (instance != null && instance.sfxSource != null && instance.obstacleSmashClip != null)
            instance.sfxSource.PlayOneShot(instance.obstacleSmashClip, 1f);
    }

    public static void SetGameplayPaused(bool paused)
    {
        if (instance == null) return;
        if (instance.musicSource != null)
        {
            if (paused) instance.musicSource.Pause();
            else instance.musicSource.UnPause();
        }
        if (instance.sfxSource != null)
        {
            if (paused) instance.sfxSource.Pause();
            else instance.sfxSource.UnPause();
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.volume = 1f;

        // Dedicated channel is intentionally not paused with gameplay SFX.
        gameOverSource = gameObject.AddComponent<AudioSource>();
        gameOverSource.playOnAwake = false;
        gameOverSource.loop = false;
        gameOverSource.spatialBlend = 0f;
        gameOverSource.volume = 0.9f;

        damageClip = CreateDamageClip();
        gameOverClip = CreateGameOverClip();
        jumpClip = CreateJumpClip();
        pickupClip = CreatePickupClip();
        healthPickupClip = CreateHealthPickupClip();
        goldGrowClip = CreateGoldGrowClip();
        goldFullPowerClip = CreateGoldFullPowerClip();
        goldShrinkClip = CreateGoldShrinkClip();
        obstacleSmashClip = CreateObstacleSmashClip();
        buttonHoverClip = CreateUiTone(760f, 0.055f, 0.16f, "Button Hover");
        buttonClickClip = CreateButtonClickClip();
        musicSource.clip = CreateBackgroundMusic();
        gameplayMusicClip = CreateGameplayMusic();
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (SceneManager.GetActiveScene().name == "MainMenu")
            ShowMainMenu();
    }

    void Update()
    {
        if (musicSource == null || IsMainMenuActive) return;

        // 게임 난이도 단계가 30초마다 오를 때마다 BGM도 조금씩 빨라집니다.
        // 너무 빠르게 들리지 않도록 최대 1.5배속으로 제한합니다.
        int difficultyLevel = Mover.DifficultyLevel;
        musicSource.pitch = Mathf.Min(1f + difficultyLevel * 0.1f, 1.5f);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
        {
            ShowMainMenu();
            return;
        }

        IsMainMenuActive = false;
        Time.timeScale = 1f;
        musicSource.Stop();
        if (scene.name == "Main")
        {
            musicSource.pitch = 1f;
            musicSource.clip = gameplayMusicClip;
            musicSource.volume = musicVolume * 0.85f;
            musicSource.Play();
        }
        if (menuPreview != null)
        {
            menuPreview.EndPreview();
            Destroy(menuPreview);
            menuPreview = null;
        }
        if (menuCanvas != null)
        {
            Destroy(menuCanvas);
            menuCanvas = null;
        }
    }

    void ShowMainMenu()
    {
        if (menuCanvas != null) return;

        Time.timeScale = 0f;
        IsMainMenuActive = true;
        menuPreview = gameObject.AddComponent<MainMenuPreview>();
        menuPreview.BeginPreview();
        musicSource.pitch = 1f;
        musicSource.volume = musicVolume;
        if (!musicSource.isPlaying) musicSource.Play();

        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        menuCanvas = new GameObject("Main Menu Canvas");
        menuCanvas.transform.SetParent(transform, false);

        Canvas canvas = menuCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        CanvasScaler scaler = menuCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        menuCanvas.AddComponent<GraphicRaycaster>();

        Font font = GetKoreanFont();

        GameObject backdrop = new GameObject("Main Menu Backdrop");
        backdrop.transform.SetParent(menuCanvas.transform, false);
        Image backdropImage = backdrop.AddComponent<Image>();
        backdropImage.color = new Color(0.035f, 0.055f, 0.09f, 0.34f);
        RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        MainMenuLogoAsset logoAsset = FindFirstObjectByType<MainMenuLogoAsset>();
        RestartButtonSprite = logoAsset != null ? logoAsset.menuButtonSprite : null;
        if (logoAsset != null)
        {
            CreateLogoPart(backdrop.transform, "Logo Left", logoAsset.logoLeft,
                new Vector2(-345f, 0f), new Vector2(597f, 145.5f));
            CreateLogoPart(backdrop.transform, "Logo Center", logoAsset.logoCenter,
                new Vector2(0f, 0f), new Vector2(96f, 61.5f));
            CreateLogoPart(backdrop.transform, "Logo Right", logoAsset.logoRight,
                new Vector2(345f, 0f), new Vector2(325.5f, 145.5f));
        }

        Sprite menuButtonSprite = logoAsset != null ? logoAsset.menuButtonSprite : null;
        CreateMenuButton(backdrop.transform, "TAP TO START", font,
            new Vector2(0.5f, 0.405f), menuButtonSprite, false, StartGame);
        CreateMenuButton(backdrop.transform, "HOW TO PLAY", font,
            new Vector2(0.39f, 0.315f), menuButtonSprite, true, ShowInstructions);
        CreateMenuButton(backdrop.transform, "QUIT", font,
            new Vector2(0.61f, 0.315f), menuButtonSprite, true, QuitGame);
    }


    void CreateLogoPart(Transform parent, string objectName, Sprite sprite,
        Vector2 offset, Vector2 dimensions)
    {
        if (sprite == null) return;
        GameObject logoPart = new GameObject(objectName);
        logoPart.transform.SetParent(parent, false);
        Image image = logoPart.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.66f);
        rect.anchorMax = new Vector2(0.5f, 0.66f);
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = offset;
    }

    void CreateMenuText(Transform parent, string value, Font font, int size,
        Color color, Vector2 anchor, Vector2 dimensions)
    {
        GameObject textObject = new GameObject(value + " Text");
        textObject.transform.SetParent(parent, false);
        Text label = textObject.AddComponent<Text>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 5f);
    }

    public static Sprite CreateMenuButtonBackground(Sprite source)
    {
        if (source == null || !source.texture.isReadable) return source;

        Rect sourceRect = source.rect;
        int width = Mathf.RoundToInt(sourceRect.width);
        int height = Mathf.RoundToInt(sourceRect.height);
        Color32[] original = source.texture.GetPixels32();
        int textureWidth = source.texture.width;
        int startX = Mathf.RoundToInt(sourceRect.x);
        int startY = Mathf.RoundToInt(sourceRect.y);
        Color32[] cleaned = new Color32[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color32 pixel = original[(startY + y) * textureWidth + startX + x];
                cleaned[y * width + x] = pixel;

                int brightness = (pixel.r + pixel.g + pixel.b) / 3;
                if (pixel.a < 180 || brightness > 75) continue;

                int above = y - 1;
                while (above >= 0)
                {
                    Color32 candidate = original[(startY + above) * textureWidth + startX + x];
                    if (candidate.a > 180 && (candidate.r + candidate.g + candidate.b) / 3 > 75)
                        break;
                    above--;
                }

                int below = y + 1;
                while (below < height)
                {
                    Color32 candidate = original[(startY + below) * textureWidth + startX + x];
                    if (candidate.a > 180 && (candidate.r + candidate.g + candidate.b) / 3 > 75)
                        break;
                    below++;
                }

                if (above >= 0 && below < height)
                {
                    Color32 top = original[(startY + above) * textureWidth + startX + x];
                    Color32 bottom = original[(startY + below) * textureWidth + startX + x];
                    float t = (y - above) / (float)(below - above);
                    cleaned[y * width + x] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Lerp(top.r, bottom.r, t)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(top.g, bottom.g, t)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(top.b, bottom.b, t)), 255);
                }
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Quit Button - Text Replaced";
        texture.filterMode = source.texture.filterMode;
        texture.SetPixels32(cleaned);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height),
            source.pivot, source.pixelsPerUnit);
    }

    void CreateMenuButton(Transform parent, string label, Font font,
        Vector2 anchor, Sprite buttonSprite, bool replaceOriginalText,
        UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.AddComponent<Image>();
        image.sprite = CreateMenuButtonBackground(buttonSprite);
        image.preserveAspect = true;
        image.color = Color.white;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.86f, 0.68f, 1f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        RectTransform rect = button.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        bool sideButton = label == "QUIT" || label == "HOW TO PLAY";
        rect.sizeDelta = sideButton ? new Vector2(360, 86) : new Vector2(430, 96);
        rect.anchoredPosition = Vector2.zero;

        // Keep all three main-menu labels visually consistent regardless of button size.
        CreateMenuText(buttonObject.transform, label, font, 32,
            Color.black, new Vector2(0.5f, 0.5f), new Vector2(400, 82));
        AddButtonSounds(button);
        button.onClick.AddListener(action);
    }


    Font GetKoreanFont()
    {
        // Reuse the exact project font assigned to the gameplay player's LifeSystem.
        if (LifeSystem.UIFont != null)
            return LifeSystem.UIFont;

        LifeSystem lifeSystem = FindFirstObjectByType<LifeSystem>();
        if (lifeSystem != null && lifeSystem.uiFont != null)
            return lifeSystem.uiFont;

        Font koreanFont = Font.CreateDynamicFontFromOSFont(
            new string[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Arial Unicode MS" }, 24);
        return koreanFont != null ? koreanFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    void ShowInstructions()
    {
        if (instructionPanel != null)
        {
            instructionPanel.SetActive(true);
            SetInstructionTab(selectedInfoTab);
            return;
        }

        Font font = GetKoreanFont();
        instructionPanel = new GameObject("How To Play Panel");
        instructionPanel.transform.SetParent(menuCanvas.transform, false);

        Image dim = instructionPanel.AddComponent<Image>();
        dim.color = new Color(0.008f, 0.018f, 0.035f, 0.88f);
        RectTransform dimRect = dim.rectTransform;
        dimRect.anchorMin = Vector2.zero;
        dimRect.anchorMax = Vector2.one;
        dimRect.offsetMin = Vector2.zero;
        dimRect.offsetMax = Vector2.zero;

        GameObject window = CreatePanelImage(instructionPanel.transform, "Instruction Window",
            new Color(0.035f, 0.075f, 0.095f, 0.98f),
            new Vector2(0.5f, 0.5f), new Vector2(1320f, 740f));
        Image windowImage = window.GetComponent<Image>();
        windowImage.raycastTarget = true;

        CreatePanelText(window.transform, "HOW TO PLAY", font, 48,
            new Color(0.48f, 1f, 0.48f), new Vector2(0.5f, 0.91f),
            new Vector2(700f, 76f), TextAnchor.MiddleCenter);

        CreatePanelText(window.transform, "KIMCHI RUN  /  PLAYER GUIDE", font, 19,
            new Color(0.68f, 0.82f, 0.82f), new Vector2(0.5f, 0.845f),
            new Vector2(700f, 38f), TextAnchor.MiddleCenter);

        GameObject close = CreatePanelButton(window.transform, "X",
            new Vector2(0.94f, 0.92f), new Vector2(64f, 58f), font, 27);
        close.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (instructionPanel != null) instructionPanel.SetActive(false);
        });

        GameObject divider = CreatePanelImage(window.transform, "Vertical Divider",
            new Color(0.25f, 0.55f, 0.45f, 0.8f),
            new Vector2(0.285f, 0.46f), new Vector2(2f, 540f));

        CreatePanelImage(window.transform, "Tab Rail",
            new Color(0.018f, 0.04f, 0.055f, 0.95f),
            new Vector2(0.135f, 0.46f), new Vector2(300f, 540f));

        CreatePanelImage(window.transform, "Content Backdrop",
            new Color(0.055f, 0.105f, 0.12f, 0.94f),
            new Vector2(0.63f, 0.46f), new Vector2(850f, 540f));

        CreatePanelButton(window.transform, "01  GAME INFO",
            new Vector2(0.135f, 0.72f), new Vector2(260f, 92f), font, 25,
            () => SetInstructionTab(0), "01  GAME INFO Button");
        CreatePanelButton(window.transform, "02  CONTROLS",
            new Vector2(0.135f, 0.49f), new Vector2(260f, 92f), font, 25,
            () => SetInstructionTab(1), "02  CONTROLS Button");
        CreatePanelButton(window.transform, "03  ITEMS",
            new Vector2(0.135f, 0.26f), new Vector2(260f, 92f), font, 25,
            () => SetInstructionTab(2), "03  ITEMS Button");

        SetInstructionTab(selectedInfoTab);
    }

    void SetInstructionTab(int tab)
    {
        selectedInfoTab = Mathf.Clamp(tab, 0, 2);
        if (instructionPanel == null) return;

        Transform window = instructionPanel.transform.Find("Instruction Window");
        if (window == null) return;

        Transform content = window.Find("Content Backdrop");
        if (content == null) return;

        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);

        Font font = GetKoreanFont();
        string heading = selectedInfoTab == 0 ? "게임 설명" :
                         selectedInfoTab == 1 ? "조작 방법" : "아이템 소개";
        CreatePanelText(content, heading, font, 34,
            new Color(0.55f, 1f, 0.52f), new Vector2(0.5f, 0.88f),
            new Vector2(740f, 62f), TextAnchor.MiddleLeft,
            new Vector2(34f, 0f));

        if (selectedInfoTab == 0)
        {
            CreatePanelText(content, "배추 하나 먹으려다 인생을 건 질주가 시작됐다.", font, 31, Color.white,
                new Vector2(0.5f, 0.74f), new Vector2(740f, 54f), TextAnchor.MiddleLeft,
                new Vector2(34f, 0f));
            CreatePanelText(content,
                "정체불명의 장애물도 당신의 질주를 막을 순 없다.\n\n배추와 마늘, 고추를 모으고 황금 배추의 힘으로 장애물을 박살 내라!\n\n두 번의 점프로 위기를 넘기고, 체력이 바닥나기 전까지 최대한 멀리 달려라.\n\n김치는 모으고, 장애물은 부수고, 기록은 갱신하라!",
                font, 23, new Color(0.88f, 0.93f, 0.92f),
                new Vector2(0.5f, 0.34f), new Vector2(740f, 280f), TextAnchor.UpperLeft,
                new Vector2(34f, 0f));
        }
        else if (selectedInfoTab == 1)
        {
            CreatePanelText(content, "스페이스바 하나로 간단하게!", font, 31, Color.white,
                new Vector2(0.5f, 0.78f), new Vector2(740f, 58f), TextAnchor.MiddleLeft,
                new Vector2(34f, 0f));
            CreatePanelText(content,
                "스페이스바를 누르면 점프합니다.\n\n공중에서 한 번 더 누르면 2단 점프를 할 수 있습니다.\n\n장애물의 높이와 간격을 살펴 타이밍에 맞춰 점프하세요.\n\n연속으로 점프해 위험한 장애물을 피해 보세요!",
                font, 25, new Color(0.88f, 0.93f, 0.92f),
                new Vector2(0.5f, 0.34f), new Vector2(740f, 280f), TextAnchor.UpperLeft,
                new Vector2(34f, 0f));
        }
        else
        {
            CreatePanelText(content, "달리는 동안 음식을 모아 보세요!", font, 29, Color.white,
                new Vector2(0.5f, 0.76f), new Vector2(740f, 58f), TextAnchor.MiddleLeft,
                new Vector2(34f, 0f));

            FoodCounter counter = FindFirstObjectByType<FoodCounter>();
            Sprite[] sprites = counter != null
                ? new Sprite[] { counter.baechuSprite, counter.garlicSprite, counter.gochuSprite, counter.goldBaechuSprite }
                : new Sprite[4];
            string[] names = { "배추", "마늘", "고추", "황금 배추" };
            string[] descriptions = {
                "배추를 획득하면 음식 수가 증가합니다.",
                "마늘을 획득하면 음식 수가 증가합니다.",
                "고추를 획득하면 음식 수가 증가합니다.",
                "세 가지 음식을 각각 3개씩 모으면 등장합니다. 7초 동안 커져 장애물을 파괴합니다."
            };

            for (int i = 0; i < 4; i++)
            {
                GameObject row = CreatePanelImage(content, names[i] + " Item Row",
                    new Color(0.025f, 0.065f, 0.075f, 0.9f),
                    new Vector2(0.5f, 0.60f - i * 0.17f), new Vector2(760f, 76f));
                if (sprites[i] != null)
                {
                    GameObject iconObject = new GameObject("Item Icon");
                    iconObject.transform.SetParent(row.transform, false);
                    Image icon = iconObject.AddComponent<Image>();
                    icon.sprite = sprites[i];
                    icon.preserveAspect = true;
                    RectTransform iconRect = icon.rectTransform;
                    iconRect.anchorMin = new Vector2(0f, 0.5f);
                    iconRect.anchorMax = new Vector2(0f, 0.5f);
                    iconRect.pivot = new Vector2(0f, 0.5f);
                    iconRect.anchoredPosition = new Vector2(18f, 0f);
                    iconRect.sizeDelta = new Vector2(76f, 76f);
                }
                CreatePanelText(row.transform, names[i], font, 25,
                    new Color(0.55f, 1f, 0.52f), new Vector2(0f, 0.75f),
                    new Vector2(600f, 38f), TextAnchor.MiddleLeft,
                    new Vector2(112f, 0f));
                CreatePanelText(row.transform, descriptions[i], font, 16,
                    new Color(0.86f, 0.92f, 0.9f), new Vector2(0f, 0.25f),
                    new Vector2(600f, 38f), TextAnchor.MiddleLeft,
                    new Vector2(112f, 0f));
            }

        }

        string[] tabNames = { "01  GAME INFO", "02  CONTROLS", "03  ITEMS" };
        for (int i = 0; i < 3; i++)
        {
            Transform tabButton = window.Find(tabNames[i] + " Button");
            if (tabButton == null) continue;
            Image tabImage = tabButton.GetComponent<Image>();
            if (tabImage != null)
                tabImage.color = i == selectedInfoTab
                    ? new Color(0.18f, 0.42f, 0.28f, 1f)
                    : new Color(0.04f, 0.12f, 0.13f, 1f);
        }
    }

    GameObject CreatePanelImage(Transform parent, string objectName, Color color,
        Vector2 anchor, Vector2 size)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        Image image = obj.AddComponent<Image>();
        image.color = color;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
        return obj;
    }

    GameObject CreatePanelButton(Transform parent, string label, Vector2 anchor,
        Vector2 size, Font font, int fontSize, UnityEngine.Events.UnityAction action = null,
        string objectName = null)
    {
        GameObject obj = CreatePanelImage(parent, objectName ?? (label + " Button"),
            new Color(0.04f, 0.12f, 0.13f, 1f), anchor, size);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = obj.GetComponent<Image>();
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.65f, 1f, 0.62f, 1f);
        colors.pressedColor = new Color(0.55f, 0.85f, 0.55f, 1f);
        button.colors = colors;
        CreatePanelText(obj.transform, label, font, fontSize, Color.white,
            new Vector2(0.5f, 0.5f), size - new Vector2(20f, 12f),
            TextAnchor.MiddleCenter);
        AddButtonSounds(button);
        if (action != null) button.onClick.AddListener(action);
        return obj;
    }

    void AddButtonSounds(Button button)
    {
        if (button == null) return;

        button.onClick.AddListener(PlayButtonClick);
        EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry hoverEntry = new EventTrigger.Entry();
        hoverEntry.eventID = EventTriggerType.PointerEnter;
        hoverEntry.callback.AddListener(_ => PlayButtonHover());
        trigger.triggers.Add(hoverEntry);
    }

    public static Sprite CreateRedMenuButtonBackground(Sprite source)
    {
        Sprite cleaned = CreateMenuButtonBackground(source);
        if (cleaned == null || !cleaned.texture.isReadable) return cleaned;

        Texture2D sourceTexture = cleaned.texture;
        Color32[] pixels = sourceTexture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 pixel = pixels[i];
            byte gray = (byte)Mathf.RoundToInt(
                pixel.r * 0.299f + pixel.g * 0.587f + pixel.b * 0.114f);
            pixels[i] = new Color32(gray, gray, gray, pixel.a);
        }

        Texture2D redTexture = new Texture2D(
            sourceTexture.width, sourceTexture.height, TextureFormat.RGBA32, false);
        redTexture.name = "Restart Button - Red Tint Base";
        redTexture.filterMode = sourceTexture.filterMode;
        redTexture.SetPixels32(pixels);
        redTexture.Apply();

        return Sprite.Create(redTexture, new Rect(0, 0, redTexture.width, redTexture.height),
            cleaned.pivot, cleaned.pixelsPerUnit);
    }

    public static void PlayButtonHoverSfx()
    {
        if (instance != null) instance.PlayButtonHover();
    }

    public static void PlayButtonClickSfx()
    {
        if (instance != null) instance.PlayButtonClick();
    }

    void PlayButtonHover()
    {
        if (sfxSource != null && buttonHoverClip != null)
            sfxSource.PlayOneShot(buttonHoverClip);
    }

    void PlayButtonClick()
    {
        if (sfxSource != null && buttonClickClip != null)
            sfxSource.PlayOneShot(buttonClickClip);
    }

    AudioClip CreateUiTone(float frequency, float duration, float volume, string clipName)
    {
        const int sampleRate = 44100;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float envelope = Mathf.Pow(1f - t / duration, 2.2f);
            float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float harmonic = Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.18f;
            samples[i] = (fundamental + harmonic) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateButtonClickClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.14f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = t / duration;

            // A bright two-part arcade confirmation blip.
            float firstPulse = Mathf.Exp(-t * 42f);
            float secondTime = Mathf.Max(0f, t - 0.045f);
            float secondPulse = t >= 0.045f ? Mathf.Exp(-secondTime * 58f) : 0f;

            float risingFrequency = Mathf.Lerp(620f, 980f, normalized);
            float firstTone = Mathf.Sin(2f * Mathf.PI * risingFrequency * t) * firstPulse;
            float secondTone = Mathf.Sin(2f * Mathf.PI * 1120f * secondTime) * secondPulse * 0.62f;
            float sparkle = Mathf.Sin(2f * Mathf.PI * 1860f * t) *
                            Mathf.Exp(-t * 95f) * 0.12f;

            samples[i] = (firstTone * 0.42f + secondTone * 0.32f + sparkle) *
                         Mathf.Clamp01(1f - normalized * 0.35f);
        }

        AudioClip clip = AudioClip.Create("Button Click - Arcade Double Blip", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void CreatePanelText(Transform parent, string value, Font font, int size,
        Color color, Vector2 anchor, Vector2 dimensions,
        TextAnchor alignment = TextAnchor.MiddleCenter, Vector2? offset = null)
    {
        GameObject textObject = new GameObject(value + " Text");
        textObject.transform.SetParent(parent, false);
        Text label = textObject.AddComponent<Text>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = alignment;
        label.color = color;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.lineSpacing = 1.15f;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = alignment == TextAnchor.MiddleLeft && anchor.x == 0f
            ? new Vector2(0f, 0.5f)
            : new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = offset ?? Vector2.zero;
    }

    void StartGame()
    {
        IsMainMenuActive = false;
        if (menuPreview != null)
        {
            menuPreview.EndPreview(true);
            Destroy(menuPreview);
            menuPreview = null;
        }
        Time.timeScale = 1f;
        musicSource.Stop();
        if (menuCanvas != null) Destroy(menuCanvas);
        menuCanvas = null;
        StartCoroutine(LoadMainSceneAfterPreviewCleanup());
    }

    IEnumerator LoadMainSceneAfterPreviewCleanup()
    {
        // Let Unity finish destroying the menu preview player before creating the gameplay scene.
        yield return null;
        SceneManager.LoadScene("Main");
    }

    void QuitGame()
    {
        Application.Quit();
    }

    AudioClip CreateHealthPickupClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.52f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        // A distinct arcade healing power-up: rising sweep, warm pulse, and a bright finish.
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float progress = t / duration;
            float sweepFrequency = Mathf.Lerp(360f, 1180f, progress * progress);
            float sweep = Mathf.Sin(2f * Mathf.PI * sweepFrequency * t);
            float sweepEnvelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress)) * 0.42f;

            float pulsePhase = Mathf.Repeat(t * 9f, 1f);
            float pulseEnvelope = Mathf.Exp(-pulsePhase * 7f) * Mathf.Exp(-t * 2.8f);
            float pulseFrequency = Mathf.Lerp(190f, 310f, progress);
            float pulse = Mathf.Sin(2f * Mathf.PI * pulseFrequency * t) * pulseEnvelope;

            float sparkleEnvelope = Mathf.Exp(-Mathf.Max(0f, t - 0.32f) * 15f);
            float sparkle = Mathf.Sin(2f * Mathf.PI * 1760f * t) *
                            sparkleEnvelope * (t >= 0.32f ? 0.2f : 0f);

            samples[i] = (sweep * sweepEnvelope + pulse * 0.22f + sparkle) * 0.68f;
        }

        AudioClip clip = AudioClip.Create("Health Pickup - Rising Power Up", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateGoldGrowClip()
    {
        const int rate = 44100;
        const float duration = 0.62f;
        int count = Mathf.CeilToInt(rate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float p = t / duration;
            float frequency = Mathf.Lerp(150f, 920f, p * p);
            float envelope = Mathf.Sin(Mathf.PI * p) * 0.7f;
            float airy = (Mathf.PerlinNoise(i * 0.025f, 0.73f) * 2f - 1f) *
                         Mathf.Sin(Mathf.PI * p) * 0.22f;
            float tone = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float harmonic = Mathf.Sin(2f * Mathf.PI * frequency * 2.01f * t) * 0.22f;
            samples[i] = (tone * 0.45f + harmonic + airy) * envelope;
        }
        AudioClip clip = AudioClip.Create("Golden Kimchi - Growing Whoosh", count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateGoldFullPowerClip()
    {
        const int rate = 44100;
        const float duration = 0.48f;
        int count = Mathf.CeilToInt(rate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(105f, 48f, t / duration) * t) *
                          Mathf.Exp(-t * 8f);
            float bright = Mathf.Sin(2f * Mathf.PI * 740f * t) * Mathf.Exp(-t * 12f);
            float sparkle = Mathf.Sin(2f * Mathf.PI * 1480f * t) * Mathf.Exp(-t * 18f);
            float noise = (Mathf.PerlinNoise(i * 0.11f, 0.21f) * 2f - 1f) * Mathf.Exp(-t * 24f);
            samples[i] = (thump * 0.8f + bright * 0.34f + sparkle * 0.16f + noise * 0.22f) * 0.85f;
        }
        AudioClip clip = AudioClip.Create("Golden Kimchi - Full Power Burst", count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateGoldShrinkClip()
    {
        const int rate = 44100;
        const float duration = 0.52f;
        int count = Mathf.CeilToInt(rate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float p = t / duration;
            float frequency = Mathf.Lerp(980f, 170f, p * p);
            float envelope = Mathf.Pow(1f - p, 1.45f);
            float wobble = Mathf.Sin(2f * Mathf.PI * 8f * t) * 0.12f;
            float tone = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float low = Mathf.Sin(2f * Mathf.PI * frequency * 0.5f * t) * 0.25f;
            samples[i] = (tone * 0.48f + low + wobble) * envelope * 0.7f;
        }
        AudioClip clip = AudioClip.Create("Golden Kimchi - Shrinking Zip", count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateObstacleSmashClip()
    {
        const int rate = 44100;
        const float duration = 0.38f;
        int count = Mathf.CeilToInt(rate * duration);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float transient = Mathf.Exp(-t * 34f);
            float lowFrequency = Mathf.Lerp(125f, 42f, t / duration);
            float low = Mathf.Sin(2f * Mathf.PI * lowFrequency * t) * Mathf.Exp(-t * 9f);
            float crack = (Mathf.PerlinNoise(i * 0.19f, 0.91f) * 2f - 1f) * transient;
            float metal = Mathf.Sin(2f * Mathf.PI * 620f * t) * Mathf.Exp(-t * 19f);
            samples[i] = (low * 0.82f + crack * 0.58f + metal * 0.18f) * 0.9f;
        }
        AudioClip clip = AudioClip.Create("Golden Kimchi - Obstacle Smash", count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreatePickupClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.24f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        // Bright two-note collection chime with a short sparkling tail.
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float firstEnvelope = Mathf.Exp(-t * 24f);
            float secondTime = Mathf.Max(0f, t - 0.075f);
            float secondEnvelope = t >= 0.075f ? Mathf.Exp(-secondTime * 31f) : 0f;
            float first = Mathf.Sin(2f * Mathf.PI * 880f * t) * firstEnvelope;
            float second = Mathf.Sin(2f * Mathf.PI * 1175f * secondTime) * secondEnvelope;
            float sparkle = Mathf.Sin(2f * Mathf.PI * 1760f * t) * Mathf.Exp(-t * 42f) * 0.12f;
            samples[i] = (first * 0.38f + second * 0.42f + sparkle) * 0.62f;
        }

        AudioClip clip = AudioClip.Create("Item Pickup - Bright Chime", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateJumpClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.19f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        // A quick, bright spring-like arcade jump with a rising pitch.
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float progress = t / duration;
            float frequency = Mathf.Lerp(300f, 720f, Mathf.Clamp01(progress));
            float envelope = Mathf.Pow(1f - progress, 2.4f);
            float tone = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float overtone = Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.2f;
            float airy = Mathf.Sin(2f * Mathf.PI * 1450f * t) * Mathf.Exp(-t * 32f) * 0.08f;
            samples[i] = (tone * 0.42f + overtone * 0.18f + airy) * envelope;
        }

        AudioClip clip = AudioClip.Create("Jump - Arcade Spring", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateGameOverClip()
    {
        const int sampleRate = 44100;
        const float duration = 1.05f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        // A punchy arcade game-over sting: low impact followed by a descending three-note synth.
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float impactEnvelope = Mathf.Exp(-t * 13f);
            float impact = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(92f, 38f, t / duration) * t) * impactEnvelope;

            float note = 0f;
            float[] starts = { 0.08f, 0.34f, 0.62f };
            float[] frequencies = { 440f, 349.23f, 261.63f };
            for (int n = 0; n < starts.Length; n++)
            {
                float noteTime = t - starts[n];
                if (noteTime < 0f || noteTime > 0.38f) continue;
                float envelope = Mathf.Exp(-noteTime * 5.5f) * Mathf.Clamp01(noteTime * 45f);
                float frequency = frequencies[n] * (1f - 0.08f * noteTime);
                float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * noteTime);
                float overtone = Mathf.Sin(2f * Mathf.PI * frequency * 2f * noteTime) * 0.22f;
                note += (fundamental + overtone) * envelope * 0.34f;
            }

            float noise = (Mathf.PerlinNoise(i * 0.12f, 0.47f) * 2f - 1f) * Mathf.Exp(-t * 48f) * 0.12f;
            float fade = Mathf.Clamp01((duration - t) / 0.12f);
            samples[i] = (impact * 0.42f + note + noise) * fade * 0.78f;
        }

        AudioClip clip = AudioClip.Create("Game Over - Arcade Defeat Sting", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateDamageClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.28f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        // A sharp arcade-style damage sting: noisy impact followed by a descending electronic tone.
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float progress = t / duration;
            float transient = Mathf.Exp(-t * 75f);
            float toneEnvelope = Mathf.Pow(1f - progress, 2.2f);
            float frequency = Mathf.Lerp(520f, 145f, Mathf.Clamp01(progress));
            float tone = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float lowerTone = Mathf.Sin(2f * Mathf.PI * frequency * 0.5f * t) * 0.35f;
            float noise = (Mathf.PerlinNoise(i * 0.071f, 0.37f) * 2f - 1f) * transient;
            float click = Mathf.Sin(2f * Mathf.PI * 1850f * t) * Mathf.Exp(-t * 115f);
            samples[i] = (noise * 0.22f + click * 0.12f +
                          (tone * 0.52f + lowerTone * 0.14f) * toneEnvelope) * 0.72f;
        }

        AudioClip clip = AudioClip.Create("Damage - Arcade Impact Sting", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateBackgroundMusic()
    {
        const int sampleRate = 44100;
        const float bpm = 112f;
        const float beatDuration = 60f / bpm;
        const int beats = 16;
        int count = Mathf.CeilToInt(sampleRate * beatDuration * beats);
        float[] samples = new float[count];

        // Four-bar, upbeat chiptune loop in C major.
        int[] melody = { 72, 76, 79, 76, 74, 77, 81, 77, 72, 76, 79, 84, 83, 79, 76, 74 };
        int[] bass = { 48, 48, 55, 55, 53, 53, 60, 60, 48, 48, 55, 55, 43, 43, 50, 50 };

        for (int i = 0; i < count; i++)
        {
            float time = i / (float)sampleRate;
            float beatPosition = time / beatDuration;
            int beatIndex = Mathf.Min(beats - 1, Mathf.FloorToInt(beatPosition));
            float beatPhase = beatPosition - beatIndex;

            float melodyFrequency = MidiToFrequency(melody[beatIndex]);
            float bassFrequency = MidiToFrequency(bass[beatIndex]);

            float attack = Mathf.Clamp01(beatPhase / 0.035f);
            float release = Mathf.Clamp01((1f - beatPhase) / 0.13f);
            float noteEnvelope = Mathf.Min(attack, release);

            float melodyWave = Mathf.Sin(2f * Mathf.PI * melodyFrequency * time);
            melodyWave += 0.22f * Mathf.Sin(2f * Mathf.PI * melodyFrequency * 2f * time);
            float bassWave = Mathf.Sin(2f * Mathf.PI * bassFrequency * time);

            // A quiet off-beat pulse gives the runner track a steady arcade rhythm.
            float pulse = Mathf.Sin(2f * Mathf.PI * 110f * time);
            float pulseEnvelope = Mathf.Pow(Mathf.Clamp01(1f - beatPhase), 5f);

            float fadeIn = Mathf.Clamp01(time / 0.08f);
            float fadeOut = Mathf.Clamp01((count / (float)sampleRate - time) / 0.08f);
            float loopFade = Mathf.Min(fadeIn, fadeOut);

            samples[i] = (melodyWave * noteEnvelope * 0.19f +
                          bassWave * 0.12f +
                          pulse * pulseEnvelope * 0.025f) * loopFade;
        }

        AudioClip clip = AudioClip.Create("Kimchi Run Arcade BGM", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip CreateGameplayMusic()
    {
        const int sampleRate = 44100;
        const float bpm = 138f;
        const float beatDuration = 60f / bpm;
        const int beats = 32;
        int count = Mathf.CeilToInt(sampleRate * beatDuration * beats);
        float[] samples = new float[count];

        // Faster, energetic arcade loop for the running stage.
        int[] melody = {
            76, 79, 83, 79, 76, 79, 86, 83,
            74, 78, 81, 78, 74, 78, 85, 81,
            72, 76, 79, 84, 83, 79, 76, 79,
            74, 77, 81, 86, 84, 81, 77, 74
        };
        int[] bass = {
            48, 48, 55, 55, 48, 48, 55, 55,
            46, 46, 53, 53, 46, 46, 53, 53,
            43, 43, 50, 50, 43, 43, 50, 50,
            45, 45, 52, 52, 45, 45, 52, 52
        };

        for (int i = 0; i < count; i++)
        {
            float time = i / (float)sampleRate;
            float beatPosition = time / beatDuration;
            int beatIndex = Mathf.Min(beats - 1, Mathf.FloorToInt(beatPosition));
            float beatPhase = beatPosition - beatIndex;

            float melodyFrequency = MidiToFrequency(melody[beatIndex]);
            float bassFrequency = MidiToFrequency(bass[beatIndex]);
            float attack = Mathf.Clamp01(beatPhase / 0.018f);
            float release = Mathf.Clamp01((1f - beatPhase) / 0.1f);
            float envelope = Mathf.Min(attack, release);

            float lead = Mathf.Sin(2f * Mathf.PI * melodyFrequency * time);
            lead += 0.28f * Mathf.Sin(2f * Mathf.PI * melodyFrequency * 2f * time);
            float low = Mathf.Sin(2f * Mathf.PI * bassFrequency * time);

            float kickPhase = Mathf.Repeat(beatPhase, 1f);
            float kickFrequency = Mathf.Lerp(95f, 42f, kickPhase);
            float kick = Mathf.Sin(2f * Mathf.PI * kickFrequency * time) *
                         Mathf.Exp(-kickPhase * 12f);
            float offbeat = Mathf.Sin(2f * Mathf.PI * 160f * time) *
                            Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(beatPhase - 0.5f) * 2f), 4f);

            float fadeIn = Mathf.Clamp01(time / 0.06f);
            float fadeOut = Mathf.Clamp01((count / (float)sampleRate - time) / 0.06f);
            float loopFade = Mathf.Min(fadeIn, fadeOut);

            samples[i] = (lead * envelope * 0.16f +
                          low * 0.11f +
                          kick * 0.07f +
                          offbeat * 0.025f) * loopFade;
        }

        AudioClip clip = AudioClip.Create("Kimchi Run Gameplay BGM", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    float MidiToFrequency(int midiNote)
    {
        return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
    }
}