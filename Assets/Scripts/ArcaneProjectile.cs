using UnityEngine;

public class ArcaneProjectile : MonoBehaviour
{
    private Transform targetTransform;
    private IDamageable targetDamageable;
    private Vector3 lastTargetPos;
    private float damage;
    private float speed = 7f;
    private bool isPlayer;

    public static void Spawn(Vector3 startPosition, IDamageable target, float damageAmount, float projectileSpeed, Color color, bool fromPlayer)
    {
        GameObject projectileObject = new GameObject("Projectile");
        projectileObject.transform.position = startPosition;
        projectileObject.transform.localScale = new Vector3(0.2f, 0.2f, 1f);

        SpriteRenderer spriteRenderer = projectileObject.AddComponent<SpriteRenderer>();
        Texture2D whiteTexture = Texture2D.whiteTexture;
        spriteRenderer.sprite = Sprite.Create(whiteTexture, new Rect(0, 0, whiteTexture.width, whiteTexture.height), new Vector2(0.5f, 0.5f));
        spriteRenderer.color = color;
        spriteRenderer.sortingOrder = 8;

        ArcaneProjectile projectile = projectileObject.AddComponent<ArcaneProjectile>();
        projectile.targetDamageable = target;
        projectile.targetTransform = target != null ? target.Transform : null;
        projectile.lastTargetPos = target != null && target.Transform != null ? target.Transform.position : startPosition;
        projectile.damage = damageAmount;
        projectile.speed = projectileSpeed;
        projectile.isPlayer = fromPlayer;
    }

    private void Update()
    {
        if (targetTransform != null)
        {
            lastTargetPos = targetTransform.position;
        }

        transform.position = Vector3.MoveTowards(transform.position, lastTargetPos, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, lastTargetPos) <= 0.15f)
        {
            HitTarget();
        }
    }

    private void HitTarget()
    {
        if (targetDamageable != null && targetDamageable.IsAlive)
        {
            targetDamageable.TakeDamage(damage);
        }
        Destroy(gameObject);
    }
}
