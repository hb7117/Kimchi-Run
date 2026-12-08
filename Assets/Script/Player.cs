using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("Settings")]
    public float JumpForce;

    [Header("References")]
    public Rigidbody2D PlayerRigidBody;
    public Animator PlayerAnimator;

    private int jumpCount = 0;
    private const int MaxJumpCount = 2;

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
        // A second check helps catch fast-moving food that enters an overlap late.
        if (other.GetComponentInParent<FoodItem>() != null)
            HandleTrigger(other);
    }

    void HandleTrigger(Collider2D other)
    {
        if (other.CompareTag("Hazard"))
        {
            LifeSystem lifeSystem = GetComponent<LifeSystem>();
            if (lifeSystem != null) lifeSystem.TakeDamage();
            return;
        }

        FoodItem food = other.GetComponentInParent<FoodItem>();
        if (food != null && food.TryCollect())
        {
            FoodCounter foodCounter = GetComponent<FoodCounter>();
            if (foodCounter != null)
                foodCounter.Collect(food.foodType);

            Destroy(food.gameObject);
        }
    }
}