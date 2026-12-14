using UnityEngine;

public class MagicArrowAnimation : MonoBehaviour
{
    public float speed = 15f;
    public float duration = 1f;
    public GameObject impactPrefab;

    private Vector3 startPosition;
    private float timer;
    private TrailRenderer trail;

    void Start()
    {
        startPosition = transform.position;
        trail = GetComponent<TrailRenderer>();
    }

    void Update()
    {
        timer += Time.deltaTime;

        transform.position +=
            transform.forward * speed * Time.deltaTime;

        if (timer >= duration)
        {
            if (impactPrefab != null)
            {
                Instantiate(impactPrefab,
                    transform.position,
                    Quaternion.identity);
            }

            timer = 0f;
            transform.position = startPosition;
            trail.Clear();
        }
    }
}