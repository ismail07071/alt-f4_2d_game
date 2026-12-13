using UnityEngine;

public class DusmanAnimasyonKopru : MonoBehaviour
{
    private Dusman anaDusman;
    private BossKontrol bossKontrol;

    void Awake()
    {
        anaDusman = GetComponentInParent<Dusman>();
        bossKontrol = GetComponentInParent<BossKontrol>();
    }

    public void DusmanVurusunuUygula()
    {
        if (anaDusman != null) anaDusman.DusmanVurusunuUygula();
        if (bossKontrol != null) bossKontrol.DusmanVurusunuUygula();
    }
}