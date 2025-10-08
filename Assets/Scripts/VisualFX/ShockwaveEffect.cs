using UnityEngine;

public class ShockwaveEffect : MonoBehaviour
{
    public float duration = 1f;           // How long the effect lasts
    public float maxScale = 3f;           // Max size of the ring
    public SpriteRenderer spriteRenderer; // Assign your ring sprite renderer here

    private float timer = 0f;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float progress = timer / duration;

        // Grow from scale 0 to maxScale
        float scale = Mathf.Lerp(0f, maxScale, progress);
        transform.localScale = new Vector3(scale, scale, 1f);

        // Fade out alpha from 1 to 0
        if (spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = Mathf.Lerp(1f, 0f, progress);
            spriteRenderer.color = c;
        }

        // Destroy when done
        if (timer >= duration)
            Destroy(gameObject);
    }
}
