using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Can ve Dokunulmazlýk Ayarlarý")]
    public int maksimumCan = 100;
    [SerializeField] private int mevcutCan;
    public float dokunulmazlikSuresi = 1f;
    private bool olduMu = false;
    private bool dokunulmazMi = false;
    private float geriSekmeKontrolKilidi = 0f;

    [Header("Hareket ve Zýplama Ayarlarý")]
    public float hareketHizi = 6f;
    public float ziplamaGucu = 9f;

    [Header("Tepki Hýzý ve Havada Kalma Ayarlarý")]
    [Tooltip("Yere deðmeden kaç saniye önce zýplamaya basýlýrsa hafýzada tutulsun")]
    public float ziplamaTamponSuresi = 0.15f;
    [Tooltip("Platform kenarýndan ayrýldýktan sonra kaç saniye daha zýplanabilsin")]
    public float kenarToleransSuresi = 0.1f;
    [Tooltip("Aþaðý düþerken yerçekimi çarpaný (1 = normal, 3.5 = hýzlý ve tok düþüþ)")]
    public float dusmeCarpani = 3.5f;

    [Header("Saldýrý ve Hitbox Ayarlarý")]
    public Transform saldiriNoktasi;
    public Vector2 saldiriAlaniBoyutu = new Vector2(2.2f, 1.4f);
    public LayerMask dusmanKatmani;
    [Tooltip("Yerde yapýlan normal saldýrýlarýn vereceði temel hasar")]
    public int normalSaldiriHasari = 25;
    [Tooltip("Havada yapýlan seri saldýrýlarýn vereceði hasar (daha düþük ve dengeli)")]
    public int havadaSaldiriHasari = 15;
    [Tooltip("Yerdeki 2. kombo vuruþunun ekstra hasar bonusu (0 = bonus yok)")]
    public int ikinciKomboEkstraHasar = 5;
    [Tooltip("2'li kombo bittikten sonra tekrar saldýrmak için gereken kýsa bekleme süresi")]
    public float komboBeklemeSuresi = 0.4f;

    [Header("Havada Saldýrý Ayarlarý")]
    public bool havadaSaldiriAktif = true;
    [Tooltip("Havada saldýrýrken animasyonun kaç kat hýzlý oynayacaðý (1 = normal, 1.5 = %50 daha hýzlý)")]
    public float havadaSaldiriAnimHizi = 1.5f;
    [Tooltip("Havada kýlýç sallarken düþüþ hýzýný anlýk frenler (0 = kapalý)")]
    public float havadaSaldiriSekmesi = 0f;

    [Header("Zemin Kontrolü (Ground Check)")]
    public Transform zeminKontrolNoktasi;
    public float kontrolYaricapi = 0.2f;
    public LayerMask zeminKatmani;

    private Rigidbody2D rb;
    private Collider2D kendiCollider;
    private Animator anim;
    private SpriteRenderer sr;
    private float yatayGirdi;
    private bool yerdeMi;
    private bool sagaBakiyor = true;

    private float ziplamaTamponSayaci;
    private float kenarToleransSayaci;
    private bool havadaSaldirdiMi = false;
    private int sonSaldiriHasari;
    private float sonrakiSaldiriZamani = 0f;

    void Start()
    {
        mevcutCan = maksimumCan;
        rb = GetComponent<Rigidbody2D>();
        kendiCollider = GetComponent<Collider2D>();
        anim = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (Keyboard.current == null || olduMu) return;

        if (geriSekmeKontrolKilidi > 0f)
        {
            geriSekmeKontrolKilidi -= Time.deltaTime;
        }

        // 1. Yatay hareket
        yatayGirdi = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            yatayGirdi = -1f;
        }
        else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            yatayGirdi = 1f;
        }

        // 2. Zemin kontrolü
        yerdeMi = false;
        if (zeminKontrolNoktasi != null)
        {
            Collider2D[] temaslar = Physics2D.OverlapCircleAll(zeminKontrolNoktasi.position, kontrolYaricapi, zeminKatmani);
            foreach (Collider2D col in temaslar)
            {
                if (col != kendiCollider)
                {
                    yerdeMi = true;
                    break;
                }
            }
        }

        if (yerdeMi)
        {
            kenarToleransSayaci = kenarToleransSuresi;
            havadaSaldirdiMi = false;
        }
        else
        {
            kenarToleransSayaci -= Time.deltaTime;
        }

        // 3. Zýplama Hafýzasý (Jump Buffering) ve Zýplama
        bool ziplamaBasildi = Keyboard.current.spaceKey.wasPressedThisFrame ||
                              Keyboard.current.wKey.wasPressedThisFrame ||
                              Keyboard.current.upArrowKey.wasPressedThisFrame;

        if (ziplamaBasildi)
        {
            ziplamaTamponSayaci = ziplamaTamponSuresi;
        }
        else
        {
            ziplamaTamponSayaci -= Time.deltaTime;
        }

        if (ziplamaTamponSayaci > 0f && kenarToleransSayaci > 0f && rb.linearVelocity.y <= 1f && geriSekmeKontrolKilidi <= 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, ziplamaGucu);
            ziplamaTamponSayaci = 0f;
            kenarToleransSayaci = 0f;

            if (anim != null)
            {
                anim.ResetTrigger("Attack1");
                anim.ResetTrigger("Attack2");
            }
        }

        // 4. Kombo ve Havada Saldýrý
        bool saldiriBasildi = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (saldiriBasildi && anim != null && Time.time >= sonrakiSaldiriZamani)
        {
            if (!yerdeMi && !havadaSaldiriAktif) return;

            AnimatorStateInfo durum = anim.GetCurrentAnimatorStateInfo(0);

            if (durum.IsName("Attack1") && durum.normalizedTime < 0.95f)
            {
                anim.ResetTrigger("Attack1");
                anim.SetTrigger("Attack2");
                sonSaldiriHasari = yerdeMi ? (normalSaldiriHasari + ikinciKomboEkstraHasar) : havadaSaldiriHasari;
                sonrakiSaldiriZamani = Time.time + komboBeklemeSuresi;
                YakindakiDusmanlariUyar();
            }
            else if (!durum.IsName("Attack2") || durum.normalizedTime >= 0.8f)
            {
                anim.ResetTrigger("Attack2");
                anim.SetTrigger("Attack1");
                sonSaldiriHasari = yerdeMi ? normalSaldiriHasari : havadaSaldiriHasari;
                YakindakiDusmanlariUyar();

                if (!yerdeMi && !havadaSaldirdiMi && havadaSaldiriSekmesi > 0f && rb.linearVelocity.y < 0f)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, havadaSaldiriSekmesi);
                    havadaSaldirdiMi = true;
                }
            }
        }

        // 5. Yön çevirme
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

        // 6. Animator parametreleri ve Havada Saldýrý Hýzý Kontrolü
        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(yatayGirdi));
            anim.SetBool("IsGrounded", yerdeMi);
            anim.SetFloat("VerticalVelocity", rb.linearVelocity.y);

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
        if (saldiriNoktasi == null) return;

        Collider2D[] vurulanDusmanlar = Physics2D.OverlapBoxAll(saldiriNoktasi.position, saldiriAlaniBoyutu, 0f, dusmanKatmani);

        foreach (Collider2D col in vurulanDusmanlar)
        {
            Dusman dusman = col.GetComponent<Dusman>();
            if (dusman != null)
            {
                dusman.HasarAl(sonSaldiriHasari, transform.position);
            }

            BossKontrol boss = col.GetComponent<BossKontrol>();
            if (boss != null)
            {
                boss.HasarAl(sonSaldiriHasari, transform.position);
            }
        }
    }

    public int GuncelSaldiriHasariniAl()
    {
        return sonSaldiriHasari;
    }

    void FixedUpdate()
    {
        if (olduMu)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        if (geriSekmeKontrolKilidi <= 0f)
        {
            rb.linearVelocity = new Vector2(yatayGirdi * hareketHizi, rb.linearVelocity.y);
        }

        if (rb.linearVelocity.y < 0f && dusmeCarpani > 1f)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (dusmeCarpani - 1f) * Time.fixedDeltaTime;
        }
    }

    public void HasarAlVeSek(int hasar, Vector2 tehlikeKonumu, float sekmeGucu)
    {
        if (olduMu || dokunulmazMi) return;

        HasarAl(hasar);

        if (!olduMu)
        {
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

    public void HasarAl(int hasar)
    {
        if (olduMu) return;

        mevcutCan -= hasar;

        if (mevcutCan <= 0)
        {
            mevcutCan = 0;
            olduMu = true;
            yatayGirdi = 0f;
            gameObject.tag = "Untagged";

            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetBool("IsDead", true);
            }
        }
        else
        {
            if (anim != null)
            {
                anim.speed = 1f;
                anim.SetTrigger("Hurt");
            }
        }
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