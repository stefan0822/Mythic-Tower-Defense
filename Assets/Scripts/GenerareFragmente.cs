using UnityEngine;

public class GenerareFragmente : MonoBehaviour
{
    [Header("Fragment model")]
    public GameObject modelFragment;

    [Header("Dimensiuni zona zid / poarta")]
    public int coloane = 6;
    public int randuri = 4;
    public float latime = 8f;
    public float inaltime = 6f;
    public float grosime = 2f;

    [Header("Aspect natural & Fizica")]
    [Range(0f, 0.3f)]
    public float variatieMarime = 0.12f;
    public bool adaugaFizica = true;

    [ContextMenu("Genereaza fragmente")]
    public void Genereaza()
    {
        if (modelFragment == null)
        {
            Debug.LogWarning("Alege un model de fragment in Inspector (ex: Fragment_01)!");
            return;
        }

        CurataFragmenteVechi();

        int index = 0;
        float latimeCelula = latime / Mathf.Max(1, coloane);
        float inaltimeCelula = inaltime / Mathf.Max(1, randuri);

        for (int r = 0; r < randuri; r++)
        {
            for (int c = 0; c < coloane; c++)
            {
                index++;
                GameObject fragment = Instantiate(modelFragment, transform);
                fragment.name = "Bucata_" + index;

                // Decalaj usor pe randurile impare (aspect de zidarie / caramida)
                float offsetCaramida = (r % 2 == 1) ? (latimeCelula * 0.2f) : 0f;

                float x = ((c + 0.5f) / coloane - 0.5f) * latime + offsetCaramida;
                float y = ((r + 0.5f) / randuri) * inaltime;

                fragment.transform.localPosition = new Vector3(x, y, 0f);
                fragment.transform.localRotation = Quaternion.Euler(
                    Random.Range(-4f, 4f),
                    Random.Range(-4f, 4f),
                    Random.Range(-4f, 4f)
                );

                float multX = 1f + Random.Range(-variatieMarime, variatieMarime);
                float multY = 1f + Random.Range(-variatieMarime, variatieMarime);
                fragment.transform.localScale = new Vector3(
                    latimeCelula * multX,
                    inaltimeCelula * multY,
                    grosime
                );

                if (adaugaFizica)
                {
                    if (fragment.GetComponent<Collider>() == null)
                    {
                        fragment.AddComponent<BoxCollider>();
                    }

                    Rigidbody rb = fragment.GetComponent<Rigidbody>();
                    if (rb == null)
                    {
                        rb = fragment.AddComponent<Rigidbody>();
                    }
                    rb.mass = 1.5f;
                    rb.isKinematic = false;
                }

                fragment.SetActive(true);
            }
        }

        Debug.Log($"Am generat {index} fragmente pentru {gameObject.name}!");
    }

    [ContextMenu("Sterge fragmentele vechi")]
    public void CurataFragmenteVechi()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }
    }
}