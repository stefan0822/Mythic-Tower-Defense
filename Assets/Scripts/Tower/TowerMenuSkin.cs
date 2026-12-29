using UnityEngine;

// Configure once on an active scene object (for example GameManager).
public class TowerMenuSkin : MonoBehaviour
{
    [Header("Build button backgrounds")]
    public Sprite archerButton;
    public Sprite pulseButton;
    public Sprite laserButton;

    [Header("Currency")]
    public Sprite coinIcon;

    [Header("Radial menu ring")]
    public Color ringColor = new Color(0.82f, 0.62f, 0.26f, 0.9f);
}
