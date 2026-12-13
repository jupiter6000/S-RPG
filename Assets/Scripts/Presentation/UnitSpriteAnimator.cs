
using UnityEngine;

// TEST ONLY (not Phase 1 scope): plays a DirectionalSpriteAnimation on a unit.
// Presentation only: it reads facing and movement, never changes gameplay,
// and combat never waits for it.
//   Walking  -> cycles the frames of the screen direction the unit faces
//   Standing -> holds frame 0 of that direction (no idle set yet)
// Uses game time, so it freezes while paused.
[RequireComponent(typeof(ArmyController))]
[RequireComponent(typeof(SpriteRenderer))]
public class UnitSpriteAnimator : MonoBehaviour
{
    private ArmyController unit;
    private SpriteRenderer spriteRenderer;
    private DirectionalSpriteAnimation animationData;

    private float frameTimer;
    private int frame;
    private int lastDirection = -1;

    public void Setup(DirectionalSpriteAnimation data)
    {
        unit = GetComponent<ArmyController>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animationData = data;
        frameTimer = 0f;
        frame = 0;
        Apply(true);
    }

    private void LateUpdate()
    {
        if (animationData == null || unit == null)
            return;

        Apply(false);
    }

    private void Apply(bool force)
    {
        int direction = GetScreenDirection(unit.FacingWorldDirection, animationData.DirectionCount);

        if (unit.IsMoving)
        {
            frameTimer += Time.deltaTime;
            float frameTime = 1f / animationData.FramesPerSecond;

            while (frameTimer >= frameTime)
            {
                frameTimer -= frameTime;
                frame++;
            }
        }
        else
        {
            frame = 0;
            frameTimer = 0f;
        }

        if (!force && direction == lastDirection && spriteRenderer.sprite == animationData.GetFrame(direction, frame))
            return;

        lastDirection = direction;
        Sprite sprite = animationData.GetFrame(direction, frame);

        if (sprite != null)
            spriteRenderer.sprite = sprite;
    }

    // Nearest of `count` screen directions, counter-clockwise from East.
    private static int GetScreenDirection(Vector3 worldDirection, int count)
    {
        if (count <= 0)
            return 0;

        if (worldDirection == Vector3.zero)
            return 6 % count; // South (facing the camera) by default

        float angle = Mathf.Atan2(worldDirection.y, worldDirection.x) * Mathf.Rad2Deg;
        float step = 360f / count;
        int index = Mathf.RoundToInt(angle / step);
        return ((index % count) + count) % count;
    }
}
