using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("Settings")]
    public float JumpForce;

    [Header("References")]
    public Rigidbody2D PlayerRigidBody;
    public Animator PlayerAnimator;

    [Header("Hit Effect")]
    public int hitParticleCount = 22;
    public float hitEffectDuration = 0.55f;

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
        // Keep the object inactive while configuring the ParticleSystem.
        // This prevents its default play-on-awake behavior from starting playback
        // before duration and the other modules have been configured.
        GameObject effectObject = new GameObject("Obstacle Hit Effect");
        effectObject.SetActive(false);
        effectObject.transform.position = position;

        ParticleSystem particles = effectObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.12f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, hitEffectDuration);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 1.1f;
        main.maxParticles = 40;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Clamp(hitParticleCount, 1, 40))
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;

        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.75f, 0.15f), 0.25f),
                new GradientColorKey(new Color(1f, 0.2f, 0.05f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.7f, 0.75f),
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
