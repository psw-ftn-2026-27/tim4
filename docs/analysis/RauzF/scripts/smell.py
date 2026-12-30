import re,glob,collections
tests=[]
for f in glob.glob('backend/**/*Tests.cs',recursive=True):
    if '/obj/' in f.replace('\\','/'): continue
    s=open(f,encoding='utf-8-sig').read()
    for m in re.finditer(r'\[(?:Fact|Theory)[^\]]*\](?:\s*\[[^\n]*\])*\s*public (?:async )?[\w<>]+ (\w+)\([^)]*\)\s*\{(.*?)\n    \}',s,re.S):
        tests.append((f.replace('\\','/'),m.group(1),m.group(2)))
print('tests parsed',len(tests))
A=r'Should\(\)|Assert\.|\.Check\(|Assert\w*\('
def rep(t,l,n=8):
    print(f'-- {t}: {len(l)}')
    for f,name,_ in l[:n]: print('   ',f.split('/')[-1],name)
rep('no assertion',[t for t in tests if not re.search(A,t[2])])
integ=[t for t in tests if '/Integration/' in t[0]]
unit=[t for t in tests if '/Unit/' in t[0]]
print('unit',len(unit),'integration',len(integ))
http=r'\.(Get|Post|Put|Delete|Patch)\w*Async\('
rep('integ: only status asserted, success code',[t for t in integ if re.search(r'StatusCode\.Should\(\)\.Be\(HttpStatusCode\.(OK|Created|NoContent)',t[2]) and len(re.findall(r'Should\(\)',t[2]))==1])
rep('integ: >1 http call',[t for t in integ if len(re.findall(r'(client|Client\w*\(.*?\))\s*\.\s*(Get|Post|Put|Delete|Patch)\w*Async',t[2]))>1])
rep('uses DateTime now',[t for t in tests if re.search(r'DateTime(Offset)?\.(Utc)?Now|DateOnly\.FromDateTime',t[2])])
rep('delay/sleep',[t for t in tests if re.search(r'Task\.Delay|Thread\.Sleep',t[2])])
rep('if/foreach in body',[t for t in tests if re.search(r'^\s*(if|for|foreach|while) ?\(',t[2],re.M)])
rep('OnlyContain/AllSatisfy without NotBeEmpty',[t for t in tests if re.search(r'OnlyContain|AllSatisfy|NotContain\(\w+ =>',t[2]) and not re.search(r'NotBeEmpty|HaveCount|Contain\(\w+ => |\.Contain\(',t[2])],30)
rep('exception message assert',[t for t in tests if 'WithMessage' in t[2]])
rep('camelCase/long names check: >100 chars',[t for t in tests if len(t[1])>100],3)
n=[len(re.findall(r'Should\(\)|Assert\.',t[2])) for t in tests]
print('assertions/test',sum(n)/len(n), 'max',max(n))
