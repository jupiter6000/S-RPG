
using System.Collections.Generic;
using UnityEngine;

// UX helper: draws a thin line from a Player Army to its attack target.
// By default only the selected Army's line is shown.
// The line stays exactly 1 screen pixel thick at any camera zoom.
public class TargetLineIndicator : MonoBehaviour
{
    [SerializeField] private ArmySelectionManager selectionManager;

    [Tooltip("Show lines for every Player Army that has a target, not only the selected one.")]
    [SerializeField] private bool showForAllPlayerArmies = false;

    [Tooltip("Alpha 100 / 255.")]
    [SerializeField] private Color lineColor = new Color(1f, 0f, 0f, 100f / 255f);

    [SerializeField, Min(0.5f)] private float widthInPixels = 1f;

    [Tooltip("Armies draw at order 10, so the line sits just behind them.")]
    [SerializeField] private int sortingOrder = 9;

    [Tooltip("Optional. Defaults to the built-in Sprites/Default material.")]
    [SerializeField] private Material lineMaterial;

    private readonly Dictionary<ArmyController, LineRenderer> lines = new();
    private readonly List<ArmyController> toRemove = new();
    private readonly HashSet<ArmyController> shownThisFrame = new();
    private readonly Stack<LineRenderer> pool = new();

    private Camera mainCamera;

    private void Awake()
    {
        if (selectionManager == null)
            selectionManager = FindAnyObjectByType<ArmySelectionManager>();

        if (lineMaterial == null)
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        shownThisFrame.Clear();

        if (showForAllPlayerArmies)
        {
            foreach (ArmyController army in
                     FindObjectsByType<ArmyController>(FindObjectsSortMode.None))
            {
                if (army.Faction == ArmyFaction.Player)
                    TryShow(army);
            }
        }
        else if (selectionManager != null)
        {
            TryShow(selectionManager.SelectedArmy);
        }

        // Hide lines whose Army lost its target, was deselected or died.
        toRemove.Clear();

        foreach (KeyValuePair<ArmyController, LineRenderer> pair in lines)
        {
            if (!shownThisFrame.Contains(pair.Key))
                toRemove.Add(pair.Key);
        }

        foreach (ArmyController army in toRemove)
        {
            LineRenderer line = lines[army];
            lines.Remove(army);
            line.gameObject.SetActive(false);
            pool.Push(line);
        }
    }

    private void TryShow(ArmyController army)
    {
        if (army == null || !army.IsOnBattlefield)
            return;

        ArmyController target = army.CurrentTarget;

        if (target == null || !target.IsOnBattlefield)
            return;

        if (!lines.TryGetValue(army, out LineRenderer line))
        {
            line = GetLine();
            lines.Add(army, line);
        }

        Vector3 from = army.transform.position;
        Vector3 to = target.transform.position;

        line.SetPosition(0, from);
        line.SetPosition(1, to);
        line.widthMultiplier = PixelsToWorld((from + to) * 0.5f, widthInPixels);

        shownThisFrame.Add(army);
    }

    private LineRenderer GetLine()
    {
        LineRenderer line;

        if (pool.Count > 0)
        {
            line = pool.Pop();
            line.gameObject.SetActive(true);
        }
        else
        {
            GameObject go = new GameObject("TargetLine");
            go.transform.SetParent(transform, false);

            line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.sharedMaterial = lineMaterial;
            line.numCapVertices = 0;
            line.numCornerVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.textureMode = LineTextureMode.Stretch;
            line.sortingOrder = sortingOrder;
        }

        line.startColor = lineColor;
        line.endColor = lineColor;

        return line;
    }

    // World-space size of N screen pixels at a given point.
    // Works for both perspective and orthographic cameras.
    private float PixelsToWorld(Vector3 worldPoint, float pixels)
    {
        if (mainCamera == null)
            return 0.01f * pixels;

        Vector3 screen = mainCamera.WorldToScreenPoint(worldPoint);
        Vector3 a = mainCamera.ScreenToWorldPoint(screen);
        Vector3 b = mainCamera.ScreenToWorldPoint(screen + new Vector3(0f, pixels, 0f));

        return Vector3.Distance(a, b);
    }
}
