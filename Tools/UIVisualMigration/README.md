# Compilación de la rama aprobada

La entrada vigente es `BuildApprovedPreview.ps1`. Compila directamente la copia
de `Integration/ApprovedEditorV2/UnityProject`, sin importar otra vez la base
externa ni el Assets de dish-images. Conserva el prefab de autoría y ProjectSettings.

```powershell
./Tools/UIVisualMigration/BuildApprovedPreview.ps1 -NeighborhoodQa
```

Para publicar la versión que abre el acceso principal, ejecutar
`./Tools/UIVisualMigration/BuildApprovedPreview.ps1` sin opciones de perfil.
`ApprovedVersion.txt` fija la versión. La compilación pasa por Ivory y verifica
cocina y uniones antes de publicar `Builds/BistroBuilder_EditorV2_<versión>`.
Los informes quedan en `output/EditorV2Aprobada/<versión>`. Abrir mediante
`ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd`.

El perfil `-NeighborhoodQa` genera `Builds/BistroBuilder_EditorV2_Efectos_20261201`
para su prueba de barrio.
`-EditorEffectsQa` verifica K2, el selector, la previsualización al colocar y K5. `-VerifyOnly` comprueba la estructura y
el SHA aprobado sin abrir Unity. `-UnityPath` selecciona Unity 6000.3.19f1.

`BuildApprovedPreview.Legacy.ps1` y los scripts Stage conservan la historia de la
migración anterior. No son la entrada de compilación de esta rama. El proyecto
ya contiene los recursos, insumos de geometría, escenas y presentación integrados.

La compilación usa también el runtime Python del editor de recursos instalado
en este equipo, como hace el constructor Unity existente. Para abrir/editar el
proyecto y ejecutar Play no se necesita el checkout antiguo.
