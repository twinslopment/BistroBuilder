# Opciones aprobadas — integración visual del 12/11/2026

**Integración de Opciones del 12/11/2026.** El ejecutable actual de revisión está en `Builds/BistroBuilder_Opciones_20261112/BistroBuilder.exe`. V21 abre Partida y las nueve categorías aprobadas, con Roboto Condensed y E5.5 visible. Guardar y cargar utilizan exclusivamente SaveGameService: ranuras manuales 1–998, generación revalidada antes de sobrescribir/cargar, confirmación de un solo uso y bloqueo de cierre/navegación mientras se verifica o procesa una operación. El autoguardado sigue desactivado por defecto, cada 300 segundos no escalados, solo en 999 y fuera de Opciones/apertura/ocupación.

Audio, vídeo, movimiento reducido y pausa conservan preferencias locales; la velocidad pertenece al reloj canónico y al SaveGame. Cerrar libera solo el bloqueo de Opciones. Se mantienen los tamaños de texto de barras 100/125/150 ya aprobados, mediante HudAppearance, sin añadir un escalado general ni sustituir su arte. Créditos muestra Application.version y licencias offline. El audio se verificó como ganancia del AudioListener, sin afirmar contenido audible de muestra.

La build terminó con 0 errores y 12 avisos. El arranque Ivory y las regresiones pasaron 185 comprobaciones: nueve categorías a 1280/1920, pantalla completa sin bordes y ventana, VSync/FPS solicitados, preferencias, pausas independientes, movimiento compartido, guardado/carga, confirmaciones repetidas, ranura retirada y autoguardado exclusivo. Evidencia en `output/UIVisualMigration/2026-11-12/Opciones`; perfil aislado `BistroBuilderOpcionesPreview`. Actividad permanece como previsualización HTML, pendiente de aprobación visual, sin integrar su nuevo diseño en Unity.


La escena y el inicio Ivory conservan su SHA-256 aprobado. La fuente externa y el Assets antiguo no se han modificado. Esta validación cierra esta adaptación de Opciones; no declara cerrado el rediseño global 21A ni modifica los contratos económicos o de persistencia.
