using UnityEngine;

public class BackgroundScroll : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("How fast should the texture scroll?")]
    public float scrollSpeed;

    [Header("References")]
    public MeshRenderer meshRenderer;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        float menuSpeed = GameAudio.IsMainMenuActive ? 0.5f : Mover.SpeedMultiplier;
        float deltaTime = GameAudio.IsMainMenuActive ? Time.unscaledDeltaTime : Time.deltaTime;
        meshRenderer.material.mainTextureOffset += new Vector2(scrollSpeed * menuSpeed * deltaTime, 0);
    }
}
