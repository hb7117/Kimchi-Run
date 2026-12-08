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

    public bool TryCollect()
    {
        if (collected) return false;
        collected = true;
        return true;
    }

    public void CancelCollect()
    {
        collected = false;
    }
}