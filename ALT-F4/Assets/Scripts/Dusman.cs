using System.Collections;
using UnityEngine;

public class Dusman : MonoBehaviour
{
    [Header("Can Ayarları")]
    public int maksimumCan = 100;
    [SerializeField] private int mevcutCan;
    private bool olduMu = false;

    [Header("Hareket ve Devriye Ayarları")]
    public float devriyeHizi = 2f;
    public float devriyeMesafesi = 3f;
    public float duvarKontrolMesafesi = 0.8f;
    public float kovalamaHizi = 3.8f;
    public Transform kenarKontrolNoktasi;
    public float kenarIsinMesafesi = 0.6f;
    public LayerMask zeminKatmani;

    [Header("Algılama ve Saldırı Ayarları")]
    public float gorusMenzili = 5.5f;
    public float saldiriMenzili = 1.2f;
    public float saldiriBeklemeSuresi = 1.4f;
    public Transform saldiriNoktasi;
    public float saldiriAlaniYaricapi = 0.7f;
    public LayerMask oyuncuKatmani;

    [Header("Hasar Ayarları")]
    public int kilicHasari = 20;
    public int temasHasari = 10;
    public float geriSekmeGucu = 6f;

    [Header("Görsel Efekt")]
    public Color hasarRengi = Color.red;
    public float renkSuresi = 0.12f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private Collider2D kendiCollider;
    private Transform oyuncuHedef;

    private Vector2 baslangicNoktasi;
    private Color orijinalRenk;
    private bool sagaBakiyor = true;
    private float sonSaldiriZamani = -10f;
    private bool saldiriyorMu = false;

    void Start()
    {
        mevcutCan = maksimumCan;
        baslangicNoktasi = transform.position;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        kendiCollider = GetComponent<Collider2D>();

        if (sr != null) orijinalRenk = sr.color;

        GameObject oyuncuObj = GameObject.FindGameObjectWithTag("Player");
        if (oyuncuObj != null) oyuncuHedef = oyuncuObj.transform;
    }

    void Update()
    {
        if (olduMu) return;

        float mesafe = (oyuncuHedef != null) ? Vector2.Distance(transform.position, oyuncuHedef.position) : Mathf.Infinity;
        float dikeyFark = (oyuncuHedef != null) ? Mathf.Abs(transform.position.y - oyuncuHedef.position.y) : Mathf.Infinity;

        // Sadece aynı zemin hizasındaki (dikeyFark < 1.0f) oyuncuyu kovalar
        if (oyuncuHedef != null && mesafe <= gorusMenzili && dikeyFark < 1.0f)
        {
            if (mesafe <= saldiriMenzili)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                YuzunuOyuncuyaDon();

                if (Time.time >= sonSaldiriZamani + saldiriBeklemeSuresi && !saldiriyorMu)
                {
                    SaldiriBaslat();
                }
            }
            else if (!saldiriyorMu)
            {
                YuzunuOyuncuyaDon();
                if (OndeZeminVarMi() && !OndeDuvarVarMi())
                {
                    float yon = sagaBakiyor ? 1f : -1f;
                    rb.linearVelocity = new Vector2(yon * kovalamaHizi, rb.linearVelocity.y);
                }
                else
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
            }
        }
        else if (!saldiriyorMu)
        {
            bool sagSiniraUlasti = sagaBakiyor && transform.position.x >= baslangicNoktasi.x + devriyeMesafesi;
            bool solSiniraUlasti = !sagaBakiyor && transform.position.x <= baslangicNoktasi.x - devriyeMesafesi;

            if (!OndeZeminVarMi() || OndeDuvarVarMi() || sagSiniraUlasti || solSiniraUlasti)
            {
                YonuCevir();
            }

            float yon = sagaBakiyor ? 1f : -1f;
            rb.linearVelocity = new Vector2(yon * devriyeHizi, rb.linearVelocity.y);
        }

        // Küsuratlı hız titremesini engelleyip temiz Idle/Run geçişi sağlar
        if (anim != null)
        {
            float temizHiz = Mathf.Abs(rb.linearVelocity.x) < 0.1f ? 0f : Mathf.Abs(rb.linearVelocity.x);
            anim.SetFloat("Speed", temizHiz);
        }
    }

    bool OndeZeminVarMi()
    {
        if (kenarKontrolNoktasi == null) return true;
        RaycastHit2D zeminBilgisi = Physics2D.Raycast(kenarKontrolNoktasi.position, Vector2.down, kenarIsinMesafesi, zeminKatmani);
        return zeminBilgisi.collider != null;
    }

    bool OndeDuvarVarMi()
    {
        Vector2 yon = sagaBakiyor ? Vector2.right : Vector2.left;
        RaycastHit2D duvarBilgisi = Physics2D.Raycast(transform.position, yon, duvarKontrolMesafesi, zeminKatmani);
        return duvarBilgisi.collider != null;
    }

    void SaldiriBaslat()
    {
        saldiriyorMu = true;
        sonSaldiriZamani = Time.time;
        if (anim != null)
        {
            anim.SetTrigger("Attack");
        }
        Invoke(nameof(SaldiriKilidiniAc), 0.8f);
    }

    void SaldiriKilidiniAc()
    {
        saldiriyorMu = false;
    }

    public void DusmanVurusunuUygula()
    {
        if (olduMu || saldiriNoktasi == null) return;

        Collider2D vurulanOyuncu = Physics2D.OverlapCircle(saldiriNoktasi.position, saldiriAlaniYaricapi, oyuncuKatmani);
        if (vurulanOyuncu != null)
        {
            PlayerController oyuncu = vurulanOyuncu.GetComponent<PlayerController>();
            if (oyuncu != null)
            {
                oyuncu.HasarAlVeSek(kilicHasari, transform.position, geriSekmeGucu);
            }
        }
    }

    public void HasarAl(int hasar, Vector2 saldiranKonumu)
    {
        if (olduMu) return;

        mevcutCan -= hasar;
        saldiriyorMu = false;

        if (sr != null)
        {
            StopAllCoroutines();
            StartCoroutine(HasarParlamasi());
        }

        if (mevcutCan <= 0)
        {
            mevcutCan = 0;
            Ol();
        }
        else
        {
            if (anim != null) anim.SetTrigger("Hurt");
        }
    }

    IEnumerator HasarParlamasi()
    {
        sr.color = hasarRengi;
        yield return new WaitForSeconds(renkSuresi);
        sr.color = orijinalRenk;
    }

    void Ol()
    {
        olduMu = true;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        if (kendiCollider != null) kendiCollider.enabled = false;

        if (anim != null) anim.SetBool("IsDead", true);

        Destroy(gameObject, 1.2f);
    }

    void OnCollisionStay2D(Collision2D carpisma)
    {
        if (olduMu) return;

        if (carpisma.gameObject.CompareTag("Player"))
        {
            PlayerController oyuncu = carpisma.gameObject.GetComponent<PlayerController>();
            if (oyuncu != null)
            {
                oyuncu.HasarAlVeSek(temasHasari, transform.position, geriSekmeGucu * 0.8f);
            }
        }
    }

    void YuzunuOyuncuyaDon()
    {
        if (oyuncuHedef == null) return;
        if (oyuncuHedef.position.x > transform.position.x && !sagaBakiyor) YonuCevir();
        else if (oyuncuHedef.position.x < transform.position.x && sagaBakiyor) YonuCevir();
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
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, gorusMenzili);

        if (saldiriNoktasi != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(saldiriNoktasi.position, saldiriAlaniYaricapi);
        }

        if (kenarKontrolNoktasi != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(kenarKontrolNoktasi.position, kenarKontrolNoktasi.position + Vector3.down * kenarIsinMesafesi);
        }

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Vector3 bakisYonu = sagaBakiyor ? Vector3.right : Vector3.left;
        Gizmos.DrawLine(transform.position, transform.position + bakisYonu * duvarKontrolMesafesi);

        Vector3 merkez = Application.isPlaying ? (Vector3)baslangicNoktasi : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(merkez + Vector3.left * devriyeMesafesi, merkez + Vector3.right * devriyeMesafesi);
    }
}