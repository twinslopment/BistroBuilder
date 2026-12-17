using System;
using System.Collections.Generic;
using System.Linq;
using BistroBuilder.CameraSystem;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BistroBuilderReservasView : BistroBuilderManagementView
{
    private BistroBuilderReservationPlayerFacade facade;
    private BistroBuilderReservationService reservations;
    private BistroBuilderReservationAvailabilityService availability;
    private BistroBuilderReservationPlayerSnapshot snapshot;
    private string selected="",query="",guestNameForm="",notes="",party="2",arrival="13:00",duration="90",formBaseline="";
    private int day,formDay,statusFilter,timeFilter;
    private bool form,editing;
    private long editRevision;
    private string formId="";
    private static readonly string[] States={"Reservada","En hora","Llegada","Sentados","Completada","Cancelada","No presentada"};
    public int SelectedDayIndex=>day;
    public string SelectedReservationId=>selected;
    public bool FormOpen=>form;
    public override bool HasUnsavedForm=>form&&FormSignature()!=formBaseline;
    protected override long Revision=>(reservations?.Revision??0)*397+(facade?.CurrentDayIndex??0);
    public void Configure(BistroBuilderReservationPlayerFacade authority,Action onClosed)
    {facade=authority;reservations=Find<BistroBuilderReservationService>();availability=Find<BistroBuilderReservationAvailabilityService>();day=facade.CurrentDayIndex;Initialize("Reservas",onClosed);}
    public override void Open(){day=Mathf.Clamp(day,facade.CurrentDayIndex,facade.CurrentDayIndex+facade.PlanningHorizonDays-1);base.Open();}
    protected override void DiscardForm(){form=editing=false;formId="";message="";}
    private string FormSignature()=>guestNameForm+"\n"+notes+"\n"+party+"\n"+arrival+"\n"+duration+"\n"+formDay;
    public void SelectDay(int value){Navigate(()=>{DiscardForm();day=Mathf.Clamp(value,facade.CurrentDayIndex,facade.CurrentDayIndex+facade.PlanningHorizonDays-1);selected="";});Invalidate();}
    public bool SelectReservation(string id,out string error)
    {error="";if(!facade.TryGetReservation(id,out var record)){error="La reserva ya no está disponible.";return false;}Navigate(()=>{DiscardForm();day=record.dayIndex;selected=id;});Invalidate();return true;}
    public void BeginNew(){Navigate(()=>{form=true;editing=false;formId="";formDay=day;guestNameForm=notes="";party="2";arrival="13:00";duration="90";formBaseline=FormSignature();});Invalidate();}
    protected override void Draw()
    {
        day=Mathf.Clamp(day,facade.CurrentDayIndex,facade.CurrentDayIndex+facade.PlanningHorizonDays-1);
        var rail=Sidebar(new[]{"Agenda y gestión"},0,_=>{},new[]{"calendar"});DrawCalendar(rail);
        Heading("Agenda y gestión","Cada reserva, en su momento.");Button(body,"Nueva reserva","+ Nueva reserva",1040,22,173,35,BeginNew,ButtonStyle.Gold);
        if(!facade.TryBuildDaySnapshot(day,out snapshot,out var error)){Para(body,"Sin datos",error,275,120,950,100,24,Ivory);return;}
        var rows=snapshot.rows.Where(r=>r.guestName.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0&&(statusFilter==0||(int)r.status==statusFilter-1)&&(timeFilter==0||(timeFilter==1?r.arrivalMinute<1080:r.arrivalMinute>=1080))).ToList();
        if(!snapshot.rows.Any(r=>r.reservationId==selected)&&!form)selected=rows.FirstOrDefault()?.reservationId??"";
        var sheet=Tray(body,"Día "+day+(day==facade.CurrentDayIndex?" · Hoy":""),260,82,653,442,"calendar");
        Input(sheet,"Buscar por nombre",query,12,12,277,s=>{query=s;Invalidate();});Dropdown(sheet,"Estado de reserva",new[]{"Todos los estados"}.Concat(States).ToArray(),statusFilter,299,12,185,i=>{statusFilter=i;Invalidate();});Dropdown(sheet,"Franja de llegada",new[]{"Todo el día","Antes de 18:00","Desde 18:00"},timeFilter,494,12,142,i=>{timeFilter=i;Invalidate();});
        TableHeader(sheet,new[]{"Hora","Reserva","Mesa","Estado"},new float[]{0,93,368,453},57,649);
        var list=Scroll(sheet,"Agenda de reservas",2,89,644,266,Math.Max(266,rows.Count*75));
        for(int i=0;i<rows.Count;i++)
        {var r=rows[i];var b=Button(list,"Reserva "+r.reservationId,"",0,i*75,636,74,()=>{SelectReservation(r.reservationId,out _);},selected==r.reservationId?ButtonStyle.SelectedPaper:ButtonStyle.Paper);
        Label(b,"Hora",TimeOfDay(r.arrivalMinute),12,9,79,31,22,GoldInk);Label(b,"Duración",r.durationMinutes+" min",12,43,79,24,15,GoldInk);
        BistroBuilderLocalizedView.Preserve(Label(b,"Nombre",r.guestName,106,8,260,32,21,Ink,bold:true));Label(b,"Comensales",r.partySize+" comensales",106,42,260,26,17,GoldInk);
        Label(b,"Mesa",r.tableId>0?r.tableId.ToString("00"):"Sin mesa",381,0,74,74,19,GoldInk);
        Pill(b,States[(int)r.status],463,25,159,r.status==BistroBuilderReservationStatus.Arrived||r.status==BistroBuilderReservationStatus.Seated);}
        if(rows.Count==0){Para(list,"Sin reservas",query==""&&statusFilter==0&&timeFilter==0?"La agenda está libre para este día.":"No hay reservas con estos filtros.",30,45,580,70,27,Ink);Para(list,"Crear","Crea una reserva y comprobaremos la disponibilidad de tus mesas.",30,133,580,80,20);}
        Label(sheet,"Resumen",snapshot.rows.Count+" reservas · "+snapshot.ActiveCount+" activas",14,363,350,27,15,GoldInk);Label(sheet,"Historial","El historial del día se conserva",362,363,269,27,14,GoldInk,TextAlignmentOptions.MidlineRight);
        if(form)DrawForm();else DrawDetail();
    }
    private void DrawCalendar(RectTransform rail)
    {
        Label(rail,"Calendario","Calendario de juego",24,178,202,26,17,Brass);
        var days=Enumerable.Range(facade.CurrentDayIndex,facade.PlanningHorizonDays).ToList();
        Dropdown(rail,"Día de la agenda",days.Select(d=>"Día "+d+(d==facade.CurrentDayIndex?" · Hoy":"")).ToArray(),Math.Max(0,days.IndexOf(day)),24,213,198,i=>SelectDay(days[i]));
        // The first fortnight is shown as the approved grid. Longer configured
        // horizons remain reachable in the day selector above.
        for(int i=0;i<Math.Min(14,days.Count);i++){int value=days[i];Button(rail,"Día "+value,value.ToString(),24+(i%7)*29,260+(i/7)*34,26,30,()=>SelectDay(value),value==day?ButtonStyle.Gold:ButtonStyle.Dark,textSize:16);}
        Para(rail,"Horizonte","Del día "+facade.CurrentDayIndex+" al "+(facade.CurrentDayIndex+facade.PlanningHorizonDays-1)+"\nMargen entre reservas: "+availability.AvailabilityProfile.TurnoverBufferMinutes+" min",24,342,198,72,16,Brass);
    }
    private void DrawDetail()
    {
        var detail=Tray(body,"Ficha de la reserva",927,82,333,442,"rules");var r=snapshot.rows.FirstOrDefault(x=>x.reservationId==selected);
        if(r==null){Para(detail,"Selecciona","Cada mesa tiene su momento",22,35,287,85,29,Ink);Para(detail,"Agenda","Selecciona una reserva para consultar su ficha o crea la primera.",22,143,287,100,22);Button(detail,"Crear primera reserva","+ Nueva reserva",17,350,296,35,BeginNew,ButtonStyle.Gold);return;}
        var content=Scroll(detail,"Ficha de la reserva",2,2,326,300,510);
        Label(content,"Identidad",ShortId(r.reservationId),18,13,290,26,14,GoldInk);
        var guestName = Label(content,"Nombre",r.guestName,18,49,290,74,29,Ink);
        guestName.textWrappingMode = TextWrappingModes.Normal;
        BistroBuilderLocalizedView.Preserve(guestName);
        Label(content,"Llegada","Llegada prevista",18,137,290,27,16,GoldInk);Label(content,"Hora",TimeOfDay(r.arrivalMinute),18,171,290,57,43,Ink,overrideFont:BistroBuilderTypography.Title);
        Para(content,"Comensales",r.partySize+" comensales · "+r.durationMinutes+" min\nHasta "+TimeOfDay(r.arrivalMinute+r.durationMinutes)+" · "+States[(int)r.status],18,237,290,68,19);
        var registry=Find<RestaurantTableRegistry>();registry.TryGetTableById(r.tableId,out var table);
        Label(content,"Mesa",r.tableId>0?"Mesa "+r.tableId.ToString("00")+(table!=null?" · "+table.Capacity+" plazas":" · No disponible"):"Sin mesa asignada",18,321,290,34,22,Ink,bold:true);
        Para(content,"Notas",string.IsNullOrWhiteSpace(r.notes)?"Sin notas para esta reserva.":r.notes,18,370,290,102,19);
        Button(detail,"Localizar mesa","Localizar mesa",17,315,296,29,()=>Locate(r.tableId),ButtonStyle.Paper,table!=null,16);
        Button(detail,"Cancelar reserva","Cancelar",17,355,112,31,()=>Cancel(r),ButtonStyle.Paper,CanCancel(r.status),16);
        Button(detail,"Editar reserva","Editar reserva",138,355,175,31,()=>BeginEdit(r),ButtonStyle.Gold,r.CanEdit,17);
    }
    public static bool CanCancel(BistroBuilderReservationStatus status)=>BistroBuilderReservationEngine.CanTransition(status,BistroBuilderReservationStatus.Cancelled);
    private void BeginEdit(BistroBuilderReservationPlayerRow r)
    {
        if(!facade.TryGetReservation(r.reservationId,out var record)||!r.CanEdit)return;
        form=true;editing=true;formId=record.reservationId;editRevision=record.revision;formDay=record.dayIndex;guestNameForm=record.guestName;notes=record.notes;party=record.partySize.ToString();arrival=TimeOfDay(record.arrivalMinute);duration=record.durationMinutes.ToString();formBaseline=FormSignature();Invalidate();
    }
    private void DrawForm()
    {
        var detail=Tray(body,editing?"Editar reserva":"Nueva reserva",927,82,333,442,"calendar");
        var content=Scroll(detail,"Formulario de reserva",2,2,326,323,516);
        Label(content,"Nombre","Nombre de la reserva",16,10,290,25,17,GoldInk);var guest=Input(content,"Nombre de la reserva",guestNameForm,16,39,290,s=>guestNameForm=s);guest.characterLimit=BistroBuilderReservationEngine.MaximumGuestNameLength;
        Label(content,"Día","Día de juego",16,86,290,25,17,GoldInk);var days=Enumerable.Range(facade.CurrentDayIndex,facade.PlanningHorizonDays).ToList();Dropdown(content,"Día de la reserva",days.Select(d=>"Día "+d).ToArray(),Math.Max(0,days.IndexOf(formDay)),16,115,290,i=>formDay=days[i]);
        Label(content,"Comensales","Comensales (1–12)",16,162,290,25,17,GoldInk);Input(content,"Comensales",party,16,191,290,s=>party=s);
        Label(content,"Hora","Llegada (HH:MM)",16,238,141,25,17,GoldInk);Input(content,"Hora de llegada",arrival,16,267,137,s=>arrival=s);
        Label(content,"Duración","Duración (min)",167,238,139,25,17,GoldInk);Input(content,"Duración de la reserva",duration,167,267,139,s=>duration=s);
        Label(content,"Notas","Notas (opcional)",16,314,290,25,17,GoldInk);var memo=Input(content,"Notas de la reserva",notes,16,343,290,s=>notes=s,84);memo.lineType=TMP_InputField.LineType.MultiLineNewline;memo.textComponent.textWrappingMode=TextWrappingModes.Normal;memo.characterLimit=BistroBuilderReservationEngine.MaximumNotesLength;
        Para(content,"Asignación","La mesa se asigna automáticamente al comprobar la disponibilidad. No se combinan mesas.",16,443,290,71,17);
        Button(detail,"Descartar formulario","Volver",17,337,108,35,()=>Navigate(()=>DiscardForm()),ButtonStyle.Paper,textSize:17);
        Button(detail,"Comprobar disponibilidad","Comprobar y revisar",135,337,179,35,Review,ButtonStyle.Gold,textSize:17);
        Label(detail,"Ayuda","Se revisa antes de guardar",17,376,296,20,14,GoldInk,TextAlignmentOptions.Center);
    }
    private bool Draft(out BistroBuilderReservationDraft draft,out string error)
    {
        draft=null;error="Introduce comensales y duración como números enteros, y una hora HH:MM válida.";
        var parts=arrival.Split(':');if(!int.TryParse(party,out int guests)||!int.TryParse(duration,out int minutes)||parts.Length!=2||!int.TryParse(parts[0],out int h)||!int.TryParse(parts[1],out int m)||h<0||h>23||m<0||m>59)return false;
        draft=new(){guestName=guestNameForm.Trim(),notes=notes.Trim(),partySize=guests,dayIndex=formDay,arrivalMinute=h*60+m,durationMinutes=minutes};
        bool valid=BistroBuilderReservationEngine.TryValidateDraft(draft,out error);
        if(error!=null)error=error.Replace(" V1","");
        return valid;
    }
    private void Review()
    {
        if(!Draft(out var draft,out var error)||!availability.TryFindBestTable(draft,editing?formId:"",out var table,out error)){message=error;Invalidate();return;}
        if(editing&&(!facade.TryGetReservation(formId,out var record)||record.revision!=editRevision)){message="La reserva ha cambiado. Vuelve a abrir su ficha antes de editarla.";Invalidate();return;}
        var card=Dialog("Revisar reserva",650,410);int generation=confirmationGeneration;string id=editing?formId:"";long revision=editRevision;
        var content=Scroll(card,"Revisión de la reserva",20,54,610,245,245);
        var details=Label(content,"Revisión",draft.guestName+"\nDía "+draft.dayIndex+" · "+TimeOfDay(draft.arrivalMinute)+"–"+TimeOfDay(draft.arrivalMinute+draft.durationMinutes)+"\n"+draft.partySize+" comensales · "+draft.durationMinutes+" minutos\nMesa "+table.tableId.ToString("00")+" · "+table.capacity+" plazas · "+table.associatedSeatCount+" asientos asociados\n\n"+(draft.notes==""?"Sin notas":draft.notes),4,0,594,245,23,Ink);
        details.textWrappingMode=TextWrappingModes.Normal;details.overflowMode=TextOverflowModes.Overflow;
        float reviewHeight=Mathf.Max(245*sy,details.GetPreferredValues(details.text,594*sx,Mathf.Infinity).y+12*sy);
        details.rectTransform.sizeDelta=new(594*sx,reviewHeight);content.sizeDelta=new(610*sx,reviewHeight);
        modalError=Label(card,"Validación","",24,309,602,40,17,GoldInk);
        Button(card,"Confirmar reserva",editing?"Guardar cambios":"Crear reserva",324,357,302,35,()=>
        {
            if(generation!=confirmationGeneration)return;
            if(id!=""&&(!facade.TryGetReservation(id,out var live)||live.revision!=revision)){ModalFailure("La reserva ha cambiado. Cierra y vuelve a revisar.");return;}
            if(!availability.TryFindBestTable(draft,id,out var current,out var err)){ModalFailure(err);return;}
            if(current.tableId!=table.tableId){ModalFailure("La disponibilidad ha cambiado. Cierra y comprueba de nuevo la mesa propuesta.");return;}
            BistroBuilderReservationRecord saved;
            bool ok=id==""?facade.TryCreateAndAssign(draft,out saved,out err):facade.TryEditAndReassign(id,draft,out saved,out err);
            if(!ok){ModalFailure(err);return;}selected=saved.reservationId;day=saved.dayIndex;DiscardForm();DismissModal();message="Reserva guardada y mesa asignada.";BistroBuilderWorldUiFeedback.PulseReservedTable(saved.tableId);Invalidate();
        },ButtonStyle.Gold);
    }
    private void Cancel(BistroBuilderReservationPlayerRow r)
    {
        if(!CanCancel(r.status))return;
        Confirm("Cancelar reserva",r.guestName+" · Día "+r.dayIndex+" · "+TimeOfDay(r.arrivalMinute)+"\nSe libera la mesa para ese intervalo. La reserva permanece en el historial.","Cancelar reserva",()=>
        {if(!facade.TryGetReservation(r.reservationId,out var current)||!CanCancel(current.status)){ModalFailure("El estado de la reserva ha cambiado y ya no permite cancelación.");return;}if(!facade.TryCancel(r.reservationId,out var error)){ModalFailure(error);return;}DismissModal();message="Reserva cancelada. El historial se conserva.";Invalidate();});
    }
    private void Locate(int tableId)
    {
        var registry=Find<RestaurantTableRegistry>();if(registry==null||!registry.TryGetTableById(tableId,out var table)){message="La mesa ya no está disponible.";Invalidate();return;}
        Close();var selection=Find<BistroBuilderTableSelectionController>();selection?.TrySelectForTest(table,true);Find<BistroBuilderCameraInspectionService>()?.TryInspect(table.gameObject,true,false);
    }
}
