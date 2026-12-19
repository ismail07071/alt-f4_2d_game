using UnityEngine;

// Karakterin hareket seslerini (adim, ziplama, inis) calar.
// PlayerController'a dokunmaz; Animator parametrelerini ve Rigidbody2D hizini okur.
[RequireComponent(typeof(AudioSource))]
public class PlayerSesleri : MonoBehaviour
{
    [Header("Ses Klipleri")]
    public AudioClip[] adimSesleri;
    public AudioClip[] ziplamaSesleri;
    public AudioClip[] inisSesleri;
    public AudioClip[] hasarSesleri;
    public AudioClip[] olumSesleri;
    public AudioClip[] savurmaSesleri;
    public AudioClip[] degdirmeSesleri;
    public AudioClip[] eforSesleri;
    public AudioClip[] kanSesleri;
    public AudioClip[] merdivenSesleri;

    [Header("Ses Ayarlari")]
    [Range(0f, 1f)] public float hasarSesSeviyesi = 0.9f;
    [Range(0f, 1f)] public float olumSesSeviyesi = 1f;
    [Range(0f, 1f)] public float savurmaSesSeviyesi = 0.15f;
    [Range(0f, 1f)] public float degdirmeSesSeviyesi = 0.7f;
    [Tooltip("Et kesme sesinin ardindan hafifce gelen kan damlasi")]
    [Range(0f, 1f)] public float kanSesSeviyesi = 0.45f;
    public float kanGecikmesi = 0.08f;
    [Range(0f, 1f)] public float eforSesSeviyesi = 0.8f;
    [Tooltip("Her savurmada efor sesinin cikma ihtimali")]
    [Range(0f, 1f)] public float eforIhtimali = 0.6f;
    [Range(0f, 1f)] public float merdivenSesSeviyesi = 0.5f;
    [Range(0f, 1f)] public float adimSesSeviyesi = 0.2f;
    [Range(0f, 1f)] public float ziplamaSesSeviyesi = 0.7f;
    [Range(0f, 1f)] public float inisSesSeviyesi = 0.8f;
    [Range(0f, 0.2f)] public float perdeVaryasyonu = 0.05f;

    [Header("Zamanlama")]
    public float adimAraligi = 0.32f;
    public float merdivenAdimAraligi = 0.3f;
    public float minimumHavaSuresi = 0.12f;

    private AudioSource kaynak;
    private Animator anim;
    private Rigidbody2D rb;
    private PlayerController kontrolcu;

    private bool oncekiYerdeMi = true;
    private float havadaGecenSure;
    private float adimSayaci;
    private int sonAdim = -1;
    private int sonZiplama = -1;
    private int sonInis = -1;
    private int sonHasar = -1;
    private int sonOlum = -1;
    private int sonSavurma = -1;
    private int sonDegdirme = -1;
    private int sonEfor = -1;
    private int sonKan = -1;
    private int sonMerdiven = -1;
    private float merdivenSayaci;

    void Awake()
    {
        kaynak = GetComponent<AudioSource>();
        kaynak.playOnAwake = false;
        kaynak.spatialBlend = 0f;
        anim = GetComponentInChildren<Animator>();
        rb = GetComponent<Rigidbody2D>();
        kontrolcu = GetComponent<PlayerController>();
    }

    void Update()
    {
        if (anim == null || rb == null) return;
        if (anim.GetBool("IsDead")) return;

        bool yerdeMi = anim.GetBool("IsGrounded");
        float hiz = anim.GetFloat("Speed");
        float dikeyHiz = rb.linearVelocity.y;

        if (oncekiYerdeMi && !yerdeMi)
        {
            // Yerden koptu: yukari hizliysa ziplama say
            if (dikeyHiz > 1f) Cal(ziplamaSesleri, ref sonZiplama, ziplamaSesSeviyesi);
            havadaGecenSure = 0f;
        }
        else if (!oncekiYerdeMi && yerdeMi)
        {
            // Yere indi: cok kisa havada kalma (rampa titremesi) sayilmaz
            if (havadaGecenSure >= minimumHavaSuresi) Cal(inisSesleri, ref sonInis, inisSesSeviyesi);
            adimSayaci = adimAraligi * 0.5f;
        }

        if (!yerdeMi) havadaGecenSure += Time.deltaTime;
        oncekiYerdeMi = yerdeMi;

        // Adim sesleri
        bool merdivendeMi = rb.gravityScale <= 0.01f && Mathf.Abs(dikeyHiz) > 0.1f;
        float azamiYurumeHizi = kontrolcu != null ? kontrolcu.hareketHizi + 1f : 100f;
        bool yuruyorMu = yerdeMi && hiz > 0.1f && !merdivendeMi && Mathf.Abs(rb.linearVelocity.x) > 0.1f && Mathf.Abs(rb.linearVelocity.x) <= azamiYurumeHizi;

        if (yuruyorMu)
        {
            adimSayaci -= Time.deltaTime;
            if (adimSayaci <= 0f)
            {
                Cal(adimSesleri, ref sonAdim, adimSesSeviyesi);
                adimSayaci = adimAraligi;
            }
        }
        else
        {
            adimSayaci = 0f;
        }

        // Merdiven tirmanma sesleri
        if (merdivendeMi)
        {
            merdivenSayaci -= Time.deltaTime;
            if (merdivenSayaci <= 0f)
            {
                Cal(merdivenSesleri, ref sonMerdiven, merdivenSesSeviyesi);
                merdivenSayaci = merdivenAdimAraligi;
            }
        }
        else
        {
            merdivenSayaci = 0f;
        }
    }

    // PlayerController tarafindan cagrilir
    public void HasarSesiCal()
    {
        Cal(hasarSesleri, ref sonHasar, hasarSesSeviyesi);
    }

    public void OlumSesiCal()
    {
        Cal(olumSesleri, ref sonOlum, olumSesSeviyesi);
    }

    // vurusNo: 0 = birinci vurus (hafif), 1 = ikinci kombo vurusu (agir)
    public void SavurmaSesiCal(int vurusNo)
    {
        if (savurmaSesleri != null && savurmaSesleri.Length > 0)
        {
            int index = Mathf.Clamp(vurusNo, 0, savurmaSesleri.Length - 1);
            if (savurmaSesleri[index] != null)
            {
                kaynak.pitch = 1f + Random.Range(-perdeVaryasyonu, perdeVaryasyonu);
                kaynak.PlayOneShot(savurmaSesleri[index], savurmaSesSeviyesi);
            }
        }

        if (Random.value <= eforIhtimali) Cal(eforSesleri, ref sonEfor, eforSesSeviyesi);
    }

    public void DegdirmeSesiCal()
    {
        Cal(degdirmeSesleri, ref sonDegdirme, degdirmeSesSeviyesi);

        if (kanSesleri != null && kanSesleri.Length > 0)
        {
            CancelInvoke(nameof(KanSesiCal));
            Invoke(nameof(KanSesiCal), kanGecikmesi);
        }
    }

    void KanSesiCal()
    {
        Cal(kanSesleri, ref sonKan, kanSesSeviyesi);
    }

    void Cal(AudioClip[] klipler, ref int sonIndex, float ses)
    {
        if (klipler == null || klipler.Length == 0) return;

        int index = Random.Range(0, klipler.Length);
        if (klipler.Length > 1 && index == sonIndex) index = (index + 1) % klipler.Length;
        sonIndex = index;

        if (klipler[index] == null) return;
        kaynak.pitch = 1f + Random.Range(-perdeVaryasyonu, perdeVaryasyonu);
        kaynak.PlayOneShot(klipler[index], ses);
    }
}
