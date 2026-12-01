# Modo Edición — galería de Estilo y unión de paneles

El creador señala que las variantes son demasiado pequeñas y que el panel Estilo y la junta inferior se perciben planos. Se conservan sus capturas en `DesignReferences/EditorFinish20261117/antes-estilo-variantes.png` y `antes-junta.png` del repositorio principal.

## Presentación

Estilo conserva la composición marfil, grafito y bronce y el acabado compartido anterior. Materiales se presenta como filas completas con muestra de 44 unidades de UI, nombre, zona y apertura del selector. Se muestran dos zonas por página cuando hace falta, sin scroll horizontal.

Las variantes pasan de miniaturas de 52×45 a tarjetas de 140,5×132, dispuestas en dos columnas y hasta cuatro por página. La fotografía aislada del producto ocupa una zona de 132,5×94 y se genera a partir de la malla y los materiales de cada configuración real. Nombre, marco de selección, comprobación visual y relieve sustituyen la tira de fotografías de ambiente. El selector de materiales ofrece filas de mayor tamaño y paginación si corresponde.

La junta entre los paneles y la barra inferior utiliza una pieza decorativa de papel elevado: sombra de contacto hacia arriba, canto fino y línea de luz. Su canvas se dibuja sobre los paneles para que la separación siga siendo visible bajo catálogo e inspector. No intercepta el puntero. Se adapta al tamaño de ventana.

## Autoridades y verificación

El panel utiliza las acciones existentes de acabado y variante; no modifica perfiles, tarifas, inventario, identidad ni validación de colocación. Las fotografías copian solo representación visual, sin crear mobiliario de juego. Las opciones y los nombres proceden de los perfiles publicados.

El recorrido parte del inicio Ivory normal y conserva las comprobaciones anteriores. Añade una definición real de cuatro variantes, capturas a 1280×720 y 1920×1080, selección de otra tarjeta, comprobación del marcador seleccionado, apertura del selector de materiales y recuento de mobiliario antes/después. La junta se comprueba en ambos tamaños. Se requiere inspeccionar las imágenes reales antes de declarar la entrega verificada.

Build verificada: `Builds/BistroBuilder_EditorEstiloR7_20261117`, versión `0.28.7-editorstyle.20261117`. Evidencia: `output/UIVisualMigration/2026-11-17/EditorStyleR7`. Se mantiene la copia aislada de la escena aprobada y se conserva la escena de trabajo. El lanzador `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` abre esta entrega.

Arranque Ivory normal y recorrido nativo: 437 comprobaciones, 97 capturas y 0 errores de ejecución. Build con 0 errores y 12 avisos. Los contratos superan 865 comprobaciones en 35 suites; auditoría de 2312 títulos y 97 viewports sin hallazgos. C# independiente sin errores. Se inspeccionó la captura real de Estilo a 1920×1080: cuatro tarjetas amplias, materiales legibles y separación inferior visible, sin solapamiento. La aceptación artística del creador sigue pendiente.

Comparativa con las dos capturas del creador: `output/UIVisualMigration/2026-11-17/EditorStyleR7/comparativa-estilo-y-junta.png`. Son recortes y escalados de capturas reales, sin retoque generativo. Fuentes nuevas: `editor-estilo-galeria-1920.png` para el panel y su junta; se conservan también `editor-estilo-galeria-1280.png`, `editor-estilo-variante-seleccionada.png` y `editor-estilo-materiales.png`.

## Revisión del 18/11/2026

El inspector presenta el producto entero sobre un fondo de estudio, con encuadre calculado a partir de sus dimensiones visibles. La imagen usa la malla y el acabado seleccionados. La prueba de encuadre detectó que el cálculo anterior ampliaba la imagen para cubrir el hueco. Ahora la imagen se ajusta por dentro del marco en ambos ejes.

Las muestras de Estilo y del selector conservan la textura y el color publicados. Un reflejo difuso, grano fino y un borde iluminado aportan volumen a la muestra. El selector marca el acabado actual. Deshacer y Rehacer tienen flechas de retorno nuevas dentro de una bandeja común, con relieve en las acciones disponibles y respuesta al puntero. Las acciones siguen pasando por el historial de Edición.

La build `Builds/BistroBuilder_EditorEstiloR8_20261118` supera 444 comprobaciones y 99 capturas desde el arranque Ivory normal, con 0 errores de ejecución. Se comprueba el encuadre a 1280×720 y 1920×1080, el cambio real de variante y material, y que Deshacer y Rehacer restauran y reaplican el movimiento. Unity informa de 0 errores de build y 12 avisos. La auditoría de 2372 títulos y 99 viewports no registra hallazgos.

La comparativa de las dos builds se encuentra en `output/UIVisualMigration/2026-11-18/EditorStyleR8/comparativa-materiales-inspector.png`. Las capturas de historial se guardan en esa carpeta como `editor-cabecera-deshacer.png` y `editor-cabecera-rehacer.png`.

## Fondo de restaurante y sombra del mueble

R9 encuadra la fotografía del catálogo para dejar suelo visible en el inspector. Aplica un desenfoque suave e ilumina el mueble desde el lado de las ventanas. La sombra usa la proyección de la base del modelo con la misma cámara y se dibuja debajo de su imagen. Los artículos de pared y techo se muestran sin sombra de apoyo en el suelo.

`Builds/BistroBuilder_EditorRestauranteR9_20261118` supera 448 comprobaciones y 99 capturas con 0 errores de ejecución desde el arranque normal. La prueba comprueba el fondo y la sombra a 1280×720 y 1920×1080. La build registra 0 errores y 12 avisos. Comparativa real en `output/UIVisualMigration/2026-11-18/EditorRestaurantR9/comparativa-restaurante-inspector.png`.
