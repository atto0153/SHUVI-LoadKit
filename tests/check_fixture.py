"""Independent fixture/threshold check; not a substitute for the C# Windows replay."""
import csv
from pathlib import Path
from statistics import median
from collections import deque
F=10_000_000
base=Path(__file__).parent/'fixtures'/'field-case-01'
def read(suffix):
    with open(str(base)+suffix, newline='', encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
frames=read('-frames.csv')
gpu=read('-nvidia.csv')
assert all((r['Application'],r['ProcessID'],r['SwapChainAddress'])==('game.exe','42','0x1') for r in frames)
assert {r['pci.bus_id'] for r in gpu}=={'gpu-1'}
assert set(frames[0])=={'Application','ProcessID','SwapChainAddress','QPCTime','msBetweenPresents','msGPUActive'}
assert set(gpu[0])=={'qpc_ticks','pci.bus_id','power.draw','utilization.gpu'}
assert len(frames)==21228 and len(gpu)==273
# Mirror DropTracker's completed-window and re-baseline rules independently.
history=deque(maxlen=30); samples=[]; slow=[]; levels=[]; events=[]
origin=bucket=-1; start=end=last=0; baseline=0
def finish(status):
    if len(slow)>=2:
        events.append((start,end,status,baseline,median(slow)))
        if status=='level_change': levels.append(events[-1])
    elif len(slow)==1 and status=='recovered': history.append(slow[0])
    slow.clear()
def complete():
    global start,end,baseline
    if len(samples)<3:
        finish('insufficient_samples');history.clear();return
    value=median(samples)
    prior=baseline if slow else median(history) if len(history)>=5 else None
    if prior is not None and value>=1.5*prior:
        if not slow: start=origin+bucket*F;baseline=prior
        end=origin+(bucket+1)*F;slow.append(value)
    else:
        finish('recovered');history.append(value);return
    if len(slow)>=30:
        level=list(slow);finish('level_change');history.clear();history.extend(level)
for r in frames:
    q=int(r['QPCTime']); ms=float(r['msBetweenPresents'])
    if ms>=1000:
        finish('long_gap');history.clear();samples.clear();origin=bucket=-1;last=q;continue
    if origin<0: origin=max(0,q-max(1,round(ms*F/1000)));bucket=0
    if q<last: continue
    last=q
    b=max(0,(q-origin-1)//F)
    if b>bucket:
        complete();samples.clear()
        if b>bucket+1:finish('missing_windows');history.clear()
        bucket=b
    samples.append(ms)
if bucket>=0 and last>=origin+(bucket+1)*F:complete()
finish('capture_end')
assert levels,events
first=int(frames[0]['QPCTime'])
def window(rows,k,lo,hi):return [r for r in rows if lo<=int(r[k])<hi]
def coverage(rows,lo,hi):
    q=sorted(set(int(r['qpc_ticks']) for r in rows))
    return len(q)>=3 and q[0]-lo<=4*F and hi-q[-1]<=4*F and all(b-a<=4*F for a,b in zip(q,q[1:]))
def matches(before,after):
    p,u,a=before; pp,uu,aa=after
    return u>=80 and uu>=80 and uu>=u-10 and p>0 and pp<=.5*p and a>0 and aa>=2*a
candidates=[]
for start,end,kind,prior,slowmed in events:
    bounds=[(start-10*F,start-F),(start+2*F,min(end,start+12*F))]
    if bounds[1][1]-bounds[1][0]<6*F:continue
    values=[]
    for lo,hi in bounds:
        g=window(gpu,'qpc_ticks',lo,hi)
        f=[r for r in window(frames,'QPCTime',lo,hi) if float(r['msBetweenPresents'])<1000 and float(r['msGPUActive'])>0]
        if not coverage(g,lo,hi) or len(f)<20:break
        values.append((median(float(r['power.draw']) for r in g),median(float(r['utilization.gpu']) for r in g),median(float(r['msGPUActive']) for r in f)))
    if len(values)==2 and matches(*values):
        sec=(start-first)/F
        candidates.append((sec,kind,values))
        assert not matches((130,values[0][1],values[0][2]),(130,values[1][1],values[1][2]))
        print(f'{sec:.2f}s {kind}: before/after (W, %, ms) = {values}')
assert any(72<=sec<=76 and kind=='level_change' for sec,kind,_ in candidates),candidates
assert not matches((130,96,6),(45,40,54))
assert not matches((130,96,6),(45,100,6))
assert not matches((130,96,6),(70,100,54))
print('PASS: independent field fixture, transition and threshold checks')

# Replay the same chronological slow-event baseline substitution used by
# FindDrop + FrameDetector, comparing the old and revised absolute rules.
def stutter(ms, prior, revised):
    relative = prior is not None and ms >= 2.5 * prior and ms - prior >= 10
    absolute = ms >= 50 and (prior is None or
        (ms - prior >= 10 and (not revised or ms >= 1.5 * prior)))
    return relative or absolute

assert stutter(62, 52, False) and not stutter(62, 52, True)
assert not stutter(77.9, 52, True) and stutter(78, 52, True)
assert stutter(30, 5, True)
assert not stutter(49.9, None, True) and stutter(50, None, True)
assert not stutter(50, 45, True)
history = deque(maxlen=120)
old_count = new_count = gaps = 0
cursor = 0
for row in frames:
    q = int(row['QPCTime'])
    ms = float(row['msBetweenPresents'])
    if ms >= 1000:
        gaps += 1
        continue
    prior = median(history) if len(history) >= 20 else None
    while cursor < len(events) and q > events[cursor][1] + F:
        cursor += 1
    for start, end, kind, original, slowmed in events[cursor:]:
        if start - F > q:
            break
        if start <= q <= end or (q <= end + F and 1.5 * original <= ms <= 1.5 * slowmed):
            prior = slowmed
            break
    old_count += stutter(ms, prior, False)
    new_count += stutter(ms, prior, True)
    history.append(ms)
assert (old_count, new_count, gaps) == (1342, 330, 2)
print(f'PASS: slow-level stutter threshold; independent field counts {old_count} -> {new_count}, long gaps {gaps}')
