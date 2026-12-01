using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.FurnitureFinishes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Real actions and renderer assertions, not just presence of buttons.</summary>
public static class BistroBuilderInspectorFinishAcceptance
{
    public static IEnumerator Run(Action<bool,string> check,Func<string,IEnumerator> capture,string folder)
    {
        var catalog=Object.FindFirstObjectByType<RestaurantPlaceableCatalogService>();
        var interaction=Object.FindFirstObjectByType<RestaurantEditInteractionController>();
        var creation=Object.FindFirstObjectByType<RestaurantPlaceableCreationService>();
        var registry=Object.FindFirstObjectByType<RestaurantPlaceableRegistry>();
        var finance=Object.FindFirstObjectByType<BistroBuilderFinanceService>();
        var history=Object.FindFirstObjectByType<BistroBuilderEditorV2GlobalHistory>();
        var panel=Object.FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        var inspector=panel.GetComponent<RestaurantPlaceableInspectorPanel>();
        var gallery=panel.GetComponent<BistroBuilderGalleryViva>();
        var canvas=panel.GetComponentInParent<Canvas>().transform;
        long balance=finance.CurrentBalanceCents;int ledger=finance.TransactionCount,undo=history.UndoCount,count=registry.RegisteredPlaceables.Count;
        interaction.ClearSelection();inspector.Hide();
        // Each published asset is a genuine provisional: exercises its actual
        // hierarchy, binder and full catalog -> prepared settings -> creation route.
        foreach(var item in catalog.AvailableItems.Where(i=>i!=null && i.Prefab!=null && i.Category!=RestaurantPlaceableItemCategory.Structural))
        {
            check(item.FinishProfile!=null && item.FinishProfile.Variants.Count>=4,"Selectable finish content exists: "+item.ItemId);
            interaction.PrepareInspectorDefinition(item);
            var prepared=new FurnitureFinishConfiguration{variantId=item.FinishProfile.Variants[1].Id};
            check(interaction.TrySetInspectorFinish(item,null,prepared),"Catalog prepares a genuine finish: "+item.ItemId);
            check(interaction.TryBeginPlaceableCreation(item),"Configured furniture enters the actual creation lifecycle: "+item.ItemId);
            var provisional=creation.ActiveProvisionalPlaceable;
            check(provisional.GetComponent<FurnitureFinishRuntimeBinding>().PublishedSet.Variants.Count==item.FinishProfile.Variants.Count,
                "The authoring publisher validates and registers all runtime variants: "+item.ItemId);
            check(provisional!=null && BistroBuilderFurnitureFinishEditing.Read(provisional).Key==prepared.Key && Matches(provisional,prepared),
                "New furniture inherits the exact catalog finish on its real meshes: "+item.ItemId);
            foreach(var variant in item.FinishProfile.Variants)
            {
                var next=new FurnitureFinishConfiguration{variantId=variant.Id};
                if(variant.Id!=item.FinishProfile.DefaultVariantId)
                    check(item.FinishProfile.Zones.Any(z=>Vector4.Distance(FurnitureFinishMaterialProperties.ReadColor(variant.FindFinish(z.Id).Material),
                        FurnitureFinishMaterialProperties.ReadColor(item.FinishProfile.FindVariant(item.FinishProfile.DefaultVariantId).FindFinish(z.Id).Material))>.001f),
                        "Published alternatives change the real shader colour rather than only a material reference: "+item.ItemId+"/"+variant.Id);
                check(interaction.TrySetInspectorFinish(item,provisional,next) && Matches(provisional,next),"Runtime variant changes every real material binding: "+item.ItemId+"/"+variant.Id);
                check(Object.FindFirstObjectByType<BistroBuilderFurniturePreviewProxyRenderer>().MaterialsMatchCurrentSources,
                    "Floating placement proxy displays the current finish: "+item.ItemId+"/"+variant.Id);
            }
            check(creation.TryCancelActiveCreation(out _),"Cancel discards configured provisional: "+item.ItemId);
            yield return null;
        }
        check(balance==finance.CurrentBalanceCents && ledger==finance.TransactionCount && undo==history.UndoCount && count==registry.RegisteredPlaceables.Count,
            "Catalog variants and cancelled creation change no money, registered furniture or global history");
        foreach(var target in new[]{registry.RegisteredPlaceables.First(p=>p.GetComponent<RestaurantTable>()!=null),
            registry.RegisteredPlaceables.First(p=>p.GetComponent<RestaurantSeat>()!=null),
            registry.RegisteredPlaceables.First(p=>p.GetComponent<BistroBuilderBarPlaceableBinding>()!=null)})
        {
            check(interaction.TrySelectPlaceable(target),"A real placed furniture opens the operational finish inspector: "+target.ItemDefinition.ItemId);
            for(int f=0;f<6;f++)yield return null;
            var view=canvas.Find("BB_EditorV2_SelectionInspector/ReferenceDetails");
            var profile=target.ItemDefinition.FinishProfile;var before=BistroBuilderFurnitureFinishEditing.Read(target);
            if(target.GetComponent<BistroBuilderBarPlaceableBinding>()!=null)
                check(profile.PhotographyContext=="Bar","The large bar inherits its approved spacious dark photographic context and front-facing camera");
            var position=target.transform.position;var scale=target.transform.localScale;var rotation=target.transform.rotation;
            var originals=profile.Zones.SelectMany(z=>z.Slots).Select(s=>
                (string.IsNullOrEmpty(s.RendererPath)?profile.SourceAsset.transform:profile.SourceAsset.transform.Find(s.RendererPath)).GetComponent<Renderer>().sharedMaterials[s.MaterialIndex]).ToArray();
            var variant=profile.Variants[1];
            Click(view.Find("Variants/Viewport/Content/Variant_"+variant.Id).GetComponent<Button>(),check);
            yield return null;
            check(BistroBuilderFurnitureFinishEditing.Read(target).variantId==variant.Id && Matches(target,BistroBuilderFurnitureFinishEditing.Read(target)) && history.UndoCount==undo+1,
                "Native variant click changes the placed furniture and records exactly one global action");
            check(view.Find("Preview/Image").GetComponent<Image>().sprite.texture==variant.Thumbnail,
                "The large photograph follows the actual chosen finish");
            yield return capture("finishes_"+(target.GetComponent<RestaurantTable>()!=null?"mesa":target.GetComponent<RestaurantSeat>()!=null?"silla":"barra"));
            for(int f=0;f<3;f++)yield return null;
            Click(view.Find("Variants/Viewport/Content/Variant_"+variant.Id).GetComponent<Button>(),check);
            check(history.UndoCount==undo+1,"Choosing the already selected variant creates no spurious history entry");
            check(history.TryUndo(out _) && Matches(target,before),"Undo restores all original renderer materials");yield return null;
            check(history.TryRedo(out _) && Matches(target,new FurnitureFinishConfiguration{variantId=variant.Id}),"Redo restores the exact chosen variant");yield return null;
            for(int f=0;f<3;f++)yield return null;
            Click(view.Find("Materials/Viewport/Content/Material_0").GetComponent<Button>(),check);
            for(int f=0;f<3;f++)yield return null;
            yield return capture("finishes_materiales_"+(target.GetComponent<RestaurantTable>()!=null?"mesa":target.GetComponent<RestaurantSeat>()!=null?"silla":"barra"));
            var zone=profile.Zones[0];var chosen=profile.AvailableFinishes.First(f=>zone.AllowsFinish(f) && f!=BistroBuilderFurnitureFinishEditing.Read(target).Resolve(profile,zone.Id));
            Click(view.Find("FinishMenu/Options/Viewport/Content/Finish_"+chosen.FinishId).GetComponent<Button>(),check);yield return null;
            var custom=BistroBuilderFurnitureFinishEditing.Read(target);
            check(custom.Resolve(profile,zone.Id)==chosen && Matches(target,custom) && history.UndoCount==undo+2,
                "The native material menu applies a compatible finish to its own surface");
            check(profile.Zones.Skip(1).All(z=>custom.Resolve(profile,z.Id)==variant.FindFinish(z.Id)),"Changing one surface preserves all the other selected finishes");
            check(target.transform.position==position && target.transform.localScale==scale && Quaternion.Angle(target.transform.rotation,rotation)<.001f &&
                finance.CurrentBalanceCents==balance && finance.TransactionCount==ledger,
                "Finishes preserve physical pose, scale, capacity contracts and the Finance ledger");
            var afterOriginals=profile.Zones.SelectMany(z=>z.Slots).Select(s=>
                (string.IsNullOrEmpty(s.RendererPath)?profile.SourceAsset.transform:profile.SourceAsset.transform.Find(s.RendererPath)).GetComponent<Renderer>().sharedMaterials[s.MaterialIndex]).ToArray();
            check(originals.SequenceEqual(afterOriginals),"Applying a finish never edits the shared source prefab/materials");
            check(history.TryUndo(out _) && history.TryUndo(out _) && Matches(target,before) && history.UndoCount==undo,
                "Both individual finish actions undo atomically to the original appearance");yield return null;
        }
        // A true mixed surface state must generate a real custom photograph,
        // including imported meshes that cannot be cooked into CPU colliders.
        interaction.ClearSelection();
        var mixedItem=catalog.AvailableItems.First(i=>i.FinishProfile!=null && i.FinishProfile.Zones.Count>1);
        var mixed=FurnitureFinishConfiguration.Default(mixedItem.FinishProfile);
        var mixedZone=mixedItem.FinishProfile.Zones[0];
        var mixedOption=mixedItem.FinishProfile.AvailableFinishes.First(f=>mixedZone.AllowsFinish(f) && f!=mixed.Resolve(mixedItem.FinishProfile,mixedZone.Id));
        mixed.overrides.Add(new FurnitureFinishSelection(mixedZone.Id,mixedOption.FinishId));
        check(interaction.TrySetInspectorFinish(mixedItem,null,mixed),"A multi-surface catalog configuration changes only its chosen material");
        inspector.ShowForDefinition(mixedItem);for(int f=0;f<4;f++)yield return null;
        var mixedPhoto=canvas.Find("BB_UIUX_PlaceableInspector/ReferenceDetails/Preview/Image").GetComponent<Image>().sprite;
        check(mixedPhoto!=null && mixedPhoto.texture.width==1024 && mixedPhoto.texture.name.EndsWith("finish photo") && BistroBuilderInspectorFinishPhotography.CachedPhotographs<=8,
            "A genuine mixed configuration renders a full-resolution photograph with a bounded cache");
        yield return capture("finishes_multisuperficie");
        interaction.TrySetInspectorFinish(mixedItem,null,FurnitureFinishConfiguration.Default(mixedItem.FinishProfile));inspector.Hide();
        // Persist a custom per-zone state; reject malformed content before load.
        var saved=registry.RegisteredPlaceables.First(p=>p.GetComponent<RestaurantTable>()!=null);
        var configuration=new FurnitureFinishConfiguration{variantId=saved.ItemDefinition.FinishProfile.Variants[2].Id};
        var savedZone=saved.ItemDefinition.FinishProfile.Zones[0];
        var customFinish=saved.ItemDefinition.FinishProfile.AvailableFinishes.First(f=>savedZone.AllowsFinish(f));
        configuration.overrides.Add(new FurnitureFinishSelection(savedZone.Id,customFinish.FinishId));
        check(BistroBuilderFurnitureFinishEditing.TryApply(saved,configuration,true,out _),"A mixed finish state is applied before the file round trip");
        string savedId=saved.InstanceId;
        var provider=Object.FindFirstObjectByType<RestaurantStructureSaveSectionProvider>();var context=new BistroBuilderSaveCaptureContext(996);
        var routine=provider.CaptureState(context);while(routine.MoveNext())yield return routine.Current;
        check(!context.HasFailed && context.State is RestaurantStructureSaveData,"Structure captures real finish IDs without serializing Materials");
        string json=JsonUtility.ToJson((RestaurantStructureSaveData)context.State,true);File.WriteAllText(folder+"/finish-structure.json",json);
        var loaded=JsonUtility.FromJson<RestaurantStructureSaveData>(File.ReadAllText(folder+"/finish-structure.json"));
        check(provider.ValidateState(loaded,out _),"The real finish JSON file validates through canonical Structure");
        var invalid=JsonUtility.FromJson<RestaurantStructureSaveData>(json);
        invalid.placeables.First(p=>p.instanceId==savedId).finishConfiguration.overrides[0].finishId="unknown_finish";
        check(!provider.ValidateState(invalid,out _),"Unknown finish IDs are rejected before destroying or rebuilding the restaurant");
        var load=new BistroBuilderSaveLoadContext(996,false,64);
        routine=provider.PrepareForLoad(load);while(routine.MoveNext())yield return routine.Current;
        routine=provider.ApplyState(loaded,load);while(routine.MoveNext())yield return routine.Current;provider.FinalizeLoad(load);
        check(!load.HasFailed && registry.TryGetByInstanceId(savedId,out var restored) && BistroBuilderFurnitureFinishEditing.Read(restored).Key==configuration.Key && Matches(restored,configuration),
            "Canonical disk reload restores the selected variant and exact per-surface materials");
        check(registry.RegisteredPlaceables.Count==count && finance.CurrentBalanceCents==balance && finance.TransactionCount==ledger,
            "Reload duplicates no furniture or finish charges");
        // Old saves have no finishConfiguration and retain the approved default.
        var legacy=JsonUtility.FromJson<RestaurantStructureSaveData>(json);foreach(var record in legacy.placeables)record.finishConfiguration=null;
        check(provider.ValidateState(legacy,out _),"Existing saves without finish data remain valid");
        var legacyLoad=new BistroBuilderSaveLoadContext(997,false,64);
        routine=provider.PrepareForLoad(legacyLoad);while(routine.MoveNext())yield return routine.Current;
        routine=provider.ApplyState(legacy,legacyLoad);while(routine.MoveNext())yield return routine.Current;provider.FinalizeLoad(legacyLoad);
        check(!legacyLoad.HasFailed && registry.RegisteredPlaceables.Where(p=>p.ItemDefinition.FinishProfile!=null).All(p=>
            Matches(p,FurnitureFinishConfiguration.Default(p.ItemDefinition.FinishProfile))),"Legacy disk state loads the original approved materials without migration loss");
        var source=registry.RegisteredPlaceables.First(p=>p.GetComponent<RestaurantTable>()!=null);
        var duplicateState=new FurnitureFinishConfiguration{variantId=source.ItemDefinition.FinishProfile.Variants[2].Id};
        check(BistroBuilderFurnitureFinishEditing.TryApply(source,duplicateState,true,out _),"A real finished table is prepared for Duplicate");
        IReadOnlyList<RestaurantPlaceableObject> copies=null;bool duplicated=false;
        for(int x=-8;x<=8 && !duplicated;x+=2)for(int z=-8;z<=8 && !duplicated;z+=2)
            duplicated=creation.TryDuplicateBatch(new[]{source},new Vector3(x,0,z)-source.transform.position,out copies,out _);
        check(duplicated && copies.Any(p=>p.ItemDefinition==source.ItemDefinition && Matches(p,duplicateState) && p.transform.localScale==source.transform.localScale),
            "Duplicate retains the exact selected finish and physical dimensions through canonical creation");
        check(history.TryUndo(out _) && finance.CurrentBalanceCents==balance,"Undo Duplicate removes its complete purchase and restores exact funds");
        check(history.TryRedo(out _) && copies.All(p=>p.gameObject.activeInHierarchy) && copies.Any(p=>p.ItemDefinition==source.ItemDefinition && Matches(p,duplicateState)),
            "Redo Duplicate retains the configured furniture appearance");
        check(history.TryUndo(out _) && finance.CurrentBalanceCents==balance && registry.RegisteredPlaceables.Count==count,
            "Duplicate acceptance restores original furniture count and exact funds");
        check(history.TryUndo(out _) && Matches(source,FurnitureFinishConfiguration.Default(source.ItemDefinition.FinishProfile)),
            "The source finish action remains correctly ordered below Duplicate");
        interaction.ClearSelection();inspector.Hide();gallery.SetCollapsed(false);
    }
    static bool Matches(RestaurantPlaceableObject item,FurnitureFinishConfiguration state)
    {
        var profile=item.ItemDefinition.FinishProfile;
        return profile.Zones.All(z=>z.Slots.All(s=>
        {var node=string.IsNullOrEmpty(s.RendererPath)?item.transform:item.transform.Find(s.RendererPath);
            return node!=null && node.GetComponent<Renderer>().sharedMaterials[s.MaterialIndex]==state.Resolve(profile,z.Id).Material;}));
    }
    static void Click(Button button,Action<bool,string> check)
    {
        Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        check(button.interactable && hits.Count>0 && hits[0].gameObject.GetComponentInParent<Button>()==button,"Native raycast reaches operational finish control: "+button.name+
            " depth="+button.targetGraphic.depth+" culled="+button.targetGraphic.canvasRenderer.cull+" point="+data.position+" hits="+
            string.Join(",",hits.Take(4).Select(h=>h.gameObject.name+"/"+h.gameObject.GetComponentInParent<Button>()?.name)));
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
}
