using UnityEngine;

public class KapiGecis : MonoBehaviour
{
    public Transform hedefKapi; // SolKapi -> SagKapi'yi, SagKapi -> SolKapi'yi sürükle
    public float beklemeSuresi = 0.5f; // Sürekli gidip gelmeyi önlemek için

    private static float sonGecisZamani = -10f;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (hedefKapi == null || Time.time < sonGecisZamani + beklemeSuresi) return;

        sonGecisZamani = Time.time;

        // Karakterin Y (yükseklik) deðerini koruyarak hedef kapýnýn X konumuna ýþýnla
        Vector3 yeniKonum = new Vector3(hedefKapi.position.x, other.transform.position.y, other.transform.position.z);
        other.transform.position = yeniKonum;
    }
}