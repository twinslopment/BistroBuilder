# Estado del rediseño visual de Modo Juego — actualizado 13/11/2026

Los diez bloques de esta tanda están aprobados, integrados y verificados en la copia completa `Integration/ApprovedEditorV2/UnityProject`.

| Bloque | Pantalla | Estado |
|---|---|---|
| 01 | Personal: Plantilla, Candidatos, Horarios | Aprobado, integrado y verificado |
| 02 | Carta: Cartas y reglas, Platos | Aprobado, integrado y verificado |
| 03 | Inventario: Existencias, Alertas, Movimientos, Recepciones | Aprobado, integrado y verificado |
| 04 | Proveedores: Proveedores, Catálogo, Compra inteligente, Pedidos | Aprobado, integrado y verificado |
| 05 | Reservas: Agenda y gestión | Aprobado, integrado y verificado |
| 06 | Economía: Resumen, Resultados, Caja, Históricos, Financiación | Aprobado, integrado y verificado |
| 07 | Marketing: Catálogo, Campañas activas | Aprobado, integrado y verificado |
| 08 | Reputación: Valoración y opiniones | Aprobado, integrado y verificado |
| 09 | Opciones: nueve categorías | Aprobado, integrado y verificado |
| 10 | Actividad: acceso directo y cuatro filtros | Aprobado, integrado y verificado |

Resultado: **10 de 10 bloques de Modo Juego**. Grafito cálido, marfil, bronce y Roboto Condensed; V21 y E5.5 conservan su arte y medidas aprobados. Los servicios de gameplay existentes siguen siendo las autoridades.

La build acumulativa y el guion de pruebas, con todos los fallos encontrados y sus correcciones, están en [Integración 03–05 y pruebas de todos los menús](../40_TESTING/UI_GESTION_03_05_APPROVED_20261113.md).

Modo Edición conserva la base aprobada de Editor V2. Este cierre de la tanda de diez bloques no declara cerrado el conjunto global 21A ni las campañas largas de estrés pendientes.

Ampliación de Candidatos del 18/11: 40 retratos ilustrados (16 originales y 24 nuevos), 80 nombres y 80 apellidos para 6.400 combinaciones posibles. Se guardan en recursos locales de Unity. La tanda mantiene cinco candidatos y muestra un retrato distinto para cada uno. La lista y la ficha comparten la asignación. R10 valida esta ruta desde el arranque normal, incluida la contratación y la renovación, a 1280×720 y 1920×1080. Evidencia en `output/UIVisualMigration/2026-11-18/PersonalRetratosR10`.

Revisión de legibilidad del 13/11: Economía por vistas, listas paginadas, títulos completos y bordes suavizados. Build `BistroBuilder_UI_Legible_20261113`, 700 comprobaciones del ejecutable, 170 capturas y auditoría sin hallazgos. [Informe](../40_TESTING/UI_READABILITY_APPROVED_20261113.md).

R11 incorpora las correcciones de la auditoría del 18/11. En Opciones la decoración queda bajo las nueve categorías. En Platos la ficha conserva la foto publicada completa y el filtro admite títulos en dos líneas. En Edición se añaden el plegado de paneles y una salida con texto explícito. La revisión se limita al arranque normal y a esas rutas. 32 comprobaciones, 12 capturas y 0 errores de ejecución. Comparativa en `output/UIVisualMigration/2026-11-18/InterfazR11/comparativa-interfaz-r11.jpg`.

R12 ajusta el marco de Platos a la proporción de la imagen publicada. Centra el marco dentro del espacio disponible y muestra la foto completa de borde a borde. La ruta se verifica a 1280×720 y 1920×1080. Comparativa en `output/UIVisualMigration/2026-11-18/CartaFotoR12/foto-plato-antes-despues.png`.

El 16/11 el creador aporta una nueva referencia completa para Modo Edición y el 17/11 confirma el alcance exclusivo de ese menú, incluidos sus relieves. La implementación pasa la validación técnica: 174 comprobaciones, 33 capturas y auditoría sin hallazgos. Pendiente de revisión artística del creador. [Referencia vigente](EDITOR_REFERENCE_20261116.md) · [Evidencia](../40_TESTING/EDITOR_REFERENCE_ACCEPTANCE_20261116.md).

Correcciones posteriores del 17/11: build `BistroBuilder_EditorCorrecciones_20261117`, 423 comprobaciones, 90 capturas y 0 errores de ejecución. Cubre las regresiones de viewport, superficies, visuales de colocación, tarjetas, hover, miniaturas y sombras. La nueva cuadrícula solo se muestra al construir, con guía analítica suave y foco local. Auditoría sin hallazgos. Se usa la copia aislada aprobada y se preservan los cambios externos de la escena de trabajo. [Guion y fallos corregidos](../40_TESTING/EDITOR_CORRECTIONS_20261117.md). No se infiere aprobación artística del creador.

Entrega vigente de acabado: `BistroBuilder_EditorAcabado_20261117`. El creador rechaza la estética anterior; se rehacen controles, inspector, tarjetas y relieves usando sus recortes como referencia. Inicio normal, 428 comprobaciones, 93 capturas y 0 errores de ejecución; auditoría sin hallazgos. Comparación por regiones disponible. Pendiente de aceptación artística. [Informe](../40_TESTING/EDITOR_FINISH_20261117.md).

Revisión vigente R4: BistroBuilder_EditorAcabadoR4_20261117. Etiquetas de Opciones en Semibold y barra inferior con bronce mate, canto y sombra corta de la última referencia. 428 comprobaciones, 93 capturas y 0 errores de ejecución. Pendiente de aceptación artística.

Revisión vigente R5: sombreado interior del botón medido sobre la referencia, con banda central difuminada y rebote inferior. BistroBuilder_EditorAcabadoR5_20261117, 428 comprobaciones, 93 capturas y 0 errores. Se conservan las correcciones R4. Pendiente de aceptación artística.

Revisión R6: sombreado interior de bronce ligeramente más oscuro y suave, compartido por los controles de esa familia de Edición. BistroBuilder_EditorAcabadoR6_20261117: 428 comprobaciones, 93 capturas y 0 errores; conserva las correcciones anteriores.

Revisión vigente R7: `BistroBuilder_EditorEstiloR7_20261117`. Galería de variantes ampliada, materiales legibles y junta inferior con relieve de papel, conservando las autoridades y las correcciones anteriores. Arranque normal, 437 comprobaciones, 97 capturas y 0 errores; auditoría sin hallazgos. Comparativa real en el [informe de Estilo y junta](../40_TESTING/EDITOR_STYLE_GALLERY_20261117.md). Pendiente de aceptación artística.
