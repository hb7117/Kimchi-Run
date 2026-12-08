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

    private int jumpCount = 0;
    private const int MaxJumpCount = 2;
    private SpriteRenderer playerSpriteRenderer;

    void Awake()
    {
        playerSpriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && jumpCount < MaxJumpCount)
        {
            PlayerRigidBody.linearVelocity = new Vector2(
                PlayerRigidBody.linearVelocity.x,
                0f
            );

            PlayerRigidBody.AddForceY(JumpForce, ForceMode2D.Impulse);
            jumpCount++;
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
        if (other.GetComponentInParent<FoodItem>() != null)
            HandleTrigger(other);
    }

    void HandleTrigger(Collider2D other)
    {
        if (other.CompareTag("Hazard"))
        {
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

        // Collect only when the visible character sprite actually touches the visible food sprite.
        SpriteRenderer foodRenderer = food.GetComponent<SpriteRenderer>();
        if (playerSpriteRenderer == null || foodRenderer == null ||
            !playerSpriteRenderer.bounds.Intersects(foodRenderer.bounds))
        {
            food.CancelCollect();
            return;
        }

        FoodCounter foodCounter = GetComponent<FoodCounter>();
        if (foodCounter != null)
            foodCounter.Collect(food.foodType);

        Destroy(food.gameObject);
    }

    void CreateHitEffect(Vector2 position)
    {
        // Configure while inactive so the system cannot start before setup is complete.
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

        // Activate only after all settings are complete, then start once.
        effectObject.SetActive(true);
        particles.Play();
    }
}
