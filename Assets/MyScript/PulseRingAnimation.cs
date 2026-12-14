using UnityEngine;

public class PulseRingAnimation : MonoBehaviour
{
    public float rotationSpeed = 40f;
    public Vector3 rotationAxis = Vector3.up;

    void Update()
    {
        transform.Rotate(
            rotationAxis.normalized,
            rotationSpeed * Time.deltaTime,
            Space.Self
        );
    }
}