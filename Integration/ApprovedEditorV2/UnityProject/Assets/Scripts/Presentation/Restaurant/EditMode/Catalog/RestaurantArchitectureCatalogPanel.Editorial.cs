using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A=BistroBuilderEditorEditorialArt;

public sealed partial class RestaurantArchitectureCatalogPanel
{
    private Button editorialEffectsButton;

    public void ApplyEditorialReference(bool visible)
    {
        if(!IsVisible)return;var parent=left.parent as RectTransform;if(parent==null)return;
        float scale=BistroBuilderEditorV2ReferenceLayout.Scale(parent),fit=.92f;
        left.anchorMin=left.anchorMax=left.pivot=Vector2.up;left.anchoredPosition=new(174*scale,-68*scale);left.sizeDelta=new(500,760/fit);left.localScale=Vector3.one*(scale*fit);
        BistroBuilderEditorEditorialView.Layer(left,213);if(left.GetComponent<BistroBuilderUiThemeScope>()==null)left.gameObject.AddComponent<BistroBuilderUiThemeScope>();
        BistroBuilderEditorEditorialView.SetDockContentVisibility(left,visible);
        var image=left.GetComponent<Image>();if(image!=null)image.enabled=false;foreach(var frame in left.GetComponentsInChildren<BistroBuilderEditorialInspectorGraphic>())frame.enabled=false;
        var brand=left.Find("Brand");if(brand!=null)brand.gameObject.SetActive(false);var close=left.Find("Close");if(close!=null)close.gameObject.SetActive(false);
        A.Place(title.rectTransform,22/fit,21/fit,420,65/fit);title.fontSize=50/fit;title.color=A.Ink;
        if(left.Find("EditorialWorkshopSubtitle")==null){var subtitle=A.Text(left,"EditorialWorkshopSubtitle","CONSTRUCCIÓN Y ACABADOS",22/fit,91/fit,425,25,9.5f/fit);subtitle.characterSpacing=25;}
        var effects = tool != null ? tool.ConstructionEffects : null;
        if (editorialEffectsButton == null && effects != null && effects.Ready)
            editorialEffectsButton = A.Button(left, "EditorialConstructionEffects", "Efectos",
                355 / fit, 91 / fit, 97 / fit, 30 / fit, effects.ToggleSelector);
        if (editorialEffectsButton != null)
            editorialEffectsButton.gameObject.SetActive(visible && !IsSurfaces);

        var host=scroll.transform as RectTransform;host.offsetMax=new Vector2(-18,-136/fit);host.offsetMin=new Vector2(18,89);
        foreach(var label in left.GetComponentsInChildren<TMP_Text>())if(label!=title){label.color=A.Ink;label.font=A.Body;}
        foreach(var button in toolButtons)
        {
            var art=button.transform.Find("ApprovedArtwork");if(art!=null)art.gameObject.SetActive(false);
            var relief=button.transform.Find("VectorRelief");if(relief!=null){relief.gameObject.SetActive(true);button.targetGraphic=relief.GetComponent<Graphic>();}
            var label=button.transform.Find("Label")?.GetComponent<TMP_Text>();if(label!=null){label.gameObject.SetActive(true);label.color=A.Ink;label.enableAutoSizing=false;label.fontSize=11;}
            if(button.name.StartsWith("Tool_")&&button.transform.Find("EditorialToolIcon")==null)
            {int index=System.Array.FindIndex(WallEntries,e=>button.name=="Tool_"+e.Id);if(index>=0){var rect=(RectTransform)button.transform;var icon=A.Node(rect,"EditorialToolIcon",(rect.rect.width-36)/2,3,36,36).gameObject.AddComponent<BistroBuilderWorkshopIcon>();icon.glyph=new[]{BistroBuilderWorkshopGlyph.Room,BistroBuilderWorkshopGlyph.Wall,BistroBuilderWorkshopGlyph.Module,BistroBuilderWorkshopGlyph.Door,BistroBuilderWorkshopGlyph.Window,BistroBuilderWorkshopGlyph.Divider}[index];icon.raycastTarget=false;A.Place(label.rectTransform,2,39,rect.rect.width-4,24);}}
        }
        foreach(var button in left.GetComponentsInChildren<Button>())if(button.targetGraphic is BistroBuilderWorkshopControlGraphic control&&control.Selected)foreach(var label in button.GetComponentsInChildren<TMP_Text>())label.color=A.Paper;
    }
}
