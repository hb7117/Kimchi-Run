using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Ten collected ingredients launch a short airborne survival battle against the Kimchi Monster.
public class KimchiBossEvent : MonoBehaviour
{
    public static bool IsBattleActive { get; private set; }

    [Header("Boss Battle")]
    public int hitsToDefeat = 24;
    public float gaugeDrainPerSecond = 13.5f;
    public float gaugeGainPerHit = 2.2f;
    public float gaugeChargePerSecond = 42f;
    public float playerRiseHeight = 1.8f;

    private FoodCounter foodCounter;
    private LifeSystem lifeSystem;
    private Rigidbody2D playerBody;
    private SpriteRenderer playerRenderer;
    private Vector3 originalPlayerPosition;
    private Vector3 originalPlayerScale;
    private Vector3 bossBattlePlayerPosition;
    private Vector3 bossBattleFinalPosition;
    private GameObject transitionCanvasObject;
    private Image transitionOverlay;
    private bool transitionInProgress;
    private bool originalBodySimulation;
    private int originalSortingOrder;
    private int bossHitsRemaining;
    private int completedBossBattles;
    private float currentBossDifficultyMultiplier = 1f;
    private float survivalGauge;
    private float displayedSurvivalGauge;
    private float floatTime;
    private bool ending;
    private GameObject skyObject;
    private Sprite skySprite;
    private bool skySpriteIsRuntimeGenerated;
    private bool battleGameplayStarted;
    private GameObject bossObject;
    private SpriteRenderer bossRenderer;
    private Vector3 bossBattlePosition;
    private Vector3 bossBattleScale;
    private GameObject uiObject;
    private Image gaugeFill;
    private Text bossHealthText;
    private Text bannerText;
    private Text bossSubtitleText;
    private Sprite projectileSprite;
    private Sprite bossSprite;
    // True only when the boss sprite was created at runtime; Resources.Load assets must not be destroyed.
    private bool bossSpriteIsRuntimeGenerated;
    private Color bossBaseColor = Color.white;

    void Awake()
    {
        // Clear encounter state when a freshly loaded gameplay scene creates this component.
        IsBattleActive = false;
        Mover.GameplaySuspended = false;
    }

    public void BeginBossBattle(FoodCounter counter)
    {
        if (IsBattleActive || ending) return;

        foodCounter = counter;
        lifeSystem = GetComponent<LifeSystem>();
        playerBody = GetComponent<Rigidbody2D>();
        playerRenderer = GetComponent<SpriteRenderer>();
        Player playerController = GetComponent<Player>();
        if (playerController != null)
            playerController.CancelGoldPowerForBossBattle();
        originalPlayerPosition = transform.position;
        originalPlayerScale = transform.localScale;
        originalBodySimulation = playerBody != null && playerBody.simulated;
        originalSortingOrder = playerRenderer != null ? playerRenderer.sortingOrder : 0;

        IsBattleActive = true;
        ending = false;
        // Every new boss encounter doubles the difficulty of the previous one.
        currentBossDifficultyMultiplier = Mathf.Pow(2f, completedBossBattles);
        completedBossBattles++;
        bossHitsRemaining = Mathf.CeilToInt(Mathf.Max(8, hitsToDefeat) * currentBossDifficultyMultiplier);
        // Start halfway so holding Space visibly fills the gauge and releasing it drains it.
        survivalGauge = 50f;
        displayedSurvivalGauge = survivalGauge;
        floatTime = 0f;
        battleGameplayStarted = false;

        Mover.GameplaySuspended = true;
        FoodSpawner.SetBossBattleActive(true);

        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
            playerBody.simulated = false;
        }
        if (playerRenderer != null)
            playerRenderer.sortingOrder = 25;

        CreateSkyBackdrop();
        CreateBoss();
        PositionPlayerForBossBattle();
        CreateBossUI();
        uiObject.SetActive(false);
        CreateTransitionOverlay();
        GameAudio.PlayGoldGrow();
        StartCoroutine(EnterBattleSequence());
    }

    IEnumerator EnterBattleSequence()
    {
        transitionInProgress = true;
        Vector3 runStartPosition = originalPlayerPosition;
        Vector3 runStartScale = originalPlayerScale;

        // On the tenth ingredient, rise from the running ground level toward the upper sky
        // while continuously growing. The white flash begins only after this full ascent.
        float elapsed = 0f;
        const float runLiftDuration = 1.65f;
        const float runGrowScale = 2.15f;
        Vector3 runLiftTarget = runStartPosition + Vector3.up * 4.5f;
        Camera ascentCamera = Camera.main;
        if (ascentCamera != null)
        {
            Vector3 upperSkyPoint = ascentCamera.ViewportToWorldPoint(
                new Vector3(0.23f, 0.82f, Mathf.Abs(ascentCamera.transform.position.z)));
            runLiftTarget.y = Mathf.Max(runStartPosition.y + 2f, upperSkyPoint.y);
            runLiftTarget.z = runStartPosition.z;
        }

        while (elapsed < runLiftDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / runLiftDuration));
            transform.position = Vector3.Lerp(runStartPosition, runLiftTarget, t);
            transform.localScale = Vector3.Lerp(runStartScale, runStartScale * runGrowScale, t);
            yield return null;
        }

        transform.position = runLiftTarget;
        transform.localScale = runStartScale * runGrowScale;

        // Only after the growth-and-rise animation finishes, turn the entire screen white.
        elapsed = 0f;
        const float whiteFlashDuration = 0.24f;
        while (elapsed < whiteFlashDuration)
        {
            elapsed += Time.deltaTime;
            if (transitionOverlay != null)
            {
                Color white = Color.white;
                white.a = Mathf.Clamp01(elapsed / whiteFlashDuration);
                transitionOverlay.color = white;
            }
            yield return null;
        }

        // Reveal the project's sky asset behind the white flash.
        if (skyObject != null) skyObject.SetActive(true);
        Vector3 skyStartPosition = GetViewportPosition(0.23f, 0.035f, originalPlayerPosition.z);
        transform.position = skyStartPosition;
        transform.localScale = originalPlayerScale * 0.12f;

        elapsed = 0f;
        const float skyRiseDuration = 0.82f;
        while (elapsed < skyRiseDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / skyRiseDuration));
            transform.position = Vector3.Lerp(skyStartPosition, bossBattleFinalPosition, t);
            transform.localScale = Vector3.Lerp(originalPlayerScale * 0.12f,
                originalPlayerScale * 0.5f, t);
            if (transitionOverlay != null)
            {
                Color white = Color.white;
                white.a = 1f - t;
                transitionOverlay.color = white;
            }
            yield return null;
        }

        transform.position = bossBattleFinalPosition;
        transform.localScale = originalPlayerScale * 0.5f;

        // The monster emerges into view from the upper-right sky after the player arrives.
        if (bossObject != null)
        {
            bossObject.SetActive(true);
            Vector3 bossStartPosition = bossBattlePosition + Vector3.up * 2.2f + Vector3.right * 0.45f;
            bossObject.transform.position = bossStartPosition;
            bossObject.transform.localScale = bossBattleScale * 0.18f;

            elapsed = 0f;
            const float bossEntranceDuration = 0.78f;
            while (elapsed < bossEntranceDuration)
            {
                elapsed += Time.deltaTime;
                float bossT = Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(elapsed / bossEntranceDuration));
                bossObject.transform.position = Vector3.Lerp(bossStartPosition, bossBattlePosition, bossT);
                bossObject.transform.localScale = Vector3.Lerp(
                    bossBattleScale * 0.18f, bossBattleScale, bossT);
                yield return null;
            }

            bossObject.transform.position = bossBattlePosition;
            bossObject.transform.localScale = bossBattleScale;
        }

        transitionInProgress = false;
        battleGameplayStarted = true;
        if (uiObject != null) uiObject.SetActive(true);
        if (bannerText != null) bannerText.text = "묵은지 대마왕";
        bool isReturnEncounter = completedBossBattles >= 2;
        if (bossSubtitleText != null)
        {
            bossSubtitleText.text = isReturnEncounter ? "더 묵혀서 돌아왔다!" : "";
            bossSubtitleText.gameObject.SetActive(isReturnEncounter);
        }
        yield return new WaitForSeconds(0.9f);
        if (bannerText != null && IsBattleActive)
            bannerText.text = "스페이스바를 눌러 !!";
        if (bossSubtitleText != null)
            bossSubtitleText.gameObject.SetActive(false);
    }

    IEnumerator ExitBattleSequence()
    {
        transitionInProgress = true;
        float elapsed = 0f;
        const float flashDuration = 0.22f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            if (transitionOverlay != null)
            {
                Color color = Color.white;
                color.a = Mathf.Clamp01(elapsed / flashDuration);
                transitionOverlay.color = color;
            }
            yield return null;
        }

        Vector3 startPosition = transform.position;
        Vector3 endPosition = GetViewportPosition(0.23f, 0.035f, originalPlayerPosition.z);
        Vector3 startScale = transform.localScale;
        elapsed = 0f;
        const float descendDuration = 0.62f;
        while (elapsed < descendDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / descendDuration));
            transform.position = Vector3.Lerp(startPosition, endPosition, t);
            transform.localScale = Vector3.Lerp(startScale, originalPlayerScale, t);
            // Let the sky and descending player reappear through the fading white flash.
            if (transitionOverlay != null)
            {
                Color color = Color.white;
                color.a = Mathf.Lerp(1f, 0.16f, t);
                transitionOverlay.color = color;
            }
            yield return null;
        }

        transform.position = originalPlayerPosition;
        transform.localScale = originalPlayerScale;
        if (transitionOverlay != null)
        {
            elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                Color color = Color.white;
                color.a = 1f - Mathf.Clamp01(elapsed / 0.2f);
                transitionOverlay.color = color;
                yield return null;
            }
        }
        // Give the player 1.5 clear seconds after landing before any items or hazards return.
        Mover.BlockSpawnsFor(1.5f);
        FinishBattle();
        if (transitionCanvasObject != null) Destroy(transitionCanvasObject);
        transitionCanvasObject = null;
        transitionOverlay = null;
        transitionInProgress = false;
    }

    Vector3 GetViewportPosition(float x, float y, float z)
    {
        Camera camera = Camera.main;
        if (camera == null) return originalPlayerPosition;
        Vector3 point = camera.ViewportToWorldPoint(
            new Vector3(x, y, Mathf.Abs(camera.transform.position.z)));
        point.z = z;
        return point;
    }

    void CreateTransitionOverlay()
    {
        transitionCanvasObject = new GameObject("Boss Battle White Transition");
        Canvas canvas = transitionCanvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        transitionCanvasObject.AddComponent<CanvasScaler>().uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;
        Image overlayObject = new GameObject("White Flash").AddComponent<Image>();
        overlayObject.transform.SetParent(transitionCanvasObject.transform, false);
        transitionOverlay = overlayObject;
        RectTransform rect = transitionOverlay.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        transitionOverlay.color = new Color(1f, 1f, 1f, 0f);
    }

    void Update()
    {
        if (!IsBattleActive || ending || !battleGameplayStarted) return;

        // Keep the encounter scale fixed; only the exit sequence is allowed to shrink the player.
        transform.localScale = originalPlayerScale * 0.5f;
        floatTime += Time.deltaTime;
        if (!transitionInProgress)
            transform.position = Vector3.Lerp(transform.position, bossBattleFinalPosition, Time.deltaTime * 2.6f);

        if (bossObject != null)
        {
            Vector3 p = bossObject.transform.position;
            p.y += Mathf.Sin(floatTime * 2.3f) * 0.0025f;
            bossObject.transform.position = p;
        }

        if (!transitionInProgress)
        {
            if (Input.GetKey(KeyCode.Space))
                survivalGauge = Mathf.Min(100f, survivalGauge + (gaugeChargePerSecond / currentBossDifficultyMultiplier) * Time.deltaTime);
            else
                survivalGauge = Mathf.Max(0f, survivalGauge - (gaugeDrainPerSecond * currentBossDifficultyMultiplier) * Time.deltaTime);
        }
        UpdateBossUI();

        if (!transitionInProgress && Input.GetKeyDown(KeyCode.Space))
            ThrowIngredient();

        if (bossHitsRemaining <= 0)
            StartCoroutine(WinSequence());
        else if (survivalGauge <= 0f)
            StartCoroutine(FailSequence());
    }

    void ThrowIngredient()
    {
        if (ending || bossObject == null) return;

        bossHitsRemaining--;
        survivalGauge = Mathf.Min(100f, survivalGauge + gaugeGainPerHit / currentBossDifficultyMultiplier);
        UpdateBossUI();
        StartCoroutine(ProjectileRoutine());

        if (bossRenderer != null)
            StartCoroutine(BossHitFlash());

        // The boss stays firmly in place when hit; only its hit-flash and projectile react.
    }

    IEnumerator ProjectileRoutine()
    {
        GameObject projectile = new GameObject("Thrown Kimchi Ingredient");
        SpriteRenderer renderer = projectile.AddComponent<SpriteRenderer>();
        renderer.sprite = GetProjectileSprite();
        renderer.sortingOrder = 40;
        renderer.color = RandomIngredientColor();
        Vector3 start = transform.position + new Vector3(0.45f, 0.25f, 0f);
        Vector3 end = bossObject != null ? bossObject.transform.position : start + Vector3.right * 2f;
        projectile.transform.position = start;
        projectile.transform.localScale = Vector3.one * Random.Range(0.24f, 0.34f);

        float elapsed = 0f;
        const float duration = 0.24f;
        while (elapsed < duration && projectile != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            projectile.transform.position = Vector3.Lerp(start, end, t) +
                Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.55f;
            projectile.transform.Rotate(0f, 0f, 540f * Time.deltaTime);
            yield return null;
        }

        if (projectile != null)
            Destroy(projectile);
    }

    IEnumerator BossHitFlash()
    {
        if (bossRenderer == null) yield break;
        bossRenderer.color = new Color(1f, 0.72f, 0.62f, 1f);
        yield return new WaitForSeconds(0.075f);
        if (bossRenderer != null)
            bossRenderer.color = bossBaseColor;
    }

    IEnumerator BossKnockback()
    {
        if (bossObject == null) yield break;
        Transform target = bossObject.transform;
        Vector3 original = target.position;
        Vector3 pushed = original + Vector3.right * 0.22f;
        float elapsed = 0f;
        while (elapsed < 0.08f && bossObject != null)
        {
            elapsed += Time.deltaTime;
            target.position = Vector3.Lerp(original, pushed, elapsed / 0.08f);
            yield return null;
        }
        elapsed = 0f;
        while (elapsed < 0.12f && bossObject != null)
        {
            elapsed += Time.deltaTime;
            target.position = Vector3.Lerp(pushed, original, elapsed / 0.12f);
            yield return null;
        }
    }

    IEnumerator WinSequence()
    {
        if (ending) yield break;
        ending = true;
        if (bossSubtitleText != null) bossSubtitleText.gameObject.SetActive(false);
        if (bannerText != null) bannerText.text = "보스 처치 성공!";
        GameAudio.PlayObstacleSmash();
        CreateDefeatBurst();
        yield return new WaitForSeconds(1.15f);
        yield return StartCoroutine(ExitBattleSequence());
    }

    IEnumerator FailSequence()
    {
        if (ending) yield break;
        ending = true;
        if (bossSubtitleText != null) bossSubtitleText.gameObject.SetActive(false);
        if (bannerText != null) bannerText.text = "아직 김치가 덜 익었나 봐?";
        yield return new WaitForSeconds(0.65f);
        yield return StartCoroutine(ExitBattleSequence());
        if (lifeSystem != null)
            lifeSystem.ResolveBossFailure();
    }

    void FinishBattle()
    {
        IsBattleActive = false;
        Mover.GameplaySuspended = false;
        FoodSpawner.SetBossBattleActive(false);

        if (playerBody != null)
        {
            playerBody.simulated = originalBodySimulation;
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
        }
        transform.position = originalPlayerPosition;
        transform.localScale = originalPlayerScale;
        if (playerRenderer != null)
            playerRenderer.sortingOrder = originalSortingOrder;

        if (foodCounter != null)
            foodCounter.ResetAfterBossBattle();

        if (skyObject != null) Destroy(skyObject);
        if (skySpriteIsRuntimeGenerated && skySprite != null)
        {
            Texture2D generatedSkyTexture = skySprite.texture;
            Destroy(skySprite);
            if (generatedSkyTexture != null) Destroy(generatedSkyTexture);
        }
        if (bossObject != null) Destroy(bossObject);
        if (uiObject != null) Destroy(uiObject);
        if (projectileSprite != null)
        {
            Texture2D projectileTexture = projectileSprite.texture;
            Destroy(projectileSprite);
            if (projectileTexture != null) Destroy(projectileTexture);
        }
        // A sprite loaded from Resources belongs to the project. Only clean up our generated fallback.
        if (bossSpriteIsRuntimeGenerated && bossSprite != null)
        {
            Texture2D generatedBossTexture = bossSprite.texture;
            Destroy(bossSprite);
            if (generatedBossTexture != null) Destroy(generatedBossTexture);
        }
        skyObject = null;
        skySprite = null;
        skySpriteIsRuntimeGenerated = false;
        battleGameplayStarted = false;
        bossObject = null;
        uiObject = null;
        projectileSprite = null;
        bossSprite = null;
        bossSpriteIsRuntimeGenerated = false;
        ending = false;
    }

    void PositionPlayerForBossBattle()
    {
        Camera camera = Camera.main;
        if (camera != null)
        {
            // The player starts near the bottom-left and rises to the left-side battle position.
            bossBattlePlayerPosition = camera.ViewportToWorldPoint(
                new Vector3(0.23f, 0.22f, Mathf.Abs(camera.transform.position.z)));
            bossBattlePlayerPosition.z = originalPlayerPosition.z;
        }
        else
        {
            bossBattlePlayerPosition = originalPlayerPosition + Vector3.left * 2f;
        }

        bossBattleFinalPosition = bossBattlePlayerPosition + Vector3.up * playerRiseHeight;
        transform.position = bossBattleFinalPosition;
        transform.localScale = originalPlayerScale * 0.5f;
    }

    void CreateBossUI()
    {
        uiObject = new GameObject("Kimchi Boss Battle UI");
        Canvas canvas = uiObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 170;
        CanvasScaler scaler = uiObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        uiObject.AddComponent<GraphicRaycaster>();

        Font font = LifeSystem.UIFont != null ? LifeSystem.UIFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bannerText = CreateUIText(canvas.transform, "묵은지 대마왕", font, 64,
            new Vector2(0.5f, 0.68f), new Vector2(1500f, 120f));
        bannerText.color = new Color(1f, 0.94f, 0.72f, 1f);
        AddTextOutline(bannerText.gameObject);

        bossSubtitleText = CreateUIText(canvas.transform, "", font, 38,
            new Vector2(0.5f, 0.78f), new Vector2(1500f, 72f));
        bossSubtitleText.color = new Color(1f, 0.42f, 0.22f, 1f);
        bossSubtitleText.gameObject.SetActive(false);
        AddTextOutline(bossSubtitleText.gameObject);


        GameObject trackObject = new GameObject("Boss Survival Gauge Background");
        trackObject.transform.SetParent(canvas.transform, false);
        Image track = trackObject.AddComponent<Image>();
        track.color = new Color(0.035f, 0.045f, 0.055f, 0.88f);
        RectTransform trackRect = track.rectTransform;
        trackRect.anchorMin = new Vector2(0.5f, 0f);
        trackRect.anchorMax = new Vector2(0.5f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 142f);
        trackRect.sizeDelta = new Vector2(620f, 34f);

        GameObject fillObject = new GameObject("Boss Survival Gauge Fill");
        fillObject.transform.SetParent(trackObject.transform, false);
        gaugeFill = fillObject.AddComponent<Image>();
        gaugeFill.color = new Color(0.26f, 0.92f, 0.46f, 1f);
        // Use a left-anchored width bar instead of Image.fillAmount so the shrinking
        // edge is always visibly moving, regardless of sprite/image fill settings.
        gaugeFill.type = Image.Type.Simple;
        RectTransform fillRect = gaugeFill.rectTransform;
        fillRect.anchorMin = new Vector2(0f, 0f);
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = new Vector2(3f, 0f);
        fillRect.sizeDelta = new Vector2(307f, -6f);

        // A fixed center marker divides the power gauge into safe (green) and danger (red).
        GameObject markerObject = new GameObject("Kimchi Power Center Marker");
        markerObject.transform.SetParent(trackObject.transform, false);
        Image marker = markerObject.AddComponent<Image>();
        marker.color = Color.white;
        RectTransform markerRect = marker.rectTransform;
        markerRect.anchorMin = new Vector2(0.5f, 0f);
        markerRect.anchorMax = new Vector2(0.5f, 1f);
        markerRect.sizeDelta = new Vector2(5f, 0f);
        markerRect.anchoredPosition = Vector2.zero;

        Text powerLabel = CreateUIText(trackObject.transform, "김치파워", font, 20,
            new Vector2(0.5f, 0.5f), new Vector2(180f, 32f));
        powerLabel.rectTransform.anchoredPosition = Vector2.zero;
        AddTextOutline(powerLabel.gameObject);

        bossHealthText = CreateUIText(canvas.transform, "묵은지 대마왕 체력  24 / 24", font, 27,
            new Vector2(0.5f, 0.5f), new Vector2(420f, 54f));
        AddTextOutline(bossHealthText.gameObject);

        Text controls = CreateUIText(canvas.transform, "스페이스바를 눌러 !!", font, 24,
            new Vector2(0.5f, 0f), new Vector2(620f, 48f));
        controls.rectTransform.anchoredPosition = new Vector2(0f, 82f);
        AddTextOutline(controls.gameObject);
        UpdateBossUI();
    }

    Text CreateUIText(Transform parent, string value, Font font, int size,
        Vector2 anchor, Vector2 dimensions)
    {
        GameObject textObject = new GameObject(value + " Text");
        textObject.transform.SetParent(parent, false);
        Text label = textObject.AddComponent<Text>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = Vector2.zero;
        return label;
    }

    void AddTextOutline(GameObject target)
    {
        Outline outline = target.AddComponent<Outline>();
        outline.effectColor = new Color(0.08f, 0.025f, 0.025f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    void UpdateBossUI()
    {
        if (gaugeFill != null)
        {
            // Smoothly animate the visible bar toward the real gauge value.
            displayedSurvivalGauge = Mathf.MoveTowards(
                displayedSurvivalGauge, survivalGauge, 90f * Time.deltaTime);
            RectTransform fillRect = gaugeFill.rectTransform;
            fillRect.sizeDelta = new Vector2(614f * (displayedSurvivalGauge / 100f), -6f);
            gaugeFill.color = displayedSurvivalGauge > 50f
                ? new Color(1f, 0.19f, 0.16f, 1f)
                : new Color(0.26f, 0.92f, 0.46f, 1f);
        }
        if (bossHealthText != null)
        {
            bossHealthText.text = "묵은지 대마왕 체력  " + bossHitsRemaining + " / " + Mathf.CeilToInt(Mathf.Max(8, hitsToDefeat) * currentBossDifficultyMultiplier);

            // Keep the HP label directly above the boss's head in screen space.
            if (bossObject != null)
            {
                Camera camera = Camera.main;
                if (camera != null)
                {
                    float headY = bossRenderer != null
                        ? bossRenderer.bounds.max.y + 0.28f
                        : bossObject.transform.position.y + 1f;
                    Vector3 headPosition = new Vector3(bossObject.transform.position.x, headY,
                        bossObject.transform.position.z);
                    bossHealthText.rectTransform.position = camera.WorldToScreenPoint(headPosition);
                }
            }
        }
    }

    void CreateSkyBackdrop()
    {
        Camera camera = Camera.main;
        if (camera == null) return;

        Player playerController = GetComponent<Player>();
        skySprite = playerController != null ? playerController.bossBattleSkySprite : null;
        skySpriteIsRuntimeGenerated = false;
        if (skySprite == null)
        {
            Debug.LogError("Player의 Boss Battle Sky Sprite에 Assets/Sprites/sky.png가 연결되지 않았습니다.");
            return;
        }

        skyObject = new GameObject("Kimchi Boss Sky Background");
        SpriteRenderer renderer = skyObject.AddComponent<SpriteRenderer>();
        renderer.sprite = skySprite;
        renderer.sortingOrder = 15;
        float height = camera.orthographicSize * 2f;
        float width = height * camera.aspect;
        Bounds bounds = skySprite.bounds;
        float scaleX = width / Mathf.Max(0.01f, bounds.size.x);
        float scaleY = height / Mathf.Max(0.01f, bounds.size.y);
        skyObject.transform.position = new Vector3(camera.transform.position.x, camera.transform.position.y, 5f);
        skyObject.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        skyObject.SetActive(false);
    }

    void DrawCloud(Texture2D texture, int centerX, int centerY, int radiusX, int radiusY)
    {
        Color cloud = new Color(0.96f, 0.99f, 1f, 1f);
        DrawTextureEllipse(texture, centerX - radiusX / 2, centerY, radiusX, radiusY, cloud);
        DrawTextureEllipse(texture, centerX, centerY + 7, radiusX, radiusY + 8, cloud);
        DrawTextureEllipse(texture, centerX + radiusX / 2, centerY, radiusX, radiusY, cloud);
    }

    void DrawTextureEllipse(Texture2D texture, int cx, int cy, int rx, int ry, Color color)
    {
        for (int y = -ry; y <= ry; y++)
        for (int x = -rx; x <= rx; x++)
        {
            if ((x * x) / (float)(rx * rx) + (y * y) / (float)(ry * ry) <= 1f)
            {
                int px = cx + x;
                int py = cy + y;
                if (px >= 0 && px < texture.width && py >= 0 && py < texture.height)
                    texture.SetPixel(px, py, color);
            }
        }
    }

    void CreateBoss()
    {
        Camera camera = Camera.main;
        Vector3 position = transform.position + Vector3.right * 3f + Vector3.up * 1.0f;
        if (camera != null)
            position = camera.ViewportToWorldPoint(new Vector3(0.78f, 0.53f, Mathf.Abs(camera.transform.position.z)));
        position.z = 0f;

        bossObject = new GameObject("묵은지 대마왕");
        bossBattlePosition = position;
        bossObject.transform.position = position;
        bossRenderer = bossObject.AddComponent<SpriteRenderer>();
        bossSprite = Resources.Load<Sprite>("KimchiBoss");
        bossSpriteIsRuntimeGenerated = false;
        if (bossSprite == null)
        {
            Debug.LogWarning("Assets/Resources/KimchiBoss.png를 찾지 못해 기본 김치 보스 이미지를 사용합니다.");
            bossSprite = CreateKimchiMonsterSprite();
            bossSpriteIsRuntimeGenerated = true;
        }
        bossRenderer.sprite = bossSprite;
        bossRenderer.sortingOrder = 32;
        bossBaseColor = Color.white;

        // Fit the complete boss sprite inside the right side of the camera view.
        float bossScale = 2.5f;
        if (camera != null && bossSprite != null)
        {
            Bounds bounds = bossSprite.bounds;
            float maxWidth = (camera.orthographicSize * 2f * camera.aspect) * 0.31f;
            float maxHeight = (camera.orthographicSize * 2f) * 0.68f;
            if (bounds.size.x > 0f) bossScale = Mathf.Min(bossScale, maxWidth / bounds.size.x);
            if (bounds.size.y > 0f) bossScale = Mathf.Min(bossScale, maxHeight / bounds.size.y);
        }
        bossBattleScale = Vector3.one * bossScale;
        bossObject.transform.localScale = bossBattleScale;
        // Keep the boss hidden during the white flash and the player's sky entrance.
        bossObject.SetActive(false);
    }

    Sprite CreateKimchiMonsterSprite()
    {
        const int size = 256;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;
        texture.SetPixels(pixels);

        Color outline = new Color(0.20f, 0.045f, 0.045f, 1f);
        Color red = new Color(0.82f, 0.12f, 0.12f, 1f);
        Color redLight = new Color(1f, 0.29f, 0.19f, 1f);
        Color redDark = new Color(0.55f, 0.055f, 0.075f, 1f);
        Color leaf = new Color(0.48f, 0.72f, 0.23f, 1f);
        Color leafLight = new Color(0.78f, 0.88f, 0.38f, 1f);

        DrawEllipse(texture, 128, 116, 108, 94, outline, 0f, 0);
        DrawEllipse(texture, 128, 120, 101, 87, red, 0f, 0);
        DrawEllipse(texture, 75, 112, 48, 42, redDark, -28f, 0);
        DrawEllipse(texture, 91, 130, 49, 35, redLight, 22f, 0);
        DrawEllipse(texture, 165, 112, 50, 43, redDark, 28f, 0);
        DrawEllipse(texture, 161, 135, 49, 35, redLight, -20f, 0);
        DrawEllipse(texture, 128, 80, 74, 35, redDark, 0f, 0);
        DrawEllipse(texture, 128, 84, 64, 26, new Color(0.95f, 0.22f, 0.16f, 1f), 0f, 0);

        // Cabbage ribs and leafy crown make the silhouette read as a kimchi monster.
        DrawEllipse(texture, 128, 207, 53, 26, outline, -4f, 0);
        DrawEllipse(texture, 128, 211, 46, 19, leaf, -4f, 0);
        DrawEllipse(texture, 100, 190, 43, 17, leafLight, 30f, 0);
        DrawEllipse(texture, 156, 190, 43, 17, leaf, -30f, 0);
        DrawEllipse(texture, 67, 164, 39, 15, leaf, 55f, 0);
        DrawEllipse(texture, 190, 164, 39, 15, leafLight, -55f, 0);
        DrawEllipse(texture, 128, 174, 18, 57, new Color(0.98f, 0.72f, 0.34f, 1f), 0f, 0);

        // Garlic cloves and red chili decorations embedded in the body.
        DrawEllipse(texture, 43, 92, 22, 30, outline, -18f, 0);
        DrawEllipse(texture, 43, 94, 16, 24, new Color(0.96f, 0.86f, 0.67f, 1f), -18f, 0);
        DrawEllipse(texture, 211, 94, 22, 30, outline, 18f, 0);
        DrawEllipse(texture, 211, 96, 16, 24, new Color(0.96f, 0.86f, 0.67f, 1f), 18f, 0);
        DrawEllipse(texture, 53, 202, 12, 33, outline, -35f, 0);
        DrawEllipse(texture, 53, 205, 7, 28, new Color(0.94f, 0.12f, 0.08f, 1f), -35f, 0);
        DrawEllipse(texture, 203, 202, 12, 33, outline, 35f, 0);
        DrawEllipse(texture, 203, 205, 7, 28, new Color(0.94f, 0.12f, 0.08f, 1f), 35f, 0);

        // Angry eyes, eyebrows, and a wide shouting mouth.
        DrawEllipse(texture, 91, 143, 29, 27, outline, -8f, 0);
        DrawEllipse(texture, 91, 145, 23, 21, Color.white, -8f, 0);
        DrawEllipse(texture, 98, 144, 10, 13, new Color(0.12f, 0.035f, 0.025f, 1f), 0f, 0);
        DrawEllipse(texture, 165, 143, 29, 27, outline, 8f, 0);
        DrawEllipse(texture, 165, 145, 23, 21, Color.white, 8f, 0);
        DrawEllipse(texture, 158, 144, 10, 13, new Color(0.12f, 0.035f, 0.025f, 1f), 0f, 0);
        DrawEllipse(texture, 92, 176, 34, 9, outline, 18f, 0);
        DrawEllipse(texture, 164, 176, 34, 9, outline, -18f, 0);
        DrawEllipse(texture, 128, 94, 39, 23, outline, 0f, 0);
        DrawEllipse(texture, 128, 91, 29, 14, new Color(0.18f, 0.025f, 0.025f, 1f), 0f, 0);
        DrawEllipse(texture, 128, 103, 23, 5, new Color(1f, 0.93f, 0.76f, 1f), 0f, 0);

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    void DrawEllipse(Texture2D texture, int cx, int cy, int rx, int ry,
        Color color, float angleDegrees, int unused)
    {
        float angle = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(angle);
        float sin = Mathf.Sin(angle);
        int extent = Mathf.Max(rx, ry) + 2;
        for (int y = -extent; y <= extent; y++)
        for (int x = -extent; x <= extent; x++)
        {
            float rxp = x * cos + y * sin;
            float ryp = -x * sin + y * cos;
            float distance = (rxp * rxp) / (rx * rx) + (ryp * ryp) / (ry * ry);
            if (distance <= 1f)
            {
                int px = cx + x;
                int py = cy + y;
                if (px >= 0 && px < texture.width && py >= 0 && py < texture.height)
                    texture.SetPixel(px, py, color);
            }
        }
    }

    Sprite GetProjectileSprite()
    {
        if (projectileSprite != null) return projectileSprite;
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        Color[] pixels = new Color[32 * 32];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0f, 0f, 0f, 0f);
        texture.SetPixels(pixels);
        DrawTextureEllipse(texture, 16, 16, 13, 9, Color.white);
        texture.Apply();
        projectileSprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        return projectileSprite;
    }

    Color RandomIngredientColor()
    {
        int choice = Random.Range(0, 3);
        if (choice == 0) return new Color(0.68f, 0.9f, 0.32f, 1f);
        if (choice == 1) return new Color(1f, 0.24f, 0.12f, 1f);
        return new Color(1f, 0.9f, 0.68f, 1f);
    }

    void CreateDefeatBurst()
    {
        if (bossObject == null) return;
        // A large crimson burst marks the boss defeat.
        for (int i = 0; i < 42; i++)
        {
            GameObject piece = new GameObject("Red Kimchi Boss Defeat Burst");
            SpriteRenderer renderer = piece.AddComponent<SpriteRenderer>();
            renderer.sprite = GetProjectileSprite();
            int colorIndex = Random.Range(0, 4);
            renderer.color = colorIndex == 0
                ? new Color(1f, 0.035f, 0.045f, 1f)
                : colorIndex == 1
                    ? new Color(0.88f, 0.015f, 0.08f, 1f)
                    : colorIndex == 2
                        ? new Color(1f, 0.2f, 0.12f, 1f)
                        : new Color(1f, 0.38f, 0.3f, 1f);
            renderer.sortingOrder = 45;
            piece.transform.position = bossObject.transform.position;
            piece.transform.localScale = Vector3.one * Random.Range(0.48f, 0.9f);
            Vector2 direction = Random.insideUnitCircle.normalized;
            StartCoroutine(DefeatPieceRoutine(piece, direction * Random.Range(3.5f, 8f)));
        }
    }

    IEnumerator DefeatPieceRoutine(GameObject piece, Vector2 velocity)
    {
        float elapsed = 0f;
        while (elapsed < 0.8f && piece != null)
        {
            elapsed += Time.deltaTime;
            piece.transform.position += (Vector3)(velocity * Time.deltaTime);
            piece.transform.Rotate(0f, 0f, 500f * Time.deltaTime);
            piece.transform.localScale *= 0.985f;
            yield return null;
        }
        if (piece != null) Destroy(piece);
    }
}
