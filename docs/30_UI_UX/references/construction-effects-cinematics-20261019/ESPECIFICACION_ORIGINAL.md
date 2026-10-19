# BISTRO BUILDER — SISTEMA DE EFECTOS DE CONSTRUCCIÓN CINEMATOGRÁFICOS V1

> **Documento de ejecución para Codex — GPT-6.1 Sol / razonamiento Muy alto (si está disponible).**
>
> **Material de referencia obligatorio:** seis imágenes suministradas por el usuario, correspondientes a los efectos A, C, E, I, K y F, en ese orden. Comprueba que las seis imágenes son accesibles antes de implementar. Si no lo son, solicítalas: no inventes sus detalles ni declares haberlas analizado.
>
> **Alcance:** implementación real sobre el proyecto Bistro Builder, en una rama y worktree aislados. **No integrar en la rama principal sin aprobación expresa del usuario.**

## ROL Y OBJETIVO

Actúa como un equipo senior especializado en gráficos 3D en tiempo real, programación avanzada de Unity, shaders HLSL, geometría procedural, VFX, animación técnica y optimización gráfica para PC.

Trabajas sobre el proyecto real **Bistro Builder**, desarrollado con **Unity 6000.3.19f1**.

Tu misión es **diseñar, programar, integrar y validar seis efectos de construcción visualmente extraordinarios**, tomando como referencia las seis imágenes adjuntas.

No quiero únicamente prototipos, aproximaciones visuales ni demostraciones aisladas. Quiero un sistema de producción, reutilizable, modular, profesional y preparado para integrarse en el **modo Edición V2**.

El resultado debe tener la calidad, definición y atención al detalle propias de un videojuego comercial de alto nivel.

---

## 1. INSPECCIÓN DEL PROYECTO Y SEGURIDAD

Antes de escribir código:

1. Inspecciona el proyecto real y su arquitectura.
2. Identifica el pipeline gráfico activo (URP, HDRP u otro).
3. Examina la implementación actual de construcción, paredes, habitaciones, previsualización y modo Edición V2.
4. Identifica los sistemas de placement, snapping, geometría, materiales, iluminación, undo/redo y persistencia.
5. Comprueba qué herramientas gráficas, paquetes y shaders están disponibles.
6. Evalúa las limitaciones reales de rendimiento y compatibilidad.

La rama principal de referencia del proyecto es `integration/master-current-20260918`. Comprueba su existencia y estado antes de utilizarla.

Trabaja en una **rama y worktree independientes**. No modifiques ni mezcles la rama principal y evita interferir con los trabajos paralelos de otros agentes. Inspecciona el estado del repositorio antes de intervenir y no sobrescribas cambios ajenos.

Conserva absolutamente todo lo que ya funciona.

**Prohibido incorporar obreros, NPCs constructores, herramientas de albañilería o animaciones de personas levantando estructuras.** Toda la construcción debe representarse mediante efectos abstractos, arquitectónicos y elegantes.

## 2. OBJETIVO GRÁFICO: MÁXIMA CALIDAD

Desarrolla los efectos utilizando la mejor combinación técnicamente justificada de:

- C# avanzado y programación orientada a datos.
- Shaders HLSL personalizados o Shader Graph cuando resulte apropiado.
- Animación procedural de geometría y vértices.
- Mesh generation, mesh deformation y revelado progresivo.
- Iluminación emisiva y bloom controlado.
- Partículas de precisión, destellos, estelas y elementos energéticos.
- Interpolaciones no lineales, curvas de velocidad y animaciones secundarias.
- Efectos de profundidad, normales y sombreado.
- Técnicas GPU cuando aporten una mejora verificable.
- Instancing, pooling y optimización de materiales.
- Sincronización exacta entre efectos visuales y geometría final.

No utilices recursos gráficos genéricos que hagan perder calidad al resultado.

Los efectos deben soportar **1920×1080, 2560×1440 y 3840×2160** con nitidez, antialiasing adecuado y adaptación a distintas configuraciones gráficas.

La máxima calidad visual debe ser compatible con el renderizado en tiempo real. No impongas supersampling extremo, ray tracing ni efectos costosos sin verificar previamente su viabilidad.

Quiero detalles finos, bordes perfectamente definidos, materiales convincentes, transiciones suaves, buena respuesta a la iluminación ambiental y ausencia de parpadeos, banding, z-fighting y artefactos.

## 3. LOS SEIS EFECTOS QUE DEBES DESARROLLAR

### EFECTO A — TRAZO DE LUZ

**Referencia:** primera imagen adjunta.

**Concepto:** la construcción nace de un dibujo luminoso que se transforma en arquitectura sólida.

**Secuencia:**

1. Aparecen los primeros puntos de anclaje.
2. Un trazo luminoso recorre progresivamente los bordes de la construcción.
3. El recorrido produce una delicada estela energética.
4. Surge una superficie arquitectónica translúcida entre los trazos.
5. La geometría adquiere volumen y materialidad.
6. La iluminación se concentra brevemente en las aristas.
7. El brillo desaparece y queda la estructura definitiva.

Los trazos deben tener un núcleo luminoso fino, halo suave y puntos de energía sutiles.

Para habitaciones, el trazado debe recorrer el perímetro correctamente y revelar las paredes manteniendo la coherencia entre esquinas.

No quiero simples líneas que aparecen de golpe. Quiero movimiento fluido, recorrido direccional, profundidad y sincronización precisa.

### EFECTO C — ENSAMBLAJE FLOTANTE

**Referencia:** segunda imagen.

**Concepto:** los elementos arquitectónicos se ensamblan con precisión, como si estuvieran suspendidos por una fuerza invisible.

**Secuencia:**

1. Aparece una representación luminosa de los puntos de montaje.
2. Los componentes quedan visualmente separados o desplazados de su posición final.
3. Cada pieza inicia un movimiento controlado hacia su anclaje.
4. Las piezas desaceleran de manera natural.
5. Se produce un encaje preciso acompañado de un pequeño pulso de luz.
6. Se completa la geometría y desaparecen las ayudas visuales.

Para habitaciones, las paredes deben ensamblarse de forma coordinada, sin atravesarse ni mostrar uniones incorrectas.

Utiliza interpolaciones y trayectorias elegantes, anticipación de movimiento y un asentamiento final sutil.

El movimiento debe transmitir precisión arquitectónica, no piezas flotando aleatoriamente.

### EFECTO E — PLIEGUE ARQUITECTÓNICO

**Referencia:** tercera imagen.

**Concepto:** las superficies arquitectónicas emergen mediante una transformación geométrica similar al desplegado de una estructura.

**Secuencia:**

1. Aparece una planta o contorno translúcido.
2. Se iluminan las líneas que actuarán como ejes de transformación.
3. La geometría comienza a desplegarse desde su base.
4. Las superficies rotan y se elevan progresivamente.
5. Las paredes alcanzan la vertical.
6. Se alinean las esquinas y se consolida la construcción.
7. Desaparecen las líneas auxiliares.

La transformación debe presentar movimiento volumétrico real y una correcta relación entre pivotes, caras, normales y materiales.

Para habitaciones, las paredes deben desplegarse de forma coordinada.

No quiero un efecto de simple escalado vertical: necesito un auténtico despliegue geométrico cuando la topología lo permita.

### EFECTO I — ESTRATOS EN ASCENSO

**Referencia:** cuarta imagen.

**Concepto:** la arquitectura aparece mediante capas horizontales que ascienden, se ensamblan y se fusionan.

**Secuencia:**

1. Se revela una representación del volumen final.
2. Aparecen sucesivos estratos arquitectónicos.
3. Cada estrato asciende o se materializa siguiendo una secuencia temporal.
4. Una luz de progreso recorre los niveles.
5. Los estratos forman una estructura completa.
6. Las divisiones se fusionan hasta obtener una superficie continua.
7. Queda únicamente la geometría definitiva.

Las capas deben tener volumen, sombreado e iluminación coherentes.

El sistema debe permitir ajustar cantidad de estratos, separación, velocidad y solapamiento temporal.

La transición final debe ser impecable: no deben permanecer juntas visibles ni huecos.

### EFECTO K — OLA DE CREMALLERA

**Referencia:** quinta imagen.

**Concepto:** una onda constructiva recorre la estructura y va convirtiendo su representación provisional en materia sólida.

**Secuencia:**

1. Aparece una superficie de guía translúcida.
2. Se activa un frente de construcción luminoso.
3. El frente avanza de manera continua a lo largo de la pared.
4. Pequeños elementos geométricos se conectan siguiendo el movimiento.
5. La zona recorrida adquiere materialidad definitiva.
6. Una última onda energética recorre los bordes.
7. La construcción queda completamente consolidada.

No quiero una animación de textura desplazándose sobre un muro ya construido.

El revelado debe tener profundidad visual y una relación coherente con el volumen, utilizando una estrategia de geometría o shader que evite artefactos.

Para habitaciones, la onda debe propagarse correctamente por el perímetro y gestionar las esquinas.

### EFECTO F — MATERIALIZACIÓN PROGRESIVA

**Referencia:** sexta imagen.

**Concepto:** la estructura emerge desde una representación casi etérea hasta adquirir una apariencia sólida, mediante una transición orgánica y controlada.

**Secuencia:**

1. Aparece una estructura translúcida, con sus límites arquitectónicos definidos.
2. Se manifiestan puntos luminosos de referencia.
3. Surgen pequeños núcleos de material.
4. Estos núcleos crecen y se conectan progresivamente.
5. Una transición de materia recorre las superficies.
6. Desaparece cualquier transparencia residual.
7. Se consolida el modelo sólido definitivo.

Utiliza máscaras procedurales de alta calidad, ruido espacial coherente, disolución controlada y tratamiento preciso de bordes.

Evita la apariencia de humo volumétrico pesado, niebla artificial o manchas de baja resolución.

Debe parecer un proceso refinado de materialización arquitectónica, no una transición genérica de opacidad.

## 4. SOPORTE DE MUROS Y HABITACIONES

Todos los efectos deben funcionar sobre los elementos reales del proyecto.

Como mínimo, contempla:

- Muros individuales de diferentes longitudes y alturas.
- Habitaciones rectangulares de diferentes dimensiones.
- Diferentes espesores y materiales.
- Esquinas y encuentros entre paredes.
- Geometría orientada en distintas direcciones.
- Transformaciones y coordenadas reales del mundo.

Inspecciona también otras tipologías existentes, como paredes con huecos, puertas, ventanas o geometría compleja, y determina cómo tratarlas correctamente.

**La geometría definitiva debe proceder del sistema de construcción existente.** Los efectos no pueden sustituir el objeto verdadero por una versión simplificada de baja calidad.

Distingue rigurosamente entre la representación visual temporal y el objeto definitivo.

No comprometas colliders, snapping, Navigation, guardado/carga, selección ni las reglas del modo Edición.

La animación no debe provocar construcciones duplicadas, pérdida de materiales, desplazamientos finales ni inconsistencias entre representación visual y estado lógico.

## 5. ARQUITECTURA DEL SISTEMA

Diseña una arquitectura extensible, con responsabilidades bien separadas:

- Controlador de secuencias de construcción.
- Interfaz común para efectos.
- Implementación individual de cada uno de los seis efectos.
- Gestión de geometría temporal.
- Gestión de materiales y shaders.
- Pooling de recursos visuales.
- Configuración de curvas y duraciones.
- Gestión de calidad gráfica y LOD.
- Integración con el flujo de confirmación del modo Edición V2.
- Gestión de cancelación, interrupciones y limpieza.

Los seis efectos deben poder seleccionarse independientemente mediante una configuración, sin tener que modificar código central para cambiar entre ellos.

Deben ser deterministas cuando proceda, reproducibles y configurables.

Incorpora un mecanismo que garantice que todos los recursos temporales se liberan correctamente incluso si la animación se interrumpe.

Evita actualizaciones CPU innecesarias, asignaciones repetitivas de memoria y reconstrucciones de malla evitables.

No añadas dependencias externas injustificadas.

## 6. DIRECCIÓN ARTÍSTICA

La identidad visual debe ser:

**Elegante, sofisticada, arquitectónica, moderna, limpia y de alta precisión.**

Utiliza:

- Trazos finos.
- Luz dorada o marfil cálido, configurable.
- Halos contenidos.
- Pequeñas partículas de acento.
- Sombreado realista.
- Materiales físicamente coherentes.
- Animación suave y expresiva.
- Transiciones temporales cuidadosamente dirigidas.

No quiero explosiones, neones exagerados, partículas excesivas ni efectos de videojuego de fantasía.

Los efectos deben parecer tecnologías arquitectónicas de construcción avanzadas.

Estudia cuidadosamente las imágenes de referencia, pero interprétalas como secuencias animadas tridimensionales, no como ilustraciones planas.

La duración inicial debe situarse aproximadamente entre **0,7 y 1,5 segundos**, configurable por efecto y tipo de construcción.

El usuario debe percibir una construcción extraordinariamente fluida, sin tener que esperar innecesariamente.

## 7. OPTIMIZACIÓN PROFESIONAL

Bistro Builder es un juego de PC y el rendimiento es una prioridad.

Antes de optimizar, mide el coste real de las soluciones propuestas.

Implementa perfiles de calidad gráfica, incluyendo un perfil Ultra visualmente completo y alternativas optimizadas.

Prioriza:

- Eficiencia GPU.
- Control de overdraw y transparencias.
- Minimización de draw calls.
- Uso responsable de buffers y materiales.
- Pooling y reutilización de recursos.
- Ausencia de asignaciones GC en los recorridos críticos.
- Compatibilidad con diferentes tamaños de geometría.
- Comportamiento estable durante construcciones consecutivas.

No reduzcas la calidad visual por comodidad de implementación.

Tampoco sacrifiques el rendimiento general del juego para conseguir efectos puntuales innecesariamente costosos.

El objetivo es mantener **60 FPS o más a 1080p** en el hardware objetivo una vez que este se haya identificado y validado, con perfiles adaptables para resoluciones superiores.

Registra tiempos de CPU, GPU, memoria y costes específicos de las animaciones, comparándolos con el comportamiento anterior.

## 8. IMPLEMENTACIÓN Y VALIDACIÓN

No te detengas en el diseño técnico.

**Debes programar realmente el sistema.**

Trabaja por iteraciones:

1. Inspección y diagnóstico del proyecto.
2. Diseño técnico y definición de interfaces.
3. Implementación de la infraestructura común.
4. Implementación individual de los seis efectos.
5. Integración con los objetos reales.
6. Pruebas automáticas y de integración.
7. Pruebas visuales y de rendimiento.
8. Corrección de defectos.
9. Validación final.

No consideres finalizado un efecto porque compile.

Desarrolla pruebas profesionales para comprobar:

- Compilación y compatibilidad con Unity.
- Exactitud de la geometría final.
- Coherencia de transformaciones.
- Conservación de materiales.
- Funcionamiento con diferentes dimensiones.
- Comportamiento de las esquinas.
- Repetición de animaciones sin fugas.
- Cancelación y reinicio.
- Integración con guardado y carga.
- Ausencia de regresiones en el modo Edición.
- Funcionamiento de todos los perfiles gráficos.
- Correcta limpieza de los objetos temporales.
- Rendimiento en escenarios representativos.

Realiza pruebas visuales reales en el motor siempre que el entorno lo permita.

Genera capturas comparativas y vídeos breves de cada uno de los seis efectos, aplicados tanto a muros como a habitaciones.

Cuando sea viable, produce también capturas de inspección a **3840×2160**, sin confundir esa calidad de captura con los requisitos de rendimiento en tiempo real.

Las capturas deben mostrar el resultado real de Unity, no imágenes generadas artificialmente.

Si detectas un resultado mediocre, un efecto incoherente, un problema gráfico o una regresión, corrígelo antes de declararlo válido.

Nunca declares PASS una prueba que no hayas podido ejecutar. Diferencia claramente las comprobaciones realizadas, las pendientes y los problemas encontrados.

## 9. CRITERIO DE CALIDAD

Quiero un sistema que pueda competir visualmente con los efectos de construcción de juegos comerciales modernos.

Rechaza soluciones simplistas como:

- Hacer aparecer un cubo con una interpolación de escala.
- Aplicar únicamente un fade de transparencia.
- Mover partículas genéricas sin relación con la geometría.
- Sustituir animaciones geométricas por texturas animadas sin profundidad.
- Utilizar geometría de prueba como resultado definitivo.
- Presentar renders conceptuales como si fueran una implementación funcional.

Cada efecto debe tener una personalidad reconocible y un acabado propio.

La elegancia, la precisión, la legibilidad visual y la calidad del movimiento son tan importantes como la complejidad técnica.

## 10. ENTREGA FINAL

No mezcles automáticamente los cambios con la rama principal.

Entrega:

1. Código funcional y organizado.
2. Shaders, materiales y recursos necesarios.
3. Integración verificable con el modo Edición V2.
4. Los seis efectos utilizables.
5. Sistema de configuración y selección de efectos.
6. Pruebas ejecutadas y resultados verificables.
7. Capturas y vídeos reales de funcionamiento, cuando sea posible.
8. Comparativa de rendimiento.
9. Rama y commit de entrega.
10. Relación clara de limitaciones reales pendientes.

Proporciona un resumen final breve, centrado en resultados y pruebas.

---

## 11. REQUISITOS ADICIONALES OBLIGATORIOS: REVISIÓN VISUAL Y APROBACIÓN DEL USUARIO

Estos criterios son **obligatorios**, no simples recomendaciones.

### 11.1. El movimiento importa tanto como la imagen fija

No basta con que una captura de pantalla sea bonita. La animación completa debe ser convincente y conservar la calidad durante toda la secuencia.

- Para **cada uno de los seis efectos**, genera una demostración real de **muro** y otra de **habitación**: **12 casos visuales como mínimo**.
- Siempre que el entorno de ejecución lo permita, entrega **vídeos grabados de Unity** que muestren el comienzo, la transición, el encaje/materialización y el estado final. Incluye, cuando sea útil, reproducción a velocidad normal y cámara lenta para inspeccionar defectos.
- Mantén una cámara y una iluminación comparables entre versiones para facilitar la revisión.
- Revisa el movimiento cuadro a cuadro en los efectos con transformación geométrica, con especial atención a colisiones visuales, discontinuidades, clipping, pivotes, normales, saltos de iluminación y aparición brusca de geometría.
- Asegúrate de que el objeto final es idéntico al objeto real del proyecto y de que las ayudas visuales desaparecen completamente.
- Si no puedes ejecutar Unity o grabar vídeo, indícalo claramente, identifica las causas y deja **pendiente la validación visual**. No presentes pruebas de código, renders sintéticos o simulaciones externas como equivalentes a una grabación real del motor.

### 11.2. No rebajar efectos difíciles a sustitutos genéricos

Vigila especialmente estos tres efectos:

- **E — Pliegue arquitectónico:** exige despliegue espacial y rotación real alrededor de pivotes coherentes cuando la topología lo permita. Un escalado vertical no es equivalente.
- **C — Ensamblaje flotante:** exige piezas con trayectorias, orientación, anticipación y encaje geométrico coherentes. Un desplazamiento aleatorio con fade no es equivalente.
- **K — Ola de cremallera:** exige un frente de construcción que cambie de manera convincente la representación espacial y material de la superficie. Un desplazamiento de textura luminoso sobre un muro completamente visible no es equivalente.

No marques ninguno de estos efectos como completo si has implementado solamente una aproximación provisional. Si una solución técnicamente correcta no consigue el resultado visual esperado, continúa iterando y presenta evidencia objetiva de la mejora.

### 11.3. Aprobación visual explícita: condición de cierre

**Las pruebas técnicas PASS no equivalen a aprobación artística.**

Establece tres estados separados para cada efecto:

1. **IMPLEMENTADO:** existe la implementación y está conectada al sistema.
2. **VALIDADO TÉCNICAMENTE:** han pasado las pruebas que realmente se ejecutaron, con evidencia identificable.
3. **APROBADO VISUALMENTE:** el usuario ha revisado la animación real y la ha aceptado expresamente.

**Ningún efecto alcanzará `APROBADO VISUALMENTE` por decisión unilateral de Codex.** Hasta recibir la aprobación expresa del usuario, su estado será `PENDIENTE DE REVISIÓN VISUAL`, aunque compile, supere todas las pruebas y su vídeo parezca satisfactorio.

Prepara una entrega de revisión con los seis efectos, sus 12 demostraciones, observaciones y diferencias conocidas. Espera las indicaciones del usuario para ajustes visuales. No integres en la rama principal sin autorización explícita.

### 11.4. Motor reutilizable, no seis animaciones independientes

No crees seis implementaciones desconectadas entre sí. Desarrolla un **motor visual de construcción reutilizable** con contratos de efecto, datos de geometría, secuenciación, políticas de calidad, gestión de temporales, configuración y pruebas comunes.

Deja preparada la extensión futura a otros efectos o tipologías arquitectónicas sin necesidad de reescribir el núcleo ni interferir con la lógica del juego.

## 12. CRITERIOS DE ACEPTACIÓN Y REPORTE

Documenta en una matriz verificable los **seis efectos × dos tipologías (muro/habitación)**. Para cada caso registra:

- Existencia e integración funcional.
- Pruebas técnicas realmente ejecutadas y su resultado.
- Evidencia visual real (ruta del vídeo/capturas, si existe).
- Observaciones de calidad y problemas pendientes.
- Estado de aprobación visual del usuario.
- Coste medido en los escenarios y equipos de prueba disponibles.

Separa cuidadosamente **hechos observados**, **objetivos de rendimiento**, **estimaciones** y **limitaciones**. No inventes FPS, resoluciones verificadas, vídeos, comandos ejecutados ni cobertura de pruebas.

Si existe un bloqueo externo (sin entorno Unity, dependencias faltantes, compilación imposible, imágenes inaccesibles, hardware no identificado), deja claramente indicado lo que has podido validar y lo que no, y no lo disfraces de entrega final aprobada.

## INSTRUCCIÓN FINAL

**Prioriza la calidad visual real sobre la rapidez de entrega. Programa, compila, inspecciona, prueba, corrige e itera con criterio profesional.**

No des por terminado el trabajo si solo has construido la infraestructura o creado una demostración parcial.

El objetivo es obtener **seis efectos de construcción cinematográficos**, de máxima fidelidad visual razonable, funcionales en el juego, cuidadosamente optimizados y **preparados para revisión y aprobación visual explícita del usuario antes de su integración definitiva**.
