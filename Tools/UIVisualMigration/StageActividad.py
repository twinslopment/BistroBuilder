"""Approved Activity presentation adapters; the original external checkout is read-only."""
from pathlib import Path
import hashlib

ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT / 'Integration/ApprovedEditorV2/UnityProject'
UI = BASE / 'Assets/Scripts/Presentation/UI'

def write(path, text):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding='utf-8')
    meta = Path(str(path) + '.meta')
    if path.suffix == '.cs' and not meta.exists():
        meta.write_text('fileFormatVersion: 2\nguid: ' + hashlib.md5(path.relative_to(BASE).as_posix().encode()).hexdigest() + '\n')

def patch(path, before, after):
    text = path.read_text(encoding='utf-8-sig')
    if after in text: return
    assert before in text, (path, before[:80])
    write(path, text.replace(before, after, 1))

def stage_activity_controller():
    # Keep the established controller, canonical feed, formatter and aggregator.
    # Its old presentation is retained in the source as fallback, never run alongside this view.
    path = UI / 'Activity/ActivityPanelController.cs'
    field = '    private BistroBuilderActividadView approvedView;\n'
    header = '    private void Update()\n    {\n'
    adapter = '''        ResolveDependencies(); Subscribe();
        if (shell != null && feed != null)
        {
            if (approvedView == null)
            {
                approvedView = shell.GetComponent<BistroBuilderActividadView>();
                if (approvedView == null) approvedView = shell.gameObject.AddComponent<BistroBuilderActividadView>();
                approvedView.Configure(this, feed, targetRouter);
                dirty = true;
            }
            if (dirty || Time.unscaledTime >= nextResolveAt)
            {
                aggregator.Build(feed.Events, activeFilter, feed.CurrentDayIndex, displayEntries);
                approvedView.Present(displayEntries, formatter);
                dirty = false; nextResolveAt = Time.unscaledTime + .2f;
            }
            return;
        }
'''
    text = path.read_text(encoding='utf-8-sig')
    if text.count(field) == 2 and text.count(adapter) == 2:
        # Undo the duplicate inserted outside the existing performance scope.
        duplicate = field + field + header + adapter
        assert duplicate in text, path
        write(path, text.replace(duplicate, field + header, 1))
    elif field in text:
        assert text.count(field) == 1 and text.count(adapter) == 1, path
    else:
        patch(path, header, field + header + adapter)


if __name__ == '__main__':
    stage_activity_controller()
    patch(BASE / 'Assets/Scripts/Application/Activity/ActivityFeedRuntime.cs',
          '        switch (filter)\n        {',
          '''        // D-036: unresolved criticals remain accessible across days and internal filters.
        if (!item.resolved && definition.Severity == ActivitySeverity.Critical) return true;
        switch (filter)
        {''')
    patch(UI / 'BistroBuilderTableSelectionController.cs',
          '        if (IsInteractionBlocked() && selectedTable != null)',
          '        if ((editMode != null && editMode.IsEditModeActive) && selectedTable != null)')
    patch(UI / 'BistroBuilderTableSelectionController.cs',
          '        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && selectedTable != null)',
          '        if (!IsInteractionBlocked() && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && selectedTable != null)')
    patch(UI / 'BistroBuilderTableSelectionController.cs',
          '        return shell != null && shell.HasManagementScreenOpen;',
          '        return shell != null && (shell.HasManagementScreenOpen || shell.GetComponent<BistroBuilderActividadView>()?.BlocksSceneInput == true);')
    # Reuse the approved surface/font/scroll primitives, without Options-specific dialogs.
    helper = (UI / 'BistroBuilderOpcionesView.Ui.cs').read_text(encoding='utf-8-sig')
    helper = helper.replace('BistroBuilderOpcionesView', 'BistroBuilderActividadView').replace('Diálogo Opciones', 'Diálogo Actividad')
    helper = helper.replace('RequestDismiss', 'DismissModal')
    helper = helper.replace('        busyModal=false;\n', '')
    helper = helper.replace('if (modal != null) { modal.gameObject.SetActive(false);', 'if (modal != null) { sceneInputReleaseFrame=Time.frameCount+1;modal.gameObject.SetActive(false);')
    write(UI / 'BistroBuilderActividadView.Ui.cs', helper)
    for path in [UI/'BistroBuilderActividadView.cs', UI/'BistroBuilderUiShell.Actividad.cs',
                 BASE/'Assets/ApprovedPreviewQa/BistroBuilderApprovedStartupProbe.Actividad.cs',
                 BASE/'Assets/Editor/BistroBuilder/UI/BistroBuilderActivityApprovedSelfTest.cs']:
        write(path, path.read_text(encoding='utf-8-sig'))
    print('Activity adapter staged; feed/persistence authorities and scene preserved.')
