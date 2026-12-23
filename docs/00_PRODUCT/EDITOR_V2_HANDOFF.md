# Editor V2 — estado de la 0.28.60 y colaboración

## Punto de partida

La **0.28.60** es la versión jugable de referencia para Codex y Claude. Sus fuentes están en el commit [`e3a69edd`](https://github.com/twinslopment/BistroBuilder/commit/e3a69edd13d70f7375b4d334ed9290bcec45026b). La rama compartida de integración es [`integration/editor-v2-approved`](https://github.com/twinslopment/BistroBuilder/tree/integration/editor-v2-approved). El commit identifica la versión reproducible aunque la rama avance.

- Proyecto que se abre en Unity 6000.3.19f1 → `Integration/ApprovedEditorV2/UnityProject`. En una copia nueva, ejecutar `git lfs install` y `git lfs pull` antes de abrirlo.
- Para compilar desde la raíz, ejecutar `./Tools/UIVisualMigration/BuildApprovedPreview.ps1` en PowerShell. Para probar el arranque habitual, abrir `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` después de compilar.
- El número de versión vive en `Tools/UIVisualMigration/ApprovedVersion.txt`. El arranque aprobado usa `Assets/UIReviewSnapshot/Prototype_Restaurant.unity`. La escena de trabajo del mismo nombre se conserva por separado.

Las reglas de la integración y las autoridades del juego están en las [instrucciones de la rama](../../AGENTS.md) y la [documentación del proyecto Unity](../../Integration/ApprovedEditorV2/UnityProject/docs/README.md).

## Qué incluye la versión

| Área | Estado en la 0.28.60 |
| --- | --- |
| Inicio y reforma | El flujo aprobado arranca en Ivory y llega al Editor V2. Descartar reforma restaura el estado anterior. **Validar y continuar** muestra el motivo del bloqueo cuando falta equipamiento. |
| Construcción | Los tabiques y las habitaciones se unen al perímetro mediante una curva en la malla. El revestimiento y el zócalo siguen el encuentro estructural. Las comprobaciones de colocación rechazan el equipamiento que invade un muro. |
| Cocina y menú | Mesa de trabajo, fregadero, nevera y cubo forman el mínimo de cocina. El menú filtra platos según el equipo instalado. El catálogo incluye el fogón y exige que la freidora se coloque sobre una mesa de trabajo de Cocina. Las reglas de montaje vinculan a paredes libres los equipos que necesitan ese apoyo. |
| Imagen en juego | Las texturas de superficies usan mipmaps y ajustes de compresión. La cámara aplica MSAA 2× en tiempo real. El escalado adaptativo ajusta el render 3D y la interfaz conserva la resolución de salida. |

Se verificó el arranque con el lanzador habitual y se pasaron 80 comprobaciones de Cocina y 29 de Uniones desde Ivory. Incluyeron colocación, validación, descarte, guardado y carga. En Intel Iris Xe a 1600 × 900, el zoom de prueba pasó de 21,8 a 31,0 FPS a escala 3D nativa y de 27,3 a 31,0 FPS con escalado adaptativo. Los informes locales están en `output/EditorV2Aprobada/0.28.60/` y la comparación de FPS en `output/CalidadGrafica/AAEnJuego/0.28.60/`.

## Cómo trabajan Codex y Claude

1. Acordar qué resuelve cada tarea y qué sistemas toca. Partir del último commit compartido para trabajo nuevo. Si una tarea continúa, retomar su rama y su copia de trabajo.
2. Usar una rama por tarea, con el prefijo `codex/` o `claude/`, y un `git worktree` o un clon distinto para cada trabajo en paralelo. Confirmar carpeta, rama y `git status` antes de abrir Unity o editar. Los cambios locales encontrados en la otra copia pertenecen a quien trabaja allí.
3. Coordinar el orden antes de tocar los mismos prefabs, escenas, registros de catálogo, ajustes o sistemas. Quien retome un cambio del otro parte del commit compartido y mantiene los GUID y referencias de Unity al resolver conflictos.
4. Al traspasar una tarea, compartir rama, commit base, commit de entrega, qué se cambió, qué pruebas se ejecutaron y qué sigue pendiente. Quien integre revisa el diff contra `integration/editor-v2-approved` y repite las pruebas afectadas. En cambios jugables, incluir el arranque desde el lanzador habitual.

En este equipo ya existe una copia de trabajo para `claude/retopo-ml-0.28.60`. `git worktree list` muestra su ruta y la de cada copia activa.
