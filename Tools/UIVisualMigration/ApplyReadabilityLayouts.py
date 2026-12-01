from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
P = ROOT / 'Integration/ApprovedEditorV2/UnityProject/Assets/Scripts/Presentation'

def edit(path, old, new):
    text = path.read_text(encoding='utf-8-sig')
    if old not in text:
        if new in text:
            return
        raise RuntimeError(f'Missing anchor in {path}: {old[:90]}')
    path.write_text(text.replace(old, new), encoding='utf-8')

f = P / 'Finance/BistroBuilderEconomiaView.cs'
edit(f, '1000,83,12,Cream', '1000,68,12,Cream')
edit(f, 'Button(work,"Ver obligaciones","Obligaciones y liquidez",749,96,250,34,ShowLiquidity,ButtonStyle.Paper);', '')
edit(f, 'var sheet=Tray(work,"Movimientos de caja",0,141,1000,rows.Count==0?285:130+rows.Count*62+66);',
     'var sheet=Tray(work,"Movimientos de caja",0,80,1000,376);\n        Button((RectTransform)sheet.parent,"Ver obligaciones","Obligaciones y liquidez",749,6,237,31,ShowLiquidity,ButtonStyle.Dark,textSize:17);')
edit(f, 'if(rows.Count==0)Paragraph(sheet,"Sin movimientos",',
     'float listTop=cashDay>0?88:58;var list=Scroll(sheet,"Lista de movimientos",3,listTop,992,283-listTop,Math.Max(283-listTop,rows.Count*62));\n        if(rows.Count==0)Paragraph(list,"Sin movimientos",')
edit(f, '25,95,950,58,21,Ink);', '25,15,950,58,21,Ink);')
edit(f, 'float y=88+i*62;var r=Button(sheet,"Movimiento ', 'float y=i*62;var r=Button(list,"Movimiento ')
edit(f, 'float end=rows.Count==0?162:88+rows.Count*62;', 'float end=282;')

# Each explicit list page fits its viewport; there is one navigation control.
f = P / 'Inventory/BistroBuilderInventarioView.cs'
t = f.read_text(encoding='utf-8-sig')
t = t.replace('receipts.IndexOf(receipt)/60', 'receipts.IndexOf(receipt)/3')
for capacity in (3,4,3):
    anchor = 'page=Mathf.Clamp(page,0,Math.Max(0,(rows.Count-1)/60));var visible=rows.Skip(page*60).Take(60)'
    replacement = f'page=Mathf.Clamp(page,0,Math.Max(0,(rows.Count-1)/{capacity}));var visible=rows.Skip(page*{capacity}).Take({capacity})'
    t = t.replace(anchor,replacement,1)
t=t.replace('Pager(sheet,rows.Count,60,287','Pager(sheet,rows.Count,3,287').replace('Pager(sheet,rows.Count,60,359,990','Pager(sheet,rows.Count,4,359,990').replace('Pager(sheet,rows.Count,60,359,607','Pager(sheet,rows.Count,3,359,607')
f.write_text(t,encoding='utf-8')
f=P/'Suppliers/BistroBuilderProveedoresView.cs'
t=f.read_text(encoding='utf-8-sig')
for key in ('catalogPage','orderPage'):
    # Restrict changes to page arithmetic, never time, quantities or prices.
    t=t.replace(f'{key}*60',f'{key}*3').replace(f'({key}-1)*60',f'({key}-1)*3').replace(f'({key}+1)*60',f'({key}+1)*3')
t=t.replace('SupplierOfferId==offerId)/60','SupplierOfferId==offerId)/3').replace('purchaseOrderId==orderId)/60','purchaseOrderId==orderId)/3').replace('.Take(60)', '.Take(3)')
f.write_text(t,encoding='utf-8')

# Legacy sliced surfaces retain their logical corner radius at eight times
# the texture resolution. Main management surfaces use analytic AA geometry.
f=P/'UI/BistroBuilderSurface.cs'
edit(f,'const int size=32;', 'const int size=256;')
edit(f,'Mathf.Max(8.5f-x,0,x-22.5f),dy=Mathf.Max(8.5f-y,0,y-22.5f)', 'Mathf.Max(68f-x,0,x-180f),dy=Mathf.Max(68f-y,0,y-180f)')
edit(f,'Mathf.Clamp01(8.5f-Mathf.Sqrt(dx*dx+dy*dy))','Mathf.Clamp01((68f-Mathf.Sqrt(dx*dx+dy*dy))/8f)')
edit(f,'),100,0,SpriteMeshType.FullRect,new Vector4(10,10,10,10))','),800,0,SpriteMeshType.FullRect,new Vector4(80,80,80,80))')

# QA must reveal a control through the same public page navigation used by
# keyboard focus before testing its EventSystem raycast.
f=ROOT/'Tools/UIVisualMigration/ApprovedBase/StartupProbe.cs.txt'
edit(f,'bool Click(Selectable button,out string error)\n    {','bool Click(Selectable button,out string error)\n    {\n        if(button!=null){BistroBuilderPagedViewport.Reveal(button.transform);Canvas.ForceUpdateCanvases();}')
f=ROOT/'Tools/UIVisualMigration/ApprovedBase/MenuPressure.cs.txt'
edit(f,'Math.Min(60,expected.Count)', 'Math.Min(3,expected.Count)')
for relative in ('Tools/UIVisualMigration/BuildApprovedPreview.ps1','Tools/UIVisualMigration/ApprovedBase/ApprovedBuild.cs.txt'):
    f=ROOT/relative;t=f.read_text(encoding='utf-8-sig').replace('BistroBuilder_GestionCompleta_20261113','BistroBuilder_UI_Legible_20261113').replace('BistroBuilderGestionCompletaPreview','BistroBuilderUiLegiblePreview').replace('0.26.0-gestion.20261113','0.27.0-ui.20261113').replace('2026-11-13/Management','2026-11-13/Readability')
    f.write_text(t,encoding='utf-8')
print('Readability layouts applied to approved project only.')
