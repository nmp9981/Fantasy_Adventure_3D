# 남부 초원 사냥터 12곳을 만들고 마을 5곳의 몬스터를 비운다. 실행: python -I Design/gen_south.py
import json, os, random, csv

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
MAPS = os.path.join(ROOT, 'Assets', 'Resources', 'Maps')

def load(i): return json.load(open(os.path.join(MAPS, i + '.json'), encoding='utf-8-sig'))
def save(i, d):
    with open(os.path.join(MAPS, i + '.json'), 'w', encoding='utf-8', newline='\r\n') as f:
        json.dump(d, f, ensure_ascii=False, indent=1)

# id, 이름, 바닥 모양, 몬스터(종류, 마리 수)
FIELDS = [
    ('s01', '갈매기 언덕길', 'coast',  [('snail', 10)]),
    ('s02', '조개껍질 해안', 'coast',  [('snail', 6), ('blue_snail', 6)]),
    ('s03', '바람개비 들판', 'meadow', [('blue_snail', 6), ('spore', 6)]),
    ('s04', '새싹 오솔길',   'meadow', [('spore', 6), ('red_snail', 6)]),
    ('s05', '붉은 흙 언덕',  'red',    [('red_snail', 6), ('stump', 5)]),
    ('s06', '통나무 쉼터길', 'wood',   [('stump', 6), ('slime', 6)]),
    ('s07', '돼지 방목장',   'farm',   [('pig', 12)]),
    ('s08', '헤네시스 서쪽 들판', 'meadow', [('slime', 4), ('pig', 4), ('orange_mushroom', 8)]),
    ('s09', '풍차 뒷밭',     'meadow', [('blue_snail', 7), ('spore', 7)]),
    ('s10', '버려진 과수원', 'wood',   [('stump', 12)]),
    ('s11', '리본 농장',     'farm',   [('ribbon_pig', 11)]),
    ('s12', '리본 농장 깊은 곳', 'farm', [('ribbon_pig', 14)]),
]
NAMES = {i: n for i, n, _, _ in FIELDS}
NAMES.update(lith='리스항구', henesys='헤네시스')

# 색: 바닥, 무늬, 길, 뒤 언덕, 언덕 윗면
LOOK = {
    'coast':  ('#E9D9A0', '#F4E7B8', '#D9BE85', '#9DBF7A', '#BEDC8E'),
    'meadow': ('#90E35A', '#B6F276', '#FFE3A6', '#7FB85A', '#A8E06C'),
    'red':    ('#D99A62', '#E8B07A', '#F2D3A0', '#B0704A', '#CF9060'),
    'wood':   ('#7CC957', '#98DA6C', '#D8B27A', '#5E9448', '#84BE5A'),
    'farm':   ('#A9DE66', '#C4EC84', '#E9C88E', '#8CB862', '#B2DA78'),
}

# 길 순서(리스항구 → 헤네시스)와 갈림길(부모, 자식)
MAIN = ['lith', 's01', 's02', 's03', 's04', 's05', 's06', 's07', 's08', 'henesys']
BRANCHES = [('s03', 's09'), ('s05', 's10'), ('s07', 's11')]
DEEPER = [('s11', 's12')]

def portal(target, x, z, ax, az, color, flat=False):
    return dict(name='Portal_To_' + target, x=x, z=z, target=target, label=NAMES[target] + '(으)로',
                arrivalX=ax, arrivalY=1.1, arrivalZ=az, color=color, flat=flat)

LEFT, RIGHT, SIDE = '#4FD0FF', '#99FF99', '#FFE066'
portals = {i: [] for i, *_ in FIELDS}
for a, b in zip(MAIN[1:-2], MAIN[2:-1]):                      # 사냥터끼리
    portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    portals[b].append(portal(a, -44, 0, 38, 0, LEFT))
portals['s01'].append(portal('lith', -44, 0, 26, 1, LEFT))
portals['s08'].append(portal('henesys', 44, 0, -23, -3, RIGHT))
for parent, child in BRANCHES:                                # 가운데 뒤쪽의 바닥 포탈
    portals[parent].append(portal(child, 0, 6, -38, 0, SIDE, True))
    portals[child].append(portal(parent, -44, 0, 0, 3, LEFT))
for a, b in DEEPER:
    portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    portals[b].append(portal(a, -44, 0, 38, 0, LEFT))

def box(name, x, z, sx, sz, top, color, bottom=0, collider=False, cap=None, **more):
    d = dict(kind='box', name=name, x=x, z=z, sx=sx, sz=sz, bottom=bottom, top=top, color=color, collider=collider)
    if cap: d.update(cap=cap, capHeight=0.25)
    d.update(more)
    return d

def ball(name, x, y, z, sx, sy, sz, color):
    return dict(kind='sphere', name=name, x=x, y=y, z=z, sx=sx, sy=sy, sz=sz, color=color)

henesys = load('henesys')
walls = [p for p in henesys['pieces'] if p['name'] in ('HillWall', 'WallEndL', 'WallEndR')]

def pieces(index, style):
    rng = random.Random(100 + index)
    hill, cap = LOOK[style][3], LOOK[style][4]
    out = []
    for w in walls:
        w = dict(w, color=hill, cap=cap)
        if 'colorAlt' in w: w['colorAlt'] = hill
        out.append(w)
    # 뒤쪽 발판 두 곳(가운데 포탈 자리는 비운다)
    for k, x in enumerate((rng.uniform(-22, -12), rng.uniform(12, 22))):
        out.append(box('Deck%d' % k, round(x, 1), 5.8, 6, 2.6, 0.9, '#C98A4B', collider=True, cap='#E8B46E'))
    if style == 'farm':
        for k, x in enumerate((-22, 22)):
            out.append(box('FenceRail%d' % k, x, -7.5, 20, 0.12, 0.75, '#F2D9A0', bottom=0.55, collider=True))
            out.append(box('FencePost%d_' % k, x - 10, -7.5, 0.22, 0.22, 0.9, '#E5C384', repeat=11, stepX=2))
        out.append(box('Barn', 26, 9.2, 6, 2.5, 3.2, '#C8553D', collider=True, cap='#8E3B2C'))
    if style == 'wood':
        for k, x in enumerate((-28, 6, 30)):
            out.append(box('Log%d' % k, x, 5.6, 4.5, 1.4, 0.8, '#9A6A3E', collider=True, cap='#D89E62'))
    if style == 'coast':
        out.append(box('Sea', 0, 16, 100, 6, 0.3, '#4FB8D8'))
        for k, x in enumerate((-30, -8, 24)):
            out.append(box('Post%d' % k, x, 6.8, 0.4, 0.4, 1.6, '#8A5A36', collider=True))
    if index == 2:                                            # 바람개비 들판: 풍차
        out.append(box('MillBody', -28, 9, 2.6, 2.6, 5, '#F2E6C8', collider=True, cap='#C8553D'))
        out.append(box('BladeH', -28, 7.6, 6.4, 0.2, 4.7, '#FFFFFF', bottom=4.3))
        out.append(box('BladeV', -28, 7.55, 0.5, 0.2, 7.7, '#FFFFFF', bottom=1.3))
        out.append(ball('BladeHub', -28, 4.5, 7.4, 0.8, 0.8, 0.5, '#C8553D'))
    return out

def props(index, style):
    s = 200 + index * 10
    out = [dict(kind='bush', count=14, seed=s, xMin=-44, xMax=44, zMin=-10.2, colors=['#4FC95E', '#6FD85E'])]
    trees = {'coast': 4, 'meadow': 9, 'red': 6, 'wood': 18, 'farm': 7}[style]
    out.append(dict(kind='tree', count=trees, seed=s + 1, xMin=-44, xMax=44, zMin=10.2, zMax=11, minScale=0.9, maxScale=1.4,
                    trunkW=0.6, trunkH=1.3, crownY=3.4, crownW=3, crownH=3, colors=['#A8724F', '#4FC95E', '#6FD85E']))
    if style in ('coast', 'red'):
        out.append(dict(kind='boulder', count=18, seed=s + 2, avoidZ=3.5, zMax=9, minScale=0.4, maxScale=1.1,
                        colors=['#B9A184' if style == 'red' else '#C9CDD6']))
    out.append(dict(kind='flower', count={'coast': 20, 'red': 30}.get(style, 100), seed=s + 3, zMax=9, avoidZ=2.4,
                    colors=['#FF8FB1', '#FFFFFF', '#FFD23F', '#B58CFF']))
    if style in ('meadow', 'wood'):
        out.append(dict(kind='mushroom', count=14, seed=s + 4, zMax=9, avoidZ=3.5, minScale=0.5, maxScale=1.0,
                        colors=['#FF5A45', '#FF9F45']))
    out.append(dict(kind='grass', count=40, seed=s + 5, zMax=9.5, colors=['#7AD364', '#4CC064']))
    return out

def spawns(index, groups, branch_here):
    rng = random.Random(300 + index)
    kinds = [k for k, n in groups for _ in range(n)]
    rng.shuffle(kinds)
    out = []
    for i, kind in enumerate(kinds):
        x = -24 + 48 * i / max(1, len(kinds) - 1)
        # 가운데 갈림길이 있는 맵은 도착 지점 둘레를 비운다.
        if branch_here: x = (-26 + 13 * i / max(1, len(kinds) // 2)) if i < len(kinds) // 2 else (13 + 13 * (i - len(kinds) // 2) / max(1, len(kinds) - len(kinds) // 2))
        out.append(dict(kind=kind, x=round(x, 1), z=round(rng.uniform(-3.5, 2.5), 1)))
    return out

parents = {p for p, _ in BRANCHES}
for index, (mid, name, style, groups) in enumerate(FIELDS):
    ground, patch, path, _, _ = LOOK[style]
    theme = dict(henesys['theme'], ground=ground, patch=patch, path=path, patchSeed=50 + index,
                 pathPhase=round(index * 0.9, 2), tufts=40 if style in ('coast', 'red') else 120)
    save(mid, dict(id=mid, name=name, halfWidth=46, halfDepth=10, spawnX=-38, spawnZ=0, backWall=henesys.get('backWall', True),
                   theme=theme, pieces=pieces(index, style), props=props(index, style),
                   potionChance=henesys.get('potionChance', 0), potions=henesys.get('potions', []),
                   etcChance=0, etc='', monsters=spawns(index, groups, mid in parents), portals=portals[mid], npcs=[]))

# 마을: 몬스터를 비우고, 리스항구 ↔ 헤네시스 직통 포탈을 사냥터 입구로 바꾼다.
def replace_portal(town, old, new_target, ax, az):
    d = load(town)
    for p in d['portals']:
        if p['target'] == old:
            p.update(name='Portal_To_' + new_target, target=new_target, label=NAMES[new_target] + '(으)로', arrivalX=ax, arrivalZ=az)
    save(town, d)

def set_line(town, old, new, ax, az):
    """원래 파일의 모양을 두고 해당 포탈의 값만 바꾼다."""
    path = os.path.join(MAPS, town + '.json')
    text = open(path, encoding='utf-8-sig', newline='').read()
    data = json.loads(text)
    for p in data['portals']:
        if p['target'] in (old, new):
            p.update(name='Portal_To_' + new, target=new, label=NAMES[new] + '(으)로', arrivalX=ax, arrivalZ=az)
    s = text.index('"portals"'); b = text.index('[', s); depth = 0
    for i in range(b, len(text)):
        depth += {'[': 1, ']': -1}.get(text[i], 0)
        if depth == 0: break
    body = '[\r\n' + ',\r\n'.join('    ' + json.dumps(p, ensure_ascii=False) for p in data['portals']) + '\r\n  ]'
    open(path, 'w', encoding='utf-8', newline='').write(text[:b] + body + text[i + 1:])

def clear_monsters(town):
    path = os.path.join(MAPS, town + '.json')
    text = open(path, encoding='utf-8-sig', newline='').read()
    s = text.index('"monsters"'); b = text.index('[', s); e = text.index(']', b)
    text = text[:b] + '[]' + text[e + 1:]
    assert json.loads(text)['monsters'] == []
    open(path, 'w', encoding='utf-8', newline='').write(text)

set_line('lith', 'henesys', 's01', -38, 0)
set_line('henesys', 'lith', 's08', 38, 0)
for town in ('lith', 'henesys', 'forest', 'plateau', 'kerning'):
    clear_monsters(town)

# 연결표 갱신
table = os.path.join(ROOT, 'Design', 'world_maps.csv')
rows = list(csv.reader(open(table, encoding='utf-8-sig')))
ids = {n: i for i, n, _, _ in FIELDS}
for r in rows[1:]:
    if r[2] in ids:
        r[7], r[8] = '구현', ids[r[2]]
        if r[2] == '헤네시스 서쪽 들판': r[4], r[5] = '6~8', '슬라임, 돼지, 주황버섯'
    if r[3] == '마을': r[4], r[5] = '-', ''
with open(table, 'w', encoding='utf-8-sig', newline='') as f:
    csv.writer(f).writerows(rows)
print('완료')
