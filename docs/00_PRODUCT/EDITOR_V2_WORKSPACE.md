# Editor V2 — memoria de organización — 01/12/2026

## Decisión del usuario

El usuario autoriza separar el trabajo de Editor V2 de `dish-images`, conservarlo
en una carpeta y rama propias y subir esta versión a GitHub. Se mantiene el mismo
repositorio `twinslopment/BistroBuilder`, porque editor y juego comparten las
autoridades y los datos. No se convierte el editor en otra aplicación ni se
integra esta rama en MASTER.

## Ubicación vigente

- Rama: `integration/editor-v2-approved`.
- Carpeta local: `C:/Users/mruperez/ProyectoBB/BB_EditorV2`.
- Proyecto de Unity: `Integration/ApprovedEditorV2/UnityProject` dentro de esa carpeta.
- Entrada de compilación: `Tools/UIVisualMigration/BuildApprovedPreview.ps1`.
- Entrada de juego: `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` después de compilar.

`feature/dish-images-catalog` queda destinada al catálogo y fotografías de platos.
Su HEAD, índice y modificaciones locales previas se conservan. No se borran sus
archivos antiguos ni los cambios aún sin commit del usuario. La copia de
`Integration/ApprovedEditorV2` que queda en el checkout anterior es un respaldo,
no el destino de nuevos cambios de Editor V2.

## Procedencia y contenido

Se captura la integración completa aprobada que estaba sin commit en
`C:/Users/mruperez/ProyectoBB/BistroBuilder/Integration/ApprovedEditorV2/UnityProject`.
La línea histórica de la nueva rama parte de
`e7d9c3fd066633658253e56099f07d0ede63fce0`; los bytes del proyecto proceden del
estado de trabajo aprobado actual, no solo de ese commit antiguo.

Se conservan Assets, metadatos, paquetes, ProjectSettings, documentación y
herramientas del proyecto. La captura incluye los cambios posteriores a K2:
inicio Ivory, presentación aprobada, gestión, catálogo, materiales, barrio y
climatología. `Tools/EditorV2/SourceSnapshot.json` registra cada archivo copiado,
su tamaño y SHA-256. Los recursos grandes se publican con Git LFS. Se excluyen
las cachés de Unity, capturas temporales, respaldos locales y ejecutables.

La escena de trabajo y `Assets/UIReviewSnapshot/Prototype_Restaurant.unity`
se guardan por separado. La instantánea aprobada de revisión conserva SHA-256
`6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4`.
El constructor normal conserva el perfil y versión existentes
`0.28.23-tilos-clima.20261130`.

El script de compilación de esta rama usa el proyecto ya integrado; no vuelve a
copiar desde la fuente externa original ni del Assets antiguo. El script anterior
queda identificado como `BuildApprovedPreview.Legacy.ps1`, únicamente histórico.

## Registro de avance

1. Comprobados rama, destino libre, instrucciones vigentes, recursos y estado original.
2. Guardadas huellas del HEAD, índice y archivos modificados del checkout de fotografías.
3. Creada la rama y carpeta independientes, sin cambiar la rama del checkout anterior.
4. Copiada la integración completa (8.704 archivos); nueve recursos grandes subidos a Git LFS.
5. Corregido el filtro de copia tras un primer fallo de compilación; recuperados 67 archivos originales de carpetas Build/Library internas. C# compila correctamente.
6. Build verificada: 0 errores, 1 aviso; 865 contratos de sistemas, 10 de clima y 27 comprobaciones nativas desde Ivory correctos.
7. Conservados el prefab editable y ProjectSettings tras la generación del Player. El wrapper protege esas dos fuentes en futuras builds.
8. Preparado el commit; la confirmación de publicación se registra tras verificar la referencia remota.

La publicación y las verificaciones ejecutadas se detallan en
`docs/40_TESTING/EDITOR_V2_PUBLICATION_20261201.md`. Los PASS anteriores siguen
siendo históricos; no se atribuyen automáticamente a esta nueva copia.
