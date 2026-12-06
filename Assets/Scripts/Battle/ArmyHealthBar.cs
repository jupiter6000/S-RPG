
using UnityEngine;
using UnityEngine.UI;

public class ArmyHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ArmyController army;
    [SerializeField] private Image fillImage;

    private void Awake()
    {
        if (army == null)
        {
            army = GetComponentInParent<ArmyController>();
        }
    }

    private void LateUpdate()
    {
        if (army == null || fillImage == null)
            return;

        if (army.MaxHP <= 0)
            return;

        float hpPercent =
            (float)army.CurrentHP / army.MaxHP;

        fillImage.fillAmount =
            Mathf.Clamp01(hpPercent);
    }
}
