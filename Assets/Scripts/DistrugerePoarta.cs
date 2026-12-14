using UnityEngine;

public class DistrugerePoarta : MonoBehaviour
{
    public GameObject poartaIntacta;
    public GameObject zidStanga;
    public GameObject zidDreapta;
    public GameObject fragmente;
    public ParticleSystem praf;
    public KeyCode tastaTest = KeyCode.B;

    public float fortaExplozie = 350f;
    public float razaExplozie = 15f;
    public float fortaInSus = 2f;

    private bool distrus = false;

    void Update()
    {
        if (Input.GetKeyDown(tastaTest))
        {
            Distruge();
        }
    }

    public void Distruge()
    {
        if (distrus || fragmente == null)
            return;

        distrus = true;
        if (praf != null)
            praf.Play();

        if (poartaIntacta != null)
            poartaIntacta.SetActive(false);

        if (zidStanga != null)
            zidStanga.SetActive(false);

        if (zidDreapta != null)
            zidDreapta.SetActive(false);

        fragmente.SetActive(true);

        foreach (Transform bucata in fragmente.transform)
        {
            if (!bucata.gameObject.activeSelf)
                continue;

            Rigidbody rb = bucata.GetComponent<Rigidbody>();
            if (rb == null)
                rb = bucata.gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.AddExplosionForce(
                fortaExplozie,
                transform.position,
                razaExplozie,
                fortaInSus,
                ForceMode.Impulse
            );

            rb.AddForce(Vector3.up * Random.Range(5f, 8f), ForceMode.Impulse);

            float directie = bucata.localPosition.x < 0 ? -1f : 1f;
            rb.AddForce(fragmente.transform.right * (directie * Random.Range(2f, 4f)), ForceMode.Impulse);

            rb.AddTorque(Random.insideUnitSphere * 5f, ForceMode.Impulse);
        }
    }
}