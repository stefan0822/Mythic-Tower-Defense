using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaserTower : TowerBase
{
    [Header("Chain Laser Settings")]
    [SerializeField] private GameObject laserBeamPrefab;
    [SerializeField] private Transform turretYaw;      // Tun_Laser (rotire orizontala)
    [SerializeField] private Transform turretPitch;    // Pivot_Laser (inclinare sus/jos)

    [Tooltip("Cati mobi loveste in total o raza (Lvl 1 = 2, Lvl 2 = 3, Lvl 3 = 4)")]
    [SerializeField] private int maxTargets = 2;

    [Tooltip("Raza maxima la care poate sari laserul de la un mob la urmatorul")]
    [SerializeField] private float bounceRange = 7.5f;

    [Tooltip("Cat la suta din damage-ul anterior pastreaza la fiecare salt (0.75 = scade cu 25%)")]
    [Range(0.2f, 1f)]
    [SerializeField] private float bounceDamageMultiplier = 0.75f;

    [Header("Chain Animation Visuals")]
    [Tooltip("Intarzierea dintre fiecare salt din mob in mob (secunde)")]
    [SerializeField] private float hopDelay = 0.085f;

    [Tooltip("Cat timp ramane raza vizibila dupa ultimul salt (secunde)")]
    [SerializeField] private float beamFadeDuration = 0.35f;

    [Tooltip("Intensitatea zig-zag-ului electric pe segment")]
    [SerializeField] private float electricJitter = 0.28f;

    private GameObject activeBeam;
    private LineRenderer[] beamLineRenderers;
    private float[] initialStartWidths;
    private float[] initialEndWidths;
    private GameObject impactTemplate;
    private Coroutine activeChainRoutine;

    private readonly List<Transform> visibleChain = new List<Transform>();
    private float beamAlphaMultiplier = 0f;

    protected override void Update()
    {
        if (beamAlphaMultiplier > 0f && visibleChain.Count > 0)
        {
            UpdateAnimatedBeamGeometry();
        }

        base.Update();
    }

    protected override void RotateTowardsTarget()
    {
        if (target == null) return;

        Vector3 targetAimPoint = target.position + Vector3.up * 0.8f;

        if (turretYaw != null)
        {
            Vector3 flatDir = targetAimPoint - turretYaw.position;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatDir);
                turretYaw.rotation = Quaternion.Slerp(turretYaw.rotation, targetRot, Time.deltaTime * turnSpeed);
            }
        }

        if (turretPitch != null)
        {
            Vector3 dir = targetAimPoint - turretPitch.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion lookRot = Quaternion.LookRotation(dir);
                turretPitch.rotation = Quaternion.Slerp(turretPitch.rotation, lookRot, Time.deltaTime * turnSpeed);
            }
        }
    }

    protected override void Attack()
    {
        if (target == null) return;

        List<Transform> hitChain = BuildChainTargets(target);
        if (hitChain.Count == 0) return;

        if (activeChainRoutine != null)
        {
            StopCoroutine(activeChainRoutine);
        }
        activeChainRoutine = StartCoroutine(AnimateChainAttack(hitChain));
    }

    private IEnumerator AnimateChainAttack(List<Transform> hitChain)
    {
        EnsureBeamInitialized();
        visibleChain.Clear();
        beamAlphaMultiplier = 1f;
        SetBeamActive(true);

        float currentDamage = damage;

        // 1. Raza sare pe rand din mob in mob cu pauza vizibila (hopDelay)
        for (int i = 0; i < hitChain.Count; i++)
        {
            Transform mob = hitChain[i];
            if (mob == null || !mob.gameObject.activeInHierarchy)
                break;

            visibleChain.Add(mob);
            UpdateAnimatedBeamGeometry();

            Vector3 hitPos = mob.position + Vector3.up * 0.8f;
            SpawnHitImpact(hitPos);

            Enemy enemy = mob.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(currentDamage);
            }

            currentDamage *= bounceDamageMultiplier;

            if (i < hitChain.Count - 1)
            {
                yield return new WaitForSeconds(hopDelay);
            }
        }

        // 2. Fade-out lin al razei ca sa se vada clar traseul complet
        float elapsed = 0f;
        while (elapsed < beamFadeDuration)
        {
            elapsed += Time.deltaTime;
            beamAlphaMultiplier = Mathf.Clamp01(1f - (elapsed / beamFadeDuration));
            UpdateAnimatedBeamGeometry();
            yield return null;
        }

        beamAlphaMultiplier = 0f;
        visibleChain.Clear();
        SetBeamActive(false);
        activeChainRoutine = null;
    }

    private void EnsureBeamInitialized()
    {
        if (activeBeam != null || laserBeamPrefab == null) return;

        activeBeam = Instantiate(laserBeamPrefab, transform);
        beamLineRenderers = activeBeam.GetComponentsInChildren<LineRenderer>(true);

        if (beamLineRenderers != null)
        {
            initialStartWidths = new float[beamLineRenderers.Length];
            initialEndWidths = new float[beamLineRenderers.Length];
            for (int i = 0; i < beamLineRenderers.Length; i++)
            {
                if (beamLineRenderers[i] != null)
                {
                    initialStartWidths[i] = Mathf.Max(0.18f, beamLineRenderers[i].startWidth);
                    initialEndWidths[i] = Mathf.Max(0.14f, beamLineRenderers[i].endWidth);
                }
            }
        }

        Transform impactChild = activeBeam.transform.Find("Laser_Impact");
        if (impactChild != null)
        {
            impactTemplate = impactChild.gameObject;
            impactTemplate.SetActive(false);
        }

        foreach (Collider col in activeBeam.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }
    }

    private void SpawnHitImpact(Vector3 position)
    {
        if (impactTemplate == null) return;

        GameObject spark = Instantiate(impactTemplate, position, Quaternion.identity);
        spark.SetActive(true);
        Destroy(spark, 0.35f);
    }

    private void UpdateAnimatedBeamGeometry()
    {
        if (beamLineRenderers == null || beamLineRenderers.Length == 0 || visibleChain.Count == 0)
            return;

        Vector3 startPos = firePoint != null ? firePoint.position : transform.position + Vector3.up * 3f;

        // Construim nodurile principale: Turn -> Mob 1 -> Mob 2 -> ...
        List<Vector3> anchors = new List<Vector3>(visibleChain.Count + 1) { startPos };
        for (int i = 0; i < visibleChain.Count; i++)
        {
            if (visibleChain[i] != null)
            {
                anchors.Add(visibleChain[i].position + Vector3.up * 0.8f);
            }
        }

        if (anchors.Count < 2) return;

        // Subdivizam fiecare segment in 4 puncte cu usoara vibratie electrica
        const int subdivisionsPerHop = 4;
        List<Vector3> jaggedPoints = new List<Vector3>();
        jaggedPoints.Add(anchors[0]);

        for (int seg = 0; seg < anchors.Count - 1; seg++)
        {
            Vector3 a = anchors[seg];
            Vector3 b = anchors[seg + 1];

            for (int s = 1; s < subdivisionsPerHop; s++)
            {
                float t = (float)s / subdivisionsPerHop;
                Vector3 p = Vector3.Lerp(a, b, t);
                Vector3 jitter = new Vector3(
                    Random.Range(-electricJitter, electricJitter),
                    Random.Range(-electricJitter * 0.5f, electricJitter * 0.5f),
                    Random.Range(-electricJitter, electricJitter)
                );
                jaggedPoints.Add(p + jitter);
            }

            jaggedPoints.Add(b);
        }

        for (int i = 0; i < beamLineRenderers.Length; i++)
        {
            LineRenderer lr = beamLineRenderers[i];
            if (lr == null) continue;

            lr.useWorldSpace = true;
            lr.positionCount = jaggedPoints.Count;
            for (int p = 0; p < jaggedPoints.Count; p++)
            {
                lr.SetPosition(p, jaggedPoints[p]);
            }

            lr.startWidth = initialStartWidths[i] * beamAlphaMultiplier;
            lr.endWidth = initialEndWidths[i] * beamAlphaMultiplier;
        }
    }

    private List<Transform> BuildChainTargets(Transform firstTarget)
    {
        List<Transform> chain = new List<Transform>();
        if (firstTarget == null) return chain;

        chain.Add(firstTarget);

        int targetLimit = Mathf.Max(1, maxTargets);
        if (targetLimit == 1) return chain;

        GameObject[] allEnemies = GameObject.FindGameObjectsWithTag(enemyTag);
        Transform currentOrigin = firstTarget;

        while (chain.Count < targetLimit)
        {
            Transform nextTarget = null;
            float shortestDist = Mathf.Infinity;
            Vector2 originXZ = new Vector2(currentOrigin.position.x, currentOrigin.position.z);

            foreach (GameObject candidateObj in allEnemies)
            {
                if (candidateObj == null || !candidateObj.activeInHierarchy) continue;
                Transform candidate = candidateObj.transform;
                if (chain.Contains(candidate)) continue;

                Vector2 candXZ = new Vector2(candidate.position.x, candidate.position.z);
                float dist = Vector2.Distance(originXZ, candXZ);

                if (dist <= bounceRange && dist < shortestDist)
                {
                    shortestDist = dist;
                    nextTarget = candidate;
                }
            }

            if (nextTarget == null)
                break;

            chain.Add(nextTarget);
            currentOrigin = nextTarget;
        }

        return chain;
    }

    private void SetBeamActive(bool active)
    {
        if (activeBeam != null && activeBeam.activeSelf != active)
        {
            activeBeam.SetActive(active);
        }
    }

    private void OnDestroy()
    {
        if (activeChainRoutine != null)
            StopCoroutine(activeChainRoutine);

        if (activeBeam != null)
            Destroy(activeBeam);
    }
}