# Recuperación de la base aprobada — 05/11/2026

## Lluvia y viento del Barrio de los Tilos del 30/11/2026

El lanzador abre `Builds/BistroBuilder_TilosClima_20261130/BistroBuilder.exe`, versión `0.28.23-tilos-clima.20261130`. El prefab del barrio incorpora salpicaduras al tocar el asfalto, charcos con reflejo planar y deformación de las hojas y los toldos durante las ráfagas. El recorrido de verificación parte del menú Ivory y comprueba los efectos desde el estado de Climate. Las capturas y el informe están en `output/TilosClima`.

## Materiales del Barrio de los Tilos del 27/11/2026

La revisión de materiales se conserva en `Builds/BistroBuilder_TilosMateriales_20261127/BistroBuilder.exe`, versión `0.28.22-tilos-materiales.20261127`. El barrio original incorpora materiales fotográficos con mapas de relieve y rugosidad, follaje texturizado y cielo HDR. Se verificaron el arranque normal desde Ivory, la integración con el Editor V2 y el alumbrado de las 32 farolas mediante el reloj de la partida. Las capturas y el informe de arranque están en `output/TilosMateriales`.

El prefab aparece en la jerarquía de la escena de trabajo del [proyecto aprobado de Unity](../Integration/ApprovedEditorV2/README.md). El perfil de compilación usa la escena de revisión y su cargador de entorno.

## Recreación de Miguel Ángel Blanco, Oviedo, del 27/11/2026

La recreación del cruce se conserva en `Builds/BistroBuilder_OviedoMiguelAngelBlanco_20261127/BistroBuilder.exe`, versión `0.28.21-oviedo.20261127`. El recorrido desde Ivory y las capturas de la calle de día y de noche se conservan en `output/OviedoMiguelAngelBlanco`. [Panorámica de referencia](https://www.google.com/maps/@43.3636084,-5.8644033,3a,60y,352.24h,92.61t/data=!3m6!1e1!3m4!1sxklcs1UTGhhbN8sQCekiMQ!2e0!7i16384!8i8192).

## Revisión de detalle del Barrio de los Tilos del 27/11/2026

La revisión de detalle se conserva en `Builds/BistroBuilder_BarrioDeLosTilosDetalle_20261127/BistroBuilder.exe`, versión `0.28.20-barrio-detalle.20261127`. Se comprobó el recorrido desde Ivory y el alumbrado en el Editor V2 y en la partida. Las vistas a pie de calle y la vista general se conservan en `output/BarrioDeLosTilosDetalle`.

## Build del Barrio de los Tilos verificada el 27/11/2026

La primera revisión se conserva en `Builds/BistroBuilder_BarrioDeLosTilos_20261127/BistroBuilder.exe`, versión `0.28.19-barrio.20261127`. El prefab de entorno se carga al abrir la escena aprobada, cuyo SHA-256 se conserva. La revisión partió de Ivory, entró al Editor V2 y comprobó el alumbrado de las calles mediante su previsualización y el reloj de la partida. Capturas e informe en `output/BarrioDeLosTilos`.

## Build del catálogo completo verificada el 26/11/2026

La revisión del catálogo completo se conserva en `Builds/BistroBuilder_CatalogoCompleto_20261126/BistroBuilder.exe`, versión `0.28.18-catalogo.20261126`. Se compiló con una copia verificada de la escena aprobada. Los recorridos automáticos arrancaron en Ivory y escribieron guardados aislados. La versión anterior está en `Builds/BistroBuilder_CartaTanda2_20261125`. [Proyecto aprobado](../Integration/ApprovedEditorV2/README.md).

## Historial de integración

**Integración acumulativa del 13/11/2026.** La revisión de esa fecha es `Builds/BistroBuilder_GestionCompleta_20261113/BistroBuilder.exe` y arranca en Ivory. Inventario, Proveedores y Reservas completaron los diez bloques de Modo Juego en `Integration/ApprovedEditorV2/UnityProject`, con Roboto Condensed, V21 y E5.5. Esta revisión utilizó el perfil aislado `BistroBuilderGestionCompletaPreview`.

La build termina con 0 errores y 12 avisos previos. El ejecutable pasa 527 comprobaciones y 60 aperturas de los diez menús en dos resoluciones y tres escalas. Los contratos actuales pasan 865 comprobaciones, más 135 de capacidad. Se comprueban la compra con reparto físico, cargo/recepción únicos, concurrencia, formularios inválidos, reservas, guardado/carga exacta y vuelta del día 4 al día 1. Se corrigen dos defectos canónicos: backup de inventario anterior al cambio de calendario y asignación espacial de las mesas publicadas al arrancar. La escena mantiene su SHA aprobado; la fuente externa y el Assets antiguo no se modifican.

[Guion ejecutado, incidencias y evidencia](../Integration/ApprovedEditorV2/UnityProject/docs/40_TESTING/UI_GESTION_03_05_APPROVED_20261113.md). Esta entrega cierra la tanda de diez bloques, no el conjunto global 21A.

**Integración de Actividad del 12/11/2026.** La build de revisión actual es `Builds/BistroBuilder_Actividad_20261112/BistroBuilder.exe`, generada desde `Integration/ApprovedEditorV2/UnityProject`, con el perfil aislado `BistroBuilderActividadPreview`. El botón Actividad alterna el panel izquierdo y vuelve desde gestión con un clic, conservando la protección de borradores de Carta y operaciones ocupadas de Opciones. El contexto de mesa es independiente y conserva su selección al pasar por gestión. No se altera el servicio ni se impone una velocidad o pausa.

Se ha aplicado el diseño aprobado de grafito, marfil y bronce, Roboto Condensed, iconos existentes, V21 y E5.5. El panel vacío permanece disponible. Hoy, Incidencias, Oportunidades y Reservas proyectan el mismo feed canónico; los críticos pendientes siguen accesibles entre días y filtros. Se conserva agrupación, antispam, destinos alternos, el historial y la persistencia existentes. El indicador discreto se muestra con críticos y el panel oculto, sin modal ni apertura forzada.

El contexto lee selección, mesa, comanda y esperas reales. La consulta es de solo lectura; gestionar comanda conserva la entrada operativa existente. Explicar, disculparse y agilizar cuenta se ofrecen según las fachadas canónicas y revalidan mesa, grupo, fase y disponibilidad al confirmar. No se importan los IDs, precios, posiciones ni estados ficticios del HTML.

La compilación terminó con 0 errores y 12 avisos. El arranque Ivory y las regresiones pasaron 192 comprobaciones; el contrato de Actividad, 17. Se verificaron los cuatro filtros, vacío, críticos ocultos, agrupación con destinos reales, ausencia de destino, consulta de comanda y restauración mediante Universal SaveGame. Capturas a 1280×720 y 1920×1080 e informe en `output/UIVisualMigration/2026-11-12/Actividad`. La escena conserva su SHA aprobado; el Assets antiguo y la fuente externa permanecen intactos.

**Integración de Opciones del 12/11/2026.** El ejecutable actual de revisión está en `Builds/BistroBuilder_Opciones_20261112/BistroBuilder.exe`. V21 abre Partida y las nueve categorías aprobadas, con Roboto Condensed y E5.5 visible. Guardar y cargar utilizan exclusivamente SaveGameService: ranuras manuales 1–998, generación revalidada antes de sobrescribir/cargar, confirmación de un solo uso y bloqueo de cierre/navegación mientras se verifica o procesa una operación. El autoguardado sigue desactivado por defecto, cada 300 segundos no escalados, solo en 999 y fuera de Opciones/apertura/ocupación.

Audio, vídeo, movimiento reducido y pausa conservan preferencias locales; la velocidad pertenece al reloj canónico y al SaveGame. Cerrar libera solo el bloqueo de Opciones. Se mantienen los tamaños de texto de barras 100/125/150 ya aprobados, mediante HudAppearance, sin añadir un escalado general ni sustituir su arte. Créditos muestra Application.version y licencias offline. El audio se verificó como ganancia del AudioListener, sin afirmar contenido audible de muestra.

La build terminó con 0 errores y 12 avisos. El arranque Ivory y las regresiones pasaron 185 comprobaciones: nueve categorías a 1280/1920, pantalla completa sin bordes y ventana, VSync/FPS solicitados, preferencias, pausas independientes, movimiento compartido, guardado/carga, confirmaciones repetidas, ranura retirada y autoguardado exclusivo. Evidencia en `output/UIVisualMigration/2026-11-12/Opciones`; perfil aislado `BistroBuilderOpcionesPreview`. Actividad permanece como previsualización HTML, pendiente de aprobación visual, sin integrar su nuevo diseño en Unity.

**Integración de Reputación del 12/11/2026.** El ejecutable actual de revisión está en `Builds/BistroBuilder_Reputacion_20261112/BistroBuilder.exe`. V21 abre la única pantalla aprobada de Valoración y opiniones con Roboto Condensed, grafito, marfil y bronce, conservando E5.5. La presentación lee las autoridades de Reputación, experiencias y habituales. Distingue la percepción global de la satisfacción diaria ponderada de E5.5 y de la última experiencia canónica, que sigue disponible tras cargar. Sin experiencias se presenta el valor inicial como no contrastado. Los cinco aspectos, las ocho opiniones recientes con estrellas propias y los seis diálogos son consultivos: no compran, editan ni eliminan opiniones. Los habituales representan grupos agregados.

La build terminó con 0 errores y 12 avisos. El recorrido desde el inicio Ivory pasó 162 comprobaciones, incluidas las pantallas anteriores, Reputación a 1280 × 720 y 1920 × 1080, ausencia de opiniones sin evidencia, crédito de demanda separado, actualización desde las autoridades, consultas sin mutación y restauración de la reputación y última experiencia mediante Universal SaveGame. Los contratos acumulativos 8A–8G pasan 16 comprobaciones. Evidencia en `output/UIVisualMigration/2026-11-12/Reputacion`; perfil aislado `BistroBuilderReputacionPreview`. Opciones permanece como previsualización HTML en `output/design/opciones-09-20261112`, pendiente de aprobación visual, sin integrar su nueva presentación en Unity.

**Integración de Marketing del 12/11/2026.** El ejecutable actual de revisión está en `Builds/BistroBuilder_Marketing_20261112/BistroBuilder.exe`. V21 abre Catálogo de campañas y Campañas activas con la presentación aprobada de grafito, marfil y bronce, Roboto Condensed y E5.5 visible. El catálogo ofrece búsqueda, filtros, comparación de hasta tres campañas y selección de objetivo. La contratación y la cancelación requieren su confirmación: se revalidan las condiciones en la fachada canónica y la cancelación no devuelve el coste pagado. El detalle conserva todos los modificadores y sus segmentos/franjas, incluido el riesgo operativo. No se importan los datos ficticios de la maqueta.

La build terminó con 0 errores y 12 avisos. El recorrido desde el inicio Ivory pasó 154 comprobaciones, incluidas las pantallas anteriores, Marketing a 1280 × 720 y 1920 × 1080, contratación con un único cargo, conservación al cargar Universal SaveGame y cancelación sin reembolso. Los contratos de Marketing pasan 37 comprobaciones; los financieros 3I/3J, 93; Carta, 19. Evidencia en `output/UIVisualMigration/2026-11-12/Marketing`; perfil aislado `BistroBuilderMarketingPreview`. Reputación permanece como previsualización HTML en `output/design/reputacion-08-20261112`, pendiente de aprobación visual, sin integrar en Unity.

**Integración de Economía del 11/11/2026.** El ejecutable actual de revisión está en `Builds/BistroBuilder_Economia_20261111/BistroBuilder.exe`. V21 abre las cinco vistas aprobadas de Resumen, Resultados, Caja, Históricos y Financiación con Roboto Condensed y E5.5 visible. Los importes proceden de las autoridades financieras canónicas; el proyecto no importa los datos de ejemplo de la maqueta. La aceptación de préstamos conserva confirmación explícita, revalidación, token canónico y guardado universal. Caja interpreta el sentido mediante Credit/Debit, conserva filtros y la ventana máxima de 500 movimientos; Históricos conserva comparación válida, negativos y hasta 180 intervalos visuales.

La build terminó con 0 errores y 12 avisos. El recorrido desde el inicio Ivory pasó 147 comprobaciones, incluidos Personal y Carta, las cinco vistas a 1280 × 720 y 1920 × 1080, liquidez, búsqueda, cancelación de la confirmación, desembolso sin ventas y restauración de Caja/préstamos con Universal SaveGame. Los contratos 3I/3J suman 93 comprobaciones correctas. Evidencia en `output/UIVisualMigration/2026-11-11/Economia`; perfil aislado `BistroBuilderEconomiaPreview`. Marketing permanece como previsualización HTML en `output/design/marketing-07-20261111`, pendiente de aprobación visual e integración.

**Integración de Carta del 11/11/2026.** El ejecutable de revisión está en `Builds/BistroBuilder_Carta_20261111/BistroBuilder.exe`. Carta abre desde V21 el diseño aprobado de Cartas y reglas de activación, con la carta en uso separada de las listas y la previsión bajo demanda. Platos usa las definiciones, recetas, costes y fotografías del catálogo de la partida. La sesión admite editar una carta secundaria sin activarla. Las autoridades de Carta bloquean cambios comerciales durante el servicio. El perfil de guardado de revisión es `BistroBuilderCartaPreview` y la evidencia está en `output/UIVisualMigration/2026-11-11/Carta`.

La build final terminó con 0 errores y 12 avisos. El recorrido desde Ivory pasó 133 comprobaciones y los contratos de portfolio y reglas pasaron 19 de 19. Se comprobaron V21, E5.5, Personal y las dos vistas de Carta a 1280 × 720 y 1920 × 1080. La prueba crea y programa una carta, comprueba una fecha sin activar el resultado, guarda un precio en una carta secundaria conservando el menú operativo, rechaza precios inválidos, protege la salida con borradores, bloquea las mutaciones durante el servicio y recupera nombre, precio y regla con Universal SaveGame. Los eventos y promociones del selector proceden de las señales disponibles de la partida y de los valores ya guardados en cada regla.

**Revisión de Personal del 10/11/2026.** El ejecutable de revisión está en `Builds/BistroBuilder_Personal_20261110/BistroBuilder.exe`. El acceso Personal de V21 abre Plantilla y reúne Candidatos y Horarios en el mismo panel, con Roboto Condensed y E5.5. El recorrido de `-RunQa` parte del inicio Ivory y guarda el informe y las capturas en `output/UIVisualMigration/2026-11-10/Personal`. Esta build usa el perfil de guardado aislado `BistroBuilderPersonalPreview`.

La revisión terminó con 0 errores de compilación, 12 avisos y 138 comprobaciones desde el menú Ivory. Se verificaron las tres pestañas a 1280 × 720 y 1920 × 1080, la contratación, la renovación diaria, el bloqueo de Horarios durante el servicio y la recuperación del fichaje y del turno al cargar. Para recuperar el prefab del taburete Blue Quilted se acortó el nombre de su GLB en la copia aprobada, conservando el GUID y el SHA-256 del modelo.

**Entrega anterior del 09/11/2026.** `Builds/BistroBuilder_IdentidadAfinada_20261109/BistroBuilder.exe` conserva el nombre centrado y ajusta el botón de servicio al texto de cada estado. Su borde de latón gana contraste al pasar el puntero o recibir el foco. Las etiquetas de la barra superior caben en una línea al 100, 125 y 150 % en ambas resoluciones probadas. La compilación terminó con 0 errores y 12 avisos. El ejecutable pasó 126 comprobaciones, incluido el arranque Ivory real. Capturas e informe en `output/UIVisualMigration/2026-11-09/IdentidadAfinada`. La revisión anterior está documentada en `UI_BOTTOM_RESTAURANT_IDENTITY_20261106.md`.

La build inicial `Builds/BistroBuilder_V21_20261105` se generó desde el checkout antiguo `feature/dish-images-catalog`, HEAD `abe66208`. Se validó la barra después de una apertura automatizada, pero no se comprobó el inicio que ve el usuario. Eso dejó fuera el menú Ivory y la escena/recursos actuales del proyecto. Esa build queda sustituida para revisión del juego completo.

## Fuente conservada

La copia completa aprobada permanece en `C:/Users/mruperez/.codex/worktrees/editor-v2-galeria-fiel/BistroBuilder`, correspondiente al chat **«Analiza el Editor V2»**. Incluye cambios locales que no están recogidos por el commit de su rama. No se ha escrito en esa fuente externa.

El inicio real está en los parciales `Assets/Scripts/Presentation/Opening/BistroBuilderNewGameOpeningPlayerScreen.*`, incluido `.Ivory.cs`: contiene «Desde cero», «Lo esencial» y «Últimos retoques». La creación entra en el diseño inicial del Editor V2 a través de las autoridades existentes. Los lanzadores de revisión K2 pueden saltarse este menú; no son el arranque normal del juego.

Hay dos escenas con el mismo nombre `Prototype_Restaurant.unity`, pero distinto contenido. La correcta tiene SHA-256 `6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4`. El builder corregido verifica ese contenido y la presencia de los parciales de inicio y del Editor V2 antes de compilar. No basta con elegir el nombre del archivo.

## Integración de revisión

`Tools/UIVisualMigration/BuildApprovedPreview.ps1` utiliza la copia íntegra aislada de esa fuente. Traslada la barra V21 al punto de presentación ya existente en el shell, sin sustituir su navegación ni el chrome del Editor V2. Los títulos generales usan la alternativa libre Fraunces autorizada por el usuario. El proyecto antiguo y sus modificaciones locales se conservan.

La copia completa se conserva ahora en `Integration/ApprovedEditorV2/UnityProject`, fuera del directorio temporal que Unity puede limpiar. Este es el proyecto que se debe abrir para revisar esta integración. Sus carpetas generadas se excluyen mediante su propio `.gitignore`. La fuente externa original y el `Assets` antiguo de la raíz siguen intactos.

El nuevo ejecutable es `Builds/BistroBuilder_V21_BaseAprobada_20261105/BistroBuilder.exe`. Utiliza un producto de previsualización distinto para separar los guardados. No necesita argumentos de revisión ni utiliza el lanzador que omite el inicio.

La comprobación opcional `-RunQa` espera a que aparezca el menú real, captura sus tres opciones y pulsa «Últimos retoques» y «Crear restaurante» por raycast. No llama directamente a `TryCreateNewGame`, no oculta el inicio y no fuerza la entrada al editor. Los informes y capturas se guardan en `output/UIVisualMigration/2026-11-05/Inicio-BaseAprobada/`. La entrada anterior `BistroBuilderTopbarV21Build.BuildPlayableBatch` se desactiva para impedir otra entrega desde la base antigua.

El trabajo V4 del checkout antiguo permanece pendiente de conciliación con esta base completa. Una comprobación de arranque o de la barra no acredita el cierre del rediseño global.

## Resultado comprobado

La build corregida terminó con **0 errores y 12 avisos**. El recorrido del menú real y la creación mediante sus botones finalizó con código 0, sin Error/Exception/Assert. Las tres opciones están presentes y «Últimos retoques» entra al Editor V2 por el flujo normal. Se capturaron el inicio y el restaurante/editor a 1280 × 720 y 1920 × 1080.

Se realizaron dos aperturas. La primera registró el menú preparado 25,39 s después de solicitar el proceso; el reloj interno del motor registró 5,63 s. En la segunda se midió el inicio real del proceso: menú preparado a los **7,95 s**, con **5,94 s** en el reloj del motor. No deben confundirse estas medidas. No se ha identificado aún la causa completa de la diferencia de la primera apertura ni se declara optimizado el arranque en frío.

Los datos de la segunda apertura están en `Inicio-BaseAprobada/SegundaEjecucion/host-timing.json` y `startup-report.json`. La build anterior de 84 MB no contiene esta base completa y queda sustituida. El nuevo ejecutable se entrega con su carpeta de datos y bibliotecas; no se debe trasladar solo el `.exe`.

## Revisión de Modo Edición — 17/11/2026

El lanzador `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` abre ahora `Builds/BistroBuilder_EditorReferencia_20261116/BistroBuilder.exe`. Se comprueba el inicio Ivory mediante sus elecciones reales antes de entrar al Editor; no se omite el arranque. La escena mantiene su SHA256 aprobado.

La revisión se limita a Modo Edición y su entrada/salida normal: 174 comprobaciones, 33 capturas a 1280×720 y 1920×1080, 0 errores del motor y auditoría de 892 títulos y 31 viewports sin hallazgos. Incluye el catálogo completo, Propiedades/Estilo, movimiento con sillas enlazadas, historial, creación/cancelación, Construir y Superficies. El acabado reproduce la distribución de la referencia aportada y sus relieves; queda pendiente de revisión visual del creador. Informe en `Integration/ApprovedEditorV2/UnityProject/docs/40_TESTING/EDITOR_REFERENCE_ACCEPTANCE_20261116.md` y evidencias en `output/UIVisualMigration/2026-11-16/EditorReference`.

### Entrega posterior de correcciones — 17/11/2026

El lanzador apunta ahora a `Builds/BistroBuilder_EditorCorrecciones_20261117/BistroBuilder.exe`. Arranque normal, 423 comprobaciones, 90 capturas y 0 errores de ejecución. Se corrigen las incidencias posteriores de Edición, las sombras y la cuadrícula contextual. Informe vigente en `Integration/ApprovedEditorV2/UnityProject/docs/40_TESTING/EDITOR_CORRECTIONS_20261117.md`.

La escena de trabajo recibió cambios externos durante la tarea y se conserva. Para esta revisión se usó `BuildApprovedPreview.ps1 -RunQa -EditorReferenceQaOnly -UseApprovedSceneSnapshot`: copia verificada de la escena original a `Assets/UIReviewSnapshot/Prototype_Restaurant.unity`, con GUID independiente. Sin esa opción, el builder sigue rechazando la divergencia de la escena de trabajo respecto al SHA aprobado. No sobrescribir la escena de trabajo para satisfacer el guard. La fuente externa y el checkout antiguo permanecen intactos.

### Revisión vigente del acabado

El lanzador apunta a `Builds/BistroBuilder_EditorAcabado_20261117/BistroBuilder.exe`. Tras el rechazo artístico de la entrega anterior se rehacen controles, sombras, inspector, tarjetas y tipografía; la aceptación visual sigue pendiente del creador. Se repite el inicio normal con 428 comprobaciones, 93 capturas y 0 errores. Conserva el procedimiento de copia aislada aprobada y los cambios de la escena de trabajo. Informe y comparación en `Integration/ApprovedEditorV2/UnityProject/docs/40_TESTING/EDITOR_FINISH_20261117.md`.

El lanzador apunta a la revisión aislada BistroBuilder_EditorAcabadoR4_20261117, versión 0.28.4-editortoolbar.20261117. Incluye ambas correcciones posteriores de peso en Opciones y relieve de herramientas; arranque normal y pruebas verificadas, conservando la escena de trabajo.

El lanzador vigente abre BistroBuilder_EditorAcabadoR5_20261117, versión 0.28.5-editorface.20261117. Añade el sombreado interior medido de la referencia, con la misma base aislada y arranque normal verificado. Conserva las revisiones anteriores y la escena de trabajo.

La revisión R6 abre BistroBuilder_EditorAcabadoR6_20261117, versión 0.28.6-editorbronze.20261117. Perfil interior compartido por las herramientas y Añadir; inicio normal y 428 comprobaciones verificados con 0 errores de ejecución, conservando la escena de trabajo y la base aislada aprobada.

R9 del inspector de Edición presenta el mueble entero con el fondo del catálogo y una sombra de apoyo. Inicio Ivory normal con 448 comprobaciones, 99 capturas y 0 errores de ejecución. [Informe](../Integration/ApprovedEditorV2/UnityProject/docs/40_TESTING/EDITOR_STYLE_GALLERY_20261117.md).

El lanzador vigente abre `Builds/BistroBuilder_CartaFotoR12_20261118/BistroBuilder.exe`, versión `0.28.12-carta.20261118`. La revisión usa `-RunQa -DishPhotoQaOnly -UseApprovedSceneSnapshot` y supera 11 comprobaciones y 7 capturas sin errores de ejecución. Cubre el arranque normal y el marco de la fotografía en Platos.

Para revisar un cambio concreto, se sigue el arranque normal y se prueba la ruta afectada. En Candidatos, usar `BuildApprovedPreview.ps1 -RunQa -PersonalQaOnly -UseApprovedSceneSnapshot`. El recorrido de todos los sistemas se reserva para una solicitud explícita de build completa.
