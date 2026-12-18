using UnityEngine;

public class KillZone : MonoBehaviour
{
    [Header("Ölüm Sonrasý Davranýþ")]
    [Tooltip("Ýþaretliyse oyuncuyu öldürür (checkpoint hakký varsa orada doðar, yoksa You're DEAD ekraný çýkar).")]
    public bool bolumuYenidenBaslat = true;
    public Transform dogusNoktasi;

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController oyuncu = other.GetComponent<PlayerController>();
        if (oyuncu == null) oyuncu = other.GetComponentInParent<PlayerController>();

        if (oyuncu != null && other.CompareTag("Player"))
        {
            if (bolumuYenidenBaslat)
            {
                oyuncu.AnindaOldur();
            }
            else if (dogusNoktasi != null)
            {
                other.transform.position = dogusNoktasi.position;
                Rigidbody2D rb = other.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                }
            }
        }
    }
}