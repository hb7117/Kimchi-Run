using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class Player : MonoBehaviour
{
    [Header("Settings")]
    public float JumpForce;

    [Header("References")]
    public Rigidbody2D PlayerRigidBody;
    public Animator PlayerAnimator;

    [Header("Hit Effect")]
    public int hitParticleCount = 38;
    public float hitEffectDuration = 0.75f;

    [Header("Gold Baechu Power")]
    public float goldPowerScale = 3.33f;
    public float goldPowerDuration = 7f;
    public float obstacleKnockbackForce = 9f;

    private int jumpCount = 0;
    private const int MaxJumpCount = 2;
    private SpriteRenderer playerSpriteRenderer;
    private Vector3 originalScale;
    private bool goldPowerActive;
    private Coroutine goldPowerRoutine;
    private ParticleSystem goldAuraParticles;
    private Coroutine cameraShakeRoutine;
    private float jumpInputBlockedUntil;

    public void BlockJumpFor(float duration)
    {
        jumpInputBlockedUntil = Mathf.Max(jumpInputBlockedUntil, Time.unscaledTime + duration);
    }

    void Awake()
    {
        playerSpriteRenderer = GetComponent<SpriteRenderer>();
        originalScale = transform.localScale;
        GameAudio.EnsureCreated();
        CreateGoldAura();
    }

    void Update()
    {
        if (Time.unscaledTime < jumpInputBlockedUntil) return;

        // A mouse click used to press a UI button (such as RESUME) must not also jump.
        if (Input.GetMouseButtonDown(0) && EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        if ((Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) && jumpCount < MaxJumpCount)
        {
            PlayerRigidBody.linearVelocity = new Vector2(
                PlayerRigidBody.linearVelocity.x,
                0f
            );

            PlayerRigidBody.AddForceY(JumpForce, ForceMode2D.Impulse);
            jumpCount++;
            GameAudio.PlayJump();
            PlayerAnimator.SetInteger("State", 1);
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.name == "Platform")
        {
            if (jumpCount > 0)
                PlayerAnimator.SetInteger("State", 2);

            jumpCount = 0;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleTrigger(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.GetComponentInParent<FoodItem>() != null ||
            other.GetComponentInParent<GoldBaechuPickup>() != null)
            HandleTrigger(other);
    }

    void HandleTrigger(Collider2D other)
    {
        GoldBaechuPickup goldPickup = other.GetComponentInParent<GoldBaechuPickup>();
        if (goldPickup != null && goldPickup.TryCollect())
        {
            ActivateGoldPower();
            Destroy(goldPickup.gameObject);
            return;
        }

        if (other.CompareTag("Hazard"))
        {
            if (goldPowerActive)
            {
                KnockAwayObstacle(other.gameObject);
                return;
            }

            // Lose one carried food item on every obstacle contact,
            // independently of the health damage cooldown.
            FoodCounter droppedFoodCounter = GetComponent<FoodCounter>();
            if (droppedFoodCounter != null)
                droppedFoodCounter.DropRandomItem();

            LifeSystem lifeSystem = GetComponent<LifeSystem>();
            if (lifeSystem != null && lifeSystem.TakeDamage())
            {
                Vector2 impactPoint = other.ClosestPoint(transform.position);
                CreateHitEffect(impactPoint);
            }
            return;
        }

        FoodItem food = other.GetComponentInParent<FoodItem>();
        if (food == null || !food.TryCollect())
            return;

        SpriteRenderer foodRenderer = food.GetComponent<SpriteRenderer>();
        if (playerSpriteRenderer == null || foodRenderer == null ||
            !playerSpriteRenderer.bounds.Intersects(foodRenderer.bounds))
        {
            food.CancelCollect();
            return;
        }

        GameAudio.PlayPickup();
        CreateFoodPickupEffect(foodRenderer.bounds.center, food.foodType);
        FoodCounter foodCounter = GetComponent<FoodCounter>();
        if (foodCounter != null)
            foodCounter.Collect(food.foodType);

        Destroy(food.gameObject);
    }

    void ActivateGoldPower()
    {
        if (goldPowerRoutine != null)
            StopCoroutine(goldPowerRoutine);

        goldPowerRoutine = StartCoroutine(GoldPowerRoutine());
    }

    IEnumerator GoldPowerRoutine()
    {
        goldPowerActive = true;
        GameAudio.PlayGoldGrow();
        if (goldAuraParticles != null)
        {
            goldAuraParticles.Play(true);
            ParticleSystem.EmissionModule auraEmission = goldAuraParticles.emission;
            auraEmission.enabled = true;
            goldAuraParticles.Emit(22);
        }

        // Growth and shrink animations are included in the total 7-second power duration.
        const float transitionDuration = 0.6f;
        float holdDuration = Mathf.Max(0f, goldPowerDuration - transitionDuration * 2f);
        float elapsed = 0f;

        // Smoothly grow to the powered-up size.
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float eased = t * t * (3f - 2f * t);
            transform.localScale = Vector3.Lerp(originalScale, originalScale * goldPowerScale, eased);
            yield return null;
        }

        transform.localScale = originalScale * goldPowerScale;
        GameAudio.PlayGoldFullPower();
        yield return new WaitForSeconds(holdDuration);

        // Smoothly return to the original size before the 7-second effect ends.
        GameAudio.PlayGoldShrink();
        elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / transitionDuration);
            float eased = t * t * (3f - 2f * t);
            transform.localScale = Vector3.Lerp(originalScale * goldPowerScale, originalScale, eased);
            yield return null;
        }

        transform.localScale = originalScale;
        goldPowerActive = false;
        if (goldAuraParticles != null)
        {
            ParticleSystem.EmissionModule auraEmission = goldAuraParticles.emission;
            auraEmission.enabled = false;
            goldAuraParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        goldPowerRoutine = null;
    }

    void KnockAwayObstacle(GameObject obstacle)
    {
        if (obstacle == null) return;

        GameAudio.PlayObstacleSmash();
        StartCameraShake();

        Collider2D obstacleCollider = obstacle.GetComponent<Collider2D>();
        if (obstacleCollider != null)
            obstacleCollider.enabled = false;

        Mover mover = obstacle.GetComponent<Mover>();
        if (mover != null) mover.enabled = false;

        ObstacleAnimation animation = obstacle.GetComponent<ObstacleAnimation>();
        if (animation != null) animation.enabled = false;

        DeliveryExhaust exhaust = obstacle.GetComponent<DeliveryExhaust>();
        if (exhaust != null) exhaust.enabled = false;

        Rigidbody2D obstacleBody = obstacle.GetComponent<Rigidbody2D>();
        if (obstacleBody == null)
            obstacleBody = obstacle.AddComponent<Rigidbody2D>();

        obstacleBody.bodyType = RigidbodyType2D.Dynamic;
        obstacleBody.gravityScale = 1.5f;
        obstacleBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        obstacleBody.linearVelocity = new Vector2(
            Random.Range(6f, 9f),
            Random.Range(5f, 8f)
        );
        obstacleBody.angularVelocity = Random.Range(-600f, 600f);

        Destroy(obstacle, 2f);
    }

    void CreateGoldAura()
    {
        GameObject auraObject = new GameObject("Golden Power Aura");
        auraObject.transform.SetParent(transform, false);
        auraObject.transform.localPosition = Vector3.zero;
        auraObject.transform.localRotation = Quaternion.identity;

        goldAuraParticles = auraObject.AddComponent<ParticleSystem>();
        // Newly added particle systems may begin playing before runtime settings are applied.
        // Stop and clear first so changing duration is always safe.
        goldAuraParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = goldAuraParticles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.72f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 2.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.19f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.82f, 0.12f, 0.95f),
            new Color(1f, 0.98f, 0.55f, 0.8f));
        main.maxParticles = 180;

        ParticleSystem.EmissionModule emission = goldAuraParticles.emission;
        emission.rateOverTime = 30f;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = goldAuraParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.78f;
        shape.arc = 360f;

        ParticleSystem.ColorOverLifetimeModule color = goldAuraParticles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.35f), 0f),
                new GradientColorKey(new Color(1f, 0.62f, 0.05f), 0.65f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.95f, 0.15f),
                new GradientAlphaKey(0.7f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = goldAuraParticles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

        ParticleSystemRenderer particleRenderer = auraObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sortingOrder = 9;
    }

    void StartCameraShake()
    {
        if (cameraShakeRoutine != null)
            StopCoroutine(cameraShakeRoutine);
        cameraShakeRoutine = StartCoroutine(CameraShakeRoutine());
    }

    IEnumerator CameraShakeRoutine()
    {
        Camera targetCamera = Camera.main;
        if (targetCamera == null)
        {
            cameraShakeRoutine = null;
            yield break;
        }

        Transform cameraTransform = targetCamera.transform;
        Vector3 originalPosition = cameraTransform.localPosition;
        const float duration = 0.16f;
        const float strength = 0.13f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float fade = 1f - Mathf.Clamp01(elapsed / duration);
            Vector2 offset = Random.insideUnitCircle * strength * fade;
            cameraTransform.localPosition = originalPosition + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }

        cameraTransform.localPosition = originalPosition;
        cameraShakeRoutine = null;
    }

    void CreateFoodPickupEffect(Vector3 position, FoodItem.FoodType foodType)
    {
        GameObject effectObject = new GameObject("Food Pickup Sparkle");
        effectObject.transform.position = position;

        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.38f, 0.68f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 5.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.23f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = -0.08f;
        main.maxParticles = 48;
        main.stopAction = ParticleSystemStopAction.Destroy;

        Color mainColor;
        Color highlightColor;
        switch (foodType)
        {
            case FoodItem.FoodType.Garlic:
                mainColor = new Color(1f, 0.78f, 0.22f);
                highlightColor = new Color(1f, 0.98f, 0.72f);
                break;
            case FoodItem.FoodType.Gochu:
                mainColor = new Color(1f, 0.18f, 0.08f);
                highlightColor = new Color(1f, 0.82f, 0.24f);
                break;
            default:
                mainColor = new Color(0.22f, 1f, 0.18f);
                highlightColor = new Color(0.92f, 1f, 0.55f);
                break;
        }

        main.startColor = new ParticleSystem.MinMaxGradient(mainColor, highlightColor);

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 30)
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        // Repeated alpha peaks make every spark visibly blink several times.
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(highlightColor, 0f),
                new GradientColorKey(mainColor, 0.5f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0.12f, 0.28f),
                new GradientAlphaKey(1f, 0.43f),
                new GradientAlphaKey(0.16f, 0.59f),
                new GradientAlphaKey(1f, 0.76f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve blinkCurve = new AnimationCurve(
            new Keyframe(0f, 0.15f),
            new Keyframe(0.12f, 1.35f),
            new Keyframe(0.28f, 0.35f),
            new Keyframe(0.43f, 1.2f),
            new Keyframe(0.6f, 0.3f),
            new Keyframe(0.77f, 1.05f),
            new Keyframe(1f, 0f));
        size.size = new ParticleSystem.MinMaxCurve(1f, blinkCurve);

        ParticleSystemRenderer particleRenderer = effectObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.sortingOrder = 25;

        // Use the URP particle shader explicitly; the missing default particle shader caused purple particles.
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Sprites/Default");

        if (particleShader != null)
        {
            Material particleMaterial = new Material(particleShader);
            particleMaterial.name = "Food Pickup Sparkle Material";
            if (particleMaterial.HasProperty("_BaseColor"))
                particleMaterial.SetColor("_BaseColor", Color.white);
            if (particleMaterial.HasProperty("_Color"))
                particleMaterial.SetColor("_Color", Color.white);
            particleRenderer.material = particleMaterial;
        }

        particles.Play();
    }

    void CreateHitEffect(Vector2 position)
    {
        // Layer 1: a sharp white/yellow impact flash that bursts outward.
        GameObject sparkObject = new GameObject("Obstacle Impact Sparks");
        sparkObject.transform.position = position;
        ParticleSystem sparks = sparkObject.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule sparkMain = sparks.main;
        sparkMain.playOnAwake = false;
        sparkMain.loop = false;
        sparkMain.duration = 0.12f;
        sparkMain.simulationSpace = ParticleSystemSimulationSpace.World;
        sparkMain.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
        sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
        sparkMain.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.2f);
        sparkMain.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        sparkMain.gravityModifier = 0.45f;
        sparkMain.maxParticles = 100;
        sparkMain.stopAction = ParticleSystemStopAction.Destroy;
        sparkMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.98f, 0.78f, 1f),
            new Color(1f, 0.42f, 0.06f, 1f));

        ParticleSystem.EmissionModule sparkEmission = sparks.emission;
        sparkEmission.rateOverTime = 0f;
        int count = Mathf.Clamp(hitParticleCount, 24, 65);
        sparkEmission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)count),
            new ParticleSystem.Burst(0.055f, (short)Mathf.Max(12, count / 2))
        });

        ParticleSystem.ShapeModule sparkShape = sparks.shape;
        sparkShape.enabled = true;
        sparkShape.shapeType = ParticleSystemShapeType.Cone;
        sparkShape.angle =  18f;
        sparkShape.radius = 0.08f;
        sparkShape.arc = 360f;

        ParticleSystem.ColorOverLifetimeModule sparkColor = sparks.colorOverLifetime;
        sparkColor.enabled = true;
        Gradient sparkGradient = new Gradient();
        sparkGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.9f, 0.18f), 0.28f),
                new GradientColorKey(new Color(1f, 0.28f, 0.025f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.45f),
                new GradientAlphaKey(0f, 1f)
            });
        sparkColor.color = new ParticleSystem.MinMaxGradient(sparkGradient);

        ParticleSystem.SizeOverLifetimeModule sparkSize = sparks.sizeOverLifetime;
        sparkSize.enabled = true;
        sparkSize.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 1.25f), new Keyframe(0.35f, 0.8f), new Keyframe(1f, 0f)));

        ParticleSystemRenderer sparkRenderer = sparkObject.GetComponent<ParticleSystemRenderer>();
        sparkRenderer.renderMode = ParticleSystemRenderMode.StretchedBillboard;
        sparkRenderer.velocityScale = 0.18f;
        sparkRenderer.lengthScale = 2.2f;
        sparkRenderer.sortingOrder = 32;
        AssignImpactParticleMaterial(sparkRenderer, "Obstacle Impact Spark Material");
        sparks.Play();

        // Layer 2: a fast circular shockwave makes the hit read as a solid impact.
        GameObject ringObject = new GameObject("Obstacle Impact Shockwave");
        ringObject.transform.position = position;
        ParticleSystem ring = ringObject.AddComponent<ParticleSystem>();
        ring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule ringMain = ring.main;
        ringMain.playOnAwake = false;
        ringMain.loop = false;
        ringMain.duration = 0.08f;
        ringMain.simulationSpace = ParticleSystemSimulationSpace.World;
        ringMain.startLifetime = 0.28f;
        ringMain.startSpeed = 2.6f;
        ringMain.startSize = 0.13f;
        ringMain.startColor = new Color(1f, 0.96f, 0.55f, 1f);
        ringMain.maxParticles = 32;
        ringMain.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule ringEmission = ring.emission;
        ringEmission.rateOverTime = 0f;
        ringEmission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 22) });

        ParticleSystem.ShapeModule ringShape = ring.shape;
        ringShape.enabled = true;
        ringShape.shapeType = ParticleSystemShapeType.Circle;
        ringShape.radius = 0.12f;
        ringShape.arc = 360f;

        ParticleSystem.ColorOverLifetimeModule ringColor = ring.colorOverLifetime;
        ringColor.enabled = true;
        Gradient ringGradient = new Gradient();
        ringGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.65f, 0.08f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.8f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        ringColor.color = new ParticleSystem.MinMaxGradient(ringGradient);

        ParticleSystem.SizeOverLifetimeModule ringSize = ring.sizeOverLifetime;
        ringSize.enabled = true;
        ringSize.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.35f, 1.8f), new Keyframe(1f, 0f)));

        ParticleSystemRenderer ringRenderer = ringObject.GetComponent<ParticleSystemRenderer>();
        ringRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        ringRenderer.sortingOrder = 31;
        AssignImpactParticleMaterial(ringRenderer, "Obstacle Impact Flash Material");
        ring.Play();
    }

    void AssignImpactParticleMaterial(ParticleSystemRenderer particleRenderer, string materialName)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        if (shader == null) return;

        Material material = new Material(shader);
        material.name = materialName;
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", Color.white);
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);
        particleRenderer.material = material;
    }}