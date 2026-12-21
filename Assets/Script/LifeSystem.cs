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

    [Header("UI Font")]
    public Font uiFont;
    public static Font UIFont { get; private set; }

    [Header("Health Pickup")]
    public float firstPickupDelay = 10f;
    public float minPickupCooldown = 30f;
    public float maxPickupCooldown = 40f;

    private int currentLives;
    private float nextDamageTime;
    private Image[] heartImages;
    private bool isDead;
    public bool IsDead => isDead;
    private Rigidbody2D playerBody;
    private Collider2D playerCollider;
    private SpriteRenderer playerRenderer;
    private Coroutine pickupRoutine;
    private GameObject activeHealthPickup;
    private Text playTimeText;
    private float gameStartTime;
    private bool achievedNewRecord;
    private const string BestPlayTimeKey = "KimchiRun_BestPlayTime";
    private bool isPaused;
    private GameObject pauseCanvas;

    void Awake()
    {
        if (SceneManager.GetActiveScene().name == "Main")
            Mover.ResetRunState();

        UIFont = uiFont;
        currentLives = maxLives;
        gameStartTime = Time.time;
        playerBody = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        playerRenderer = GetComponent<SpriteRenderer>();
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MainMenu")
        {
            CreateHeartUI();
            UpdateHearts();
        }
    }

    void Update()
    {
        if (isDead) return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            TogglePause();

        if (isPaused || playTimeText == null) return;

        float elapsed = Mathf.Max(0f, Time.time - gameStartTime);
        playTimeText.text = FormatPlayTime(elapsed);
    }

    void TogglePause()
    {
        if (isDead) return;

        if (isPaused)
        {
            ResumeGame();
            return;
        }

        isPaused = true;
        ShowPauseMenu();
        Time.timeScale = 0f;
        GameAudio.SetGameplayPaused(true);
    }

    void ShowPauseMenu()
    {
        if (pauseCanvas != null)
        {
            pauseCanvas.SetActive(true);
            return;
        }

        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        Font font = (uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        pauseCanvas = new GameObject("Pause Menu Canvas");
        Canvas canvas = pauseCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 180;
        CanvasScaler scaler = pauseCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        pauseCanvas.AddComponent<GraphicRaycaster>();

        GameObject backdrop = new GameObject("Pause Backdrop");
        backdrop.transform.SetParent(pauseCanvas.transform, false);
        Image backdropImage = backdrop.AddComponent<Image>();
        // Keep the gameplay scene visible behind the pause menu, like the supplied menu reference.
        backdropImage.color = new Color(0.035f, 0.055f, 0.09f, 0.42f);
        RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        GameObject title = CreateText(backdrop.transform, "PAUSED", font, 100,
            new Vector2(0.5f, 0.72f), new Vector2(900f, 150f));
        Text titleLabel = title.GetComponent<Text>();
        titleLabel.color = new Color(0.55f, 1f, 0.52f, 1f);
        Outline titleOutline = title.AddComponent<Outline>();
        titleOutline.effectColor = new Color(0.015f, 0.08f, 0.045f, 1f);
        titleOutline.effectDistance = new Vector2(5f, -5f);

        CreatePauseButton(backdrop.transform, "RESUME", font,
            new Vector2(0.5f, 0.52f), ResumeGame);
        CreatePauseButton(backdrop.transform, "RESTART", font,
            new Vector2(0.5f, 0.39f), RestartGame);
        CreatePauseButton(backdrop.transform, "MAIN MENU", font,
            new Vector2(0.5f, 0.26f), ReturnToMainMenu);
    }

    void CreatePauseButton(Transform parent, string label, Font font,
        Vector2 anchor, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.AddComponent<Image>();
        Sprite menuButton = GameAudio.RestartButtonSprite;
        if (menuButton == null)
        {
            MainMenuLogoAsset logoAsset = FindFirstObjectByType<MainMenuLogoAsset>();
            if (logoAsset != null) menuButton = logoAsset.menuButtonSprite;
        }
        // Remove the baked-in main-menu label before adding this button's own label.
        image.sprite = GameAudio.CreateMenuButtonBackground(menuButton);
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Color.white;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.82f, 1f, 0.75f, 1f);
        colors.pressedColor = new Color(0.48f, 0.7f, 0.43f, 1f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(action);
        AddRestartButtonSounds(button);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(430f, 96f);
        rect.anchoredPosition = Vector2.zero;

        GameObject textObject = CreateText(buttonObject.transform, label, font, 34,
            new Vector2(0.5f, 0.5f), new Vector2(440f, 90f));
        Text buttonLabel = textObject.GetComponent<Text>();
        buttonLabel.color = Color.black;
        buttonLabel.rectTransform.anchoredPosition = new Vector2(0f, 5f);
    }

    void ResumeGame()
    {
        isPaused = false;
        if (pauseCanvas != null) pauseCanvas.SetActive(false);
        Time.timeScale = 1f;
        GameAudio.SetGameplayPaused(false);

        // Ignore held/click-through jump input briefly after resuming.
        Player player = GetComponent<Player>();
        if (player != null) player.BlockJumpFor(0.7f);
    }

    void ReturnToMainMenu()
    {
        isPaused = false;
        Time.timeScale = 1f;
        GameAudio.SetGameplayPaused(false);
        SceneManager.LoadScene("MainMenu");
    }

    string FormatPlayTime(float elapsed)
    {
        int totalMilliseconds = Mathf.FloorToInt(elapsed * 1000f);
        int minutes = totalMilliseconds / 60000;
        int seconds = (totalMilliseconds / 1000) % 60;
        int milliseconds = totalMilliseconds % 1000;
        return minutes.ToString("00") + ":" + seconds.ToString("00") + ":" + milliseconds.ToString("000");
    }

    public bool TakeDamage()
    {
        if (isDead || Time.time < nextDamageTime || currentLives <= 0) return false;

        nextDamageTime = Time.time + damageCooldown;
        currentLives = Mathf.Max(0, currentLives - 1);
        UpdateHearts();
        GameAudio.PlayDamage();

        if (currentLives == 0)
        {
            EndGame();
        }
        else if (pickupRoutine == null)
        {
            pickupRoutine = StartCoroutine(HealthPickupRoutine());
        }

        return true;
    }

    public int CurrentLives => currentLives;

    // A failed boss encounter costs two lives; two or fewer remaining lives means instant defeat.
    public void ResolveBossFailure()
    {
        if (isDead) return;

        if (currentLives <= 2)
        {
            EndGame();
            return;
        }

        currentLives = Mathf.Max(0, currentLives - 2);
        UpdateHearts();
        GameAudio.PlayDamage();

        if (currentLives <= 0)
            EndGame();
        else if (pickupRoutine == null)
            pickupRoutine = StartCoroutine(HealthPickupRoutine());
    }

    void EndGame()
    {
        if (isDead) return;
        isDead = true;
        float finalPlayTime = Mathf.Max(0f, Time.time - gameStartTime);
        float previousBest = PlayerPrefs.GetFloat(BestPlayTimeKey, 0f);
        achievedNewRecord = finalPlayTime > previousBest;
        if (achievedNewRecord)
        {
            PlayerPrefs.SetFloat(BestPlayTimeKey, finalPlayTime);
            PlayerPrefs.Save();
        }
        if (playTimeText != null) playTimeText.text = FormatPlayTime(finalPlayTime);
        if (pickupRoutine != null) StopCoroutine(pickupRoutine);
        if (activeHealthPickup != null) Destroy(activeHealthPickup);

        isPaused = true;
        Time.timeScale = 0f;
        GameAudio.SetGameplayPaused(true);
        GameAudio.PlayGameOver();

        Player player = GetComponent<Player>();
        if (player != null) player.enabled = false;
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
            playerBody.simulated = false;
        }

        ShowGameOver();
    }

    IEnumerator HealthPickupRoutine()
    {
        // Wait 10 seconds after health is first lost.
        yield return new WaitForSeconds(firstPickupDelay);

        while (!isDead && currentLives > 0 && currentLives < maxLives)
        {
            if (activeHealthPickup == null)
                SpawnHealthPickup();

            // Random 30–40 second cooldown before the next spawn check.
            yield return new WaitForSeconds(Random.Range(minPickupCooldown, maxPickupCooldown));
        }

        pickupRoutine = null;
    }

    void SpawnHealthPickup()
    {
        if (heartOn == null || isDead || currentLives >= maxLives) return;

        // Use the same prefab, scale, collider and movement speed as normal food.
        activeHealthPickup = FoodSpawner.SpawnHealthPickup(heartOn, this);
    }

    public void CollectHealthPickup(GameObject pickup)
    {
        if (isDead || currentLives >= maxLives) return;

        currentLives = Mathf.Min(maxLives, currentLives + 1);
        UpdateHearts();
        GameAudio.PlayHealthPickup();

        if (activeHealthPickup == pickup)
            activeHealthPickup = null;

        Destroy(pickup);

        if (currentLives >= maxLives && pickupRoutine != null)
        {
            StopCoroutine(pickupRoutine);
            pickupRoutine = null;
        }
    }

    IEnumerator DeathSequence()
    {
        Player player = GetComponent<Player>();
        if (player != null) player.enabled = false;

        // No bounce: immediately remove floor collision and drop the player.
        if (playerCollider != null) playerCollider.enabled = false;
        if (playerBody != null)
        {
            playerBody.simulated = true;
            playerBody.linearVelocity = new Vector2(0f, -5f);
            playerBody.gravityScale = Mathf.Max(playerBody.gravityScale, 2f);
        }

        float elapsed = 0f;
        while (transform.position.y > -7f && elapsed < 3f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (playerRenderer != null) playerRenderer.enabled = false;
        if (playerBody != null) playerBody.simulated = false;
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

        if (EventSystem.current == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        Font font = (uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        GameObject panel = new GameObject("Game Over Panel");
        panel.transform.SetParent(canvasObject.transform, false);
        Image panelImage = panel.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.78f);
        CanvasGroup panelFade = panel.AddComponent<CanvasGroup>();
        panelFade.alpha = 0f;
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        GameObject gameOverTitle = CreateText(panel.transform, "GAME OVER", font, 100,
            new Vector2(0.5f, 0.78f), new Vector2(1000, 150));
        Text gameOverLabel = gameOverTitle.GetComponent<Text>();
        gameOverLabel.color = new Color(0.55f, 1f, 0.52f, 1f);
        gameOverLabel.fontStyle = FontStyle.Bold;
        Outline titleOutline = gameOverTitle.AddComponent<Outline>();
        titleOutline.effectColor = new Color(0.015f, 0.08f, 0.045f, 1f);
        titleOutline.effectDistance = new Vector2(5f, -5f);
        Shadow titleShadow = gameOverTitle.AddComponent<Shadow>();
        titleShadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
        titleShadow.effectDistance = new Vector2(8f, -8f);

        GameObject resultTimeObject = CreateText(panel.transform,
            "PLAY TIME  " + FormatPlayTime(Time.time - gameStartTime), font, 42,
            new Vector2(0.5f, 0.66f), new Vector2(900, 66));
        Text resultTimeLabel = resultTimeObject.GetComponent<Text>();
        resultTimeLabel.color = Color.white;
        Outline resultTimeOutline = resultTimeObject.AddComponent<Outline>();
        resultTimeOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        resultTimeOutline.effectDistance = new Vector2(2f, -2f);

        float bestPlayTime = PlayerPrefs.GetFloat(BestPlayTimeKey, 0f);
        GameObject bestTimeObject = CreateText(panel.transform,
            "BEST TIME  " + FormatPlayTime(bestPlayTime), font, 34,
            new Vector2(0.5f, 0.585f), new Vector2(900f, 62f));
        Text bestTimeLabel = bestTimeObject.GetComponent<Text>();
        bestTimeLabel.color = new Color(1f, 0.83f, 0.35f, 1f);
        Outline bestTimeOutline = bestTimeObject.AddComponent<Outline>();
        bestTimeOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        bestTimeOutline.effectDistance = new Vector2(2f, -2f);

        GameObject recordObject = null;
        if (achievedNewRecord)
        {
            recordObject = CreateText(panel.transform, "NEW RECORD!", font, 26,
                new Vector2(0.5f, 0.535f), new Vector2(500f, 44f));
            Text recordLabel = recordObject.GetComponent<Text>();
            recordLabel.color = new Color(0.55f, 1f, 0.52f, 1f);
            Outline recordOutline = recordObject.AddComponent<Outline>();
            recordOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            recordOutline.effectDistance = new Vector2(2f, -2f);
        }

        GameObject buttonObject = new GameObject("Restart Button");
        buttonObject.transform.SetParent(panel.transform, false);
        Image buttonImage = buttonObject.AddComponent<Image>();
        Sprite restartSource = GameAudio.RestartButtonSprite;
        if (restartSource == null)
        {
            MainMenuLogoAsset logoAsset = FindFirstObjectByType<MainMenuLogoAsset>();
            if (logoAsset != null) restartSource = logoAsset.menuButtonSprite;
        }

        if (restartSource != null)
        {
            buttonImage.sprite = GameAudio.CreateRedMenuButtonBackground(restartSource);
            buttonImage.type = Image.Type.Simple;
            buttonImage.preserveAspect = true;
        }
        else
        {
            Debug.LogError("RESTART 버튼 이미지 원본을 찾을 수 없습니다. MainMenuLogoAsset의 menuButtonSprite를 확인하세요.");
        }
        buttonImage.color = Color.white;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock buttonColors = button.colors;
        buttonColors.normalColor = Color.white;
        buttonColors.highlightedColor = new Color(1f, 0.68f, 0.62f, 1f);
        buttonColors.pressedColor = new Color(0.78f, 0.24f, 0.2f, 1f);
        buttonColors.fadeDuration = 0.08f;
        button.colors = buttonColors;

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.455f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.455f);
        buttonRect.sizeDelta = new Vector2(460, 104);
        buttonRect.anchoredPosition = Vector2.zero;
        CreateText(buttonObject.transform, "RESTART", font, 38,
            new Vector2(0.5f, 0.5f), new Vector2(440, 90));
        Text restartLabel = buttonObject.GetComponentInChildren<Text>();
        if (restartLabel != null)
        {
            restartLabel.color = Color.black;
            restartLabel.rectTransform.anchoredPosition = new Vector2(0f, 5f);
        }
        AddRestartButtonSounds(button);
        button.onClick.AddListener(RestartGame);

        // Main menu button below restart.
        GameObject menuButtonObject = new GameObject("Main Menu Button");
        menuButtonObject.transform.SetParent(panel.transform, false);
        Image menuButtonImage = menuButtonObject.AddComponent<Image>();
        Sprite menuButtonSource = GameAudio.RestartButtonSprite;
        if (menuButtonSource == null)
        {
            MainMenuLogoAsset logoAsset = FindFirstObjectByType<MainMenuLogoAsset>();
            if (logoAsset != null) menuButtonSource = logoAsset.menuButtonSprite;
        }

        if (menuButtonSource != null)
        {
            menuButtonImage.sprite = GameAudio.CreateRedMenuButtonBackground(menuButtonSource);
            menuButtonImage.type = Image.Type.Simple;
            menuButtonImage.preserveAspect = true;
        }
        menuButtonImage.color = Color.white;

        Button menuButton = menuButtonObject.AddComponent<Button>();
        menuButton.targetGraphic = menuButtonImage;
        menuButton.transition = Selectable.Transition.ColorTint;
        ColorBlock menuColors = menuButton.colors;
        menuColors.normalColor = Color.white;
        menuColors.highlightedColor = new Color(1f, 0.68f, 0.62f, 1f);
        menuColors.pressedColor = new Color(0.78f, 0.24f, 0.2f, 1f);
        menuColors.fadeDuration = 0.08f;
        menuButton.colors = menuColors;

        RectTransform menuButtonRect = menuButtonObject.GetComponent<RectTransform>();
        menuButtonRect.anchorMin = new Vector2(0.5f, 0.32f);
        menuButtonRect.anchorMax = new Vector2(0.5f, 0.32f);
        menuButtonRect.sizeDelta = new Vector2(460f, 104f);
        menuButtonRect.anchoredPosition = Vector2.zero;

        GameObject menuLabelObject = CreateText(menuButtonObject.transform, "MAIN MENU", font, 38,
            new Vector2(0.5f, 0.5f), new Vector2(410f, 82f));
        Text menuLabel = menuLabelObject.GetComponent<Text>();
        menuLabel.color = Color.black;
        menuLabel.rectTransform.anchoredPosition = new Vector2(0f, 5f);
        AddRestartButtonSounds(menuButton);
        menuButton.onClick.AddListener(ReturnToMainMenu);

        // Bottom-left: reset the saved best time. Bottom-right: quit the game.
        Button resetRecordButton = CreateGameOverSideButton(panel.transform, "RESET RECORD", font,
            new Vector2(0.22f, 0.075f), () => ResetBestTime(bestTimeLabel, recordObject));
        Button quitButton = CreateGameOverSideButton(panel.transform, "QUIT GAME", font,
            new Vector2(0.78f, 0.075f), QuitGame);

        // Prevent the final gameplay click from activating a button under the centered cursor.
        button.interactable = false;
        menuButton.interactable = false;
        resetRecordButton.interactable = false;
        quitButton.interactable = false;
        StartCoroutine(EnableGameOverButtonsAfterInputRelease(button, menuButton, resetRecordButton, quitButton));

        // Fade the game-over panel in while the game remains frozen.
        StartCoroutine(FadeInGameOver(panelFade, 0.85f));
    }

    Button CreateGameOverSideButton(Transform parent, string label, Font font,
        Vector2 anchor, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(label + " Button");
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.AddComponent<Image>();
        Sprite source = GameAudio.RestartButtonSprite;
        if (source == null)
        {
            MainMenuLogoAsset logoAsset = FindFirstObjectByType<MainMenuLogoAsset>();
            if (logoAsset != null) source = logoAsset.menuButtonSprite;
        }
        if (source != null)
        {
            image.sprite = GameAudio.CreateRedMenuButtonBackground(source);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
        }
        image.color = Color.white;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.onClick.AddListener(action);
        AddRestartButtonSounds(button);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(300f, 78f);
        rect.anchoredPosition = Vector2.zero;

        GameObject labelObject = CreateText(buttonObject.transform, label, font, 27,
            new Vector2(0.5f, 0.5f), new Vector2(290f, 70f));
        Text labelText = labelObject.GetComponent<Text>();
        labelText.color = Color.black;
        labelText.rectTransform.anchoredPosition = new Vector2(0f, 3f);
        return button;
    }

    void ResetBestTime(Text bestTimeLabel, GameObject recordObject)
    {
        PlayerPrefs.DeleteKey(BestPlayTimeKey);
        PlayerPrefs.Save();
        achievedNewRecord = false;
        if (bestTimeLabel != null)
            bestTimeLabel.text = "BEST TIME  " + FormatPlayTime(0f);
        if (recordObject != null)
            recordObject.SetActive(false);
    }

    void QuitGame()
    {
        Time.timeScale = 1f;
        GameAudio.SetGameplayPaused(false);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    IEnumerator EnableGameOverButtonsAfterInputRelease(Button restartButton, Button menuButton,
        Button resetRecordButton, Button quitButton)
    {
        // Keep all buttons disabled briefly after game over.
        yield return new WaitForSecondsRealtime(0.8f);

        // Do not accept the click that was held when the player died.
        while (Input.GetMouseButton(0))
            yield return null;

        if (restartButton != null) restartButton.interactable = true;
        if (menuButton != null) menuButton.interactable = true;
        if (resetRecordButton != null) resetRecordButton.interactable = true;
        if (quitButton != null) quitButton.interactable = true;
    }

    IEnumerator FadeInGameOver(CanvasGroup group, float duration)
    {
        if (group == null) yield break;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }
        group.alpha = 1f;
    }

    GameObject CreateText(Transform parent, string value, Font font, int fontSize,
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
        return textObject;
    }

    void AddRestartButtonSounds(Button button)
    {
        if (button == null) return;

        button.onClick.AddListener(GameAudio.PlayButtonClickSfx);
        EventTrigger trigger = button.gameObject.GetComponent<EventTrigger>();
        if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry hoverEntry = new EventTrigger.Entry();
        hoverEntry.eventID = EventTriggerType.PointerEnter;
        hoverEntry.callback.AddListener(_ => GameAudio.PlayButtonHoverSfx());
        trigger.triggers.Add(hoverEntry);
    }

    void RestartGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        GameAudio.SetGameplayPaused(false);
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

        GameObject timerObject = new GameObject("Play Time");
        timerObject.transform.SetParent(canvasObject.transform, false);
        playTimeText = timerObject.AddComponent<Text>();
        playTimeText.font = (uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        playTimeText.fontSize = 38;
        playTimeText.fontStyle = FontStyle.Bold;
        playTimeText.alignment = TextAnchor.MiddleCenter;
        playTimeText.color = Color.white;
        playTimeText.text = "00:00";
        RectTransform timerRect = playTimeText.rectTransform;
        timerRect.anchorMin = new Vector2(0.5f, 1f);
        timerRect.anchorMax = new Vector2(0.5f, 1f);
        timerRect.pivot = new Vector2(0.5f, 1f);
        timerRect.anchoredPosition = new Vector2(0f, -22f);
        timerRect.sizeDelta = new Vector2(260f, 58f);
        Outline timerOutline = timerObject.AddComponent<Outline>();
        timerOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        timerOutline.effectDistance = new Vector2(2f, -2f);
        Shadow timerShadow = timerObject.AddComponent<Shadow>();
        timerShadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        timerShadow.effectDistance = new Vector2(3f, -3f);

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