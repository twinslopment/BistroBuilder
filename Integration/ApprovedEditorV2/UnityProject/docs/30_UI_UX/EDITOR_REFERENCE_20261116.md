# Modo Edición — referencia completa del 16/11/2026

El creador sustituye la composición visual del menú de Edición por la segunda imagen adjunta del 16/11/2026. La referencia abarca el conjunto del menú: franja oscura de marca a la izquierda con hojas, papel marfil mate, cabecera mínima «MODO EDICIÓN», catálogo, inspector derecho, controles flotantes y barra inferior. Se reproducen las proporciones, jerarquía, paleta y acabados de esa imagen; no se introduce otra propuesta artística.

La referencia se conserva en `DesignReferences/EditorEditorial/REFERENCE_20261116.png` del repositorio principal, junto a `BEFORE_20261116.png`. La imagen es una referencia de diseño, no una interfaz plana ni un sustituto del restaurante 3D.

La implementación sigue en el proyecto completo aprobado `Integration/ApprovedEditorV2/UnityProject`. Conserva las autoridades, las acciones y los recursos publicados. Los datos de cada artículo son reales; las propiedades no disponibles no se inventan para repetir los valores del ejemplo. La petición cambia presentación y distribución; no autoriza una segunda selección, un ledger paralelo ni la modificación de la altura bloqueada por D-042.

La dirección visual anterior de catálogo/barras/inspector queda reemplazada por esta referencia para la nueva presentación. Se mantienen las capacidades funcionales existentes y el arranque Ivory. La aceptación requiere una build que arranque por el flujo normal y evidencias de la interfaz real a 1280×720 y 1920×1080, además de los estados de selección, catálogo, propiedades/estilo y herramientas.

El 17/11 el creador reitera el alcance exclusivo de Modo Edición y pide atender al relieve de iconos, controles y categorías. Se conservan las siluetas de las nueve categorías y once herramientas de la referencia, con suavizado por píxel, sombra corta, campos con sombra difusa y borde de luz. Las tarjetas utilizan esquinas suaves, fondo cálido y precios independientes del nombre.

Estado: implementado y verificado técnicamente en `BistroBuilder_EditorReferencia_20261116`, con arranque normal, 174 comprobaciones, 33 capturas y auditoría sin hallazgos. Pendiente de revisión visual del creador; no se declara equivalencia de toda la escena 3D. [Guion, correcciones y evidencia](../40_TESTING/EDITOR_REFERENCE_ACCEPTANCE_20261116.md).

Reabierto el 17/11 por regresiones demostradas en seis capturas del creador: acumulación de fotogramas y desajuste del viewport al redimensionar; capas al cambiar superficies; assets sin visual en la colocación; título largo y producto duplicado en la tarjeta; falta de hover/relieve efectivo; miniaturas con poca nitidez. La aceptación de 174 comprobaciones no cubría estos escenarios. Se prepara `BistroBuilder_EditorCorrecciones_20261117` con pruebas de creación real del catálogo y sustitución repetida de superficies. Su validación está en curso.

El mismo día el creador añade las sombras pixeladas y solicita que la cuadrícula solo aparezca al construir paredes o elementos similares. La guía queda ligada a las herramientas Pared, Habitación, Módulo, Puerta, Ventana y Separador; se oculta en selección, mobiliario, acabados y fuera de Edición. El botón Cuadrícula conserva la preferencia de mostrar la ayuda durante construcción y no modifica el snapping. La nueva guía usa líneas métricas suaves, nodos de referencia y detalle local alrededor del cursor, con antialiasing analítico y relieve de luz/sombra, sin animación continua. [Guion de correcciones y evidencia](../40_TESTING/EDITOR_CORRECTIONS_20261117.md).

Validación técnica anterior: `BistroBuilder_EditorCorrecciones_20261117` supera 423 comprobaciones por el inicio normal, 90 capturas y 0 errores de ejecución. Auditoría de 2200 títulos y 86 viewports sin hallazgos; build con 0 errores y 12 avisos. Se valida sobre una copia aislada de la escena original aprobada, conservando los cambios externos de la escena de trabajo. Ese resultado no equivalía a aceptación artística.

El creador rechaza después el acabado y aporta recortes de cabecera, inspector y herramientas. Se rehacen las superficies con relieve mate compartido, borde de luz, sombra de contacto, estados de hover/pulsación en campos y botones, alojamiento común de pestañas y tarjetas sin doble marco. Se afinan pesos tipográficos, vectores, papel y halo de selección. La referencia y las autoridades se mantienen. [Comparación y validación del acabado R6](../40_TESTING/EDITOR_FINISH_20261117.md).

La revisión R7 presenta variantes en tarjetas de 140,5×132 con imágenes aisladas de las configuraciones reales, selección visible y materiales en filas completas. La junta inferior incorpora sombra de contacto y un canto luminoso de papel elevado.

La revisión R8 encuadra el mueble entero y el acabado seleccionado en el inspector. Las muestras mantienen los colores y texturas publicados y reciben brillo difuso y relieve. La cabecera agrupa Deshacer y Rehacer en una bandeja con un tratamiento distinto para las acciones disponibles.

La revisión R9 usa la fotografía del restaurante del catálogo como fondo del inspector. Ajusta el encuadre para mostrar el suelo y proyecta una sombra suave a partir de la base del mueble. [Comparación y validación](../40_TESTING/EDITOR_STYLE_GALLERY_20261117.md).

R11 añade controles independientes de plegado para el catálogo y el inspector. El encuadre de cámara gana la anchura liberada y se conserva el estado de los paneles. «Validar y continuar» ejecuta la acción canónica en la preparación inicial. «Volver al juego» usa la salida de Edición y conserva la confirmación si hay una reforma pendiente.

Criterio compartido de bronce según la última indicación del creador: la cara debe tener una banda central suavemente más oscura y difuminada, con iluminación recuperada en el canto inferior. El último ajuste profundiza ligeramente esa banda y suaviza su transición. Aplicar el mismo perfil proporcional a los botones de bronce de Edición que compartan material, incluidos los de herramientas y Añadir; adaptar la geometría al tamaño del control. Este criterio se conserva para las próximas pantallas y controles de la misma familia.
