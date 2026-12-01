using UnityEngine;

namespace BistroBuilder.FurnitureFinishes
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Bistro Builder/Furniture Finishes/Runtime Binding")]
    public sealed class FurnitureFinishRuntimeBinding : MonoBehaviour
    {
        public static event System.Action<GameObject> ConfigurationChanged;
        [SerializeField] private FurnitureFinishPublishedSet publishedSet;
        [SerializeField] private string variantId = string.Empty;
        [SerializeField] private bool applyOnAwake = true;
        [SerializeField] private FurnitureFinishProfile configurationProfile;
        [SerializeField] private FurnitureFinishConfiguration configuration;
        public FurnitureFinishProfile ConfigurationProfile => configurationProfile;
        public FurnitureFinishConfiguration CaptureConfiguration() => configuration != null
            ? configuration.Clone() : FurnitureFinishConfiguration.Default(configurationProfile);
        public bool ApplyConfiguration(FurnitureFinishProfile profile, FurnitureFinishConfiguration state, out string error)
        {
            if (state == null) { error = "Falta la configuración de acabado."; return false; }
            if (!state.TryApply(gameObject, profile, out error)) return false;
            configurationProfile = profile; configuration = state.Clone(); variantId = state.variantId;
            ConfigurationChanged?.Invoke(gameObject);
            return true;
        }

        public FurnitureFinishPublishedSet PublishedSet => publishedSet;
        public string VariantId => variantId;
        public bool ApplyOnAwake => applyOnAwake;

        private void Awake()
        {
            if (applyOnAwake)
                ApplyCurrent();
        }

        public bool ApplyCurrent()
        {
            if (configurationProfile != null)
                return ApplyConfiguration(configurationProfile, configuration ?? FurnitureFinishConfiguration.Default(configurationProfile), out _);
            return FurnitureFinishRuntimeApplicator.Apply(
                gameObject,
                publishedSet,
                variantId);
        }

        public bool ApplyVariant(string newVariantId)
        {
            if (configurationProfile != null)
                return ApplyConfiguration(configurationProfile, new FurnitureFinishConfiguration { variantId = newVariantId }, out _);
            if (publishedSet == null)
                return false;

            if (!string.IsNullOrWhiteSpace(newVariantId)
                && !publishedSet.TryGetVariant(newVariantId, out _))
                return false;

            variantId = newVariantId ?? string.Empty;
            return ApplyCurrent();
        }

#if UNITY_EDITOR
        public void EditorConfigureProfile(FurnitureFinishProfile profile)
        { configurationProfile = profile; configuration = FurnitureFinishConfiguration.Default(profile); variantId = configuration.variantId; }
        public void EditorConfigure(
            FurnitureFinishPublishedSet set,
            string selectedVariantId,
            bool shouldApplyOnAwake)
        {
            publishedSet = set;
            variantId = selectedVariantId ?? string.Empty;
            applyOnAwake = shouldApplyOnAwake;
        }
#endif
    }
}
