# Compilación de la rama aprobada — 01/12/2026

La entrada vigente es `BuildApprovedPreview.ps1`. Compila directamente la copia
de `Integration/ApprovedEditorV2/UnityProject`, sin importar otra vez la base
externa ni el Assets de dish-images. Conserva el prefab de autoría y ProjectSettings.

```powershell
./Tools/UIVisualMigration/BuildApprovedPreview.ps1 -NeighborhoodQa
```

Se genera `Builds/BistroBuilder_EditorV2_Efectos_20261201`. `-RunQa` ofrece el recorrido
general y `-NeighborhoodQa` el recorrido utilizado en esta publicación. Ambos
parten de Ivory por sus controles reales.
`-EditorEffectsQa` verifica K2, el selector, la previsualización al colocar y K5. `-VerifyOnly` comprueba la estructura y
el SHA aprobado sin abrir Unity. `-UnityPath` selecciona Unity 6000.3.19f1.

`BuildApprovedPreview.Legacy.ps1` y los scripts Stage conservan la historia de la
migración anterior. No son la entrada de compilación de esta rama. El proyecto
ya contiene los recursos, insumos de geometría, escenas y presentación integrados.

La compilación usa también el runtime Python del editor de recursos instalado
en este equipo, como hace el constructor Unity existente. Para abrir/editar el
proyecto y ejecutar Play no se necesita el checkout antiguo.
