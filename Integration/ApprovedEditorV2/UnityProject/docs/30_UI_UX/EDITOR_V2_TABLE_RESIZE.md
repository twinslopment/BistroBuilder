# Editor V2 — mesas paramétricas y plazas adaptativas

## Decisión del creador — 16/10/2026

El escalado global de la primera entrega E deforma las patas y los pies. El creador exige conservar una construcción proporcionada y realista, adaptar los comensales al ancho/profundidad y habilitar el redimensionado **solo para mesas**. Esta decisión restringe D-040 y sustituye la capacidad fija para las mesas que tengan un perfil paramétrico; las demás configuraciones conservan su comportamiento.

## Construcción

`RestaurantTableResizeDefinition` contiene las cotas legales, las zonas de construcción, la distribución de apoyos y las reglas de plazas. Los tres modelos publicados tienen perfiles explícitos en `Assets/Data/Restaurant/TableResizing`. El manifiesto de contenido relaciona IDs estables y parámetros; no hay condiciones por nombre/ID en el algoritmo.

`BistroBuilderTableParametricGeometry` reconstruye una malla visual por instancia desde los vértices originales. En los dos modelos con apoyos dobles, estos se desplazan en ancho conservando su sección; el tramo central del travesaño ajusta su longitud. En el modelo de pedestal central, la base conserva su tamaño horizontal. El tablero adapta su superficie conservando el grosor y los bordes. La altura no se puede editar: los gestos, el inspector, el borrador de catálogo y la colocación provisional rechazan cualquier cambio de Y. El código de reconstrucción vertical se conserva únicamente para representar fielmente partidas anteriores; cambiar ancho/profundidad mantiene la altura persistida actual. La unión superior dispone de una transición acotada según el perfil.

Los materiales, UV, triángulos y mallas importadas compartidas permanecen intactos. Normales y tangentes se transforman mediante la derivada de la deformación, conservando el sombreado original. Los límites impiden invertir la zona de extensión. No se reconstruye la malla mientras las medidas permanezcan iguales; las mesas sin modificar no duplican sus mallas.

La escala de la raíz sigue siendo el estado canónico persistido para las dimensiones, las huellas y el guardado. La compensación visual elimina el ensanchamiento global de los pies/patas. Cancelar, historial y carga reconstruyen la representación desde ese estado, también con el juego pausado.

## Plazas y sillas

`RestaurantTableSeatingConfiguration` es la autoridad de plazas: resuelve la distribución adaptativa mediante el perfil y la huella actual. `RestaurantTable.Capacity`, los slots y BBSIS consumen esa misma distribución. El ancho/profundidad cambia la capacidad cuando cruza el espacio necesario para otra plaza. La altura no añade comensales.

El paso de confort se publica por perfil, nunca por debajo de `MinimumSpacePerCustomer` de la definición existente. Se reservan márgenes en extremos/esquinas y se aplica el máximo del perfil. Los originales conservan sus capacidades: 2, 2 y 4 plazas.

El inspector muestra `N plazas · M con silla` y la etiqueta E muestra plazas/coste durante el gesto. `UsableCapacity` requiere sillas reales asociadas por `RestaurantSeatingTopologyService`; `CanSeatGroup` no admite un grupo mayor que esa capacidad utilizable. Ampliar no crea ni cobra sillas automáticamente. Una silla añadida posteriormente habilita su plaza al pasar por la colocación/topología existentes.

Las sillas que ya pertenecen a la mesa participan mediante sus poses. Se mantienen en el mismo lado, se reparten entre sus nuevos slots, conservan escala y apoyo en el suelo y siguen mirando al tablero. Los empates se alternan entre lados opuestos para mantener un reparto equilibrado. La topología existente recalcula las asociaciones; el redimensionado no inventa un registro de plazas independiente.

Una reducción que deje más sillas que slots identifica todas las sobrantes por lado y las resalta durante la previsualización. Al soltar se restauran exactamente las medidas y poses anteriores y aparece el aviso «Para reducir esta mesa a N plazas, debes reubicar o vender las M sillas resaltadas». No se modifica Finanzas ni el historial y no se venden, destruyen, compran ni almacenan sillas automáticamente. El jugador las resuelve mediante las herramientas ordinarias. «Entendido» oculta el aviso conservando los resaltados; seleccionar una silla o cancelar su traslado tampoco los borra. Los resaltados se retiran al finalizar el traslado/venta, iniciar otro redimensionado, cambiar el contexto de la mesa o salir del modo edición. BBSIS comprueba mesa, sillas, retirada/acceso y límites: una plaza sin acceso suficiente no valida una ampliación.

## Transacción e interfaz

Se conserva E · Grafito y oro, el presupuesto y los modificadores de precisión. Un gesto genera un único comando global para mesa y sillas. Escape/pérdida de foco restaura todo. El historial aplica la escala y todas las poses de destino **antes** de validar BBSIS; si ese destino está ocupado, restaura el grupo actual y Finanzas no realiza la compensación.

Deshacer/rehacer conserva exactamente el coste ya pagado. No hay compra, venta ni devolución de sillas por cambiar el tamaño de la mesa. La tarifa de ampliación continúa parametrizada por Finanzas como en la entrega E.

La cadena del inspector vincula únicamente ancho y profundidad. La altura es independiente. Las cotas del perfil se aplican a arrastre, escritura numérica y preparación desde catálogo. Los demás muebles muestran medidas de consulta, carecen de aros y rechazan el comando de tamaño; sus operaciones de colocación y rotación continúan disponibles.

## Publicación y validación

`BistroBuilderTableResizeAuthoring.Install` instala idempotentemente los perfiles/componentes en los prefabs publicados y desactiva `CanResize` en los demás artículos del catálogo. Una nueva familia necesita su perfil explícito antes de permitir el cambio de tamaño. Si SAVIC vuelve a generar estos prefabs, debe ejecutarse la instalación de perfiles como paso de entrega.

La evidencia Windows y las comprobaciones de geometría, sillas, economía, entrada, historial y guardado se registran en [EDITOR_V2_TABLE_RESIZE_20261016.md](../40_TESTING/EDITOR_V2_TABLE_RESIZE_20261016.md). La aceptación visual final corresponde a la prueba del creador.


## Altura fija y reducción asistida — D-042, 16/10/2026

El creador elimina la edición de altura para conservar la relación con clientes y vajilla. Solo ancho y profundidad aparecen como campos y aros. El panel libera la fila de altura y adelanta el presupuesto, rotación y materiales. La expansión sigue creando únicamente huecos disponibles para sillas reales. [Pruebas y capturas Windows](../40_TESTING/EDITOR_V2_WIDTH_DEPTH_20261016.md).


## Resaltado K5 de sillas sobrantes — D-043, 16/10/2026

Los recuadros de sillas se sustituyen por una envolvente satinada transparente sobre su malla real. La elevación y microoscilación de la envolvente son exclusivamente visuales; la reducción sigue restaurando exactamente mesa/sillas y conserva el aviso de reubicar o vender, sin cargos ni almacén. Seleccionar una silla mantiene las otras afectadas. [Diseño K5](EDITOR_V2_K5_PREMISES.md) · [Aceptación y capturas](../40_TESTING/EDITOR_V2_ROOM_K5_20261016.md).


## Inspector editorial B — D-045

La representación derecha utiliza la ficha B aprobada: ancho/profundidad en columnas, aforo real y coste al pie sincronizados con el gesto E. El catálogo cotiza desde las medidas publicadas y la creación configurada cobra base más ampliación mediante la misma transacción de compra. Deshacer/rehacer compensa el importe completo; previsualizar no cobra. La altura permanece ausente; los demás muebles muestran medidas de consulta. [Diseño del panel](EDITOR_V2_INSPECTOR_B.md) · [Pruebas y capturas](../40_TESTING/EDITOR_V2_INSPECTOR_B_20261016.md).
