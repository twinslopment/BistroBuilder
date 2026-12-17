using System.Collections;
using System.Linq;
using UnityEngine;
using BistroBuilder.FurnitureFinishes;

public sealed partial class BistroBuilderApprovedStartupProbe
{
    IEnumerator CheckDiningCollection()
    {
        report.phase = "Dining collection from Ivory";
        var panel = FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var gallery = FindObjectsByType<BistroBuilderGalleryViva>(FindObjectsSortMode.None).First(g=>g.OwnsPresentation);
        var interaction = FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation = FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var proxy = FindFirstObjectByType<BistroBuilderFurniturePreviewProxyRenderer>();
        if(!PressInterface("EditBuild")) yield break;
        yield return new WaitForSecondsRealtime(.4f);
        panel.SelectGalleryCategory(-1);
        yield return null;
        var entries=panel.GalleryResults.Where(item=>item.ItemId.StartsWith("bb_dining_")).ToArray();
        if (!ManagementCheck(entries.Length==14 && entries.Select(x=>x.ItemId).Distinct().Count()==14,
            "14 unique products in the live catalog, found "+entries.Length)) yield break;
        foreach(var group in new[]{(4,4,"cocina"),(3,8,"decoracion"),(2001,2,"barra")})
        {
            panel.SelectGalleryCategory(group.Item1);
            yield return new WaitForSecondsRealtime(.4f);
            if(!ManagementCheck(panel.GalleryResults.Count(i=>entries.Contains(i))==group.Item2,
                    "Category "+group.Item3+" contains "+group.Item2+" new products")) yield break;
            yield return Capture("catalogo-"+group.Item3+".png");
        }
        panel.SelectGalleryCategory(-1);
        yield return null;
        int surfaces=0, editable=0;
        var registry=FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var tables=registry.RegisteredPlaceables.Where(obj=>obj && obj.ItemDefinition &&
            obj.GetComponent<RestaurantTable>() && obj.GetComponent<RestaurantPlacementFootprint>()).ToArray();
        foreach(var item in entries)
        {
            var profile=item.FinishProfile;
            var photo=BistroBuilderInspectorFinishPhotography.EditorialCatalogProduct(item,out _);
            if (!ManagementCheck(photo && photo.texture.name.StartsWith("Catalog studio ") && item.CatalogIcon &&
                profile && profile.Variants.Count==(item.HasFixedOriginalAppearance?1:4) && profile.Variants.All(v=>v.Thumbnail),
                "Product photo and finish set · "+item.DisplayName)) yield break;
            if(!ManagementCheck(interaction.TryBeginPlaceableCreation(item),"Placement · "+item.DisplayName))yield break;
            var obj=creation.ActiveProvisionalPlaceable;
            var mesh=obj.GetComponentInChildren<MeshFilter>().sharedMesh;
            var renderer=obj.GetComponentInChildren<MeshRenderer>();
            var original=renderer.sharedMaterials;
            interaction.TryPreviewActivePlacementAtWorldPose(new Vector3(2,0,3),Quaternion.identity,out _,out _);
            yield return new WaitForEndOfFrame();
            if(!ManagementCheck(proxy.HasRenderablePreviewFor(obj) && mesh && mesh.subMeshCount==original.Length &&
                original.All(m=>m && m.GetTexture("_BaseMap") && m.GetTexture("_MetallicGlossMap") && m.GetTexture("_BumpMap")),
                "Proxy, UV textures and physical maps · "+item.DisplayName))yield break;
            if(!item.HasFixedOriginalAppearance)
            {
                editable++;
                var state=FurnitureFinishConfiguration.Default(profile);
                int zoneNumber=0;
                foreach(var zone in profile.Zones)
                {
                    zoneNumber++;
                    surfaces++;
                    var choice=profile.Variants[zoneNumber].FindFinish(zone.Id);
                    state.overrides.Add(new FurnitureFinishSelection(zone.Id,choice.FinishId));
                    bool set=interaction.TrySetInspectorFinish(item,obj,state);
                    var current=renderer.sharedMaterials;
                    if(!ManagementCheck(set && current[0]==original[0] &&
                        profile.Zones.All(z=>current[z.Slots[0].MaterialIndex]==state.Resolve(profile,z.Id).Material) &&
                        current[zone.Slots[0].MaterialIndex]!=original[zone.Slots[0].MaterialIndex] &&
                        proxy.MaterialsMatchCurrentSources,
                        "Independent finish · "+item.DisplayName+" · "+zone.DisplayName))yield break;
                }
                var saved=JsonUtility.FromJson<FurnitureFinishConfiguration>(JsonUtility.ToJson(obj.GetComponent<FurnitureFinishRuntimeBinding>().CaptureConfiguration()));
                if(!ManagementCheck(state.Key==saved.Key && saved.Validate(profile,out _),"Finish round trip · "+item.DisplayName))yield break;
            }
            if(obj.TryGetComponent<BistroBuilderDisplayMount>(out var mount) && mount.Tabletop && tables.Length!=0)
            {
                bool supported=false;
                foreach(var table in tables)
                {
                    var center=table.GetComponent<RestaurantPlacementFootprint>().BuildCurrentShape().Center;
                    if(!mount.Pick(new Ray(center+Vector3.up*3,Vector3.down),Quaternion.identity,0,out var position))continue;
                    interaction.TryPreviewActivePlacementAtWorldPose(position,Quaternion.identity,out var status,out _);
                    if(!status.IsValid)continue;
                    supported=true;break;
                }
                report.checks.Add("Tabletop pose · "+item.DisplayName+" · "+supported);
            }
            if(!ManagementCheck(interaction.CancelActivePlacement(),"Cancel · "+item.DisplayName))yield break;
            yield return new WaitForEndOfFrame();
        }
        if(!ManagementCheck(editable==6 && surfaces==7,"Six editable products, seven surfaces"))yield break;
        var bin=entries.First(x=>x.FinishProfile.Zones.Count==2);
        panel.SelectGalleryCategory(4);
        yield return new WaitForSecondsRealtime(.3f);
        gallery.GetComponent<RestaurantPlaceableInspectorPanel>().ShowForDefinition(bin);
        yield return new WaitForSecondsRealtime(.4f);
        if (!PressInterface("EditorialStyle")) yield break;
        yield return new WaitForSecondsRealtime(.25f);
        for(int i=0;i<2;i++)
        {
            if (!PressInterface("Material_"+i)) yield break;
            yield return new WaitForSecondsRealtime(.2f);
            var zone=bin.FinishProfile.Zones[i];
            var selection=bin.FinishProfile.Variants[i+1].FindFinish(zone.Id);
            if (!PressInterface("Finish_"+selection.FinishId)) yield break;
            yield return new WaitForSecondsRealtime(.3f);
        }
        yield return Capture("cubo-bicolor.png");
        if(!ManagementCheck(interaction.GetInspectorFinish(bin).overrides.Count==2,"Bin retains two independent inspector selections"))yield break;
    }
}

