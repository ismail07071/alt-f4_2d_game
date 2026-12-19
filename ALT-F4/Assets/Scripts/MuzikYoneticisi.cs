using System.Collections;
using UnityEngine;

// Ambiyans muzigi ile boss gerilim muzigi arasindaki gecisi yonetir.
// Boss gelince: gerilim muzigi yumusakca girer, ambiyans tamamen kapanmadan kisilir.
// Boss olunce: gerilim muzigi yumusakca cikar, ambiyans eski seviyesine doner.
public class MuzikYoneticisi : MonoBehaviour
{
    public static MuzikYoneticisi Ornek { get; private set; }

    [Header("Kaynaklar")]
    public AudioSource ambiyans;
    public AudioSource bossMuzigi;

    [Header("Ses Seviyeleri")]
    [Range(0f, 1f)] public float ambiyansNormalSes = 0.15f;
    [Tooltip("Boss muzigi calarken ambiyansin dustugu seviye (0 degil, tamamen kapanmaz)")]
    [Range(0f, 1f)] public float ambiyansBossSes = 0.05f;
    [Range(0f, 1f)] public float bossMuzikSesi = 0.22f;

    [Header("Gecis Sureleri (saniye)")]
    public float bossGirisFade = 3f;
    public float bossCikisFade = 3.5f;

    private Coroutine gecis;

    void Awake()
    {
        Ornek = this;

        if (ambiyans != null) ambiyans.volume = ambiyansNormalSes;

        if (bossMuzigi != null)
        {
            bossMuzigi.loop = true;
            bossMuzigi.playOnAwake = false;
            bossMuzigi.spatialBlend = 0f;
            bossMuzigi.volume = 0f;
        }
    }

    void OnDestroy()
    {
        if (Ornek == this) Ornek = null;
    }

    public void BossMuzigiBaslat()
    {
        if (bossMuzigi == null) return;
        if (!bossMuzigi.isPlaying) bossMuzigi.Play();
        Gecis(bossMuzikSesi, ambiyansBossSes, bossGirisFade, false);
    }

    public void BossMuzigiBitir()
    {
        if (bossMuzigi == null) return;
        Gecis(0f, ambiyansNormalSes, bossCikisFade, true);
    }

    void Gecis(float hedefBoss, float hedefAmbiyans, float sure, bool bittiginceDurdur)
    {
        if (gecis != null) StopCoroutine(gecis);
        gecis = StartCoroutine(GecisSekansi(hedefBoss, hedefAmbiyans, sure, bittiginceDurdur));
    }

    IEnumerator GecisSekansi(float hedefBoss, float hedefAmbiyans, float sure, bool bittiginceDurdur)
    {
        float baslangicBoss = bossMuzigi != null ? bossMuzigi.volume : 0f;
        float baslangicAmbiyans = ambiyans != null ? ambiyans.volume : 0f;

        float t = 0f;
        while (t < sure)
        {
            // timeScale degisse bile (olum sinematigi vb.) gecis duzgun aksin
            t += Time.unscaledDeltaTime;
            float oran = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / sure));
            if (bossMuzigi != null) bossMuzigi.volume = Mathf.Lerp(baslangicBoss, hedefBoss, oran);
            if (ambiyans != null) ambiyans.volume = Mathf.Lerp(baslangicAmbiyans, hedefAmbiyans, oran);
            yield return null;
        }

        if (bossMuzigi != null)
        {
            bossMuzigi.volume = hedefBoss;
            if (bittiginceDurdur) bossMuzigi.Stop();
        }
        if (ambiyans != null) ambiyans.volume = hedefAmbiyans;
        gecis = null;
    }
}
