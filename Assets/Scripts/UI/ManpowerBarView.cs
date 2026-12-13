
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

    public void Refresh(int healthy, int wounded, int casualty, int max)
    {
        if (healthyFill == null)
            return;

        float healthyRatio = max > 0 ? Mathf.Clamp01((float)healthy / max) : 0f;
        float healthyAndWoundedRatio = max > 0 ? Mathf.Clamp01((float)(healthy + wounded) / max) : 0f;

        healthyFill.fillAmount = healthyRatio;
        healthyFill.color = Color.Lerp(colors.healthyLow, colors.healthyFull, healthyRatio);

        woundedFill.fillAmount = healthyAndWoundedRatio;
        casualtyFill.fillAmount = max > 0 ? 1f : 0f;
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
