# Modo Edición — correcciones del 17/11/2026

Alcance exclusivo: Modo Edición, su entrada desde el inicio Ivory y su salida a Modo Juego. La referencia artística sigue siendo la imagen completa del creador del 16/11. Las siete incidencias aportadas por el creador se conservan en `DesignReferences/EditorIssues20261117` del repositorio principal.

## Defectos y cambios

| Incidencia | Cambio y criterio de comprobación |
|---|---|
| Capas o restos al cambiar suelo/pared | La cámara de limpieza borra todo el framebuffer. La cámara 3D usa los límites reales de los paneles, también al redimensionar. Se comprueba que el acabado vigente sustituye la previsualización y que borrador/confirmado no dibujan dos veces la misma identidad. |
| Bandas y geometría acumulada durante la edición | Limpieza completa independiente del recorte del viewport; encuadre e inspector comparten su borde real. Se desplaza la cámara y se prueban cuatro tamaños de ventana. |
| Lámpara y otros artículos sin modelo al colocarlos | La restauración de visuales publicados se aplica también a la instancia provisional, antes de que el proxy capture sus mallas/materiales. Conserva la pose local del modelo publicado y las autoridades de creación/colocación. |
| Título largo solapado y producto duplicado | Campos independientes, límites de líneas y ajuste tipográfico; el fondo ambiental no contiene el producto seleccionado. |
| Herramientas y categorías planas | Hover y foco elevan el icono; pulsar lo hunde; salir restaura exactamente su posición. Sombra corta, borde de luz y relieve del control. |
| Miniaturas dentadas | Fotografías a 768×640, producto destacado a 768×1024, MSAA 4×, mipmaps, filtrado trilineal y geometría completa. |
| Sombras 3D pixeladas | Pipeline temporal de Edición con atlas de 8192 en el equipo de prueba (4096 de alternativa), sombras direccionales suaves de calidad alta y distancia de sombras acotada. Se conservan las cascadas y se restauran ajustes al salir. Ningún asset URP del proyecto se sobrescribe. |
| Cuadrícula permanente, plana y dentada | Solo se dibuja con Pared, Habitación, Módulo, Puerta, Ventana o Separador activos. Plano único con shader analítico: líneas métricas, nodos, puntos secundarios adaptados al tamaño en pantalla, foco local del cursor y luz/sombra sutil. Sin textura de baja resolución ni tiras geométricas subpíxel. |

## Guion ejecutable

1. Abrir el ejecutable por el inicio normal. Comprobar las opciones Ivory y crear el restaurante con los botones reales. Capturar a 1280×720 y 1920×1080.
2. Entrar en Edición y recorrer catálogo, páginas, búsqueda vacía, favoritos, Propiedades/Estilo, movimiento, historial, creación/cancelación, Construir y Superficies.
3. Redimensionar a 1600×840, 1600×1000, 1280×720 y 1920×1080. Verificar los bordes de cámara/inspector, la limpieza completa y el resultado tras mover la cámara.
4. Enviar los eventos reales de puntero a una herramienta: entrar, pulsar, soltar y salir. Verificar elevación, hundimiento y restitución exacta. Repetir hover en una categoría.
5. Iniciar la creación real de cada uno de los 28 artículos del catálogo; actualizar pose; comprobar que el proxy envía la malla y el material del artículo a dibujo; capturar y cancelar. Verificar que no quedan instancias adicionales. Los renderers fuente deshabilitados son parte del proxy nativo y no indican invisibilidad por sí solos.
6. Seleccionar Iluminación y recorrer sus tarjetas. Comprobar los límites de los glifos de nombre, descripción y precio y la ausencia de producto duplicado. Revisar visualmente la lámpara en el mundo y las miniaturas de Sillas.
7. Probar los cuatro suelos y las cuatro paredes, y repetir ambos grupos: 16 sustituciones. Exigir que ambos grupos contienen cuatro acabados, una previsualización activa, un renderer visible por identidad y el último material. Preparar borradores alternos; comprobar que no se duplica lo confirmado. En paredes comprobar que todos los triángulos miran al interior. Cancelar y verificar limpieza.
8. Renderizar la misma cámara, resolución y escena con el ajuste anterior y con el nuevo ajuste de sombras. Comprobar atlas/filtro activos; desactivar y reactivar el componente para verificar restauración y reaplicación. Salir de Edición y comprobar la navegación normal.
9. Verificar que la cuadrícula está oculta en Colocar, Seleccionar y Superficies; visible en las seis herramientas de construcción; y que el botón permite ocultarla/restaurarla dentro de construcción. Comprobar que el shader es compatible y capturar el suelo limpio y la guía activa. La visibilidad no modifica el ajuste espacial.

## Trazabilidad de las iteraciones

Las iteraciones fallidas se conservan en la carpeta de evidencia. Se corrigieron supuestos del guion: esperar al final del frame para medir hover; consultar la instancia provisional autorizada; comprobar los envíos del proxy en lugar del renderer fuente; esperar a cancelar antes de seleccionar categoría; abrir el acordeón Destino para preparar el acabado. La primera vuelta no cubría paredes porque usaba el identificador incorrecto `interior`; se sustituyó por `wall` con una aserción de cardinalidad. Esa cobertura detectó una inversión de triángulos introducida durante esta corrección; se retiró antes de entregar. No se presenta esa inversión como un defecto original del juego.

La primera compilación de la guía nueva detectó `line`, palabra reservada de HLSL, usada como variable. Se renombró a `gridLine`. El Player rechazó el shader no compatible y la prueba no se marcó como válida. El builder ahora exige además `totalErrors == 0`: Unity podía devolver `Succeeded` aun habiendo registrado errores de shader. Se conserva la iteración fallida con sus dos errores en el informe; no se mezcla con el resultado final.

## Base de revisión

La escena de trabajo recibió cambios externos durante la tarea. Se preservó íntegra. Esta revisión utiliza la opción explícita `-UseApprovedSceneSnapshot`, que copia la escena original aprobada a `Assets/UIReviewSnapshot/Prototype_Restaurant.unity`, con identidad propia. El SHA-256 del contenido aprobado es `6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4`. La fuente externa no se escribe. El guard de la build normal sigue rechazando una escena divergente: la excepción requiere el argumento explícito.

Durante la validación también apareció un helper temporal de otra revisión de camareros: añadía texto de diagnóstico y una mesa primitiva magenta al arrancar. Su bootstrap queda excluido únicamente del producto `BistroBuilderEditorEditorialPreview`; permanece disponible en la revisión de camareros. Se comprueba que no se inyecta en esta entrega.

Comando desde la raíz del repositorio:

```powershell
& Tools/UIVisualMigration/BuildApprovedPreview.ps1 -RunQa -EditorReferenceQaOnly -UseApprovedSceneSnapshot
```

Destino: `Builds/BistroBuilder_EditorCorrecciones_20261117`. Evidencia: `output/UIVisualMigration/2026-11-17/EditorCorrections`. El lanzador normal no pasa argumentos que omitan el inicio. Las capturas de sombras son comparaciones técnicas del mismo encuadre; no sustituyen la revisión artística del creador ni acreditan el rendimiento en otras GPU.

## Resultado

Última ejecución del Player: **423 comprobaciones, 90 capturas y 0 errores de ejecución**. Compilación Unity: **0 errores y 12 avisos**. Contratos: **865 comprobaciones en 35 suites, sin fallos**. Auditoría: **2200 títulos y 86 viewports, 0 hallazgos**. Compilación C# independiente: runtime/editor sin errores. El atlas real medido es de 8192.

Se inspeccionaron visualmente el suelo limpio en Colocar, la guía en Construir, las paredes oliva/nogal sin bandas acumuladas, la lámpara provisional visible y la comparación de sombras del mismo encuadre. `validated-artifacts.json` sella los hashes de las capturas vigentes, el ejecutable, su ensamblado, los cambios de presentación y la escena aprobada. El manifiesto `approved-source-files.json` conserva el hash de la escena de trabajo al empezar. Otros cambios externos continuaron durante el cierre; `working-scene-observed.json` registra el hash posterior y el de la copia aprobada sin sobrescribir la escena de trabajo. No se declara que esa escena de trabajo permanezca idéntica ni que esté validada por esta build.

La compilación C# independiente completó runtime 972 fuentes/0 errores y editor 864 fuentes/0 errores. Otra ejecución de Unity eliminó después su resumen de `Temp`; la salida efectiva se conserva en `compile-final-transcript.txt`. Los informes de build, Player, contratos y capturas permanecen fuera de `Temp`.

El lanzador `ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd` apunta a esta build. La validación histórica de 174 comprobaciones se conserva en `EDITOR_REFERENCE_ACCEPTANCE_20261116.md`; no cubría las nuevas incidencias. Este recorrido no revalida los diez menús ni cierra el bloque visual global 21A. La revisión artística del creador sigue pendiente.
