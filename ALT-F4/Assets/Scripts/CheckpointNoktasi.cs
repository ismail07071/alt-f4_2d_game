using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CheckpointNoktasi : MonoBehaviour
{
    [Header("Doğuş Noktası Ayarları")]
    [Tooltip("Varsa Hierarchy'deki BaslangicNoktasi objesini buraya sürükle (boş bırakırsan otomatik arar)")]
    public Transform baslangicNoktasiObjesi;

    [Tooltip("Karakterin tam olarak nerede doğacağını belirler (boş bırakırsan tabelanın konumu kullanılır)")]
    public Transform ozelDogusKonumu;

    [Header("Görsel Geri Bildirim")]
    public bool yaziGoster = true;
    public string bildirimMetni = "Checkpoint Kaydedildi";
    public Color aktifTabelaRengi = new Color(0.75f, 1f, 0.85f, 1f);

    [Header("Ses")]
    [Tooltip("Checkpoint'e ilk kez gelince calinir. Bos birakilirsa ses calmaz.")]
    public AudioClip checkpointSesi;
    [Range(0f, 1f)] public float checkpointSesSeviyesi = 0.5f;

    private static bool checkpointAktif = false;
    private static string kayitliSahneAdi = "";
    private static Vector3 kayitliDogusKonumu;
    private static int kalanDogmaHakki = 1; // Toplam 1 kere checkpoint'te doğma hakkı

    private bool buTabelaTetiklendi = false;
    private SpriteRenderer sr;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void EditordePlayBaslayincaSifirla()
    {
        CheckpointSifirla();
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();

        if (baslangicNoktasiObjesi == null)
        {
            GameObject bulunan = GameObject.Find("BaslangicNoktasi");
            if (bulunan != null) baslangicNoktasiObjesi = bulunan.transform;
        }
    }

    void Start()
    {
        string aktifSahne = SceneManager.GetActiveScene().name;

        if (checkpointAktif && kayitliSahneAdi == aktifSahne)
        {
            buTabelaTetiklendi = true;
            if (sr != null) sr.color = aktifTabelaRengi;

            if (baslangicNoktasiObjesi != null)
            {
                baslangicNoktasiObjesi.position = kayitliDogusKonumu;
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                player.transform.position = new Vector3(
                    kayitliDogusKonumu.x,
                    kayitliDogusKonumu.y,
                    player.transform.position.z
                );

                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }
    }

    void OnTriggerEnter2D(Collider2D diger)
    {
        if (buTabelaTetiklendi || !diger.CompareTag("Player")) return;

        buTabelaTetiklendi = true;
        checkpointAktif = true;
        kayitliSahneAdi = SceneManager.GetActiveScene().name;
        kayitliDogusKonumu = ozelDogusKonumu != null
            ? ozelDogusKonumu.position
            : transform.position + new Vector3(0f, 0.3f, 0f);

        if (baslangicNoktasiObjesi != null)
        {
            baslangicNoktasiObjesi.position = kayitliDogusKonumu;
        }

        if (sr != null)
        {
            sr.color = aktifTabelaRengi;
        }

        if (yaziGoster)
        {
            StartCoroutine(BildirimGoster());
        }

        SesCal();
    }

    void SesCal()
    {
        if (checkpointSesi == null) return;

        GameObject gecici = new GameObject("CheckpointSesi");
        AudioSource kaynak = gecici.AddComponent<AudioSource>();
        kaynak.spatialBlend = 0f;
        kaynak.volume = checkpointSesSeviyesi;
        kaynak.clip = checkpointSesi;
        kaynak.Play();
        Destroy(gecici, checkpointSesi.length + 0.1f);
    }

    // Ölüm anında çağrılır: Checkpoint varsa ve 1 hakkı duruyorsa hakkı harcayıp true döner
    public static bool CheckpointHakkiKullan()
    {
        if (checkpointAktif && kayitliSahneAdi == SceneManager.GetActiveScene().name && kalanDogmaHakki > 0)
        {
            kalanDogmaHakki--;
            return true;
        }
        return false;
    }

    public static void CheckpointSifirla()
    {
        checkpointAktif = false;
        kayitliSahneAdi = "";
        kayitliDogusKonumu = Vector3.zero;
        kalanDogmaHakki = 1;
    }

    public static bool AktifCheckpointVarMi()
    {
        return checkpointAktif && kayitliSahneAdi == SceneManager.GetActiveScene().name;
    }

    public void BolumuSifirlaVeYenidenBaslat()
    {
        CheckpointSifirla();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator BildirimGoster()
    {
        GameObject canvasObj = new GameObject("CheckpointCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        CanvasGroup grup = canvasObj.AddComponent<CanvasGroup>();
        grup.alpha = 0f;

        GameObject yaziObj = new GameObject("CheckpointYazi");
        yaziObj.transform.SetParent(canvasObj.transform, false);

        Text txt = yaziObj.AddComponent<Text>();
        txt.text = bildirimMetni;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 32;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = new Color(0.65f, 1f, 0.75f, 1f);

        Shadow golge = yaziObj.AddComponent<Shadow>();
        golge.effectColor = new Color(0f, 0f, 0f, 0.85f);
        golge.effectDistance = new Vector2(2f, -2f);

        RectTransform rt = txt.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(800, 80);
        rt.anchoredPosition = new Vector2(0f, 220f);

        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            grup.alpha = Mathf.Clamp01(t / 0.35f);
            yield return null;
        }

        yield return new WaitForSeconds(1.4f);

        t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            grup.alpha = 1f - Mathf.Clamp01(t / 0.5f);
            yield return null;
        }

        Destroy(canvasObj);
    }
}