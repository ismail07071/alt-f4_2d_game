using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [Header("Can ve Dokunulmazlık Ayarları")]
    public int maksimumCan = 100;
    [SerializeField] private int mevcutCan;
    public float dokunulmazlikSuresi = 1f;
    private bool olduMu = false;
    private bool dokunulmazMi = false;
    private float geriSekmeKontrolKilidi = 0f;

    [Header("Ölüm ve Yeniden Doğma Ayarları")]
    public float yenidenDogmaGecikmesi = 1.5f;
    [Tooltip("Artık aktif sahne yeniden yükleniyor (fallback olarak bırakıldı)")]
    public int yeniOyunSahneIndexi = 0;

    [Header("Hareket ve Zıplama Ayarları")]
    public float hareketHizi = 6f;
    public float ziplamaGucu = 9f;
    public float rampaCikisHizi = 1.6f;

    [Header("Merdiven Tırmanma Ayarları")]
    public float tirmanmaHizi = 5f;

    [Header("Tepki Hızı ve Havada Kalma Ayarları")]
    public float ziplamaTamponSuresi = 0.15f;
    public float kenarToleransSuresi = 0.1f;
    public float dusmeCarpani = 3.5f;

    [Header("Saldırı ve Hitbox Ayarları")]
    public Transform saldiriNoktasi;
    public Vector2 saldiriAlaniBoyutu = new Vector2(2.2f, 1.4f);
    public LayerMask dusmanKatmani;
    public int normalSaldiriHasari = 25;
    public int havadaSaldiriHasari = 15;
    public int ikinciKomboEkstraHasar = 5;
    public float komboBeklemeSuresi = 0.4f;

    [Header("Havada Saldırı Ayarları")]
    public bool havadaSaldiriAktif = true;
    public float havadaSaldiriAnimHizi = 1.5f;
    public float havadaSaldiriSekmesi = 0f;

    [Header("Zemin Kontrolü (Ground Check)")]
    public Transform zeminKontrolNoktasi;
    public float kontrolYaricapi = 0.2f;
    public LayerMask zeminKatmani;

    [Header("Dash Skilli")]
    public bool dashAktifMi = false;
    public float dashHizi = 18f;
    public float dashSuresi = 0.18f;
    public float dashBeklemeSuresi = 0.8f;

    private Rigidbody2D rb;
    private Collider2D kendiCollider;
    private Animator anim;
    private SpriteRenderer sr;
    private float yatayGirdi;
    private float dikeyGirdi;
    private bool yerdeMi;
    private bool sagaBakiyor = true;

    private bool merdivenAlanindaMi = false;
    private bool tirmaniyorMu = false;

    private float ziplamaTamponSayaci;
    private float kenarToleransSayaci;
    private float ziplamaKorumaSayaci;
    private bool havadaSaldirdiMi = false;
    private int sonSaldiriHasari;
    private float sonrakiSaldiriZamani = 0f;
    private bool dashYapiyorMu = false;
    private float sonDashZamani = -10f;
    private float varsayilanGravity;

    private struct AktifGolge
    {
        public SpriteRenderer sr;
        public float kalanSure;
    }
    private readonly Queue<SpriteRenderer> golgeHavuzu = new Queue<SpriteRenderer>();
    private readonly List<AktifGolge> aktifGolgeler = new List<AktifGolge>();
    private const float golgeOmru = 0.2f;
    private static readonly Color golgeRenk = new Color(0.6f, 0.9f, 1f, 0.55f);

    void Start()
    {
        mevcutCan = maksimumCan;
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) varsayilanGravity = rb.gravityScale;
        kendiCollider = GetComponent<Collider2D>();
        anim = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        GolgeHavuzuHazirla(6);
    }

    void Update()
    {
        if (Keyboard.current == null || olduMu) return;

        AktifGolgeleriGuncelle();

        if (dashAktifMi && !dashYapiyorMu && Time.time >= sonDashZamani + dashBeklemeSuresi && (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame))
        {
            tirmaniyorMu = false;
            StartCoroutine(DashSekansi());
        }

        if (dashYapiyorMu) return;

        if (geriSekmeKontrolKilidi > 0f)
        {
            geriSekmeKontrolKilidi -= Time.deltaTime;
        }

        if (ziplamaKorumaSayaci > 0f)
        {
            ziplamaKorumaSayaci -= Time.deltaTime;
        }

        yatayGirdi = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            yatayGirdi = -1f;
        }
        else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            yatayGirdi = 1f;
        }

        dikeyGirdi = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
        {
            dikeyGirdi = 1f;
        }
        else if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
        {
            dikeyGirdi = -1f;
        }

        if (merdivenAlanindaMi && Mathf.Abs(dikeyGirdi) > 0.01f && ziplamaKorumaSayaci <= 0f)
        {
            tirmaniyorMu = true;
        }
        else if (!merdivenAlanindaMi)
        {
            tirmaniyorMu = false;
        }

        yerdeMi = false;
        if (zeminKontrolNoktasi != null)
        {
            Collider2D[] temaslar = Physics2D.OverlapCircleAll(zeminKontrolNoktasi.position, kontrolYaricapi, zeminKatmani);
            foreach (Collider2D col in temaslar)
            {
                if (col != kendiCollider && !Physics2D.GetIgnoreLayerCollision(gameObject.layer, col.gameObject.layer))
                {
                    yerdeMi = true;
                    break;
                }
            }
        }

        if (yerdeMi || tirmaniyorMu)
        {
            kenarToleransSayaci = kenarToleransSuresi;
            havadaSaldirdiMi = false;
        }
        else
        {
            kenarToleransSayaci -= Time.deltaTime;
        }

        bool ziplamaBasildi = Keyboard.current.spaceKey.wasPressedThisFrame;

        if (ziplamaBasildi)
        {
            ziplamaTamponSayaci = ziplamaTamponSuresi;
        }
        else
        {
            ziplamaTamponSayaci -= Time.deltaTime;
        }

        if (ziplamaTamponSayaci > 0f && (kenarToleransSayaci > 0f || tirmaniyorMu) && rb.linearVelocity.y <= 1f && geriSekmeKontrolKilidi <= 0f)
        {
            tirmaniyorMu = false;
            rb.gravityScale = varsayilanGravity;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, ziplamaGucu);
            ziplamaTamponSayaci = 0f;
            kenarToleransSayaci = 0f;
            ziplamaKorumaSayaci = 0.15f;

            if (anim != null)
            {
                anim.ResetTrigger("Attack1");
                anim.ResetTrigger("Attack2");
            }
        }

        bool saldiriBasildi = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (saldiriBasildi && anim != null && Time.time >= sonrakiSaldiriZamani && !tirmaniyorMu)
        {
            if (!yerdeMi && !havadaSaldiriAktif) return;

            AnimatorStateInfo durum = anim.GetCurrentAnimatorStateInfo(0);

            if (durum.IsName("Attack1") && durum.normalizedTime < 0.95f)
            {
                anim.ResetTrigger("Attack1");
                anim.SetTrigger("Attack2");
                SavurmaSesiCal(1);
                sonSaldiriHasari = yerdeMi ? (normalSaldiriHasari + ikinciKomboEkstraHasar) : havadaSaldiriHasari;
                sonrakiSaldiriZamani = Time.time + komboBeklemeSuresi;
                YakindakiDusmanlariUyar();
            }
            else if (!durum.IsName("Attack2") || durum.normalizedTime >= 0.8f)
            {
                anim.ResetTrigger("Attack2");
                anim.SetTrigger("Attack1");
                SavurmaSesiCal(0);
                sonSaldiriHasari = yerdeMi ? normalSaldiriHasari : havadaSaldiriHasari;
                YakindakiDusmanlariUyar();

                if (!yerdeMi && !havadaSaldirdiMi && havadaSaldiriSekmesi > 0f && rb.linearVelocity.y < 0f)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, havadaSaldiriSekmesi);
                    havadaSaldirdiMi = true;
                }
            }
        }

        bool saldiriOynuyorSuAn = false;
        if (anim != null)
        {
            AnimatorStateInfo guncelDurum = anim.GetCurrentAnimatorStateInfo(0);
            saldiriOynuyorSuAn = guncelDurum.IsName("Attack1") || guncelDurum.IsName("Attack2");
        }

        if (geriSekmeKontrolKilidi <= 0f && !saldiriOynuyorSuAn)
        {
            if (yatayGirdi > 0 && !sagaBakiyor)
            {
                YonuCevir();
            }
            else if (yatayGirdi < 0 && sagaBakiyor)
            {
                YonuCevir();
            }
        }

        if (anim != null)
        {
            float animHiz = tirmaniyorMu ? Mathf.Max(Mathf.Abs(yatayGirdi), Mathf.Abs(dikeyGirdi)) : Mathf.Abs(yatayGirdi);
            anim.SetFloat("Speed", animHiz);
            anim.SetBool("IsGrounded", yerdeMi || tirmaniyorMu);
            anim.SetFloat("VerticalVelocity", tirmaniyorMu ? 0f : rb.linearVelocity.y);

            AnimatorStateInfo aktifDurum = anim.GetCurrentAnimatorStateInfo(0);
            bool saldiriOynuyor = aktifDurum.IsName("Attack1") || aktifDurum.IsName("Attack2");

            if (!yerdeMi && saldiriOynuyor)
            {
                anim.speed = havadaSaldiriAnimHizi;
            }
            else
            {
                anim.speed = 1f;
            }
        }
    }

    void FixedUpdate()
    {
        if (dashYapiyorMu) return;

        if (olduMu)
        {
            rb.gravityScale = varsayilanGravity;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (geriSekmeKontrolKilidi <= 0f)
        {
            if (tirmaniyorMu)
            {
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(yatayGirdi * (hareketHizi * 0.7f), dikeyGirdi * tirmanmaHizi);
                return;
            }

            if (yerdeMi && Mathf.Abs(yatayGirdi) < 0.01f && dikeyGirdi >= 0f && ziplamaKorumaSayaci <= 0f)
            {
                rb.gravityScale = 0f;
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                rb.gravityScale = varsayilanGravity;
                rb.linearVelocity = new Vector2(yatayGirdi * hareketHizi, rb.linearVelocity.y);

                if (yerdeMi && ziplamaKorumaSayaci <= 0f && rb.linearVelocity.y > rampaCikisHizi)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, rampaCikisHizi);
                }
            }
        }
        else
        {
            rb.gravityScale = varsayilanGravity;
        }

        if (!yerdeMi && rb.linearVelocity.y < 0f && dusmeCarpani > 1f)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (dusmeCarpani - 1f) * Time.fixedDeltaTime;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Merdiven"))
        {
            merdivenAlanindaMi = true;
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Merdiven"))
        {
            merdivenAlanindaMi = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Merdiven"))
        {
            merdivenAlanindaMi = false;
            tirmaniyorMu = false;
            rb.gravityScale = varsayilanGravity;
        }
    }

    void YakindakiDusmanlariUyar()
    {
        Collider2D[] yakindakiDusmanlar = Physics2D.OverlapCircleAll(transform.position, 4f, dusmanKatmani);
        foreach (Collider2D col in yakindakiDusmanlar)
        {
            Dusman dusman = col.GetComponent<Dusman>();
            if (dusman != null)
            {
                dusman.OyuncuSaldiriyaBasladi(transform.position);
            }
        }
    }

    public void SaldiriVurusunuUygula()
    {
        if (dashYapiyorMu || saldiriNoktasi == null) return;

        Collider2D[] vurulanDusmanlar = Physics2D.OverlapBoxAll(saldiriNoktasi.position, saldiriAlaniBoyutu, 0f, dusmanKatmani);

        bool birseyVurdu = false;

        foreach (Collider2D col in vurulanDusmanlar)
        {
            Dusman dusman = col.GetComponent<Dusman>();
            if (dusman != null)
            {
                dusman.HasarAl(sonSaldiriHasari, transform.position);
                birseyVurdu = true;
            }

            BossKontrol boss = col.GetComponent<BossKontrol>();
            if (boss != null)
            {
                boss.HasarAl(sonSaldiriHasari, transform.position);
                birseyVurdu = true;
            }
        }

        if (birseyVurdu)
        {
            PlayerSesleri degdirmeSesleri = GetComponent<PlayerSesleri>();
            if (degdirmeSesleri != null) degdirmeSesleri.DegdirmeSesiCal();
        }
    }

    void SavurmaSesiCal(int vurusNo)
    {
        PlayerSesleri savurmaSesleri = GetComponent<PlayerSesleri>();
        if (savurmaSesleri != null) savurmaSesleri.SavurmaSesiCal(vurusNo);
    }

    public int GuncelSaldiriHasariniAl()
    {
        return sonSaldiriHasari;
    }

    public void DashAc()
    {
        dashAktifMi = true;
        StartCoroutine(ParlamaEfekti());
        StartCoroutine(DashOgreticiBaloncuk());
    }

    IEnumerator DashOgreticiBaloncuk()
    {
        GameObject baloncuk = new GameObject("DashOgreticiBaloncuk");
        Canvas canvas = baloncuk.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;

        RectTransform cRt = canvas.GetComponent<RectTransform>();
        baloncuk.transform.localScale = Vector3.one * 0.012f;
        cRt.sizeDelta = new Vector2(320f, 75f);

        GameObject bg = new GameObject("ArkaPlan");
        bg.transform.SetParent(baloncuk.transform, false);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.08f, 0.14f, 0.9f);
        RectTransform bgRt = bgImg.rectTransform;
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        GameObject txtObj = new GameObject("Yazi");
        txtObj.transform.SetParent(bg.transform, false);
        var txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = "Dash Açıldı! [SHIFT] ile Atıl";
        txt.alignment = TextAnchor.MiddleCenter;
        txt.fontSize = 22;
        txt.fontStyle = FontStyle.Bold;
        txt.color = new Color(0.45f, 0.95f, 1f, 1f);
        RectTransform txtRt = txt.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(8f, 4f);
        txtRt.offsetMax = new Vector2(-8f, -4f);

        float sure = 3.5f;
        float t = 0f;
        while (t < sure)
        {
            t += Time.deltaTime;
            if (baloncuk != null)
            {
                baloncuk.transform.position = transform.position + new Vector3(0f, 1.85f + (t * 0.08f), 0f);
                if (t > sure - 0.6f)
                {
                    float a = Mathf.Lerp(1f, 0f, (t - (sure - 0.6f)) / 0.6f);
                    bgImg.color = new Color(0.08f, 0.08f, 0.14f, 0.9f * a);
                    txt.color = new Color(0.45f, 0.95f, 1f, a);
                }
            }
            yield return null;
        }

        if (baloncuk != null) Destroy(baloncuk);
    }

    IEnumerator ParlamaEfekti()
    {
        if (sr == null) yield break;
        Color orijinal = sr.color;
        sr.color = new Color(0.5f, 0.95f, 1f, 1f);
        yield return new WaitForSeconds(0.15f);
        sr.color = Color.white;
        yield return new WaitForSeconds(0.12f);
        sr.color = orijinal;
    }

    IEnumerator DashSekansi()
    {
        dashYapiyorMu = true;
        dokunulmazMi = true;
        sonDashZamani = Time.time;

        if (anim != null)
        {
            anim.ResetTrigger("Attack1");
            anim.ResetTrigger("Attack2");
            anim.speed = 1f;
            anim.Play("Idle", 0, 0f);
        }

        int dusmanLayer = LayerMask.NameToLayer("Enemy");
        LayerMask eskiExclude = rb.excludeLayers;
        if (dusmanLayer != -1) rb.excludeLayers = eskiExclude | (1 << dusmanLayer);

        rb.gravityScale = 0f;
        float yatayYon = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) yatayYon += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) yatayYon -= 1f;
        }
        float yon = yatayYon != 0f ? Mathf.Sign(yatayYon) : (sagaBakiyor ? 1f : -1f);
        if ((yon > 0f && !sagaBakiyor) || (yon < 0f && sagaBakiyor))
        {
            sagaBakiyor = yon > 0f;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (sagaBakiyor ? 1f : -1f);
            transform.localScale = scale;
        }
        rb.linearVelocity = new Vector2(yon * dashHizi, 0f);

        float gecen = 0f;
        float golgeAraligi = 0.045f;
        float sonrakiGolge = 0f;
        while (gecen < dashSuresi)
        {
            if (gecen >= sonrakiGolge)
            {
                DashGolgesiOlustur();
                sonrakiGolge += golgeAraligi;
            }
            gecen += Time.deltaTime;
            yield return null;
        }

        rb.gravityScale = varsayilanGravity;
        rb.excludeLayers = eskiExclude;
        dokunulmazMi = false;
        dashYapiyorMu = false;
    }

    void GolgeHavuzuHazirla(int adet)
    {
        for (int i = 0; i < adet; i++)
        {
            GameObject golge = new GameObject("DashGolge");
            golge.SetActive(false);
            SpriteRenderer gSr = golge.AddComponent<SpriteRenderer>();
            golgeHavuzu.Enqueue(gSr);
        }
    }

    void DashGolgesiOlustur()
    {
        if (sr == null || sr.sprite == null || golgeHavuzu.Count == 0) return;

        SpriteRenderer gSr = golgeHavuzu.Dequeue();
        Transform gt = gSr.transform;
        gt.position = sr.transform.position;
        gt.rotation = sr.transform.rotation;
        gt.localScale = sr.transform.lossyScale;

        gSr.sprite = sr.sprite;
        gSr.flipX = sr.flipX;
        gSr.sortingLayerID = sr.sortingLayerID;
        gSr.sortingOrder = sr.sortingOrder - 1;
        gSr.color = golgeRenk;
        gSr.gameObject.SetActive(true);

        aktifGolgeler.Add(new AktifGolge { sr = gSr, kalanSure = golgeOmru });
    }

    void AktifGolgeleriGuncelle()
    {
        for (int i = aktifGolgeler.Count - 1; i >= 0; i--)
        {
            AktifGolge g = aktifGolgeler[i];
            g.kalanSure -= Time.deltaTime;
            if (g.kalanSure <= 0f)
            {
                g.sr.gameObject.SetActive(false);
                golgeHavuzu.Enqueue(g.sr);
                aktifGolgeler.RemoveAt(i);
            }
            else
            {
                Color c = golgeRenk;
                c.a = golgeRenk.a * (g.kalanSure / golgeOmru);
                g.sr.color = c;
                aktifGolgeler[i] = g;
            }
        }
    }

    public void HasarAlVeSek(int hasar, Vector2 tehlikeKonumu, float sekmeGucu, bool bossHasariMi = false)
    {
        if (olduMu || dokunulmazMi) return;

        HasarAl(hasar, bossHasariMi);

        if (!olduMu)
        {
            tirmaniyorMu = false;
            rb.gravityScale = varsayilanGravity;
            float sekmeYonu = (transform.position.x >= tehlikeKonumu.x) ? 1f : -1f;
            rb.linearVelocity = new Vector2(sekmeYonu * sekmeGucu, sekmeGucu * 0.6f);
            geriSekmeKontrolKilidi = 0.2f;
            StartCoroutine(DokunulmazlikSayaci());
        }
    }

    IEnumerator DokunulmazlikSayaci()
    {
        dokunulmazMi = true;
        float bitisZamani = Time.time + dokunulmazlikSuresi;

        while (Time.time < bitisZamani)
        {
            if (sr != null) sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.1f);
        }

        if (sr != null) sr.enabled = true;
        dokunulmazMi = false;
    }

    public void HasarAl(int hasar, bool bossHasariMi = false)
    {
        if (olduMu) return;

        mevcutCan -= hasar;

        if (mevcutCan <= 0)
        {
            mevcutCan = 0;
            olduMu = true;
            tirmaniyorMu = false;
            yatayGirdi = 0f;
            gameObject.tag = "Untagged";

            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetBool("IsDead", true);
            }

            PlayerSesleri olumSesleri = GetComponent<PlayerSesleri>();
            if (olumSesleri != null) olumSesleri.OlumSesiCal();

            StartCoroutine(YenidenDogmaSekansi());
        }
        else
        {
            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetTrigger("Hurt");
            }

            PlayerSesleri hasarSesleri = GetComponent<PlayerSesleri>();
            if (hasarSesleri != null) hasarSesleri.HasarSesiCal();
        }
    }

    IEnumerator YenidenDogmaSekansi()
    {
        yield return new WaitForSeconds(yenidenDogmaGecikmesi);

        // 1 kere checkpoint'te doğma hakkı varsa o sahnedeki son checkpoint'te doğ
        if (CheckpointNoktasi.CheckpointHakkiKullan())
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield break;
        }

        // Hak bittiyse veya bu sahnede hiç checkpoint alınmadıysa:
        // Bir önceki sahneye (Scene 1) DÖNME, aktif sahneyi baştan yükle
        CheckpointNoktasi.CheckpointSifirla();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void AnindaOldur()
    {
        HasarAl(maksimumCan);
    }

    void YonuCevir()
    {
        sagaBakiyor = !sagaBakiyor;
        Vector3 olcek = transform.localScale;
        olcek.x *= -1;
        transform.localScale = olcek;
    }

    void OnDrawGizmosSelected()
    {
        if (zeminKontrolNoktasi != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(zeminKontrolNoktasi.position, kontrolYaricapi);
        }

        if (saldiriNoktasi != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(saldiriNoktasi.position, saldiriAlaniBoyutu);
        }
    }
}