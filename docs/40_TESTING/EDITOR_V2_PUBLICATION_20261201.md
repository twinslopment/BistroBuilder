# Editor V2 — separación y publicación — 01/12/2026

## Alcance autorizado

Separar la integración aprobada del checkout `feature/dish-images-catalog`,
conservarla íntegra en una carpeta y rama propias y publicar las fuentes actuales
en `twinslopment/BistroBuilder`. Sin merge a MASTER y sin eliminar los cambios
locales del usuario.

## Captura de fuentes

La copia dedicada está en `C:/Users/mruperez/ProyectoBB/BB_EditorV2`, rama
`integration/editor-v2-approved`. El proyecto Unity continúa en
`Integration/ApprovedEditorV2/UnityProject`; no hay un segundo Assets de juego
antiguo en la raíz de esta rama. Se conservan 8.704 archivos de la integración
actual, con sus metadatos, paquetes y ajustes. El manifiesto de procedencia es
`Tools/EditorV2/SourceSnapshot.json`.

Los nueve recursos de más de 25 MiB, 774.307.820 bytes, usan Git LFS. Los nueve
objetos terminaron de subirse correctamente antes de publicar la referencia Git.
`* -text` conserva los bytes exactos y evita que autocrlf altere el hash de la
escena aprobada al recuperar el proyecto en Windows.

No se incluyen Library, Temp, Logs, UserSettings, ejecutables, capturas de trabajo
ni respaldos de mallas. Esta exclusión se aplica a la raíz del proyecto: las
carpetas de código `Assets/Editor/BistroBuilder/Build` y la biblioteca de acabados
`Assets/Data/FurnitureFinishes/Library` sí se conservan.

## Incidencia conservada

El primer filtro de copia aplicó los nombres de caché también dentro de Assets.
La primera compilación falló con CS0103 por `BistroBuilderPlaytestBuild` ausente.
Se corrigió el filtro y se incorporaron 67 archivos originales adicionales, sin
editar su contenido. El intento fallido se conserva como
`rejected-copy-filter-build.log`. No se cuenta ese intento como PASS.

## Resultado verificado

- Build Windows desde la carpeta independiente: **0 errores, 1 aviso**.
- Contratos de sistemas ejecutados en esta copia: **865 PASS, 0 fallos**; climatología: **10 PASS, 0 fallos**.
- Recorrido nativo desde el menú Ivory: **27 comprobaciones PASS**, sin Error/Exception/Assert registrado por el verificador.
- Las tres opciones de inicio están presentes. Choice2 y Crear restaurante se pulsan por raycast real; no se fuerza el estado de apertura ni se oculta Ivory.
- Se captura la entrada al Editor V2 a 1280 × 720 y 1920 × 1080 y se comprueba la vuelta al juego y la climatología del barrio.
- El HEAD, índice y 63 archivos modificados previos del checkout `dish-images` conservan sus huellas.

La revisión manual mediante Computer Use se detuvo con Escape; no se atribuye a ella un resultado visual. La evidencia citada es el recorrido automatizado nativo. No se repiten ni se atribuyen aquí los totales históricos de otros informes.

El constructor existente regenera el prefab del barrio para el Player y cambia su nombre de producto aislado. Se archivan las huellas generadas y se restauran los dos archivos de autoría con sus bytes originales después de compilar. El wrapper nuevo realiza esta conservación también en futuras builds, incluso ante error. No se cambia código del juego ni la escena editable.

## Fuentes y publicación

Se conserva el código, los recursos y los GUID de la instantánea completa. El script `Tools/EditorV2/VerifySnapshot.py` verifica sus 8.704 entradas después de restaurar los archivos de autoría. La evidencia está en `evidence/editor-v2-publication-20261201`.

Publicación confirmada: `origin/integration/editor-v2-approved`, captura `76105d79feefa8d6dbf877938657439925346dbb`. La referencia remota coincidió con ese commit tras el push; los nueve objetos LFS ya estaban subidos. El cierre documental posterior conserva las mismas fuentes de Unity. No se modifica MASTER ni se añaden commits de Editor V2 a `feature/dish-images-catalog`. Véase `evidence/editor-v2-publication-20261201/publication.json`.

![Inicio Ivory en la copia independiente](evidence/editor-v2-publication-20261201/inicio-1920.png)

![Editor V2 desde el inicio real](evidence/editor-v2-publication-20261201/restaurante-editor-1920.png)
