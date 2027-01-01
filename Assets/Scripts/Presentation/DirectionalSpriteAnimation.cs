
using System;
using UnityEngine;

// An 8-direction sprite animation for a battlefield unit (Phase 1.5 9.2, 9.5).
// Directions are SCREEN directions, in 45-degree steps counter-clockwise
// from East: East, NorthEast, North, NorthWest, West, SouthWest, South, SouthEast.
[CreateAssetMenu(
    fileName = "DirectionalSpriteAnimation",
    menuName = "S-RPG/Presentation/Directional Sprite Animation"
)]
public class DirectionalSpriteAnimation : ScriptableObject
{
    [Serializable]
    public struct Direction
    {
        public string name;
        public Sprite[] frames;
    }

    [Tooltip("Exactly 8 entries, counter-clockwise from East.")]
    [SerializeField] private Direction[] directions = new Direction[8];

    [Tooltip("Frames per second.")]
    [SerializeField, Min(0.1f)] private float framesPerSecond = 5f;

    public float FramesPerSecond => framesPerSecond;

    public int DirectionCount => directions != null ? directions.Length : 0;

    public Sprite GetFrame(int direction, int frame)
    {
        if (directions == null || directions.Length == 0)
            return null;

        Sprite[] frames = directions[Mathf.Clamp(direction, 0, directions.Length - 1)].frames;

        if (frames == null || frames.Length == 0)
            return null;

        return frames[Mathf.Abs(frame) % frames.Length];
    }

    public int GetFrameCount(int direction)
    {
        if (directions == null || directions.Length == 0)
            return 0;

        Sprite[] frames = directions[Mathf.Clamp(direction, 0, directions.Length - 1)].frames;
        return frames != null ? frames.Length : 0;
    }
}
