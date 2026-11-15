using System.Collections.Generic;
using UnityEngine;

public class PlatformGenerator : MonoBehaviour
{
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

    [Header("Bölüm Sonu Boss Arenasý")]
    public GameObject bossArenaPrefab;

    private Vector3 sonKonum;

    void Start()
    {
        if (platformPrefabs == null || platformPrefabs.Count == 0) return;

        sonKonum = baslangicNoktasi != null ? baslangicNoktasi.position : transform.position;
        BolumuOlustur();
    }

    void BolumuOlustur()
    {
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

            // Kenarlarda görsel titreme olmamasý için katman sýrasýný 5 ve 6 yap
            SpriteRenderer olusanSr = olusanBlok.GetComponentInChildren<SpriteRenderer>();
            if (olusanSr != null)
            {
                olusanSr.sortingOrder = (i % 2 == 0) ? 5 : 6;
            }

            // Bir sonraki bloðun baþlangýç noktasýný bu bloðun sað ucuna taþý
            sonKonum.x += blokGenisligi - kaydirma;
        }

        if (bossArenaPrefab != null)
        {
            Instantiate(bossArenaPrefab, sonKonum, Quaternion.identity, transform);
        }
    }
}