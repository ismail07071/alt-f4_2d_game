using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;

public class BossGirisSinematigi : MonoBehaviour
{
    [Header("Referanslar")]
    public BossKontrol boss;
    public CinemachineCamera cinemachineKamera;

    [Header("Sinematik Ayarları")]
    public float girisBeklemesi = 1.5f;
    public float barYuksekligi = 110f;
    public float gecisSuresi = 0.65f;
    public float bossBelirmeSuresi = 0.8f;
    public float beklemeSuresi = 1.8f;
    public float sinematikZoom = 4.2f;

    private bool tetiklendi = false;
    private SpriteRenderer[] bossRenderers;
    private Color[] orijinalRenkler;
    private Collider2D bossCol;
    private Rigidbody2D bossRb;

    void Start()
    {
        if (boss == null)
        {
            boss = GetComponentInParent<BossKontrol>();
        }

        if (boss != null)
        {
            boss.enabled = false;

            bossRb = boss.GetComponent<Rigidbody2D>();
            if (bossRb != null)
            {
                bossRb.linearVelocity = Vector2.zero;
                bossRb.simulated = false;
            }

            bossCol = boss.GetComponent<Collider2D>();
            if (bossCol != null) bossCol.enabled = false;

            bossRenderers = boss.GetComponentsInChildren<SpriteRenderer>(true);
            orijinalRenkler = new Color[bossRenderers.Length];
            for (int i = 0; i < bossRenderers.Length; i++)
            {
                orijinalRenkler[i] = bossRenderers[i].color;
                Color gizli = orijinalRenkler[i];
                gizli.a = 0f;
                bossRenderers[i].color = gizli;
                bossRenderers[i].enabled = false;
            }
        }
        else
        {
            Debug.LogWarning("BossGirisSinematigi: Boss referansı atanmamış!");
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (tetiklendi) return;

        PlayerController oyuncu = other.CompareTag("Player")
            ? other.GetComponent<PlayerController>()
            : other.GetComponentInParent<PlayerController>();

        if (oyuncu == null && !other.CompareTag("Player")) return;

        tetiklendi = true;
        Debug.Log("Boss arena girişi tetiklendi, sinematik başlıyor...");
        StartCoroutine(SinematikSekansi(oyuncu));
    }

    IEnumerator SinematikSekansi(PlayerController oyuncu)
    {
        if (girisBeklemesi > 0f)
        {
            yield return new WaitForSeconds(girisBeklemesi);
        }

        // Oyuncuyu sinematik boyunca durdur
        if (oyuncu != null)
        {
            oyuncu.enabled = false;
            var rb = oyuncu.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            var anim = oyuncu.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetFloat("Speed", 0f);
        }

        // Sinematik siyah barları (Letterbox) oluştur
        GameObject canvasObj = new GameObject("SinematikLetterboxCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<CanvasScaler>();

        RectTransform ustBar = BarOlustur(canvasObj.transform, "UstBar", true);
        RectTransform altBar = BarOlustur(canvasObj.transform, "AltBar", false);

        Transform eskiHedef = cinemachineKamera != null ? cinemachineKamera.Target.TrackingTarget : null;
        float eskiZoom = cinemachineKamera != null ? cinemachineKamera.Lens.OrthographicSize : 4.8f;

        GameObject ortaHedefObj = null;
        if (cinemachineKamera != null && boss != null && oyuncu != null)
        {
            ortaHedefObj = new GameObject("SinematikKameraHedefi");
            ortaHedefObj.transform.position = Vector3.Lerp(oyuncu.transform.position, boss.transform.position, 0.55f);
            cinemachineKamera.Target.TrackingTarget = ortaHedefObj.transform;
        }
        else if (cinemachineKamera != null && boss != null)
        {
            cinemachineKamera.Target.TrackingTarget = boss.transform;
        }

        // 1. Ekranı daralt ve kamerayı yaklaştır
        float t = 0f;
        while (t < gecisSuresi)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, t / gecisSuresi);
            ustBar.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, barYuksekligi, oran));
            altBar.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, barYuksekligi, oran));
            if (cinemachineKamera != null)
            {
                cinemachineKamera.Lens.OrthographicSize = Mathf.Lerp(eskiZoom, sinematikZoom, oran);
            }
            yield return null;
        }

        // 2. Boss'u görünmezlikten aniden/efektli şekilde sahneye çıkar
        if (boss != null)
        {
            if (bossRb != null)
            {
                bossRb.simulated = true;
                bossRb.linearVelocity = Vector2.zero;
            }

            if (bossRenderers != null)
            {
                for (int i = 0; i < bossRenderers.Length; i++)
                {
                    bossRenderers[i].enabled = true;
                }
            }

            var bAnim = boss.GetComponentInChildren<Animator>();
            if (bAnim != null)
            {
                bAnim.SetFloat("Speed", 0f);
                bAnim.SetTrigger("Cast");
            }

            float belirmeT = 0f;
            float sure = Mathf.Max(0.05f, bossBelirmeSuresi);
            while (belirmeT < sure)
            {
                belirmeT += Time.deltaTime;
                float alfaOrani = Mathf.SmoothStep(0f, 1f, belirmeT / sure);
                if (bossRenderers != null)
                {
                    for (int i = 0; i < bossRenderers.Length; i++)
                    {
                        Color c = orijinalRenkler[i];
                        c.a = Mathf.Lerp(0f, orijinalRenkler[i].a, alfaOrani);
                        bossRenderers[i].color = c;
                    }
                }
                yield return null;
            }

            if (bossRenderers != null)
            {
                for (int i = 0; i < bossRenderers.Length; i++)
                {
                    bossRenderers[i].color = orijinalRenkler[i];
                }
            }

            if (bossCol != null) bossCol.enabled = true;
        }

        yield return new WaitForSeconds(beklemeSuresi);

        // 3. Kamerayı tekrar oyuncuya döndür
        if (cinemachineKamera != null && eskiHedef != null)
        {
            cinemachineKamera.Target.TrackingTarget = eskiHedef;
        }

        t = 0f;
        while (t < gecisSuresi)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, t / gecisSuresi);
            ustBar.sizeDelta = new Vector2(0f, Mathf.Lerp(barYuksekligi, 0f, oran));
            altBar.sizeDelta = new Vector2(0f, Mathf.Lerp(barYuksekligi, 0f, oran));
            if (cinemachineKamera != null)
            {
                cinemachineKamera.Lens.OrthographicSize = Mathf.Lerp(sinematikZoom, eskiZoom, oran);
            }
            yield return null;
        }

        Destroy(canvasObj);
        if (ortaHedefObj != null) Destroy(ortaHedefObj);

        // 4. Kontrolü geri ver ve savaşı başlat
        if (oyuncu != null) oyuncu.enabled = true;
        if (boss != null) boss.enabled = true;

        Destroy(this);
    }

    RectTransform BarOlustur(Transform parent, string isim, bool ustMu)
    {
        GameObject barObj = new GameObject(isim);
        barObj.transform.SetParent(parent, false);
        Image img = barObj.AddComponent<Image>();
        img.color = Color.black;

        RectTransform rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, ustMu ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, ustMu ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, ustMu ? 1f : 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        return rt;
    }
}
