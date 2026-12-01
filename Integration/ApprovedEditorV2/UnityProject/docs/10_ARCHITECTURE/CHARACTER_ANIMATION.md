# BB Character & Interaction Animation System

**Estado canónico:** V1 INTEGRADO, VALIDADO Y SUBIDO. Cualquier ampliación futura se trata como V2/hardening.

## Arquitectura vinculante
`Gameplay decide → BBSIS valida → Navigation llega → Animation representa`.

## Autoridad
Animation controla únicamente representación visual del personaje: selección de Motion Recipe equivalente, blending, layers/masks, IK/constraints visuales, gaze, progreso visual, interruptibilidad, recovery y LOD.

## Modelo de datos
- `Motion Recipes` como recetas de representación;
- `Interaction Family Profile` para familias de interacción;
- `Asset Interaction Descriptor` para capacidades visuales del asset;
- `Runtime Resolved Plan` como plan visual resuelto en ejecución.

## Reglas
- No decide navegación, reservas espaciales, derechos lógicos ni ownership de props.
- No cambia el resultado de gameplay.
- No almacena una segunda verdad sobre seating, workstation o custody.
- Debe tolerar interrupciones, cancelaciones y rehidratación de estado sin romper las autoridades externas.
- El pipeline de authoring/validación debe ser no destructivo y disponer de validadores.

## Integraciones
Navigation proporciona movimiento lógico y llegada; BBSIS anchors/puertos válidos; Interaction puede exponer el derecho lógico; sistemas de objetos exponen su estado. Animation traduce esos hechos a una representación creíble sin apropiarse de ellos.
## Ampliación V2 — gestos de camarero de BB Anim Studio (30/11/2026)
Decisión explícita de la propietaria: se aprueban los 11 gestos de camarero de BB Anim Studio y se añaden al proyecto.
- **Origen:** `Tools/BBAnimStudio`. Se hornean en Blender sobre cada personaje del proyecto, con su propio esqueleto y proporciones (`EJECUTAR_GESTOS_CAMAREROS.cmd`).
- **Verificación en Blender:** 13/13 comprobaciones en MeshyWaitress y en MeshyWaiter_ServiceRig. El informe JSON va junto a cada FBX.
- **Datos:** `Assets/Data/Animation/BBAnimStudio/Waiters/BBAS_Camareros_<camarero>.fbx`, un FBX por camarero.
- **Gestos:** PaseABandeja, ServirDesdeBandeja, TomarNota, AndarConBandeja, ServirAgua, ServirVino, RecogerPlato, DejarCuenta, Cobrar, EntregarCarta y LimpiarMesa.
- **Recetas:** `waiter.bbas.<gesto>.<camarero>`, una por gesto y camarero. Son FullBody, con un marcador `contact` y certificación `bbas.waiter.<camarero>.20261130`. Se añaden al catálogo V1 sin modificar las recetas existentes (`waiter.service.*`).
- **Instalador y validador:** `Bistro Builder/Waiters/BB Anim Studio/Instalar gestos de camarero` y `.../Validar gestos de camarero` (`BistroBuilderBBASWaiterGesturesInstaller`). Son idempotentes y no destructivos.
- **Conexión con el servicio (30/11/2026):** `ConnectToService` apunta, en DefaultProfile y WaitressProfile, cada fase del servicio a la receta aprobada de su propio camarero. El camarero se deduce del FBX del avatar del perfil.
  - TakeOrder → TomarNota.
  - Pickup → PaseABandeja.
  - Serve → ServirDesdeBandeja.
  - PresentBill → DejarCuenta.
  - CollectPayment → Cobrar.
  - ClearTable → RecogerPlato.
  - Unload, TakeTray y StowTray siguen con `waiter.service.*`: no hay gesto aprobado equivalente.
  - El `contactTime` es el fotograma en que el juego confirma la acción.
- **Cada build:** `BistroBuilderBBASWaiterGesturesBuildStep` (IPreprocessBuildWithReport) instala si falta algo, vuelve a conectar y valida antes de compilar. Si la validación falla, la build se detiene. Así el gesto aprobado sale en cualquier build, aunque otro instalador reescriba el perfil.
- **Evidencia:** build `BistroBuilder_WaiterServicePreview_20261124d` compilada con `CONNECT|PASS` (2 perfiles) y `VALIDATE|PASS`. Se ejecutó 3 minutos sin gráficos: el servicio completo (comandas, rondas, servir, cuenta, pago, limpiar) funcionó, con 21 líneas servidas y 0 excepciones.
