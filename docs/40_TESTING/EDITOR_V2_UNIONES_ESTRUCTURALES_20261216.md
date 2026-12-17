# Unión estructural al perímetro — aceptación del 16/12/2026

El creador aprobó la transición curva tras comparar el zoom del tabique con
el de la unión anterior. El encuentro se comprueba en el muro desnudo. El
mismo contorno lleva el revestimiento y el zócalo elegidos en el taller.

## Build aprobada

- Windows `0.28.44-editor-v2-uniones.20261216` en `Builds/BistroBuilder_EditorV2_UnionesEstructurales_20261216`.
- Compilación con cero errores y doce avisos.
- Escena `Assets/UIReviewSnapshot/Prototype_Restaurant.unity` con SHA-256 `6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4`.
- El lanzador habitual abre el ejecutable por el inicio Ivory.
- Reproducción desde la raíz con `Tools/UIVisualMigration/BuildApprovedPreview.ps1 -PerimeterJoinsQa`.

## Pruebas

La prueba de geometría cubre encuentros perpendiculares, oblicuos y
aberturas cercanas. Pasaron 325 comprobaciones del Taller D. El recorrido
del ejecutable pasó 26 comprobaciones y capturó 10 imágenes. Partió de
Ivory, creó un tabique y una habitación con ratón, comprobó el contorno
estructural en el borrador y verificó Deshacer, Rehacer, Aplicar y SaveGame.
También reaplicó los acabados originales después de inspeccionar cal y grafito.
La recarga restauró las tres uniones y sus acabados.

## Evidencias

- [Zoom de la malla desnuda](evidence/editor-v2-uniones-estructurales-20261216/zoom-estructura-sin-acabados.png)
- [Zoom con salvia y roble](evidence/editor-v2-uniones-estructurales-20261216/zoom-revestimiento-y-zocalo.png)
- [Zoom con cal y grafito](evidence/editor-v2-uniones-estructurales-20261216/zoom-cal-y-grafito.png)
- [Informe de arranque y recorrido](evidence/editor-v2-uniones-estructurales-20261216/startup-report.json)
- [Informe de compilación](evidence/editor-v2-uniones-estructurales-20261216/build-report.json)

En la repetición del recorrido con el perfil vigente, usa una ruta de salida
corta para SaveGame en Windows, como `output/UnionesQA`. La prueba con una
ruta más larga llegó a los zooms y falló al escribir las secciones temporales
del guardado. La repetición en la ruta corta completó el guardado y la carga.

- [Informe de la repetición con el ejecutable del lanzador](evidence/editor-v2-uniones-estructurales-20261216/startup-integration-report.json)
