using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Can Ayarlarý")]
    public int maksimumCan = 100;
    [SerializeField] private int mevcutCan;
    private bool olduMu = false;

    [Header("Hareket ve Zýplama Ayarlarý")]
    public float hareketHizi = 6f;
    public float ziplamaGucu = 12f;

    [Header("Zemin Kontrolü (Ground Check)")]
    public Transform zeminKontrolNoktasi;
    public float kontrolYaricapi = 0.2f;
    public LayerMask zeminKatmani;

    private Rigidbody2D rb;
    private Collider2D kendiCollider;
    private Animator anim;
    private float yatayGirdi;
    private bool yerdeMi;
    private bool sagaBakiyor = true;

    void Start()
    {
        mevcutCan = maksimumCan;
        rb = GetComponent<Rigidbody2D>();
        kendiCollider = GetComponent<Collider2D>();
        anim = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (Keyboard.current == null || olduMu) return;

        // 1. Yatay hareket
        yatayGirdi = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
        {
            yatayGirdi = -1f;
        }
        else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
        {
            yatayGirdi = 1f;
        }

        // 2. Zemin kontrolü
        yerdeMi = false;
        if (zeminKontrolNoktasi != null)
        {
            Collider2D[] temaslar = Physics2D.OverlapCircleAll(zeminKontrolNoktasi.position, kontrolYaricapi, zeminKatmani);
            foreach (Collider2D col in temaslar)
            {
                if (col != kendiCollider)
                {
                    yerdeMi = true;
                    break;
                }
            }
        }

        // 3. Zýplama
        bool ziplamaBasildi = Keyboard.current.spaceKey.wasPressedThisFrame ||
                              Keyboard.current.wKey.wasPressedThisFrame ||
                              Keyboard.current.upArrowKey.wasPressedThisFrame;

        if (ziplamaBasildi && yerdeMi && rb.linearVelocity.y <= 0.1f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, ziplamaGucu);
        }

        // 4. Kombo Saldýrý (Yalnýzca Fare Sol Týk)
        bool saldiriBasildi = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (saldiriBasildi && anim != null)
        {
            AnimatorStateInfo durum = anim.GetCurrentAnimatorStateInfo(0);

            if (durum.IsName("Attack1") && durum.normalizedTime < 0.95f)
            {
                anim.ResetTrigger("Attack1");
                anim.SetTrigger("Attack2");
            }
            else if (!durum.IsName("Attack2") || durum.normalizedTime >= 0.8f)
            {
                anim.ResetTrigger("Attack2");
                anim.SetTrigger("Attack1");
            }
        }

        // 5. Yön çevirme
        if (yatayGirdi > 0 && !sagaBakiyor)
        {
            YonuCevir();
        }
        else if (yatayGirdi < 0 && sagaBakiyor)
        {
            YonuCevir();
        }

        // 6. Animator parametrelerini güncelle
        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(yatayGirdi));
            anim.SetBool("IsGrounded", yerdeMi);
            anim.SetFloat("VerticalVelocity", rb.linearVelocity.y);
        }
    }

    void FixedUpdate()
    {
        if (olduMu)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }
        rb.linearVelocity = new Vector2(yatayGirdi * hareketHizi, rb.linearVelocity.y);
    }

    public void HasarAl(int hasar)
    {
        if (olduMu) return;

        mevcutCan -= hasar;

        if (mevcutCan <= 0)
        {
            mevcutCan = 0;
            olduMu = true;
            yatayGirdi = 0f;
            if (anim != null) anim.SetBool("IsDead", true);
        }
        else
        {
            if (anim != null) anim.SetTrigger("Hurt");
        }
    }

    public void AnindaOldur()
    {
        HasarAl(maksimumCan);
    }

    void YonuCevir()
    {
        sagaBakiyor = !sagaBakiyor;
        Vector3 olcek = transform.localScale;
        olcek.x *= -1;
        transform.localScale = olcek;
    }

    void OnDrawGizmosSelected()
    {
        if (zeminKontrolNoktasi != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(zeminKontrolNoktasi.position, kontrolYaricapi);
        }
    }
}