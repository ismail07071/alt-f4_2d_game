using UnityEngine;

// Boss'un yurume, saldiri, hasar, olum ve belirme seslerini calar.
// BossKontrol ve BossGirisSinematigi tarafindan cagrilir.
// Sesler gecici nesnelerde calinir; boss yok edilse bile bitene kadar duyulur.
public class BossSesleri : MonoBehaviour
{
    [Header("Ses Klipleri")]
    public AudioClip[] yurumeSesleri;
    public AudioClip[] saldiriSesleri;
    public AudioClip[] hasarSesleri;
    public AudioClip[] olumSesleri;
    public AudioClip[] belirmeSesleri;

    [Header("Ses Seviyeleri (dosyalarin kendi gurultusune gore dengelendi)")]
    [Range(0f, 1f)] public float yurumeSesSeviyesi = 1f;
    [Range(0f, 1f)] public float saldiriSesSeviyesi = 1f;
    [Range(0f, 1f)] public float hasarSesSeviyesi = 1f;
    [Range(0f, 1f)] public float olumSesSeviyesi = 1f;
    [Range(0f, 1f)] public float belirmeSesSeviyesi = 1f;
    [Range(0f, 0.2f)] public float perdeVaryasyonu = 0.04f;

    [Header("Zamanlama ve Mesafe")]
    [Tooltip("Hasar sesi bu sureden sik calmaz (hizli vuruslarda ust uste binmesin)")]
    public float hasarSesiAraligi = 0.4f;
    [Tooltip("Buyuk deger = uzaklikla az kisilir. Boss sesleri muzigin altinda kalmasin diye genis tutuldu.")]
    public float duyulmaMesafesi = 40f;

    private Animator anim;
    private AudioSource yurumeKaynagi;
    private float sonHasarZamani = -10f;
    private bool olduMu = false;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        yurumeKaynagi = gameObject.AddComponent<AudioSource>();
        yurumeKaynagi.playOnAwake = false;
        yurumeKaynagi.spatialBlend = 0f;
    }

    void Update()
    {
        if (olduMu || anim == null) return;
        if (anim.GetBool("IsDead")) return;

        bool yuruyorMu = anim.GetFloat("Speed") > 0.1f;
        if (yuruyorMu && !yurumeKaynagi.isPlaying)
        {
            float carpan = MesafeCarpaniHesapla();
            if (carpan > 0f && yurumeSesleri != null && yurumeSesleri.Length > 0 && yurumeSesleri[0] != null)
            {
                yurumeKaynagi.clip = yurumeSesleri[Random.Range(0, yurumeSesleri.Length)];
                yurumeKaynagi.volume = yurumeSesSeviyesi * carpan;
                yurumeKaynagi.pitch = 1f + Random.Range(-perdeVaryasyonu, perdeVaryasyonu);
                yurumeKaynagi.Play();
            }
        }
        else if (!yuruyorMu && yurumeKaynagi.isPlaying)
        {
            yurumeKaynagi.Stop();
        }
    }

    public void SaldiriSesiCal() { Cal(saldiriSesleri, saldiriSesSeviyesi); }

    public void BelirmeSesiCal() { Cal(belirmeSesleri, belirmeSesSeviyesi); }

    public void HasarSesiCal()
    {
        if (olduMu || Time.time < sonHasarZamani + hasarSesiAraligi) return;
        sonHasarZamani = Time.time;
        Cal(hasarSesleri, hasarSesSeviyesi);
    }

    public void OlumSesiCal()
    {
        if (olduMu) return;
        olduMu = true;
        if (yurumeKaynagi != null) yurumeKaynagi.Stop();
        Cal(olumSesleri, olumSesSeviyesi);
    }

    void Cal(AudioClip[] klipler, float ses)
    {
        if (klipler == null || klipler.Length == 0) return;

        float carpan = MesafeCarpaniHesapla();
        if (carpan <= 0f) return;

        AudioClip klip = klipler[Random.Range(0, klipler.Length)];
        if (klip == null) return;

        GameObject gecici = new GameObject("BossSesi");
        gecici.transform.position = transform.position;
        AudioSource kaynak = gecici.AddComponent<AudioSource>();
        kaynak.spatialBlend = 0f;
        kaynak.pitch = 1f + Random.Range(-perdeVaryasyonu, perdeVaryasyonu);
        kaynak.volume = ses * carpan;
        kaynak.clip = klip;
        kaynak.Play();
        Destroy(gecici, klip.length / Mathf.Max(0.5f, kaynak.pitch) + 0.1f);
    }

    float MesafeCarpaniHesapla()
    {
        Camera kamera = Camera.main;
        if (kamera == null) return 1f;

        float mesafe = Vector2.Distance(transform.position, kamera.transform.position);
        return Mathf.Clamp01(1f - mesafe / duyulmaMesafesi);
    }
}
