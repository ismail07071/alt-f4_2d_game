using UnityEngine;

public class BossBuyu : MonoBehaviour
{
    public int hasar = 20;
    public float geriSekmeGucu = 6f;
    public float yokOlmaSuresi = 1.2f;
    public LayerMask oyuncuKatmani;
    private Collider2D buyuCollider;

    void Start()
    {
        buyuCollider = GetComponent<Collider2D>();
        Destroy(gameObject, yokOlmaSuresi);
    }

    public void BuyuHasariniUygula()
    {
        if (buyuCollider == null) return;

        ContactFilter2D filtre = new ContactFilter2D();
        filtre.SetLayerMask(oyuncuKatmani);
        filtre.useTriggers = true;

        Collider2D[] sonuclar = new Collider2D[3];
        int sayi = Physics2D.OverlapCollider(buyuCollider, filtre, sonuclar);
        if (sayi > 0 && sonuclar[0] != null)
        {
            PlayerController oyuncu = sonuclar[0].GetComponent<PlayerController>();
            if (oyuncu != null)
            {
                oyuncu.HasarAlVeSek(hasar, transform.position, geriSekmeGucu, true);
            }
        }
    }
}
