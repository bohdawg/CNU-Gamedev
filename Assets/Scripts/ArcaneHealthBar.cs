using UnityEngine;

public class ArcaneHealthBar : MonoBehaviour
{
    private Transform fillTransform;
    private SpriteRenderer fillRenderer;
    private float maxHp = 100f;
    private float currentHp = 100f;
    private float initialWidth = 1f;

    public static ArcaneHealthBar Create(Transform parent, float offsetY, float width, float height, Color fillColor)
    {
        GameObject barObject = new GameObject("HealthBar");
        barObject.transform.SetParent(parent, false);
        barObject.transform.localPosition = new Vector3(0, offsetY, 0);

        // Outer Dark Border (Gives crisp, high-definition contrast)
        GameObject borderObject = new GameObject("Border");
        borderObject.transform.SetParent(barObject.transform, false);
        borderObject.transform.localScale = new Vector3(width + 0.02f, height + 0.015f, 1f);
        SpriteRenderer borderRenderer = borderObject.AddComponent<SpriteRenderer>();
        borderRenderer.sprite = GetDefaultSprite();
        borderRenderer.color = new Color(0.02f, 0.02f, 0.04f, 0.95f);
        borderRenderer.sortingOrder = 21;

        // Dark Background (Empty HP)
        GameObject backgroundObject = new GameObject("BG");
        backgroundObject.transform.SetParent(barObject.transform, false);
        backgroundObject.transform.localScale = new Vector3(width, height, 1f);
        SpriteRenderer backgroundRenderer = backgroundObject.AddComponent<SpriteRenderer>();
        backgroundRenderer.sprite = GetDefaultSprite();
        backgroundRenderer.color = new Color(0.12f, 0.12f, 0.15f, 0.9f);
        backgroundRenderer.sortingOrder = 22;

        // Health Fill
        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(barObject.transform, false);
        fillObject.transform.localScale = new Vector3(width, height, 1f);
        SpriteRenderer fillSpriteRenderer = fillObject.AddComponent<SpriteRenderer>();
        fillSpriteRenderer.sprite = GetDefaultSprite();
        fillSpriteRenderer.color = fillColor;
        fillSpriteRenderer.sortingOrder = 23;

        ArcaneHealthBar healthBar = barObject.AddComponent<ArcaneHealthBar>();
        healthBar.fillTransform = fillObject.transform;
        healthBar.fillRenderer = fillSpriteRenderer;
        healthBar.initialWidth = width;
        return healthBar;
    }

    public void SetHealth(float current, float max)
    {
        maxHp = Mathf.Max(1f, max);
        currentHp = Mathf.Clamp(current, 0f, maxHp);

        if (fillTransform != null)
        {
            float percent = currentHp / maxHp;
            fillTransform.localScale = new Vector3(initialWidth * percent, fillTransform.localScale.y, 1f);
            float shift = (initialWidth * (1f - percent)) * 0.5f;
            fillTransform.localPosition = new Vector3(-shift, 0f, 0f);
        }
    }

    private static Sprite GetDefaultSprite()
    {
        Texture2D tex = Texture2D.whiteTexture;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f);
    }
}
