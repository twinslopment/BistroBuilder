using UnityEngine;
using UnityEngine.UI;

/// <summary>Marks a gameplay HUD root that a management screen may temporarily cover.</summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderUiGameplayOverlay : MonoBehaviour
{
    private int coverageCount;
    private bool restoreActive;

    internal static Button MarkLauncher(MonoBehaviour owner, Button launcher, string legacyName, string legacyMethod)
    {
        // Older scenes bind the launcher through its persistent event instead of a field.
        if (launcher == null)
        {
            Button candidate = owner.transform.Find(legacyName)?.GetComponent<Button>();
            if (candidate != null)
            {
                for (int index = 0; index < candidate.onClick.GetPersistentEventCount(); index++)
                {
                    if (candidate.onClick.GetPersistentTarget(index) != owner ||
                        candidate.onClick.GetPersistentMethodName(index) != legacyMethod) continue;
                    launcher = candidate;
                    break;
                }
            }
        }

        if (launcher != null && launcher.GetComponent<Canvas>() == null &&
            launcher.GetComponent<BistroBuilderUiGameplayOverlay>() == null)
            launcher.gameObject.AddComponent<BistroBuilderUiGameplayOverlay>();
        return launcher;
    }

    private void Cover()
    {
        if (coverageCount++ != 0) return;
        restoreActive = gameObject.activeSelf;
        if (restoreActive) gameObject.SetActive(false);
    }

    private void Reveal()
    {
        if (--coverageCount == 0 && restoreActive) gameObject.SetActive(true);
    }

    internal sealed class Coverage
    {
        private BistroBuilderUiGameplayOverlay[] overlays;

        internal void Set(bool covered)
        {
            if (covered)
            {
                if (overlays != null) return;
                overlays = UnityEngine.Object.FindObjectsByType<BistroBuilderUiGameplayOverlay>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var overlay in overlays) overlay.Cover();
                return;
            }

            if (overlays == null) return;
            foreach (var overlay in overlays)
                if (overlay != null) overlay.Reveal();
            overlays = null;
        }
    }
}
