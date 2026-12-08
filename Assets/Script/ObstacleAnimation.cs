using UnityEngine;

// Adds a subtle running/bouncing feel without moving the obstacle collider.
[RequireComponent(typeof(SpriteRenderer))]
public class ObstacleAnimation : MonoBehaviour
{
    [SerializeField] private float bounceHeight = 0.045f;
    [SerializeField] private float bounceSpeed = 8f;
    [SerializeField] private float tiltAngle = 3f;

    private Transform visual;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float phase;

    private void Awake()
    {
        SpriteRenderer original = GetComponent<SpriteRenderer>();
        GameObject visualObject = new GameObject("AnimatedVisual");
        visual = visualObject.transform;
        visual.SetParent(transform, false);
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = Vector3.one;

        SpriteRenderer animatedRenderer = visualObject.AddComponent<SpriteRenderer>();
        animatedRenderer.sprite = original.sprite;
        animatedRenderer.color = original.color;
        animatedRenderer.sharedMaterial = original.sharedMaterial;
        animatedRenderer.sortingLayerID = original.sortingLayerID;
        animatedRenderer.sortingOrder = original.sortingOrder;
        animatedRenderer.flipX = original.flipX;
        animatedRenderer.flipY = original.flipY;
        original.enabled = false;

        phase = Random.Range(0f, Mathf.PI * 2f);
        startPosition = visual.localPosition;
        startRotation = visual.localRotation;
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.time * bounceSpeed + phase);
        visual.localPosition = startPosition + Vector3.up * (Mathf.Abs(wave) * bounceHeight);
        visual.localRotation = startRotation * Quaternion.Euler(0f, 0f, wave * tiltAngle);
    }
}
