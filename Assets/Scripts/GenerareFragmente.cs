using UnityEngine;

public class GenerareFragmente : MonoBehaviour
{
    [Header("Fragment model")]
    public GameObject modelFragment;

    [Header("Dimensiuni zona")]
    public int numarFragmente = 18;
    public float latime = 8f;
    public float inaltime = 6f;
    public float grosime = 2f;

    [ContextMenu("Genereaza fragmente")]
    public void Genereaza()
    {
        if (modelFragment == null)
        {
            Debug.LogWarning("Alege Fragment_01 ca model!");
            return;
        }

        int coloane = 15;
        int randuri = Mathf.CeilToInt((float)numarFragmente / coloane);

        for (int i = 0; i < numarFragmente; i++)
        {
            int coloana = i % coloane;
            int rand = i / coloane;

            GameObject fragment = Instantiate(modelFragment, transform);

            fragment.name = "Bucata_" + (i + 1);

            float x = ((coloana + 0.5f) / coloane - 0.5f) * latime;
            float y = ((rand + 0.5f) / randuri) * inaltime;

            fragment.transform.localPosition =
                new Vector3(x, y, 0f);

            fragment.transform.localRotation = Quaternion.identity;

            fragment.transform.localScale =
                new Vector3(
                    latime / coloane,
                    inaltime / randuri,
                    grosime
                );

            fragment.SetActive(true);
        }
    }
}
