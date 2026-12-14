using UnityEngine;

public class PulseCrystalAnimation : MonoBehaviour
{
    public float floatHeight = 0.5f;
    public float floatSpeed = 2f;
    public float rotationSpeed = 45f;

    private Vector3 startPosition;

    void OnEnable()
    {
        startPosition = transform.localPosition;
    }

    void Update()
    {
        transform.localPosition = startPosition +
            Vector3.up * Mathf.Sin(Time.time * floatSpeed) * floatHeight;

        transform.Rotate(Vector3.up,
            rotationSpeed * Time.deltaTime, Space.Self);
    }

    void OnDisable()
    {
        transform.localPosition = startPosition;
    }
}