using System;
using System.Collections.Generic;
using System.Linq;
using BistroBuilder.FurnitureFinishes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderEditorV2ItemDetailsView
{
    Func<FurnitureFinishConfiguration> readFinish;
    Func<FurnitureFinishConfiguration, bool> applyFinish;
    FurnitureFinishConfiguration finishState = new FurnitureFinishConfiguration();
    string displayedFinishKey;
    RectTransform finishMenu;
    void CloseFinishMenu()
    { if (finishMenu == null) return; finishMenu.gameObject.SetActive(false); UnityEngine.Object.Destroy(finishMenu.gameObject); finishMenu = null; }
    void ApplyFinish(FurnitureFinishConfiguration next)
    {
        if (applyFinish == null || !applyFinish(next)) return;
        CloseFinishMenu(); RefreshFinishValues();
    }
    void RefreshFinishValues()
    {
        var state = readFinish != null ? readFinish() : finishState;
        if (state == null || definition == null || state.Key == displayedFinishKey) return;
        finishState = state.Clone(); displayedFinishKey = state.Key; variantId = state.variantId;
        RebuildFinishes();
        RefreshPreviewImage();
        if (zoom != null) { zoom.gameObject.SetActive(false); UnityEngine.Object.Destroy(zoom.gameObject); zoom = null; }
    }
    void ToggleFinishMenu(FurnitureFinishProfile.ZoneDefinition zone)
    {
        if (zone == null || applyFinish == null) return;
        bool open = finishMenu != null; CloseFinishMenu(); if (open) return;
        CloseNumericMenu();
        var profile = definition.FinishProfile;
        var options = profile.AvailableFinishes.Where(f => f != null && f.Material != null && zone.AllowsFinish(f)).ToArray();
        if(BistroBuilderEditorEditorialView.Enabled){BuildEditorialFinishMenu(zone,options,0);return;}
        finishMenu = BistroBuilderGalleryViva.Surface("FinishMenu", root, 16, 388, 286, 252).rectTransform;
        gallery.Label("Heading", finishMenu, zone.DisplayName, 12, 7, 225, 28, 15, true);
        gallery.SymbolButton("CloseFinishes", finishMenu, 252, 8, 24, 24, BistroBuilderGalleryVivaSymbol.Shape.Close, CloseFinishMenu);
        var list = BistroBuilderGalleryViva.Node("Options", finishMenu, 9, 41, 268, 201);
        list.gameObject.AddComponent<Image>().color = new Color(1,1,1,.001f);
        var scroll = list.gameObject.AddComponent<ScrollRect>();
        list.gameObject.AddComponent<BistroBuilderCustomScrollLayout>();
        var viewport = BistroBuilderGalleryViva.Node("Viewport", list, 0, 0, 268, 201); viewport.gameObject.AddComponent<RectMask2D>();
        var content = BistroBuilderGalleryViva.Node("Content", viewport, 0, 0, 260, Mathf.Max(201, options.Length * 37));
        scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 28;
        foreach (var finish in options.Select((finish,index)=>(finish,index)))
        {
            var captured = finish.finish;
            var button = gallery.TextButton("Finish_" + captured.FinishId, content, captured.DisplayName, 0, finish.index*37, 258, 34,
                () => { var next = finishState.Clone(); next.overrides.RemoveAll(e=>e.zoneId==zone.Id);
                    next.overrides.Add(new FurnitureFinishSelection(zone.Id,captured.FinishId)); ApplyFinish(next); }, 11, false,
                finishState.Resolve(profile,zone.Id)==captured);
            var caption = button.transform.Find("Caption").GetComponent<TMP_Text>();
            BistroBuilderGalleryViva.Place(caption.rectTransform, 38, 0, 212, 34); caption.alignment = TextAlignmentOptions.MidlineLeft;
            caption.enableAutoSizing = true; caption.fontSizeMin=8; caption.fontSizeMax=11;
            var swatch = BistroBuilderGalleryViva.Node("Swatch", button.transform, 5, 5, 25, 24).gameObject.AddComponent<RawImage>();
            swatch.texture=FurnitureFinishMaterialProperties.ReadTexture(captured.Material); swatch.color=MaterialColor(captured.Material); swatch.raycastTarget=false;
        }
        finishMenu.SetAsLastSibling();
    }
}
