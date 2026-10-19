import csv, json, statistics, sys
from pathlib import Path
root=Path(sys.argv[1])
report={}
for f in sorted(root.glob('timing_*.csv')):
    rows=list(csv.DictReader(f.open(encoding='utf-8-sig')))
    result={}
    for profile in ('Baseline','Optimized','Ultra'):
        data=[r for r in rows if r['profile']==profile]
        out={'samples':len(data)}
        for key in ('frame_ms','cpu_frame_ms','gpu_ms','effect_cpu_ms','draw_calls','gc_frame_bytes','effect_gc_bytes','total_used_bytes','mono_used_bytes'):
            values=sorted(float(r[key]) for r in data if r[key]!='NA')
            out[key]=None if not values else {'median':statistics.median(values),'p95':values[min(int(len(values)*.95),len(values)-1)],'max':values[-1],'min':values[0]}
        result[profile]=out
    report[f.stem[7:]]=result
(root/'performance-summary.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('case | profile | n | frame median/P95 ms | GPU median ms | effect CPU median/P95 ms | draws | effect GC max bytes')
for case,profiles in report.items():
    for name,data in profiles.items():
        def v(k,field='median'):
            return 'NA' if data[k] is None else f'{data[k][field]:.3f}'
        print(f'{case} | {name} | {data["samples"]} | {v("frame_ms")}/{v("frame_ms","p95")} | {v("gpu_ms")} | {v("effect_cpu_ms")}/{v("effect_cpu_ms","p95")} | {v("draw_calls")} | {v("effect_gc_bytes","max")}')
if len(report)!=12 or any(d['samples']!=120 for p in report.values() for d in p.values()):
    raise SystemExit('INCOMPLETE: expected 12 cases x 3 profiles x 120 timing samples')
