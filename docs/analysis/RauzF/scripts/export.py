import json,glob,re,sys,collections,os,shutil
S,out,log=sys.argv[1],sys.argv[2],sys.argv[3]
os.makedirs(out+'/scripts',exist_ok=True)
def clean(t):
    t=re.sub(r'<(system-reminder|task-notification|side-sessions-event)>.*?</\1>','',t,flags=re.S)
    t=re.sub(r'(?i)(C:[\\/]+Users[\\/]+)[^\\/\s]+',r'\1<user>',t)
    t=re.sub(r'[\w.+-]+@[\w-]+\.(me|com|rs|org)\b','<email>',t)
    return t.strip()
md=['# Conversation: quality of the automated tests (tim4)','',
    'Exported from the Claude Code session log. Tool calls appear as one-line notes; their output is left out.','']
last=None
for line in open(log,encoding='utf-8'):
    e=json.loads(line)
    if e.get('type') not in ('user','assistant') or e.get('isMeta') or e.get('isSidechain') or e.get('isCompactSummary'): continue
    if (e.get('origin') or {}).get('kind') not in (None,'human'): continue
    c=e['message']['content']
    blocks=[{'type':'text','text':c}] if isinstance(c,str) else c
    for b in blocks:
        if b['type']=='text':
            t=clean(b['text'])
            if not t or t.startswith(('[SYSTEM NOTIFICATION','[Request interrupted')): continue
            who='User' if e['type']=='user' else 'Claude'
            if who!=last: md+=[f'## {who}','']; last=who
            md+=[t,'']
        elif b['type']=='tool_use':
            d=b['input'].get('description')
            if b['name']=='Bash' and d:
                if last!='Claude': md+=['## Claude','']; last='Claude'
                md+=[f'> Tool: {clean(d)}','']
open(out+'/conversation.md','w',encoding='utf-8',newline='\n').write('\n'.join(md))
rows=[json.loads(l) for f in sorted(glob.glob(S+'/m-*/mut-*.jsonl')) for l in open(f,encoding='utf-8')]
open(out+'/mutation-results.jsonl','w',encoding='utf-8',newline='\n').write(''.join(json.dumps(r,ensure_ascii=False)+'\n' for r in rows))
valid=[r for r in rows if r['status']!='compile-error']
killed=sum(r['status']=='killed' for r in valid)
res=['# Mutation testing results','',
 f'Planted {len(rows)} random bugs in the Domain and Application layers; {len(rows)-len(valid)} did not compile. '
 f'The tests caught **{killed} of {len(valid)} ({100*killed/len(valid):.0f}%)**; {len(valid)-killed} survived.','',
 'Not covered: Infrastructure, Api, CodeMap, Identity, Shared and the frontend. Survivors were not checked by hand, so some may be harmless or guarded elsewhere. It is a sample, not every possible bug.','',
 '| Module | Caught | Valid |','|---|---|---|']
d=collections.defaultdict(lambda:[0,0])
for r in valid: d[r['module']][0]+=r['status']=='killed'; d[r['module']][1]+=1
res+=[f'| {m} | {a} | {b} |' for m,(a,b) in d.items()]
res+=['','## Surviving bugs','']
for r in valid:
    if r['status']=='survived':
        res+=[f"### `{r['file']}:{r['line']}` ({r['kind']})",'','```csharp',f"// original\n{r['before']}\n// planted\n{r['after']}",'```','']
open(out+'/mutation-results.md','w',encoding='utf-8',newline='\n').write('\n'.join(res))
for n in ('mutate.py','cov.py','smell.py','export.py'): shutil.copy(f'{S}/{n}',f'{out}/scripts/{n}')
open(out+'/scripts/README.md','w',encoding='utf-8',newline='\n').write('''# Analysis scripts

Run the first three on a copy of the repository, never on the working tree.

- `mutate.py <backend-copy> <exploration|payment|games>`: plants bugs one at a time and runs the module's tests. Needs local PostgreSQL; writes `mut-<group>.jsonl` next to the copy.
- `cov.py <results-dir>`: merges Cobertura reports and leaves out test files.
- `smell.py`: run from the copy's root; looks for weak patterns in tests.
- `export.py <scratch-dir> <output-dir> <session-log>`: produced these documents.
''')
print(killed,len(valid))
