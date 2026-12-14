using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;

public class BossOlumSinematigi : MonoBehaviour
{
    public void Baslat(Vector3 bossKonumu, Transform oyuncu)
    {
        StartCoroutine(Sekans(bossKonumu, oyuncu));
    }

    IEnumerator Sekans(Vector3 bossKonumu, Transform oyuncu)
    {
        PlayerController pc = oyuncu != null ? oyuncu.GetComponent<PlayerController>() : null;
        if (pc != null)
        {
            pc.enabled = false;
            var rb = pc.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            var anim = pc.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetFloat("Speed", 0f);
        }

        GameObject canvasObj = new GameObject("OlumLetterboxCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<CanvasScaler>();

        RectTransform ustBar = BarOlustur(canvasObj.transform, "UstBar", true);
        RectTransform altBar = BarOlustur(canvasObj.transform, "AltBar", false);

        var cam = Object.FindFirstObjectByType<CinemachineCamera>();
        Transform eskiHedef = cam != null ? cam.Target.TrackingTarget : null;
        float eskiZoom = cam != null ? cam.Lens.OrthographicSize : 6f;

        GameObject odak = new GameObject("OlumOdak");
        odak.transform.position = bossKonumu;
        if (cam != null) cam.Target.TrackingTarget = odak.transform;

        float gecis = 0.5f;
        float t = 0f;
        while (t < gecis)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, t / gecis);
            ustBar.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 100f, oran));
            altBar.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 100f, oran));
            if (cam != null) cam.Lens.OrthographicSize = Mathf.Lerp(eskiZoom, 5.2f, oran);
            yield return null;
        }

        yield return new WaitForSeconds(1.2f);
        DropOlustur(bossKonumu + Vector3.down * 0.5f);
        yield return new WaitForSeconds(0.8f);

        if (cam != null && eskiHedef != null) cam.Target.TrackingTarget = eskiHedef;

        t = 0f;
        while (t < gecis)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, t / gecis);
            ustBar.sizeDelta = new Vector2(0f, Mathf.Lerp(100f, 0f, oran));
            altBar.sizeDelta = new Vector2(0f, Mathf.Lerp(100f, 0f, oran));
            if (cam != null) cam.Lens.OrthographicSize = Mathf.Lerp(5.2f, eskiZoom, oran);
            yield return null;
        }

        Destroy(canvasObj);
        Destroy(odak);
        if (pc != null) pc.enabled = true;
        Destroy(gameObject);
    }

    void DropOlustur(Vector3 konum)
    {
        GameObject drop = new GameObject("DashSkillDrop");
        drop.transform.position = konum;
        drop.transform.localScale = new Vector3(0.6f, 0.6f, 1f);

        var sr = drop.AddComponent<SpriteRenderer>();
        Texture2D tex = Resources.Load<Texture2D>("DashSkillIcon");
        if (tex != null)
        {
            float ppu = Mathf.Max(tex.width, tex.height);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
        }
        else
        {
            tex = new Texture2D(16, 16);
            Color[] cols = new Color[256];
            for (int i = 0; i < 256; i++) cols[i] = new Color(0.2f, 0.9f, 1f, 1f);
            tex.SetPixels(cols);
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }
        sr.sortingOrder = 10;

        var col = drop.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.7f;

        drop.AddComponent<DashDrop>();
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
