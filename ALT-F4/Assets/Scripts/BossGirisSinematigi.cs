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
    public float girisBeklemesi = 2f;
    public float barYuksekligi = 110f;
    public float gecisSuresi = 0.7f;
    public float beklemeSuresi = 3.2f;
    public float sinematikZoom = 6.2f;

    private bool tetiklendi = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (tetiklendi || !other.CompareTag("Player")) return;
        tetiklendi = true;
        StartCoroutine(SinematikSekansi(other.GetComponent<PlayerController>()));
    }

    IEnumerator SinematikSekansi(PlayerController oyuncu)
    {
        if (girisBeklemesi > 0f)
        {
            yield return new WaitForSeconds(girisBeklemesi);
        }

        if (oyuncu != null)
        {
            oyuncu.enabled = false;
            var rb = oyuncu.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            var anim = oyuncu.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetFloat("Speed", 0f);
        }

        if (boss != null)
        {
            boss.gameObject.SetActive(true);
            boss.enabled = false;
            var bRb = boss.GetComponent<Rigidbody2D>();
            if (bRb != null) bRb.linearVelocity = Vector2.zero;
            var bAnim = boss.GetComponentInChildren<Animator>();
            if (bAnim != null)
            {
                bAnim.SetFloat("Speed", 0f);
                bAnim.SetTrigger("Cast");
            }

            BossSesleri bossSesleri = boss.GetComponent<BossSesleri>();
            if (bossSesleri != null) bossSesleri.BelirmeSesiCal();

            if (MuzikYoneticisi.Ornek != null) MuzikYoneticisi.Ornek.BossMuzigiBaslat();
        }

        // Letterbox UI oluştur
        GameObject canvasObj = new GameObject("SinematikLetterboxCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<CanvasScaler>();

        RectTransform ustBar = BarOlustur(canvasObj.transform, "UstBar", true);
        RectTransform altBar = BarOlustur(canvasObj.transform, "AltBar", false);

        Transform eskiHedef = cinemachineKamera != null ? cinemachineKamera.Target.TrackingTarget : null;
        float eskiZoom = cinemachineKamera != null ? cinemachineKamera.Lens.OrthographicSize : 6f;

        GameObject ortaHedefObj = null;
        if (cinemachineKamera != null && boss != null && oyuncu != null)
        {
            ortaHedefObj = new GameObject("SinematikKameraHedefi");
            ortaHedefObj.transform.position = Vector3.Lerp(oyuncu.transform.position, boss.transform.position, 0.5f);
            cinemachineKamera.Target.TrackingTarget = ortaHedefObj.transform;
        }
        else if (cinemachineKamera != null && boss != null)
        {
            cinemachineKamera.Target.TrackingTarget = boss.transform;
        }

        // Ekranı daralt ve yakınlaştır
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

        yield return new WaitForSeconds(beklemeSuresi);

        if (cinemachineKamera != null && eskiHedef != null)
        {
            cinemachineKamera.Target.TrackingTarget = eskiHedef;
        }

        // Ekranı aç ve normal zoom'a dön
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

        if (oyuncu != null) oyuncu.enabled = true;
        if (boss != null) boss.enabled = true;
        gameObject.SetActive(false);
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
