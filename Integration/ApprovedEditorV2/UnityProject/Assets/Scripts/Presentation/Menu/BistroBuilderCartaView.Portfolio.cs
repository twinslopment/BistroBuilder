using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;

public sealed partial class BistroBuilderCartaView
{
    private void DrawPortfolio()
    {
        Label(body,"Título","Cartas y reglas de activación",266,13,790,49,31,Ivory,bold:true);
        Button(body,"Nueva carta","+  Nueva carta",1080,16,174,45,()=>EditMenu(false,false),ButtonStyle.Gold,editable,21);
        var banner=Box(body,"Carta en uso",259,75,1002,86,16,new Color32(68,59,46,255),Coal,Edge);
        Icon(banner,"dish",22,23,36,Brass);
        Label(banner,"Estado","CARTA EN USO",94,10,500,19,13,Brass);
        Label(banner,"Nombre",MenuName(snapshot.ActiveMenuId),94,29,620,27,23,Ivory,bold:true);
        string reason=snapshot.ManualOverrideMenuId.Length>0?"Activación manual":
            portfolio.TryResolveCurrent(out var resolution,out _,out _)?resolution.Description:"Carta base";
        Label(banner,"Motivo",reason+(editable?"":" · Fijada durante el servicio"),94,57,670,19,14,Ivory);
        Button(banner,"Comprobar programación","Comprobar programación",807,25,175,36,Forecast,textSize:15);
        if (snapshot.ManualOverrideMenuId.Length>0)
            Button(banner,"Volver a automática","Volver a automática",620,25,179,36,()=>
                Result(portfolio.TryClearManualOverride(out var error),error,"Activación automática restablecida."),enabled:editable,textSize:15);

        float menuHeight=Mathf.Clamp(snapshot.MenuCount,1,3)*56+3;
        var menus=Box(body,"Cartas del restaurante",259,175,493,147+menuHeight,18,Stone,Coal,Edge);
        Label(menus,"Cabecera","Cartas del restaurante",19,0,353,54,22,Ivory,bold:true);
        Label(menus,"Número",snapshot.MenuCount+(snapshot.MenuCount==1?" carta":" cartas"),390,0,85,54,15,Ivory);
        var paper=Box(menus,"Marfil",3,54,487,menuHeight,15,Cream,Paper,Ivory);
        paper.gameObject.AddComponent<UnityEngine.UI.Mask>();
        var list=Scroll(paper,"Lista de cartas",1,1,485,menuHeight-2,snapshot.MenuCount*56);
        for (int i=0;i<snapshot.MenuCount;i++)
        {
            var menu=snapshot.Menus[i]; string id=menu.MenuId;
            var row=Button(list,"Carta "+id,"",0,i*56,485,56,()=>ChangeMenu(id),ButtonStyle.Paper);
            row.GetComponent<BistroBuilderPersonalSurface>().SetColors(
                id==menuId?new Color32(242,223,188,255):Cream,Paper,0,null,0);
            Label(row,"Nombre",menu.DisplayName,15,6,300,25,19,Ink,bold:true);
            Label(row,"Platos",menu.ItemCount+" platos",15,31,145,20,15,Ink);
            string state=(id==snapshot.FallbackMenuId?"Base  ":"")+(id==snapshot.ActiveMenuId?"Activa  ":"")+
                (id==snapshot.ManualOverrideMenuId?"Forzada  ":"")+(snapshot.Rules.Any(r=>r.Enabled&&r.TargetMenuId==id)?"Programada":"");
            var states=state.Trim().Split(new[]{"  "},StringSplitOptions.RemoveEmptyEntries);
            for(int badge=0;badge<states.Length;badge++)
            {
                int columns=Mathf.Min(states.Length,2);
                float badgeX=472-columns*88+(badge%2)*88;
                float badgeY=states.Length>2?3+(badge/2)*25:17;
                Pill(row,states[badge],badgeX,badgeY,83,states[badge]=="Activa");
            }
        }
        Label(menus,"Selección","Acciones para "+MenuName(menuId),16,62+menuHeight,350,27,15,Ivory);
        Button(menus,"Ver platos","Ver platos",386,62+menuHeight,90,29,()=>Switch(true),textSize:14);
        string[] names={"Duplicar","Renombrar","Hacer base","Forzar","Eliminar"};
        Action[] actions={ ()=>EditMenu(true,false),()=>EditMenu(false,true),
            ()=>Result(portfolio.TrySetFallbackMenu(menuId,out var e),e,"Carta base actualizada."),
            ()=>Confirm("Forzar carta","La carta seleccionada prevalecerá sobre las reglas hasta volver a automática.","Forzar carta",
                ()=>Result(portfolio.TrySetManualOverride(menuId,out var e),e,"Carta forzada.")),
            ()=>Confirm("Eliminar carta","Se eliminará "+MenuName(menuId)+".","Eliminar carta",
                ()=>Result(portfolio.TryDeleteMenu(menuId,out var e),e,"Carta eliminada.")) };
        float[] widths={75,83,78,64,73}; float x=16;
        for(int i=0;i<names.Length;i++)
        {
            bool enabled=editable&&(i!=2||menuId!=snapshot.FallbackMenuId)&&
                (i!=3||menuId!=snapshot.ManualOverrideMenuId)&&(i!=4||CanDelete());
            Button(menus,names[i],names[i],x,99+menuHeight,widths[i],30,actions[i],enabled:enabled,textSize:14);
            x+=widths[i]+6;
        }
        float rowsHeight=Mathf.Min(3,Mathf.Max(1,snapshot.RuleCount))*58+3;
        var rules=Box(body,"Reglas de activación",769,175,491,126+rowsHeight,18,Stone,Coal,Edge);
        Label(rules,"Cabecera","Reglas de activación",19,0,312,54,22,Ivory,bold:true);
        Button(rules,"Nueva regla","+  Nueva regla",367,11,108,32,()=>EditRule(null),enabled:editable,textSize:15);
        var rulesPaper=Box(rules,"Marfil",3,54,485,rowsHeight,15,Cream,Paper,Ivory);
        rulesPaper.gameObject.AddComponent<UnityEngine.UI.Mask>();
        var ruleList=Scroll(rulesPaper,"Lista de reglas",1,1,483,rowsHeight-2,snapshot.RuleCount*58);
        var ordered=snapshot.Rules.OrderByDescending(r=>r.Priority).ToArray();
        for(int i=0;i<ordered.Length;i++)
        {
            var rule=ordered[i];
            var row=Button(ruleList,"Regla "+rule.RuleId,"",0,i*58,483,58,()=>EditRule(rule),ButtonStyle.Paper);
            row.GetComponent<BistroBuilderPersonalSurface>().SetColors(Cream,Paper,0,null,0);
            Label(row,"Nombre",rule.DisplayName,15,6,330,24,18,Ink,bold:true);
            Label(row,"Condición",RuleDescription(rule),15,32,450,20,14,Ink);
            Label(row,"Prioridad",rule.Enabled?"Prioridad "+rule.Priority:"Pausada",351,7,115,24,14,GoldInk,TextAlignmentOptions.MidlineRight);
        }
        if(snapshot.RuleCount==0) Label(ruleList,"Vacío","Sin reglas. Se utiliza la carta base.",15,0,450,56,18,Ink);
        var help=Label(rules,"Ayuda","Se aplica la regla de mayor prioridad. En caso de empate, gana la más específica.",
            16,62+rowsHeight,459,45,15,Ivory);
        help.textWrappingMode=TextWrappingModes.Normal;
    }
    private bool CanDelete() => snapshot.MenuCount>1&&menuId!=snapshot.FallbackMenuId&&
        menuId!=snapshot.ActiveMenuId&&menuId!=snapshot.ManualOverrideMenuId&&!snapshot.Rules.Any(r=>r.TargetMenuId==menuId);

    private void EditMenu(bool duplicate,bool rename)
    {
        var card=Dialog(rename?"Renombrar carta":duplicate?"Duplicar carta":"Nueva carta",470,203);
        Label(card,"Nombre","Nombre de la carta",22,55,420,24,18,Ink);
        var input=Input(card,"Nombre de carta",rename?MenuName(menuId):duplicate?MenuName(menuId)+" copia":"",22,84,426);
        Button(card,"Cancelar","Cancelar",22,148,125,34,DismissModal,ButtonStyle.Paper);
        Button(card,"Guardar carta",rename?"Guardar nombre":"Crear carta",228,148,220,34,()=>
        {
            string id=menuId,error;
            bool success=rename?portfolio.TryRenameMenu(menuId,input.text,out error):
                duplicate?portfolio.TryDuplicateMenu(menuId,input.text,false,out id,out error):
                portfolio.TryCreateMenuFromActive(input.text,false,out id,out error);
            if(success) menuId=id;
            Result(success,error,"Carta actualizada.");
        },ButtonStyle.Gold);
    }
    private string RuleDescription(BistroBuilderMenuActivationRuleRuntimeState rule)
    {
        string[] days={"Dom","Lun","Mar","Mié","Jue","Vie","Sáb"};
        string weekdays=string.Join(", ",days.Where((_,i)=>(rule.WeekdayMask&(1<<i))!=0));
        return MenuName(rule.TargetMenuId)+" · "+(weekdays.Length>0?weekdays+" · ":"")+
            ServicesName(rule.MealServices)+(rule.StartMinute>=0?" · "+MinuteLabel(rule.StartMinute)+"–"+MinuteLabel(rule.EndMinute):"");
    }
    private void Forecast()
    {
        if(!portfolio.ContextService.TryGetCurrentContext(out var context,out var error)) { feedback=error; Invalidate(); return; }
        var card=Dialog("Comprobar programación",640,365);
        Label(card,"Ayuda","Consulta otra fecha o servicio. La carta en uso se mantiene.",22,54,596,27,17,Ink);
        Label(card,"Fecha","Fecha de juego",22,94,220,22,16,Ink);
        Label(card,"Servicio","Servicio",257,94,160,22,16,Ink);
        Label(card,"Hora","Hora",432,94,180,22,16,Ink);
        BistroBuilderMenuActivationRuleRuntimeState.TryDateKeyToDate(context.DateKey,out var currentDate);
        var date=Input(card,"Fecha de previsión",currentDate.ToString("dd/MM/yyyy"),22,119,220);
        var time=Input(card,"Hora de previsión",TimeSpan.FromMinutes(context.MinuteOfDay).ToString(@"hh\:mm"),432,119,185);
        var meal=context.MealService;
        var previewMeals=new[]{BistroBuilderMealServiceAvailability.Lunch,BistroBuilderMealServiceAvailability.Dinner};
        if(meal==BistroBuilderMealServiceAvailability.Breakfast)previewMeals=previewMeals.Append(meal).ToArray();
        Dropdown(card,"Servicio de previsión",previewMeals.Select(MealName).ToArray(),Mathf.Max(0,Array.IndexOf(previewMeals,meal)),
            257,119,160,index=>meal=previewMeals[index]);
        var result=Box(card,"Resultado previsto",22,211,595,89,8,Cream,Paper,Brass);
        var resultText=Label(result,"Previsión","Elige una fecha y pulsa Comprobar.",12,5,568,77,19,Ink);
        resultText.textWrappingMode=TextWrappingModes.Normal;
        Button(card,"Comprobar","Comprobar",432,166,185,34,()=>
        {
            if(!DateTime.TryParseExact(date.text,"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var day)||
                !TimeSpan.TryParseExact(time.text,@"hh\:mm",CultureInfo.InvariantCulture,out var minute)||minute.TotalMinutes>1439)
            {resultText.text="Introduce fecha dd/mm/aaaa y hora hh:mm válidas.";return;}
            portfolio.ContextService.TryGetCurrentContext(out var signals,out _);
            var scenario=new BistroBuilderMenuActivationContext(day.Year*10000+day.Month*100+day.Day,day.DayOfWeek,
                (int)minute.TotalMinutes,meal,signals.ActiveEventIds,signals.ActivePromotionIds);
            resultText.text=portfolio.TryResolve(snapshot.RestaurantId,scenario,out var resolution,out var menu,out var reason)?
                menu.DisplayName+"\n"+resolution.Description:reason;
        },ButtonStyle.Gold);
        Label(card,"Señales","Se consultan los eventos y promociones activos del juego.",22,172,398,30,15,Ink);
        Button(card,"Cerrar previsión","Cerrar",487,315,130,34,DismissModal,ButtonStyle.Paper);
    }
    private static string MealName(BistroBuilderMealServiceAvailability meal) =>
        meal==BistroBuilderMealServiceAvailability.Dinner?"Cena":meal==BistroBuilderMealServiceAvailability.Breakfast?"Desayuno":"Comida";
}
