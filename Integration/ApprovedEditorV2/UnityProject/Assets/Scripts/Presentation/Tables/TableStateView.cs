using UnityEngine;

/// <summary>Optional diagnostic state colours; normal presentation keeps authored finishes.</summary>
public sealed class TableStateView : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private RestaurantTable restaurantTable;
    [SerializeField] private Renderer tableRenderer;
    [Header("Diagnóstico visual (desactivado en la vista normal)")]
    [SerializeField] private bool showDiagnosticStateColors;
    [SerializeField] private Color freeColor = Color.green;
    [SerializeField] private Color waitingForWaiterColor = Color.yellow;
    [SerializeField] private Color takingOrderColor = new Color(1f, .5f, 0f);
    [SerializeField] private Color waitingForFoodColor = Color.red;
    [SerializeField] private Color eatingColor = Color.cyan;
    [SerializeField] private Color waitingForBillColor = Color.magenta;
    [SerializeField] private Color payingColor = new Color(.6f, .2f, .8f);
    [SerializeField] private Color dirtyColor = Color.gray;
    private Material diagnosticMaterial;
    private Material originalMaterial;

    public bool ShowDiagnosticStateColors
    {
        get => showDiagnosticStateColors;
        set
        {
            showDiagnosticStateColors = value;
            if (!value) RestoreDiagnosticMaterial();
            else if (isActiveAndEnabled && restaurantTable != null) UpdateVisualState(restaurantTable.CurrentState);
        }
    }

    private void OnEnable()
    {
        if (restaurantTable == null) restaurantTable = GetComponent<RestaurantTable>();
        if (tableRenderer == null) tableRenderer = GetComponent<Renderer>();
        if (restaurantTable == null || tableRenderer == null)
        {
            Debug.LogError("TableStateView necesita RestaurantTable y Renderer.", this);
            enabled = false;
            return;
        }
        restaurantTable.StateChanged += HandleStateChanged;
        UpdateVisualState(restaurantTable.CurrentState);
    }
    private void OnDisable()
    {
        if (restaurantTable != null) restaurantTable.StateChanged -= HandleStateChanged;
        RestoreDiagnosticMaterial();
    }
    private void OnDestroy() => RestoreDiagnosticMaterial();
    private void HandleStateChanged(RestaurantTable table, TableState state) => UpdateVisualState(state);
    private void UpdateVisualState(TableState state)
    {
        if (!showDiagnosticStateColors)
        {
            RestoreDiagnosticMaterial();
            return;
        }
        if (tableRenderer == null || tableRenderer.sharedMaterial == null) return;
        if (diagnosticMaterial == null)
        {
            originalMaterial = tableRenderer.sharedMaterial;
            diagnosticMaterial = new Material(originalMaterial) {
                name = originalMaterial.name + " (diagnóstico temporal)",
                hideFlags = HideFlags.HideAndDontSave
            };
            tableRenderer.sharedMaterial = diagnosticMaterial;
        }
        // An explicit appearance change takes priority over an active diagnostic.
        if (tableRenderer.sharedMaterial != diagnosticMaterial)
        {
            showDiagnosticStateColors = false;
            RestoreDiagnosticMaterial();
            return;
        }
        var color = state switch {
            TableState.Free => freeColor, TableState.WaitingForWaiter => waitingForWaiterColor,
            TableState.TakingOrder => takingOrderColor, TableState.WaitingForFood => waitingForFoodColor,
            TableState.Eating => eatingColor, TableState.WaitingForBill => waitingForBillColor,
            TableState.Paying => payingColor, TableState.Dirty => dirtyColor, _ => Color.white
        };
        // Never own or clear a shared MaterialPropertyBlock: selection and other
        // presentation overrides remain intact, including changes during diagnostics.
        if (diagnosticMaterial.HasProperty("_BaseColor")) diagnosticMaterial.SetColor("_BaseColor", color);
        else if (diagnosticMaterial.HasProperty("_Color")) diagnosticMaterial.SetColor("_Color", color);
    }
    private void RestoreDiagnosticMaterial()
    {
        if (diagnosticMaterial == null) return;
        if (tableRenderer != null && tableRenderer.sharedMaterial == diagnosticMaterial)
            tableRenderer.sharedMaterial = originalMaterial;
        if (Application.isPlaying) Destroy(diagnosticMaterial); else DestroyImmediate(diagnosticMaterial);
        diagnosticMaterial = null;
        originalMaterial = null;
    }
}
