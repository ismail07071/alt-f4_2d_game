using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider2D))]
public class MagaraGecisSinematigi : MonoBehaviour
{
    [Header("Sahne Ayarları")]
    [Tooltip("Project panelindeki Scene 2 dosyasının uzantısız tam adı")]
    public string hedefSahneAdi = "Scene 2";

    [Header("Yürüyüş Noktaları")]
    [Tooltip("İsteğe bağlı: Merdiven başı/ortası gibi ara dönüş noktası (boş bırakılabilir)")]
    public Transform araNokta;
    [Tooltip("Mağara kapısının tam içi (boş bırakılırsa sağa doğru Varsayılan Mesafe yürür)")]
    public Transform magaraGirisNoktasi;
    public float varsayilanYurumeMesafesi = 3.5f;
    public float yurumeHizi = 2.6f;

    [Header("Mağaraya Giriş Efekti")]
    public bool karakteriKaybet = true;
    [Range(0.3f, 1f)] public float karakterKuculmeOrani = 0.72f;
    [Tooltip("Son yürüyüş segmentinin yüzde kaçından sonra küçülme ve saydamlaşma başlasın")]
    [Range(0f, 0.95f)] public float kaybolmaBaslangicOrani = 0.45f;

    [Header("Sinematik Ekran Efektleri")]
    public bool sinematikSeritler = true;
    public float seritYuksekligi = 110f;
    public float seritAcilisSuresi = 0.55f;
    public float kararmaSuresi = 0.9f;

    [Header("Bölüm Yazısı (İsteğe Bağlı)")]
    public bool bolumYazisiGoster = true;
    public string bolumYazisi = "Bölüm 2";
    public float yaziBeklemeSuresi = 1.2f;

    private bool gecisBasladi = false;

    void OnTriggerEnter2D(Collider2D diger)
    {
        if (gecisBasladi) return;

        PlayerController oyuncu = diger.GetComponent<PlayerController>();
        if (oyuncu == null) oyuncu = diger.GetComponentInParent<PlayerController>();
        if (oyuncu == null || !oyuncu.CompareTag("Player")) return;

        gecisBasladi = true;
        StartCoroutine(GecisSekansi(oyuncu));
    }

    IEnumerator GecisSekansi(PlayerController oyuncu)
    {
        Time.timeScale = 1f;

        // Düşmanların ve tehlikelerin sinematik sırasında oyuncuyu hedef almasını engelle
        oyuncu.gameObject.tag = "Untagged";

        // Dash veya hasar yanıp sönme coroutine'leri varsa temizle
        oyuncu.StopAllCoroutines();
        oyuncu.enabled = false;

        SpriteRenderer sr = oyuncu.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.enabled = true;

        Rigidbody2D rb = oyuncu.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        Animator anim = oyuncu.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.speed = 1f;
            anim.ResetTrigger("Attack1");
            anim.ResetTrigger("Attack2");
            anim.ResetTrigger("Hurt");
            anim.SetBool("IsGrounded", true);
            anim.SetFloat("VerticalVelocity", 0f);
            anim.SetFloat("Speed", 1f);
        }

        // Sinematik UI katmanını kodla oluştur
        GameObject canvasObj = new GameObject("BolumGecisCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        Image fadeImage = PanelOlustur(canvasObj.transform, "FadePanel", new Color(0f, 0f, 0f, 0f));
        TamEkranKapla(fadeImage.rectTransform);

        RectTransform ustSerit = null;
        RectTransform altSerit = null;
        if (sinematikSeritler)
        {
            ustSerit = SeritOlustur(canvasObj.transform, "UstSerit", true);
            altSerit = SeritOlustur(canvasObj.transform, "AltSerit", false);
        }

        // Yürüyüş güzergâhını oluştur (merdiven + mağara kapısı)
        Vector3 baslangicPos = oyuncu.transform.position;
        Vector3 baslangicScale = oyuncu.transform.localScale;
        Color orijinalRenk = sr != null ? sr.color : Color.white;

        List<Vector3> hedefler = new List<Vector3>();
        if (araNokta != null)
        {
            hedefler.Add(new Vector3(araNokta.position.x, araNokta.position.y, baslangicPos.z));
        }

        Vector3 sonHedef = magaraGirisNoktasi != null
            ? new Vector3(magaraGirisNoktasi.position.x, magaraGirisNoktasi.position.y, baslangicPos.z)
            : baslangicPos + new Vector3(varsayilanYurumeMesafesi, 0f, 0f);
        hedefler.Add(sonHedef);

        float hiz = Mathf.Max(0.1f, yurumeHizi);
        float seritSure = Mathf.Max(0.01f, seritAcilisSuresi);
        float seritGecen = 0f;

        for (int i = 0; i < hedefler.Count; i++)
        {
            Vector3 segmentBaslangic = oyuncu.transform.position;
            Vector3 hedef = hedefler[i];
            float segmentMesafe = Vector3.Distance(segmentBaslangic, hedef);
            bool sonSegment = (i == hedefler.Count - 1);

            while ((oyuncu.transform.position - hedef).sqrMagnitude > 0.0004f)
            {
                float dt = Time.deltaTime;
                oyuncu.transform.position = Vector3.MoveTowards(oyuncu.transform.position, hedef, hiz * dt);

                float yon = (hedef.x >= oyuncu.transform.position.x) ? 1f : -1f;
                float olcekCarpani = 1f;

                if (seritGecen < seritSure)
                {
                    seritGecen += dt;
                    SeritYuksekligiAyarla(ustSerit, altSerit, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(seritGecen / seritSure)));
                }

                if (sonSegment && segmentMesafe > 0.01f)
                {
                    float ilerleme = Mathf.Clamp01(1f - (Vector3.Distance(oyuncu.transform.position, hedef) / segmentMesafe));
                    if (ilerleme >= kaybolmaBaslangicOrani)
                    {
                        float kaybolmaOran = Mathf.InverseLerp(kaybolmaBaslangicOrani, 1f, ilerleme);
                        float yumusakOran = Mathf.SmoothStep(0f, 1f, kaybolmaOran);

                        if (karakteriKaybet)
                        {
                            olcekCarpani = Mathf.Lerp(1f, karakterKuculmeOrani, yumusakOran);
                            if (sr != null)
                            {
                                Color c = orijinalRenk;
                                c.a = Mathf.Lerp(orijinalRenk.a, 0f, yumusakOran);
                                sr.color = c;
                            }
                        }

                        Color fc = fadeImage.color;
                        fc.a = Mathf.Lerp(0f, 0.35f, yumusakOran);
                        fadeImage.color = fc;
                    }
                }

                oyuncu.transform.localScale = new Vector3(
                    Mathf.Abs(baslangicScale.x) * olcekCarpani * yon,
                    baslangicScale.y * olcekCarpani,
                    baslangicScale.z
                );

                yield return null;
            }
        }

        if (karakteriKaybet && sr != null)
        {
            Color c = orijinalRenk;
            c.a = 0f;
            sr.color = c;
        }

        if (anim != null) anim.SetFloat("Speed", 0f);

        // Sinematik şeritler henüz tam açılmadıysa tamamla
        while (seritGecen < seritSure)
        {
            seritGecen += Time.deltaTime;
            SeritYuksekligiAyarla(ustSerit, altSerit, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(seritGecen / seritSure)));
            yield return null;
        }

        // Ekranı tamamen siyaha karart
        float baslangicAlpha = fadeImage.color.a;
        float t = 0f;
        float fadeSure = Mathf.Max(0.05f, kararmaSuresi);
        while (t < fadeSure)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fadeSure));
            Color fc = fadeImage.color;
            fc.a = Mathf.Lerp(baslangicAlpha, 1f, oran);
            fadeImage.color = fc;
            yield return null;
        }

        // İsteğe bağlı bölüm yazısı
        if (bolumYazisiGoster && !string.IsNullOrWhiteSpace(bolumYazisi))
        {
            CanvasGroup yaziGrup = BolumYazisiOlustur(canvasObj.transform, bolumYazisi);

            t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                yaziGrup.alpha = Mathf.Clamp01(t / 0.5f);
                yield return null;
            }

            yield return new WaitForSeconds(yaziBeklemeSuresi);

            t = 0f;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                yaziGrup.alpha = 1f - Mathf.Clamp01(t / 0.5f);
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(0.25f);
        }

        // Eski bölümün checkpoint bilgisini temizle ve yeni sahneyi yükle
        CheckpointNoktasi.CheckpointSifirla();
        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(hedefSahneAdi))
        {
            Debug.LogError($"'{hedefSahneAdi}' sahnesi yüklenemedi! File > Build Profiles > Scene List içine eklendiğinden ve sahne adının birebir aynı olduğundan emin ol.");
            yield break;
        }

        AsyncOperation yukleme = SceneManager.LoadSceneAsync(hedefSahneAdi);
        while (yukleme != null && !yukleme.isDone)
        {
            yield return null;
        }
    }

    Image PanelOlustur(Transform parent, string isim, Color renk)
    {
        GameObject obj = new GameObject(isim);
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = renk;
        img.raycastTarget = false;
        return img;
    }

    void TamEkranKapla(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    RectTransform SeritOlustur(Transform parent, string isim, bool ustMu)
    {
        Image img = PanelOlustur(parent, isim, Color.black);
        RectTransform rt = img.rectTransform;
        float anchorY = ustMu ? 1f : 0f;
        rt.anchorMin = new Vector2(0f, anchorY);
        rt.anchorMax = new Vector2(1f, anchorY);
        rt.pivot = new Vector2(0.5f, anchorY);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 0f);
        return rt;
    }

    void SeritYuksekligiAyarla(RectTransform ust, RectTransform alt, float oran)
    {
        float yukseklik = seritYuksekligi * oran;
        if (ust != null) ust.sizeDelta = new Vector2(0f, yukseklik);
        if (alt != null) alt.sizeDelta = new Vector2(0f, yukseklik);
    }

    CanvasGroup BolumYazisiOlustur(Transform parent, string metin)
    {
        GameObject yaziObj = new GameObject("BolumGecisYazisi");
        yaziObj.transform.SetParent(parent, false);

        CanvasGroup grup = yaziObj.AddComponent<CanvasGroup>();
        grup.alpha = 0f;

        Text txt = yaziObj.AddComponent<Text>();
        txt.text = metin;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 56;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        txt.raycastTarget = false;

        Shadow golge = yaziObj.AddComponent<Shadow>();
        golge.effectColor = new Color(0f, 0f, 0f, 0.9f);
        golge.effectDistance = new Vector2(3f, -3f);

        RectTransform rt = txt.rectTransform;
        rt.sizeDelta = new Vector2(900f, 120f);
        rt.anchoredPosition = Vector2.zero;

        return grup;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 baslangic = transform.position;
        Vector3 son = magaraGirisNoktasi != null
            ? magaraGirisNoktasi.position
            : baslangic + Vector3.right * varsayilanYurumeMesafesi;

        Gizmos.color = Color.cyan;
        if (araNokta != null)
        {
            Gizmos.DrawLine(baslangic, araNokta.position);
            Gizmos.DrawLine(araNokta.position, son);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(araNokta.position, 0.25f);
        }
        else
        {
            Gizmos.DrawLine(baslangic, son);
        }

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(son, 0.3f);
    }
}
