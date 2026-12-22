using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderCartaView
{
    private void DrawDishes()
    {
        if(!editor.IsOpen && !editor.TryOpenMenu(menuId,out var openError))
        {Label(body,"Error",openError,266,16,975,60,20,Ivory);return;}
        if(!editor.TryBuildSnapshot(dishes,out _,out var error))
        {Label(body,"Error",error,266,16,975,60,20,Ivory);return;}
        var valid=dishes.Where(d=>d.HasValidRecipe).ToArray();
        var filtered=valid.Where(d=>(category.Length==0||d.CategoryId==category)&&
            BistroBuilderInterfaceLanguage.Matches(query,d.DisplayName,d.DishId)&&
            (statusFilter==0||statusFilter==1&&d.Included||statusFilter==2&&!d.Included||
                statusFilter==3&&d.Included&&d.IsOrderable||statusFilter==4&&d.Included&&!d.IsOrderable)).ToList();
        switch(sorting)
        {
            case 1:filtered=filtered.OrderBy(d=>d.CategoryName).ThenBy(d=>d.DisplayName).ToList();break;
            case 2:filtered=filtered.OrderBy(d=>d.CurrentPriceCents).ToList();break;
            case 3:filtered=filtered.OrderBy(d=>d.PreparationSeconds).ToList();break;
            case 4:filtered=filtered.OrderByDescending(d=>d.GrossMarginBasisPoints).ToList();break;
            default:filtered=filtered.OrderBy(d=>d.DisplayName).ToList();break;
        }
        var selected=filtered.FirstOrDefault(d=>d.DishId==dishId) ?? filtered.FirstOrDefault();
        string selectedId=selected?.DishId ?? string.Empty;
        if(dishId!=selectedId)
        {
            dishId=selectedId;recipe=false;invalidPrice=false;invalidPriceText=string.Empty;
        }
        Label(body,"Título","Platos ("+filtered.Count+")",266,13,625,49,31,Ivory,bold:true);
        Label(body,"Gestionar","Gestionar",1025,16,66,38,16,Ivory);
        Choices(body,"Carta seleccionada",snapshot.Menus.Select(m=>m.DisplayName).ToArray(),
            snapshot.Menus.ToList().FindIndex(m=>m.MenuId==menuId),1090,16,164,i=>ChangeMenu(snapshot.Menus[i].MenuId));
        var categories=valid.GroupBy(d=>d.CategoryId).Select(g=>g.First()).OrderBy(d=>d.CategoryDisplayOrder).ToArray();
        var filters=Place(body,"Categorías",275,75,520,42);
        if(categories.Length>4)
        {
            Choices(filters,"Categoría de platos",new[]{"Todas las categorías"}.Concat(categories.Select(c=>c.CategoryName)).ToArray(),
                Array.FindIndex(categories,c=>c.CategoryId==category)+1,0,0,520,i=>{category=i==0?"":categories[i-1].CategoryId;Invalidate();});
        }
        else
        {
            float step=520f/(categories.Length+1);
            Button(filters,"Todos","Todos",0,0,step-6,41,()=>{category="";Invalidate();},category.Length==0?ButtonStyle.Gold:ButtonStyle.Dark);
            for(int i=0;i<categories.Length;i++)
            {
                var entry=categories[i];
                var button=Button(filters,"Categoría "+entry.CategoryId,entry.CategoryName,(i+1)*step,0,step-6,41,
                ()=>{category=entry.CategoryId;Invalidate();},category==entry.CategoryId?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);
                var caption=button.GetComponentInChildren<TMP_Text>();
                caption.textWrappingMode=TextWrappingModes.Normal;
                caption.enableAutoSizing=true;
                caption.fontSizeMin=14*unit;
                caption.fontSizeMax=17*unit;
                caption.maxVisibleLines=2;
            }
        }
        var search=Input(body,"Buscar plato",query,807,78,142,s=>{query=s;dirty=true;},35);
        search.GetComponent<BistroBuilderPersonalSurface>().SetColors(Coal,Coal,5*unit,null,0);
        search.textComponent.color=Ivory;
        var searchHint=Label(search.textViewport,"Ayuda","Buscar plato…",0,0,126,33,16,new Color32(211,197,173,255));
        search.placeholder=searchHint;
        searchHint.gameObject.SetActive(string.IsNullOrEmpty(search.text));
        search.onEndEdit.AddListener(_=>Invalidate());
        Choices(body,"Estado en carta",new[]{"Todos los estados","Incluidos","No incluidos","Activos","No disponibles"},
            statusFilter,958,77,150,i=>statusFilter=i);
        Choices(body,"Ordenar platos",new[]{"Nombre","Categoría","Precio","Preparación","Rentabilidad"},
            sorting,1117,77,127,i=>sorting=i);

        var register=Box(body,"Lista de platos",259,131,614,355,20,Stone,Coal,Edge);
        string[] headings={"Plato","Precio","Estado","Prep.","Margen"};
        float[] xs={80,282,374,470,535};float[] ws={194,86,88,65,73};
        for(int i=0;i<headings.Length;i++) Label(register,headings[i],headings[i],xs[i],0,ws[i],40,17,Ivory,TextAlignmentOptions.Center);
        var paper=Box(register,"Marfil",3,40,608,307,15,Cream,Paper,Ivory);
        paper.gameObject.AddComponent<Mask>();
        var list=Scroll(paper,"Platos disponibles",1,1,606,305,filtered.Count*61);
        for(int i=0;i<filtered.Count;i++)
        {
            var dish=filtered[i];
            var row=Button(list,"Plato "+dish.DishId,"",0,i*61,606,61,()=>
            {
                if(invalidPrice){feedback="Introduce un precio válido antes de cambiar de plato.";return;}
                dishId=dish.DishId;recipe=false;Invalidate();
            },ButtonStyle.Paper);
            row.GetComponent<BistroBuilderPersonalSurface>().SetColors(dish.DishId==dishId?new Color32(242,223,188,255):Cream,Paper,0,null,0);
            Photo(row,dish,9,9,61,43,false);
            Label(row,"Nombre",dish.DisplayName+(dish.SignatureDish?" ★":""),79,5,194,28,20,Ink,bold:true);
            Label(row,"Categoría",dish.CategoryName,79,32,194,21,16,Ink);
            Label(row,"Precio",Money(dish.CurrentPriceCents),281,0,82,61,18,Ink,TextAlignmentOptions.Center,true);
            Pill(row,DishStatus(dish),369,18,96,dish.IsOrderable);
            Label(row,"Preparación",Duration(dish.PreparationSeconds),466,0,64,61,16,Ink,TextAlignmentOptions.Center);
            Label(row,"Margen",Margin(dish),531,0,71,61,17,dish.GrossMarginCents>=0?Green:GoldInk,TextAlignmentOptions.Center,true);
        }
        if(filtered.Count==0) Label(list,"Vacío","No hay platos con esos filtros.",24,20,555,55,21,Ink);
        DrawDish(selected);
        var actions=Box(body,"Acciones de platos",259,504,1002,43,12,Stone,Coal,Edge);
        if(selected!=null) Button(actions,selected.Included?"Retirar de carta":"Añadir a carta",
            selected.Included?"Retirar de carta":"Añadir a carta",9,5,134,33,()=>
            {
                if(selected.Included) Confirm("Retirar de carta","Se retirará el plato de "+MenuName(menuId)+" al guardar.","Retirar plato",
                    ()=>Mutate(editor.TryRemoveDish(selected.DishId)));
                else Mutate(editor.TryAddDish(selected.DishId));
            },selected.Included?ButtonStyle.Danger:ButtonStyle.Gold,editable,15);
        Label(actions,"Borrador",editor.HasExternalConflict?"La carta cambió. Descarta para recargar.":
            !editable?"Servicio activo · consulta":invalidPrice?"Introduce un precio válido.":editor.HasPendingChanges?"Cambios sin guardar":
            feedback.Length>0?feedback:"Los cambios se aplican a la carta seleccionada.",
            151,0,515,43,14,Ivory);
        Button(actions,"Descartar","Descartar",755,5,104,33,()=>Confirm("Descartar cambios","Se recuperará la última versión guardada.",
            "Descartar cambios",()=>
            {
                bool success=editor.HasExternalConflict?editor.TryReloadAfterConflict(out var e):editor.TryDiscardAndContinue(out e);
                if(success)invalidPrice=false;
                Result(success,e,"Cambios descartados.");
            }),
            enabled:HasPendingChanges||editor.HasExternalConflict,textSize:15);
        Button(actions,"Guardar cambios","Guardar cambios",867,5,125,33,()=>
            Result(editor.TryApplyAndContinue(out _,out var e),e,"Cambios guardados en "+MenuName(menuId)+"."),
            ButtonStyle.Gold,editable&&editor.HasPendingChanges&&!editor.HasExternalConflict&&!invalidPrice,15);
    }
    private void DrawDish(BistroBuilderMenuEditorDishSnapshot dish)
    {
        var frame=Box(body,"Detalle del plato",885,131,375,355,18,Stone,Coal,Edge);
        Label(frame,"Cabecera","Detalle del plato",18,0,290,40,22,Ivory,bold:true);
        var paper=Box(frame,"Marfil",3,40,369,307,15,Cream,Paper,Ivory);
        paper.gameObject.AddComponent<Mask>();
        if(dish==null){Label(paper,"Vacío","Selecciona un plato.",16,12,333,60,21,Ink);return;}
        var detail=Scroll(paper,"Ficha del plato",9,5,351,294,recipe?510:565);
        var name=Label(detail,"Nombre",dish.DisplayName,0,0,208,52,24,Ink,overrideFont:BistroBuilderTypography.Title);
        name.textWrappingMode=TextWrappingModes.Normal;
        name.enableAutoSizing=true;
        name.fontSizeMin=17*unit;
        name.fontSizeMax=24*unit;
        name.maxVisibleLines=2;
        Label(detail,"Categoría",dish.CategoryName+" · "+Duration(dish.PreparationSeconds),0,52,208,22,15,Ink);
        var description=Label(detail,"Descripción",dish.Description,0,73,208,33,14,Ink,TextAlignmentOptions.TopLeft);
        description.textWrappingMode=TextWrappingModes.Normal;
        description.enableAutoSizing=true;
        description.fontSizeMin=12.5f*unit;
        description.fontSizeMax=14*unit;
        description.maxVisibleLines=2;
        Photo(detail,dish,221,0,125,104,true);
        bool sharing=editor.AuthoringService.TryResolveDraftDefinition(dish.DishId,out var definition) && definition.Shareable;
        if(sharing)
            Label(detail,"Raciones compartidas",$"Para compartir · {definition.MinimumConsumers}–{definition.MaximumConsumers} personas",
                0,105,246,20,14,GoldInk);
        float tabsY=sharing?130:115;
        Button(detail,"Oferta","Oferta",0,tabsY,169,28,()=>{recipe=false;Invalidate();},!recipe?ButtonStyle.Gold:ButtonStyle.Paper,textSize:15);
        Button(detail,"Receta y escandallo","Receta y escandallo",177,tabsY,169,28,()=>{recipe=true;Invalidate();},
            recipe?ButtonStyle.Gold:ButtonStyle.Paper,textSize:16);
        string[] captions={sharing?"Por persona":"Venta","Coste estimado","Margen"};
        string[] values={Money(dish.CurrentPriceCents),dish.HasValidEconomics?Money(dish.CostPerPortionCents):"—",Margin(dish)};
        for(int i=0;i<3;i++)
        {
            var metric=Box(detail,captions[i],i*118,tabsY+39,110,42,5,Cream,Paper,Brass);
            Label(metric,"Etiqueta",captions[i],4,2,102,19,13,Ink,TextAlignmentOptions.Center);
            var value=Label(metric,"Valor",values[i],4,20,102,20,17,i==2?Green:Ink,TextAlignmentOptions.Center,true);
            if(i==0) priceMetric=value;
            if(i==2) marginMetric=value;
        }
        float formStart=tabsY+91;
        if(recipe) {DrawRecipe(detail,dish,formStart);return;}
        float formY=formStart;
        if(!dish.IsOrderable)
        {
            bool canFindStock=dish.PrimaryRejectionReason==BistroBuilderMenuOfferRejectionReason.OutOfStock &&
                !string.IsNullOrEmpty(dish.LimitingIngredientId);
            string message=dish.AvailabilityMessage;
            if(canFindStock && editor.RecipeCatalogService.TryGetIngredient(dish.LimitingIngredientId,out var ingredient))
                message=sharing?$"Falta {ingredient.DisplayName} para {definition.MinimumConsumers} raciones":
                    "Sin stock · "+ingredient.DisplayName;
            Label(detail,"Estado",message,0,formY,canFindStock?193:346,32,14,GoldInk).textWrappingMode=TextWrappingModes.Normal;
            if(canFindStock)
                Button(detail,"Ver proveedores","Ver proveedores",198,formY,148,30,
                    ()=>FindSuppliers(dish.LimitingIngredientId),ButtonStyle.Paper,textSize:14);
            formY+=36;
        }
        if(!dish.Included) return;
        Label(detail,"Precio de venta","Precio de venta (€)",0,formY,225,34,17,Ink);
        var price=Input(detail,"Precio del plato",invalidPrice?invalidPriceText:(dish.CurrentPriceCents/100m).ToString("0.00",Spanish),236,formY,110);
        price.interactable=editable&&!editor.HasExternalConflict;
        price.onValueChanged.AddListener(value=>
        {
            invalidPriceText=value;
            invalidPrice=!decimal.TryParse(value.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var euros)||
                euros<0||euros>1000000;
            var saveButton=body.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Guardar cambios");
            if(saveButton!=null) saveButton.interactable=!invalidPrice&&editable;
            if(invalidPrice)return;
            var result=editor.TrySetPriceCents(dish.DishId,(int)decimal.Round(euros*100));
            if(!result.Succeeded)
            {
                invalidPrice=true;
                if(saveButton!=null)saveButton.interactable=false;
                feedback=result.Message;
                return;
            }
            if(editor.TryBuildSnapshot(dishes,out _,out _)&&dishes.FirstOrDefault(d=>d.DishId==dish.DishId) is {} updated)
            {priceMetric.text=Money(updated.CurrentPriceCents);marginMetric.text=Margin(updated);}
            dirty=false;
        });
        price.onEndEdit.AddListener(_=>Invalidate());
        Check(detail,"Oferta activa","Oferta activa",dish.Enabled,0,formY+43,167,()=>Mutate(editor.TrySetEnabled(dish.DishId,!dish.Enabled)),editable);
        Check(detail,"Agotado","Agotado manualmente",dish.ManuallySoldOut,176,formY+43,170,()=>Mutate(editor.TrySetManuallySoldOut(dish.DishId,!dish.ManuallySoldOut)),editable);
        Check(detail,"Comida","Comida",(dish.AvailableServices&BistroBuilderMealServiceAvailability.Lunch)!=0,0,formY+81,167,()=>
            Mutate(editor.TrySetAvailability(dish.DishId,dish.AvailableServices^BistroBuilderMealServiceAvailability.Lunch)),editable);
        Check(detail,"Cena","Cena",(dish.AvailableServices&BistroBuilderMealServiceAvailability.Dinner)!=0,176,formY+81,170,()=>
            Mutate(editor.TrySetAvailability(dish.DishId,dish.AvailableServices^BistroBuilderMealServiceAvailability.Dinner)),editable);
        Check(detail,"Plato firma","Plato firma",dish.SignatureDish,0,formY+119,167,()=>Mutate(editor.TrySetSignatureDish(dish.DishId,!dish.SignatureDish)),editable);
        Label(detail,"Orden","Orden en categoría · "+(dish.DisplayOrder+1),0,formY+163,223,30,16,Ink);
        Button(detail,"Subir plato","↑",246,formY+163,44,29,()=>Mutate(editor.TryMoveDishWithinCategory(dish.DishId,-1)),ButtonStyle.Paper,editable);
        Button(detail,"Bajar plato","↓",301,formY+163,44,29,()=>Mutate(editor.TryMoveDishWithinCategory(dish.DishId,1)),ButtonStyle.Paper,editable);
        detail.sizeDelta=new Vector2(detail.sizeDelta.x,(formY+205)*sy);
    }
    private void DrawRecipe(RectTransform parent,BistroBuilderMenuEditorDishSnapshot dish,float startY)
    {
        if(!editor.AuthoringService.TryResolveDraftRecipe(dish.DishId,out var recipeDefinition)||recipeDefinition==null) return;
        float y=startY;
        foreach(var line in recipeDefinition.Ingredients)
        {
            Label(parent,"Ingrediente",line.Ingredient.DisplayName,0,y,218,28,16,Ink);
            BistroBuilderCookingUnits.TryFormatRecipeAmount(line, out string amount);
            Label(parent,"Cantidad",amount,222,y,124,28,15,Ink,TextAlignmentOptions.MidlineRight);
            y+=31;
        }
        Label(parent,"Raciones","Raciones · "+recipeDefinition.YieldPortions+"   Merma · "+(recipeDefinition.WasteBasisPoints/100m).ToString("0.#",Spanish)+" %",
            0,y+12,346,30,16,Ink);
        var text=Label(parent,"Origen","Estimación por ración con los precios de referencia de ingredientes.",0,y+47,346,50,15,GoldInk);
        text.textWrappingMode=TextWrappingModes.Normal;
        parent.sizeDelta=new Vector2(parent.sizeDelta.x,(y+105)*sy);
    }
    private void Photo(RectTransform parent,BistroBuilderMenuEditorDishSnapshot dish,float x,float y,float w,float h,bool large)
    {
        var image=photos?.GetImageOrNull(dish.DishId);
        if(large&&image!=null)
        {
            // Fit the frame itself to the photo, accounting for the layout's two axis scales.
            float aspect=image.rect.width/image.rect.height*sy/sx;
            float fittedWidth=Mathf.Min(w,h*aspect);
            float fittedHeight=fittedWidth/aspect;
            x+=(w-fittedWidth)*.5f;
            y+=(h-fittedHeight)*.5f;
            w=fittedWidth;
            h=fittedHeight;
        }
        var box=Box(parent,"Fotografía "+dish.DishId,x,y,w,h,5,Cream,Paper,Brass);
        box.gameObject.AddComponent<Mask>().showMaskGraphic=large;
        if(image!=null)
        {
            var picture=Place(box,"Foto",0,0,w,h).gameObject.AddComponent<Image>();
            picture.sprite=image;picture.preserveAspect=true;picture.raycastTarget=false;
            Stretch(picture.rectTransform);
            if(large) picture.rectTransform.pivot=new Vector2(.5f,.5f);
            else
            {
                var fit=picture.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio=image.rect.width/image.rect.height;
            }
        }
        else if(large)
        {
            Icon(box,"dish",w/2-12,28,24,GoldInk);
            Label(box,"Sin foto","Sin fotografía",5,55,w-10,22,14,GoldInk,TextAlignmentOptions.Center);
        }
        else Icon(box,"dish",w/2-11,h/2-11,22,GoldInk);
    }
    private void FindSuppliers(string ingredientId)
    {
        Guard(() =>
        {
            var shell=FindFirstObjectByType<BistroBuilderUiShell>();
            if(shell==null) { Result(false,"Proveedores no está disponible.","");return; }
            if(!shell.TryOpenNavigationFromInterface("Proveedores",out var error)) { Result(false,error,"");return; }
            var suppliers=FindFirstObjectByType<BistroBuilderProveedoresView>();
            if(suppliers!=null && suppliers.IsOpen) suppliers.ShowIngredient(ingredientId);
        });
    }
    private void Mutate(BistroBuilderMenuMutationResult result) => Result(result.Succeeded,result.Message,result.Message);
    private static string DishStatus(BistroBuilderMenuEditorDishSnapshot dish) =>
        !dish.Included?"No incluido":!dish.Enabled?"Desactivado":dish.ManuallySoldOut?"Agotado":dish.IsOrderable?"Activo":
        dish.PrimaryRejectionReason switch
        {
            BistroBuilderMenuOfferRejectionReason.OutOfStock => "Sin stock",
            BistroBuilderMenuOfferRejectionReason.MissingKitchenEquipment => "Falta equipo",
            _ => "No disponible"
        };
    private static string Margin(BistroBuilderMenuEditorDishSnapshot dish) =>
        dish.HasValidEconomics?((decimal)dish.GrossMarginBasisPoints/100).ToString("0.#",Spanish)+" %":"—";
    private static string Duration(int seconds) => seconds<60?seconds+" s":(seconds/60)+" min";
}
