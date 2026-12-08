using UnityEngine;

public class HealthPickup : MonoBehaviour
{
    private LifeSystem lifeSystem;

    public void Initialize(LifeSystem owner)
    {
        lifeSystem = owner;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (lifeSystem == null || !other.CompareTag("Player")) return;
        lifeSystem.CollectHealthPickup(gameObject);
    }
}
