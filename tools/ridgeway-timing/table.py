import json,glob,os,sys
rows={}
for f in sorted(glob.glob(sys.argv[1]+'/*.json')):
    kind,num,v=os.path.basename(f)[:-5].split('-',2)
    try: d=json.load(open(f))
    except Exception: print('unreadable',f); continue
    if kind=='off':
        m=d['measurements']; g=m['gpuStages'] or {}
        r=[m['medianMs'],m['p95Ms'],m['simulationMs']+m['sceneMs'],m['submissionMs'],sum(g.values()),g.get('shadow',0),g.get('depth',0),g.get('opaque',0),(m['gpuOverlaps'] or {}).get('opaque',0)]
    else:
        p=d['pacing']; h=p['phaseMs']
        r=[p['frameMs']['median'],p['frameMs']['p95'],p['frameMs']['p99'],p['gpuMs'] or 0,h['acquire'],h['queueWait'],h['present'],sum(h[k] for k in('simulation','scene','prepare','upload','record','submit')),p['presented']]
    rows.setdefault((kind,v),[]).append(r)
for kind,head in (('off','p50 p95 sim+scene submit gpu shadow depth opaque opaqueOverlap'),('win','p50 p95 p99 gpu acquire queueWait present cpuWork presented')):
    print(kind,'|',head,'(one group per run)')
    for (k,v),rs in rows.items():
        if k==kind: print(v or '-',' | '.join(' '.join(f'{x:.2f}' for x in r) for r in rs))
