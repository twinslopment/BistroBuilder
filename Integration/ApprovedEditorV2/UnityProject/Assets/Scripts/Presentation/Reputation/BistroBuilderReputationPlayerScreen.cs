using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 8F — Panel jugable consultivo de reputación, satisfacción y reseñas.
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Bistro Builder/Reputation/Reputation Player Screen")]
public sealed class BistroBuilderReputationPlayerScreen : MonoBehaviour
{
    [SerializeField] private BistroBuilderReputationPlayerFacade facade;
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private TMP_Text globalScoreText;
    [SerializeField] private TMP_Text satisfactionText;
    [SerializeField] private TMP_Text demandText;
    [SerializeField] private TMP_Text serviceAspectText;
    [SerializeField] private TMP_Text waitingAspectText;
    [SerializeField] private TMP_Text foodAspectText;
    [SerializeField] private TMP_Text valueAspectText;
    [SerializeField] private TMP_Text ambienceAspectText;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private TMP_Text habitualText;
    [SerializeField] private TMP_Text discoveryText;
    [SerializeField] private TMP_Text reviewsText;
    [SerializeField] private TMP_Text feedbackText;

    BistroBuilderReputacionView approvedView;
    public bool IsVisible => approvedView != null && approvedView.IsOpen;
    void Awake() { CacheDependencies(); if (panelRoot != null) panelRoot.SetActive(false); }
    void OnDisable() { if (approvedView != null) approvedView.Close(); }
    public bool ValidateConfiguration(out string error) { CacheDependencies(); if (facade == null) { error = "Falta la fachada de Reputación."; return false; } return facade.ValidateConfiguration(out error); }
    public void Show()
    {
        CacheDependencies(); if (panelRoot != null) panelRoot.SetActive(false);
        if (approvedView == null)
        {
            var canvas = panelRoot != null ? panelRoot.GetComponentInParent<Canvas>().rootCanvas : GetComponentInParent<Canvas>().rootCanvas;
            var rect = new GameObject("Reputación aprobado", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            approvedView = rect.gameObject.AddComponent<BistroBuilderReputacionView>();
            approvedView.Configure(facade, Hide);
        }
        approvedView.Open();
    }
    public void Hide() { if (approvedView != null) approvedView.Close(); if (panelRoot != null) panelRoot.SetActive(false); }
    public void Refresh() { if (approvedView != null) approvedView.Invalidate(); }
    void CacheDependencies() { if (facade == null) TryGetComponent(out facade); }
#if UNITY_EDITOR
    void Reset() => CacheDependencies();
    void OnValidate() => CacheDependencies();
#endif
}
