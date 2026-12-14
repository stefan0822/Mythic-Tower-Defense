using UnityEngine;

public class TowerProjectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 35f;

    [Header("Area Damage (0 = Single Target)")]
    [SerializeField] private float explosionRadius = 0f;

    [Header("Slow Effect (Optional)")]
    [Range(0f, 0.9f)]
    [SerializeField] private float slowPercent = 0f;
    [SerializeField] private float slowDuration = 2f;

    [Header("Impact VFX (Optional)")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private float hitEffectLifetime = 2f;

    private Transform target;
    private int damage;

    public void Initialize(Transform targetTransform, int projectileDamage)
    {
        target = targetTransform;
        damage = projectileDamage;
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 direction = target.position - transform.position;
        float distanceThisFrame = speed * Time.deltaTime;

        if (direction.magnitude <= distanceThisFrame)
        {
            HitTarget();
            return;
        }

        transform.Translate(direction.normalized * distanceThisFrame, Space.World);
        transform.LookAt(target);
    }

    private void HitTarget()
    {
        if (hitEffectPrefab != null)
        {
            GameObject vfx = Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, hitEffectLifetime);
        }

        if (explosionRadius > 0f)
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRadius);
            foreach (Collider col in colliders)
            {
                if (col.CompareTag("Enemy"))
                {
                    ApplyEffects(col.transform);
                }
            }
        }
        else
        {
            ApplyEffects(target);
        }

        Destroy(gameObject);
    }

    private void ApplyEffects(Transform enemyTransform)
    {
        if (enemyTransform == null) return;

        Enemy enemy = enemyTransform.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
        }
        else
        {
            enemyTransform.SendMessage("TakeDamage", (float)damage, SendMessageOptions.DontRequireReceiver);
        }

        if (slowPercent > 0f)
        {
            enemyTransform.SendMessage("ApplySlow", new Vector2(slowPercent, slowDuration), SendMessageOptions.DontRequireReceiver);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (explosionRadius > 0f)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}