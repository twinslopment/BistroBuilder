using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    IEnumerator CheckEditorialStyleGallery()
    {
        if(!Click(FindButton("EditBuild"),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        var gallery=FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).First(g=>g.OwnsPresentation);
        FindFirstObjectByType<RestaurantEditInteractionController>().ClearSelection();yield return null;
        FindFirstObjectByType<BistroBuilderEditorV2SelectionCoordinator>()?.ClearSelectionSet();yield return null;
        var item=gallery.GetComponent<RestaurantPlaceableCatalogPanel>().GalleryResults.Where(i=>i.FinishProfile!=null&&i.FinishProfile.Variants.Count>=4).OrderByDescending(i=>i.DisplayName.Contains("Blue Quilted")).First();
        int furniture=FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).Length;
        gallery.GetComponent<RestaurantPlaceableInspectorPanel>().ShowForDefinition(item);yield return new WaitForSecondsRealtime(.4f);
        if(!Click(FindButton("EditorialStyle"),out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);
        const string productPath="EditorialProductFrame/StudioMatte/ProductOpening/Image";
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.4f);
            var root=FindButton("EditorialStyle").transform.parent;
            var cards=root.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Variant_")).ToArray();
            if(!ManagementCheck(cards.Length==4&&cards.All(b=>((RectTransform)b.transform).rect.width>=130&&((RectTransform)b.transform).rect.height>=126),"EDITOR STYLE: four large variants fit in a two-column page · "+width))yield break;
            if(!ManagementCheck(cards.All(b=>b.transform.Find("VariantStage/VariantProduct").GetComponent<Image>().sprite?.texture.width>=768),"EDITOR STYLE: every variant uses an isolated actual product photograph · "+width))yield break;
            var product=root.Find(productPath)?.GetComponent<Image>();
            yield return Capture("editor-estilo-galeria-"+width+".png");
            var pictureSize=product!=null?product.rectTransform.rect.size:Vector2.zero;
            var openingSize=product!=null?((RectTransform)product.transform.parent).rect.size:Vector2.zero;
            var image=product?.sprite;
            if(!ManagementCheck(product!=null&&product.enabled&&image!=null&&image!=item.InspectorPreview&&image.texture.height==336&&pictureSize.x<=openingSize.x+.1f&&pictureSize.y<=openingSize.y+.1f,
                "EDITOR STYLE: complete product uses its dedicated uncropped studio frame · "+width+" · "+image?.texture?.name+" · "+image?.texture?.height+" · "+pictureSize+" / "+openingSize))yield break;
            var restaurant=root.Find("EditorialProductFrame/StudioMatte/RestaurantBackdrop")?.GetComponent<RawImage>();
            if(!ManagementCheck(restaurant!=null&&restaurant.texture==BistroBuilderCatalogRestaurantBackdrop.Background&&restaurant.material.HasProperty("_Inspector")&&restaurant.material.GetFloat("_Inspector")==1&&restaurant.uvRect.y<.6f,
                "EDITOR STYLE: the uncropped product sits within the foreground of the shared restaurant photograph · "+width))yield break;
            var contact=product.transform.parent.Find("ProductContactShadow")?.GetComponent<BistroBuilderCatalogPreviewStage>();
            if(!ManagementCheck(contact!=null&&contact.HasProductShadow&&contact.rectTransform.rect.size==pictureSize&&contact.transform.GetSiblingIndex()<product.transform.GetSiblingIndex(),
                "EDITOR STYLE: projected floor shadow follows the product frame and draws beneath it · "+width))yield break;
            var sample=root.GetComponentsInChildren<RawImage>().FirstOrDefault(r=>r.name=="Swatch"&&r.transform.parent.parent.name.StartsWith("Material_"));
            if(!ManagementCheck(sample!=null&&sample.material.shader.name=="BistroBuilder/UI/MaterialSwatch"&&sample.material.shader.isSupported,"EDITOR STYLE: material sample uses the native lit finish shader · "+width))yield break;
            if(!ManagementCheck(GameObject.Find("IvorySceneFade")?.GetComponent<BistroBuilderEditorialIvoryFooterGraphic>()?.canvas.sortingOrder==215,"EDITOR STYLE: the ivory fade is rendered above the panels · "+width))yield break;
        }
        var current=FindButton("EditorialStyle").transform.parent;
        var originalProduct=current.Find(productPath).GetComponent<Image>().sprite;
        var alternative=current.GetComponentsInChildren<Button>().First(b=>b.name.StartsWith("Variant_")&&b.transform.Find("SelectedVariant")==null);
        string selectedName=alternative.name;
        if(!Click(alternative,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.3f);
        current=FindButton("EditorialStyle").transform.parent;
        if(!ManagementCheck(current.GetComponentsInChildren<Button>().Any(b=>b.name==selectedName&&b.transform.Find("SelectedVariant")!=null),"EDITOR STYLE: real variant action updates the selected card"))yield break;
        var variantProduct=current.Find(productPath).GetComponent<Image>().sprite;
        if(!ManagementCheck(variantProduct!=null&&variantProduct!=originalProduct,"EDITOR STYLE: studio product refreshes with the selected variant"))yield break;
        if(!ManagementCheck(FindObjectsByType<RestaurantPlaceableObject>(FindObjectsSortMode.None).Length==furniture,"EDITOR STYLE: style photographs and catalog variants create no world furniture"))yield break;
        yield return Capture("editor-estilo-variante-seleccionada.png");
        var material=current.GetComponentsInChildren<Button>().First(b=>b.name.StartsWith("Material_")&&b.IsInteractable());
        if(!Click(material,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(FindButton("CloseFinishes")!=null,"EDITOR STYLE: full material rows open the finish chooser"))yield break;
        yield return Capture("editor-estilo-materiales.png");
        var chooser=FindButton("CloseFinishes").transform.parent;
        var choices=chooser.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Finish_")).ToArray();
        if(!ManagementCheck(choices.Length>1&&choices.All(b=>b.transform.Find("MaterialSample/Swatch").GetComponent<RawImage>().material.shader.name=="BistroBuilder/UI/MaterialSwatch"),"EDITOR STYLE: all selectable finishes in the chooser have lit samples"))yield break;
        var change=choices.FirstOrDefault(b=>b.transform.Find("CurrentFinish")==null);
        if(!Click(change,out error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.2f);
        if(!ManagementCheck(FindButton("CloseFinishes")==null&&current.Find(productPath).GetComponent<Image>().sprite!=variantProduct,"EDITOR STYLE: choosing a material closes the menu and updates the actual product image"))yield break;
    }
}
