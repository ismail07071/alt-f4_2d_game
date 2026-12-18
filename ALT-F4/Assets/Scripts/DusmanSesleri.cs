using UnityEngine;

// Dusmanin hasar ve olum seslerini calar. Dusman.cs tarafindan cagrilir.
// Olum sesi, dusman yok edilse bile bitene kadar calsin diye ayri bir nesnede calinir.
public class DusmanSesleri : MonoBehaviour
{
    [Header("Ses Klipleri")]
    public AudioClip[] hasarSesleri;
    public AudioClip[] olumSesleri;
    public AudioClip[] blokSesleri;

    [Header("Ses Ayarlari")]
    [Range(0f, 1f)] public float hasarSesSeviyesi = 0.8f;
    [Range(0f, 1f)] public float olumSesSeviyesi = 0.9f;
    [Range(0f, 1f)] public float blokSesSeviyesi = 0.9f;
    [Range(0f, 0.2f)] public float perdeVaryasyonu = 0.06f;

    [Header("Mesafe")]
    [Tooltip("Bu mesafeden uzaktaki sesler hic duyulmaz, yakinlasinca dogrusal yukselir")]
    public float duyulmaMesafesi = 14f;

    private int sonHasar = -1;
    private int sonBlok = -1;

    public void BlokSesiCal()
    {
        Cal(blokSesleri, ref sonBlok, blokSesSeviyesi);
    }

    public void HasarSesiCal()
    {
        Cal(hasarSesleri, ref sonHasar, hasarSesSeviyesi);
    }

    public void OlumSesiCal()
    {
        int sonOlum = -1;
        Cal(olumSesleri, ref sonOlum, olumSesSeviyesi);
    }

    void Cal(AudioClip[] klipler, ref int sonIndex, float ses)
    {
        if (klipler == null || klipler.Length == 0) return;

        float mesafeCarpani = MesafeCarpaniHesapla();
        if (mesafeCarpani <= 0f) return;

        int index = Random.Range(0, klipler.Length);
        if (klipler.Length > 1 && index == sonIndex) index = (index + 1) % klipler.Length;
        sonIndex = index;
        if (klipler[index] == null) return;

        // Dusman yok edilse de ses bitsin diye gecici nesnede cal
        GameObject gecici = new GameObject("DusmanSesi");
        gecici.transform.position = transform.position;
        AudioSource kaynak = gecici.AddComponent<AudioSource>();
        kaynak.spatialBlend = 0f;
        kaynak.pitch = 1f + Random.Range(-perdeVaryasyonu, perdeVaryasyonu);
        kaynak.volume = ses * mesafeCarpani;
        kaynak.clip = klipler[index];
        kaynak.Play();
        Destroy(gecici, klipler[index].length / Mathf.Max(0.5f, kaynak.pitch) + 0.1f);
    }

    float MesafeCarpaniHesapla()
    {
        Camera kamera = Camera.main;
        if (kamera == null) return 1f;

        float mesafe = Vector2.Distance(transform.position, kamera.transform.position);
        return Mathf.Clamp01(1f - mesafe / duyulmaMesafesi);
    }
}
