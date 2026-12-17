using UnityEngine;

// TEST ONLY (not Phase 1 scope): plays DirectionalSpriteAnimations on a unit.
// Presentation only: it reads facing, movement and attack events, never
// changes gameplay, and combat never waits for it.
//   Walking           -> cycles the walk frames of the facing direction
//   Attack resolved   -> plays the attack clip once (from the hit, which has
//                        already been applied; the animation only shows it)
//   Standing, fighting-> holds attack frame 0 (fighting stance)
//   Standing, idle    -> holds walk frame 0
// Moving always wins over an attack that is still playing.
// Uses game time, so it freezes while paused.
[RequireComponent(typeof(ArmyController))]
[RequireComponent(typeof(SpriteRenderer))]
public class UnitSpriteAnimator : MonoBehaviour
{
    private ArmyController unit;
    private SpriteRenderer spriteRenderer;
    private DirectionalSpriteAnimation walk;
    private DirectionalSpriteAnimation attack;

    private float frameTimer;
    private int walkFrame;

    private bool attackPlaying;
    private float attackTimer;

    public void Setup(DirectionalSpriteAnimation walkData, DirectionalSpriteAnimation attackData)
    {
        unit = GetComponent<ArmyController>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (unit != null)
            unit.AttackResolved -= OnAttackResolved;

        walk = walkData;
        attack = attackData;
        frameTimer = 0f;
        walkFrame = 0;
        attackPlaying = false;

        if (unit != null && attack != null)
            unit.AttackResolved += OnAttackResolved;

        Apply();
    }

    private void OnDestroy()
    {
        if (unit != null)
            unit.AttackResolved -= OnAttackResolved;
    }

    private void OnAttackResolved(AttackResult result)
    {
        attackPlaying = true;
        attackTimer = 0f;
    }

    private void LateUpdate()
    {
        if (unit == null || (walk == null && attack == null))
            return;

        Apply();
    }

    private void Apply()
    {
        DirectionalSpriteAnimation directionSource = walk != null ? walk : attack;
        int direction = GetScreenDirection(unit.FacingWorldDirection, directionSource.DirectionCount);
        Sprite sprite = null;

        if (unit.IsMoving && walk != null)
        {
            attackPlaying = false;

            frameTimer += Time.deltaTime;
            float frameTime = 1f / walk.FramesPerSecond;

            while (frameTimer >= frameTime)
            {
                frameTimer -= frameTime;
                walkFrame++;
            }

            sprite = walk.GetFrame(direction, walkFrame);
        }
        else
        {
            walkFrame = 0;
            frameTimer = 0f;

            if (attackPlaying && attack != null)
            {
                attackTimer += Time.deltaTime;
                int frame = Mathf.FloorToInt(attackTimer * attack.FramesPerSecond);
                int count = attack.GetFrameCount(direction);

                // Directions can have different frame counts: play each one through once.
                if (frame >= count)
                    attackPlaying = false;
                else
                    sprite = attack.GetFrame(direction, frame);
            }

            if (sprite == null)
            {
                bool fighting = attack != null && unit.CurrentTarget != null;
                sprite = fighting ? attack.GetFrame(direction, 0) : walk?.GetFrame(direction, 0);
            }
        }

        if (sprite != null && spriteRenderer.sprite != sprite)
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
