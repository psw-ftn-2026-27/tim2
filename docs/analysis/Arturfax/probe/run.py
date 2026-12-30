import json,subprocess,os,re,time,queue,threading,sys
from concurrent.futures import ThreadPoolExecutor
M=[tuple(x) for x in json.load(open('mut.json'))]
W=4; ids=queue.Queue(); [ids.put(i) for i in range(1,W+1)]
def test(n,stage):
    w=ids.get()
    try:
        env=dict(os.environ,MUT=str(n),EXPLORER_TEST_DATABASE=f'Host=localhost;Port=5432;Database=mut-{w};Username=postgres;Password={os.environ["PGPASSWORD"]}')
        t=time.time()
        r=subprocess.run(['dotnet','test','Modules/Payment/Payment.Tests','--no-build','--nologo','--filter','FullyQualifiedName~.'+stage+'.','--','xUnit.StopOnFail=true'],cwd='repo/backend',env=env,capture_output=True,text=True,encoding='utf8',errors='replace',timeout=400)
        o=r.stdout+r.stderr
        f=sorted(set(re.findall(r'^\s+Failed (?:Payment\.Tests\.)?(\S+)',o,re.M)))
        ok=bool(re.search(r'Passed!',o)) and r.returncode==0
        if not ok and not f: open(f'err-{n}-{stage}.txt','w',encoding='utf8').write(o)
        return n,ok,f,round(time.time()-t)
    finally: ids.put(w)
res={}
def stage(ns,s):
    with ThreadPoolExecutor(W) as ex:
        for n,ok,f,t in ex.map(lambda n:test(n,s),ns):
            res.setdefault(n,{})[s]=dict(survived=ok,failed=f,t=t); json.dump(res,open('res.json','w'))
            print(s,n,'PREZIVELA' if ok else 'uhvacena',f[:2],t,flush=True)
allids=[0]+[m[0] for m in M]
stage(allids,'Unit')
rest=[n for n in allids if res[n]['Unit']['survived']]
print('dalje',rest,flush=True)
stage(rest,'Integration'); print('KRAJ',flush=True)
