using System;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BistroBuilderCartaView
{
    private void EditRule(BistroBuilderMenuActivationRuleRuntimeState existing)
    {
        bool enabled=existing?.Enabled??true;
        int type=(int)(existing?.RuleType??BistroBuilderMenuActivationRuleType.Schedule);
        int target=0;
        for(int i=0;i<snapshot.MenuCount;i++)
            if(snapshot.Menus[i].MenuId==(existing?.TargetMenuId??menuId)) target=i;
        var card=Dialog(existing==null?"Nueva regla":"Editar regla",700,470);
        Label(card,"Nombre","Nombre",22,53,400,21,16,Ink);
        var name=Input(card,"Nombre de regla",existing?.DisplayName??"",22,77,422);
        Label(card,"Prioridad","Prioridad",462,53,215,21,16,Ink);
        var priority=Input(card,"Prioridad de regla",(existing?.Priority??0).ToString(),462,77,215);
        string[] types={"Horario","Temporada","Evento","Promoción","Combinada"};
        Dropdown(card,"Tipo de regla",types,type,22,124,280,index=>type=index,editable);
        Dropdown(card,"Destino de regla",snapshot.Menus.Select(menu=>menu.DisplayName).ToArray(),
            target,318,124,359,index=>target=index,editable);
        int weekdays=existing?.WeekdayMask??0;
        string[] days={"Dom","Lun","Mar","Mié","Jue","Vie","Sáb"};
        for(int i=0;i<7;i++)
        {
            int bit=1<<i;
            var day=Button(card,"Día "+i,days[i],22+i*56,174,50,31,()=>{},(weekdays&bit)!=0?ButtonStyle.Gold:ButtonStyle.Paper,editable,15);
            day.GetComponent<Button>().onClick.AddListener(()=>
            {
                weekdays^=bit;
                day.GetComponent<BistroBuilderPersonalSurface>().SetColors((weekdays&bit)!=0?GoldTop:Cream,
                    (weekdays&bit)!=0?GoldBottom:Paper,5*unit,Brass,unit);
            });
        }
        var active=Button(card,"Regla habilitada",enabled?"✓ Habilitada":"Pausada",447,174,230,31,()=>{},ButtonStyle.Paper,editable,15);
        active.GetComponent<Button>().onClick.AddListener(()=>
        {enabled=!enabled;active.GetComponentInChildren<TMP_Text>().text=enabled?"✓ Habilitada":"Pausada";});
        BistroBuilderMealServiceAvailability services=existing?.MealServices??BistroBuilderMealServiceAvailability.None;
        var serviceOptions=new[]{BistroBuilderMealServiceAvailability.None,BistroBuilderMealServiceAvailability.Lunch,
            BistroBuilderMealServiceAvailability.Dinner,BistroBuilderMealServiceAvailability.Lunch|BistroBuilderMealServiceAvailability.Dinner};
        int serviceIndex=Array.IndexOf(serviceOptions,services);
        if(serviceIndex<0){serviceOptions=serviceOptions.Append(services).ToArray();serviceIndex=serviceOptions.Length-1;}
        Dropdown(card,"Servicios de regla",serviceOptions.Select(ServicesName).ToArray(),serviceIndex,
            22,218,210,index=>services=serviceOptions[index],editable);
        Label(card,"Desde fecha","Desde · dd/mm/aaaa",249,214,207,20,14,Ink);
        Label(card,"Hasta fecha","Hasta · dd/mm/aaaa",470,214,207,20,14,Ink);
        var start=Input(card,"Fecha desde",DateLabel(existing?.StartDateKey??0),249,237,207);
        var end=Input(card,"Fecha hasta",DateLabel(existing?.EndDateKey??0),470,237,207);
        Label(card,"Horario","Horario · hh:mm, vacío para cualquier hora",22,276,655,20,14,Ink);
        var startTime=Input(card,"Hora desde",MinuteLabel(existing?.StartMinute??-1),22,300,210);
        var endTime=Input(card,"Hora hasta",MinuteLabel(existing?.EndMinute??-1),249,300,207);
        Label(card,"Evento","Evento requerido",22,340,314,21,14,Ink);
        Label(card,"Promoción","Promoción requerida",361,340,316,21,14,Ink);
        var events=portfolio.ContextService.ActiveEventIds.Append(existing?.RequiredEventId??"")
            .Prepend("").Distinct().ToArray();
        var promotions=portfolio.ContextService.ActivePromotionIds.Append(existing?.RequiredPromotionId??"")
            .Prepend("").Distinct().ToArray();
        int eventIndex=Array.IndexOf(events,existing?.RequiredEventId??"");
        int promotionIndex=Array.IndexOf(promotions,existing?.RequiredPromotionId??"");
        Dropdown(card,"Evento requerido",events.Select(SignalName).ToArray(),eventIndex,22,364,315,index=>eventIndex=index,editable);
        Dropdown(card,"Promoción requerida",promotions.Select(SignalName).ToArray(),promotionIndex,361,364,316,index=>promotionIndex=index,editable);
        foreach(var input in card.GetComponentsInChildren<TMP_InputField>()) input.interactable=editable;
        Button(card,"Cancelar regla","Cancelar",22,423,119,32,DismissModal,ButtonStyle.Paper);
        if(existing!=null) Button(card,"Eliminar regla","Eliminar",151,423,120,32,()=>
            Confirm("Eliminar regla","Se retirará esta condición de la programación.","Eliminar regla",()=>
                Result(portfolio.TryDeleteRule(existing.RuleId,out var e),e,"Regla eliminada.")),ButtonStyle.Danger,editable);
        Button(card,"Guardar regla","Guardar regla",477,423,200,32,()=>
        {
            if(!int.TryParse(priority.text,out var rank)||!ReadDate(start.text,out var from)||!ReadDate(end.text,out var until)||
                !ReadMinute(startTime.text,out var fromMinute)||!ReadMinute(endTime.text,out var untilMinute))
            {Result(false,"Revisa la prioridad, las fechas y las horas de la regla.","");return;}
            var rule=new BistroBuilderMenuActivationRuleRuntimeState(existing?.RuleId??"rule_"+Guid.NewGuid().ToString("N").Substring(0,16),
                name.text,enabled,snapshot.Menus[target].MenuId,rank,(BistroBuilderMenuActivationRuleType)type,
                from,until,weekdays,services,fromMinute,untilMinute,events[eventIndex],promotions[promotionIndex]);
            Result(portfolio.TryUpsertRule(rule,out var error),error,"Regla guardada.");
        },ButtonStyle.Gold,editable);
    }
    private static string ServicesName(BistroBuilderMealServiceAvailability services) =>
        services==0?"Todos los servicios":services.ToString().Replace("Lunch","Comida").Replace("Dinner","Cena").Replace("Breakfast","Desayuno");
    private static string SignalName(string id) => id.Length==0?"Ninguno":id.Replace('_',' ');
    private static string DateLabel(int key) =>
        BistroBuilderMenuActivationRuleRuntimeState.TryDateKeyToDate(key,out var date)?date.ToString("dd/MM/yyyy"):"";
    private static string MinuteLabel(int minute) => minute<0?"":TimeSpan.FromMinutes(minute).ToString(@"hh\:mm");
    private static bool ReadDate(string text,out int key)
    {
        key=0;
        if(string.IsNullOrWhiteSpace(text)) return true;
        if(!DateTime.TryParseExact(text,"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date)) return false;
        key=date.Year*10000+date.Month*100+date.Day;return true;
    }
    private static bool ReadMinute(string text,out int minute)
    {
        minute=-1;
        if(string.IsNullOrWhiteSpace(text)) return true;
        if(!TimeSpan.TryParseExact(text,@"hh\:mm",CultureInfo.InvariantCulture,out var time)||time.TotalMinutes>1439) return false;
        minute=(int)time.TotalMinutes;return true;
    }
}
