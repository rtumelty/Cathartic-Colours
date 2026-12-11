using UnityEngine;
using UnityEngine.UIElements;
using Unity.Scripting.LifecycleManagement;

/// <summary>
/// Measures the header and footer of the in-game UI and reports how many pixels they take (CC-059.1). It registers
/// for geometry changes at once and reports as soon as the layout is valid, so the board can be fitted in the first
/// frames; every later geometry change reports again.
/// </summary>
[NoAutoStaticsCleanup]
public class LayoutObserver
{
    /// <summary>
    /// Test hook: while true no layout is reported, so a test can check what happens when none arrives (the renderer's
    /// fallback fit). Always false in a game.
    /// </summary>
    public static bool SuppressNotifications;

    private readonly UIDocument uiDocument;

    public delegate void LayoutRecalculatedHandler(float topPadding, float bottomPadding);
    public event LayoutRecalculatedHandler OnLayoutRecalculated;

    public LayoutObserver(UIDocument uiDocument)
    {
        this.uiDocument = uiDocument;

        // GeometryChangedEvent does not bubble, so the header and the footer are watched as well as the root: any of
        // them can be the last to get its size.
        var root = uiDocument.rootVisualElement;
        root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        root.Q<VisualElement>("header")?.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        root.Q<VisualElement>("footer")?.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
    }

    private void OnGeometryChanged(GeometryChangedEvent evt)
    {
        CalculateAndNotifyLayout();
    }

    private void CalculateAndNotifyLayout()
    {
        if (SuppressNotifications) return;

        var root = uiDocument.rootVisualElement;
        var headerElement = root.Q<VisualElement>("header");
        var footerElement = root.Q<VisualElement>("footer");

        // Not valid until the root has a size and the header and footer, where they exist, have theirs: a first pass
        // that has not laid them out yet would fit the board to the wrong space.
        float rootHeight = root.resolvedStyle.height;
        if (float.IsNaN(rootHeight) || rootHeight <= 0) return;
        if (headerElement != null && !(headerElement.worldBound.height > 0)) return;
        if (footerElement != null && !(footerElement.worldBound.height > 0)) return;

        // Calculate actual space occupied from screen edges
        float topPadding = 0;
        float bottomPadding = 0;

        if (headerElement != null)
        {
            var headerBounds = headerElement.worldBound;
            if (headerBounds.yMax > 0)
            {
                topPadding = headerBounds.yMax;
            }
        }

        if (footerElement != null)
        {
            var footerBounds = footerElement.worldBound;
            if (footerBounds.yMin < rootHeight)
            {
                bottomPadding = rootHeight - footerBounds.yMin;
            }
        }

        OnLayoutRecalculated?.Invoke(topPadding, bottomPadding);
    }
}
