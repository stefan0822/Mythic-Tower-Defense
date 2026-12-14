using UnityEngine;

public class PulseWaveProjectile : MonoBehaviour
{
    public Transform visual;
    public GameObject impactPrefab;

    public float speed = 6f;
    public float duration = 1.5f;
    public float growSpeed = 5f;

    private Vector3 startPosition;
    private Vector3 startScale;
    private float timer;

    void Start()
    {
        startPosition = transform.localPosition;
        startScale = visual.localScale;
    }

    void Update()
    {
        timer += Time.deltaTime;

        transform.localPosition =
            startPosition + Vector3.forward * speed * timer;

        visual.localScale =
            startScale + new Vector3(
                growSpeed * timer,
                growSpeed * timer,
                0f
            );

        if (timer >= duration)
        {
            if (impactPrefab != null)
            {
                Instantiate(impactPrefab,
                    visual.position,
                    Quaternion.identity);
            }

            timer = 0f;
            transform.localPosition = startPosition;
            visual.localScale = startScale;
        }
    }
}