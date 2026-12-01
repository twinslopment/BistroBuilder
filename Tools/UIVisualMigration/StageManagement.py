"""Install the approved 03–05 native views without touching scene/domain data."""
from pathlib import Path
import hashlib
from StageCartaV4 import BASE, read, write, MANAGEMENT_CLOSE_GATE

def replace(text,before,after):
    if after in text:return text
    assert before in text, before[:160]
    return text.replace(before,after,1)

def apply():
    path=BASE/'Assets/Scripts/Presentation/Inventory/BistroBuilderInventoryWarehouseRuntimeView.cs'
    s=read(path)
    s=replace(s,'    public bool IsOpen => modalRoot != null && modalRoot.gameObject.activeSelf;',
        '    private BistroBuilderInventarioView approvedView;\n    public bool IsOpen => approvedView != null && approvedView.IsOpen;')
    s=replace(s,'    public string SelectedIngredientId => selectedIngredientId;',
        '    public string SelectedIngredientId => approvedView != null ? approvedView.SelectedIngredientId : selectedIngredientId;')
    s=replace(s,'    public BistroBuilderInventoryWarehouseSection CurrentSection =>\n        currentSection;',
        '    public BistroBuilderInventoryWarehouseSection CurrentSection => approvedView != null ? (BistroBuilderInventoryWarehouseSection)approvedView.Section : currentSection;')
    s=replace(s,'        CloseMinimumEditor();\n        SetVisible(true);\n        ApplyInputGate();\n        return Refresh("Inventario actualizado.", out error);',
        '''        SetVisible(false);
        if (approvedView == null) {
            var canvas=GetComponentInParent<Canvas>(true).rootCanvas;
            var root=new GameObject("Inventario aprobado",typeof(RectTransform));root.transform.SetParent(canvas.transform,false);
            approvedView=root.AddComponent<BistroBuilderInventarioView>();approvedView.Configure(warehouseService,()=>SetVisible(false));
        }
        approvedView.Open();return true;''')
    s=replace(s,'    public void Close()\n    {','    public void Close()\n    {\n        if(approvedView!=null){approvedView.TryCloseForNavigation();return;}')
    s=replace(s,'    private void OnDisable()\n    {','    private void OnDisable()\n    {\n        if(approvedView!=null)approvedView.Close();')
    # Public legacy test/selection APIs must address the visible view too.
    for name,params,code in [
      ('TrySelectIngredientForTest','string ingredientId,\n        out string error','return approvedView.SelectIngredient(ingredientId,out error);'),
      ('TrySetFilterForTest','BistroBuilderInventoryWarehouseFilter filter,\n        out string error','error="";approvedView.SetFilter((int)filter);return true;'),
      ('TrySetSortForTest','BistroBuilderInventoryWarehouseSort sort,\n        out string error','error="";approvedView.SetSort((int)sort);return true;'),
      ('TrySetSectionForTest','BistroBuilderInventoryWarehouseSection section,\n        out string error','error="";approvedView.SetSection((int)section);return true;')]:
        before=f'    public bool {name}(\n        {params}\n    )\n    {{'
        s=replace(s,before,before+'\n        if(approvedView!=null){'+code+'}')
    # Legacy refresh is no longer a second presenter.
    anchor='    private void HandleDataChanged()\n    {'
    s=replace(s,anchor,anchor+'\n        if(approvedView!=null){approvedView.Invalidate();return;}')
    write(path,s)

    path=BASE/'Assets/Scripts/Presentation/Suppliers/BistroBuilderSupplierPlayerRuntimeView.cs';s=read(path)
    s=replace(s,'    public bool IsOpen => modalRoot != null && modalRoot.gameObject.activeSelf;',
        '    private BistroBuilderProveedoresView approvedView;\n    public bool IsOpen => approvedView != null && approvedView.IsOpen;')
    for prop,typ,fallback,expr in [('CurrentSection','BistroBuilderSupplierPlayerSection','currentSection','(BistroBuilderSupplierPlayerSection)approvedView.Section'),('SelectedSupplierId','string','selectedSupplierId','approvedView.SelectedSupplierId'),('SelectedOrderId','string','selectedOrderId','approvedView.SelectedOrderId')]:
        s=replace(s,f'    public {typ} {prop} => {fallback};',f'    public {typ} {prop} => approvedView != null ? {expr} : {fallback};')
    s=replace(s,'        EnsureDefaultSelection();\n        SetVisible(true);\n        ApplyInputGate();\n        Refresh(true);\n        return true;',
        '''        SetVisible(false);
        if(approvedView==null){
            var canvas=GetComponentInParent<Canvas>(true).rootCanvas;
            var root=new GameObject("Proveedores aprobado",typeof(RectTransform));root.transform.SetParent(canvas.transform,false);
            approvedView=root.AddComponent<BistroBuilderProveedoresView>();approvedView.Configure(()=>SetVisible(false));
        }
        approvedView.Open();return true;''')
    s=replace(s,'    public void Close()\n    {','    public void Close()\n    {\n        if(approvedView!=null){approvedView.TryCloseForNavigation();return;}')
    s=replace(s,'    private void OnDisable()\n    {','    private void OnDisable()\n    {\n        if(approvedView!=null)approvedView.Close();')
    s=replace(s,'    private void Update()\n    {','    private void Update()\n    {\n        if(approvedView!=null)return;')
    s=replace(s,'    private void SelectSection(BistroBuilderSupplierPlayerSection section)\n    {','    private void SelectSection(BistroBuilderSupplierPlayerSection section)\n    {\n        if(approvedView!=null){approvedView.SetSection((int)section);return;}')
    write(path,s)

    path=BASE/'Assets/Scripts/Presentation/Reservations/BistroBuilderReservationPlayerScreen.cs';s=read(path)
    s=replace(s,'    public bool IsVisible => panelRoot != null && panelRoot.activeSelf;',
        '    private BistroBuilderReservasView approvedView;\n    public bool IsVisible => approvedView != null && approvedView.IsOpen;')
    s=replace(s,'    public int SelectedDayIndex => selectedDayIndex;','    public int SelectedDayIndex => approvedView != null ? approvedView.SelectedDayIndex : selectedDayIndex;')
    s=replace(s,'    public string SelectedReservationId => selectedReservationId;','    public string SelectedReservationId => approvedView != null ? approvedView.SelectedReservationId : selectedReservationId;')
    s=replace(s,'        selectedDayIndex = facade.CurrentDayIndex;\n        BistroBuilderManagementSafeArea.Install(panelRoot.transform as RectTransform);\n        panelRoot.SetActive(true);\n        BeginNewReservation();\n        Refresh();',
        '''        panelRoot.SetActive(false);
        if(approvedView==null){
            var canvas=panelRoot.GetComponentInParent<Canvas>(true).rootCanvas;
            var root=new GameObject("Reservas aprobado",typeof(RectTransform));root.transform.SetParent(canvas.transform,false);
            approvedView=root.AddComponent<BistroBuilderReservasView>();approvedView.Configure(facade,()=>panelRoot.SetActive(false));
        }
        approvedView.Open();''')
    for name,code in [('Hide','if(approvedView!=null){approvedView.TryCloseForNavigation();return;}'),('BeginNewReservation','if(approvedView!=null){approvedView.BeginNew();return;}'),('Refresh','if(approvedView!=null){approvedView.Invalidate();return;}')]:
        anchor=f'    public void {name}()\n    {{';s=replace(s,anchor,anchor+'\n        '+code)
    s=replace(s,'    private void OnDisable()\n    {','    private void OnDisable()\n    {\n        if(approvedView!=null)approvedView.Close();')
    anchor='    public bool TrySelectReservation(string reservationId, out string error)\n    {'
    s=replace(s,anchor,anchor+'\n        if(approvedView!=null)return approvedView.SelectReservation(reservationId,out error);')
    write(path,s)
    # Presentation must reflect the existing transition authority (Arrived
    # cannot be cancelled); no rule in ReservationEngine is changed.
    path=BASE/'Assets/Scripts/Presentation/Reservations/BistroBuilderReservationPlayerModels.cs';s=read(path)
    s=replace(s,'        !IsTerminal && status != BistroBuilderReservationStatus.Seated;',
        '        BistroBuilderReservationEngine.CanTransition(status, BistroBuilderReservationStatus.Cancelled);')
    write(path,s)
    path=BASE/'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.cs';s=read(path)
    anchor='    private bool TryCloseManagementScreensBeforeOpening(string nextLabel)\n    {\n'
    if MANAGEMENT_CLOSE_GATE not in s:assert anchor in s;s=s.replace(anchor,anchor+MANAGEMENT_CLOSE_GATE,1)
    write(path,s)
    path=BASE/'Assets/Scripts/Presentation/UI/BistroBuilderUiShell.ModeSelector.cs';s=read(path)
    s=s.replace('        CloseSimpleManagementScreens();','        if (!TryCloseManagementScreensBeforeOpening("Modo")) return;')
    write(path,s)
    for p in (BASE/'Assets').rglob('BistroBuilder*View*.cs'):
        if 'ManagementView' in p.name or any(x in p.name for x in ['InventarioView','ProveedoresView','ReservasView']):write(p,read(p))
    print('Approved 03–05 native routes installed; canonical scene and domain authorities preserved.')

if __name__=='__main__':apply()
