# Modo Edición — revisión de acabado del 17/11/2026

El creador rechaza el acabado visual de la entrega anterior y aporta cuatro recortes para contrastar menú, cabecera, inspector y herramientas. La validación técnica anterior de 423 comprobaciones se conserva; no equivalía a aprobación artística. La referencia completa sigue siendo la del 16/11, con los nuevos recortes conservados en `DesignReferences/EditorFinish20261117`.

## Cambios de presentación

- Una misma construcción de superficie para los controles editoriales: sombra de contacto difusa, canto inferior poco profundo, borde de luz y cara marfil/bronce o grafito. Los perfiles diferencian herramientas, segmentos, tarjetas y cápsulas sin cambiar su familia visual.
- Se retira la multiplicación de colores de botones heredados. Hover, foco y pulsación pasan por el acabado editorial; se aplican también a campos del inspector, búsqueda, navegación y favoritos. El icono se eleva 1,2 unidades de UI y se escala solo un 1,8 %; al pulsar se hunde y al salir recupera exactamente su geometría. No se añade animación continua.
- Propiedades/Estilo comparten un alojamiento; solo el segmento activo aparece como placa oscura. Campos y casillas reciben el mismo relieve fino. Se iguala el tamaño de las unidades y del texto de capacidad; la flecha y el cierre se dibujan como vectores, no con caracteres de otra tipografía.
- La barra inferior conserva la distribución de la referencia. El botón activo recibe bronce mate, canto y sombra; las acciones inactivas mantienen aire alrededor del icono. Las cápsulas flotantes se presentan como una pieza, sin cuatro botones elevados en reposo.
- Se reduce el contraste del grano y de los pliegues de papel y se añaden sombras de unión en los límites del catálogo, cabecera y barra. Se ajustan el tamaño de Deshacer/Rehacer y los terminales de las líneas de cabecera.
- Las fotografías de catálogo quedan integradas en sus tarjetas, sin un segundo marco elevado alrededor de la foto; se refuerza la legibilidad de nombres y precios. Se mantienen los artículos, precios y materiales publicados.
- El contorno de selección conserva su origen canónico, con núcleo fino antialias, halo gradual y nodos luminosos. No cambia selección, huella, validez espacial ni colocación.

La cuadrícula contextual y las correcciones de la entrega anterior permanecen: solo se dibuja al construir y el botón refleja su visibilidad real. El snapping es independiente. La escena 3D sigue utilizando los assets publicados del proyecto; la fotografía de referencia no se utiliza como sustituto del mundo interactivo.

## Validación

Resultado final del Player por el inicio normal: **428 comprobaciones, 93 capturas, 0 errores de ejecución**. Build Unity: **0 errores, 12 avisos**. Contratos: **865 comprobaciones en 35 suites, sin fallos**. Auditoría de **2203 títulos y 89 viewports, sin hallazgos**. C# independiente: runtime 973 fuentes y editor 864 fuentes, ambos sin errores; informe persistente en `CompileFinal/summary.json`.

Destinos: `Builds/BistroBuilder_EditorAcabado_20261117` y `output/UIVisualMigration/2026-11-17/EditorFinish` del repositorio principal. `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` abre esta entrega por el inicio normal. `validated-artifacts.json` sella el ejecutable, su ensamblado, la escena de revisión, las fuentes de acabado y las capturas vigentes.

El recorrido reutiliza el arranque Ivory y las pruebas de Edición, incluidos los 28 artículos, ocho acabados repetidos, cuatro proporciones de ventana, historial, validación de posiciones, cuadrícula y sombras. Añade eventos reales y capturas de hover en un campo editable y en pestañas del inspector, pulsación de herramienta y retorno a reposo, comprobando que el feedback no modifica datos ni transformaciones. Los campos bloqueados por el asset conservan su estado; no se habilitan para fabricar la captura. Se inspecciona el resultado a 1280×720 y 1920×1080 y se compara con la referencia por regiones.

La primera comparación técnica fue correcta (428 comprobaciones), pero mostró menos peso tipográfico que la referencia en las herramientas y categorías. Se ajustó a Inter Semibold y se afinó la escala del ojo de Vistas y del cierre. Se conserva esa primera ejecución en `iteration-01`; el cierre requiere repetir el Player con el acabado final.

La build usa `-UseApprovedSceneSnapshot`, preservando los cambios concurrentes de la escena de trabajo y verificando la copia de la escena original aprobada. La compilación C# independiente admite `-OutputDirectory` para guardar su evidencia fuera de `Temp`, que otras ejecuciones de Unity habían eliminado durante el preflight. La aprobación visual corresponde al creador.

Se inspeccionaron las capturas reales de Propiedades a 1280×720 y 1920×1080, el hover de un campo interactivo y los recortes comparativos del inspector y de herramientas. El visor `comparacion-editor.html` permite alternar referencia/build y comparar por zonas. No utiliza una fotografía de restaurante como fondo sustituto del juego ni declara identidad de la escena 3D con la imagen artística. La cuadrícula permanece oculta en selección aunque la referencia original la muestre activa; se respeta la instrucción posterior del creador de limitarla a construcción.

Validación repetible desde la raíz del repositorio:

```powershell
& Tools/UIVisualMigration/BuildApprovedPreview.ps1 -RunQa -EditorReferenceQaOnly -UseApprovedSceneSnapshot
& Tools/UIVisualMigration/CompilePresentation.ps1 -ProjectRoot Integration/ApprovedEditorV2/UnityProject -OutputDirectory output/UIVisualMigration/2026-11-17/EditorFinish/CompileFinal
```

Estado: implementación revisada y comprobada técnicamente; pendiente de aceptación artística del creador. Este recorrido se limita a Modo Edición y su arranque/salida normal, sin cerrar el bloque visual global 21A.

Corrección posterior de peso tipográfico: el creador señala que «Reservable», «Alineación a cuadrícula» y «Bloquear posición» se ven más finos que la referencia. Esas tres etiquetas pasan de Inter Regular a Inter Semibold, el mismo recurso usado por el encabezado «Opciones». Se conservan tamaño, color, espaciado, casillas y comportamiento. Versión de revisión `0.28.3-editoroptions.20261117`; la comparación anterior se conserva en `iteration-02-opciones-antes`.

El creador añade un recorte específico del relieve de herramientas. La revisión R4 afina exclusivamente su perfil: bronce activo menos pálido, canto inferior de 2,1 unidades de UI, sombra corta más concentrada, borde superior mate y respuesta de hundimiento al pulsar. Mantiene el acabado del inspector y la distribución. Incluye también la corrección de peso de las tres etiquetas de Opciones. Entrega vigente aislada: `BistroBuilder_EditorAcabadoR4_20261117`, versión `0.28.4-editortoolbar.20261117`, evidencia en `output/UIVisualMigration/2026-11-17/EditorFinishR4` del repositorio principal.

R4 verificada por el inicio normal: **428 comprobaciones, 93 capturas y 0 errores de ejecución**; build con **0 errores y 12 avisos**; 865 contratos sin fallos. Auditoría de 2205 títulos y 89 viewports sin hallazgos. Se inspeccionaron los comparativos reales de botón activo y Opciones; el diagnóstico del Player confirma `Inter-SemiBold-SDF` en las tres etiquetas. El lanzador ya apunta a R4. `comparacion-seleccion-activa.png` y `comparacion-opciones.png` conservan referencia y render real lado a lado. La aceptación visual sigue correspondiendo al creador.

El creador detecta después que falta la zona central oscura difuminada del botón. Se mide el fondo de la referencia: desciende desde aproximadamente RGB 230/195/153 en la parte superior hasta 208/168/123 al 60 % de la altura, y vuelve a iluminarse hacia el canto inferior. R4 mantenía una interpolación casi lineal, aproximadamente 227/192/148 en esa zona media. R5 incorpora el perfil vertical medido mediante filas interiores de vértices antialias; la banda alcanza todo el ancho y conserva la luz reflejada inferior. Se aplica a la cara de los botones activos de herramientas, conservando iconos, tipografía, contorno y funciones. Se mantiene una variación sutil de hover y pulsación.

R5 verificada: `BistroBuilder_EditorAcabadoR5_20261117`, versión `0.28.5-editorface.20261117`, evidencia en `EditorFinishR5`. Inicio normal, 428 comprobaciones, 93 capturas y 0 errores de ejecución; build con 0 errores y 12 avisos; auditoría de 2205 títulos y 89 viewports sin hallazgos. C# independiente, runtime/editor, sin errores. Se inspeccionó el comparativo real del botón activo y se repitió la medición de fondo evitando letras e iconos.

En la zona media medida: referencia RGB 208/169/124, R4 227/192/149 y R5 209/171/127. El error medio absoluto por canal en ocho filas de muestras laterales baja de 15,21 a 2,88; son muestras de fondo, no una puntuación de identidad de toda la pantalla. Los datos están en `button-face-measurement.json`, junto a la comparación visual y los hashes del Player. El lanzador apunta a R5. Pendiente de aceptación artística del creador.

El creador solicita después un sombreado ligeramente más oscuro y difuminado y extender el criterio a los botones que lo necesiten. R6 oscurece tres niveles RGB la parte más profunda y ensancha suavemente la transición adyacente. La interpolación cúbica conserva una pendiente continua entre las muestras. El perfil pasa a ser común a los botones de bronce del skin editorial, incluido Añadir, además de los activos de herramientas; excluye los campos marfil, las superficies oscuras, los elementos transparentes y las fotografías. Se mantienen marco, brillo inferior, tipografía y funciones. Revisión aislada pendiente de verificación: `BistroBuilder_EditorAcabadoR6_20261117`, versión `0.28.6-editorbronze.20261117`, evidencia `EditorFinishR6`.

Durante la preparación de R6, Unity se cerró al arrancar un primer intento sin detallar el motivo; se conservó el log y se añadió captura de stdout/stderr al builder. Un segundo intento detectó dos CS1503 en un cambio concurrente de `BistroBuilderWaiterPreviewDebugOpener`: un diccionario con claves string se consultaba con el `WaiterId` entero. Se corrigió únicamente su declaración a `Dictionary<int, Vector3>`, coherente con ambos usos y con el contrato del identificador. El diagnóstico sigue excluido del producto de revisión visual. C# independiente posterior: runtime 973 y editor 864 fuentes, ambos sin errores (`CompileAfterFix/summary.json`).

R6 verificada y vigente: 428 comprobaciones por el inicio normal, 93 capturas, 0 errores de ejecución y build con 0 errores/12 avisos. Contratos 865/865; auditoría de 2203 títulos y 89 viewports sin hallazgos. Se inspeccionaron los recortes reales de Seleccionar y Añadir, que muestran el acabado compartido. El lanzador apunta a R6; los hashes están sellados en `EditorFinishR6/validated-artifacts.json`. La aceptación artística sigue pendiente del creador.
