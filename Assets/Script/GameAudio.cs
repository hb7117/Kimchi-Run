using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

// Generates lightweight arcade-style music and impact SFX at runtime.
public class GameAudio : MonoBehaviour
{
    private static GameAudio instance;

    [Range(0f, 1f)] public float musicVolume = 0.2f;
    [Range(0f, 1f)] public float damageVolume = 0.65f;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioClip damageClip;
    private GameObject menuCanvas;
    private MainMenuPreview menuPreview;

    public static bool IsMainMenuActive { get; private set; }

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

        damageClip = CreateDamageClip();
        musicSource.clip = CreateBackgroundMusic();
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (SceneManager.GetActiveScene().name == "MainMenu")
            ShowMainMenu();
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

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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
        CreateMenuButton(backdrop.transform, "START", font,
            new Vector2(0.5f, 0.405f), menuButtonSprite, false, StartGame);
        CreateMenuButton(backdrop.transform, "QUIT", font,
            new Vector2(0.5f, 0.315f), menuButtonSprite, true, QuitGame);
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
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = Vector2.zero;
    }

    Sprite CreateButtonSpriteWithoutOriginalText(Sprite source)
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
        image.sprite = replaceOriginalText
            ? CreateButtonSpriteWithoutOriginalText(buttonSprite)
            : buttonSprite;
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
        rect.sizeDelta = new Vector2(430, 96);
        rect.anchoredPosition = Vector2.zero;

        if (replaceOriginalText)
        {
            CreateMenuText(buttonObject.transform, "QUIT", font, 28,
                Color.black, new Vector2(0.5f, 0.5f), new Vector2(400, 82));
        }
        button.onClick.AddListener(action);
    }

    void StartGame()
    {
        IsMainMenuActive = false;
        if (menuPreview != null)
        {
            menuPreview.EndPreview();
            Destroy(menuPreview);
            menuPreview = null;
        }
        Time.timeScale = 1f;
        musicSource.Stop();
        if (menuCanvas != null) Destroy(menuCanvas);
        menuCanvas = null;
        SceneManager.LoadScene("Main");
    }

    void QuitGame()
    {
        Application.Quit();
    }

    AudioClip CreateDamageClip()
    {
        const int sampleRate = 44100;
        const float duration = 0.24f;
        int count = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)sampleRate;
            float normalized = t / duration;
            float envelope = Mathf.Pow(1f - normalized, 3f);
            float frequency = Mathf.Lerp(125f, 48f, normalized);
            float thump = Mathf.Sin(2f * Mathf.PI * frequency * t);
            float click = Mathf.Sin(2f * Mathf.PI * 720f * t) * Mathf.Exp(-t * 65f);
            float grit = Mathf.Sin(2f * Mathf.PI * 1730f * t) * Mathf.Exp(-t * 90f);
            samples[i] = (thump * 0.78f + click * 0.18f + grit * 0.04f) * envelope * 0.8f;
        }

        AudioClip clip = AudioClip.Create("Damage Thump", count, 1, sampleRate, false);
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

    float MidiToFrequency(int midiNote)
    {
        return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
    }
}