using System.Collections.Generic;
using UnityEngine;

public static class ArcaneVisuals
{
    private static Sprite shadowSprite;
    private static readonly Dictionary<string, Sprite[]> frameCache = new Dictionary<string, Sprite[]>();

    public static Sprite LoadSpriteSafe(string path)
    {
#if UNITY_EDITOR
        Texture2D texture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null)
        {
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        Sprite loadedSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (loadedSprite != null) return loadedSprite;

        Object[] assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
        if (assets != null && assets.Length > 0)
        {
            Sprite bestSprite = null;
            float maxArea = -1f;
            foreach (var asset in assets)
            {
                if (asset is Sprite candidateSprite)
                {
                    float area = candidateSprite.rect.width * candidateSprite.rect.height;
                    if (area > maxArea)
                    {
                        maxArea = area;
                        bestSprite = candidateSprite;
                    }
                }
            }
            if (bestSprite != null) return bestSprite;
        }
#endif
        return null;
    }

    public static string GetFolderForUnit(string unitId)
    {
        switch (unitId.ToLower())
        {
            case "knight":
            case "warrior":
                return "warrior";
            case "archer":
                return "archer";
            case "golem":
                return "golem";
            case "drone":
                return "drone";
            default:
                return unitId.ToLower();
        }
    }

    public static Sprite[] GetUnitAnimationFrames(string unitId, string actionPrefix, bool isPlayer)
    {
        string folder = GetFolderForUnit(unitId);
        string side = isPlayer ? "from" : "to";
        string cacheKey = $"{folder}_{actionPrefix}_{side}";

        if (frameCache.TryGetValue(cacheKey, out Sprite[] cached) && cached != null && cached.Length > 0 && cached[0] != null)
        {
            return cached;
        }

        string path1 = $"Assets/Sprites/cards/{folder}/{actionPrefix}_{side}_1.png";
        string path2 = $"Assets/Sprites/cards/{folder}/{actionPrefix}_{side}_2.png";

        Sprite frame1 = LoadSpriteSafe(path1);
        Sprite frame2 = LoadSpriteSafe(path2);

        if (frame1 != null && frame2 != null)
        {
            Sprite[] frames = new Sprite[] { frame1, frame2 };
            frameCache[cacheKey] = frames;
            return frames;
        }
        else if (frame1 != null)
        {
            Sprite[] frames = new Sprite[] { frame1, frame1 };
            frameCache[cacheKey] = frames;
            return frames;
        }
        else if (frame2 != null)
        {
            Sprite[] frames = new Sprite[] { frame2, frame2 };
            frameCache[cacheKey] = frames;
            return frames;
        }

        return null;
    }

    public static Sprite[] GetUnitWalkFrames(string unitId, bool isPlayer) => GetUnitAnimationFrames(unitId, "run", isPlayer);
    public static Sprite[] GetUnitAttackFrames(string unitId, bool isPlayer) => GetUnitAnimationFrames(unitId, "attack", isPlayer);
    public static Sprite[] GetUnitDeathFrames(string unitId, bool isPlayer) => GetUnitAnimationFrames(unitId, "die", isPlayer);
    public static Sprite[] GetGolemWalkFrames(bool isPlayer) => GetUnitWalkFrames("golem", isPlayer);

    public static Sprite GetShadowSprite()
    {
        if (shadowSprite == null)
            shadowSprite = GenerateShadowTexture(64, 32);
        return shadowSprite;
    }

    public static Sprite GetUnitSprite(string unitId, bool isPlayer)
    {
        Sprite[] walk = GetUnitWalkFrames(unitId, isPlayer);
        if (walk != null && walk.Length > 0 && walk[0] != null)
            return walk[0];

        return GetFallbackSprite(isPlayer ? new Color(0.2f, 0.7f, 1f) : new Color(1f, 0.3f, 0.35f));
    }

    public static void ApplyUnitVisuals(ArcaneUnit unit, string unitId, bool isPlayer)
    {
        Sprite[] walk = GetUnitWalkFrames(unitId, isPlayer);
        Sprite[] attack = GetUnitAttackFrames(unitId, isPlayer);
        Sprite[] die = GetUnitDeathFrames(unitId, isPlayer);

        unit.walkFrames = walk;
        unit.attackFrames = attack;
        unit.deathFrames = die;
        unit.frameDuration = 0.28f;

        SpriteRenderer unitRenderer = unit.GetComponent<SpriteRenderer>();
        if (unitRenderer != null)
        {
            if (walk != null && walk.Length > 0 && walk[0] != null)
                unitRenderer.sprite = walk[0];
            else
                unitRenderer.sprite = GetUnitSprite(unitId, isPlayer);

            unitRenderer.color = Color.white;
            unitRenderer.sortingOrder = unit.category == TargetCategory.Air ? 6 : 3;
        }

        // Soft ground shadow
        Transform existingShadow = unit.transform.Find("Shadow");
        if (existingShadow == null)
        {
            GameObject shadowObject = new GameObject("Shadow");
            shadowObject.transform.SetParent(unit.transform, false);
            float shadowY = unit.category == TargetCategory.Air ? -0.7f : -0.38f;
            shadowObject.transform.localPosition = new Vector3(0, shadowY, 0);

            SpriteRenderer shadowRenderer = shadowObject.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = GetShadowSprite();
            shadowRenderer.sortingOrder = 1;
            shadowObject.transform.localScale = new Vector3(0.9f, 0.54f, 1f);
        }
    }

    private static Sprite GetFallbackSprite(Color color)
    {
        Texture2D whiteTexture = Texture2D.whiteTexture;
        return Sprite.Create(whiteTexture, new Rect(0, 0, whiteTexture.width, whiteTexture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite GenerateShadowTexture(int width, int height)
    {
        Texture2D shadowTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        shadowTexture.filterMode = FilterMode.Bilinear;
        float radiusX = width * 0.5f;
        float radiusY = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float normalizedX = (x - radiusX) / radiusX;
                float normalizedY = (y - radiusY) / radiusY;
                float distSquared = normalizedX * normalizedX + normalizedY * normalizedY;
                if (distSquared <= 1f)
                {
                    float alpha = Mathf.SmoothStep(0.45f, 0f, Mathf.Sqrt(distSquared));
                    shadowTexture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                }
                else
                {
                    shadowTexture.SetPixel(x, y, Color.clear);
                }
            }
        }
        shadowTexture.Apply();
        return Sprite.Create(shadowTexture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 64f);
    }
}
