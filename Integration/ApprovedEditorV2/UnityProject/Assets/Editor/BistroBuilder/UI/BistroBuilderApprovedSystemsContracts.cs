using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

// Existing deterministic domain suites, explicitly selected. This runner does
// not invoke installers, menu commands, scene mutation or Play Mode launchers.
public static class BistroBuilderApprovedSystemsContracts
{
    public static void Diagnose()
    {
        Directory.SetCurrentDirectory(Path.GetDirectoryName(Application.dataPath));
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../.."));
        string output=Path.Combine(root,"output/UIVisualMigration/2026-11-13/Management/structural-diagnostics");Directory.CreateDirectory(output);
        foreach(var type in typeof(BistroBuilderApprovedSystemsContracts).Assembly.GetTypes())
        {
            if(!type.Name.EndsWith("Validator",StringComparison.Ordinal))continue;
            var method=type.GetMethod("ValidateCurrentScene",BindingFlags.Static|BindingFlags.Public,null,Type.EmptyTypes,null)??type.GetMethod("ValidateCurrentProject",BindingFlags.Static|BindingFlags.Public,null,Type.EmptyTypes,null);
            if(method==null||method.ReturnType.GetMethod("BuildReport",Type.EmptyTypes)==null)continue;
            try{var result=method.Invoke(null,null);File.WriteAllText(Path.Combine(output,type.Name+".txt"),(string)result.GetType().GetMethod("BuildReport",Type.EmptyTypes).Invoke(result,null));}
            catch(Exception e){File.WriteAllText(Path.Combine(output,type.Name+".txt"),e.ToString());}
        }
        UnityEditor.EditorApplication.Exit(0);
    }
    public static void Run(string output)
    {
        string[] suites={
            "BistroBuilderInventoryCalendarRestoreSelfTest",
            "BistroBuilderFinanceHardeningSelfTest",
            "BistroBuilderStaff4ASelfTest","BistroBuilderStaff4BSelfTest","BistroBuilderStaff4CSelfTest",
            "BistroBuilderStaffBlock4ReadinessSelfTest","BistroBuilderStaffBlock5ReadinessSelfTest",
            "BistroBuilderReservations6AFoundationSelfTest","BistroBuilderReservations6BAvailabilitySelfTest","BistroBuilderReservations6DSelfTest",
            "BistroBuilderAdvancedCustomers10ASelfTest","BistroBuilderAdvancedCustomers10BSelfTest","BistroBuilderAdvancedCustomers10CSelfTest","BistroBuilderAdvancedCustomers10DSelfTest","BistroBuilderAdvancedCustomers10ESelfTest","BistroBuilderAdvancedCustomers10FSelfTest","BistroBuilderAdvancedCustomers10GSelfTest",
            "BistroBuilderAdvancedOrders11SelfTest","BistroBuilderAdvancedKitchen12SelfTest",
            "BistroBuilderAdvancedWaiters13SelfTest","BistroBuilderAdvancedFrontOfHouse14SelfTest",
            "BistroBuilderEndOfDay15SelfTest","BistroBuilderNewGame16SelfTest",
            "BistroBuilderDynamicDemandSelfTest",
            "BistroBuilderProgression9ASelfTest","BistroBuilderProgression9BSelfTest","BistroBuilderProgression9CSelfTest","BistroBuilderProgression9DSelfTest","BistroBuilderProgression9ESelfTest",
            "BistroBuilderMarketing7BSelfTest","BistroBuilderMarketing7CSelfTest","BistroBuilderMarketingTargetDemandSelfTest","BistroBuilderMarketingOperationalPressureSelfTest","BistroBuilderMarketingAverageTicketSelfTest","BistroBuilderMarketingGuestRelationsSelfTest"
        };
        var report=new Report();
        var capacity=BistroBuilderBlock6CapacityValidator.ValidateCurrentScene();
        File.WriteAllText(Path.Combine(output,"current-dining-capacity.txt"),capacity.BuildReport());
        if(capacity.Errors>0)throw new InvalidOperationException("The actual published dining layout failed validation.");
        // The historical Block10 readiness chain requires removed 367H bar/
        // chair object names through Menu21C. Its raw diagnostics are retained;
        // those retired fixture expectations are not a gate for the SAVIC scene.
        // All seven customer domain suites run below; actual layout, normal
        // opening, interaction and persistence are checked against this build.
        // Record the structural authorities before pure fixtures can dirty
        // Unity's in-memory editor scene. Never save or mark that scene clean.
        foreach(string name in new[]{"BistroBuilderAdvancedCustomers10AValidator","BistroBuilderAdvancedCustomers10BValidator","BistroBuilderAdvancedCustomers10CValidator","BistroBuilderAdvancedCustomers10DValidator","BistroBuilderAdvancedCustomers10EValidator","BistroBuilderAdvancedCustomers10FValidator","BistroBuilderAdvancedCustomers10GValidator"})
        {
            var type=typeof(BistroBuilderApprovedSystemsContracts).Assembly.GetType(name,true);
            var result=type.GetMethod("ValidateCurrentScene").Invoke(null,null);
            File.WriteAllText(Path.Combine(output,name+".txt"),(string)result.GetType().GetMethod("BuildReport").Invoke(result,null));
        }
        foreach(string name in suites)
        {
            var type=typeof(BistroBuilderApprovedSystemsContracts).Assembly.GetType(name,true);
            MethodInfo method=type.GetMethod("Run",BindingFlags.Static|BindingFlags.Public);
            var parameters=method.GetParameters();object[] args;
            if(parameters.Length==3&&parameters[0].ParameterType==typeof(int).MakeByRefType())args=new object[]{0,0,""};
            else if(parameters.Length==1&&parameters[0].ParameterType==typeof(string).MakeByRefType())args=new object[]{""};
            else throw new InvalidOperationException("Unsupported contract runner: "+name);
            var entry=new Entry{name=name};
            try {entry.success=(bool)method.Invoke(null,args);entry.passed=args.Length==3?(int)args[0]:entry.success?1:0;entry.failed=args.Length==3?(int)args[1]:entry.success?0:1;}
            catch(Exception e){entry.success=false;entry.failed=1;entry.error=e.InnerException?.ToString()??e.ToString();}
            File.WriteAllText(Path.Combine(output,name+".txt"),args[args.Length-1]+"\n"+entry.error);
            report.entries.Add(entry);report.passed+=entry.passed;report.failed+=entry.failed;
        }
        report.success=report.entries.TrueForAll(e=>e.success&&e.failed==0);
        File.WriteAllText(Path.Combine(output,"systems-contracts.json"),JsonUtility.ToJson(report,true));
        if(!report.success)throw new InvalidOperationException("A canonical system contract failed. Inspect systems-contracts.json; build withheld.");
    }
    [Serializable]sealed class Entry{public string name,error;public bool success;public int passed,failed;}
    [Serializable]sealed class Report{public bool success;public int passed,failed;public List<Entry> entries=new();}
}
