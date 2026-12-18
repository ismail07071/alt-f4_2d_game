using UnityEngine;
using UnityEngine.SceneManagement;

public class KillZone : MonoBehaviour
{
    [Header("Ölüm Sonrasý Davranýþ")]
    [Tooltip("Ýþaretliyse bölümü baþtan baþlatýr. Ýþaretsizse karakteri Doðuþ Noktasýna ýþýnlar.")]
    public bool bolumuYenidenBaslat = true;
    public Transform dogusNoktasi;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Çarpan obje karakterimiz mi kontrol et
        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
        {
            if (bolumuYenidenBaslat)
            {
                CheckpointNoktasi.CheckpointSifirla();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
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
