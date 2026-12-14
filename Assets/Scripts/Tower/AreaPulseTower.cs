using UnityEngine;

public class AreaPulseTower : TowerBase
{
    [Header("Area Pulse Settings")]
    [Range(0f, 0.9f)]
    [SerializeField] private float slowPercent = 0.4f;
    [SerializeField] private float slowDuration = 2.5f;

    [Header("Optional Visual Effect")]
    [SerializeField] private GameObject pulseEffectPrefab;
    [SerializeField] private float effectHeightOffset = 0.5f;
    [SerializeField] private float effectScaleMultiplier = 15f;

    private float pulseCooldown = 0f;
    private Transform pulseTarget;

    protected override void Update()
    {
        pulseCooldown -= Time.deltaTime;

        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag(enemyTag);

        pulseTarget = null;
        float minDistance = range;

        Vector2 towerXZ = new Vector2(
            transform.position.x,
            transform.position.z
        );

        foreach (GameObject enemy in enemies)
        {
            if (enemy == null) continue;

            Vector2 enemyXZ = new Vector2(
                enemy.transform.position.x,
                enemy.transform.position.z
            );

            float distance = Vector2.Distance(towerXZ, enemyXZ);

            if (distance <= minDistance)
            {
                minDistance = distance;
                pulseTarget = enemy.transform;
            }
        }

        if (pulseTarget != null)
        {
            RotateTowardsTarget();

            if (pulseCooldown <= 0f)
            {
                Attack();
                pulseCooldown = 1f / Mathf.Max(0.1f, fireRate);
            }
        }
    }

    protected override void RotateTowardsTarget()
    {
        if (partToRotate == null || pulseTarget == null)
            return;

        if (partToRotate == transform)
            return;

        Vector3 direction =
            pulseTarget.position - partToRotate.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion rotation = Quaternion.LookRotation(direction);

        partToRotate.rotation = Quaternion.Slerp(
            partToRotate.rotation,
            rotation,
            turnSpeed * Time.deltaTime
        );
    }

    protected override void Attack()
    {
        if (pulseEffectPrefab != null && pulseTarget != null)
        {
            Vector3 spawnPos = firePoint != null
                ? firePoint.position
                : transform.position + Vector3.up * effectHeightOffset;

            Vector3 direction = pulseTarget.position - spawnPos;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion rotation =
                    Quaternion.LookRotation(direction);

                GameObject effect = Instantiate(
                    pulseEffectPrefab,
                    spawnPos,
                    rotation
                );

                effect.transform.localScale *= effectScaleMultiplier;

                Destroy(effect, 1.5f);
            }
        }

        GameObject[] enemies =
            GameObject.FindGameObjectsWithTag(enemyTag);

        Vector2 towerXZ = new Vector2(
            transform.position.x,
            transform.position.z
        );

        foreach (GameObject enemyObj in enemies)
        {
            if (enemyObj == null) continue;

            Vector2 enemyXZ = new Vector2(
                enemyObj.transform.position.x,
                enemyObj.transform.position.z
            );

            if (Vector2.Distance(towerXZ, enemyXZ) <= range)
            {
                Enemy enemy = enemyObj.GetComponent<Enemy>();

                if (enemy != null)
                {
                    enemy.TakeDamage(damage);

                    if (slowPercent > 0f)
                    {
                        enemy.ApplySlow(slowPercent, slowDuration);
                    }
                }
            }
        }
    }
}