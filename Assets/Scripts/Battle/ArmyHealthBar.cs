
using UnityEngine;
using UnityEngine.UI;

// HP bar above a unit on the battlefield (Project Context 13.1):
// Healthy | Wounded | Casualty, with the Phase 1 shading from the Addendum.
public class ArmyHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ArmyController army;

    [Tooltip("Healthy fill (Image type Filled, horizontal). Wounded and Casualty layers are created from it.")]
    [SerializeField] private Image fillImage;

    [SerializeField] private ManpowerBarColors colors = ManpowerBarColors.Default;

    private ManpowerBarView view;

    private void Awake()
    {
        if (army == null)
            army = GetComponentInParent<ArmyController>();

        if (fillImage != null)
            view = new ManpowerBarView(fillImage, colors);
    }

    private void LateUpdate()
    {
        if (army == null || view == null || army.MaxHP <= 0)
            return;

        view.Refresh(army.Healthy, army.Wounded, army.Casualty, army.MaxHP);
    }
}
