# Editor V2 — redimensionado E: grafito y oro

## Decisión del creador — 15/10/2026

El creador selecciona la propuesta **E · Grafito y oro** y autoriza su implementación nativa en el ejecutable Windows. Solicita cambiar ancho, profundidad y altura arrastrando sobre el propio mueble, con medidas y coste de ampliación actualizados en el inspector derecho. La referencia aprobada se conserva en [media/editor-v2-resize-e-approved.png](media/editor-v2-resize-e-approved.png).

## Interacción

- Disponible fuera de servicio, con un único mueble seleccionado y `EditableDefinition.CanResize`, dimensiones publicadas positivas y prefab válido. Los artículos estructurales siguen en Construcción.
- Tres aros de latón con núcleo marfil y etiquetas grafito. El eje señalado muestra su nombre; durante el arrastre muestra también el presupuesto real. Tamaño de los controles independiente de la distancia de cámara y dibujo vectorial UGUI/TMP.
- Arrastre en el eje local del asset, usando un plano que contiene ese eje. El ancho y la profundidad conservan la cara opuesta; la altura conserva el apoyo inferior. La rotación existente se respeta. La variante numérica mantiene el anclaje anterior del inspector.
- Ajuste normal: 1 cm. Shift: 0,1 cm. Ctrl: 5 cm. Se respetan los límites mínimo/máximo de la definición editable.
- Durante el gesto: cara ámbar translúcida, reflejo que recorre la cara, contorno inicial discontinuo, aro de respuesta y campo correspondiente resaltado. La geometría original del prefab y sus materiales no se reescriben.
- Las etiquetas cambian de lado junto al inspector para dejar el aro accesible. Las guías se recortan al canvas antes de subdividirse y mantienen un presupuesto acotado de vértices, también con proyecciones extremas.
- Al soltar: nueva validación BBSIS y confirmación de una sola transacción. Un gesto equivale a una acción en el historial global. Escape, botón derecho, pérdida de foco o salida de contexto restauran la instantánea anterior.
- Una medida sin espacio se muestra como provisional inválida; al soltar se restaura el original y no se cobra. El inspector y la etiqueta del objeto usan la misma cotización.

## Economía

La tarifa no se inventa en la UI. `BistroBuilderResizeFinancePolicy` calcula el coste en céntimos a partir del precio de catálogo y del volumen añadido relativo a las dimensiones publicadas:

`coste = redondear(precioCatálogo × max(0, volumenRelativoNuevo − volumenRelativoInicial) × factor)`

`ResizeExpansionCostFactor` pertenece a la definición editable; valor inicial 1, rango 0–10. Es un parámetro de balance ajustable, no una tarifa definitiva ratificada por el creador. La reducción de tamaño no genera dinero. Undo devuelve exactamente el importe pagado por el gesto; Redo vuelve a cargar ese mismo importe.

La autorización, capacidad de gasto, ledger, IDs de operación, compensación e información monetaria usan `BistroBuilderPlaceableFinanceBridge` y Finanzas existentes. El arrastre no genera asientos de ledger ni entradas de historial por fotograma. La edición numérica de muebles existentes pasa por la misma coordinación y tarifa.

## Autoridades y persistencia

`BistroBuilderEditorV2ResizeService` coordina; Placement conserva las instantáneas y BBSIS decide la viabilidad. `ResizeExisting` evita registrar además un movimiento duplicado. `BistroBuilderResizeHistoryCommand` reutiliza la restauración/validación de `RestaurantMovePlaceableHistoryCommand`; el participante financiero existente compensa su recibo exacto.

La persistencia de posición/rotación/escala sigue en `RestaurantStructureSaveSectionProvider`; la de dinero sigue en `finance.runtime`. No hay guardado paralelo ni reglas por nombre/ID de un asset. La entrada y el seguimiento de cámara se suspenden durante el gesto mediante la cámara 369 existente.

## Aceptación

Evidencia y resultados de la entrega: [EDITOR_V2_RESIZE_E_20261016.md](../40_TESTING/EDITOR_V2_RESIZE_E_20261016.md). La aprobación de la referencia gráfica no sustituye la revisión visual del ejecutable por el creador.


## Corrección posterior — mesas proporcionadas

La entrega inicial fue rechazada por deformación al escalar. El alcance vigente queda limitado a mesas, con construcción compensada y plazas adaptativas: [decisión del 16/10/2026](EDITOR_V2_TABLE_RESIZE.md). La evidencia anterior documenta la primera entrega, no la aceptación visual del creador. 
