using UnityEngine;

public class DashDrop : MonoBehaviour
{
    private Vector3 baslangicKonumu;

    void Start()
    {
        baslangicKonumu = transform.position;
    }

    void Update()
    {
        transform.position = baslangicKonumu + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.15f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerController oyuncu = other.GetComponent<PlayerController>();
        if (oyuncu != null)
        {
            oyuncu.DashAc();
            var duvarSinematigi = FindAnyObjectByType<SagDuvarAcilisSinematigi>();
            if (duvarSinematigi != null) duvarSinematigi.Baslat(oyuncu);
        }
        Destroy(gameObject);
    }
}
