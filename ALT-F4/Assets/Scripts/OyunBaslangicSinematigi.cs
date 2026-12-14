using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class OyunBaslangicSinematigi : MonoBehaviour
{
    [Header("Referanslar")]
    public PlayerController oyuncu;
    public Transform leftBorder;

    [Header("Yürüyüş Ayarları")]
    public float yurumeHizi = 3.5f;
    public float hedefMesafe = 4.5f;
    public float acilisSuresi = 1.6f;

    void Start()
    {
        StartCoroutine(BaslangicSekansi());
    }

    IEnumerator BaslangicSekansi()
    {
        if (oyuncu == null) oyuncu = FindAnyObjectByType<PlayerController>();
        if (leftBorder == null)
        {
            GameObject lb = GameObject.Find("LeftBorder");
            if (lb != null) leftBorder = lb.transform;
        }

        if (oyuncu == null) yield break;

        oyuncu.enabled = false;
        Rigidbody2D rb = oyuncu.GetComponent<Rigidbody2D>();
        Animator anim = oyuncu.GetComponentInChildren<Animator>();

        Collider2D leftBorderCol = leftBorder != null ? leftBorder.GetComponent<Collider2D>() : null;
        bool eskiLeftBorderCol = leftBorderCol != null && leftBorderCol.enabled;
        if (leftBorderCol != null) leftBorderCol.enabled = false;

        Vector3 baslangicPos = oyuncu.transform.position;
        if (leftBorder != null)
        {
            baslangicPos.x = leftBorder.position.x;
            oyuncu.transform.position = baslangicPos;
        }

        float hedefX = baslangicPos.x + hedefMesafe;

        // Ekranı üstten ve alttan kapatan sinematik siyah barlar
        GameObject canvasObj = new GameObject("BaslangicLetterboxCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<CanvasScaler>();

        RectTransform ustBar = BarOlustur(canvasObj.transform, "UstBar", true);
        RectTransform altBar = BarOlustur(canvasObj.transform, "AltBar", false);
        float baslangicBarYuksekligi = Screen.height * 0.5f;
        ustBar.sizeDelta = new Vector2(0f, baslangicBarYuksekligi);
        altBar.sizeDelta = new Vector2(0f, baslangicBarYuksekligi);

        // Karakter sağa doğru yürüsün
        Vector3 scale = oyuncu.transform.localScale;
        scale.x = Mathf.Abs(scale.x);
        oyuncu.transform.localScale = scale;

        float t = 0f;
        while (oyuncu.transform.position.x < hedefX || t < acilisSuresi)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / acilisSuresi));
            float barYukseklik = Mathf.Lerp(baslangicBarYuksekligi, 0f, oran);
            ustBar.sizeDelta = new Vector2(0f, barYukseklik);
            altBar.sizeDelta = new Vector2(0f, barYukseklik);

            if (oyuncu.transform.position.x < hedefX)
            {
                if (rb != null) rb.linearVelocity = new Vector2(yurumeHizi, rb.linearVelocity.y);
                if (anim != null) anim.SetFloat("Speed", 1f);
            }
            else
            {
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (anim != null) anim.SetFloat("Speed", 0f);
            }

            yield return null;
        }

        if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (anim != null) anim.SetFloat("Speed", 0f);

        Destroy(canvasObj);
        if (leftBorderCol != null) leftBorderCol.enabled = eskiLeftBorderCol;
        oyuncu.enabled = true;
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
