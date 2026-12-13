using System.Collections;
using UnityEngine;

public class BossKontrol : MonoBehaviour
{
    [Header("Can Ayarları")]
    public int maksimumCan = 400;
    public float olumYokOlmaSuresi = 2f;
    [SerializeField] private int mevcutCan;
    private bool olduMu = false;

    [Header("Hareket ve Görüş Ayarları")]
    public float kovalamaHizi = 3.8f;
    public float duvarKontrolMesafesi = 3.5f;
    public Transform kenarKontrolNoktasi;
    public float kenarIsinMesafesi = 0.6f;
    public LayerMask zeminKatmani;
    public bool varsayilanSolaBakiyor = true;
    public bool devriyeGezmesin = true;
    public float devriyeHizi = 2f;
    public float devriyeMesafesi = 3f;

    [Header("Yakın Saldırı Ayarları")]
    public float gorusMenzili = 12f;
    public float saldiriMenzili = 2.2f;
    public float saldiriBeklemeSuresi = 1.5f;
    public Transform saldiriNoktasi;
    public float saldiriAlaniYaricapi = 0.7f;
    public LayerMask oyuncuKatmani;
    public bool saldiridaSersemlemez = true;

    [Header("Uzaktan Büyü (Spell) Ayarları")]
    [Tooltip("Spell animasyonlu Prefab buraya atanırsa uzaktan büyü atar")]
    public GameObject buyuPrefab;
    public float buyuBeklemeSuresi = 4.5f;
    public float buyuGecikmesi = 0.55f;
    [Tooltip("Büyünün oyuncunun ne kadar yukarısında oluşacağı")]
    public float buyuYukseklikOfseti = 1.4f;

    [Header("Işınlanma (Teleport) ve Arena Sınırları")]
    public bool isinlanmaVarMi = true;
    public float isinlanmaBeklemeSuresi = 12f;
    [Range(0.05f, 1f)] public float isinlanmaIhtimali = 0.35f;
    public float isinlanmaGecikmesi = 0.85f;
    [Range(0.2f, 1f)] public float isinlanmaAnimHizi = 0.45f;
    [Tooltip("Boss'un başlangıç noktasından sola en fazla kaç birim ışınlanabileceği")]
    public float solAlanGenisligi = 5.5f;
    [Tooltip("Boss'un başlangıç noktasından sağa en fazla kaç birim ışınlanabileceği")]
    public float sagAlanGenisligi = 5.5f;

    [Header("Hasar Ayarları")]
    public int kilicHasari = 25;
    public int temasHasari = 10;
    public float geriSekmeGucu = 7f;

    [Header("Görsel Efekt")]
    public Color hasarRengi = Color.red;
    public float renkSuresi = 0.12f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private Collider2D kendiCollider;
    private Collider2D saldiriAlaniCollider;
    private Transform oyuncuHedef;
    private Collider2D oyuncuCollider;

    private Vector2 baslangicNoktasi;
    private Color orijinalRenk;
    private bool sagaBakiyor = true;
    private float sonSaldiriZamani = -10f;
    private float sonBuyuZamani = -10f;
    private float sonDonusZamani = -10f;
    private float sonIsinlanmaZamani = 0f;
    private float sonrakiIsinlanmaKontrolZamani = 0f;
    private bool saldiriyorMu = false;
    private bool isinlaniyorMu = false;
    private bool buyuYapiyorMu = false;
    private float saldiriNoktasiBaslangicX;

    void Start()
    {
        mevcutCan = maksimumCan;
        baslangicNoktasi = transform.position;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        kendiCollider = GetComponent<Collider2D>();

        if (sr != null) orijinalRenk = sr.color;

        if (saldiriNoktasi != null)
        {
            saldiriNoktasiBaslangicX = Mathf.Abs(saldiriNoktasi.localPosition.x);
            saldiriAlaniCollider = saldiriNoktasi.GetComponent<Collider2D>();
        }

        if (varsayilanSolaBakiyor)
        {
            sagaBakiyor = false;
            NoktalariYoneGoreGuncelle();
        }

        GameObject oyuncuObj = GameObject.FindGameObjectWithTag("Player");
        if (oyuncuObj != null)
        {
            oyuncuHedef = oyuncuObj.transform;
            oyuncuCollider = oyuncuObj.GetComponent<Collider2D>();
        }
    }

    void Update()
    {
        if (olduMu || isinlaniyorMu || buyuYapiyorMu) return;

        bool oyuncuHayatta = oyuncuHedef != null
                             && oyuncuHedef.gameObject.activeInHierarchy
                             && oyuncuHedef.CompareTag("Player");

        float mesafe = oyuncuHayatta ? Vector2.Distance(transform.position, oyuncuHedef.position) : Mathf.Infinity;
        float dikeyFark = oyuncuHayatta ? Mathf.Abs(transform.position.y - oyuncuHedef.position.y) : Mathf.Infinity;

        if (oyuncuHayatta && mesafe <= gorusMenzili && dikeyFark < 2.5f)
        {
            // 1. Nadir ışınlanma kontrolü (Arenanın oyuncuya en uzak ucuna kaçar)
            if (isinlanmaVarMi && !saldiriyorMu
                && Time.time >= sonIsinlanmaZamani + isinlanmaBeklemeSuresi
                && Time.time >= sonrakiIsinlanmaKontrolZamani)
            {
                sonrakiIsinlanmaKontrolZamani = Time.time + 2.5f;
                if (Random.value <= isinlanmaIhtimali)
                {
                    StartCoroutine(IsinlanmaSekansi());
                    return;
                }
            }

            // 2. Yakın mesafe kılıç saldırısı
            if (mesafe <= saldiriMenzili)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                YuzunuOyuncuyaDon();

                if (Time.time >= sonSaldiriZamani + saldiriBeklemeSuresi && !saldiriyorMu)
                {
                    SaldiriBaslat();
                }
            }
            // 3. Uzak mesafe büyü saldırısı (Spell Prefab bağlıysa)
            else if (buyuPrefab != null && !saldiriyorMu
                     && mesafe > saldiriMenzili + 1.2f
                     && Time.time >= sonBuyuZamani + buyuBeklemeSuresi)
            {
                StartCoroutine(BuyuSaldirisiSekansi());
                return;
            }
            // 4. Oyuncuya doğru yürüme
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
            if (devriyeGezmesin)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (anim != null) anim.SetFloat("Speed", 0f);
                return;
            }

            bool sagSiniraUlasti = sagaBakiyor && transform.position.x >= baslangicNoktasi.x + devriyeMesafesi;
            bool solSiniraUlasti = !sagaBakiyor && transform.position.x <= baslangicNoktasi.x - devriyeMesafesi;

            if ((!OndeZeminVarMi() || OndeDuvarVarMi() || sagSiniraUlasti || solSiniraUlasti) && Time.time >= sonDonusZamani + 0.35f)
            {
                YonuCevir();
            }

            float yon = sagaBakiyor ? 1f : -1f;
            rb.linearVelocity = new Vector2(yon * devriyeHizi, rb.linearVelocity.y);
        }

        if (anim != null)
        {
            float temizHiz = Mathf.Abs(rb.linearVelocity.x) < 0.1f ? 0f : Mathf.Abs(rb.linearVelocity.x);
            anim.SetFloat("Speed", temizHiz);
        }
    }

    IEnumerator IsinlanmaSekansi()
    {
        isinlaniyorMu = true;
        sonIsinlanmaZamani = Time.time;
        rb.linearVelocity = Vector2.zero;

        if (anim != null)
        {
            anim.speed = isinlanmaAnimHizi;
            anim.SetFloat("Speed", 0f);
            anim.SetTrigger("Cast");
        }

        yield return new WaitForSeconds(isinlanmaGecikmesi);

        if (!olduMu && oyuncuHedef != null)
        {
            float minX = baslangicNoktasi.x - solAlanGenisligi;
            float maxX = baslangicNoktasi.x + sagAlanGenisligi;

            // Arenanın sol ve sağ ucundan oyuncuya en uzak olan tarafı seç
            float solUzaklik = Mathf.Abs(oyuncuHedef.position.x - minX);
            float sagUzaklik = Mathf.Abs(maxX - oyuncuHedef.position.x);

            float hedefX = (solUzaklik >= sagUzaklik) ? (minX + 0.8f) : (maxX - 0.8f);
            hedefX = Mathf.Clamp(hedefX, minX, maxX);

            // Arena merkezinden hedef uca doğru duvar kontrolü
            float merkezdenYon = (hedefX >= baslangicNoktasi.x) ? 1f : -1f;
            float merkezdenMesafe = Mathf.Abs(hedefX - baslangicNoktasi.x);
            RaycastHit2D duvarEngeli = Physics2D.Raycast(baslangicNoktasi, Vector2.right * merkezdenYon, merkezdenMesafe, zeminKatmani);
            if (duvarEngeli.collider != null)
            {
                hedefX = duvarEngeli.point.x - (merkezdenYon * 1.2f);
            }

            Vector2 adayKonum = new Vector2(hedefX, transform.position.y);
            RaycastHit2D altZemin = Physics2D.Raycast(adayKonum, Vector2.down, 3f, zeminKatmani);
            if (altZemin.collider != null)
            {
                transform.position = adayKonum;
                YuzunuOyuncuyaDon();
            }
        }

        yield return new WaitForSeconds(0.45f);

        if (anim != null)
        {
            anim.speed = 1f;
        }

        isinlaniyorMu = false;
        // Uzak uca ışınlandıktan hemen sonra büyü atabilmesi için bekleme süresini sıfırla
        sonBuyuZamani = Time.time - buyuBeklemeSuresi;
    }

    IEnumerator BuyuSaldirisiSekansi()
    {
        buyuYapiyorMu = true;
        sonBuyuZamani = Time.time;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        YuzunuOyuncuyaDon();

        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetFloat("Speed", 0f);
            anim.SetTrigger("Cast");
        }

        // Büyünün oluşacağı X konumunu oyuncunun o anki yerine kilitle (kaçma payı bırakır)
        float hedefX = oyuncuHedef != null ? oyuncuHedef.position.x : transform.position.x;

        yield return new WaitForSeconds(buyuGecikmesi);

        if (!olduMu && buyuPrefab != null)
        {
            Vector2 dogumKonumu = new Vector2(hedefX, transform.position.y + buyuYukseklikOfseti);
            Instantiate(buyuPrefab, dogumKonumu, Quaternion.identity);
        }

        yield return new WaitForSeconds(0.45f);
        buyuYapiyorMu = false;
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
            anim.speed = 1f;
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
        if (oyuncuCollider != null && !oyuncuCollider.enabled) return;

        Collider2D vurulanOyuncu = null;

        if (saldiriAlaniCollider != null)
        {
            ContactFilter2D filtre = new ContactFilter2D();
            filtre.SetLayerMask(oyuncuKatmani);
            filtre.useTriggers = true;

            Collider2D[] sonuclar = new Collider2D[5];
            int sayi = Physics2D.OverlapCollider(saldiriAlaniCollider, filtre, sonuclar);
            if (sayi > 0) vurulanOyuncu = sonuclar[0];
        }
        else
        {
            vurulanOyuncu = Physics2D.OverlapCircle(saldiriNoktasi.position, saldiriAlaniYaricapi, oyuncuKatmani);
        }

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

        if (sr != null)
        {
            StopAllCoroutines();
            isinlaniyorMu = false;
            buyuYapiyorMu = false;
            if (anim != null) anim.speed = 1f;
            StartCoroutine(RenkParlamasi(hasarRengi));
        }

        if (mevcutCan <= 0)
        {
            mevcutCan = 0;
            Ol();
            return;
        }

        if ((saldiriyorMu || isinlaniyorMu || buyuYapiyorMu) && saldiridaSersemlemez)
        {
            return;
        }

        saldiriyorMu = false;
        CancelInvoke(nameof(SaldiriKilidiniAc));
        sonSaldiriZamani = Time.time;

        if (anim != null)
        {
            anim.speed = 1f;
            anim.ResetTrigger("Attack");
            anim.SetTrigger("Hurt");
        }
    }

    IEnumerator RenkParlamasi(Color efektRengi)
    {
        sr.color = efektRengi;
        yield return new WaitForSeconds(renkSuresi);
        sr.color = orijinalRenk;
    }

    void Ol()
    {
        olduMu = true;
        isinlaniyorMu = false;
        buyuYapiyorMu = false;
        StopAllCoroutines();
        CancelInvoke();
        rb.linearVelocity = Vector2.zero;

        if (kendiCollider != null && oyuncuCollider != null)
        {
            Physics2D.IgnoreCollision(kendiCollider, oyuncuCollider, true);
        }

        if (anim != null)
        {
            anim.speed = 1f;
            anim.ResetTrigger("Hurt");
            anim.ResetTrigger("Attack");
            anim.SetBool("IsDead", true);
        }

        Destroy(gameObject, olumYokOlmaSuresi);
    }

    void OnCollisionEnter2D(Collision2D carpisma)
    {
        OyuncuyaTemasHasariVer(carpisma);
    }

    void OnCollisionStay2D(Collision2D carpisma)
    {
        OyuncuyaTemasHasariVer(carpisma);
    }

    void OyuncuyaTemasHasariVer(Collision2D carpisma)
    {
        if (olduMu || isinlaniyorMu) return;
        if (oyuncuCollider != null && !oyuncuCollider.enabled) return;

        if (carpisma.gameObject.CompareTag("Player"))
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            PlayerController oyuncu = carpisma.gameObject.GetComponent<PlayerController>();
            if (oyuncu != null)
            {
                oyuncu.HasarAlVeSek(temasHasari, transform.position, geriSekmeGucu);
            }
        }
    }

    void YuzunuOyuncuyaDon()
    {
        if (oyuncuHedef == null) return;
        float xFarki = oyuncuHedef.position.x - transform.position.x;
        if (Mathf.Abs(xFarki) < 0.35f) return;

        if (xFarki > 0f && !sagaBakiyor) YonuCevir();
        else if (xFarki < 0f && sagaBakiyor) YonuCevir();
    }

    void YonuCevir()
    {
        sonDonusZamani = Time.time;
        sagaBakiyor = !sagaBakiyor;

        if (sr != null)
        {
            sr.flipX = varsayilanSolaBakiyor ? sagaBakiyor : !sagaBakiyor;
        }
        NoktalariYoneGoreGuncelle();
    }

    void NoktalariYoneGoreGuncelle()
    {
        float yon = sagaBakiyor ? 1f : -1f;

        if (saldiriNoktasi != null)
        {
            Vector3 pos = saldiriNoktasi.localPosition;
            pos.x = yon * saldiriNoktasiBaslangicX;
            saldiriNoktasi.localPosition = pos;

            Vector3 olcek = saldiriNoktasi.localScale;
            float hedefOlcekX = (varsayilanSolaBakiyor ? -yon : yon) * Mathf.Abs(olcek.x);
            saldiriNoktasi.localScale = new Vector3(hedefOlcekX, olcek.y, olcek.z);
        }

        if (kenarKontrolNoktasi != null)
        {
            Vector3 kenarPos = kenarKontrolNoktasi.localPosition;
            kenarPos.x = yon * Mathf.Abs(kenarPos.x);
            kenarKontrolNoktasi.localPosition = kenarPos;
        }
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
        Vector3 solSinir = merkez + Vector3.left * solAlanGenisligi;
        Vector3 sagSinir = merkez + Vector3.right * sagAlanGenisligi;
        Gizmos.DrawLine(solSinir + Vector3.down * 2f, solSinir + Vector3.up * 3f);
        Gizmos.DrawLine(sagSinir + Vector3.down * 2f, sagSinir + Vector3.up * 3f);
        Gizmos.DrawLine(solSinir, sagSinir);
    }
}