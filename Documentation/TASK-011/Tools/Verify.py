"""Run from repository root with the isolated Unity project path as argument."""
from pathlib import Path
from hashlib import sha256
import re,sys,xml.etree.ElementTree as et
from PIL import Image
repo=Path.cwd()
tmp=Path(sys.argv[1])
assets=Path('Assets/DormFire')
docs=Path('Documentation/TASK-011')
win=Path('Builds/Windows/TASK-011')
building=assets/'Building'
parts=[building,assets/'Building.meta',*building.rglob('*'),*(assets/'Scenes').glob('DormBuilding_Graybox.unity*')]
def digest(p):
 return sha256(p.read_bytes()).hexdigest()
seen={}
for p in Path('Assets').rglob('*.meta'):
 match=re.search(rb'^guid: (\w+)',p.read_bytes(),re.M)
 if match:seen.setdefault(match[1],[]).append(p)
for p in parts:
 if p.suffix=='.meta':
  assert len(seen[re.search(rb'^guid: (\w+)',p.read_bytes(),re.M)[1]])==1,p
 else:assert Path(str(p)+'.meta').exists(),p
 if p.is_file():assert digest(p)==digest(tmp/p),p
for p in [assets/'Scenes/DormRoom_Graybox.unity',*sum([list((assets/sub).rglob('*')) for sub in ['Desktop','VR','Graybox']],[])]:
 if p.is_file():assert digest(p)==digest(tmp/p),p
for p in (docs/'Views').glob('*.jpg'):
 assert digest(p)==digest(tmp/'Views'/p.name)
 with Image.open(p) as im:
  assert im.size==(1440,810)
  im.verify()
for p in (docs/'Plans').glob('*.svg'):et.parse(p)
def compare(folder):
 return {p.relative_to(folder):digest(p) for p in folder.rglob('*') if p.is_file()}
assert compare(tmp/'WinQA')==compare(win)
records=docs/'Records'
records.mkdir(exist_ok=True)
for name in ['rebuild','desktop','wina','winb','winc','vrpost','hands','vrfinal','profile','repeat','final']:
 log=tmp/(name+'.log')
 if not log.exists():continue
 result=[s for s in log.read_text(encoding='utf8',errors='replace').splitlines() if s.startswith(('CAMPUS ','VIEW ','ROUTE ','Ran out of Graphics Ring','Call to StopSubsystems','Shader warning in'))]
 (records/(name+'.txt')).write_text('\n'.join(result)+'\n',encoding='utf8')
paths=[p for p in parts if p.is_file()]+[p for p in docs.rglob('*') if p.is_file()]+[Path('Documentation')/(s+'.md') for s in ('TASKS','HANDOFF','CHANGELOG','ASSET_LIST','TEST_REPORT')]
paths.append(docs/'Files.txt')
(docs/'Files.txt').write_text('\n'.join(sorted(set(p.as_posix() for p in paths)))+'\n\nLocal Win64 development output (directory and all dependencies)\n'+win.as_posix()+'/\n',encoding='utf8')
print('Matched Unity files',sum(p.is_file() for p in parts),'including metadata. Build and screenshots matched.')
print('Scene',digest(assets/'Scenes/DormBuilding_Graybox.unity'))
print('Original room',digest(assets/'Scenes/DormRoom_Graybox.unity'))
(docs/'Files.txt').touch()
for p in docs.glob('*.md'):
 for target in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf8')):
  assert (docs/target).exists(),target
