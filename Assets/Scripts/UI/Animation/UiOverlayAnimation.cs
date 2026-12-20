using UnityEngine;

// Presentation data for a looping UI overlay animation (Phase 1.5, 5.3):
// a frame sequence (sprite sheet frames, e.g. converted from a GIF), plus
// optional subtle motion. All timing lives here, not in UI scripts (6.6).
// With a single frame, only the motion plays; add frames to animate the art.
[CreateAssetMenu(menuName = "S-RPG/Presentation/UI Overlay Animation", fileName = "UiOverlayAnimation")]
public class UiOverlayAnimation : ScriptableObject
{
    [Header("Frames")]
    [Tooltip("Sprite sheet frames in order. Empty keeps the Image's own sprite.")]
    [SerializeField] private Sprite[] frames = new Sprite[0];
    [SerializeField, Min(0.1f)] private float framesPerSecond = 8f;

    [Header("Opacity pulse")]
    [SerializeField] private bool pulseOpacity;
    [SerializeField, Range(0f, 1f)] private float minOpacity = 0.7f;
    [SerializeField, Range(0f, 1f)] private float maxOpacity = 1f;
    [SerializeField, Min(0.1f)] private float pulsePeriod = 1.6f;

    [Header("Sway (rotation around the pivot)")]
    [SerializeField] private bool sway;
    [SerializeField, Range(0f, 45f)] private float swayDegrees = 6f;
    [SerializeField, Min(0.1f)] private float swayPeriod = 1.4f;

    public int FrameCount => frames != null ? frames.Length : 0;
    public float FramesPerSecond => framesPerSecond;
    public bool PulseOpacity => pulseOpacity;
    public float MinOpacity => minOpacity;
    public float MaxOpacity => maxOpacity;
    public float PulsePeriod => pulsePeriod;
    public bool Sway => sway;
    public float SwayDegrees => swayDegrees;
    public float SwayPeriod => swayPeriod;

    public Sprite GetFrame(int index)
    {
        int count = FrameCount;
        if (count == 0)
            return null;

        return frames[((index % count) + count) % count];
    }
}
