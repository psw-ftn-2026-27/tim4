import glob,re,sys,collections
import xml.etree.ElementTree as ET
lines={}; br={}
INCLUDE=False
for f in glob.glob(sys.argv[1]+'/*/coverage.cobertura.xml'):
    r=ET.parse(f).getroot()
    srcs=[s.text or '' for s in r.iter('source')]
    for c in r.iter('class'):
        fn=c.get('filename').replace('\\','/')
        if not re.match(r'[A-Za-z]:',fn): fn=srcs[0].replace('\\','/')+fn
        fn=fn.split('/backend/')[-1]
        if re.search(r'Tests/',fn) and not INCLUDE: continue
        for l in c.iter('line'):
            k=(fn,int(l.get('number')))
            lines[k]=max(lines.get(k,0),int(l.get('hits')))
            cc=l.get('condition-coverage')
            if cc:
                a,b=map(int,re.search(r'\((\d+)/(\d+)\)',cc).groups())
                br[k]=(max(a,br.get(k,(0,0))[0]),b)
def agg(key):
    d=collections.defaultdict(lambda:[0,0,0,0])
    for (fn,n),h in lines.items():
        k=key(fn)
        d[k][0]+=h>0; d[k][1]+=1
        if (fn,n) in br: d[k][2]+=br[(fn,n)][0]; d[k][3]+=br[(fn,n)][1]
    return d
def show(t,d):
    print('==',t)
    for k,(a,b,c,e) in sorted(d.items()):
        print(f'{k:42} line {100*a/b:5.1f}% ({a}/{b})  branch {100*c/e if e else 100:5.1f}% ({c}/{e})')
mod=lambda f: f.split('/')[1] if f.startswith(('Modules','Shared')) else f.split('/')[0]
def layer(f):
    m=re.search(r'\.(Domain|Application|Api|Infrastructure|Contracts)/',f); return m.group(1) if m else 'other'
show('total',agg(lambda f:'all')); show('module',agg(mod)); show('layer',agg(layer))
d=agg(lambda f:f)
print('== worst files (>=10 missed lines)')
for k,(a,b,c,e) in sorted(d.items(),key=lambda x:x[1][0]-x[1][1])[:30]:
    print(f'{b-a:4} missed of {b:4}  br {c}/{e}  {k}')
