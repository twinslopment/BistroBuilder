# Bistro Builder — servicio, clientes, comandas, cocina y sala

## Clientes y mesas
El servicio debe mantener grupos/clientes, seating, consumo individual y compartido, cuenta y limpieza. La ficha contextual del cliente/mesa expone información básica y acciones operativas como `Disculpa`, `Explicar demora` o `Agilizar cuenta` cuando proceda.

Las condiciones de aparición, estados semánticos de espera y contrato de UI de estas acciones se centralizan en `docs/30_UI_UX/CONTEXTUAL_ACTION_CATALOG.md`. Los tiempos no se hardcodean en Presentation ni se duplican por acción. Mesa/Cliente reutiliza los contadores canónicos existentes para `WaitingForWaiter`, `WaitingForFood` y `WaitingForBill`. `TakeOrder` usa un perfil configurable; `FoodDelivery` deriva sus umbrales del tiempo esperado real de la comanda, calculado a partir de los tiempos de preparación efectivos de la carta de la partida y con fallback al catálogo canónico; `BillDelivery` conserva su perfil configurable. `Explicar demora` se habilita desde Demora y `Disculpa` desde Incidencia/Crítico o por fallos explícitos recuperables; ninguna de las dos acelera físicamente la tarea. `Agilizar cuenta` sigue siendo exclusiva de la cuenta y eleva únicamente la tarea real `DeliverBill` a través de `WaiterTaskCoordinator`. Recuperaciones, incidencias y priorización sobreviven a Save/Load sin crear autoridades paralelas.

## Comandas
La comanda canónica soporta líneas, consumidores múltiples y pases. En compartidos, una línea puede permanecer `Served` hasta que todos los consumidores hayan reclamado/consumido; los pases se liberan según política. La autoridad de estados de línea no pertenece a Kitchen ni a UI.

Paella valenciana, arroz negro, arroz del senyoret y fideuá requieren que al menos dos clientes de la misma mesa elijan el mismo plato. Cada preparación cubre de dos a seis personas. Si lo eligen más de seis y hay existencias, la comanda reparte las raciones entre varias preparaciones equilibradas (siete dan cuatro y tres). Quien quede sin un grupo válido elige otro plato disponible. La carta muestra el rango y el precio por persona. Se conserva la receta de un comensal y la comanda multiplica el precio y la reserva de ingredientes por las raciones de cada preparación. El arroz con leche se pide por raciones individuales. Solo se activa esta regla en fichas de platos configurados para compartir.

### Un plato y una bebida por comensal (D-053)

Cada comensal pide **un plato y una bebida**. La mesa no pide un plato de centro aparte ni un segundo pase, así que el camarero nunca deja un plato encima de otro. Los platos para varios (paella, fideuá) siguen contando como el plato de quienes los eligen. El reparto se define en `BB_Default_Order_Composition_367F`. Durante la comida no se retira nada. Cuando el grupo paga y se va, el camarero limpia y los platos y las bebidas se desvanecen a la segunda pasada del paño.

### Falta de existencias (D-052)

La mesa pide solo lo que la despensa cubre para **todo** el grupo. `BistroBuilderOrderCompositionService` descuenta cada línea en `BistroBuilderOrderStockLedger` con la misma regla que usa después la reserva de inventario. Si la comanda completa no cabe, renuncia primero a los platos para varios y, después, reparte aquello de lo que quedan más raciones. Una bebida agotada no impide la comanda.

Si no hay comida para todos, el grupo se marcha sin pedir. La mesa queda `Free` porque no se ha usado, `OrderSystem.GroupLeftWithoutOrder` lo comunica y cuenta como grupo perdido en el cierre, aviso en Actividad y mala valoración de la visita. Cualquier otro fallo al tomar nota se reintenta como máximo tres veces y después el grupo también se marcha: un camarero nunca queda en bucle en una mesa.

`BistroBuilderPantryWatch` vigila si queda género para servir algún plato de la carta. Cuando no queda, el juego muestra el aviso **Despensa vacía** con acceso a Proveedores y lo fija como crítico en Actividad. El aviso se retira al reponer. Si el jugador lo cierra, vuelve a salir la próxima vez que se vacíe o al abrir el servicio. Los clientes siguen llegando aunque no haya género.

### Catálogo de platos

La primera tanda del 25/11 llevó el catálogo canónico a 25 platos. Incorporó pan con tomate, tortilla de patatas, flan, merluza al horno, croquetas de bacalao, calamares a la romana, pollo al ajillo y sepia a la plancha. Mercado Central y Hostelería Express añadieron calamar, perejil y vino blanco para cocinar.

La segunda tanda lleva el catálogo a 33 fichas con boquerones en vinagre, queso manchego, albóndigas en salsa, merluza a la marinera, croquetas de merluza, secreto a la plancha, natillas y champiñones al ajillo. Los platos conservan la fotografía, el precio y la receta para un comensal del Catálogo Maestro. La selección aprovecha merluza, patata, leche, huevo, perejil y vino ya disponibles. Los platos recorren su estación de preparación y el emplatado. En las partidas existentes se añaden a la carta desde Platos. Los ingredientes nuevos se compran antes de ofrecer los platos que los necesitan.

La publicación completa reúne las 52 fichas del Catálogo Maestro y cinco referencias propias del juego. Añade 24 platos y actualiza en su sitio aceitunas aliñadas, fabada asturiana y tarta de queso. Las tres conservan su identificador de plato y receta. La tarta conserva su ruta de pastelería y emplatado para que un servicio guardado pueda retomarla en la misma estación. Las cartas existentes conservan su selección y sus precios guardados. Las nuevas fichas están disponibles en Carta → Platos con el restaurante cerrado.

## Cocina
Estados operativos visibles: **Fluida / Cargada / Saturada / Bloqueada**. Acciones de gestión aprobadas: **Reducir entrada**, **Pausar nuevas comandas** por plato y **Priorizar comanda** con máximo 3 prioridades simultáneas.

El puesto de emplatado tiene tres plazas simultáneas. Cada preparación, incluidas las compartidas, ocupa una plaza y libera la anterior al avanzar de estación. Cocina comprueba las plazas físicas libres y sus permisos de uso. Si todas están ocupadas, el siguiente plato espera en cola. La partida guarda la plaza real de las preparaciones activas.

### Equipo instalado y oferta

La apertura comprueba que las zonas de Cocina operativas tienen una mesa de trabajo, un puesto de lavado (fregadero o lavavajillas), una nevera y un cubo de basura instalados. Además, debe quedar al menos un plato de comida disponible para el servicio. La carta conserva la selección del jugador y muestra el equipo que falta en cada receta bloqueada. Los pedidos aceptados y las etapas guardadas conservan su ejecución.

La preparación fría y el emplatado usan la mesa de trabajo. Cada ruta caliente exige sus fogones, plancha, horno o freidora según el catálogo. En pastelería la tarta de queso y el flan necesitan horno, mientras que el arroz con leche, las natillas y las torrijas necesitan fogones. La freidora necesita un apoyo y una campana situada encima en la misma cocina. Las fichas de barra usan un puesto de servicio de barra.

### Puestos de trabajo

Cada estación trabaja delante de los muebles que instaló el jugador: `BistroBuilderInstalledKitchenEquipment.TryGetWorkPoint` reparte sus huecos entre los muebles de ese tipo. Los puntos fijos del contrato espacial solo valen para escenas sin cocina instalada. Un plato aceptado siempre se puede cocinar: ni una pared ni un mueble vecino bloquean su puesto, y solo espera si el hueco lo ocupa otra tarea. El punto de recogida de los camareros (`KitchenSystem.PickupPoint`) sigue siendo fijo.

### Llegada de clientes

Los grupos entran de uno en uno aunque lleguen a la vez, por ejemplo dos reservas a la misma hora. Un grupo sin ruta la vuelve a pedir. Uno que lleva 6 segundos sin poder avanzar pasa de lado siguiendo su ruta. Sin barra instalada, quien venía a la barra pide mesa.

### Ritmo de una visita (D-054)

A velocidad ×1, un segundo real es un minuto de juego. Una visita dura, desde que el grupo se sienta hasta que se levanta, unos 55 segundos para una persona, 75 para dos y 90 para cuatro, y cerca de la mitad es comer. `BistroBuilderServiceTempo` es la única fuente de estos tiempos: los servicios los adoptan al arrancar la partida y prevalecen sobre los valores guardados en la escena.

- **Pedir:** carta y nota duran más cuantos más comensales hay.
- **Cocinar:** un minuto de receta es un segundo real, entre 1,5 y 20 segundos por plato.
- **Servir:** el primer plato listo espera hasta 8 segundos de juego a los demás platos del mismo pase, para llevar la mesa junta. Un camarero lleva hasta cuatro platos por viaje. Los camareros con gestos conservan los tres para los que está compuesta su bandeja.
- **Comer:** depende del tamaño del grupo y de la elaboración del plato. Si un comensal pide varios pases, el tiempo se reparte entre ellos.
- **Paciencia:** la espera de comida que un cliente considera normal es la cocción en segundos reales más 25 segundos de servicio. Antes se comparaba con los segundos de receta sin convertir y casi nunca le parecía larga.
- **Llegadas:** los grupos llegan más espaciados porque cada mesa se ocupa más tiempo.

### Lavado y residuos

El puesto de lavado y el cubo son requisitos de apertura. El fregadero cubre el lavado manual y el lavavajillas cubre la misma función por cargas. La vajilla la lava el **marmitón** (D-051). Cada mesa que un camarero termina de limpiar deja una tanda de platos y el marmitón del turno la lava en ese momento, una detrás de otra si se juntan varias. Con lavavajillas y fregadero instalados a la vez usa siempre el lavavajillas (abrir, colocar los platos, cerrar); sin lavavajillas usa el fregadero (dejar los platos en la pila y fregarlos con la esponja). Los restos de preparación y recogida se llevan al cubo por tandas.

`BistroBuilderKitchenPorterService` cuenta las tandas a partir de `TableCleaningServiceFlow.TableCleaned`. `BistroBuilderInstalledKitchenEquipment` dice qué puestos de lavado son válidos y Staff Schedule quién trabaja. `MarmitonPresencia` y `MarmitonAgente` solo lo representan. Lavar no bloquea la mesa, la comanda ni el cierre del servicio; una tanda a medias no se guarda en la partida. Cualquier fregadero o lavavajillas nuevo se conecta añadiendo `MuebleMarmiton` a su prefab.

### Cocinero en la cocina

`CocineroPresencia` y `CocineroAgente` representan a los cocineros del turno en los puestos reales: corta en la mesa de trabajo y sofríe, remueve y sazona en los fogones, según las tareas de `BistroBuilderAdvancedKitchenService`. No deciden tiempos, asignaciones ni estados. El salteado se representa siempre con la misma pieza y todavía no hay gesto de nevera ni de horno. `CocineroMontaje.Montar` regenera sus prefabs desde `Art/Characters/MeshyCook`.

`CocinaDemostracion` monta una cocina amueblada para revisión. Solo se activa con `--bb-demo-cocina` o con el archivo `DEMO_COCINA.txt` junto al ejecutable, y guarda en una carpeta propia.

## Camareros
Los camareros recorren la sala a 1,45 m/s con pasos de unos 70 cm. `BistroBuilderWaiterGait` coloca cadera, piernas y brazo libre sobre la captura. El pie que pisa no patina y quien se detiene a ceder el paso espera de pie. `BistroBuilderWaiterChoreography` y `BistroBuilderWaiterBody` hacen los gestos de servicio con la vajilla real y no alargan el tiempo por mesa. En el pase se respeta la cola aunque el juego sufra un tirón y quien va de vacío se aparta del que sale con la bandeja cargada. El camarero que se queda libre entre las mesas vuelve a su sitio junto a la cocina para no tapar los pasillos.

Gestión por zonas: comedor interior, terraza, barra y apoyo. Asignación automática considera cercanía, carga y prioridad; jefe de sala opcional. No existen descansos manuales como minijuego. Personal laboral y agentes runtime siguen siendo dominios separados.

### Rangos de mesas (D-049)
Modelo **rango + ayudantes**. Concreta D-007 sin sustituirla.

- **Rango:** cada camarero titular tiene un conjunto fijo de mesas dentro de su zona principal. Un rango nunca mezcla zonas (interior, terraza, barra). Por defecto se reparte automáticamente por zona; el jugador puede redibujar los rangos en planificación/Modo Edición.
- **Capacidad:** se mide en comensales, no en mesas, y depende del nivel del camarero. Valores iniciales, configurables por datos (D-001): principiante 16, veterano 24. Referencia real: 4–6 mesas en servicio normal.
- **Tareas del titular (relación con el cliente):** recibir la mesa, tomar nota, cuenta y cobro. Las hace siempre el titular del rango y nunca salen de su zona principal.
- **Tareas de apoyo:** llevar platos desde el pase, retirar y limpiar. Las hace cualquier camarero libre, con preferencia por el titular y después por la misma zona.
- **Cruce de zona:** solo para apoyo y solo si el camarero tiene esa zona como secundaria (`BistroBuilderAdvancedWaiterProfile.secondaryZoneIds`), está libre y la zona destino va saturada. El recorrido extra es un coste real de tiempo.
- **Saturación de rango:** una mesa nueva se asigna al rango con hueco de la misma zona; el jefe de sala (opcional) o la asignación automática hace el reparto. La política de asignación de mesa decide; BBSIS/Navigation resuelven viabilidad y desplazamiento.
- **Zona sin titular:** sus mesas se cierran; la asignación de mesa no las ofrece. Avisos obligatorios:
  1. *Planificación:* cada zona muestra camareros y comensales cubiertos ("Terraza: 0 camareros · 24 comensales"); la zona sin titular sale en rojo con "se cerrará al abrir el servicio" y acceso directo a asignar.
  2. *Servicio:* mesas visiblemente cerradas en el mundo (sillas recogidas o cartel) e indicador discreto en HUD ("Terraza cerrada · sin camarero"); si el titular se va a mitad de servicio, notificación no modal con acceso a asignar.
  3. *Cierre del día:* línea de consecuencia ("Terraza cerrada 3 h: 14 clientes no pudieron sentarse, ≈ 420 € estimados").
- **Clima:** si la terraza se cierra por clima, sus camareros pasan automáticamente a apoyo interior y vuelven al reabrirse.

## Entrada, sala y barra
La espera general se representa mediante lista virtual, evitando masas físicas innecesarias. Solo la barra mantiene espera física cuando corresponde. El HUD puede mostrar `Espera: X clientes`.

## Asignación de mesa
Algoritmos de política previstos/aprobados: **Equilibrado**, **Priorizar satisfacción**, **Rotación**, **Proteger reservas** y **Equilibrar zonas**. La política selecciona; BBSIS/Navigation resuelven viabilidad y desplazamiento.

## Fin de servicio/día
El cierre debe agotar o resolver trabajo operativo, consolidar resultados económicos/experiencia y dejar un estado persistible coherente para el siguiente ciclo. El Bloque 15 V1 está cerrado; extensiones deben integrarse sin crear un segundo cierre de día.

## Regla de experiencia
`Caja` y `Satisfacción` en HUD se refieren al servicio actual. Las métricas históricas pertenecen a sus sistemas de gestión/reputación correspondientes.
