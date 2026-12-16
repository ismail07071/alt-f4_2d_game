using UnityEngine;
using UnityEngine.InputSystem;

public class TekYonluGecis : MonoBehaviour
{
    public Transform ayakNoktasi; // GroundCheck
    public LayerMask tekYonluKatman; // TekYonluZemin
    private float inisSuresi = 0f;
    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (ayakNoktasi == null || Keyboard.current == null) return;

        int tekYonluLayer = LayerMask.NameToLayer("TekYonluZemin");
        if (tekYonluLayer == -1) return;

        // Sadece S'ye ilk basýldýðý an 0.2 saniyeliðine aç (basýlý tutunca alttakini geçmesin)
        if (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            inisSuresi = 0.2f;
            if (rb != null && rb.linearVelocity.y >= 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -2.5f);
            }
        }

        if (inisSuresi > 0f)
        {
            inisSuresi -= Time.deltaTime;
            Physics2D.IgnoreLayerCollision(gameObject.layer, tekYonluLayer, true);
            return;
        }

        // Düþerken alttaki tahtayý kaçýrmamasý için algýlama alanýný biraz geniþlettik
        bool ustundeMi = Physics2D.OverlapCircle(ayakNoktasi.position + Vector3.down * 0.08f, 0.14f, tekYonluKatman);
        Physics2D.IgnoreLayerCollision(gameObject.layer, tekYonluLayer, !ustundeMi);
    }
}