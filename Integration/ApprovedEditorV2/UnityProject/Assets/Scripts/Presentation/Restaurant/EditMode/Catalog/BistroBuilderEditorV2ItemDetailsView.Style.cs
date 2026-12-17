using System;
using System.Linq;
using BistroBuilder.FurnitureFinishes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using A=BistroBuilderEditorEditorialArt;

public sealed partial class BistroBuilderEditorV2ItemDetailsView
{
    int editorialMaterialPage,editorialVariantPage;
    float editorialMaterialHeight=60,editorialVariantY=346;
    static Material swatchLighting;
    static void ClearEditorialStyleHost(RectTransform host)
    {
        var scroll=host.GetComponent<ScrollRect>();if(scroll!=null){scroll.StopMovement();scroll.enabled=false;scroll.content=null;scroll.viewport=null;}
        foreach(Transform child in host){child.gameObject.SetActive(false);UnityEngine.Object.Destroy(child.gameObject);}
    }
    void RebuildEditorialStyle()
    {
        ClearEditorialStyleHost(materials);ClearEditorialStyleHost(variants);
        var profile=definition?.FinishProfile;
        int zones=Mathf.Max(1,profile?.Zones.Count??0),zonePages=Mathf.CeilToInt(zones/2f);
        editorialMaterialPage=Mathf.Clamp(editorialMaterialPage,0,zonePages-1);
        int visibleZones=Mathf.Min(2,zones-editorialMaterialPage*2);
        editorialMaterialHeight=visibleZones*64-4;editorialVariantY=visibleZones>1?410:346;
        for(int n=0;n<visibleZones;n++)
        {
            int index=editorialMaterialPage*2+n;
            var zone=profile!=null&&profile.Zones.Count>0?profile.Zones[index]:null;
            var finish=zone!=null?finishState.Resolve(profile,zone.Id):null;
            var button=A.Button(materials,"Material_"+index,"",0,n*64,293,60,()=>ToggleFinishMenu(zone));
            button.interactable=definition?.HasFixedOriginalAppearance != true && applyFinish!=null && zone!=null;
            AddMaterialSample(button.transform,finish?.Material,8,6,48);
            var name=A.Text(button.transform,"StyleStrongMaterial",finish?.DisplayName??zone?.DisplayName??"Acabado original",68,6,178,26,14);name.font=A.Strong;name.enableAutoSizing=true;name.fontSizeMax=14;name.fontSizeMin=11;name.maxVisibleLines=1;name.overflowMode=TextOverflowModes.Ellipsis;
            var zoneName=A.Text(button.transform,"MaterialZone",zone?.DisplayName??"Material publicado",68,32,178,18,11);zoneName.color=A.Muted;
            if(button.interactable)
            {
                var pull=A.Node(button.transform,"MaterialPull",252,16,30,28);
                A.Skin(pull,false,false,7,true).raycastTarget=false;
                var arrow=A.Node(pull,"MaterialArrow",7,6,16,16).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();
                arrow.Utility=6;arrow.color=A.Ink;arrow.raycastTarget=false;
                button.gameObject.AddComponent<BistroBuilderEditorialControlFeedback>().Configure(arrow.rectTransform);
            }
        }
        if(zonePages>1)StylePager(materials,"Materials",editorialMaterialPage,zonePages,delta=>{editorialMaterialPage+=delta;RebuildEditorialStyle();});
        if (definition?.HasFixedOriginalAppearance == true) return;
        int total=Mathf.Max(1,profile?.Variants.Count??0),pages=Mathf.CeilToInt(total/4f);
        editorialVariantPage=Mathf.Clamp(editorialVariantPage,0,pages-1);
        for(int n=0;n<Mathf.Min(4,total-editorialVariantPage*4);n++)
        {
            int index=editorialVariantPage*4+n;
            var variant=profile!=null&&profile.Variants.Count>0?profile.Variants[index]:null;
            string id=variant?.Id;bool active=variant==null||id==variantId&&finishState.overrides.Count==0;
            float x=n%2*152.5f,y=n/2*142;
            var button=A.Button(variants,variant!=null?"Variant_"+id:"CurrentVariant","",x,y,140.5f,132,()=>SelectVariant(id));
            button.interactable=variant!=null&&(applyFinish!=null||chooseVariant!=null);
            var skin=button.GetComponent<BistroBuilderPersonalSurface>();skin.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Card);skin.GetComponent<BistroBuilderEditorialRelief>().Configure(7,true);
            if(active)skin.SetColors(new Color32(248,239,222,255),new Color32(238,222,198,255),7,null,0);
            var stage=A.Node(button.transform,"VariantStage",4,4,132.5f,94);var stageSurface=A.Skin(stage,false,false,5);stageSurface.SetColors(new Color32(226,209,187,255),new Color32(242,229,209,255),5,null,0);stageSurface.raycastTarget=false;stageSurface.GetComponent<BistroBuilderEditorialRelief>().Profile(BistroBuilderEditorialRelief.Finish.Flat);
            var state=variant!=null?new FurnitureFinishConfiguration{variantId=id}:finishState.Clone();
            var picture=A.Node(stage,"VariantProduct",3,1,126.5f,92).gameObject.AddComponent<Image>();picture.sprite=BistroBuilderInspectorFinishPhotography.EditorialProduct(definition,state);picture.preserveAspect=true;picture.raycastTarget=false;
            var caption=A.Text(button.transform,"StyleStrongVariant",variant?.DisplayName??"Acabado actual",9,100,122.5f,27,11.5f);caption.font=A.Strong;caption.enableAutoSizing=true;caption.fontSizeMax=11.5f;caption.fontSizeMin=9.5f;caption.maxVisibleLines=2;caption.overflowMode=TextOverflowModes.Ellipsis;
            if(active)
            {
                var frame=A.Node(button.transform,"SelectedVariant",0,0,140.5f,132).gameObject.AddComponent<BistroBuilderEditorialCardSelection>();frame.raycastTarget=false;
                var badge=A.Node(button.transform,"SelectedBadge",112,8,21,21);A.Skin(badge,true,true,6).raycastTarget=false;
                var tick=A.Node(badge,"Check",3,3,15,15).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();tick.Utility=4;tick.color=A.Paper;tick.raycastTarget=false;
            }
        }
        if(pages>1)StylePager(variants,"Variants",editorialVariantPage,pages,delta=>{editorialVariantPage+=delta;RebuildEditorialStyle();});
        else {var count=A.Text(variants,"VariantCount",total==1?"1 acabado":total+" acabados",190,-27,103,18,11);count.alignment=TextAlignmentOptions.MidlineRight;count.color=A.Muted;}
    }
    void StylePager(RectTransform parent,string kind,int page,int pages,Action<int> turn)
    {
        var previous=A.Button(parent,"Style"+kind+"Previous","‹",196,-30,27,23,()=>turn(-1));previous.interactable=page>0;
        var count=A.Text(parent,"PageCount",(page+1)+" / "+pages,226,-30,36,23,10.5f);count.alignment=TextAlignmentOptions.Center;count.color=A.Muted;
        var next=A.Button(parent,"Style"+kind+"Next","›",266,-30,27,23,()=>turn(1));next.interactable=page<pages-1;
    }
    void BuildEditorialFinishMenu(FurnitureFinishProfile.ZoneDefinition zone,FurnitureFinishDefinition[] options,int page)
    {
        CloseFinishMenu();int pages=Mathf.Max(1,Mathf.CeilToInt(options.Length/4f));page=Mathf.Clamp(page,0,pages-1);
        finishMenu=A.Node(root,"FinishMenu",17,268,293,300);A.Skin(finishMenu,false,false,9,true);BistroBuilderEditorEditorialView.Layer(finishMenu,220);
        var heading=A.Text(finishMenu,"StyleStrongFinishHeading",zone.DisplayName,13,9,229,28,16);heading.font=A.Strong;
        A.Button(finishMenu,"CloseFinishes","×",255,10,26,26,CloseFinishMenu);
        var current = finishState.Resolve(definition.FinishProfile, zone.Id);
        for(int n=0;n<Mathf.Min(4,options.Length-page*4);n++)
        {
            var option=options[page*4+n];
            var button=A.Button(finishMenu,"Finish_"+option.FinishId,"",9,46+n*52,275,46,()=>{var next=finishState.Clone();next.overrides.RemoveAll(e=>e.zoneId==zone.Id);next.overrides.Add(new FurnitureFinishSelection(zone.Id,option.FinishId));ApplyFinish(next);});
            AddMaterialSample(button.transform,option.Material,6,4,38);
            bool selected = current?.FinishId == option.FinishId;
            if(selected)
            {
                var surface=button.GetComponent<BistroBuilderPersonalSurface>();
                surface.SetColors(new Color32(245,232,211,255),new Color32(231,212,184,255),7,null,0);
                var mark=A.Node(button.transform,"CurrentFinish",240,12,22,22);
                A.Skin(mark,true,true,6).raycastTarget=false;
                var check=A.Node(mark,"Check",4,4,14,14).gameObject.AddComponent<BistroBuilderEditorialUtilityIcon>();
                check.Utility=4;check.color=A.Paper;check.raycastTarget=false;
            }
            var label=A.Text(button.transform,"StyleStrongFinish",option.DisplayName,53,0,selected?178:212,46,13);label.font=A.Strong;label.enableAutoSizing=true;label.fontSizeMin=10;label.fontSizeMax=13;
        }
        if(pages>1){A.Button(finishMenu,"FinishPrevious","Anterior",10,258,88,30,()=>BuildEditorialFinishMenu(zone,options,page-1)).interactable=page>0;var count=A.Text(finishMenu,"FinishPage",(page+1)+" / "+pages,100,258,93,30,12);count.alignment=TextAlignmentOptions.Center;A.Button(finishMenu,"FinishNext","Siguiente",195,258,88,30,()=>BuildEditorialFinishMenu(zone,options,page+1)).interactable=page<pages-1;}
        finishMenu.SetAsLastSibling();
    }

    static void AddMaterialSample(Transform parent,Material source,float x,float y,float size)
    {
        var sample=A.Node(parent,"MaterialSample",x,y,size,size);
        A.Skin(sample,false,false,7,true).raycastTarget=false;
        var swatch=A.Node(sample,"Swatch",2,2,size-4,size-4).gameObject.AddComponent<RawImage>();
        swatch.texture=FurnitureFinishMaterialProperties.ReadTexture(source)??Texture2D.whiteTexture;
        swatch.color=MaterialColor(source);
        swatch.raycastTarget=false;
        if(swatchLighting==null)
        {
            var shader=Resources.Load<Shader>("BistroBuilder/UI/EditorEditorial/MaterialSwatch");
            if(shader!=null)swatchLighting=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        if(swatchLighting!=null)swatch.material=swatchLighting;
    }
}

public sealed class BistroBuilderEditorialCardSelection:MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {mesh.Clear();BistroBuilderUiSharpGeometry.Ring(mesh,rectTransform.rect,1.25f,new Color32(166,124,68,255),BistroBuilderUiSharpGeometry.PixelsPerUnit(this));}
}
