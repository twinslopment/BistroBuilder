using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentation ownership boundary. Only explicitly tagged children receive this
/// theme. A null theme reserves the subtree for another presentation owner.
/// Never changes Canvas geometry, input, callbacks, or simulation state.
/// </summary>
[DisallowMultipleComponent]
public sealed class BistroBuilderUiThemeScope : MonoBehaviour
{
    [SerializeField] private BistroBuilderUiTheme theme;
    private readonly List<BistroBuilderUiStyleTag> tags = new List<BistroBuilderUiStyleTag>(48);

    public BistroBuilderUiTheme Theme => theme;

    public void Configure(BistroBuilderUiTheme value)
    {
        theme = value;
        ApplyNow();
    }

    public void ApplyNow()
    {
        if (theme == null) return;
        tags.Clear();
        GetComponentsInChildren(true, tags);
        for (int i = 0; i < tags.Count; i++)
        {
            BistroBuilderUiStyleTag tag = tags[i];
            if (tag != null && tag.GetComponentInParent<BistroBuilderUiThemeScope>(true) == this)
                BistroBuilderUiThemeStyles.Apply(tag, theme);
        }
    }
}
