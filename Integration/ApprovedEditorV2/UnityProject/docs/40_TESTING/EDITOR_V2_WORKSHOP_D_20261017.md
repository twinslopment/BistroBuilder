# Editor V2 — D · Taller contextual — aceptación Windows 17/10/2026

## Resultado

- 323 comprobaciones nativas PASS sobre la build Windows final.
- 168 comprobaciones de geometría, tarifas, historial y serialización PASS.
- 1540 comprobaciones nativas de regresión de catálogo, ficha B, acabados de mobiliario, local/K5, mesas, plazas, dinero y guardado PASS.
- 597 comprobaciones de regresión de interfaz del catálogo PASS. Regresión de Construction Authoring: 32/32 escenarios, 341 assertions, 0 fallos.
- Build sin errores de compilación; doce advertencias preexistentes. Console final sin Error, Exception ni Assert inesperados.

## Comportamiento real comprobado

Se pulsa cada herramienta del panel mediante raycast de UI real. Una secuencia de eventos Mouse del Input System crea una habitación en el restaurante; el gesto añade una única operación global y no cobra antes de Aplicar. Puerta y ventana se insertan con clics sobre paredes visibles. La inversión de puerta, eliminación y recuperación por Undo modifican sus registros y geometría. Los campos numéricos y sus flechas actúan sobre la pared seleccionada; entradas inválidas conservan el último valor válido y un campo sin cambios no añade historial.

Se seleccionan los veinte materiales y los cinco destinos, tanto sobre habitaciones reales como con el contexto del perímetro. Cada muestra cambia materiales efectivos en la previsualización; Preparar incorpora el ID al documento mediante su comando canónico y crea una proyección del Draft sin colliders ni autoridades espaciales nuevas. Los cambios no cobran hasta el commit. Undo/Redo retiran candidatos anteriores y actualizan la representación; Descartar restaura la baseline sin volver a mostrar automáticamente el acabado cancelado.

El precio se cotiza con Finance sobre las medidas compartidas. Paredes, fachada y zócalos conservan las aberturas; se comprueba la unión de huecos superpuestos, el sentido de contornos, el metro lineal del zócalo y la prioridad visual de acabados de habitaciones anidadas. Aplicar cobra exactamente el presupuesto mostrado. El proveedor de arquitectura captura JSON real, carga IDs/materiales y rechaza IDs desconocidos antes de reconstruir.

La UI se captura en 1920 × 1080 y 1280 × 720: panel dentro de pantalla, viewport por encima del pie fijo y retiro del candidato al cambiar de modo. Las ilustraciones usan materiales y geometría reales; la valoración estética del ejecutable corresponde al creador. Estas pruebas no certifican el cierre global de Editor V2 ni todas las combinaciones de hardware, escalado de Windows o sesiones de servicio largas.

## Evidencia y reproducción

[Construir](evidence/WORKSHOP_D_20261017/construir_D.png) · [Suelos](evidence/WORKSHOP_D_20261017/superficies_floor.png) · [Paredes](evidence/WORKSHOP_D_20261017/superficies_wall.png) · [Techos](evidence/WORKSHOP_D_20261017/superficies_ceiling.png) · [Zócalos](evidence/WORKSHOP_D_20261017/superficies_skirting.png) · [Exterior](evidence/WORKSHOP_D_20261017/superficies_exterior.png).

[Prueba nativa](evidence/WORKSHOP_D_20261017/native.txt) · [geometría/dominio](evidence/WORKSHOP_D_20261017/domain.txt) · [regresión nativa](evidence/WORKSHOP_D_20261017/regression-native.txt) · [catálogo](evidence/WORKSHOP_D_20261017/gallery.txt) · [JSON](evidence/WORKSHOP_D_20261017/architecture.json) · [hashes de build/fuentes/contenido](evidence/WORKSHOP_D_20261017/verified-build.json).

Compilación: `BistroBuilderWorkshopDBuild.PrepareAndBuild`, usando `Tools/BistroBuilder/RunUnityBatchSafe.ps1`. Aceptación nativa opt-in: `-bb-workshop-d-qa`; regresión nativa: `-bb-resize-e-qa`. Las pruebas automáticas no se activan desde el lanzador de juego. Build en `Builds/Windows/EditorV2_WorkshopD_20261017`; acceso estable `ABRIR_EDITOR_V2_ACTUAL.cmd`, a pantalla completa y abierto directamente en Construir.

Se conserva la evidencia de iteraciones en `Logs/WorkshopD20261017`: interferencia del tema general, falta de confirmación de arrastre, destino de fachada y picking de aberturas proyectado incorrectamente sobre el suelo. Se conecta la intersección real de la cara de pared y se prueba también la selección de la puerta por ratón. Las correcciones se validan en el ejecutable; no se sustituye evidencia real por imágenes generadas. Sin commit, merge ni publicación remota.

La regresión histórica del catálogo esperaba los títulos «Taller · Paredes/Superficies», una pestaña retirada y el inspector arquitectónico anterior. Se actualizan esas expectativas al contrato D: títulos actuales, seis herramientas, cinco destinos y selección canónica dentro del único panel con presupuesto fijo. Su repetición detecta además que los iconos nativos deben declarar CanvasRenderer como componente obligatorio antes del recorte; se corrige esa dependencia, se recompila y se repiten las aceptaciones nativas sobre el nuevo ejecutable. Los hashes de fuentes, contenido, test y build final quedan registrados.

[Diseño y autoridades](../30_UI_UX/EDITOR_V2_WORKSHOP_D.md).