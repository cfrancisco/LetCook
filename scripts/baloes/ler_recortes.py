import re,sys,json
meta=open(sys.argv[1],encoding='utf-8').read()
# internalID table
ids={}
for m in re.finditer(r"- first:\n\s+213: (-?\d+)\n\s+second: (.*)\n",meta):
    ids[m.group(2).strip()]=int(m.group(1))
sprites=[]
for m in re.finditer(r"- serializedVersion: 2\n\s+name: (.*)\n\s+rect:\n\s+serializedVersion: 2\n\s+x: ([\d.]+)\n\s+y: ([\d.]+)\n\s+width: ([\d.]+)\n\s+height: ([\d.]+)",meta):
    n=m.group(1).strip()
    sprites.append(dict(name=n,x=float(m.group(2)),y=float(m.group(3)),w=float(m.group(4)),h=float(m.group(5)),fid=ids.get(n)))
json.dump(sprites,open(sys.argv[2],'w'),ensure_ascii=False,indent=0)
print(len(sprites), len(ids))
