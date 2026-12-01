from pathlib import Path
import datetime
import hashlib
import json
import subprocess

repo = Path(__file__).resolve().parents[2]
approved = repo / 'Integration/ApprovedEditorV2/UnityProject'
evidence = repo / 'output/UIVisualMigration/2026-11-12/Actividad'
build = repo / 'Builds/BistroBuilder_Actividad_20261112'
sha = lambda p: hashlib.sha256(p.read_bytes()).hexdigest()
compiled = json.loads((build / 'build-report.json').read_text(encoding='utf-8-sig'))
startup = json.loads((evidence / 'startup-report.json').read_text(encoding='utf-8-sig'))
assert compiled['success'] and compiled['errors'] == 0
assert startup['success'] and not startup['errors']
scene = approved / 'Assets/Scenes/Prototype_Restaurant.unity'
assert sha(scene) == compiled['sceneSha256'] == '6a30bae258c21d638d09c972051584b52514a359e55b700dadd7d3d22b556cf4'
sources = [
    'Assets/Scripts/Presentation/UI/BistroBuilderActividadView.cs',
    'Assets/Scripts/Presentation/UI/BistroBuilderActividadView.Ui.cs',
    'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.cs',
    'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.Actividad.cs',
    'Assets/Scripts/Presentation/UI/BistroBuilderTableSelectionController.cs',
    'Assets/Scripts/Presentation/UI/BistroBuilderPointerFeedback.cs',
    'Assets/Scripts/Presentation/Staff/BistroBuilderPersonalIcon.cs',
    'Assets/Scripts/Presentation/UI/Activity/ActivityPanelController.cs',
    'Assets/Scripts/Application/Activity/ActivityFeedRuntime.cs',
    'Assets/ApprovedPreviewQa/BistroBuilderApprovedStartupProbe.Actividad.cs',
]
assembly = build / 'BistroBuilder_Data/Managed/Assembly-CSharp.dll'
assert max((approved / p).stat().st_mtime for p in sources) <= assembly.stat().st_mtime < (evidence / 'startup-report.json').stat().st_mtime
contracts = (build / 'activity-contracts.txt').read_text(encoding='utf-8-sig')
assert '[FAIL]' not in contracts and contracts.count('[OK]') >= 17
frames = [p for p in startup['frames'] if p.startswith('actividad-')]
assert len(frames) >= 10
assert all((evidence / p).exists() for p in frames)
report = {
    'recordedUtc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
    'build': compiled, 'normalStartup': 'Real Ivory menu and restaurant creation; no skip-opening flags',
    'startupMenuReadyUtc': startup['menuReadyUtc'], 'startupChecks': len(startup['checks']),
    'activityContracts': contracts.count('[OK]'), 'errors': startup['errors'],
    'sourceSha256': {p: sha(approved / p) for p in sources}, 'assemblySha256': sha(assembly),
    'captureSha256': {p: sha(evidence / p) for p in frames},
    'authority': 'Existing ActivityFeedService, aggregator, formatter, target router, table selection, table contextual actions, Orders and Universal SaveGame',
    'prototypeDataImported': False, 'externalOriginalModified': False, 'oldRootAssetsModified': False,
    'scope': 'Approved Activity presentation, independent table context and D-036 navigation; preserves existing operational order/bill commands',
}
(evidence / 'integration-report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
paragraph = f'''**Integración de Actividad del 12/11/2026.** La build de revisión actual es `Builds/BistroBuilder_Actividad_20261112/BistroBuilder.exe`, generada desde `Integration/ApprovedEditorV2/UnityProject`, con el perfil aislado `BistroBuilderActividadPreview`. El botón Actividad alterna el panel izquierdo y vuelve desde gestión con un clic, conservando la protección de borradores de Carta y operaciones ocupadas de Opciones. El contexto de mesa es independiente y conserva su selección al pasar por gestión. No se altera el servicio ni se impone una velocidad o pausa.

Se ha aplicado el diseño aprobado de grafito, marfil y bronce, Roboto Condensed, iconos existentes, V21 y E5.5. El panel vacío permanece disponible. Hoy, Incidencias, Oportunidades y Reservas proyectan el mismo feed canónico; los críticos pendientes siguen accesibles entre días y filtros. Se conserva agrupación, antispam, destinos alternos, el historial y la persistencia existentes. El indicador discreto se muestra con críticos y el panel oculto, sin modal ni apertura forzada.

El contexto lee selección, mesa, comanda y esperas reales. La consulta es de solo lectura; gestionar comanda conserva la entrada operativa existente. Explicar, disculparse y agilizar cuenta se ofrecen según las fachadas canónicas y revalidan mesa, grupo, fase y disponibilidad al confirmar. No se importan los IDs, precios, posiciones ni estados ficticios del HTML.

La compilación terminó con 0 errores y {compiled['warnings']} avisos. El arranque Ivory y las regresiones pasaron {len(startup['checks'])} comprobaciones; el contrato de Actividad, {contracts.count('[OK]')}. Se verificaron los cuatro filtros, vacío, críticos ocultos, agrupación con destinos reales, ausencia de destino, consulta de comanda y restauración mediante Universal SaveGame. Capturas a 1280×720 y 1920×1080 e informe en `output/UIVisualMigration/2026-11-12/Actividad`. La escena conserva su SHA aprobado; el Assets antiguo y la fuente externa permanecen intactos.

'''
recovery = repo / 'docs/UI_APPROVED_STARTUP_RECOVERY.md'
text = recovery.read_text(encoding='utf-8-sig')
if '**Integración de Actividad del 12/11/2026.**' not in text:
    at = text.index('\n\n') + 2
    recovery.write_text(text[:at] + paragraph + text[at:], encoding='utf-8')
validation = approved / 'docs/40_TESTING/UI_ACTIVIDAD_APPROVED_20261112.md'
validation.write_text('# Actividad aprobada — integración del 12/11/2026\n\n' + paragraph + '\nEsta validación cierra esta adaptación de Actividad. No declara cerrado el rediseño global 21A ni los bloques visuales pendientes.\n', encoding='utf-8')
functional = subprocess.check_output(['git', 'show', '3c767ce6:docs/30_UI_UX/SUBOPCIONES_MODO_JUEGO_ACTIVIDAD.md'], cwd=repo).decode('utf-8')
functional = functional.replace('**Integración en Unity:** PENDIENTE DE VERIFICACIÓN en la build de juego; no declarar funcional lo no probado.', '**Integración en Unity:** presentación aprobada e integrada el 12/11/2026. [Validación del arranque real, interacciones y persistencia](../40_TESTING/UI_ACTIVIDAD_APPROVED_20261112.md). El registro de revisión original al final de este documento se conserva como antecedente.')
functional = functional.replace('- El indicador de crítico pendiente funciona con Actividad oculto y desaparece únicamente cuando no hay críticos pendientes.', '- El indicador se muestra con críticos pendientes y Actividad oculta. Al abrir el panel, el aviso continúa dentro del feed; consultar u ocultar no resuelve la causa. Precisión de presentación aprobada visualmente el 12/11/2026, que concreta la redacción inicial «desaparece únicamente cuando no hay críticos pendientes».')
(approved / 'docs/30_UI_UX/SUBOPCIONES_MODO_JUEGO_ACTIVIDAD.md').write_text(functional, encoding='utf-8')
status = '''# Estado del rediseño visual de Modo Juego — 12/11/2026

Estado de esta tanda visual, basado en las aprobaciones del usuario y las builds de integración. No es el estado de implementación de los dominios de gameplay: Inventario, Proveedores y Reservas ya existen, pero conservan su presentación anterior.

| Bloque visual | Pantalla | Estado de esta tanda |
|---|---|---|
| 01 | Personal: Plantilla, Candidatos, Horarios | Aprobado e integrado |
| 02 | Carta: Cartas y reglas, Platos | Aprobado e integrado |
| 03 | Inventario | Pendiente de diseñar, aprobar e integrar con esta estética |
| 04 | Proveedores | Pendiente de diseñar, aprobar e integrar con esta estética |
| 05 | Reservas | Pendiente de diseñar, aprobar e integrar con esta estética |
| 06 | Economía: Resumen, Resultados, Caja, Históricos, Financiación | Aprobado e integrado |
| 07 | Marketing: Catálogo, Campañas activas | Aprobado e integrado |
| 08 | Reputación: Valoración y opiniones | Aprobado e integrado |
| 09 | Opciones: nueve categorías | Aprobado e integrado |
| 10 | Actividad: acceso directo y cuatro filtros internos | Aprobado e integrado |

Resultado: 7 de 10 bloques de Modo Juego integrados con esta dirección visual. V21 y E5.5 permanecen como barras aprobadas compartidas.

Modo Edición conserva la base aprobada de Editor V2 y sus particularidades. El cierre del conjunto 21A requiere todavía comprobar la coherencia global con esa base; esta tanda no sustituye su diseño aprobado ni ratifica su cierre global.

La build acumulativa actual y la evidencia están documentadas en [Actividad aprobada](../40_TESTING/UI_ACTIVIDAD_APPROVED_20261112.md). Los anteriores hitos de la entrega están en `docs/UI_APPROVED_STARTUP_RECOVERY.md` de la raíz del repositorio.
'''
(approved / 'docs/30_UI_UX/UI_VISUAL_MIGRATION_STATUS_20261112.md').write_text(status, encoding='utf-8')
roadmap = approved / 'docs/00_PRODUCT/ROADMAP.md'
text = roadmap.read_text(encoding='utf-8-sig')
marker = '## Integración visual de Actividad — 12/11/2026'
if marker not in text:
    roadmap.write_text(text.rstrip() + '\n\n' + marker + '\n\nActividad está aprobada e integrada en la copia completa, con arranque Ivory y regresiones reales verificadas. Se conservan el feed, las autoridades de contexto y Universal SaveGame. Modo Juego tiene 7/10 bloques visuales de esta tanda integrados; faltan Inventario, Proveedores y Reservas. Modo Edición conserva su base aprobada. Esto no cierra el bloque global 21A. [Validación](../40_TESTING/UI_ACTIVIDAD_APPROVED_20261112.md) · [Estado visual](../30_UI_UX/UI_VISUAL_MIGRATION_STATUS_20261112.md).\n', encoding='utf-8')
print(json.dumps({'success': True, 'startupChecks':len(startup['checks']), 'activityContracts':contracts.count('[OK]'), 'warnings':compiled['warnings'], 'visualBlocksIntegrated':7, 'pending':['Inventario','Proveedores','Reservas']}))
