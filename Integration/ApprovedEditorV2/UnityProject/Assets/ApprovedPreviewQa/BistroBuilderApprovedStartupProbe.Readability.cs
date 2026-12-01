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
            viewportsAudited++;var pager=scroll.GetComponent<BistroBuilderPagedViewport>();
            if(pager==null||scroll.enabled||scroll.verticalScrollbar!=null&&scroll.verticalScrollbar.gameObject.activeInHierarchy)readabilityFindings.Add(frame+" · scroll remains · "+scroll.name);
        }
    }
    private void WriteReadabilityAudit()
    {File.WriteAllText(Path.Combine(output,"readability-audit.txt"),"Captions checked: "+captionsAudited+"\nViewports checked: "+viewportsAudited+"\nFindings: "+readabilityFindings.Count+"\n"+string.Join("\n",readabilityFindings.OrderBy(x=>x)));}
    private IEnumerator CheckReadableEditor()
    {
        foreach(int width in new[]{1280,1920})
        {
            Screen.SetResolution(width,width==1280?720:1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            yield return CheckEditorialReference(width);if(finished)yield break;
            var list=FindObjectsByType<BistroBuilderEditorV2CatalogVirtualizedList>(FindObjectsSortMode.None).FirstOrDefault(v=>v.IsReady);
            var pager=FindObjectsByType<BistroBuilderPagedViewport>(FindObjectsSortMode.None).FirstOrDefault(p=>list!=null&&list.OwnsScroll(p.GetComponent<ScrollRect>()));
            if(!ManagementCheck(list!=null&&pager!=null&&pager.PageCount==Mathf.CeilToInt(list.FilteredCount/(float)list.ReadablePageCapacity),"READABILITY Editor: pages cover the entire canonical catalog, beyond its recycled card pool · "+width))yield break;
            pager.GoToPage(0);yield return null;
            for(int n=0;n<pager.PageCount;n++)
            {
                if(n>0){var next=pager.UsesExternalNavigation?FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).First(v=>v.OwnsPresentation).GetComponentsInChildren<Button>().First(b=>b.name=="FeaturedNext"):pager.GetComponentsInChildren<Button>().First(b=>b.name=="Página siguiente");if(!Click(next,out var error)){Finish(false,error);yield break;}yield return null;}
                if(!ManagementCheck(list.FirstVisibleIndex==n*list.ReadablePageCapacity&&list.VisibleCount==Math.Min(list.ReadablePageCapacity,list.FilteredCount-list.FirstVisibleIndex),"READABILITY Editor page "+(n+1)+": exact canonical range, complete reachable cards"))yield break;
                foreach(var card in pager.GetComponentsInChildren<BistroBuilderGalleryVivaCard>().Where(c=>c.Definition!=null))
                {var photo=card.transform.Find("ItemImage").GetComponent<Image>();if(!ManagementCheck(photo.sprite!=null&&photo.sprite!=card.Definition.CatalogIcon,"EDITOR REFERENCE: catalog uses isolated actual product · "+card.Definition.ItemId))yield break;}
                var clip=pager.GetComponentsInChildren<RectMask2D>().First(r=>r.name=="Página visible");
                foreach(var text in pager.GetComponentsInChildren<TMP_Text>().Where(t=>t.name=="Price"))
                {
                    var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
                    if(!ManagementCheck(corners.All(c=>clip.rectTransform.rect.Contains((Vector2)clip.transform.InverseTransformPoint(c))),"READABILITY Editor: complete price inside the page · "+text.text))yield break;
                }
                yield return Capture("editor-catalogo-pagina-"+(n+1)+"-"+width+".png");if(finished)yield break;
            }
            yield return Capture("editor-catalogo-ultima-pagina-"+width+".png");
            while(pager.CurrentPage>0)
            {
                var previous=pager.UsesExternalNavigation?FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).First(v=>v.OwnsPresentation).GetComponentsInChildren<Button>().First(b=>b.name=="FeaturedPrevious"):pager.GetComponentsInChildren<Button>().First(b=>b.name=="Página anterior");
                if(!Click(previous,out var error)){Finish(false,error);yield break;}yield return null;
            }
            yield return Capture("editor-catalogo-primera-pagina-"+width+".png");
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
