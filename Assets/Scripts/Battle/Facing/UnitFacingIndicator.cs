
using UnityEngine;

// Shows which way a unit faces: a small arrow just outside the unit,
// pointing in its facing direction. Visual only; reads ArmyController.
[RequireComponent(typeof(ArmyController))]
public class UnitFacingIndicator : MonoBehaviour
{
    [Tooltip("Arrow sprite pointing UP. The Archer triangle works.")]
    [SerializeField] private Sprite arrowSprite;

    [Tooltip("Distance from the unit's center, in world units.")]
    [SerializeField] private float distance = 0.45f;

    [Tooltip("Arrow size relative to the unit.")]
    [SerializeField] private float size = 0.45f;

    [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.9f);

    [Tooltip("Drawn this many orders above the unit sprite.")]
    [SerializeField] private int sortingOffset = 1;

    private ArmyController army;
    private SpriteRenderer arrow;

    private void Awake()
    {
        army = GetComponent<ArmyController>();

        GameObject arrowObject = new GameObject("FacingArrow");
        arrowObject.transform.SetParent(transform, false);
        arrowObject.transform.localScale = Vector3.one * size;

        arrow = arrowObject.AddComponent<SpriteRenderer>();
        arrow.sprite = arrowSprite;
        arrow.color = color;

        if (TryGetComponent(out SpriteRenderer body))
        {
            arrow.sortingLayerID = body.sortingLayerID;
            arrow.sortingOrder = body.sortingOrder + sortingOffset;
        }
    }

    private void LateUpdate()
    {
        Vector3 direction = army.FacingWorldDirection;

        arrow.enabled = arrowSprite != null && direction != Vector3.zero;

        if (!arrow.enabled)
            return;

        arrow.transform.position = transform.position + direction * distance;

        // The sprite points up (+Y): rotate it to the facing direction.
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
