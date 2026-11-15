using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Takip Ayarlarý")]
    public Transform hedefKarakter;
    public float yumusaklik = 5f;
    public Vector3 kameraMesafesi = new Vector3(2f, 1.5f, -10f);

    [Header("Kamera Sýnýrlarý")]
    [Tooltip("Ýþaretliyse kameranýn sahnedeki ilk konumu en sol sýnýr kabul edilir.")]
    public bool baslangiciSolSinirYap = true;
    public float manuelSolSinirX = 0f;
    public float enAltY = 0f;

    private float aktifSolSinirX;

    void Start()
    {
        // Kamera sahnede nereye yerleþtirildiyse orayý en sol sýnýr olarak kilitle
        aktifSolSinirX = baslangiciSolSinirYap ? transform.position.x : manuelSolSinirX;
    }

    void LateUpdate()
    {
        if (hedefKarakter == null) return;

        // Hedef konumu hesapla ve sol sýnýrýn gerisine geçmesini engelle
        float hedefX = Mathf.Max(hedefKarakter.position.x + kameraMesafesi.x, aktifSolSinirX);
        float hedefY = Mathf.Max(hedefKarakter.position.y + kameraMesafesi.y, enAltY);

        Vector3 hedefKonum = new Vector3(hedefX, hedefY, -10f);

        transform.position = Vector3.Lerp(transform.position, hedefKonum, yumusaklik * Time.deltaTime);
    }
}