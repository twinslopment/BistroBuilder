# Bistro Builder — integración aprobada del Editor V2

## Ubicación y rama

- Rama de trabajo: `integration/editor-v2-approved`.
- Proyecto Unity completo y vigente: `Integration/ApprovedEditorV2/UnityProject`.
- Carpeta local dedicada: `C:/Users/mruperez/ProyectoBB/BB_EditorV2`.
- Compilación: `Tools/UIVisualMigration/BuildApprovedPreview.ps1`.
- Memoria de organización y publicación: `docs/00_PRODUCT/EDITOR_V2_WORKSPACE.md`.
- Estado de la 0.28.60 y traspaso entre Codex y Claude → [guía compartida](docs/00_PRODUCT/EDITOR_V2_HANDOFF.md).

Esta rama contiene el estado completo aprobado, incluidos los archivos que antes
no tenían commit. No sustituirlo por el `Assets` antiguo de otro checkout ni por
una escena del mismo nombre. La escena de trabajo y la instantánea de revisión
son distintas y se conservan ambas.

`feature/dish-images-catalog` se reserva para fotografías y catálogo de platos.
Los cambios nuevos del Editor V2 se hacen aquí. La copia anterior se conserva
como respaldo; no volver a tomarla automáticamente como fuente vigente.

## Trabajo y validación

Leer las instrucciones y documentación canónica del proyecto Unity antes de
cambiar código. Mantener las autoridades existentes, GUID y referencias entre
escena, prefabs, recursos, inicio Ivory, editor y juego. Trabajar sin agentes
auxiliares salvo nueva petición explícita del usuario.

Comprobar el arranque normal desde Ivory además de las rutas de prueba. Un
lanzador K2 que omite el inicio no acredita el arranque del juego. No confundir
compilación correcta con aprobación visual o con cierre global del Editor V2.

Git LFS conserva los recursos grandes; ejecutar `git lfs install` y `git lfs pull`
al preparar otra copia. No subir Library, Temp, Logs, guardados ni ejecutables al
historial de fuentes. No hacer merge a MASTER sin petición explícita.
