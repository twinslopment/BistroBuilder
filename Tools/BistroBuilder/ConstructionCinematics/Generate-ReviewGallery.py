"""Offline review of native Unity evidence, never a replacement game implementation."""
from pathlib import Path
import html, json, sys
root=Path(sys.argv[1])
manifest=json.loads((root/'manifest.json').read_text(encoding='utf-8'))
names={'A':'Trazo de luz','C':'Ensamblaje flotante','E':'Pliegue arquitectónico','I':'Estratos en ascenso','K':'Ola de cremallera','T':'Molde evanescente'}
cards=[]
for case in manifest['cases']:
    label=case['case'];code,kind=label.split('_');title=f'{code} · {names[code]} — '+('Muro' if kind=='muro' else 'Habitación')
    for suffix in ('normal','lento'):
        assert (root/'videos'/f'{label}_{suffix}.mp4').is_file(), (label,suffix)
    cards.append(f'''<article data-code="{code}"><h2>{html.escape(title)}</h2>
<video controls preload="none" poster="{label}_2_transformar.png" src="videos/{label}_normal.mp4"></video>
<div class="actions"><button data-case="{label}" data-speed="normal" aria-pressed="true">Velocidad normal</button><button data-case="{label}" data-speed="lento" aria-pressed="false">Cámara lenta</button><a href="{label}_2_transformar_4K.png" target="_blank">Inspección 4K</a></div>
<p>Implementado · comprobaciones técnicas PASS · aprobación visual pendiente.</p></article>''')
page='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Bistro Builder · revisión de construcción</title>
<style>*{box-sizing:border-box}body{margin:0;background:#efe7d9;color:#382b20;font:16px system-ui,sans-serif}header,main{max-width:1500px;margin:auto;padding:28px}h1{font:38px Georgia,serif;margin:0 0 12px}header p{max-width:1000px;line-height:1.6}nav,.actions{display:flex;gap:8px;flex-wrap:wrap}button,a{border:1px solid #a27e4e;border-radius:5px;background:#fff9ee;color:#4c3824;padding:9px 14px;font:inherit;cursor:pointer;text-decoration:none}button[aria-pressed=true]{background:#795b35;color:#fff}main{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,560px),1fr));gap:24px;padding-top:0}article{background:#fffaf0;border:1px solid #ba9c72;padding:16px;border-radius:9px;box-shadow:0 4px 18px #533f1914}h2{font:25px Georgia,serif;margin:0 0 14px}video{width:100%;aspect-ratio:16/9;background:#28251e;display:block;margin-bottom:14px}article p{font-size:13px;color:#746650}.actions{align-items:center}.actions>*{font-size:14px}article[hidden]{display:none}</style>
<header><h1>Construcción · seis efectos para revisar</h1><p>Doce secuencias renderizadas en el ejecutable de Unity, desde el trazado hasta la geometría definitiva. Las animaciones se capturan por fotogramas y se reproducen a 30 FPS; estos vídeos permiten inspeccionar el movimiento, y no representan una medición del rendimiento en tiempo real.</p><p><strong>Pendiente de revisión visual del creador.</strong> Los registros técnicos y las mediciones se conservan junto a los vídeos. Esta página muestra grabaciones; el editor se prueba con el ejecutable Windows, mediante <code>ABRIR_EDITOR_V2_ACTUAL.cmd</code> en la carpeta del proyecto.</p><nav>'''
page+=''.join(f'<button data-filter="{code}" aria-pressed="{str(code=="Todos").lower()}">{code}</button>' for code in ['Todos',*names])
page+='</nav></header><main>'+''.join(cards)+'''</main><script>
document.querySelectorAll('[data-filter]').forEach(b=>b.onclick=()=>{document.querySelectorAll('[data-filter]').forEach(x=>x.setAttribute('aria-pressed',x===b));document.querySelectorAll('article').forEach(a=>{a.hidden=b.dataset.filter!=='Todos'&&a.dataset.code!==b.dataset.filter;if(a.hidden)a.querySelector('video').pause()})});
document.querySelectorAll('[data-speed]').forEach(b=>b.onclick=()=>{const a=b.closest('article'),v=a.querySelector('video');v.pause();v.src='videos/'+b.dataset.case+'_'+b.dataset.speed+'.mp4';a.querySelectorAll('[data-speed]').forEach(x=>x.setAttribute('aria-pressed',x===b));v.load()});
document.querySelectorAll('video').forEach(v=>v.onplay=()=>document.querySelectorAll('video').forEach(x=>{if(x!==v)x.pause()}));</script></html>'''
(root/'REVISAR_EFECTOS.html').write_text(page,encoding='utf-8')
print(root/'REVISAR_EFECTOS.html')
