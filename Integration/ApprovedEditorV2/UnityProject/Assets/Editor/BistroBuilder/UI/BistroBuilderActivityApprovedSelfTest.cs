using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class BistroBuilderActivityApprovedSelfTest
{
    public static bool Run(out string report)
    {
        var log=new List<string>();
        void Check(bool value,string name){log.Add((value?"[OK] ":"[FAIL] ")+name);}
        Check(ActivityEventCatalog.Validate(out var error),"Catálogo canónico válido: "+error);
        var a=new ActivityEventInstance{sequence=1,eventId=ActivityEventId.TableWaitingExcessive.Value,dayIndex=1,minuteOfDay=720,target=new ActivityTargetRef(ActivityTargetType.Table,1),payload=new ActivityEventPayload().Set("table",1)};
        var b=a.DeepClone();b.sequence=2;b.minuteOfDay=720.5;b.target=new ActivityTargetRef(ActivityTargetType.Table,2);b.payload.Set("table",2);
        var opportunity=new ActivityEventInstance{sequence=3,eventId=ActivityEventId.OpportunityDessert.Value,dayIndex=2,minuteOfDay=750,target=new ActivityTargetRef(ActivityTargetType.Table,3),payload=new ActivityEventPayload().Set("table",3)};
        var reservation=new ActivityEventInstance{sequence=4,eventId=ActivityEventId.ReservationArrivingSoon.Value,dayIndex=2,minuteOfDay=751,target=new ActivityTargetRef(ActivityTargetType.Reservation,"r1"),payload=new ActivityEventPayload().Set("guests",4).Set("minutes",10)};
        var source=new[]{a,b,opportunity,reservation};var original=string.Join(";",source.Select(JsonUtility.ToJson));
        var aggregator=new ActivityFeedAggregator();var result=new List<ActivityDisplayEntry>();
        foreach(ActivityFilter filter in Enum.GetValues(typeof(ActivityFilter)))
        {
            aggregator.Build(source,filter,2,result);
            Check(result.Any(e=>e.Definition.Severity==ActivitySeverity.Critical&&!e.IsResolved),"Crítico del día anterior accesible en "+filter);
            Check(result[0].Definition.Severity==ActivitySeverity.Critical,"Prioridad crítica en "+filter);
            Check(result[0].AggregatedCount==2&&result[0].Targets.Count==2,"Agrupación conserva ambos destinos en "+filter);
        }
        Check(original==string.Join(";",source.Select(JsonUtility.ToJson)),"Proyección no muta el feed");
        a.resolved=b.resolved=true;aggregator.Build(source,ActivityFilter.Opportunities,2,result);
        Check(result.Count==1&&result[0].Definition.Category==ActivityCategory.Opportunity,"Resolver retira la fijación fuera del filtro");
        aggregator.Build(source,ActivityFilter.Reservations,2,result);
        Check(result.Count==1&&result[0].Definition.Category==ActivityCategory.Reservation,"Reservas conserva su filtro");
        aggregator.Build(Array.Empty<ActivityEventInstance>(),ActivityFilter.Today,2,result);Check(result.Count==0,"Vacío sin eventos fabricados");
        report=string.Join("\n",log);return log.All(l=>l.StartsWith("[OK]"));
    }
}
