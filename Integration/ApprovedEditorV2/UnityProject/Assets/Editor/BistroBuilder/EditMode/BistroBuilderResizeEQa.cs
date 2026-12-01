using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class BistroBuilderResizeEQa
{
    private const string Key = "BB.ResizeE.QA";
    static BistroBuilderResizeEQa() { EditorApplication.playModeStateChanged += OnState; }
    public static void Run()
    {
        SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".Passed", false);
        EditorSceneManager.OpenScene("Assets/Scenes/Prototype_Restaurant.unity");
        EditorApplication.EnterPlaymode();
    }
    private static void OnState(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode) new GameObject("__ResizeE_QA").AddComponent<BistroBuilderResizeEQaDriver>();
        if (state == PlayModeStateChange.EnteredEditMode)
        { SessionState.SetBool(Key, false); EditorApplication.Exit(SessionState.GetBool(Key + ".Passed", false) ? 0 : 1); }
    }
}
