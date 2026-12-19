using UnityEngine;
using UnityEngine.UI;

// Plays a UiOverlayAnimation on a UI Image (Phase 1.5, 5.3.2 / 5.3.3).
// Uses game time, so it stops while the battle is paused (Tactical Pause,
// Battle Menu, Tutorial). Restarts from the beginning each time it is shown.
[RequireComponent(typeof(Image))]
public class UiOverlayAnimator : MonoBehaviour
{
    private Image image;
    private UiOverlayAnimation animationData;
    private float time;
    private int shownFrame = -1;
    private Color baseColor = Color.white;

    public void Setup(UiOverlayAnimation data)
    {
        image = GetComponent<Image>();
        animationData = data;
        baseColor = image.color;
        Restart();
    }

    private void OnEnable() => Restart();

    private void OnDisable()
    {
        // Leave the overlay at rest if it is shown again without animation data.
        transform.localRotation = Quaternion.identity;
    }

    private void Restart()
    {
        time = 0f;
        shownFrame = -1;
        Apply();
    }

    private void Update()
    {
        if (animationData == null)
            return;

        time += Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        if (animationData == null || image == null)
            return;

        if (animationData.FrameCount > 1 || (animationData.FrameCount == 1 && shownFrame < 0))
        {
            int frame = Mathf.FloorToInt(time * animationData.FramesPerSecond);
            if (frame != shownFrame)
            {
                shownFrame = frame;
                image.sprite = animationData.GetFrame(frame);
            }
        }

        if (animationData.PulseOpacity)
        {
            float wave = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * time / animationData.PulsePeriod);
            Color color = baseColor;
            color.a = baseColor.a * Mathf.Lerp(animationData.MinOpacity, animationData.MaxOpacity, wave);
            image.color = color;
        }

        if (animationData.Sway)
        {
            float angle = animationData.SwayDegrees * Mathf.Sin(2f * Mathf.PI * time / animationData.SwayPeriod);
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
