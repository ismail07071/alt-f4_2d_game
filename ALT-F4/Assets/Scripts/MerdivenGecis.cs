using UnityEngine;

public class MerdivenGecis : MonoBehaviour
{
    public Transform ayakNoktasi; // Martial Hero 2 -> GroundCheck
    public Collider2D ustMerdivenEnAltBasamak; // UstMerdivenBasamaklari -> en alt sahanlık/basamak
    public Collider2D ortaMerdivenEnAltBasamak; // OrtaMerdivenBasamaklari -> en alt basamak

    void Update()
    {
        if (ayakNoktasi == null) return;
        int oyuncuLayer = gameObject.layer;

        if (ustMerdivenEnAltBasamak != null)
        {
            bool ustAltta = ayakNoktasi.position.y < ustMerdivenEnAltBasamak.bounds.max.y - 0.15f;
            Physics2D.IgnoreLayerCollision(oyuncuLayer, LayerMask.NameToLayer("UstMerdiven"), ustAltta);
        }

        if (ortaMerdivenEnAltBasamak != null)
        {
            bool ortaAltta = ayakNoktasi.position.y < ortaMerdivenEnAltBasamak.bounds.max.y - 0.15f;
            Physics2D.IgnoreLayerCollision(oyuncuLayer, LayerMask.NameToLayer("OrtaMerdiven"), ortaAltta);
        }
    }
}