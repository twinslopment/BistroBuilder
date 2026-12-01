using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>Contextual construction guide. Presentation only; snapping remains authoritative elsewhere.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(29000)]
[AddComponentMenu("Bistro Builder/Restaurant/Edit Mode/Edit Grid Overlay")]
public sealed class BistroBuilderEditGridOverlay : MonoBehaviour
{
    const float MinorSpacing=.25f;
    [SerializeField] RestaurantEditModeService editModeService;
    [SerializeField] Renderer editableFloorRenderer;
    [SerializeField] MeshFilter editableFloorMeshFilter;
    BistroBuilderConstructionAuthoringRuntimeTool tool;
    RestaurantPlaceableCatalogPanel catalog;
    BistroBuilderUiShell shell;
    GameObject gridRoot;
    Mesh mesh;
    Material material;
    float elevation;
    int minorLineCount,majorLineCount;
    public bool IsGridVisible=>gridRoot!=null&&gridRoot.activeInHierarchy;
    public float GridSpacing=>MinorSpacing;
    public int MinorLineCount=>minorLineCount;
    public int MajorLineCount=>majorLineCount;
    public bool HasAnalyticGuide=>material!=null&&material.shader.isSupported&&material.shader.name=="BistroBuilder/Construction/PrecisionGuide";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var service=FindFirstObjectByType<RestaurantEditModeService>();
        if(service!=null&&FindFirstObjectByType<BistroBuilderEditGridOverlay>()==null)service.gameObject.AddComponent<BistroBuilderEditGridOverlay>();
    }
    void OnEnable(){Cache();if(editModeService!=null){editModeService.EditModeEntered+=RebuildGrid;editModeService.EditModeExited+=Hide;}RebuildGrid();}
    void OnDisable(){if(editModeService!=null){editModeService.EditModeEntered-=RebuildGrid;editModeService.EditModeExited-=Hide;}Hide();}
    void OnDestroy(){Release(mesh);Release(material);if(gridRoot!=null)Destroy(gridRoot);}
    void Hide(){if(gridRoot!=null)gridRoot.SetActive(false);}
    void Cache()
    {
        if(editModeService==null)editModeService=GetComponent<RestaurantEditModeService>()??FindFirstObjectByType<RestaurantEditModeService>();
        if(tool==null)tool=FindFirstObjectByType<BistroBuilderConstructionAuthoringRuntimeTool>();
        if(catalog==null)catalog=FindFirstObjectByType<RestaurantPlaceableCatalogPanel>();
        if(shell==null)shell=FindFirstObjectByType<BistroBuilderUiShell>();
        if(editableFloorRenderer==null){var floor=GameObject.Find("Floor_Test");if(floor!=null){editableFloorRenderer=floor.GetComponent<Renderer>();editableFloorMeshFilter=floor.GetComponent<MeshFilter>();}}
    }
    bool ConstructionActive=>editModeService!=null&&editModeService.IsEditModeActive&&
        tool!=null&&tool.Mode!=BistroBuilderConstructionRuntimeMode.Furniture&&tool.Mode!=BistroBuilderConstructionRuntimeMode.Select&&
        catalog!=null&&catalog.CurrentSection==RestaurantEditCatalogSection.Walls&&
        (shell==null||!shell.HasManagementScreenOpen)&&!BistroBuilderNewGameOpeningPlayerScreen.IsOpeningMenuBlocking;
    void LateUpdate()
    {
        Cache();if(gridRoot==null)RebuildGrid();if(gridRoot==null)return;
        bool visible=ConstructionActive&&HasAnalyticGuide;gridRoot.SetActive(visible);if(!visible)return;
        var camera=Camera.main;Vector4 focus=Vector4.zero;
        if(camera!=null&&Mouse.current!=null)
        {
            Vector2 pointer=Mouse.current.position.ReadValue();
            if(camera.pixelRect.Contains(pointer)&&(EventSystem.current==null||!EventSystem.current.IsPointerOverGameObject()))
            {
                var plane=new Plane(Vector3.up,new Vector3(0,elevation,0));
                if(plane.Raycast(camera.ScreenPointToRay(pointer),out float distance)){var point=camera.ScreenPointToRay(pointer).GetPoint(distance);focus=new Vector4(Mathf.Round(point.x/MinorSpacing)*MinorSpacing,Mathf.Round(point.z/MinorSpacing)*MinorSpacing,0,1);}
            }
        }
        material.SetVector("_Focus",focus);
    }
    public void RebuildGrid()
    {
        Cache();if(gridRoot==null){gridRoot=new GameObject("BB_EditModeGrid");gridRoot.layer=2;gridRoot.AddComponent<MeshFilter>();gridRoot.AddComponent<MeshRenderer>();}
        var parent=editableFloorRenderer!=null?editableFloorRenderer.transform:transform;gridRoot.transform.SetParent(parent,false);
        gridRoot.transform.localPosition=Vector3.zero;gridRoot.transform.localRotation=Quaternion.identity;gridRoot.transform.localScale=Vector3.one;
        var bounds=editableFloorMeshFilter!=null&&editableFloorMeshFilter.sharedMesh!=null?editableFloorMeshFilter.sharedMesh.bounds:editableFloorRenderer!=null?editableFloorRenderer.localBounds:new Bounds(Vector3.zero,new Vector3(20,.1f,20));
        float scale=Mathf.Max(.0001f,Mathf.Abs(parent.lossyScale.y));float y=bounds.max.y+.028f/scale;
        Release(mesh);mesh=new Mesh{name="BB_ConstructionGuide_Plane",vertices=new[]{new Vector3(bounds.min.x,y,bounds.min.z),new Vector3(bounds.min.x,y,bounds.max.z),new Vector3(bounds.max.x,y,bounds.max.z),new Vector3(bounds.max.x,y,bounds.min.z)},triangles=new[]{0,1,2,0,2,3}};mesh.RecalculateBounds();gridRoot.GetComponent<MeshFilter>().sharedMesh=mesh;
        if(material==null){var shader=Resources.Load<Shader>("BistroBuilder/Construction/ConstructionGrid");if(shader!=null)material=new Material(shader){name="BB_ConstructionGuide",hideFlags=HideFlags.DontSave};}
        var renderer=gridRoot.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        elevation=gridRoot.transform.TransformPoint(new Vector3(0,y,0)).y;
        var world=renderer.bounds;majorLineCount=Mathf.FloorToInt(world.size.x)+Mathf.FloorToInt(world.size.z)+2;minorLineCount=Mathf.FloorToInt(world.size.x/MinorSpacing)+Mathf.FloorToInt(world.size.z/MinorSpacing)+2-majorLineCount;
        gridRoot.SetActive(isActiveAndEnabled&&ConstructionActive&&HasAnalyticGuide);
    }
    static void Release(Object value){if(value==null)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
}
