using UnityEngine;

// Soft exhaust puffs trailing behind the delivery motorcycle.
public class DeliveryExhaust : MonoBehaviour
{
    [SerializeField] private float emitInterval = 0.13f;
    [SerializeField] private float puffLifetime = 0.58f;
    [SerializeField] private float startX = 0.48f;
    [SerializeField] private float startY = -0.12f;
    [SerializeField] private float driftSpeed = 0.75f;
    [SerializeField] private float puffSize = 0.16f;

    private float nextEmitTime;
    private static Sprite puffSprite;

    private void Awake()
    {
        if (puffSprite == null)
            puffSprite = CreateSoftCircleSprite();
        nextEmitTime = Time.time;
    }

    private void Update()
    {
        if (Time.time < nextEmitTime) return;
        nextEmitTime = Time.time + emitInterval;
        EmitPuff();
    }

    private void EmitPuff()
    {
        GameObject puff = new GameObject("Exhaust Puff");
        puff.transform.SetParent(transform, false);
        puff.transform.localPosition = new Vector3(
            startX + Random.Range(-0.035f, 0.035f),
            startY + Random.Range(-0.045f, 0.045f),
            0f
        );

        SpriteRenderer renderer = puff.AddComponent<SpriteRenderer>();
        renderer.sprite = puffSprite;
        renderer.sortingOrder = 4;
        renderer.color = new Color(0.78f, 0.82f, 0.84f, 0.38f);

        float size = puffSize * Random.Range(0.75f, 1.2f);
        puff.transform.localScale = Vector3.one * size;
        ExhaustPuffMotion motion = puff.AddComponent<ExhaustPuffMotion>();
        motion.Initialize(puffLifetime, driftSpeed * Random.Range(0.8f, 1.2f),
            Random.Range(-0.12f, 0.12f));
    }

    private static Sprite CreateSoftCircleSprite()
    {
        const int resolution = 32;
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        texture.name = "Soft Exhaust Puff";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float dx = (x + 0.5f) / resolution * 2f - 1f;
                float dy = (y + 0.5f) / resolution * 2f - 1f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((1f - distance) / 0.42f);
                alpha = alpha * alpha * (3f - 2f * alpha);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, resolution, resolution),
            new Vector2(0.5f, 0.5f), resolution);
    }
}

public class ExhaustPuffMotion : MonoBehaviour
{
    private float lifetime;
    private float age;
    private float drift;
    private float verticalDrift;
    private Vector3 initialScale;
    private SpriteRenderer spriteRenderer;

    public void Initialize(float duration, float horizontalSpeed, float verticalSpeed)
    {
        lifetime = duration;
        drift = horizontalSpeed;
        verticalDrift = verticalSpeed;
        initialScale = transform.localScale;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        age += Time.deltaTime;
        float progress = Mathf.Clamp01(age / lifetime);
        transform.localPosition += new Vector3(drift, verticalDrift, 0f) * Time.deltaTime;
        transform.localScale = Vector3.Lerp(initialScale, initialScale * 2.2f, progress);

        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = 0.38f * (1f - progress);
            spriteRenderer.color = color;
        }

        if (age >= lifetime)
            Destroy(gameObject);
    }
}