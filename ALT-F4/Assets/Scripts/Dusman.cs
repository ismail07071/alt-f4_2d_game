using System.Collections;
using UnityEngine;

public class Dusman : MonoBehaviour
{
    [Header("Can Ayarları")]
    public int maksimumCan = 100;
    public float olumYokOlmaSuresi = 0.8f;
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
    [Tooltip("Sprite çizimi varsayılan olarak sola bakıyorsa işaretleyin")]
    public bool varsayilanSolaBakiyor = false;
    [Tooltip("Düşman oyuncu yakına gelene kadar devriye gezmesin, yerinde beklesin")]
    public bool devriyeGezmesin = false;

    [Header("Algılama ve Saldırı Ayarları")]
    public float gorusMenzili = 5.5f;
    public float saldiriMenzili = 1.7f;
    public float saldiriBeklemeSuresi = 1.4f;
    public Transform saldiriNoktasi;
    public float saldiriAlaniYaricapi = 0.7f;
    public LayerMask oyuncuKatmani;
    public GameObject spellPrefab;
    public Transform spellSpawnPoint;
    public bool ikinciSaldiriVarMi = false;
    [Tooltip("Düşman saldırı animasyonundayken darbe alırsa saldırısı iptal olmasın")]
    public bool saldiridaSersemlemez = true;

    [Header("Uzaktan Saldırı (Mermi / Fırlatma)")]
    public bool uzaktanSaldiriVarMi = false;
    public GameObject mermiPrefab;
    public Transform mermiCikisNoktasi;
    public float uzaktanMinMesafe = 4f;
    public float uzaktanBeklemeSuresi = 4f;
    private float sonUzaktanSaldiriZamani = -10f;

    [Header("Kalkan ve Blok Ayarları")]
    public bool kalkanVarMi = false;
    [Range(0f, 1f)] public float blokIhtimali = 0.45f;
    public float kalkanSuresi = 2f;
    public float kalkanBeklemeSuresi = 3.5f;
    public bool kalkanSonrasiKarsiSaldiri = true;
    public Color blokRengi = new Color(0.6f, 0.85f, 1f);

    [Header("Uçan Düşman Ayarları")]
    public bool ucanDusmanMi = false;
    public float dalisHizi = 11f;
    public float yukselmeHizi = 5f;
    public float maxDikeyAlgilama = 3.5f;
    public float dalisSaldiriMesafesi = 1.3f;
    public float dalisDurmaMesafesi = 0.85f;
    public float ucanSaldiriSuresi = 0.55f;
    public float olumColliderOffsetY = -0.45f;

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
    private Collider2D oyuncuCollider;

    private Vector2 baslangicNoktasi;
    private Color orijinalRenk;
    private bool sagaBakiyor = true;
    private float sonSaldiriZamani = -10f;
    private float sonDonusZamani = -10f;
    private bool saldiriyorMu = false;
    private bool siradakiIkinciSaldiri = false;
    private float saldiriNoktasiBaslangicX;

    private bool kalkanAcikMi = false;
    private float sonKalkanZamani = -10f;

    private bool oyuncuGorulduMu = false;
    private bool dalisYapiyorMu = false;
    private bool dalisVurusuTetiklendi = false;
    private Vector2 hedefDalisKonumu;
    private Vector2 dalisBaslangicKonumu;

    void Start()
    {
        mevcutCan = maksimumCan;
        baslangicNoktasi = transform.position;
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        kendiCollider = GetComponent<Collider2D>();

        if (sr != null) orijinalRenk = sr.color;
        if (saldiriNoktasi != null) saldiriNoktasiBaslangicX = Mathf.Abs(saldiriNoktasi.localPosition.x);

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
        if (olduMu) return;

        if (kalkanAcikMi)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (anim != null) anim.SetFloat("Speed", 0f);
            return;
        }

        bool oyuncuHayatta = oyuncuHedef != null
                             && oyuncuHedef.gameObject.activeInHierarchy
                             && oyuncuHedef.CompareTag("Player");

        float mesafe = oyuncuHayatta
            ? (ucanDusmanMi ? Mathf.Abs(transform.position.x - oyuncuHedef.position.x) : Vector2.Distance(transform.position, oyuncuHedef.position))
            : Mathf.Infinity;

        float dikeyFark = oyuncuHayatta ? Mathf.Abs(transform.position.y - oyuncuHedef.position.y) : Mathf.Infinity;
        float izinVerilenDikeyFark = ucanDusmanMi ? maxDikeyAlgilama : 2.5f;

        if (oyuncuHayatta && mesafe <= gorusMenzili && dikeyFark < izinVerilenDikeyFark)
        {
            if (ucanDusmanMi)
            {
                rb.linearVelocity = Vector2.zero;
                YuzunuOyuncuyaDon();

                if (!oyuncuGorulduMu)
                {
                    oyuncuGorulduMu = true;
                    sonSaldiriZamani = Time.time;
                    dalisBaslangicKonumu = new Vector2(transform.position.x, baslangicNoktasi.y);
                }

                if (dalisYapiyorMu)
                {
                    if (!dalisVurusuTetiklendi)
                    {
                        transform.position = Vector2.MoveTowards(transform.position, hedefDalisKonumu, dalisHizi * Time.deltaTime);

                        float hedefeKalanMesafe = Vector2.Distance(transform.position, hedefDalisKonumu);
                        if (hedefeKalanMesafe <= 0.15f || Vector2.Distance(transform.position, oyuncuHedef.position) <= dalisSaldiriMesafesi)
                        {
                            dalisVurusuTetiklendi = true;
                            saldiriyorMu = true;
                            if (anim != null)
                            {
                                if (ikinciSaldiriVarMi && siradakiIkinciSaldiri)
                                {
                                    anim.SetTrigger("Attack2");
                                    siradakiIkinciSaldiri = false;
                                }
                                else
                                {
                                    anim.SetTrigger("Attack");
                                    if (ikinciSaldiriVarMi)
                                        siradakiIkinciSaldiri = true;
                                }
                            }
                            CancelInvoke(nameof(UcanSaldiriyiBitir));
                            Invoke(nameof(UcanSaldiriyiBitir), ucanSaldiriSuresi);
                        }
                    }
                }
                else if (!saldiriyorMu)
                {
                    Vector2 beklemeNoktasi = new Vector2(dalisBaslangicKonumu.x, baslangicNoktasi.y);
                    transform.position = Vector2.MoveTowards(transform.position, beklemeNoktasi, yukselmeHizi * Time.deltaTime);

                    if (Time.time >= sonSaldiriZamani + saldiriBeklemeSuresi)
                    {
                        UcanDalisBaslat();
                    }
                }
            }
            else if (uzaktanSaldiriVarMi && mermiPrefab != null
                     && mesafe >= uzaktanMinMesafe
                     && mesafe <= gorusMenzili
                     && Time.time >= sonUzaktanSaldiriZamani + uzaktanBeklemeSuresi
                     && !saldiriyorMu)
            {
                UzaktanSaldiriBaslat();
                return;
            }
            else if (mesafe <= saldiriMenzili)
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
        else if (!saldiriyorMu && !dalisYapiyorMu)
        {
            if (devriyeGezmesin)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (anim != null) anim.SetFloat("Speed", 0f);
                return;
            }

            if (ucanDusmanMi)
            {
                oyuncuGorulduMu = false;
                float yeniY = Mathf.MoveTowards(transform.position.y, baslangicNoktasi.y, yukselmeHizi * Time.deltaTime);
                transform.position = new Vector2(transform.position.x, yeniY);
            }

            bool sagSiniraUlasti = sagaBakiyor && transform.position.x >= baslangicNoktasi.x + devriyeMesafesi;
            bool solSiniraUlasti = !sagaBakiyor && transform.position.x <= baslangicNoktasi.x - devriyeMesafesi;

            if ((!OndeZeminVarMi() || OndeDuvarVarMi() || sagSiniraUlasti || solSiniraUlasti) && Time.time >= sonDonusZamani + 0.35f)
            {
                YonuCevir();
            }

            float yon = sagaBakiyor ? 1f : -1f;
            rb.linearVelocity = new Vector2(yon * devriyeHizi, ucanDusmanMi ? 0f : rb.linearVelocity.y);
        }

        if (anim != null)
        {
            float temizHiz = Mathf.Abs(rb.linearVelocity.x) < 0.1f ? 0f : Mathf.Abs(rb.linearVelocity.x);
            anim.SetFloat("Speed", temizHiz);
        }
    }

    public void OyuncuSaldiriyaBasladi(Vector2 oyuncuKonumu)
    {
        if (olduMu || !kalkanVarMi || kalkanAcikMi || saldiriyorMu) return;
        if (Time.time < sonKalkanZamani + kalkanBeklemeSuresi) return;

        float mesafe = Vector2.Distance(transform.position, oyuncuKonumu);
        if (mesafe > saldiriMenzili + 1.2f) return;

        bool oyuncuOnde = (sagaBakiyor && oyuncuKonumu.x >= transform.position.x)
                          || (!sagaBakiyor && oyuncuKonumu.x <= transform.position.x);

        if (oyuncuOnde && Random.value <= blokIhtimali)
        {
            KalkanAc();
        }
    }

    void KalkanAc()
    {
        kalkanAcikMi = true;
        sonKalkanZamani = Time.time;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        if (anim != null)
        {
            anim.ResetTrigger("Attack");
            anim.ResetTrigger("Attack2");
            anim.ResetTrigger("Attack3");
            anim.ResetTrigger("Hurt");
            anim.SetBool("IsBlocking", true);
        }

        CancelInvoke(nameof(KalkanKapat));
        Invoke(nameof(KalkanKapat), kalkanSuresi);
    }

    void KalkanKapat()
    {
        kalkanAcikMi = false;

        if (anim != null)
        {
            anim.SetBool("IsBlocking", false);
        }

        if (!olduMu && kalkanSonrasiKarsiSaldiri && oyuncuHedef != null && oyuncuHedef.CompareTag("Player"))
        {
            float mesafe = Vector2.Distance(transform.position, oyuncuHedef.position);
            if (mesafe <= saldiriMenzili + 0.3f)
            {
                YuzunuOyuncuyaDon();
                SaldiriBaslat();
                return;
            }
        }

        sonSaldiriZamani = Time.time - (saldiriBeklemeSuresi * 0.5f);
    }

    void UcanDalisBaslat()
    {
        if (oyuncuHedef == null) return;

        dalisYapiyorMu = true;
        dalisVurusuTetiklendi = false;
        dalisBaslangicKonumu = new Vector2(transform.position.x, baslangicNoktasi.y);

        float yon = (oyuncuHedef.position.x >= transform.position.x) ? 1f : -1f;
        float hedefX = oyuncuHedef.position.x - (yon * dalisDurmaMesafesi);
        float hedefY = oyuncuHedef.position.y + 0.3f;
        hedefDalisKonumu = new Vector2(hedefX, hedefY);

        Invoke(nameof(UcanSaldiriyiBitir), 1.4f);
    }

    void UcanSaldiriyiBitir()
    {
        CancelInvoke(nameof(UcanSaldiriyiBitir));
        dalisYapiyorMu = false;
        dalisVurusuTetiklendi = false;
        saldiriyorMu = false;
        sonSaldiriZamani = Time.time;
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
            if (ikinciSaldiriVarMi && siradakiIkinciSaldiri)
            {
                anim.SetTrigger("Attack2");
                siradakiIkinciSaldiri = false;
            }
            else
            {
                anim.SetTrigger("Attack");
                if (ikinciSaldiriVarMi)
                    siradakiIkinciSaldiri = true;
            }
        }

        Invoke(nameof(SaldiriKilidiniAc), 0.5f);
    }

    void UzaktanSaldiriBaslat()
    {
        saldiriyorMu = true;
        sonUzaktanSaldiriZamani = Time.time;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        YuzunuOyuncuyaDon();

        if (anim != null)
        {
            anim.SetTrigger("Attack3");
        }

        CancelInvoke(nameof(SaldiriKilidiniAc));
        Invoke(nameof(SaldiriKilidiniAc), 1.0f);
    }

    void SaldiriKilidiniAc()
    {
        saldiriyorMu = false;
    }

    // Uzaktan saldırı (Attack 3 vb.) animasyonunun fırlatma karesine Animation Event olarak ekle
    public void MermiFirlat()
    {
        if (olduMu || mermiPrefab == null) return;

        Transform nokta = mermiCikisNoktasi != null ? mermiCikisNoktasi : (spellSpawnPoint != null ? spellSpawnPoint : transform);
        GameObject obj = Instantiate(mermiPrefab, nokta.position, Quaternion.identity);

        Ok firlatilan = obj.GetComponent<Ok>();
        if (firlatilan != null)
        {
            float yon = sagaBakiyor ? 1f : -1f;
            firlatilan.YonAyarla(yon);
            firlatilan.hasar = kilicHasari;
        }
    }

    public void BuyuFirlat()
    {
        if (olduMu || spellPrefab == null) return;

        Transform nokta = spellSpawnPoint != null ? spellSpawnPoint : (saldiriNoktasi != null ? saldiriNoktasi : transform);
        Vector3 cikisKonumu = nokta.position;

        bool okMu = spellPrefab.GetComponent<Ok>() != null;

        if (!okMu && oyuncuHedef != null)
        {
            cikisKonumu.x = oyuncuHedef.position.x;
        }

        GameObject obj = Instantiate(spellPrefab, cikisKonumu, Quaternion.identity);
        float yon = sagaBakiyor ? 1f : -1f;

        if (okMu)
        {
            Ok ok = obj.GetComponent<Ok>();
            ok.YonAyarla(yon);
            ok.hasar = kilicHasari;
        }
        else
        {
            Vector3 olcek = obj.transform.localScale;
            olcek.x = Mathf.Abs(olcek.x) * yon;
            obj.transform.localScale = olcek;
        }
    }

    public void DusmanVurusunuUygula()
    {
        if (olduMu || kalkanAcikMi || saldiriNoktasi == null) return;
        if (oyuncuCollider != null && !oyuncuCollider.enabled) return;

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

        if (kalkanAcikMi)
        {
            bool saldiriOndenGeliyor = (sagaBakiyor && saldiranKonumu.x >= transform.position.x)
                                       || (!sagaBakiyor && saldiranKonumu.x <= transform.position.x);

            if (saldiriOndenGeliyor)
            {
                DusmanSesleri blokSesleri = GetComponent<DusmanSesleri>();
                if (blokSesleri != null) blokSesleri.BlokSesiCal();

                if (sr != null)
                {
                    StopAllCoroutines();
                    StartCoroutine(RenkParlamasi(blokRengi));
                }
                return;
            }
        }

        mevcutCan -= hasar;

        if (sr != null)
        {
            StopAllCoroutines();
            StartCoroutine(RenkParlamasi(hasarRengi));
        }

        DusmanSesleri sesler = GetComponent<DusmanSesleri>();

        if (mevcutCan <= 0)
        {
            mevcutCan = 0;
            if (sesler != null) sesler.OlumSesiCal();
            Ol();
            return;
        }

        if (sesler != null) sesler.HasarSesiCal();

        if (saldiriyorMu && saldiridaSersemlemez)
        {
            return;
        }

        saldiriyorMu = false;
        dalisYapiyorMu = false;
        dalisVurusuTetiklendi = false;
        CancelInvoke(nameof(UcanSaldiriyiBitir));
        CancelInvoke(nameof(SaldiriKilidiniAc));

        sonSaldiriZamani = Time.time;

        if (anim != null)
        {
            anim.ResetTrigger("Attack");
            anim.ResetTrigger("Attack2");
            anim.ResetTrigger("Attack3");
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
        kalkanAcikMi = false;
        CancelInvoke();
        rb.linearVelocity = Vector2.zero;

        if (rb.gravityScale == 0f)
        {
            rb.gravityScale = 2.5f;
        }

        if (ucanDusmanMi && kendiCollider != null)
        {
            kendiCollider.offset = new Vector2(kendiCollider.offset.x, olumColliderOffsetY);
        }

        if (kendiCollider != null && oyuncuCollider != null)
        {
            Physics2D.IgnoreCollision(kendiCollider, oyuncuCollider, true);
        }

        if (anim != null)
        {
            if (kalkanVarMi) anim.SetBool("IsBlocking", false);
            anim.ResetTrigger("Hurt");
            anim.ResetTrigger("Attack");
            anim.ResetTrigger("Attack2");
            anim.ResetTrigger("Attack3");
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
        if (olduMu || temasHasari <= 0) return;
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

        if (varsayilanSolaBakiyor && sr != null)
        {
            sr.flipX = sagaBakiyor;
            NoktalariYoneGoreGuncelle();
        }
        else
        {
            Vector3 olcek = transform.localScale;
            olcek.x *= -1;
            transform.localScale = olcek;
        }
    }

    void NoktalariYoneGoreGuncelle()
    {
        if (saldiriNoktasi != null)
        {
            float yon = sagaBakiyor ? 1f : -1f;
            Vector3 pos = saldiriNoktasi.localPosition;
            pos.x = yon * saldiriNoktasiBaslangicX;
            saldiriNoktasi.localPosition = pos;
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
        Gizmos.DrawLine(merkez + Vector3.left * devriyeMesafesi, merkez + Vector3.right * devriyeMesafesi);
    }
}