# Reproducir la revisión cinematográfica nativa

Herramientas de revisión para Windows y Unity 6000.3.19f1. No modifican la autoridad de construcción ni crean recursos generados por IA. Ejecutar desde la raíz del worktree de Editor V2.

1. Compilar con `Tools/BistroBuilder/RunUnityBatchSafe.ps1 -ExecuteMethod BistroBuilderConstructionEffectsBuild.Run -LogName ConstructionEffectsQuality20261019/build.log -TimeoutSeconds 1500`.
2. Ejecutar `pwsh -NoProfile -File Tools/BistroBuilder/ConstructionCinematics/Run-NativeRegressions.ps1`. Conserva el padre hasta que cada ejecutable termine, exige resultado reciente y código de salida cero, y se detiene ante un fallo. Incluye recorrido funcional, regresión del taller, inspección a 1440p y controles de rendimiento a pantalla completa de A/T. En un equipo que limite la ventana a 1080p, usar -SkipResolution para ejecutar las otras pruebas; no equivale a validar 1440p.
3. Ejecutar `pwsh -NoProfile -File Tools/BistroBuilder/ConstructionCinematics/Run-NativeCases.ps1 -Windowed`. Produce doce secuencias desde gestos canónicos reales y compara Baseline, Optimized y Ultra con las mismas poses. Sin `-Windowed` usa pantalla completa. Cada letra tiene una carpeta única y puntero `LATEST_<letra>.txt`; nunca mezclar ejecuciones interrumpidas.
4. Ejecutar `python Tools/BistroBuilder/ConstructionCinematics/Collect-NativeEvidence.py <ruta-absoluta-del-repo>` y `python Tools/BistroBuilder/ConstructionCinematics/Analyze-NativeTimings.py Builds/Windows/EditorV2_ConstructionEffectsQuality_20261019/ReviewDelivery`. La recogida requiere Pillow y exige revisión 6 en E y admite las otras demostraciones de revisión 5 sólo tras comparar sus fuentes por hash; registra el ensamblado de origen y exige doce secuencias completas, resoluciones reales y resultados PASS. El análisis exige 12 × 3 × 120 muestras.
5. Con los ejecutables y Unity cerrados, codificar cada carpeta `frames` de las seis ejecuciones válidas con `powershell.exe -NoProfile -File Tools/BistroBuilder/ConstructionCinematics/Encode-NativeFrames.ps1 -FramesRoot <carpeta-frames> -Output <ReviewDelivery/videos>`. Se usa Windows PowerShell 5 y WinRT MediaComposition. No codificar mientras se toman medidas de GPU.
6. Crear el vídeo conjunto con `powershell.exe -NoProfile -File Tools/BistroBuilder/ConstructionCinematics/Compose-NativeMontage.ps1 -Videos <ReviewDelivery/videos>`. Crear la página con `python Tools/BistroBuilder/ConstructionCinematics/Generate-ReviewGallery.py <ReviewDelivery>`.

Las secuencias por fotogramas se reproducen a 30 FPS y a media velocidad. No son una prueba de 30/60 FPS en tiempo real. Los CSV se recogen aparte, sin capturas ni codificación dentro del muestreo. CPU del presentador y GC propio tienen alcance limitado al método de renderizado; el GC global puede ser `NA`. Las capturas de 4K usan el renderizado nativo de Unity con factor 2; no son una medición de juego a 4K.

La regresión del taller controla su propio estado del panel. No se lanza simultáneamente el arranque opcional `-bb-workshop-a-preview`, que lo reconstruye en el fotograma 150 y destruiría la referencia temporal de su comparación. Las miniaturas A siguen siendo las publicadas por producción; se verifica su comparación de píxeles.

Hasta que el creador revise las animaciones reales, los doce casos permanecen **PENDIENTE DE REVISIÓN VISUAL**. No integrar en la rama principal por el resultado de estos scripts.

## Revisión K2 — 20/10/2026

La referencia elegida y su revisión nativa son independientes de los doce vídeos originales. No sobrescribir la build ni los manifiestos de 19/10.

1. Compilar con `RunUnityBatchSafe.ps1 -ExecuteMethod BistroBuilderConstructionEffectsBuild.RunK2 -LogName K2Laminar20261020/build.log -TimeoutSeconds 1500`.
2. Ejecutar `powershell.exe -NoProfile -File Tools/BistroBuilder/ConstructionCinematics/Run-K2Native.ps1 -Mode Capture` y después `-Mode Functional`. Se exige proceso terminado con código cero, informe PASS reciente y ensamblado idéntico antes/después. Las capturas cubren muros/habitaciones reales; las invariantes incluyen todos los efectos conservados.
3. Ejecutar `Publish-K2NativeEvidence.py <repo>` con Python y Pillow. Exige revisión 9 y hashes de ambos informes. Copia capturas, CSV, manifiesto de fuentes y página, sin generar imágenes del efecto.
4. Codificar el directorio `frames` del puntero `Builds/Windows/EditorV2_K2_Laminar_20261020/CinematicReview/LATEST_K.txt` mediante `Encode-NativeFrames.ps1`, con destino `Builds/Windows/EditorV2_K2_Laminar_20261020/ReviewDelivery/videos`. No codificar durante las medidas.
5. Probar con `Run-K2Native.ps1 -Mode Interactive` o con el lanzador de la build. El selector incluye velocidad 0,35×. Los vídeos por fotogramas son silenciosos; el sonido Foley se oye en la build y respeta Opciones.

La página es estática y se puede servir localmente. No representa una versión web del juego. Las cifras de CPU/GC propias del presentador no garantizan 60 FPS del juego entero. La aprobación visual nativa sigue siendo del creador.

## K2 breve — revisión 10

1. Compilar `BistroBuilderConstructionEffectsBuild.RunK2Short` con RunUnityBatchSafe. Produce `EditorV2_K2_Breve_20261020` sin reemplazar la build K2 anterior.
2. Ejecutar `Run-K2Native.ps1 -Short -Mode Capture` y después `-Short -Mode Functional`.
3. Ejecutar `Publish-K2NativeEvidence.py <repo> --short`. Exige revisión 10 y ambos resultados PASS con igual ensamblado. Crea página, CSV, imágenes, fases temporales y ComparisonFrames.
4. Codificar las carpetas `frames` del run nativo en `ReviewDelivery/videos`, y `ComparisonFrames` en `ReviewDelivery/comparison`, con Encode-NativeFrames y los players cerrados.
5. Abrir `Run-K2Native.ps1 -Short -Mode Interactive`. El lanzador estable se actualiza después de validar la build.

La comparativa excluye 12/15 fotogramas iniciales/finales del vídeo anterior y 3/6 del actual. Conserva JPEG idénticos, sin retocar píxeles; COMPARISON_PROVENANCE registra origen y SHA. Cada fase principal publica la duración real desde las poses del comando. El vídeo principal incluye 100 ms de guía y 200 ms de fotograma final, además del tiempo de animación. No confundir duración del vídeo ni codificación a 30 FPS con bloqueo de entrada o rendimiento del juego.
