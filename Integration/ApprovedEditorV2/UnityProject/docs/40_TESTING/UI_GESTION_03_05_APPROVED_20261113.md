# Integración 03–05 y pruebas de todos los menús — 13/11/2026

Resultado del ejecutable real: **PASS**, 527 comprobaciones, 126 capturas, sin Error/Exception/Assert durante el recorrido. Compilación: **0 errores y 12 avisos**. Los avisos de compilación corresponden a código anterior (API TMP obsoleta, campos y eventos sin uso); no se presentan como corregidos.

Se integran Inventario, Proveedores y Reservas en `Integration/ApprovedEditorV2/UnityProject`. Los diez bloques de Modo Juego usan su presentación aprobada, Roboto Condensed, V21 y E5.5. El ejecutable es `Builds/BistroBuilder_GestionCompleta_20261113/BistroBuilder.exe`; `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` lo abre sin argumentos de QA ni saltos del inicio. Debe conservarse la carpeta completa de la build.

## Cómo repetir la batería

Desde la raíz del repositorio, con Unity 6000.3.19f1 cerrado para esta copia:

```powershell
& .\Tools\UIVisualMigration\BuildApprovedPreview.ps1 -RunQa
```

El perfil aislado es `BistroBuilderGestionCompletaPreview`. La prueba comienza en el menú Ivory, pulsa los botones reales por raycast y entra por el Editor V2 inicial. No carga una escena alternativa. Las pruebas transaccionales usan Universal SaveGame, reservan ranuras libres y restauran su punto de partida. Las preferencias de tamaño de texto y la pausa se restauran al terminar la presión.

`-RunQa -ManagementQaOnly` sirve para diagnóstico de 03–05; **no sustituye** a la ejecución acumulativa anterior que acredita esta entrega.

## Guion ejecutado

Cada fila describe acciones realizadas, el resultado esperado y la comprobación final. Los valores de ejemplo del HTML no se importan al gameplay.

| ID | Acciones ejecutadas | Resultado comprobado |
|---|---|---|
| G01 Inicio | Abrir el ejecutable; comprobar las tres opciones Ivory; pulsar Últimos retoques y Crear restaurante; continuar por el Editor V2 inicial; consultar Reservas antes de cualquier Load. | Escena aprobada, 43 colocaciones válidas y las diez mesas publicadas planificables desde una partida recién creada, sin omitir el inicio ni repararlas mediante una carga. |
| G02 Barras | Decorar iconos repetidamente; reactivar V21; recorrer tamaños 1280×720 y 1920×1080; texto 100/125/150 %; clima, satisfacción, nombre largo y velocidades. | Sin duplicados de iconos; E5.5 interactiva; límites físicos del contenido respetados. |
| P01 Personal | Plantilla, Candidatos y Horarios; abrir ficha; cancelar y confirmar contratación; renovar mercado dos veces; rellenar planificación; activar bloqueo de servicio; guardar y cargar. | Alta única; una renovación voluntaria diaria; planificación bloqueada durante servicio; fichaje y turnos persistidos. IDs inexistentes rechazados. |
| C01 Carta | Crear y programar carta; comprobar previsión sin activarla; editar carta secundaria y precio; intentar valores inválidos; salir con borrador; activar servicio; guardar y cargar. | Separación entre edición y carta efectiva; precios inválidos rechazados; borradores protegidos; cambios comerciales bloqueados durante servicio; reglas y precios restaurados. |
| I01 Existencias | Abrir las cuatro vistas; consultar físico/reservado/disponible; fijar mínimo cero; añadir una corrección revisada; invocar dos veces la confirmación. | Disponible = físico − reservado; mínimo sin movimiento ni cargo; corrección física única. |
| I02 Errores de stock | En mínimo: vacío, abc, −1, NaN, Infinity, 1e309 y entero desbordado. En corrección: los mismos y cero. | No se acepta el formulario ni se mueve stock. La corrección inválida no llega a confirmación. |
| I03 Concurrencia | Revisar corrección; modificar stock por el servicio canónico; intentar confirmar la revisión anterior; intentar cambiar de módulo con el modal abierto. | Revisión obsoleta rechazada; no se aplica dos veces ni se evade el modal. |
| I04 Movimientos/Recepciones | Buscar sin coincidencias; alternar Movimientos y Recepciones; recibir una compra real; buscar por nombre completo del proveedor y código PO; abrir su recepción; pulsar Ver movimientos y quitar el filtro; usar Ver recepción desde el pedido entregado. | Vacío explícito; búsquedas independientes; nombre comercial y referencia real visibles y buscables; recepción y movimientos enlazados; enlace del pedido a su recepción exacta por navegación V21. |
| S01 Proveedores/Catálogo | Abrir las cuatro vistas; consultar oferta real, formato, disponibilidad y condiciones; editar paquetes y añadir a borrador. | Se respetan mínimo e incremento; borrador editable; no hay cargo ni alta de stock por preparar un pedido. |
| S02 Paquetes inválidos | Introducir vacío, abc, −1, cero, 1.5, NaN y 2147483648. | Mensaje de validación y pedidos sin cambios. |
| S03 Compra inteligente | Analizar sin necesidades; elevar mínimo real de un ingrediente; comparar los tres planes; revisar y crear borradores por proveedor; duplicar callback; cancelar borradores de prueba; modificar política. | Propuesta poblada y vacía; un borrador por proveedor, sin cargo; política modificada invalida el análisis y desactiva su preparación. |
| S04 Cotización | Revisar compra y cerrar; volver a revisar; editar concurrentemente una línea; intentar confirmar la cotización anterior; revisar de nuevo y confirmar dos veces. | Cerrar no cobra; cotización obsoleta bloqueada; confirmación única con condiciones congeladas. |
| S05 Reparto y Caja | Avanzar las autoridades de calendario/mercado/logística hasta el día de reparto; ejecutar vehículo y conductor reales; esperar el handoff; repetirlo. | Un débito por el total congelado; recepción física exacta una vez; replay sin duplicar stock ni dinero; entrega visible en Inventario. |
| R01 Reservas | Abrir agenda; elegir otro día; probar formulario inválido; completar nombre, comensales, hora, duración y notas; intentar salir sin guardar y volver; revisar y confirmar dos veces. | Sin registros por error; salida protegida; un alta con mesa real asignada automáticamente. |
| R02 Entradas inválidas | Nombre en blanco; comensales 0/−1/13/2.5/desbordado; horas 24:00, 12:60 y abc; duración 0/−1/abc/desbordada; corregir y revisar notas de longitud máxima. | No se abre confirmación ni se crea una reserva por los errores. Las notas válidas extensas se leen completas mediante scroll, sin alta antes de confirmar. |
| R03 Capacidad e historial | Ocupar concurrentemente la mesa propuesta y confirmar la revisión anterior; cancelar el registro de prueba, revisar de nuevo y confirmar; editar nombre/hora; consultar solapamiento; cancelar primero el diálogo y después la reserva; revisar permisos en los siete estados. | Confirmación obsoleta bloqueada sin duplicar registros; identidad conservada; mesa excluida del intervalo ocupado; cancelación libera capacidad y conserva historial; permisos según ReservationEngine. |
| E01 Economía | Resumen, Resultados, Caja, Históricos y Financiación; liquidez, filtros y búsqueda; cancelar y confirmar préstamo; guardar/cargar. | Importes canónicos; préstamo/caja persistidos; cancelación sin desembolso ni ventas ficticias. |
| M01 Marketing | Catálogo y activas; búsqueda sin resultados; revisar/cancelar/contratar; guardar/cargar; cancelar campaña. | Un cargo exacto; vigencia y seguimiento reales; cancelación sin reembolso ni borrado de otros contratos. |
| RE01 Reputación | Valoración y opiniones; ausencia de datos, filtros y opinión real; comprobación de solo lectura y persistencia. | Agregados y opiniones de la autoridad, vacíos explícitos y sin mutación comercial. |
| O01 Opciones | Nueve categorías; volumen y preferencias; ventana/bordes/VSync/FPS; pausa externa; foco/Submit; guardar, sobrescribir, cargar, retirar ranura, doble confirmación y operación ocupada; autoguardado y salir. | Preferencias reales; pausas respetadas; guardado único; navegación bloqueada mientras hay operación; ranura retirada/inválida rechazada; salida confirmada. |
| A01 Actividad | Cuatro filtros; vacío; crítico oculto; agrupación; destino inexistente; comanda/contexto; guardar/cargar. | Feed real, crítico accesible, ausencia de destino controlada y contexto persistido. |
| X01 Persistencia cruzada | Guardar inventario/pedidos/reservas/Caja; modificar stock y cancelar una reserva; cargar; comparar snapshots e importe; volver al guardado anterior al reparto y al avance de días. | Restauración exacta sin duplicados; recuperación de la fecha anterior sin lotes futuros residuales; eliminación de las dos ranuras temporales de esa ejecución. |
| X02 Presión de navegación | 60 aperturas por raycast: diez menús × dos resoluciones × tres escalas; extremos de todos los scrolls activos; exclusión mutua de los paneles nuevos. | V21/E5.5 visibles en cada apertura; sin paneles superpuestos ni coordenadas NaN/Infinity; sin Error/Exception/Assert. |

## Fallos encontrados y tratamiento

| Hallazgo | Tipo | Corrección / resultado |
|---|---|---|
| E5.5 desaparecía al abrir 03–05. | Integración real. | Añadidos los tres estados de apertura a la política de visibilidad existente; conserva el mismo arte, controles y medidas. Verificado en ambas resoluciones y presión. |
| La búsqueda de Movimientos se reutilizaba en Recepciones y la recepción seleccionada filtraba movimientos implícitamente. | Interacción real. | Búsqueda por apartado y filtro de recepción independiente, activado solo mediante Ver movimientos. Verificado con recepción física real. |
| Recepciones mostraba IDs internos y su búsqueda no contemplaba el nombre completo del proveedor o el código comercial del pedido. | Presentación y búsqueda. | Se proyectan el nombre del catálogo canónico y el código PO del pedido asociado; se comprueban ambas búsquedas. Los IDs persistidos permanecen intactos. Tipos de movimiento en español, singular/plural corregidos y avisos de formularios descartados retirados del nuevo contexto. |
| El detalle de recomendación exponía cantidades en micro-unidades. | Presentación. | Exceso previsto convertido a kg/L/unidades mediante las medidas del ingrediente canónico. |
| El enlace de un pedido entregado abría Recepciones sin seleccionar explícitamente su entrega, y los enlaces directos no actualizaban la selección V21. | Integración. | Enlaces a través del shell canónico y selección por ReceiptId, con error explícito si queda fuera de las 500 recepciones visibles. |
| La revisión de una reserva podía recortar notas largas y los dos filtros de agenda truncaban sus etiquetas. | Presentación. | Revisión con altura de texto medida y scroll; anchuras de filtros redistribuidas. Se prueba la longitud máxima de notas. |
| La revisión de compra podía conservar la revisión de una fila anterior si se reabría inmediatamente después de una edición concurrente. | Integración real. | Se vuelve a leer el pedido actual antes de construir tanto la cotización como su revisión. La confirmación anterior se rechaza y una nueva revisión válida puede continuar. |
| La caducidad de Compra inteligente dependía de una revisión de caché visual. | Integración real. | Se usan directamente las revisiones del inventario, la previsión y la política canónicas. Se prueba un análisis recién actualizado y un cambio aislado de mínimo. |
| Cargar un guardado del día 1 desde el día 4 fallaba con «El lote interno … es inválido». | Persistencia canónica real. | El provider captura su backup durante Prepare, antes de restaurar el calendario. La aplicación y el rollback usan snapshots ya validados; los snapshots entrantes conservan todas las validaciones. Una regresión aislada comprueba restauración exacta, rechazo de lotes futuros y rollback desde un estado parcialmente aplicado. El ejecutable repite la compra del día 4 y la carga del guardado del día 1. |
| En una partida nueva Reservas no encontraba mesas; una carga anterior ocultaba el defecto. | Inicialización espacial real. | Al terminar el registro inicial, el servicio espacial resuelve únicamente las mesas sin área mediante su validación completa de huella y capacidades. Se preservan asignaciones explícitas y se rechazan ubicaciones inválidas. La primera comprobación jugable exige las diez mesas antes de cualquier carga. |
| La confirmación de borradores a 1920 no encontró un objetivo válido de raycast en un intento. | Modal / sincronización de QA. | Modal en el mismo sistema de coordenadas que la pantalla y captura tras el render antes de pulsar. La creación real de borradores se prueba a 1920 y sin duplicados. |
| El comprobador intentaba pulsar un diálogo nuevo antes de que Unity registrara su gráfico para raycast. | Sincronización de QA. | Espera de render antes de operar controles nuevos; se mantienen todas las comprobaciones de objetivo real e interactuabilidad, sin invocarlas como sustituto del clic. |
| La presión midió el tamaño nativo de un icono durante el rebote V30 de 0,28 s. | Sincronización de QA. | Se mide la geometría en reposo al terminar la animación aprobada. No se cambia el arte ni el movimiento de V21/E5.5. La escala de texto del perfil QA comienza en 100 % y se restaura incluso al fallar la prueba. |
| El primer comprobador comparaba coordenadas de mundo con píxeles. | Herramienta de QA. | Conversión WorldToScreenPoint usando la cámara del Canvas; valores y barras medidos en píxeles reales. |
| La prueba intentaba iniciar reparto tras avanzar solo la fecha general. | Recorrido de QA. | Avance explícito de mercado y logística; la autoridad rechazaba correctamente el despacho prematuro. Se comprueba el retorno de cada paso. |
| Pruebas históricas esperaban rutas, saltos CRLF o nombres/semánticas anteriores. | Compatibilidad de QA. | CWD del proyecto aprobado y escena cargada antes de los contratos; normalización CRLF; mínimo de cocineros y camareros; mitigación D037 sin alterar tiempos brutos; capacidad validada contra mesas/sillas publicadas. |
| Una compilación auxiliar coincidió con Unity limpiando Temp. | Ejecución de herramientas. | No se usa ese resultado como evidencia de compilación. La compilación final y el Player son secuenciales y constituyen el gate de esta entrega. |

Los intentos fallidos se conservan en `output/UIVisualMigration/2026-11-13/Management/attempt*`; no se borran ni se presentan como PASS. Los errores provocados por entradas inválidas son rechazos esperados, no fallos pendientes del juego.

## Contratos y límites de la evidencia

Se ejecutan 35 suites deterministas actuales: **865 comprobaciones correctas y 0 fallidas**. Incluyen finanzas, personal, reservas, clientes, comandas, cocina, camareros, sala, cierre de día, inicio, demanda, progresión y Marketing. La capacidad del comedor publicado suma otras **135 comprobaciones sin errores**. Se conservan también los contratos específicos de Carta, Marketing, Reputación, Actividad y finanzas 3I/3J en la carpeta de build.

Los diagnósticos estructurales históricos que aún exigen el bar 367H, modelos Table_Basic retirados y nombres de prototipo están en `structural-diagnostics`. No acreditan esta escena SAVIC y no se declaran aprobados ni reparados por esta entrega. La batería actual utiliza la geometría publicada, las autoridades vigentes y el ejecutable real. No declara cerradas campañas largas de estrés de simulación ni el conjunto global 21A.

La escena mantiene SHA-256 `6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4`. No se compila ni sobrescribe `Assets` antiguo de la raíz; tampoco se modifica la fuente externa original.

## Evidencia verificable

- Build e informes de contratos: `Builds/BistroBuilder_GestionCompleta_20261113`.
- Secuencia exacta de comprobaciones y capturas: `output/UIVisualMigration/2026-11-13/Management/startup-report.json`.
- Capturas nativas: Inventario 0–3, Proveedores 0–3, compra poblada, confirmaciones, recepción física, agenda/formulario de Reservas y errores provocados.
- Log de compilación: `Temp/ApprovedEditorV2Integration/build-approved-preview.log`.
- Log del ejecutable: `Temp/ApprovedEditorV2Integration/player-approved-preview.log`.
- Pruebas reproducibles: `Assets/ApprovedPreviewQa/BistroBuilderApprovedStartupProbe.*`, `Tools/UIVisualMigration/ApprovedBase/MenuPressure.cs.txt` y runner de contratos actual.
