using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using Object=UnityEngine.Object;

// Reproduces the real day-4 purchase -> day-1 load failure in an isolated
// inventory. Published catalog/profile assets are read, never modified.
public static class BistroBuilderInventoryCalendarRestoreSelfTest
{
    public static bool Run(out int passed,out int failed,out string report)
    {
        var good=new List<string>();var bad=new List<string>();GameObject root=null;
        void Check(bool value,string text){if(value)good.Add(text);else bad.Add(text);}
        try
        {
            var installed=Object.FindFirstObjectByType<BistroBuilderInventoryService>(FindObjectsInactive.Include);
            var recipes=Object.FindFirstObjectByType<BistroBuilderRecipeCatalogService>(FindObjectsInactive.Include);
            var save=Object.FindFirstObjectByType<BistroBuilderSaveGameService>(FindObjectsInactive.Include);
            var availability=Object.FindFirstObjectByType<BistroBuilderDishAvailabilityService>(FindObjectsInactive.Include);
            if(installed==null||recipes==null||save==null||availability==null)throw new InvalidOperationException("Approved inventory dependencies are missing.");
            root=new GameObject("Inventory calendar restore isolated fixture");root.hideFlags=HideFlags.HideAndDontSave;root.SetActive(false);
            var clock=root.AddComponent<GameClock>();
            var calendar=root.AddComponent<BistroBuilderGeneralGameStateService>();Set(calendar,"gameClock",clock);calendar.TrySetCalendar(1,2026,1,1);
            var inventory=root.AddComponent<BistroBuilderInventoryService>();
            Set(inventory,"recipeCatalogService",recipes);Set(inventory,"openingStockProfile",installed.OpeningStockProfile);Set(inventory,"generalGameStateService",calendar);Set(inventory,"logInitialization",false);
            if(!inventory.TryInitialize(out var error))throw new InvalidOperationException(error);
            if(!inventory.TryCaptureRuntimeSnapshot(out var original,out error))throw new InvalidOperationException(error);
            string originalJson=JsonUtility.ToJson(original);string ingredient=original.stock[0].ingredientId;
            var provider=root.AddComponent<BistroBuilderInventorySaveSectionProvider>();Set(provider,"saveGameService",save);Set(provider,"inventoryService",inventory);Set(provider,"availabilityService",availability);
            calendar.TrySetCalendar(4,2026,1,4);
            Check(inventory.TryAddStock("qa_calendar_future","qa_calendar",ingredient,1000,BistroBuilderInventoryTransactionType.Purchase,"Temporal load regression",out error),"Create a genuine day-4 inventory lot in the isolated fixture: "+error);
            var load=new BistroBuilderSaveLoadContext(945,false,64);Drain(provider.PrepareForLoad(load));
            Check(!load.HasFailed,"Provider Prepare captures the outgoing inventory before calendar Apply");
            calendar.TrySetCalendar(1,2026,1,1);
            Check(!inventory.ValidateRuntimeState(out _),"Fixture reproduces the transient future-lot/day-1 mismatch");
            Drain(provider.ApplyState(original,load));
            Check(!load.HasFailed&&inventory.ValidateRuntimeState(out error),"Prepared canonical replacement accepts the older save without weakening lot validation: "+error);
            inventory.TryCaptureRuntimeSnapshot(out var restored,out error);
            Check(JsonUtility.ToJson(restored)==originalJson,"Older load restores exact stock, lots, allocations, ledger and sequences");

            var future=JsonUtility.FromJson<BistroBuilderInventoryRuntimeSnapshot>(originalJson);future.lots[0].receivedDayIndex=99;future.lots[0].expirationDayIndex=0;
            Check(future.TryValidateBasic(out _),"Future-day fixture has valid structure so temporal rejection is exercised");
            var rejected=new BistroBuilderSaveLoadContext(945,false,64);Drain(provider.PrepareForLoad(rejected));Drain(provider.ApplyState(future,rejected));
            inventory.TryCaptureRuntimeSnapshot(out var unchanged,out error);
            Check(rejected.HasFailed&&JsonUtility.ToJson(unchanged)==originalJson,"An incoming future-dated lot is still rejected atomically");

            calendar.TrySetCalendar(4,2026,1,4);
            if(!inventory.TryAddStock("qa_calendar_rollback_future","qa_calendar",ingredient,1000,BistroBuilderInventoryTransactionType.Purchase,"Rollback regression",out error))throw new InvalidOperationException(error);
            calendar.TrySetCalendar(1,2026,1,1);
            Check(!inventory.TryReplaceFromRuntimeSnapshot(original,false,out _),"Direct replacement retains the original validated-local-backup guard");
            var rollback=new BistroBuilderSaveLoadContext(945,true,64);Drain(provider.PrepareForLoad(rollback));Drain(provider.ApplyState(original,rollback));
            inventory.TryCaptureRuntimeSnapshot(out var recovered,out error);
            Check(!rollback.HasFailed&&inventory.ValidateRuntimeState(out _)&&JsonUtility.ToJson(recovered)==originalJson,"Global rollback restores its prevalidated snapshot without recapturing a partially applied live state");
        }
        catch(Exception error){bad.Add(error.ToString());}
        finally{if(root!=null)Object.DestroyImmediate(root);}
        passed=good.Count;failed=bad.Count;var text=new StringBuilder();foreach(string line in good)text.AppendLine("PASS "+line);foreach(string line in bad)text.AppendLine("FAIL "+line);report=text.ToString();return failed==0;
    }
    private static void Set(object target,string name,object value)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    private static void Drain(IEnumerator routine){while(routine.MoveNext())if(routine.Current is IEnumerator nested)Drain(nested);}
}
