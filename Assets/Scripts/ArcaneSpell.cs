using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArcaneSpell : MonoBehaviour
{
    // ------------------------------------------------------------------
    //  Fireball: launched from the caster's core, flies to the target
    //  point, and only deals its area damage when it lands.
    // ------------------------------------------------------------------
    private const float FireballSpeed = 9f;        // world units per second
    private const float FireballMinFlight = 0.45f; // seconds
    private const float FireballMaxFlight = 1.1f;  // seconds
    private static readonly Color FireballFxColor = new Color(1f, 0.45f, 0.1f, 0.7f);

    public static void CastFireball(Vector3 center, float radius, float damage, bool isPlayer)
    {
        ArcaneAudio.PlaySpell(SpellType.Damage);

        Vector3 target = new Vector3(center.x, center.y, 0f);
        Vector3 origin = GetFireballOrigin(target, isPlayer);

        GameObject marker = CreateTargetMarker(target, radius);

        GameObject fireballObject = new GameObject("Fireball");
        fireballObject.transform.position = origin;

        SpriteRenderer spriteRenderer = fireballObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetFireballSprite();
        spriteRenderer.sortingOrder = 10;

        ArcaneSpell spell = fireballObject.AddComponent<ArcaneSpell>();
        spell.StartCoroutine(spell.FlyFireball(origin, target, radius, damage, isPlayer, marker));
    }

    // Prefer the caster's core tower; otherwise any living friendly tower; otherwise the map edge.
    private static Vector3 GetFireballOrigin(Vector3 target, bool isPlayer)
    {
        ArcaneTower bestTower = null;
        float bestScore = float.MaxValue;
        foreach (ArcaneTower tower in Object.FindObjectsByType<ArcaneTower>())
        {
            if (!tower.IsAlive || tower.isPlayer != isPlayer) continue;
            float score = (tower.isCore ? 0f : 100f) + Mathf.Abs(tower.transform.position.x - target.x);
            if (score < bestScore)
            {
                bestScore = score;
                bestTower = tower;
            }
        }

        if (bestTower != null)
        {
            Vector3 towerPos = bestTower.transform.position;
            return new Vector3(towerPos.x, towerPos.y, 0f);
        }
        return new Vector3(target.x, isPlayer ? -5.5f : 5.5f, 0f);
    }

    private static GameObject CreateTargetMarker(Vector3 target, float radius)
    {
        GameObject markerObject = new GameObject("FireballMarker");
        markerObject.transform.position = target;
        markerObject.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);

        SpriteRenderer spriteRenderer = markerObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetCircleSprite();
        spriteRenderer.color = new Color(1f, 0.2f, 0.1f, 0.2f);
        spriteRenderer.sortingOrder = 7;
        return markerObject;
    }

    private IEnumerator FlyFireball(Vector3 from, Vector3 to, float radius, float damage, bool isPlayer, GameObject marker)
    {
        float dist = Vector3.Distance(from, to);
        float flight = Mathf.Clamp(dist / FireballSpeed, FireballMinFlight, FireballMaxFlight);
        float arcHeight = Mathf.Min(1.2f, dist * 0.12f);

        SpriteRenderer markerSr = marker != null ? marker.GetComponent<SpriteRenderer>() : null;

        float elapsed = 0f;
        float trailTimer = 0f;

        while (elapsed < flight)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flight);

            // Slight acceleration, plus a lobbed arc so it reads as flying over the field.
            float eased = Mathf.Lerp(t, t * t, 0.35f);
            float lift = Mathf.Sin(t * Mathf.PI) * arcHeight;
            transform.position = Vector3.Lerp(from, to, eased) + Vector3.up * lift;

            float s = 1.1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
            transform.localScale = new Vector3(s, s, 1f);
            transform.rotation = Quaternion.Euler(0f, 0f, elapsed * 540f);

            if (markerSr != null)
            {
                Color c = markerSr.color;
                c.a = 0.16f + 0.12f * Mathf.Sin(elapsed * 14f) + 0.1f * t;
                markerSr.color = c;
            }

            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
            {
                trailTimer = 0.03f;
                Color ember = Random.value < 0.5f ? new Color(1f, 0.6f, 0.15f, 0.9f) : new Color(0.85f, 0.2f, 0.08f, 0.8f);
                Vector3 jitter = new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.08f, 0.08f), 0f);
                SpawnEmber(transform.position + jitter, ember, Random.Range(0.18f, 0.32f), Random.Range(0.3f, 0.5f),
                           new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0f));
            }

            yield return null;
        }

        if (marker != null) Destroy(marker);

        ExplodeFireball(to, radius, damage, isPlayer);
        Destroy(gameObject);
    }

    private static void ExplodeFireball(Vector3 center, float radius, float damage, bool isPlayer)
    {
        // Damage is resolved at impact time, so units that walked out of the circle dodge it.
        List<IDamageable> targets = GetAllDamageables();
        foreach (IDamageable target in targets)
        {
            if (target.IsAlive && target.IsPlayer != isPlayer)
            {
                if (Vector2.Distance(center, target.Transform.position) <= radius)
                {
                    target.TakeDamage(damage);
                }
            }
        }

        CreateSpellVisual(center, radius, FireballFxColor, 0.5f);
        CreateSpellVisual(center, radius * 0.55f, new Color(1f, 0.9f, 0.5f, 0.9f), 0.2f);

        for (int i = 0; i < 14; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(1.5f, Mathf.Max(2f, radius * 2.5f));
            Color emberColor = Random.value < 0.5f ? new Color(1f, 0.65f, 0.2f, 1f) : new Color(0.9f, 0.25f, 0.1f, 1f);
            SpawnEmber(center, emberColor, Random.Range(0.15f, 0.3f), Random.Range(0.35f, 0.6f), velocity);
        }
    }

    private static void SpawnEmber(Vector3 position, Color color, float scale, float life, Vector3 velocity)
    {
        GameObject emberObject = new GameObject("FireEmber");
        emberObject.transform.position = position;
        emberObject.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer spriteRenderer = emberObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetCircleSprite();
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = 9;

        ArcaneSpell emberSpell = emberObject.AddComponent<ArcaneSpell>();
        emberSpell.StartCoroutine(emberSpell.AnimateEmber(life, velocity, scale));
    }

    private IEnumerator AnimateEmber(float life, Vector3 velocity, float startScale)
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Color c0 = sr != null ? sr.color : Color.white;
        float elapsed = 0f;

        while (elapsed < life)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / life);

            transform.position += velocity * Time.deltaTime;
            velocity *= Mathf.Max(0f, 1f - 2.5f * Time.deltaTime);

            float s = Mathf.Lerp(startScale, 0f, t);
            transform.localScale = new Vector3(s, s, 1f);

            if (sr != null)
            {
                Color c = c0;
                c.a = Mathf.Lerp(c0.a, 0f, t);
                sr.color = c;
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private static Sprite cachedFireballSprite;
    private static Sprite GetFireballSprite()
    {
        if (cachedFireballSprite == null)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point; // banded, pixel-art look
            float radius = size * 0.5f;
            Vector2 center = new Vector2(radius, radius);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float n = dist / radius;
                    if (n > 1f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color c;
                    if (n < 0.25f) c = new Color(1f, 0.95f, 0.65f, 1f);
                    else if (n < 0.5f) c = new Color(1f, 0.62f, 0.18f, 1f);
                    else if (n < 0.75f) c = new Color(0.9f, 0.3f, 0.08f, 1f);
                    else c = new Color(0.55f, 0.1f, 0.06f, 0.9f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            cachedFireballSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
        return cachedFireballSprite;
    }

    public static void CastHeal(Vector3 center, float radius, float healAmount, bool isPlayer)
    {
        ArcaneAudio.PlaySpell(SpellType.Heal);
        CreateSpellVisual(center, radius, new Color(0.2f, 1f, 0.4f, 0.65f), 0.7f);

        // Heal friendly units only (not towers/buildings as per rules)
        List<IDamageable> targets = GetAllDamageables();
        foreach (IDamageable target in targets)
        {
            if (target.IsAlive && target.IsPlayer == isPlayer && target.Category != TargetCategory.Building)
            {
                if (Vector2.Distance(center, target.Transform.position) <= radius)
                {
                    target.Heal(healAmount);
                }
            }
        }
    }

    private static List<IDamageable> GetAllDamageables()
    {
        List<IDamageable> damageables = new List<IDamageable>();
        foreach (ArcaneUnit unit in Object.FindObjectsByType<ArcaneUnit>())
        {
            damageables.Add(unit);
        }
        foreach (ArcaneTower tower in Object.FindObjectsByType<ArcaneTower>())
        {
            damageables.Add(tower);
        }
        return damageables;
    }

    private static void CreateSpellVisual(Vector3 center, float radius, Color color, float duration)
    {
        GameObject fxObject = new GameObject("SpellFX");
        fxObject.transform.position = center;
        fxObject.transform.localScale = Vector3.zero;

        SpriteRenderer spriteRenderer = fxObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetCircleSprite();
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = 9;

        ArcaneSpell spell = fxObject.AddComponent<ArcaneSpell>();
        spell.StartCoroutine(spell.AnimateFX(radius, duration));
    }

    private IEnumerator AnimateFX(float targetRadius, float duration)
    {
        float elapsed = 0f;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Color startCol = sr != null ? sr.color : Color.white;
        float targetScale = targetRadius * 2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float currentScale = Mathf.Lerp(0f, targetScale, Mathf.Sin(t * Mathf.PI * 0.5f));
            transform.localScale = new Vector3(currentScale, currentScale, 1f);

            if (sr != null)
            {
                Color c = startCol;
                c.a = Mathf.Lerp(startCol.a, 0f, t);
                sr.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private static Sprite cachedCircleSprite;
    private static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite == null)
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float radius = size * 0.5f;
            Vector2 center = new Vector2(radius, radius);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = dist <= radius ? Mathf.Clamp01((radius - dist) / 2f) : 0f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            }
            tex.Apply();
            cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
        return cachedCircleSprite;
    }
}
