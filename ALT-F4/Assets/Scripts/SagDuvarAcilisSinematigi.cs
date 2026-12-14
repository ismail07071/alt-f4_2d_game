using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;

public class SagDuvarAcilisSinematigi : MonoBehaviour
{
    [Header("Duvar Parçaları")]
    public Transform[] duvarParcalari;
    public Collider2D sagSinirCollider;
    public float inisMiktari = 3.25f;

    [Header("Sinematik Ayarları")]
    public float gecisSuresi = 0.5f;
    public float inisSuresi = 1.6f;
    public float sinematikZoom = 5.5f;

    private bool acildi = false;

    public void Baslat(PlayerController oyuncu)
    {
        if (acildi) return;
        acildi = true;
        StartCoroutine(Sekans(oyuncu));
    }

    IEnumerator Sekans(PlayerController oyuncu)
    {
        if (oyuncu != null)
        {
            oyuncu.enabled = false;
            var rb = oyuncu.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            var anim = oyuncu.GetComponentInChildren<Animator>();
            if (anim != null) anim.SetFloat("Speed", 0f);
        }

        GameObject canvasObj = new GameObject("DuvarLetterboxCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<CanvasScaler>();

        RectTransform ustBar = BarOlustur(canvasObj.transform, "UstBar", true);
        RectTransform altBar = BarOlustur(canvasObj.transform, "AltBar", false);

        var cam = FindAnyObjectByType<CinemachineCamera>();
        var confiner = cam != null ? cam.GetComponent<CinemachineConfiner2D>() : null;
        bool eskiConfiner = confiner != null && confiner.enabled;
        if (confiner != null) confiner.enabled = false;

        Transform eskiHedef = cam != null ? cam.Target.TrackingTarget : null;
        float eskiZoom = cam != null ? cam.Lens.OrthographicSize : 6f;

        Vector3 baslangicOdak = eskiHedef != null ? eskiHedef.position : (oyuncu != null ? oyuncu.transform.position : Vector3.zero);
        Vector3 duvarHedef = baslangicOdak;
        GameObject duvarOdak = null;
        if (cam != null && duvarParcalari != null && duvarParcalari.Length > 0 && duvarParcalari[0] != null)
        {
            float yon = baslangicOdak.x <= duvarParcalari[0].position.x ? -1f : 1f;
            duvarHedef = duvarParcalari[0].position + Vector3.right * (yon * 2.5f);
            duvarOdak = new GameObject("DuvarOdak");
            duvarOdak.transform.position = baslangicOdak;
            cam.Target.TrackingTarget = duvarOdak.transform;
        }

        float t = 0f;
        while (t < gecisSuresi)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, t / gecisSuresi);
            ustBar.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 100f, oran));
            altBar.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 100f, oran));
            if (duvarOdak != null) duvarOdak.transform.position = Vector3.Lerp(baslangicOdak, duvarHedef, oran);
            if (cam != null) cam.Lens.OrthographicSize = Mathf.Lerp(eskiZoom, sinematikZoom, oran);
            yield return null;
        }

        if (duvarParcalari != null && duvarParcalari.Length > 0)
        {
            Vector3[] baslangiclar = new Vector3[duvarParcalari.Length];
            for (int i = 0; i < duvarParcalari.Length; i++)
            {
                if (duvarParcalari[i] != null) baslangiclar[i] = duvarParcalari[i].position;
            }

            t = 0f;
            while (t < inisSuresi)
            {
                t += Time.deltaTime;
                float oran = Mathf.SmoothStep(0f, 1f, t / inisSuresi);
                for (int i = 0; i < duvarParcalari.Length; i++)
                {
                    if (duvarParcalari[i] != null)
                    {
                        duvarParcalari[i].position = baslangiclar[i] + Vector3.down * (inisMiktari * oran);
                    }
                }
                yield return null;
            }
        }

        if (sagSinirCollider != null) sagSinirCollider.enabled = false;

        yield return new WaitForSeconds(0.5f);

        t = 0f;
        while (t < gecisSuresi)
        {
            t += Time.deltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, t / gecisSuresi);
            ustBar.sizeDelta = new Vector2(0f, Mathf.Lerp(100f, 0f, oran));
            altBar.sizeDelta = new Vector2(0f, Mathf.Lerp(100f, 0f, oran));
            if (duvarOdak != null)
            {
                Vector3 donusHedef = eskiHedef != null ? eskiHedef.position : baslangicOdak;
                duvarOdak.transform.position = Vector3.Lerp(duvarHedef, donusHedef, oran);
            }
            if (cam != null) cam.Lens.OrthographicSize = Mathf.Lerp(sinematikZoom, eskiZoom, oran);
            yield return null;
        }

        if (cam != null && eskiHedef != null) cam.Target.TrackingTarget = eskiHedef;

        Destroy(canvasObj);
        if (duvarOdak != null) Destroy(duvarOdak);
        if (confiner != null) confiner.enabled = eskiConfiner;
        if (oyuncu != null) oyuncu.enabled = true;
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
