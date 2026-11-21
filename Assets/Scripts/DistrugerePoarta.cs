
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

        // Ascundem constructia originala
        if (poartaIntacta != null)
            poartaIntacta.SetActive(false);

        if (zidStanga != null)
            zidStanga.SetActive(false);

        if (zidDreapta != null)
            zidDreapta.SetActive(false);

        // Activam fragmentele
        fragmente.SetActive(true);

        foreach (Transform bucata in fragmente.transform)
        {
            if (!bucata.gameObject.activeSelf)
                continue;

            Rigidbody rb = bucata.GetComponent<Rigidbody>();

            if (rb == null)
                rb = bucata.gameObject.AddComponent<Rigidbody>();

            rb.AddExplosionForce(
                fortaExplozie,
                transform.position,
                razaExplozie,
                fortaInSus,
                ForceMode.Impulse
            );

            // Aruncam fragmentele mai sus
            rb.AddForce(Vector3.up * Random.Range(5f, 8f),
                ForceMode.Impulse);

            // Impingem fragmentele lateral, departe de drum
            float directie = bucata.localPosition.x < 0 ? -1f : 1f;

            rb.AddForce(fragmente.transform.right * directie
                * Random.Range(2f, 4f), ForceMode.Impulse);

            // Rotim fragmentele in aer
            rb.AddTorque(Random.insideUnitSphere * 5f,
                ForceMode.Impulse);
        }
    }
}

