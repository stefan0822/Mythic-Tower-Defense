using UnityEngine;

public class LaserEnergyAnimation : MonoBehaviour
{
    public float scrollSpeed = 3f;

    private Material laserMaterial;
    private float offset;

    void Start()
    {
        LineRenderer lr = GetComponentInChildren<LineRenderer>();
        if (lr != null)
            laserMaterial = lr.material;
    }

    void Update()
    {
        if (laserMaterial == null) return;

        offset -= scrollSpeed * Time.deltaTime;
        laserMaterial.mainTextureOffset = new Vector2(offset, 0f);
    }

    void OnDestroy()
    {
        if (laserMaterial != null)
            Destroy(laserMaterial);
    }
}