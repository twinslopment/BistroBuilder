# Editor V2 — selección K5 y local delimitado

Decisiones D-043 y D-044, 16/10/2026. Evolución solicitada por el creador sobre el proyecto conjunto Editor V2 + SAVIC. No modifica la política de [mesas paramétricas y altura fija](EDITOR_V2_TABLE_RESIZE.md).

## Selección con vida

La selección de mobiliario utiliza la envolvente K5: silueta estrecha de color amarillo satinado y transparente, conservando visibles los materiales originales. Desaparece el recuadro rectangular de las sillas. Las sillas sobrantes de una reducción bloqueada utilizan el mismo sistema, manteniendo el aviso y las acciones ordinarias de reubicar o vender.

`BistroBuilderEditorV2SelectionEnvelope` dibuja las mallas reales del objeto con `SelectionEnvelopeK5.shader`. El borde mide 1,35 píxeles; la película frontal es casi transparente. La aparición suaviza una elevación visual de 4 mm durante 0,25 s. Después, la envolvente oscila suavemente hasta ±0,45 píxeles en horizontal y ±0,7 en vertical, usando tiempo no escalado. Son valores serializados de presentación. La oscilación corresponde a la envolvente: no se desplaza físicamente el mueble.

El shader respeta la profundidad de la escena. No añade partículas, un brillo intermitente ni una caja inflada. Las normales suavizadas se preparan únicamente en copias visuales legibles; las mallas importadas no legibles se dibujan con sus normales existentes. Las mallas paramétricas se actualizan con su versión de reconstrucción. La caché se libera al salir del modo edición o destruir el componente.

La selección canónica y las sillas señaladas por ResizeService son las fuentes del resaltado. No se cambian raíces, colliders, huellas, materiales originales, plazas, historial, dinero ni estado persistido. Se suprime el contorno antiguo cuando K5 representa el objeto. Los aros E de ancho/profundidad continúan disponibles para las mesas configurables.

## Barra y taburetes reales

La escena elimina definitivamente el conjunto provisional de barra/cilindros y el bloque gris `Kitchen_Test`. Se preserva su punto de recogida de cocina con la misma pose mundial. La compatibilidad del fixture retirado impide que reaparezca desde la versión antigua de la escena.

La barra utiliza los meshes y materiales publicados de ArcticCurveBar. Una variante de proyecto, `ArcticCurveFourSeats.prefab`, añade cuatro puntos de servicio nativos y conserva el cuerpo compuesto curvo. Cuatro BlueQuiltedBarStool son muebles independientes, con identidades estables y asociaciones nativas uno a uno. No son cilindros decorativos ni sillas generadas por ampliar un mueble. El catálogo muestra una única barra; la definición original de una plaza permanece resoluble exclusivamente para partidas anteriores.

El prefab y el manifiesto SAVIC originales no se sobrescriben. La variante cambia capacidad funcional y autoría de plazas, por lo que no se trata de una duplicación por acabado visual. El instalador es una herramienta de autoría: no crea compras ni cargos en cada arranque.

Se restaura el contrato canónico ausente `BB_SpatialContract_Seat_Bar_Stool`, con el GUID ya referenciado por los prefabs y los datos de la fábrica SAVIC existente. No se introduce una segunda autoridad de asientos.

La prueba del conjunto demostró dos regresiones de integración: el descubrimiento de escena podía activar un taburete antes de registrar su barra, y la comparación legacy mediante un rectángulo envolvente podía bloquear plazas válidas junto a un cuerpo curvo. El registro reintenta fallos de activación después de sus dependencias, conservando el rollback atómico existente. La validación legacy refina sus conflictos con la proyección física canónica opt-in de BBSIS; no ignora sólidos ni inventa otra geometría. Una prueba negativa mantiene bloqueado un taburete dentro de la barra.

## Paredes y ventanas

El perímetro procede de `BistroBuilderPremisesBoundaryRuntimeProvider` y los límites originales de `Floor_Test`: 20 × 20 m. `BistroBuilderPremisesShellSettings` define la presentación y los huecos; no crea un segundo modelo del tamaño del restaurante.

El materializador arquitectónico existente construye cuatro paredes de 2,8 m de alto y 0,12 m de grosor, con acabado marfil cálido. Incluye cuatro ventanas de 1,8 × 1,35 m a 1 m del suelo y una entrada de 1,8 × 2,3 m. Se reutilizan la geometría de aperturas, las visuales de puertas/ventanas y las proyecciones de colisión/Navigation/BBSIS existentes. Son huecos geométricos reales, no imágenes pegadas a una pared sólida.

Las paredes base conservan la política canónica de límites inmutables del local. No se duplican dentro del documento de paredes construido por el jugador; se reconstruyen al cargar junto con la proyección arquitectónica. Los contadores de arquitectura del jugador siguen diferenciados.

## Verificación y alcance

[Aceptación y capturas del ejecutable](../40_TESTING/EDITOR_V2_ROOM_K5_20261016.md). Se verifica la asociación de los cuatro taburetes, rechazo de solapamiento real, aperturas y colisión de paredes, selección K5, oscilación acotada, invariancia de poses/economía/historial y guardado/carga de los 43 muebles.

La aceptación no certifica una jornada completa de clientes atendidos en la nueva barra ni todas las rutas de navegación del local. La valoración visual del ejecutable corresponde al creador. El cambio no sustituye las representaciones provisionales de personajes ni otros fixtures ajenos al conjunto retirado. No se declara cerrado el Editor V2 global ni integrado en MASTER.
