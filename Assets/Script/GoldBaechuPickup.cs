using UnityEngine;

// Short-lived collectible used for the golden baechu power-up.
public class GoldBaechuPickup : MonoBehaviour
{
    private float lifeRemaining;
    private bool collected;

    public void Initialize(float lifetime)
    {
        lifeRemaining = lifetime;
    }

    void Update()
    {
        lifeRemaining -= Time.deltaTime;
        if (lifeRemaining <= 0f)
            Destroy(gameObject);
    }

    public bool TryCollect()
    {
        if (collected) return false;
        collected = true;
        return true;
    }
}