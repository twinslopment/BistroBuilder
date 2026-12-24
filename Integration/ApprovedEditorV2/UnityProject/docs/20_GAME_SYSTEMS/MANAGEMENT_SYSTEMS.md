# Bistro Builder — sistemas de gestión

## Inventario / Almacén (2.2)

Carta, Inventario y Proveedores presentan unidades de cocina. Los 85 ingredientes del catálogo tienen un perfil que define cuánto representa una unidad. Un envase repone las unidades que corresponden a su contenido y conserva su precio del catálogo. Receta, stock y pedidos usan la misma conversión. Las cantidades canónicas de lotes y partidas se conservan para mantener la contabilidad y la compatibilidad.

Para esta versión, los platos se elaboran a partir de ingredientes básicos. Las aceitunas aliñadas usan aceitunas verdes, aceite, ajo y sal. Se conserva el identificador de la aceituna para que los lotes y ofertas existentes mantengan su vínculo.
Un único almacén jugable. Lotes internos no se gestionan manualmente; FEFO, caducidad/deterioro lento y realista, recepciones, mínimos, alertas y previsión. Desperdicio/mermas profundas quedan descartados del alcance actual.

## Proveedores (2.3)
Datos maestros separados de mercado dinámico y estado de partida. Pedidos con ciclo `Draft → Confirmed → PendingDelivery → InDelivery → Delivered / Cancelled`. Formatos comerciales y ofertas desde V1. Editores de Proveedores e Ingredientes mantienen logos/imágenes, Undo/Redo, Dirty y validación. La recomendación automática se denomina **Inteligente**.

El catálogo jugable reúne 30 proveedores con 371 ofertas base. La ampliación añade seis especialistas de carne, seis de pescado, seis de hortalizas y seis mayoristas. Los nuevos proveedores se desbloquean entre los días 4 y 28 de apertura. Las ofertas se publican desde la autoría en el catálogo canónico y reutilizan los ingredientes y formatos comerciales disponibles. Mercado Central y Hostelería Express venden los 31 ingredientes añadidos con la publicación completa. Al cargar una partida con una revisión de autoría anterior, las ofertas nuevas se añaden con sus valores base y el mercado conserva los precios, la disponibilidad y el historial guardados.

Mercado Central y Hostelería Express cubren desde el día 1 los 83 ingredientes que usan las 57 recetas. El vinagre de vino del gazpacho andaluz usa un paquete de ocho unidades de cocina. El formato conserva los identificadores de las dos ofertas existentes, por lo que sigue sirviendo para las cotizaciones guardadas.

En Catálogo, las tarjetas separan proveedor, formato, precio y disponibilidad. Las tarjetas y el directorio muestran el logotipo propio de cada uno de los 30 proveedores. Al consultar un ingrediente, su nombre aparece una vez sobre las ofertas. La paginación se muestra cuando hay más de tres ofertas.

En Catálogo, la ficha muestra una fotografía ampliable, precio por paquete, coste por unidad y disponibilidad. La cantidad y la compra permanecen visibles. El botón Condiciones abre el detalle comercial. Las 84 referencias de producto incluidas en la build tienen miniatura.

## Economía (3)
`BistroBuilderFinanceService` / `finance.runtime` es la única autoridad monetaria. Caja, ledger, ventas, costes, gastos, nóminas, resultados, históricos y financiación convergen en esa autoridad; otros dominios proyectan hechos económicos sin wallets paralelos.

La nómina contabiliza al cerrar una vez por partida, día y servicio. Suma los salarios de los camareros vinculados a la sesión y los cocineros y marmitones activos y disponibles del turno, con el mismo filtro que usa Cocina al asignar tareas. Las partidas conservan los movimientos históricos ya asentados.

## Personal (4)
`EmployeeId` persistente no es `WaiterId`. Personal posee identidad laboral, salario, experiencia, habilidades y estado del empleado; el binding de sesión conecta empleados con agentes operativos. `WaiterTaskCoordinator` conserva autoridad de tareas.

## Horarios (5)
`staff.schedule` planifica por día y servicio, calcula la cobertura y el coste proyectado, y filtra los empleados elegibles para la sesión. Los turnos se pueden editar con el local cerrado o en preparación. Desde el modo normal, la apertura exige al menos un camarero, un cocinero y un marmitón disponibles y asignados al turno actual. La partida nueva trae camarero y cocinero; el marmitón lo contrata el jugador en Personal → Candidatos y sin él no se abre (D-051). Si a la plantilla le falta un puesto y tampoco hay candidatos, el mercado ofrece uno para que nunca quede bloqueada la apertura. Si falta alguno, el jugador puede asignar personal, copiar el turno anterior o completar la cobertura desde Personal → Horarios. Antes de admitir clientes el servicio comprueba que la sala utiliza los camareros asignados. Cocina selecciona entre los cocineros disponibles del turno. Los cocineros y marmitones del turno pueden cambiar de disponibilidad o salir de la plantilla tras el cierre. La recuperación del plan mínimo durante la primera apertura conserva el flujo inicial de las partidas anteriores.

## Reservas (6)
Gestiona capacidad y disponibilidad temporal/lógica de reservas de clientes, integrada con seating y servicio sin apropiarse de las reservas espaciales BBSIS.

## Marketing, Reputación y Progresión (7–9)
Marketing modifica demanda mediante acciones/costes definidos; Reputación refleja experiencia acumulada; Progresión gobierna avance/desbloqueos. Deben integrarse con Finanzas y servicio mediante contratos, no mediante estado monetario o satisfacción duplicado.

## Regla transversal
Presentation ofrece consulta y comandos. Ninguna pantalla escribe directamente en snapshots de estos dominios.
