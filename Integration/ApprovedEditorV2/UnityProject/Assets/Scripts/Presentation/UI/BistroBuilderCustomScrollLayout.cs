using UnityEngine;
using UnityEngine.UI;

/// <summary>Explicit presentation ownership for a bounded, authored scroll
/// layout. Generic HUD normalization must not convert this layout into a grid.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ScrollRect))]
public sealed class BistroBuilderCustomScrollLayout : MonoBehaviour { }
