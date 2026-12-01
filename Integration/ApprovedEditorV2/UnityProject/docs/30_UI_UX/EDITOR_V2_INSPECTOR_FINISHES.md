# Editor V2 — acabados operativos en la ficha B

## Petición y alcance — 16/10/2026

El creador pide conectar los controles pendientes de la ficha B. Esta revisión sustituye su estado previo de consulta en materiales y variantes. Conserva la composición visual aprobada y las reglas de tamaño: ancho/profundidad únicamente en mesas configurables, altura fija, aforo y presupuesto de ampliación desde sus autoridades existentes.

## Experiencia del jugador

El catálogo permite preparar un acabado antes de colocar el mueble. La creación recibe esa configuración y la representación flotante muestra los materiales actuales. Cambiar o cancelar un borrador no cobra ni crea acciones globales. Confirmar la creación conserva el acabado en la instancia comprada.

En un mueble colocado, una miniatura de Variantes aplica un conjunto completo publicado. La muestra de Materiales abre un selector de acabados compatibles con esa superficie; cambiar una zona conserva las demás. La foto grande, las muestras y la selección de variante siguen al estado real, también tras Deshacer/Rehacer. Elegir un estado ya seleccionado no añade una acción vacía.

Cada clic que cambia un mueble colocado constituye una acción global reversible. Duplicar conserva acabado y escala. Guardar/cargar restaura los IDs de variante y las excepciones por superficie. Los guardados anteriores sin esos campos cargan el acabado original aprobado.

La granularidad procede de los Material Slots reales. Un modelo con un único material ofrece **Acabado general**; no se inventan zonas independientes para patas, tapizado o tablero cuando su malla/material no las separa. Con varios materiales se muestran sus superficies reales.

## Contenido disponible

El catálogo actual dispone de cuatro alternativas por artículo: Original, Cálido, Grafito y Oliva. Son alternativas tonales de los materiales existentes, conservando mapas, shader, transparencias, UV y geometría; el acabado actual permanece como predeterminado. Los acabados originales ya registrados se reutilizan desde la biblioteca canónica. Las opciones de cada zona se publican explícitamente para impedir asignar el atlas o los mapas de otra superficie.

Los perfiles y materiales derivados se validan y registran mediante FurnitureFinishPublisher y se publican como datos en `Assets/Generated/FurnitureFinishes/InspectorB`; los prefabs publicados solo reciben el binding de configuración. Los modelos importados y los materiales originales no se recolorean ni sobrescriben. La herramienta de autoría BBFFVAS continúa siendo interna: el jugador selecciona contenido publicado, no publica materiales ni clasifica superficies.

No hay una tarifa adicional de acabados definida en el contenido actual. Cambiarlos no escribe movimientos en Finance. La compra conserva el precio del artículo y la ampliación de mesas sigue usando su cotización y cobro existentes. No se inventa una tarifa para habilitar un botón.

## Autoridades y estado

`FurnitureFinishConfiguration` contiene exclusivamente IDs estables y una copia de las excepciones por zona. `FurnitureFinishRuntimeBinding` aplica el estado a la instancia mediante un preflight completo de todos los bindings antes de asignar materiales. Nunca modifica propiedades de un Material compartido. Las opciones se validan contra el perfil y los IDs permitidos de cada zona.

Las solicitudes pasan por `RestaurantEditInteractionController` y `BistroBuilderFurnitureFinishEditing`. Una edición colocada registra `Configure` en el historial de Placement, ordenado por el historial global existente. No hay una segunda pila de Undo ni una persistencia visual paralela. Las operaciones activas incompatibles se rechazan con un mensaje, manteniendo el estado previo.

`RestaurantStructureSaveSectionProvider` captura/restaura la configuración dentro de cada registro de mueble. Valida variantes y acabados desconocidos antes de reconstruir la escena. El campo opcional mantiene compatibilidad con partidas antiguas. La compra, eliminación y sus historiales conservan la misma instancia y sus materiales; Duplicar aplica la configuración a la copia antes de validarla y cobrarla.

El proxy flotante escucha cambios del binding para actualizar sus materiales, preservando su elevación y los contratos físicos. No posee ni decide la selección del acabado.

## Fotografías y controles

Las variantes publicadas incorporan fotografías nativas de 1024 × 1024 del modelo real, con el contexto de restaurante ya autorado para cada artículo. Las combinaciones por superficie se renderizan bajo demanda usando copias de malla sin scripts de gameplay. Conservan el contexto y calculan contacto a partir de la geometría. Las variantes de proyecto que reutilizan una foto aprobada heredan su contexto, incluido el salón oscuro y el encuadre de la barra. La caché contiene como máximo ocho fotografías; los materiales compartidos, luces y ambiente de la escena se restauran tras renderizar.

Favoritos, zoom, plegado, medidas/presets, cadena de proporciones, rotación y coste conservan sus rutas reales. El zoom utiliza la imagen del acabado seleccionado. Abrir otro selector o plegar la ficha cierra los menús anteriores.

[Aceptación y capturas del ejecutable](../40_TESTING/EDITOR_V2_INSPECTOR_FUNCTIONAL_20261016.md).
