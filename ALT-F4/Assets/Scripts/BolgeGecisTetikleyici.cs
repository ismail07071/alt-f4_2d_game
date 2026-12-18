using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BolgeGecisTetikleyici : MonoBehaviour
{
    [Header("Bölge Bilgisi")]
    public string bolgeBasligi = "BÖLÜM 2";
    public string bolgeAltBasligi = "KARANLIK MAĞARALAR";
    public float yaziEkrandaKalmaSuresi = 2.5f;

    [Header("Kamera Arka Plan Rengi Geçişi")]
    public bool kameraRenginiDegistir = true;
    [Tooltip("Mağara görsellerinin dış kenarlarıyla birebir uyumlu koyu ton (#141A21)")]
    public Color hedefKameraRengi = new Color(0.078f, 0.102f, 0.129f, 1f);
    public float renkGecisSuresi = 1.5f;

    [Header("Checkpoint (Yeniden Doğuş Noktası)")]
    [Tooltip("Hierarchy'deki BaslangicNoktasi objesini buraya sürükle; oyuncu mağarada ölürse burada doğar")]
    public Transform baslangicNoktasiObjesi;
    public Transform yeniDogusKonumu;

    [Header("Müzik Geçişi (İsteğe Bağlı)")]
    public AudioSource muzikCalar;
    public AudioClip yeniBolgeMuzigi;
    public float muzikGecisSuresi = 1.5f;

    private bool tetiklendiMi = false;

    void OnTriggerEnter2D(Collider2D diger)
    {
        if (tetiklendiMi || !diger.CompareTag("Player")) return;
        tetiklendiMi = true;

        // 1. Checkpoint güncelle (1. Boss'u tekrar kesmek zorunda kalmasın)
        if (baslangicNoktasiObjesi != null)
        {
            baslangicNoktasiObjesi.position = yeniDogusKonumu != null
                ? yeniDogusKonumu.position
                : diger.transform.position;
        }

        // 2. Kamera arka plan rengini yumuşakça mağara karanlığına çek
        if (kameraRenginiDegistir && Camera.main != null)
        {
            StartCoroutine(KameraRengiGecisi(Camera.main, hedefKameraRengi, renkGecisSuresi));
        }

        // 3. Sinematik bölüm yazısını göster
        StartCoroutine(BolgeYazisiGoster());

        // 4. Müzik atanmışsa yumuşak geçiş yap
        if (muzikCalar != null && yeniBolgeMuzigi != null && muzikCalar.clip != yeniBolgeMuzigi)
        {
            StartCoroutine(MuzikGecisi());
        }
    }

    IEnumerator KameraRengiGecisi(Camera cam, Color hedefRenk, float sure)
    {
        Color baslangicRenk = cam.backgroundColor;
        float gecen = 0f;

        while (gecen < sure)
        {
            gecen += Time.deltaTime;
            cam.backgroundColor = Color.Lerp(baslangicRenk, hedefRenk, gecen / sure);
            yield return null;
        }
        cam.backgroundColor = hedefRenk;
    }

    IEnumerator BolgeYazisiGoster()
    {
        GameObject canvasObj = new GameObject("BolgeGecisCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        CanvasGroup grup = canvasObj.AddComponent<CanvasGroup>();
        grup.alpha = 0f;

        // Üst küçük başlık
        Text ustYazi = YaziOlustur(canvasObj.transform, bolgeBasligi, 28, new Vector2(0, 175), new Color(0.75f, 0.65f, 0.85f));
        // Ana bölüm adı
        Text anaYazi = YaziOlustur(canvasObj.transform, bolgeAltBasligi, 54, new Vector2(0, 120), Color.white);

        // Fade In
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            grup.alpha = Mathf.Clamp01(t / 0.8f);
            yield return null;
        }

        yield return new WaitForSeconds(yaziEkrandaKalmaSuresi);

        // Fade Out
        t = 0f;
        while (t < 1.0f)
        {
            t += Time.deltaTime;
            grup.alpha = 1f - Mathf.Clamp01(t / 1.0f);
            yield return null;
        }

        Destroy(canvasObj);
    }

    Text YaziOlustur(Transform parent, string icerik, int boyut, Vector2 konum, Color renk)
    {
        GameObject obj = new GameObject("Yazi");
        obj.transform.SetParent(parent, false);

        Text txt = obj.AddComponent<Text>();
        txt.text = icerik;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = boyut;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = renk;

        Shadow golge = obj.AddComponent<Shadow>();
        golge.effectColor = new Color(0f, 0f, 0f, 0.85f);
        golge.effectDistance = new Vector2(3f, -3f);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1200, 100);
        rt.anchoredPosition = konum;
        return txt;
    }

    IEnumerator MuzikGecisi()
    {
        float baslangicSes = muzikCalar.volume;
        float yarimSure = muzikGecisSuresi * 0.5f;

        for (float t = 0; t < yarimSure; t += Time.deltaTime)
        {
            muzikCalar.volume = Mathf.Lerp(baslangicSes, 0f, t / yarimSure);
            yield return null;
        }

        muzikCalar.clip = yeniBolgeMuzigi;
        muzikCalar.Play();

        for (float t = 0; t < yarimSure; t += Time.deltaTime)
        {
            muzikCalar.volume = Mathf.Lerp(0f, baslangicSes, t / yarimSure);
            yield return null;
        }
        muzikCalar.volume = baslangicSes;
    }
}
