# Editor V2 — memoria de organización — 01/12/2026

La [guía de traspaso de la 0.28.60](EDITOR_V2_HANDOFF.md) recoge la versión jugable de referencia y el flujo de trabajo entre Codex y Claude. Los apartados fechados de esta memoria registran las entregas anteriores.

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
- Versión vigente: `Tools/UIVisualMigration/ApprovedVersion.txt`, compartido por el constructor y el lanzador.

Ejecutar `BuildApprovedPreview.ps1` desde la raíz para publicar la versión
vigente. El constructor verifica Ivory, la cocina y las uniones estructurales
antes de hacer visible el ejecutable al lanzador. Los perfiles de prueba
explícitos siguen generando compilaciones independientes.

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
En la separación inicial, el constructor conservaba el perfil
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
8. Publicadas las fuentes y verificada la referencia remota: `76105d79feefa8d6dbf877938657439925346dbb`. Los nueve objetos LFS también están subidos.
9. Actualizados las instrucciones y el lanzador del checkout anterior para dirigir el trabajo a la carpeta nueva. El cierre documental posterior no cambia las fuentes de Unity.

La publicación y las verificaciones ejecutadas se detallan en
`docs/40_TESTING/EDITOR_V2_PUBLICATION_20261201.md`. Los PASS anteriores siguen
siendo históricos; no se atribuyen automáticamente a esta nueva copia.


## Publicación confirmada

[Rama vigente en GitHub](https://github.com/twinslopment/BistroBuilder/tree/integration/editor-v2-approved). Commit de la captura completa: `76105d79feefa8d6dbf877938657439925346dbb`. El registro `../40_TESTING/evidence/editor-v2-publication-20261201/publication.json` conserva la comprobación de la referencia remota.


## Arranque normal y efectos de Edición — 01/12/2026

El lanzador local abre `Builds/BistroBuilder_EditorV2_Efectos_20261201/BistroBuilder.exe`.
Desde Ivory, entra en **Modo Edición → Construir** para trazar una pared o
habitación con K2 breve. El selector se abre con **Efectos**. El recorrido
`BuildApprovedPreview.ps1 -EditorEffectsQa` parte de las opciones reales de
Ivory y genera capturas en `output/EditorV2Efectos`. La build de Windows
compiló con 0 errores y 12 avisos. El recorrido pasó
24 comprobaciones, incluida la vista de colocación y la silueta K5.

## Suelos y paredes del bistró — 08/12/2026

El lanzador local abre la build BistroBuilder_EditorV2_Superficies_20261208. En **Modo Edición → Superficies**, los acabados del salón incorporan cinco suelos y seis revestimientos. Se seleccionan por separado y se aplican al local o a la estancia a través del Taller D existente. Los revestimientos nuevos conservan la altura de sus franjas al pasar por huecos.

El recorrido de compilación y prueba es BuildApprovedPreview.ps1 -SurfaceFinishesQa. Parte de Ivory y comprueba la previsualización, el historial, el coste, la aplicación y SaveGame. Las capturas y el informe están en output/EditorV2Superficies.

## Reflejos del local — 08/12/2026

El lanzador local abre la build BistroBuilder_EditorV2_Iluminacion_20261208. El mapa HDR de reflejos del Barrio de los Tilos suaviza el pico que quemaba el suelo y las mesas del local. El recorrido desde Ivory comprueba el mapa de reflejos y la luz direccional activa.

BuildApprovedPreview.ps1 -SurfaceFinishesQa genera la build y las capturas del recorrido en output/EditorV2Iluminacion.

## Ivory nocturno — 09/12/2026

El lanzador local abre la build BistroBuilder_EditorV2_Ivory_20261209. El recorrido BuildApprovedPreview.ps1 -IvoryQa comprueba el arranque, el menú principal, las tres opciones y la entrada al Editor V2. La build tiene 0 errores y 12 avisos. Capturas e informe en output/EditorV2Ivory.

## Barra inferior marfil — 10/12/2026

El lanzador abre la build BistroBuilder_EditorV2_BarraMarfil_20261210. La barra inferior del Editor V2
agrupa los modos, las acciones sobre la selección y las ayudas de vista. La base
marfil se difumina sobre la escena y el hover resalta los mandos disponibles.
La cabecera grafito mantiene el compás y los tres iconos de Taller de diseño.

El recorrido BuildApprovedPreview.ps1 -IvoryFooterQa parte de Ivory, prueba el
hover de los once botones y captura el editor a 1280×720 y 1920×1080.
El informe y las imágenes están en output/EditorV2BarraMarfil.

## Fichas del catálogo — 10/12/2026

El lanzador abre BistroBuilder_EditorV2_FichasCatalogo_20261210. Las categorías se presentan como fichas con
movimiento al pasar el ratón y una animación de encaje al seleccionar. Muebles
auxiliares agrupa Barras y mostradores y Almacenamiento.

BuildApprovedPreview.ps1 -CatalogTicketsQa comprueba el arranque Ivory,
la selección de fichas, ambos filtros de Muebles auxiliares y la categoría
Baño. Las capturas y el informe están en output/EditorV2FichasCatalogo.

## Scroll del catálogo — 10/12/2026

El lanzador abre BistroBuilder_EditorV2_ScrollCatalogo_20261210. Galería Viva desplaza
verticalmente la cuadrícula virtualizada. Cuando hay desbordamiento, el tirador
de latón y el contador siguen la posición. Se difuminan los bordes que tienen más
contenido detrás. Las flechas de la ficha destacada recorren sus artículos.

BuildApprovedPreview.ps1 -CatalogScrollQa parte de Ivory y prueba la rueda
y el arrastre en Sillas a 1280×720 y 1920×1080, el cambio de categoría y el caso
sin desbordamiento. Evidencias en output/EditorV2ScrollCatalogo.

## Estaciones de gestión en Modo Normal — 11/12/2026

El lanzador abre BistroBuilder_EstacionesGestion_20261211. La barra inferior reúne
Caja y Satisfacción en la estación izquierda, y Clima, Reloj y Velocidad en la derecha.
Firma editorial muestra el nombre guardado del restaurante y su acción de servicio.
Caja, clima, satisfacción, servicio y reloj leen los datos reales de la partida.
La cabecera original de Modo Normal conserva su presentación y navegación.
En Windows, el arranque en ventana ajusta su marco al área útil del monitor
para que la barra de herramientas quede sobre la barra de tareas.

BuildApprovedPreview.ps1 -NormalHudQa parte del menú Ivory y verifica el HUD
a 1280×720 y 1920×1080 y comprueba los once controles de Edición en una ventana
ajustada al área útil. El informe y las capturas quedan en output/EstacionesGestion.

## Construir · unión estructural aprobada — 16/12/2026

El creador aprobó el redondeo tangente del encuentro entre tabique y
perímetro. El encaje de los ejes y la prolongación del acabado eran pasos
previos. La prueba decisiva es el zoom de la malla desnuda. La sombra debe
recorrer la curva y los materiales y zócalos deben seguirla. La comparación
salvia/roble y cal/grafito comprueba dos acabados sobre el mismo encuentro.

El lanzador habitual abre `Builds/BistroBuilder_EditorV2_UnionesEstructurales_20261216/BistroBuilder.exe`,
versión `0.28.44-editor-v2-uniones.20261216`. El constructor sin opciones usa
este perfil. `BuildApprovedPreview.ps1 -PerimeterJoinsQa` reproduce la prueba
desde Ivory. Conserva el resto de perfiles de compilación con sus opciones
específicas. [Contrato de construcción](../../Integration/ApprovedEditorV2/UnityProject/docs/20_GAME_SYSTEMS/CONSTRUCTION_AUTHORING.md#encuentro-estructural-con-el-perímetro--d-050)
· [Informe y zooms](../40_TESTING/EDITOR_V2_UNIONES_ESTRUCTURALES_20261216.md).

Para redactar prompts de mobiliario de catálogo se usaron medidas en
centímetros, una relación de proporciones y el prompt en inglés listo para
copiar. Las referencias muestran la pieza entera, con materiales PBR y
topología de juego. [Ocho prompts de mesas de restaurante](../PROMPTS_MESAS_RESTAURANTE.md).
