# Editor V2 — inspector B · Ficha editorial

## Referencia vigente — 16/10/2026

El creador aclara que desea **B · Ficha editorial**, adjuntando su imagen, tras mencionar inicialmente D. La imagen adjunta es la referencia definitiva del panel derecho. La alternativa de capítulos plegables no se implementa. Esta decisión afecta al inspector de muebles; conserva catálogo, barras, selección K5, construcción y reglas funcionales existentes.

![Referencia B aprobada](references/INSPECTOR_B_APPROVED_20261016.png)

## Composición nativa

Una única vista compartida, `BistroBuilderEditorV2ItemDetailsView`, presenta tanto el artículo consultado en catálogo como el seleccionado en el restaurante. La composición utiliza Unity uGUI, controles TMP y geometría de interfaz. No requiere navegador ni usa una captura del panel como interfaz.

El marco es de papel marfil con moldura fina de latón y esquinas pequeñas. La imagen superior utiliza un arco elíptico con stencil real; el producto procede de `InspectorPreview`, conserva su proporción y se centra mediante cobertura uniforme. La categoría aparece debajo de la foto, seguida de nombre centrado y descripción. Favorito y plegado ocupan las esquinas superiores libres del arco. Zoom abre la imagen completa y se limpia al cambiar de artículo.

Las dimensiones se distribuyen en dos columnas y conservan la cadena de proporciones. Rotación mantiene X/Y/Z. Materiales presenta muestras con su nombre y variantes una tira de miniaturas; la indicación de ampliación permanece al pie. Los ornamentos, arco y marco se generan mediante vértices para conservar nitidez al escalar. La tipografía procede del sistema aprobado Recoleta/Inter.

Los controles y sus rutas de acciones son los existentes. El papel consume el puntero también en sus espacios vacíos, de modo que pulsar dentro de la ficha no selecciona objetos del restaurante situados debajo. Los presets se mantienen dentro de la altura disponible. Solo hay un propietario visible del inspector; consultar catálogo no apila su ficha sobre la selección del mundo.

La aceptación nativa detectó que el normalizador universal 21C convertía las tiras horizontales en listas verticales. Las tiras declaran ahora propiedad explícita de su layout mediante `BistroBuilderCustomScrollLayout`; el normalizador respeta esta marca y mantiene su contrato vertical para las demás regiones. La excepción solo gobierna presentación y conserva límites, máscara, consumo del puntero y desplazamiento acotado.

## Adaptación a cada asset

- Nombre, descripción, foto y categoría proceden de la definición publicada del artículo. No se repite la mesa de la propuesta en otros muebles.
- Las mesas muestran capacidad adaptativa y, en una instancia colocada, sillas utilizables desde la autoridad existente. Las barras muestran sus plazas nativas; los asientos se identifican como individuales y otros equipos muestran el ámbito de uso real.
- Solo las mesas con perfil admiten ancho/profundidad. Los demás muebles presentan esas medidas como consulta. La altura continúa ausente y bloqueada en las APIs conforme a D-042.
- Rotación, validación, precisión, presupuesto, Undo/Redo y persistencia siguen pasando por los mismos servicios. El inspector se actualiza al arrastrar los aros del mueble.
- El coste permanece legible en una franja fija al pie. En mesas colocadas utiliza el feedback Finance/ResizeService de reposo, preview y aplicación. En el catálogo, ancho/profundidad cotizan desde las medidas publicadas mediante la misma política financiera; una mesa configurada se compra por precio base más ampliación dentro de la transacción de compra existente. Deshacer/rehacer compensa el importe completo exacto. Consultar, cancelar o cambiar medidas de borrador no cobra nada. Los muebles no ampliables indican medidas fijas con `—`, sin precio ficticio.
- Con perfil de acabados se presentan sus bindings y variantes reales. Sin él, las muestras proceden de los materiales del prefab y aparece una única variante original. Las tiras admiten todos los elementos con desplazamiento horizontal y accesos cuando desbordan, sin limitar el modelo a los dos materiales/cinco acabados del ejemplo.
- Cambiar de artículo elimina zoom, menús y muestras anteriores. Las imágenes de variantes conservan su proporción.

La edición de acabados conserva exactamente las acciones disponibles antes de esta revisión: se habilita cuando el llamador proporciona una acción real sobre el provisional; en selección de mundo o sin perfiles editables las muestras son de consulta. Esta revisión visual no añade un dominio alternativo de acabados ni convierte muestras sin backend en controles operativos.

La corrección económica reutiliza `BistroBuilderResizeFinancePolicy` y el plan de compra de `BistroBuilderPlaceableFinanceBridge`. No introduce un segundo ledger, cobros al previsualizar, devoluciones por reducir ni recibos de ampliación duplicados en una creación. La autorización calcula el precio sobre las dimensiones reales del provisional en el momento de confirmar.

## Aceptación

[Pruebas y capturas nativas](../40_TESTING/EDITOR_V2_INSPECTOR_B_20261016.md). La aceptación recorre el catálogo real y verifica identidad/foto/encuadre, título, dimensiones, disponibilidad por artículo, totalidad de materiales/variantes y entrada de interfaz. Las capturas incluyen distintas familias y selección real de mesa, silla y barra. Se repite la aceptación nativa de local/K5, gestos E, geometría compensada, capacidad, reducción con sillas sobrantes y guardado/carga.

La evidencia de la imagen aprobada y las capturas del ejecutable se mantiene separada. Las propiedades concretas de cada mueble pueden producir menos variantes, otras muestras o cotizaciones no aplicables respecto al ejemplo. No se declara igualdad píxel a píxel entre la imagen generada y todos los estados/resoluciones; la aceptación visual final corresponde al creador.


## Conexión funcional posterior — D-046

La instrucción posterior del creador conecta los controles que esta primera revisión mantenía de consulta. Materiales/Variantes ahora modifican el mueble real y el borrador del catálogo, con foto/proxy sincronizados, historial, Duplicar y guardado/carga. El alcance de consulta descrito anteriormente queda sustituido por [este contrato funcional](EDITOR_V2_INSPECTOR_FINISHES.md), cuya [aceptación Windows](../40_TESTING/EDITOR_V2_INSPECTOR_FUNCTIONAL_20261016.md) corresponde a la nueva build. La composición B sigue siendo la referencia visual vigente.
