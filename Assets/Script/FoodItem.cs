using UnityEngine;

public class FoodItem : MonoBehaviour
{
    public enum FoodType
    {
        Baechu,
        Garlic,
        Gochu
    }

    public FoodType foodType;
    private bool collected;
    private float collectableAfterTime;

    public void SetCollectDelay(float seconds)
    {
        collectableAfterTime = Time.time + Mathf.Max(0f, seconds);
    }

    public bool TryCollect()
    {
        if (collected || Time.time < collectableAfterTime) return false;
        collected = true;
        return true;
    }

    public void CancelCollect()
    {
        collected = false;
    }
}