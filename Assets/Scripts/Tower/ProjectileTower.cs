using UnityEngine;

public class ProjectileTower : TowerBase
{
    [Header("Projectile Settings")]
    [SerializeField] private GameObject projectilePrefab;

    [Header("Optional Character Animator")]
    [SerializeField] private Animator characterAnimator;

    private void Awake()
    {
        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>();
    }

    protected override void Attack()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning($"{towerName}: Lipseste projectilePrefab!");
            return;
        }

        if (characterAnimator != null)
        {
            characterAnimator.SetTrigger("Shoot");
        }

        Vector3 spawnPos = firePoint != null
            ? firePoint.position
            : transform.position + Vector3.up * 2f;

        GameObject projectileObj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        TowerProjectile projectile = projectileObj.GetComponent<TowerProjectile>();

        if (projectile != null)
        {
            projectile.Initialize(target, damage);
        }
    }
}