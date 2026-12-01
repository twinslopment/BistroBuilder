using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class BistroBuilderEditorFluidityRegressions
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        BistroBuilderFurnitureRenderAuthoring.ValidatePublished();
        BistroBuilderWorkshopDSelfTest.Run();
        BistroBuilderConstructionAuthoringSelfTest.RunInEditor();
        BistroBuilderAdvancedFrontOfHouse14ClosureGate.RunFromCommandLine();
        Debug.Log("BB_FLUIDITY_DOMAIN_REGRESSIONS=PASS");
        BistroBuilderGalleryVivaQa.Run();
    }
}
