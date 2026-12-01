# Modo Edición — referencia del 16/11/2026

Estado: implementación y validación técnica completadas el 17/11/2026. La revisión final se limita a Modo Edición y su arranque normal. Este documento no declara una aprobación visual del creador.

## Referencia y alcance

La referencia es la imagen aportada por el creador y reiterada en su petición de continuar. SHA256: `258239ac24a7b8bc5fad76d5e7a05251ee08f337fe873030446dacb07de71b08`. La copia se conserva en `DesignReferences/EditorEditorial/REFERENCE_20261116.png` del repositorio principal.

La implementación pertenece a `Integration/ApprovedEditorV2/UnityProject`. La composición usa un lienzo de 1672×941: marca lateral oscura, papel mate, cabecera, catálogo, inspector, controles flotantes y herramientas inferiores. La escena 3D utiliza el restaurante y los recursos actuales del proyecto.

Recoleta se utiliza en los títulos y el precio destacado; Inter, en los controles y textos de este menú. Las nueve categorías y los once iconos de herramientas se extraen de las siluetas de la referencia y se representan mediante campos de distancia, con suavizado adaptado al píxel. La columna sigue la inclinación del panel. Los iconos tienen una sombra corta y tenue; los campos y las opciones seleccionadas, sombra difusa y borde superior de luz. Este relieve responde también a la indicación explícita del creador del 17/11. El arte de marca y los pliegues proceden de la misma referencia.

## Recorrido de comprobación

1. Abrir el ejecutable por su inicio Ivory, comprobar sus tres elecciones y crear «Últimos retoques» mediante los botones reales.
2. Comprobar el menú Edición a 1280×720 y 1920×1080: catálogo, propiedades, estilo, selección y controles flotantes.
3. Seleccionar una mesa real. Comprobar sus dimensiones, posición y capacidad; cambiar la alineación a cuadrícula y restaurarla.
4. Rechazar una posición fuera del local y valores no finitos, conservando la pose y escala originales. Aplicar una posición válida y deshacer/rehacer con los botones de cabecera. Verificar también todas las sillas enlazadas.
5. Marcar un favorito, abrir su pestaña, buscar un término sin resultados y restaurar el catálogo. Iniciar una creación con Añadir y cancelarla.
6. Recorrer todas las páginas del catálogo canónico, incluidas las que no estaban presentes en el grupo de tarjetas recicladas. Verificar las imágenes y los precios completos.
7. Abrir Construir y Superficies mediante sus herramientas reales. Comprobar su presentación y jerarquía de interacción.
8. Continuar al restaurante por el flujo inicial normal y comprobar el retorno del chrome aprobado. El cierre de esta revisión se limita a Modo Edición, conforme a la indicación del creador del 17/11.

Las capturas y el informe del recorrido se conservan en `output/UIVisualMigration/2026-11-16/EditorReference`. El comparador `comparacion-editor.html` permite revisar cada región con una cortina entre la referencia y la captura del Player.

## Fallos corregidos durante la implementación

- La primera adaptación añadía dos componentes Graphic al mismo objeto. La superficie nueva utiliza un hijo propio y mantiene el receptor de interacción del control.
- Una flecha del catálogo quedaba sin superficie de raycast al ocultar su Image. Conserva un receptor transparente y se comprueba mediante el EventSystem.
- La etiqueta Almacenamiento podía salir de su caja. La tipografía, inclinación, caja y ajuste se comprueban con los glifos renderizados.
- El rebind de tarjetas restablecía la fotografía anterior después de aplicar su composición nueva. Se aplica la presentación al terminar el enlace de datos.
- El cambio de posición numérica no preparaba el grupo enlazado de mesa y sillas. Utiliza la misma operación nativa de movimiento, cancelación e historial.
- La comprobación de historial podía pulsar antes de que el control reflejara su disponibilidad. La prueba espera de forma acotada a la disponibilidad real del botón.
- La fotografía de catálogo solo leía MeshRenderer. Se amplía a SkinnedMeshRenderer y a la geometría publicada cuando el prefab de catálogo no expone su visual. Las copias son desechables y no registran mobiliario de juego.
- Una ruta previa de recuperación cargaba mallas nativas enormes en el Editor y agotaba memoria. Se retiró esa ruta; la previsualización demanda únicamente los recursos que necesita.
- Dos GLB no exponían sus submallas importadas. Se publica su geometría original sin simplificación, conservando la conversión de coordenadas de glTFast y la procedencia por hash. En el espejo se restauran también las tres texturas y el material original desde el GLB; la variante Original vuelve a tener una referencia válida.
- La prueba de Escape podía perder el evento al ejecutar una ventana oculta. El entorno QA utiliza un teclado virtual y conserva el procesamiento en segundo plano. Sigue comprobando las rutas reales de Escape, Tab y Submit y la conservación de la selección; no llama directamente al cierre del modal.
- La auditoría de cajas se ejecutaba antes de terminar LateUpdate y podía leer controles salientes de una página. Se audita el mismo fotograma terminado que se captura; los controles visibles siguen sujetos a la comprobación completa de recorte.
- Se corrigieron dos errores de compilación introducidos durante los ajustes: una variable de icono que repetía el nombre del grid y la conversión del índice de LOD al tipo short requerido por Unity.

## Autoridades y límites

Los botones utilizan las acciones y servicios existentes. Las dimensiones, la colocación, los acabados, el historial y las compras conservan sus autoridades. D-042 mantiene la altura bloqueada. La posición Y, la capacidad calculada y las capacidades no editables se presentan como datos de la instancia; no se inventan operaciones de dominio para reproducir los valores del ejemplo.

La escena aprobada conserva SHA256 `6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4`. Los cambios locales de Assets en la raíz y la fuente externa original no se editan. No se declara cerrado el conjunto global 21A ni se sustituyen las pruebas largas de simulación.

## Resultado final

Build de revisión: `Builds/BistroBuilder_EditorReferencia_20261116/BistroBuilder.exe`. El lanzador de la raíz `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` abre esta versión por el inicio Ivory normal.

- 174 comprobaciones del Player, 33 capturas y 0 errores del motor.
- 892 comprobaciones de títulos y 31 de viewports; 0 hallazgos de recorte o scroll residual.
- Compilación de Unity: 0 errores y 12 avisos. Los contratos de construcción conservan 865 comprobaciones correctas en 35 suites.
- Revisadas las capturas reales de Propiedades, Estilo, Construir, Superficies y las cinco páginas del catálogo a 1280×720 y 1920×1080. El material del espejo y su miniatura vuelven a estar presentes.

El informe `validated-artifacts.json` contiene los hashes del ejecutable, assembly, escena, fuentes, arte y 33 capturas de esta ejecución. Exige capturas posteriores al inicio del proceso; los fotogramas de iteraciones anteriores no sirven para cerrar esta revisión. El comparador HTML y las tres comparaciones por regiones conservan la referencia y la captura real.

La escena 3D conserva los modelos y materiales actuales del proyecto. La aceptación técnica de los controles no implica equivalencia visual de toda la imagen ni aprobación artística del creador.
