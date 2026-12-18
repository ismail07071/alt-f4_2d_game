using UnityEngine;

public class Ok : MonoBehaviour
{
    public float hiz = 12f;
    public int hasar = 20;
    public float geriSekmeGucu = 6f;
    public float omur = 3f;

    private float yon = 1f;
    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = new Vector2(yon * hiz, 0f);
        Destroy(gameObject, omur);
    }

    public void YonAyarla(float yeniYon)
    {
        yon = yeniYon >= 0f ? 1f : -1f;
        Vector3 olcek = transform.localScale;
        olcek.x = Mathf.Abs(olcek.x) * yon;
        transform.localScale = olcek;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController oyuncu = other.GetComponent<PlayerController>();
            if (oyuncu != null)
            {
                oyuncu.HasarAlVeSek(hasar, transform.position, geriSekmeGucu);
            }
            Destroy(gameObject);
        }
        else if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            Destroy(gameObject);
        }
    }
}