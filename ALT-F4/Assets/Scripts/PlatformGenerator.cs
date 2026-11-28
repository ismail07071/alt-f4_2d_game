using System.Collections.Generic;
using UnityEngine;

public class PlatformGenerator : MonoBehaviour
{
    [Header("Sabit Harita Ayarlarý")]
    [Tooltip("Ayný sayý her zaman birebir ayný harita düzenini üretir.")]
    public int haritaSeed = 42;
    [Tooltip("Kapalý tutarsan oyun baþladýðýnda harita yeniden üretilmez, sahnedeki hali sabit kalýr.")]
    public bool oyundaOtomatikOlustur = false;

    [Header("Platform Prefablarý")]
    public List<GameObject> platformPrefabs;

    [Header("Bölüm Ayarlarý")]
    public int platformSayisi = 25;
    public Transform baslangicNoktasi;

    [Header("Birleþim ve Boþluk Ayarlarý")]
    [Tooltip("Bloklar arasýndaki ince çizgi boþluðunu kapatýr")]
    public float bindirmePayi = 0.08f;

    [Range(0f, 1f)]
    [Tooltip("0 yaparsan hiç boþluk býrakmaz, hepsi yan yana dizilir.")]
    public float boslukIhtimali = 0.2f;
    public float boslukGenisligi = 2.5f;

    [Header("Havada (Üst Kat) Platform Ayarlarý")]
    public bool havadaPlatformOlsun = true;
    [Tooltip("Boþ býrakýrsan yukarýdaki Platform Prefablarý listesinden seçer.")]
    public List<GameObject> havadaPlatformPrefabs;
    [Range(0f, 1f)]
    public float havadaPlatformIhtimali = 0.35f;
    public float minHavadaYukseklik = 2.2f;
    public float maxHavadaYukseklik = 3.2f;

    [Header("Bölüm Sonu Boss Arenasý")]
    public GameObject bossArenaPrefab;

    private Vector3 sonKonum;

    void Start()
    {
        if (oyundaOtomatikOlustur)
        {
            BolumuOlustur();
        }
    }

    [ContextMenu("1. Haritayi Olustur (Sahneye Sabitle)")]
    public void BolumuOlustur()
    {
        if (platformPrefabs == null || platformPrefabs.Count == 0) return;

        HaritayiTemizle();

        // Rastgeleliði bu seed numarasýna kilitler
        Random.InitState(haritaSeed);

        sonKonum = baslangicNoktasi != null ? baslangicNoktasi.position : transform.position;
        int groundLayer = LayerMask.NameToLayer("Ground");

        for (int i = 0; i < platformSayisi; i++)
        {
            bool boslukVar = false;

            // Ýsteðe baðlý parkur boþluðu ekle
            if (i > 2 && Random.value < boslukIhtimali)
            {
                sonKonum.x += boslukGenisligi;
                boslukVar = true;
            }

            int rastgeleIndex = Random.Range(0, platformPrefabs.Count);
            GameObject secilenPrefab = platformPrefabs[rastgeleIndex];

            // Bloðun gerçek sprite geniþliðini ölçekle çarparak ölç
            float blokGenisligi = 1f;
            SpriteRenderer sr = secilenPrefab.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                blokGenisligi = sr.sprite.bounds.size.x * sr.transform.lossyScale.x;
            }

            // Boþluk yoksa bloðu önceki bloðun hafifçe içine kaydýr
            float kaydirma = (i > 0 && !boslukVar) ? bindirmePayi : 0f;
            Vector3 spawnPozisyonu = new Vector3(sonKonum.x + (blokGenisligi / 2f) - kaydirma, sonKonum.y, 0f);

            GameObject olusanBlok = Instantiate(secilenPrefab, spawnPozisyonu, Quaternion.identity, transform);
            olusanBlok.name = $"Platform_{i}";

            // Kenarlarda görsel titreme olmamasý için katman sýrasýný 5 ve 6 yap
            SpriteRenderer olusanSr = olusanBlok.GetComponentInChildren<SpriteRenderer>();
            if (olusanSr != null)
            {
                olusanSr.sortingOrder = (i % 2 == 0) ? 5 : 6;
            }

            // Havada platform oluþturma (baþlangýç ve boss giriþi hariç)
            if (havadaPlatformOlsun && i > 1 && i < platformSayisi - 2 && Random.value < havadaPlatformIhtimali)
            {
                List<GameObject> havuz = (havadaPlatformPrefabs != null && havadaPlatformPrefabs.Count > 0)
                    ? havadaPlatformPrefabs
                    : platformPrefabs;

                GameObject ustPrefab = havuz[Random.Range(0, havuz.Count)];
                float yukseklik = Random.Range(minHavadaYukseklik, maxHavadaYukseklik);
                Vector3 ustPozisyon = new Vector3(spawnPozisyonu.x, sonKonum.y + yukseklik, 0f);

                GameObject ustBlok = Instantiate(ustPrefab, ustPozisyon, Quaternion.identity, transform);
                ustBlok.name = $"HavadaPlatform_{i}";

                // Prefab katmaný Default ise karakterin zýplayabilmesi için Ground yap
                if (ustBlok.layer == 0 && groundLayer != -1)
                {
                    ustBlok.layer = groundLayer;
                }

                SpriteRenderer ustSr = ustBlok.GetComponentInChildren<SpriteRenderer>();
                if (ustSr != null)
                {
                    ustSr.sortingOrder = 7;
                }
            }

            // Bir sonraki bloðun baþlangýç noktasýný bu bloðun sað ucuna taþý
            sonKonum.x += blokGenisligi - kaydirma;
        }

        if (bossArenaPrefab != null)
        {
            GameObject bossArena = Instantiate(bossArenaPrefab, sonKonum, Quaternion.identity, transform);
            bossArena.name = "BossArena";
        }
    }

    [ContextMenu("2. Haritayi Temizle")]
    public void HaritayiTemizle()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject cocuk = transform.GetChild(i).gameObject;

            // Baþlangýç noktasý objesi çocuk olarak eklendiyse onu silme
            if (baslangicNoktasi != null && cocuk == baslangicNoktasi.gameObject) continue;

            if (Application.isPlaying)
                Destroy(cocuk);
            else
                DestroyImmediate(cocuk);
        }
    }
}