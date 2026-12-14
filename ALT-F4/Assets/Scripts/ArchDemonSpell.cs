using UnityEngine;

public class ArchDemonSpell : MonoBehaviour
{
    public float hiz = 8f;
    public int hasar = 20;
    public float omur = 3f;

    private float yon = 1f;

    public void YonAyarla(float yeniYon)
    {
        yon = yeniYon >= 0f ? 1f : -1f;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * yon;
        transform.localScale = scale;
    }

    void Start()
    {
        Destroy(gameObject, omur);
    }

    void Update()
    {
        transform.Translate(Vector3.right * (yon * hiz * Time.deltaTime), Space.World);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerController oyuncu = other.GetComponent<PlayerController>();
        if (oyuncu != null)
        {
            oyuncu.HasarAl(hasar);
        }
        Destroy(gameObject);
    }
}
