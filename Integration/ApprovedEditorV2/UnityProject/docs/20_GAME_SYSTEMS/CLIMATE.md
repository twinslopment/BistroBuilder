# BB Climate & Weather System

**Estado:** implementación V1 existente en rama propia; cierre final pendiente de validación/ratificación.

## Decisiones vinculantes
- Lluvia, nieve y viento son fenómenos simples: no existen subtipos jugables.
- No se simula dirección de lluvia, nieve ni viento.
- Todas las mesas exteriores reciben la misma condición meteorológica base, sin diferencia por norte/sur/este/oeste.
- La temperatura exterior es uniforme para todas las zonas exteriores.
- Pérgola y parasol usan una lógica de cobertura equivalente dentro del alcance actual.
- El interior se considera confortable; no se simulan extremos térmicos interiores.
- Clima estándar pseudoaleatorio; evitar meteorología extrema o microclimas innecesarios.

## Arquitectura V1 existente
Núcleo determinista, estados globales, forecast de 5 días, integración con GameClock/calendario, persistencia `climate.runtime`, controlador visual, BB Climate Studio, instalador, validador y autotests.

## Lluvia y viento en el Barrio de los Tilos

El prefab del barrio escucha el estado de Climate. Las gotas caen sobre las superficies de asfalto del propio prefab y generan salpicaduras y ondas en el punto de impacto. El asfalto se oscurece al mojarse. Cada aguacero distribuye los charcos con una semilla basada en la partida. Una cámara de reflejo planar a resolución reducida muestra el cielo y el entorno en el agua. Al escampar, los charcos se conservan durante el secado gradual.

Las ráfagas deforman los vértices del follaje y de las mallas de tela. La base de cada rama de hojas, los anclajes del toldo y la barra conservan sus posiciones. El borde libre del toldo responde con más amplitud. Estos ajustes pertenecen a la presentación. El estado global y la evaluación de la terraza siguen a cargo de Climate y el reloj de la partida gobierna el alumbrado.

## Regla de integración
Climate publica una condición global y sus efectos de gameplay. Terraza/FOH/cliente consumen esa condición; ninguna mesa genera su propio clima ni calcula dirección local.

En el HUD de modo normal/servicio, **Climatología se muestra en la barra horizontal inferior**, junto a **Velocidad** y `Caja`. Esta ubicación es parte de la composición UI vinculante y no debe duplicarse en la barra superior.

## Gate de cierre
Compilación limpia, instalación idempotente, validación/autotests, prueba visual y funcional de cambio climático, round-trip de persistencia y ausencia de regresiones en terraza/servicio.
