# Bistro Builder — Construction Authoring / hardening de Bloque 18

## Estado reconciliado
El núcleo lógico de Bloque 18 llegó a cerrar una batería reportada de 84/84 autotests y se declaró V1 cerrado en un punto del desarrollo. Playtests posteriores demostraron que **la experiencia de construcción todavía no estaba lista para jugador**, por lo que Construction Authoring/18N continúa como hardening y UX activa.

## Núcleo ya cubierto
- paredes con IDs estables y uniones T/X;
- habitaciones automáticas, split/merge y `RoomId`;
- openings/puertas sobre segmentos;
- geometría y casos cóncavos;
- Undo/Redo y modelo Draft/Baseline;
- persistencia y restauración;
- integración con Economía, BBSIS y Navigation.

## Problemas reales detectados en playtest
- mover o eliminar mesas/sillas podía dejar la aplicación pensando;
- `Confirmar`, `Validar` y `Guardar` no daban feedback perceptible suficiente;
- la pantalla inicial de diseño podía permanecer visible/bloqueando;
- no era evidente cómo crear una pared o una habitación desde la UI;
- tener infraestructura correcta no bastaba para explicar al jugador qué podía hacer.

## Decisiones de hardening
- preservar núcleo autoritativo existente; no reconstruir BBACS/BBSIS/Nav/SaveGame desde cero;
- previews son no autoritativos y nunca hacen commit por sí solos;
- selección directa, snapping visible, recálculo/recentrado topológico y Undo por gesto;
- puertas/ventanas usan `Openings` + segmentos, no CSG como autoridad;
- V1 no incluye múltiples pisos, tejados, paredes curvas ni CAD avanzado;
- auditar cambios locales y ramas antes de integrar; nunca descartar trabajo ajeno automáticamente.

## Gate player-ready
Un usuario debe poder abrir Modo Edición y, sin conocer el código, crear una habitación/pared, añadir una puerta, colocar/mover/eliminar mobiliario, entender validez/coste, confirmar, guardar, cargar y continuar editando con respuesta fluida y feedback inequívoco.

## Taller D operativo — 17/10/2026

La presentación evoluciona al taller D aprobado por el creador: herramientas/medidas reales, aberturas y secciones contextuales; Superficies añade cinco destinos con veinte materiales, medidas compartidas con Finance y persistencia del documento existente. [Diseño](../30_UI_UX/EDITOR_V2_WORKSHOP_D.md) · [Pruebas Windows](../40_TESTING/EDITOR_V2_WORKSHOP_D_20261017.md). Conserva el alcance y gates globales indicados anteriormente.

## Encuentro estructural con el perímetro — D-050

Al acercar el extremo de un tabique a la fachada, el trazado se ajusta al eje
del perímetro. Las habitaciones reutilizan los tramos coincidentes como lados
del recinto. Ambos gestos conservan las autoridades de estructura, coste y
persistencia.

La revisión aprobada el 16/12/2026 modela un redondeo cóncavo tangente en la
malla del tabique. `BistroBuilderWallEndFillet` calcula un radio de hasta 18 cm
según el tramo disponible y los huecos. `BistroBuilderWallGeometryBuilder`
usa esa geometría para el muro y su colisionador de malla. El borrador y la
estructura aplicada se calculan con los mismos ejes, alturas y aberturas.
La forma se reconstruye a partir del documento existente al cargar.

El revestimiento y el zócalo siguen el perfil estructural. La aprobación
visual se comprobó primero con el muro desnudo y después con salvia y roble,
y con cal y grafito. Para evaluar futuras revisiones, captura el mismo
encuentro desde dentro del local y conserva el arranque Ivory en el recorrido.
[Verificación y zooms](../../../../../docs/40_TESTING/EDITOR_V2_UNIONES_ESTRUCTURALES_20261216.md).

## Tipos de habitación en el editor

Al cerrar un recinto con Habitación, Pared o Módulo, el editor propone Cocina,
Baño Hombres y Baño Mujeres. El jugador puede conservar el uso seleccionado con
Habitación o dejar sin asignar un recinto cerrado con Pared o Módulo. Cancelar
descarta el trazado pendiente. Las paredes y el uso se guardan en la misma
acción del historial. Una pared suelta no abre el diálogo.

Cocina requiere 6 m² y una anchura mínima de 2 m. Cada baño requiere 3 m² y
una anchura mínima de 1,4 m. Son medidas de juego sobre los contornos
arquitectónicos. El aviso muestra el mínimo y las medidas del recinto. Si
hay artículos incompatibles, se pide reubicarlos o venderlos antes de
asignar el uso. Aplicar vuelve a comprobar las dimensiones de los recintos
clasificados.

El documento existente conserva el tipo y el ID de la habitación. El registro
espacial usa la misma geometría para validar que el mueble entero quepa
dentro. Cocinas construidas usan la capacidad canónica de producción de
comida. Los baños comparten los artículos y acabados sanitarios generales.
Cada definición puede declarar usos admitidos, incluidos los artículos
reservados a un solo tipo de baño.

## Equipamiento y puertas de baño

En **Colocar → Baño** se agrupan los artículos sanitarios. El catálogo abre
esta categoría al seleccionar el interior de un baño. Las puertas son
variantes del hueco constructivo. Se eligen desde **Baño** o **Construir →
Puerta**, se colocan en una pared y se guardan por su identificador de
modelo. El hueco usa las medidas publicadas del marco o de la hoja.

El espejo, el dispensador, el secamanos y el portarrollos se orientan hacia
el interior al apuntar a una pared de baño. BBSIS comprueba que la instalación
quepa por completo en la cara del muro, respete su altura y deje libres los
huecos. Una reforma que quite el apoyo requiere reubicar el accesorio antes de
aplicarse. Al cargar partidas anteriores, se busca un apoyo en el mismo baño
para los accesorios sin anclaje. Si no hay un apoyo válido, se conserva su
posición guardada hasta que el jugador los reubique.
