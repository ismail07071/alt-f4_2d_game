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
    public float saldiriMenzili = 3.0f;
    public float saldiriBeklemeSuresi = 2.4f;
    [Range(0.3f, 2f)] public float saldiriAnimHizi = 0.75f;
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

    [Header("Işınlanma (Teleport) ve Sabit Arena Sınırları")]
    public bool isinlanmaVarMi = true;
    public float isinlanmaBeklemeSuresi = 12f;
    [Range(0.05f, 1f)] public float isinlanmaIhtimali = 0.35f;
    public float isinlanmaGecikmesi = 0.85f;
    [Range(0.2f, 1f)] public float isinlanmaAnimHizi = 0.45f;
    [Tooltip("Arenanın sol duvarının içindeki sabit sınır objesi (Atanırsa Boss'un konumundan bağımsız çalışır)")]
    public Transform solSinirNoktasi;
    [Tooltip("Arenanın sağ duvarının içindeki sabit sınır objesi (Atanırsa Boss'un konumundan bağımsız çalışır)")]
    public Transform sagSinirNoktasi;
    [Tooltip("Sınır objesi atanmadıysa başlangıç konumundan sola fallback mesafesi")]
    public float solAlanGenisligi = 5.5f;
    [Tooltip("Sınır objesi atanmadıysa başlangıç konumundan sağa fallback mesafesi")]
    public float sagAlanGenisligi = 5.5f;
    [Tooltip("Boss'un gövdesinin duvarın içine girmemesi için sınır çizgisinden içeride bırakılacak güvenlik payı")]
    public float duvarGuvenlikPayi = 0.8f;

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
    private bool baslangicSagaBakiyor = false;
    private bool baslangicFlipX = false;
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
    private float saldiriNoktasiBaslangicOlcekX = 1f;
    private float kenarKontrolBaslangicX;
    private float gorselBaslangicX;
    private Coroutine renkCoroutine;
    private BossSesleri sesler;

    void Start()
    {
        sesler = GetComponent<BossSesleri>();
        mevcutCan = maksimumCan;
        baslangicNoktasi = transform.position;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        kendiCollider = GetComponent<Collider2D>();

        baslangicSagaBakiyor = !varsayilanSolaBakiyor;
        sagaBakiyor = baslangicSagaBakiyor;

        if (sr != null)
        {
            orijinalRenk = sr.color;
            baslangicFlipX = sr.flipX;
            if (sr.transform != transform)
            {
                gorselBaslangicX = sr.transform.localPosition.x;
            }
        }

        if (saldiriNoktasi != null)
        {
            saldiriNoktasiBaslangicX = saldiriNoktasi.localPosition.x;
            saldiriNoktasiBaslangicOlcekX = saldiriNoktasi.localScale.x;
            saldiriAlaniCollider = saldiriNoktasi.GetComponent<Collider2D>();
        }

        if (kenarKontrolNoktasi != null)
        {
            kenarKontrolBaslangicX = kenarKontrolNoktasi.localPosition.x;
        }

        NoktalariYoneGoreGuncelle();

        GameObject oyuncuObj = GameObject.FindGameObjectWithTag("Player");
        if (oyuncuObj != null)
        {
            oyuncuHedef = oyuncuObj.transform;
            oyuncuCollider = oyuncuObj.GetComponent<Collider2D>();
        }
    }

    void ArenaSinirlariniGetir(out float minX, out float maxX)
    {
        float hamSol = solSinirNoktasi != null
            ? solSinirNoktasi.position.x
            : (Application.isPlaying ? baslangicNoktasi.x : transform.position.x) - solAlanGenisligi;

        float hamSag = sagSinirNoktasi != null
            ? sagSinirNoktasi.position.x
            : (Application.isPlaying ? baslangicNoktasi.x : transform.position.x) + sagAlanGenisligi;

        if (hamSol > hamSag)
        {
            float gecici = hamSol;
            hamSol = hamSag;
            hamSag = gecici;
        }

        minX = hamSol + duvarGuvenlikPayi;
        maxX = hamSag - duvarGuvenlikPayi;
        if (minX > maxX)
        {
            float orta = (hamSol + hamSag) * 0.5f;
            minX = orta;
            maxX = orta;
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
            // 1. Nadir ışınlanma kontrolü (Mutlak arena sınırları içinde kalır)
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

    // Animator değerlendirmesi bittikten sonra çalışır; kliplerdeki flipX/Write Defaults ezmelerini engeller
    void LateUpdate()
    {
        if (olduMu) return;
        NoktalariYoneGoreGuncelle();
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
            ArenaSinirlariniGetir(out float minX, out float maxX);
            float oyuncuX = oyuncuCollider != null ? oyuncuCollider.bounds.center.x : oyuncuHedef.position.x;

            float minMesafe = saldiriMenzili + 1.5f;
            float maxMesafe = Mathf.Max(minMesafe + 0.5f, Mathf.Min(gorusMenzili - 2f, 8.5f));
            float secilenMesafe = Random.Range(minMesafe, maxMesafe);

            bool solaIsinlan = Random.value < 0.5f;
            float[] yonler = solaIsinlan ? new float[] { -1f, 1f } : new float[] { 1f, -1f };

            float kontrolY = kendiCollider != null ? kendiCollider.bounds.center.y : transform.position.y;
            bool isinlandi = false;

            foreach (float yon in yonler)
            {
                float hedefX = Mathf.Clamp(oyuncuX + (yon * secilenMesafe), minX, maxX);

                if (Mathf.Abs(hedefX - oyuncuX) < 2.2f) continue;

                // Bulunduğu konumdan hedefe duvar kontrolü
                float fark = hedefX - transform.position.x;
                if (Mathf.Abs(fark) > 0.1f)
                {
                    Vector2 rayYonu = fark > 0f ? Vector2.right : Vector2.left;
                    RaycastHit2D duvarEngeli = Physics2D.Raycast(new Vector2(transform.position.x, kontrolY), rayYonu, Mathf.Abs(fark), zeminKatmani);
                    if (duvarEngeli.collider != null)
                    {
                        hedefX = Mathf.Clamp(duvarEngeli.point.x - (rayYonu.x * duvarGuvenlikPayi), minX, maxX);
                    }
                }

                if (Mathf.Abs(hedefX - oyuncuX) < 2.2f) continue;

                // 1) Duvar/engel kontrolünü zemine değmeyecek şekilde collider merkezinden biraz yukarıda yap
                Vector2 kontrolMerkezi = new Vector2(hedefX, kontrolY + 0.15f);
                Vector2 kontrolBoyutu = kendiCollider != null
                    ? new Vector2(kendiCollider.bounds.size.x * 0.8f, kendiCollider.bounds.size.y * 0.65f)
                    : new Vector2(0.8f, 1.2f);
                Collider2D icerdeEngel = Physics2D.OverlapBox(kontrolMerkezi, kontrolBoyutu, 0f, zeminKatmani);
                if (icerdeEngel != null) continue;

                // 2) Altında sağlam zemin var mı?
                RaycastHit2D altZemin = Physics2D.Raycast(kontrolMerkezi, Vector2.down, 4f, zeminKatmani);
                if (altZemin.collider != null)
                {
                    transform.position = new Vector2(hedefX, transform.position.y);
                    Physics2D.SyncTransforms();
                    YuzunuOyuncuyaDon(true);
                    isinlandi = true;
                    transform.position = adayKonum;
                    YuzunuOyuncuyaDon();
                    if (sesler != null) sesler.BelirmeSesiCal();
                    break;
                }
            }

            if (!isinlandi)
            {
                Debug.Log("Boss ışınlanacak uygun nokta bulamadı (minX:" + minX + " maxX:" + maxX + ")");
            }
        }

        yield return new WaitForSeconds(0.45f);

        if (anim != null)
        {
            anim.speed = 1f;
        }

        if (!olduMu && oyuncuHedef != null)
        {
            YuzunuOyuncuyaDon(true);
        }

        isinlaniyorMu = false;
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

        yield return new WaitForSeconds(buyuGecikmesi);

        if (!olduMu && buyuPrefab != null)
        {
            float hedefX = oyuncuHedef != null
                ? (oyuncuCollider != null ? oyuncuCollider.bounds.center.x : oyuncuHedef.position.x)
                : transform.position.x;

            hedefX += 0.03f * buyuPrefab.transform.localScale.x;

            float oyuncuTabanY = oyuncuHedef != null
                ? (oyuncuCollider != null ? oyuncuCollider.bounds.min.y : oyuncuHedef.position.y)
                : transform.position.y;
            RaycastHit2D zeminHit = Physics2D.Raycast(new Vector2(hedefX, oyuncuTabanY + 1f), Vector2.down, 6f, zeminKatmani);
            float zeminY = zeminHit.collider != null ? zeminHit.point.y : oyuncuTabanY;
            float hedefY = zeminY + 2.58f;

            Vector2 dogumKonumu = new Vector2(hedefX, hedefY);
            Instantiate(buyuPrefab, dogumKonumu, Quaternion.identity);
            if (sesler != null) sesler.SaldiriSesiCal();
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
            anim.speed = saldiriAnimHizi;
            anim.SetTrigger("Attack");
        }

        if (sesler != null) sesler.SaldiriSesiCal();

        CancelInvoke(nameof(SaldiriKilidiniAc));
        Invoke(nameof(SaldiriKilidiniAc), 1.0f / Mathf.Max(0.2f, saldiriAnimHizi));
    }

    void SaldiriKilidiniAc()
    {
        saldiriyorMu = false;
        if (anim != null) anim.speed = 1f;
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
                oyuncu.HasarAlVeSek(kilicHasari, transform.position, geriSekmeGucu, true);
            }
        }
    }

    public void HasarAl(int hasar, Vector2 saldiranKonumu)
    {
        if (olduMu) return;

        mevcutCan -= hasar;

        if (sr != null)
        {
            if (renkCoroutine != null) StopCoroutine(renkCoroutine);
            renkCoroutine = StartCoroutine(RenkParlamasi(hasarRengi));
        }

        if (mevcutCan <= 0)
        {
            mevcutCan = 0;
            if (sesler != null) sesler.OlumSesiCal();
            if (MuzikYoneticisi.Ornek != null) MuzikYoneticisi.Ornek.BossMuzigiBitir();
            Ol();
            return;
        }

        if (sesler != null) sesler.HasarSesiCal();

        if ((saldiriyorMu || isinlaniyorMu || buyuYapiyorMu) && saldiridaSersemlemez)
        {
            return;
        }

        StopAllCoroutines();
        if (sr != null) renkCoroutine = StartCoroutine(RenkParlamasi(hasarRengi));
        isinlaniyorMu = false;
        buyuYapiyorMu = false;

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

        OlumSinematigiBaslat();
        Destroy(gameObject, olumYokOlmaSuresi);
    }

    void OlumSinematigiBaslat()
    {
        GameObject sinematikObj = new GameObject("BossOlumSinematigi");
        var sinematik = sinematikObj.AddComponent<BossOlumSinematigi>();
        sinematik.Baslat(transform.position, oyuncuHedef);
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
                oyuncu.HasarAlVeSek(temasHasari, transform.position, geriSekmeGucu, true);
            }
        }
    }

    void YuzunuOyuncuyaDon(bool esikYokSay = false)
    {
        if (oyuncuHedef == null) return;
        float oyuncuX = oyuncuCollider != null ? oyuncuCollider.bounds.center.x : oyuncuHedef.position.x;
        float bossX = kendiCollider != null ? kendiCollider.bounds.center.x : transform.position.x;
        float xFarki = oyuncuX - bossX;

        float esik = esikYokSay ? 0.05f : 0.35f;
        if (Mathf.Abs(xFarki) < esik) return;

        bool hedefSagaBakiyor = xFarki > 0f;
        if (hedefSagaBakiyor != sagaBakiyor)
        {
            YonuCevir();
        }
        else
        {
            NoktalariYoneGoreGuncelle();
        }
    }

    void YonuCevir()
    {
        sonDonusZamani = Time.time;
        sagaBakiyor = !sagaBakiyor;
        NoktalariYoneGoreGuncelle();
    }

    void NoktalariYoneGoreGuncelle()
    {
        bool tersCevrildi = (sagaBakiyor != baslangicSagaBakiyor);
        float carpan = tersCevrildi ? -1f : 1f;

        if (sr != null)
        {
            sr.flipX = tersCevrildi ? !baslangicFlipX : baslangicFlipX;

            if (sr.transform != transform && Mathf.Abs(gorselBaslangicX) > 0.001f)
            {
                Vector3 gorselPos = sr.transform.localPosition;
                gorselPos.x = gorselBaslangicX * carpan;
                sr.transform.localPosition = gorselPos;
            }
        }

        if (saldiriNoktasi != null)
        {
            Vector3 pos = saldiriNoktasi.localPosition;
            pos.x = saldiriNoktasiBaslangicX * carpan;
            saldiriNoktasi.localPosition = pos;

            Vector3 olcek = saldiriNoktasi.localScale;
            olcek.x = saldiriNoktasiBaslangicOlcekX * carpan;
            saldiriNoktasi.localScale = olcek;
        }

        if (kenarKontrolNoktasi != null)
        {
            Vector3 kenarPos = kenarKontrolNoktasi.localPosition;
            kenarPos.x = kenarKontrolBaslangicX * carpan;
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

        ArenaSinirlariniGetir(out float minX, out float maxX);
        Gizmos.color = Color.cyan;
        Vector3 solSinir = new Vector3(minX, transform.position.y, transform.position.z);
        Vector3 sagSinir = new Vector3(maxX, transform.position.y, transform.position.z);
        Gizmos.DrawLine(solSinir + Vector3.down * 2f, solSinir + Vector3.up * 3f);
        Gizmos.DrawLine(sagSinir + Vector3.down * 2f, sagSinir + Vector3.up * 3f);
        Gizmos.DrawLine(solSinir, sagSinir);
    }
}
