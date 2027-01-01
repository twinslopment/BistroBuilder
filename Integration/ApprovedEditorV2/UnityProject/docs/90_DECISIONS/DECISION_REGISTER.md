# Bistro Builder — registro de decisiones vinculantes

**Regla:** una decisión explícita posterior prevalece sobre propuestas anteriores. `VIGENTE` = obligatoria; `SUPERADA` = conservar solo como historia.

| ID | Estado | Decisión |
|---|---|---|
| D-001 | VIGENTE | Arquitectura modular, data-driven, validable; evitar hardcode por asset. |
| D-002 | VIGENTE | Modo Edición solo fuera de servicio y sin obreros simulados. |
| D-003 | VIGENTE | No simular agua, extracción, gas ni ventilación como gameplay. |
| D-004 | VIGENTE | Un único almacén jugable; FEFO; lotes no gestionados manualmente. |
| D-005 | VIGENTE | Espera general virtual; espera física solo en barra cuando corresponda. |
| D-006 | VIGENTE | Cocina usa estados Fluida/Cargada/Saturada/Bloqueada y máximo 3 comandas priorizadas. |
| D-007 | VIGENTE | Camareros por zonas con asignación automática por cercanía/carga/prioridad; jefe de sala opcional. |
| D-008 | VIGENTE | BBSIS es única autoridad espacial; Render no equivale a Spatial. |
| D-009 | VIGENTE | Interaction & Reservation solo gobierna derechos lógicos; Wait Ticket únicamente para colas semánticas reales. |
| D-010 | VIGENTE | Navigation gobierna rutas/circulación; Animation solo representa. |
| D-011 | VIGENTE | Character Animation V1 está integrado/cerrado; futuras ampliaciones son V2/hardening. |
| D-012 | VIGENTE | BBSIS V1 está cerrado; no reabrir salvo regresión real. |
| D-013 | VIGENTE | UI de Servicio: navegación horizontal superior; Actividad izquierda; contexto derecha; barra inferior operativa. La ubicación de indicadores globales se rige por D-033. |
| D-014 | VIGENTE | `Caja` = dinero del servicio; `Satisfacción` = satisfacción del servicio. |
| D-015 | VIGENTE | No mostrar/reservar vistas predefinidas de cámara en UI final. |
| D-016 | SUPERADA | 369B exponía presets General/Isométrica; ya no forman parte de la experiencia final. |
| D-017 | VIGENTE | WASD queda reservado al control de cámara. |
| D-018 | VIGENTE | Clima sin dirección ni subtipos de lluvia/nieve/viento; condición exterior uniforme. |
| D-019 | VIGENTE | Interior confortable; sin simulación térmica interior extrema. |
| D-020 | VIGENTE | Todos los cambios de sistemas deben integrarse/subirse a su rama correspondiente. |
| D-021 | VIGENTE | Cada commit solicitado al usuario debe llevar Summary/Description exactos proporcionados por el asistente. |
| D-022 | VIGENTE | BBPLFS es sistema transversal activo; no debe operar como herramienta aislada del proyecto. |
| D-023 | VIGENTE | Feedback universal de edición: preview/snapping/materialización/validez/Undo-Redo, abstracto y no destructivo. |
| D-024 | VIGENTE | La presentación visual base es común a los locales salvo excepción explícita. |
| D-025 | VIGENTE | Los PASS visuales/espaciales requieren evidencia visual/funcional, no solo métricas. |
| D-026 | VIGENTE | La persistencia es universal/versionada; no crear guardados paralelos para un mismo dominio. |
| D-027 | VIGENTE | Modo Edición adopta como dirección gráfica la Propuesta C revisada: catálogo claro vertical a la izquierda, viewport central, inspector claro a la derecha con Reglas de colocación y franja inferior de herramientas/acciones. |
| D-028 | VIGENTE | BBFFVAS es una herramienta interna de autoría; no es una mecánica ni interfaz destinada al jugador. |
| D-029 | VIGENTE | Una variante puramente visual comparte geometría, footprint, collider y contratos espaciales; los acabados no justifican duplicar prefabs. |
| D-030 | VIGENTE | Acabado Automático solo completa zonas/canales missing o incompletos; nunca sobrescribe trabajo válido salvo orden explícita. |
| D-031 | VIGENTE | Toda propuesta automática requiere preview y aplicación explícita; reutilizar acabados canónicos tiene prioridad sobre generar nuevos. |
| D-032 | VIGENTE | Si la semántica de una superficie es incierta, el sistema solicita clasificación y no asigna materiales a ciegas. |
| D-033 | VIGENTE | En modo normal/servicio, la barra horizontal inferior integra **Velocidad**, `Caja` y **Climatología**, además de las acciones contextuales que correspondan. Estos tres elementos no se colocan en la barra superior. |
| D-034 | VIGENTE | Los tiempos y estados de espera del servicio se definen desde configuración canónica compartida; no se hardcodean por pantalla/acción. Cocina admite `tiempo específico -> perfil de preparación -> default global`, por lo que la carta puede completarse progresivamente sin inventar tiempos de platos aún no diseñados. |
| D-035 | VIGENTE | Las acciones contextuales aparecen solo cuando existe una condición semántica válida del objeto seleccionado; no forman un menú fijo. `Disculpa`, `Explicar demora` y `Agilizar cuenta` están ratificadas para Mesa/Cliente; nuevas acciones permanecen como propuestas hasta decisión explícita. |
| D-036 | VIGENTE | `Agilizar cuenta` no aparece desde que se solicita la cuenta: se ofrece a partir del estado **Atención**. En Demora se destaca, en Incidencia puede coexistir con `Disculpa`, no admite pulsaciones repetidas sobre la misma necesidad y desaparece cuando la cuenta ya está siendo atendida o resuelta. |
| D-037 | VIGENTE | `Explicar demora` se ofrece desde **Demora** en adelante y solo una vez por necesidad activa. Mitiga de forma configurable la penalización de satisfacción atribuible a la espera, pero no reduce el tiempo real, no cambia el estado semántico y no altera la prioridad de la tarea; el valor concreto de balance permanece provisional. |
| D-038 | VIGENTE | `Disculpa` se ofrece cuando una necesidad alcanza **Incidencia/Crítico** o existe un fallo explícito recuperable de la comanda canónica. No elimina la causa ni acelera el servicio: recupera solo parte del impacto de satisfacción. `CustomerChange` no cuenta como fallo del restaurante. La aplicación no es repetible sobre la misma incidencia ya cubierta, puede reaparecer ante nuevas incidencias explícitas y todo su tuning de recuperación permanece configurable/provisional. |
| D-039 | VIGENTE | El timing contextual de Mesa/Cliente se extiende a `TakeOrder` y `FoodDelivery` reutilizando los contadores canónicos existentes. `TakeOrder` usa perfil configurable; `FoodDelivery` deriva Atención/Demora/Incidencia/Crítico del tiempo esperado real de la comanda, resolviendo los tiempos de preparación efectivos de la carta de la partida y usando el catálogo canónico solo como fallback, sin cronómetro paralelo ni tiempo fijo universal. `Explicar demora` entra desde Demora y `Disculpa` desde Incidencia/Crítico. `Priorizar atención` permanece pendiente de ratificación y no se implementa. |

| D-040 | VIGENTE | El redimensionado directo de muebles configurables usa la propuesta E · Grafito y oro: arrastre de ancho/profundidad/altura sobre el asset con medidas y coste en directo en el inspector; preview no destructiva y un Undo por gesto. El balance de la tarifa es configurable. |

| D-041 | VIGENTE | El redimensionado E queda limitado a mesas con perfil de construcción compensada. Tablero, fustes y apoyos conservan proporciones; ancho/profundidad recalculan plazas y la altura no cambia el aforo. Las sillas existentes se recolocan sin deformarse y una reducción no puede eliminarlas automáticamente. La capacidad utilizable exige sillas reales y BBSIS valida todo el conjunto. Deshacer/rehacer y guardar/cargar conservan geometría, plazas, sillas y coste. [Diseño](../30_UI_UX/EDITOR_V2_TABLE_RESIZE.md). |


| D-042 |

| D-042 | VIGENTE | La altura de los muebles no se edita: se elimina del inspector y del gesto y se bloquea en catálogo, provisional e instancia, conservando las alturas ya guardadas. Solo las mesas con perfil pueden cambiar ancho/profundidad. Ampliar añade huecos sin comprar sillas; reducir con sillas sobrantes resalta las afectadas, restaura mesa/sillas al soltar y solicita reubicarlas o venderlas mediante las herramientas ordinarias, sin almacén, venta automática, cargo ni historial. Restringe D-040/D-041. [Diseño](../30_UI_UX/EDITOR_V2_TABLE_RESIZE.md). |


| D-043 | VIGENTE | La selección de mobiliario adopta K5: envolvente estrecha amarillo transparente sobre la silueta real, aparición elevada y microoscilación suave mientras permanece seleccionada. Las sillas sobrantes comparten el resaltado; se eliminan sus recuadros. El movimiento es exclusivamente visual y no altera poses, colisión, dimensiones, aforo, dinero, historial ni guardado. [Diseño](../30_UI_UX/EDITOR_V2_K5_PREMISES.md). |
| D-044 | VIGENTE | El local de revisión retira definitivamente la barra/cilindros y bloque de cocina provisionales, preservando el punto funcional de recogida. Se sustituyen por la barra publicada y cuatro taburetes reales independientes; una variante funcional aporta las cuatro plazas nativas sin sobrescribir el original SAVIC. El catálogo evita duplicados y los guardados conservan resolución del original. Los límites originales del restaurante se representan con paredes, ventanas y entrada mediante la arquitectura existente, sin duplicar el documento del jugador ni cambiar la autoridad BBSIS. [Diseño](../30_UI_UX/EDITOR_V2_K5_PREMISES.md). |


| D-045 | VIGENTE | El inspector derecho de mobiliario adopta B · Ficha editorial, según la imagen adjunta que corrige la mención inicial de D. Foto con arco, nombre centrado, medidas en dos columnas, rotación, muestras/variantes reales y coste al pie. Misma composición para catálogo y muebles colocados, con controles/datos según cada asset. El presupuesto del catálogo y la compra configurada comparten la política Finance: precio base más ampliación, con Undo/Redo del total exacto. No se inventan acabados ni cotizaciones y se conserva D-042. Las tiras horizontales acotadas declaran su layout para evitar la conversión vertical genérica; el contrato de las demás regiones no cambia. [Diseño](../30_UI_UX/EDITOR_V2_INSPECTOR_B.md). |


| D-046 | VIGENTE | A petición del creador, conectar materiales y variantes de la ficha B para catálogo y muebles colocados. Solo se elige contenido publicado, por Material Slots reales y opciones compatibles; se conserva el original, sin alterar geometría ni materiales compartidos. El binding visual recibe IDs desde Edit/Structure, Placement ordena Undo/Redo y Structure persiste la configuración opcional compatible con partidas antiguas. Duplicar conserva acabado y escala; proxy y foto reflejan la elección. Sin tarifa adicional de acabado autorada. [Contrato](../30_UI_UX/EDITOR_V2_INSPECTOR_FINISHES.md). |


| D-047 | VIGENTE | El creador elige D · Taller contextual para Construir y Superficies y pide su implementación funcional. Un panel nativo por modo con herramientas ilustradas, secciones desplegables, preview y presupuesto fijo; se retira el inspector arquitectónico duplicado. Los acabados publicados usan el documento/Undo global y Finance existentes, medidas reales con aberturas, proyecciones sin autoridad, guardado canónico y cancelación exacta. La altura de mobiliario continúa bloqueada. [Contrato](../30_UI_UX/EDITOR_V2_WORKSHOP_D.md). |

| D-048 | VIGENTE | El 16/11/2026 el creador aporta una referencia visual completa y exige reproducir el menú de Edición entero: marca lateral oscura, papel mate, catálogo, inspector y barras mínimas. Sustituye la composición visual previa; conserva capacidades y autoridades existentes, sin inventar propiedades del ejemplo ni cambiar D-042. [Referencia](../30_UI_UX/EDITOR_REFERENCE_20261116.md). |
| D-049 | VIGENTE | El 20/11/2026 el creador elige el modelo **rango + ayudantes** para camareros (concreta D-007). Rango fijo de mesas por camarero dentro de una sola zona, capacidad en comensales según nivel (inicial 16/24, por datos). Recibir, tomar nota, cuenta y cobro: siempre el titular, sin salir de su zona principal. Platos, retirar y limpiar: cualquier libre, preferencia titular y misma zona; solo cruza de zona quien la tenga como secundaria, esté libre y la destino vaya saturada. Zona sin titular: mesas cerradas con aviso en planificación, en servicio y en el resumen del día. Terraza cerrada por clima: su personal pasa a apoyo interior. Detalle en `docs/20_GAME_SYSTEMS/SERVICE_SYSTEMS.md` (Rangos de mesas). |
| D-050 | VIGENTE | El 16/12/2026 el creador aprueba que el encuentro entre un tabique nuevo y el perímetro se resuelva con un redondeo tangente de la geometría del muro. El criterio visual se verifica con la malla desnuda. Revestimientos y zócalos recorren ese mismo perfil. El alcance comprende Pared y los tabiques de Habitación que conectan con el perímetro. [Contrato](../20_GAME_SYSTEMS/CONSTRUCTION_AUTHORING.md#encuentro-estructural-con-el-perímetro--d-050). |
| D-051 | VIGENTE | El 24/12/2026 el creador añade el puesto de **marmitón**, contratable en la lista de empleados. Sin marmitón no se puede abrir el restaurante. Lava la vajilla cada vez que se limpia una mesa. Si hay lavavajillas y fregadero instalados a la vez, usa el lavavajillas. Sustituye el lavado por tandas en pausas y cierre. [Servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md#lavado-y-residuos). |
| D-052 | VIGENTE | El 29/12/2026 el creador pide que una mesa sin existencias no deje al camarero en bucle y que el jugador reciba un **aviso cuando la despensa está vacía**. La mesa pide lo que alcanza para todo el grupo; si no hay para todos, se marcha. [Servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md#falta-de-existencias-d-052). |
| D-053 | VIGENTE | El 29/12/2026 el creador confirma que cada comensal recibe **un solo plato y una sola bebida**. Se retira de la comanda de sala el plato de centro compartido, que acababa encima del plato de un comensal. Nada se retira durante la comida; platos y bebidas se desvanecen a la segunda pasada del paño, con la mesa ya vacía. [Servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md#un-plato-y-una-bebida-por-comensal-d-053). |
| D-054 | VIGENTE | El 30/12/2026 el creador aprueba el **ritmo de una visita** a velocidad ×1: unos 55 segundos una persona, 75 dos y 90 cuatro, con cerca de la mitad del tiempo comiendo. La referencia es una comida real de unos 75 minutos con el reloj del juego a un minuto por segundo. [Servicio](../20_GAME_SYSTEMS/SERVICE_SYSTEMS.md#ritmo-de-una-visita-d-054). |
