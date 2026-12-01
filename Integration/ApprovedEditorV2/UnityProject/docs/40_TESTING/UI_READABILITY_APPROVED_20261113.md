# Legibilidad, navegación y bordes — 13/11/2026

Integrado en `Integration/ApprovedEditorV2/UnityProject`. Build: `Builds/BistroBuilder_UI_Legible_20261113/BistroBuilder.exe`. La revisión se ejecuta desde el inicio Ivory real, sin saltárselo. El checkout antiguo de Assets y la fuente externa permanecen intactos.

## Resultado comprobado

- 700 comprobaciones del ejecutable; 170 capturas registradas por esa misma ejecución.
- 865 contratos de sistemas en 35 suites, sin fallos; comprobación de capacidad de comedor incluida en la build.
- Compilación Windows: 0 errores, 12 avisos existentes.
- Auditoría de títulos y regiones paginadas: sin hallazgos en las capturas verificadas.
- Resoluciones verificadas: 1280×720 y 1920×1080; presión de navegación con texto al 100, 125 y 150 %.
- SHA256 de la escena aprobada: `6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4`.

## Distribución final

| Pantalla | Acceso a la información |
|---|---|
| Economía · Resumen | Visión general y Servicios |
| Economía · Resultados | Balance del día y Servicios; acceso a Caja siempre visible |
| Economía · Históricos | Gráfico y balance, Comparación, Servicios y cobertura; periodo y métrica permanecen visibles |
| Economía · Caja | Saldos y filtros fijos; movimientos en páginas completas |
| Economía · Financiación | Ofertas, Mis préstamos, Deuda y capacidad; cuotas y contratos paginados |
| Personal | Plantilla y candidatos en páginas de filas completas; horarios conservan su cuadrícula |
| Carta | Cartas, reglas, platos y fichas paginados; todas las categorías caben o usan selector si aumenta su número |
| Inventario | Páginas de 3 existencias, 4 movimientos o 3 recepciones; filtros y acciones fijos |
| Proveedores | Catálogo y pedidos de 3 filas; propuestas y detalles con navegación explícita |
| Reservas | Agenda y formulario visibles; listas y revisiones extensas paginadas |
| Marketing, Reputación, Opciones, Actividad | Listas y detalles extensos con anterior/siguiente y contador; lectores legales por páginas de texto |
| Editor V2 | Catálogo paginado; se conserva su composición aprobada y los selectores horizontales acotados |

Las regiones paginadas mantienen máscara y datos originales. Los botones de página sustituyen la rueda, el arrastre y la barra vertical de esas regiones. Se conservan los desplegables convencionales y los selectores horizontales acotados de materiales, conforme a D-045. No se elimina información ni se altera ninguna autoridad de gameplay.

## Títulos y acabado

`Resultado operativo` dispone de anchura propia. Los títulos de opciones pueden ocupar dos líneas y ajustar su tamaño dentro de límites legibles; no se sustituyen por puntos suspensivos. Las superficies comunes usan geometría con arcos adaptativos, suavizado de un píxel físico y grosor de marco ajustado a la densidad. Las superficies heredadas de nueve cortes pasan de 32×32 a 256×256, manteniendo sus medidas lógicas. V21, E5.5, la paleta y las tipografías aprobadas mantienen su identidad.

## Guion ejecutado

1. Abrir el ejecutable sin rutas que salten el inicio; verificar las tres opciones Ivory, crear el restaurante y recorrer el Editor V2 inicial.
2. Continuar por el botón real y verificar V21/E5.5, reloj, velocidades, caja, clima y escala de texto.
3. Abrir los diez menús desde V21 y recorrer sus apartados a ambas resoluciones. Comprobar geometría, estados vacíos, búsqueda, filtros, selección y regreso.
4. Recorrer las vistas semánticas nuevas de Economía; verificar que sus paneles completos caben y no existe scroll general. Probar la navegación real a siguiente y última página de las listas presentes.
5. Ejecutar contratación/cancelación, edición de Carta y reglas, financiación, campañas, reputación, guardado/carga, actividad y navegación de teclado con sus autoridades existentes.
6. Corregir stock, modificar mínimos, comparar ofertas, crear/revisar/confirmar/recibir pedidos y crear/asignar/editar/cancelar reservas. Verificar importes, existencias, registros y restauración mediante Universal SaveGame.
7. Forzar entradas vacías, no numéricas, negativas, cero, NaN, infinitos y desbordamientos; identidades retiradas, revisiones obsoletas, notas de longitud máxima, cancelación y navegación con confirmaciones abiertas. Comprobar que se rechazan sin mutaciones indebidas.
8. Repetir aperturas y cambios de resolución con texto al 100, 125 y 150 %. Auditar los glifos de los títulos, sus máscaras y la desactivación del scroll vertical sustituido.

## Fallos encontrados y resueltos

- El histórico era una única página de más de 1000 unidades y ocultaba información bajo el borde inferior. Se divide por contenido, con controles persistentes.
- El botón de resultado operativo tenía anchura insuficiente. Se amplía y se aplica la política común de títulos completos.
- Las categorías de Carta requerían un desplazamiento horizontal que cortaba Bebidas. Se distribuyen en el espacio disponible y se usa selector si el catálogo crece.
- El catálogo del Editor reajustaba `ScrollRect.viewport`, interfiriendo con la máscara anidada. El paginador conserva la referencia del propietario y controla solo su máscara de página.
- La primera captura de algunos diálogos podía preceder a la desactivación del scroll. Se desactiva al instalar el paginador, antes del primer render.
- La prueba de Escape en Actividad detectó pérdida de contexto al cerrar la ayuda. Se protege la selección durante la liberación del modal y se vuelve a ejecutar la misma prueba con teclado.
- Los contornos comunes tenían pocas subdivisiones y las superficies heredadas usaban una textura de 32 píxeles. Se reemplazan por el acabado descrito arriba.

## Evidencia y límites

Evidencia en `output/UIVisualMigration/2026-11-13/Readability`: `startup-report.json`, `readability-audit.txt`, capturas, contratos y `validated-artifacts.json`. `iteration-01` conserva el primer fallo. El informe refleja los escenarios y resoluciones ejecutados; no afirma que todo estado futuro o todo monitor haya sido probado. No cierra el bloque global 21A ni sustituye las pruebas largas de simulación.

### Auditoría automática

```text
Captions checked: 2597
Viewports checked: 238
Findings: 0
```
