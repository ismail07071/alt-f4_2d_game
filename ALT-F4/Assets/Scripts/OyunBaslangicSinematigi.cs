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
        if (CheckpointNoktasi.AktifCheckpointVarMi())
        {
            yield break;
        }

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

        // Tüm ekranı kaplayan siyah Fade paneli oluştur
        GameObject canvasObj = new GameObject("BaslangicFadeCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<CanvasScaler>();

        Image fadeImage = TamEkranSiyahPanelOlustur(canvasObj.transform);

        // Karakter sağa doğru yürüsün
        Vector3 scale = oyuncu.transform.localScale;
        scale.x = Mathf.Abs(scale.x);
        oyuncu.transform.localScale = scale;

        float t = 0f;
        while (oyuncu.transform.position.x < hedefX || t < acilisSuresi)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / acilisSuresi));

            // Opaklığı 1'den (tam siyah) 0'a (tam şeffaf) düşür
            Color c = fadeImage.color;
            c.a = Mathf.Lerp(1f, 0f, oran);
            fadeImage.color = c;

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

    Image TamEkranSiyahPanelOlustur(Transform parent)
    {
        GameObject panelObj = new GameObject("FadePanel");
        panelObj.transform.SetParent(parent, false);
        Image img = panelObj.AddComponent<Image>();
        img.color = Color.black; // Başlangıçta alpha = 1 (tam siyah)
        img.raycastTarget = false;

        // Tüm ekranı (Stretch) kapla
        RectTransform rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        return img;
    }
}
