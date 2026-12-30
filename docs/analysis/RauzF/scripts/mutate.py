import os,re,sys,glob,random,subprocess,json,time
root=sys.argv[1]; group=sys.argv[2]
PLAN={'exploration':{'Exploration':32},'payment':{'Payment':32},
      'games':{'Games':32,'Social':5,'Jobs':6,'Notifications':5,'Positions':2,'Mail':2}}[group]
OPS=[('boundary',r' >= ',' > '),('boundary',r' <= ',' < '),('boundary',r' > ',' >= '),('boundary',r' < ',' <= '),
     ('equality',r' == ',' != '),('equality',r' != ',' == '),('logic',r' && ',' || '),('logic',r' \|\| ',' && '),
     ('arithmetic',r' \+ ',' - '),('arithmetic',r' - ',' + ')]
def candidates(mod):
    out=[]
    for layer in ('Domain','Application'):
        for f in sorted(glob.glob(f'{root}/Modules/{mod}/{mod}.{layer}/**/*.cs',recursive=True)):
            p=f.replace('\\','/')
            if '/obj/' in p or '/bin/' in p: continue
            for i,l in enumerate(open(f,encoding='utf-8-sig').read().split('\n')):
                s=l.strip()
                if s.startswith(('//','using ','[')) or '"' in s and 'throw' not in s: continue
                if re.match(r'throw new .*\);\s*$',s):
                    out.append((p,i,'remove-guard',None,None)); continue
                if '"' in s: continue
                for kind,pat,rep in OPS:
                    for m in re.finditer(pat,l):
                        out.append((p,i,kind,m.start(),(m.end(),rep)))
    return out
results=f'{root}/../mut-{group}.jsonl'
rng=random.Random(20261230)
for mod,n in PLAN.items():
    c=candidates(mod); pick=rng.sample(c,min(n,len(c)))
    proj=f'{root}/Modules/{mod}/{mod}.Tests'
    for p,i,kind,start,rest in pick:
        orig=open(p,'rb').read()
        lines=orig.decode('utf-8-sig').split('\n'); before=lines[i]
        if kind=='remove-guard':
            lines[i]=re.sub(r'throw new .*\);','{ }',before)
        else:
            end,rep=rest; lines[i]=before[:start]+rep+before[end:]
        t=time.time()
        try:
            open(p,'wb').write('\n'.join(lines).encode('utf-8'))
            os.utime(p)
            b=subprocess.run(['dotnet','build',proj,'-c','Release','--no-restore','-v','q'],capture_output=True,text=True,errors='replace',timeout=600)
            if b.returncode: status='compile-error'; info=''
            else:
                r=subprocess.run(['dotnet','test',proj,'-c','Release','--no-build','--blame-hang-timeout','3m','--blame-hang-dump-type','none'],capture_output=True,text=True,errors='replace',timeout=600)
                status='survived' if r.returncode==0 else 'killed'
                info=' | '.join(x.strip() for x in r.stdout.split('\n') if 'Failed!' in x or 'Passed!' in x)[:200]
        finally:
            open(p,'wb').write(orig); os.utime(p)
        rec=dict(module=mod,file=p.split('/Modules/')[1],line=i+1,kind=kind,before=before.strip(),after=lines[i].strip(),status=status,info=info,sec=round(time.time()-t),total_candidates=len(c))
        open(results,'a',encoding='utf-8').write(json.dumps(rec)+'\n')
print('done',group)
