using UnityEngine;
public static class BistroBuilderV4Layout {
 public static float HeaderInset(RectTransform panel) {
  var canvas=panel.GetComponentInParent<Canvas>()?.rootCanvas;
  var shell=Object.FindFirstObjectByType<BistroBuilderUiShell>();
  return shell!=null?shell.ContentTopInset(canvas):120f;
 }
}
