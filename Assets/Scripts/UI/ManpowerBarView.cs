
using System;
using UnityEngine;
using UnityEngine.UI;

// Colors of a manpower HP bar (Project Context v1.4, Addendum "HP bar shading").
[Serializable]
public struct ManpowerBarColors
{
    [Tooltip("Healthy color at full Healthy.")]
    public Color healthyFull;

    [Tooltip("Healthy color as Healthy approaches 0.")]
    public Color healthyLow;

    public Color wounded;
    public Color casualty;

    public static ManpowerBarColors Default => new ManpowerBarColors
    {
        healthyFull = new Color(0.2f, 0.85f, 0.2f, 1f),
        healthyLow = new Color(1f, 0.55f, 0f, 1f),
        wounded = new Color(0.85f, 0.1f, 0.1f, 1f),
        casualty = Color.black
    };
}

// Draws Healthy | Wounded | Casualty on one horizontal bar (13.1, 14).
// Uses the existing Healthy fill image and creates two copies of it behind
// it: Wounded (filled to (Healthy + Wounded) / Max) and Casualty (full
// width). Presentation only: it reads values, it never changes them.
public class ManpowerBarView
{
    private readonly Image healthyFill;
    private readonly Image woundedFill;
    private readonly Image casualtyFill;
    private readonly ManpowerBarColors colors;

    public ManpowerBarView(Image healthyFill, ManpowerBarColors colors)
    {
        this.healthyFill = healthyFill;
        this.colors = colors;

        if (healthyFill == null)
            return;

        casualtyFill = CreateLayer("CasualtyFill", colors.casualty);
        woundedFill = CreateLayer("WoundedFill", colors.wounded);

        // Draw order: Casualty (back), Wounded, Healthy (front).
        int healthyIndex = healthyFill.transform.GetSiblingIndex();
        casualtyFill.transform.SetSiblingIndex(healthyIndex);
        woundedFill.transform.SetSiblingIndex(healthyIndex + 1);
    }

    private float targetHealthy;
    private float targetHealthyAndWounded;
    private float shownHealthy;
    private float shownHealthyAndWounded;
    private bool hasValue;

    // The Healthy share currently drawn (0-1), including the transition.
    public float ShownHealthyRatio => shownHealthy;

    // Sets the bar to these values at once (no transition).
    public void Refresh(int healthy, int wounded, int casualty, int max)
    {
        SetTarget(healthy, wounded, casualty, max, instant: true);
    }

    // Sets the values the bar moves toward (1.5 6.2 / 6.3). The gameplay values
    // are already final; only the picture catches up. A new target during a
    // transition just retargets it, without restarting.
    public void SetTarget(int healthy, int wounded, int casualty, int max, bool instant = false)
    {
        targetHealthy = max > 0 ? Mathf.Clamp01((float)healthy / max) : 0f;
        targetHealthyAndWounded = max > 0 ? Mathf.Clamp01((float)(healthy + wounded) / max) : 0f;

        if (casualtyFill != null)
            casualtyFill.fillAmount = max > 0 ? 1f : 0f;

        if (instant || !hasValue)
        {
            shownHealthy = targetHealthy;
            shownHealthyAndWounded = targetHealthyAndWounded;
            hasValue = true;
        }

        Apply();
    }

    // Moves the visible segments toward the target. All three segments move
    // together: Healthy shrinks while Wounded and Casualty grow.
    public void Tick(float deltaTime, float duration)
    {
        if (!hasValue)
            return;

        if (Mathf.Approximately(shownHealthy, targetHealthy) &&
            Mathf.Approximately(shownHealthyAndWounded, targetHealthyAndWounded))
            return;

        shownHealthy = HudFormulas.Approach(shownHealthy, targetHealthy, deltaTime, duration);
        shownHealthyAndWounded = HudFormulas.Approach(shownHealthyAndWounded, targetHealthyAndWounded, deltaTime, duration);
        Apply();
    }

    private void Apply()
    {
        if (healthyFill == null)
            return;

        healthyFill.fillAmount = shownHealthy;
        healthyFill.color = Color.Lerp(colors.healthyLow, colors.healthyFull, shownHealthy);
        woundedFill.fillAmount = shownHealthyAndWounded;
    }

    private Image CreateLayer(string layerName, Color color)
    {
        Image layer = UnityEngine.Object.Instantiate(healthyFill, healthyFill.transform.parent);
        layer.name = layerName;
        layer.color = color;
        layer.raycastTarget = false;

        // The copy keeps the fill settings (Filled, horizontal, from the left).
        foreach (Transform child in layer.transform)
            UnityEngine.Object.Destroy(child.gameObject);

        return layer;
    }
}
