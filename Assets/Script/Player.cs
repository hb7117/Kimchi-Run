using System.Collections;
using UnityEngine;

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

    void Awake()
    {
        playerSpriteRenderer = GetComponent<SpriteRenderer>();
        originalScale = transform.localScale;
        GameAudio.EnsureCreated();
    }

    void Update()
    {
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
        goldPowerRoutine = null;
    }

    void KnockAwayObstacle(GameObject obstacle)
    {
        if (obstacle == null) return;

        GameAudio.PlayObstacleSmash();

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

    void CreateHitEffect(Vector2 position)
    {
        GameObject effectObject = new GameObject("Obstacle Hit Effect");
        effectObject.SetActive(false);
        effectObject.transform.position = position;

        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.18f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, hitEffectDuration);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 0.75f;
        main.maxParticles = 70;
        main.stopAction = ParticleSystemStopAction.Destroy;

        int particleCount = Mathf.Clamp(hitParticleCount, 1, 55);
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)particleCount),
            new ParticleSystem.Burst(0.045f, (short)Mathf.Max(8, particleCount / 2))
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.95f, 0.2f), 0.18f),
                new GradientColorKey(new Color(1f, 0.42f, 0.04f), 0.62f),
                new GradientColorKey(new Color(1f, 0.08f, 0.02f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.55f, 0.8f),
            new Keyframe(1f, 0f)
        );
        size.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystemRenderer particleRenderer = effectObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sortingOrder = 30;

        effectObject.SetActive(true);
        particles.Play();
    }
}