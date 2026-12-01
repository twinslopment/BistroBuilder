# Integración aprobada de Bistro Builder

Abre `UnityProject` en Unity 6000.3.19f1. Es la fuente de la build acumulada del
30/11/2026. Reúne el arranque Ivory, el Editor V2, las barras V21 y E5.5 y los diez
bloques de gestión, junto con las fotos y recetas publicadas, los pedidos
compartidos, el emplatado de tres plazas y la nómina de sala y cocina. El
catálogo jugable reúne las 52 fichas del Catálogo Maestro y cinco referencias propias del juego.

Para editar el restaurante en Unity, abre [la escena de trabajo](UnityProject/Assets/Scenes/Prototype_Restaurant.unity). El Barrio de los Tilos está en la jerarquía como una instancia del prefab y se puede inspeccionar con Play detenido. La lista de escenas de compilación apunta a la escena de revisión aprobada, que carga el mismo prefab al arrancar.

Para probar los efectos en Play, abre **Tools → Bistro Builder → Climatología → Climate Studio**. Selecciona `Rain` o `Wind` y pulsa **Aplicar estado forzado**. **Volver al clima generado** restaura el estado de la partida.

El acceso de juego es [ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd](../../ABRIR_BISTRO_BUILDER_UI_APROBADA.cmd).
La versión de revisión es `0.28.23-tilos-clima.20261130`, en
`Builds/BistroBuilder_TilosClima_20261130`. El constructor predeterminado genera
esa misma build. Sus opciones de prueba seleccionan el recorrido de verificación
y escriben los guardados en una carpeta aislada por ejecución.

Ejecuta este comando desde la raíz del repositorio.

```powershell
./Tools/UIVisualMigration/BuildApprovedPreview.ps1 -NeighborhoodQa
```

El procedimiento usa por defecto la escena de revisión aprobada y verifica su SHA.
La escena de trabajo conserva los cambios del proyecto. [Información de la base aprobada](../../docs/UI_APPROVED_STARTUP_RECOVERY.md).

## Evidencia

- Lluvia sobre el asfalto, charcos con reflejo planar y ráfagas en hojas y toldos. Capturas y recorrido desde Ivory en `output/TilosClima`. [Verificación en Play desde la escena de trabajo](../../output/TilosClima/IntegracionUnity/verificacion-editor.txt).
- Barrio de los Tilos con materiales fotográficos, follaje texturizado y reflejos HDR. Capturas de día y de noche en `output/TilosMateriales`. Las fuentes y sumas de los recursos se registran en [el manifiesto local](UnityProject/Assets/Art/TilosMaterials/PolyHaven.sources.json). [Licencia CC0 de Poly Haven](https://polyhaven.com/license).
- Recreación de la calle Miguel Ángel Blanco, desde el cruce con Manuel Cueto Guisasola. Capturas de la vista de referencia, la plaza y el alumbrado en `output/OviedoMiguelAngelBlanco`. [Panorámica de junio de 2025](https://www.google.com/maps/@43.3636084,-5.8644033,3a,60y,352.24h,92.61t/data=!3m6!1e1!3m4!1sxklcs1UTGhhbN8sQCekiMQ!2e0!7i16384!8i8192).
- Barrio de los Tilos, recorrido desde Ivory, vistas a pie de calle y comprobación del alumbrado en `output/BarrioDeLosTilosDetalle`.
- Catálogo completo, comprobación de fichas únicas y prueba de compatibilidad en `output/Carta57/Catalogo`.
- Segunda tanda de Carta y prueba sobre una partida anterior en `output/Tanda2/Carta2`.
- Verificación de la nómina y de la primera tanda de Carta en `output/Ciclo`.
- Pruebas de Horarios y Servicio de la build anterior en `output/Integrada`.
- [Validación de los diez menús aprobados](UnityProject/docs/40_TESTING/UI_READABILITY_APPROVED_20261113.md).
- [Comparativa del inspector de Edición](UnityProject/docs/40_TESTING/EDITOR_STYLE_GALLERY_20261117.md).
- Candidatos cuenta con 40 retratos y 6.400 combinaciones de nombre y apellido. El recorrido anterior se conserva en `output/UIVisualMigration/2026-11-18/PersonalRetratosR10`.
