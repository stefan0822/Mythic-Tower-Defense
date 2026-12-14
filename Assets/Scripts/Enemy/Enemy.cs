using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Stats")]
    public float maxHealth = 100f;
    [Range(0f, 0.85f)]
    [Tooltip("Procent de reducere a damage-ului primit (ex. 0.35 = 35% rezistenta)")]
    public float armorPercent = 0f;
    public float moveSpeed = 18f;
    public float rotationSpeed = 10f;
    public int goldReward = 15;
    public int damageToBase = 1;

    [Header("Air / Ground & Lane")]
    public bool isFlying = false;
    public float flyHeight = 4.5f;
    public float laneLateralOffset = 0f; // -1.3f (stanga), 0f (centru), +1.3f (dreapta)

    private float currentHealth;
    private float slowMultiplier = 1f;
    private float slowTimer = 0f;
    private bool isDead = false;
    private float flyBobSeed;

    private WaypointPath path;
    private int currentWaypointIndex = 0;

    private void Awake()
    {
        currentHealth = maxHealth;
        gameObject.tag = "Enemy";
        flyBobSeed = Random.Range(0f, 10f);
    }

    public void SetPath(WaypointPath assignedPath)
    {
        SetPath(assignedPath, 0f);
    }

    public void SetPath(WaypointPath assignedPath, float lateralOffset)
    {
        path = assignedPath;
        laneLateralOffset = lateralOffset;
        currentWaypointIndex = 0;
        currentHealth = maxHealth;
        isDead = false;

        if (path != null && path.waypoints != null && path.waypoints.Length > 0)
        {
            Vector3 startPos = GetLaneWaypointPosition(0);
            transform.position = startPos;

            if (path.waypoints.Length > 1)
            {
                Vector3 firstDir = GetLaneWaypointPosition(1) - transform.position;
                firstDir.y = 0f;
                if (firstDir.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.LookRotation(firstDir);
                }
            }
        }
    }

    private Vector3 GetLaneWaypointPosition(int index)
    {
        Vector3 basePos = path.waypoints[index].position;

        // Calculam directia drumului ca sa deplasam lateral pe 1, 2 sau 3 randuri
        Vector3 forward = Vector3.forward;
        if (index < path.waypoints.Length - 1)
            forward = (path.waypoints[index + 1].position - basePos);
        else if (index > 0)
            forward = (basePos - path.waypoints[index - 1].position);

        forward.y = 0f;
        if (forward.sqrMagnitude > 0.001f)
            forward.Normalize();
        else
            forward = Vector3.forward;

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 result = basePos + right * laneLateralOffset;

        if (isFlying)
            result.y = basePos.y + flyHeight;

        return result;
    }

    private void Update()
    {
        if (isDead || path == null || path.waypoints == null || path.waypoints.Length == 0)
            return;

        if (slowTimer > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f)
            {
                slowMultiplier = 1f;
            }
        }

        MoveAlongPath();
    }

    private void MoveAlongPath()
    {
        if (currentWaypointIndex >= path.waypoints.Length)
        {
            ReachEnd();
            return;
        }

        Vector3 rawTarget = GetLaneWaypointPosition(currentWaypointIndex);
        float desiredY = isFlying
            ? rawTarget.y + Mathf.Sin((Time.time + flyBobSeed) * 3.5f) * 0.25f
            : transform.position.y;

        Vector3 targetPos = new Vector3(rawTarget.x, desiredY, rawTarget.z);
        Vector3 flatDir = new Vector3(rawTarget.x - transform.position.x, 0f, rawTarget.z - transform.position.z);

        float step = moveSpeed * slowMultiplier * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, targetPos, step);

        if (flatDir.sqrMagnitude > 0.01f)
        {
            Quaternion lookRot = Quaternion.LookRotation(flatDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, rotationSpeed * Time.deltaTime);
        }

        if (flatDir.magnitude < 0.35f)
        {
            currentWaypointIndex++;
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        float effectiveDamage = amount * (1f - Mathf.Clamp(armorPercent, 0f, 0.85f));
        currentHealth -= Mathf.Max(1f, effectiveDamage);
        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public void ApplySlow(float slowPercent, float duration = 2f)
    {
        slowMultiplier = Mathf.Clamp(1f - slowPercent, 0.1f, 1f);
        slowTimer = Mathf.Max(slowTimer, duration);
    }

    public void ApplySlow(Vector2 slowData)
    {
        ApplySlow(slowData.x, slowData.y);
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.AddGold(goldReward);
        }

        Destroy(gameObject);
    }

    private void ReachEnd()
    {
        if (isDead) return;
        isDead = true;

        if (GameHealthManager.Instance != null)
        {
            GameHealthManager.Instance.LoseLives(damageToBase);
        }

        Destroy(gameObject);
    }
}