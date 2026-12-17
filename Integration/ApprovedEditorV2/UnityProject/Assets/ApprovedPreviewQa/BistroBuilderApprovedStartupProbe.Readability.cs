using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    private readonly HashSet<string> readabilityFindings=new();private int captionsAudited,viewportsAudited;
    private bool VisibleForAudit(Transform value)
    {return value.gameObject.activeInHierarchy&&!value.GetComponentsInParent<CanvasGroup>().Any(g=>g.alpha<.01f);}
    private void AuditReadability(string frame)
    {
        foreach(var fit in FindObjectsByType<BistroBuilderCompleteCaption>(FindObjectsSortMode.None))
        {
            if(!VisibleForAudit(fit.transform))continue;var text=fit.GetComponent<TMP_Text>();if(string.IsNullOrWhiteSpace(text.text))continue;
            text.ForceMeshUpdate();captionsAudited++;var rect=text.rectTransform.rect;float tolerance=1.5f/BistroBuilderUiSharpGeometry.PixelsPerUnit(text);
            bool outside=text.textInfo.characterInfo.Take(text.textInfo.characterCount).Any(c=>c.isVisible&&(c.bottomLeft.x<rect.xMin-tolerance||c.topRight.x>rect.xMax+tolerance||c.bottomLeft.y<rect.yMin-tolerance||c.topRight.y>rect.yMax+tolerance));
            if(outside||text.isTextTruncated)readabilityFindings.Add(frame+" · caption · "+text.transform.parent.name+" · "+text.text+" · "+rect+" · font "+text.fontSize);
            foreach(var mask in text.GetComponentsInParent<RectMask2D>())
            {
                var clip=mask.rectTransform.rect;
                bool clipped=text.textInfo.characterInfo.Take(text.textInfo.characterCount).Any(c=>c.isVisible&&
                    (!clip.Contains((Vector2)mask.transform.InverseTransformPoint(text.transform.TransformPoint(c.bottomLeft)))||!clip.Contains((Vector2)mask.transform.InverseTransformPoint(text.transform.TransformPoint(c.topRight)))));
                if(clipped)readabilityFindings.Add(frame+" · caption clipped by "+mask.name+" · "+text.transform.parent.name+" · "+text.text);
            }
        }
        foreach(var scroll in FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
        {
            if(!VisibleForAudit(scroll.transform)||scroll.horizontal&&!scroll.vertical||scroll.GetComponentInParent<TMP_Dropdown>()!=null||scroll.GetComponentInParent<TMP_InputField>()!=null)continue;
            viewportsAudited++;
            if(scroll.GetComponent<BistroBuilderGalleryVivaScrollChrome>()!=null)continue;
            var pager=scroll.GetComponent<BistroBuilderPagedViewport>();
            if(pager==null||scroll.enabled||scroll.verticalScrollbar!=null&&scroll.verticalScrollbar.gameObject.activeInHierarchy)readabilityFindings.Add(frame+" · scroll remains · "+scroll.name);
        }
    }
    private void WriteReadabilityAudit()
    {File.WriteAllText(Path.Combine(output,"readability-audit.txt"),"Captions checked: "+captionsAudited+"\nViewports checked: "+viewportsAudited+"\nFindings: "+readabilityFindings.Count+"\n"+string.Join("\n",readabilityFindings.OrderBy(x=>x)));}
    private IEnumerator CheckCatalogStudio()
    {
        var gallery = FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).FirstOrDefault(candidate => candidate.OwnsPresentation);
        if (gallery == null) { Finish(false, "Galería Viva no encontrada desde el arranque Ivory"); yield break; }
        foreach (int width in new[] {1280, 1920})
        {
            Screen.SetResolution(width, width == 1280 ? 720 : 1080, FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.65f);
            foreach (string family in new[] {"Todos", "Mesas", "Asientos", "Barra", "Iluminación"})
            {
                if (family == "Barra")
                {
                    if (!PressInterface("Category_Muebles auxiliares")) yield break;
                    yield return null;
                }
                if (!Click(FindButton("Category_" + family), out string error))
                { Finish(false, error); yield break; }
                yield return new WaitForSecondsRealtime(.35f);
                var cards = gallery.GetComponentsInChildren<BistroBuilderGalleryVivaCard>()
                    .Where(card => card.Definition != null && VisibleForAudit(card.transform)).ToArray();
                if (!ManagementCheck(cards.Length > 0, "Catálogo " + family + " visible a " + width)) yield break;
                foreach (var card in cards)
                {
                    var image = card.transform.Find("ItemImage").GetComponent<Image>();
                    var frame = image.sprite?.rect ?? default;
                    var rect = image.rectTransform;
                    var shadow = card.GetComponentInChildren<BistroBuilderCatalogPreviewStage>(true);
                    var cardWidth = ((RectTransform)card.transform).rect.width;
                    if (!ManagementCheck(image.enabled && image.sprite.texture.name.StartsWith("Catalog studio ") &&
                        frame.width > 0 && frame.height > 0 && frame.width <= 448 && frame.height <= 448 &&
                        (frame.width < 448 || frame.height < 448) && rect.rect.width <= cardWidth - 11.9f &&
                        Mathf.Abs(rect.rect.width / rect.rect.height - frame.width / frame.height) < .02f &&
                        Mathf.Abs(-rect.anchoredPosition.y + rect.rect.height - 86) < .1f && shadow != null &&
                        ((family != "Mesas" && family != "Asientos") || shadow.HasProductShadow),
                        "Encuadre, base y apoyo correctos · " + card.Definition.ItemId)) yield break;
                }
                yield return Capture("catalogo-" + family.ToLowerInvariant() + "-" + width + ".png");
                if (finished) yield break;
            }
        }
    }

    private IEnumerator CheckReadableEditor()
    {
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            yield return CheckEditorialReference(width);if(finished)yield break;
            var list = FindObjectsByType<BistroBuilderEditorV2CatalogVirtualizedList>(FindObjectsSortMode.None).FirstOrDefault(candidate => candidate.IsReady);
            var scroll = FindObjectsByType<ScrollRect>(FindObjectsSortMode.None).FirstOrDefault(candidate => list != null && list.OwnsScroll(candidate));
            if (!ManagementCheck(scroll != null && scroll.enabled && scroll.vertical && scroll.GetComponent<BistroBuilderPagedViewport>() == null,
                    "READABILITY Editor: native vertical scrolling reaches all catalog results · " + width)) yield break;
            scroll.verticalNormalizedPosition = 1;
            yield return null;
            if (!ManagementCheck(list.VisibleItemRange.x == 1, "The first catalog item is reachable · " + width)) yield break;
            yield return Capture("editor-catalogo-primeros-" + width + ".png");
            if (finished) yield break;
            scroll.verticalNormalizedPosition = 0;
            yield return null;
            if (!ManagementCheck(list.VisibleItemRange.y == list.FilteredCount, "The last catalog item is reachable · " + width)) yield break;
            yield return Capture("editor-catalogo-ultimos-" + width + ".png");
            if (finished) yield break;
            scroll.verticalNormalizedPosition = 1;
            yield return CheckEditorialArchitecture(width);if(finished)yield break;
        }
        yield return CheckEditorCorrections();if(finished)yield break;
        Screen.SetResolution(1280,720,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
    }
    private IEnumerator CheckReadability(RectTransform header)
    {
        report.phase="Readability: semantic views, complete captions, explicit pages";
        string[] menus={"Personal","Carta","Inventario","Proveedores","Reservas","Economia","Marketing","Reputacion","Opciones","Actividad"};
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            foreach(string menu in menus)
            {
                if(!Click(header.Find("BBNav_"+menu)?.GetComponent<Button>(),out var error)){Finish(false,error);yield break;}yield return new WaitForSecondsRealtime(.4f);
                var pagers=FindObjectsByType<BistroBuilderPagedViewport>(FindObjectsSortMode.None);
                foreach(var pager in pagers)
                {
                    if(!VisibleForAudit(pager.transform))continue;
                    if(!ManagementCheck(!pager.GetComponent<ScrollRect>().enabled,"READABILITY "+menu+" · "+width+": "+pager.name+" uses bounded pages without wheel/drag scrolling"))yield break;
                    if(pager.PageCount<2)continue;
                    var next=pager.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Página siguiente");
                    if(!Click(next,out error)){Finish(false,"Page navigation: "+error);yield break;}yield return null;
                    if(!ManagementCheck(pager.CurrentPage==1,"READABILITY "+menu+": actual next-page button advances the bounded list"))yield break;
                    pager.GoToPage(pager.PageCount-1);yield return null;
                    if(!ManagementCheck(pager.CurrentPage==pager.PageCount-1,"READABILITY "+menu+": last page remains reachable"))yield break;
                    pager.GoToPage(0);
                }
                yield return Capture("legibilidad-"+menu.ToLowerInvariant()+"-"+width+".png");if(finished)yield break;
            }
            if(!Click(header.Find("BBNav_Economia")?.GetComponent<Button>(),out var why)){Finish(false,why);yield break;}yield return new WaitForSecondsRealtime(.3f);
            var economy=FindFirstObjectByType<BistroBuilderEconomiaView>();
            string[][] sections={new[]{"Resumen","Vista Visión general","Vista Servicios"},new[]{"Resultados","Vista Balance del día","Vista Servicios"},new[]{"Históricos","Histórico 0","Histórico 1","Histórico 2"},new[]{"Financiación","Ofertas","Mis préstamos","Deuda y capacidad"}};
            foreach(var section in sections)
            {
                var nav=economy.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Economía "+section[0]);
                if(!Click(nav,out why)){Finish(false,why);yield break;}yield return new WaitForSecondsRealtime(.25f);
                for(int n=1;n<section.Length;n++)
                {
                    var tab=economy.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name==section[n]);
                    if(!Click(tab,out why)){Finish(false,why);yield break;}yield return new WaitForSecondsRealtime(.3f);
                    var area=economy.GetComponentsInChildren<RectTransform>().FirstOrDefault(r=>r.name=="Área de Economía · vista completa");
                    if(!ManagementCheck(area!=null&&area.GetComponent<ScrollRect>()==null,"READABILITY Economía "+section[0]+" / "+section[n]+": complete semantic view without an overall scroll"))yield break;
                    foreach(RectTransform child in area)
                    {
                        if(!child.gameObject.activeSelf)continue;var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(area,child);
                        // Direct panels must fit; hidden content of their own paged list is deliberately excluded.
                        float top=-child.anchoredPosition.y,bottom=top+child.rect.height;
                        if(!ManagementCheck(top>=-1&&bottom<=area.rect.height+1,"READABILITY Economy panel fits: "+child.name+" · "+bottom.ToString("F1")+" / "+area.rect.height.ToString("F1")))yield break;
                    }
                    yield return Capture("economia-vista-"+section[0]+"-"+n+"-"+width+".png");if(finished)yield break;
                }
            }
        }
        WriteReadabilityAudit();report.checks.Add("READABILITY caption and viewport audit saved across all captured screens");
    }
}
