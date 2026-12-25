# 동남 숲 사냥터 16곳(헤네시스 → 엘리니아)을 만든다. 실행: python -I Design/gen_southeast.py
import json, os, random, csv

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
MAPS = os.path.join(ROOT, 'Assets', 'Resources', 'Maps')
TABLE = os.path.join(ROOT, 'Design', 'world_maps.csv')

def load(i): return json.load(open(os.path.join(MAPS, i + '.json'), encoding='utf-8-sig'))
def save(i, d):
    with open(os.path.join(MAPS, i + '.json'), 'w', encoding='utf-8', newline='\r\n') as f:
        json.dump(d, f, ensure_ascii=False, indent=1)

# 이름, 모양, 숲이 짙어지는 정도(0 = 헤네시스, 1 = 엘리니아). id 는 순서대로 e01~e16
MAIN_FIELDS = [
    ('동쪽 버섯 길', 'mushroom', 0.05), ('주황갓 숲', 'mushroom', 0.15), ('물방울 냇가', 'creek', 0.25),
    ('푸른 이끼 길', 'moss', 0.35), ('초록갓 골짜기', 'mushroom', 0.45), ('방울 늪가', 'bog', 0.55),
    ('덩굴 다리', 'vine', 0.7), ('큰 나무 아랫길', 'jungle', 0.8), ('엘리니아 남쪽 숲', 'jungle', 0.9),
]
BRANCH_FIELDS = [
    ('버섯 둥지', 'mushroom', 0.2), ('개울 바위터', 'creek', 0.35), ('개울 상류', 'creek', 0.45), ('안개 웅덩이', 'bog', 0.6),
    ('야자 언덕', 'jungle', 0.85), ('정글 유적 터', 'ruins', 0.95), ('나무 위 둥지길', 'vine', 0.95),
]
FIELDS = [('e%02d' % (i + 1),) + f for i, f in enumerate(MAIN_FIELDS + BRANCH_FIELDS)]
ID = {name: mid for mid, name, _, _ in FIELDS}
NAMES = {mid: name for mid, name, _, _ in FIELDS}
NAMES.update(henesys='헤네시스', forest='엘리니아')

MAIN = ['henesys'] + [ID[n] for n, _, _ in MAIN_FIELDS] + ['forest']
# 갈림길(부모, 자식)과 그 너머로 이어지는 길
BRANCHES = [(ID['주황갓 숲'], ID['버섯 둥지']), (ID['푸른 이끼 길'], ID['개울 바위터']), (ID['방울 늪가'], ID['안개 웅덩이']),
            (ID['큰 나무 아랫길'], ID['야자 언덕']), (ID['엘리니아 남쪽 숲'], ID['나무 위 둥지길'])]
DEEPER = [(ID['개울 바위터'], ID['개울 상류']), (ID['야자 언덕'], ID['정글 유적 터'])]

def portal(target, x, z, ax, az, color, flat=False):
    return dict(name='Portal_To_' + target, x=x, z=z, target=target, label=NAMES[target] + '(으)로',
                arrivalX=ax, arrivalY=1.1, arrivalZ=az, color=color, flat=flat)

LEFT, RIGHT, SIDE = '#4FD0FF', '#99FF99', '#FFE066'
portals = {mid: [] for mid, *_ in FIELDS}
main_ids = MAIN[1:-1]
for a, b in zip(main_ids, main_ids[1:]):
    portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    portals[b].append(portal(a, -44, 0, 38, 0, LEFT))
portals[main_ids[0]].append(portal('henesys', -44, 0, 38, 0, LEFT))
portals[main_ids[-1]].append(portal('forest', 44, 0, -40, 0, RIGHT))
for parent, child in BRANCHES:
    portals[parent].append(portal(child, 0, 6, -38, 0, SIDE, True))
    portals[child].append(portal(parent, -44, 0, 0, 3, LEFT))
for a, b in DEEPER:
    portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    portals[b].append(portal(a, -44, 0, 38, 0, LEFT))

henesys, forest = load('henesys'), load('forest')

def mix(a, b, t):
    if isinstance(a, str) and a.startswith('#'):
        return '#' + ''.join('%02X' % round(int(a[i:i + 2], 16) * (1 - t) + int(b[i:i + 2], 16) * t) for i in (1, 3, 5))
    if isinstance(a, (int, float)) and not isinstance(a, bool):
        return round(a * (1 - t) + b * t, 3)
    return a if t < 0.5 else b

def theme(index, t):
    a, b = henesys['theme'], forest['theme']
    out = {k: mix(v, b.get(k, v), t) for k, v in a.items()}
    out.update(patchSeed=70 + index, pathPhase=round(index * 1.1, 2), pathAmp=round(1.2 + (index % 4) * 0.25, 2),
               tufts=int(130 + 110 * t), clouds=a.get('clouds', 6) if t < 0.5 else 0)
    return out

def box(name, x, z, sx, sz, top, color, bottom=0, collider=False, cap=None, **more):
    d = dict(kind='box', name=name, x=x, z=z, sx=sx, sz=sz, bottom=bottom, top=top, color=color, collider=collider)
    if cap: d.update(cap=cap, capHeight=0.25)
    d.update(more)
    return d

def shape(kind, name, x, y, z, sx, sy, sz, color, collider=False):
    return dict(kind=kind, name=name, x=x, y=y, z=z, sx=sx, sy=sy, sz=sz, color=color, collider=collider)

ends = [p for p in henesys['pieces'] if p['name'] in ('WallEndL', 'WallEndR')]
trunks = [p for p in forest['pieces'] if p['name'] in ('TrunkWall', 'Canopy', 'GiantTrunkL', 'GiantTrunkR', 'GiantCanopyL', 'GiantCanopyR')]
hill = next(p for p in henesys['pieces'] if p['name'] == 'HillWall')

def landmark(name):
    """맵마다 가운데 뒤쪽에 두는 하나뿐인 지형물. 갈림길 포탈(x 0, z 6)보다 뒤에 둔다."""
    out = []
    S = lambda n, x, y, z, sx, sy, sz, c, col=False: out.append(shape('sphere', n, x, y, z, sx, sy, sz, c, col))
    C = lambda n, x, y, z, d, h, c, col=False: out.append(shape('cylinder', n, x, y, z, d, h / 2, d, c, col))
    B = lambda n, x, z, sx, sz, top, c, bottom=0, col=False, **m: out.append(box(n, x, z, sx, sz, top, c, bottom, col, **m))

    def mushroom(n, x, z, size, color):
        C(n + 'Stem', x, size * 0.6, z, size * 0.6, size * 1.2, '#F2E8CC', True)
        S(n + 'Cap', x, size * 1.45, z, size * 2.2, size, size * 1.6, color)
        for i, (dx, dy) in enumerate(((-0.55, 0.15), (0.1, 0.35), (0.6, 0.05))):
            S('%sDot%d' % (n, i), x + dx * size, size * 1.45 + dy * size, z - size * 0.72, size * 0.3, size * 0.22, size * 0.16, '#FFF8E0')

    def lantern(n, x, z, h=2.6):
        C(n + 'Post', x, h / 2, z, 0.22, h, '#7A5234')
        S(n + 'Light', x, h + 0.25, z, 0.6, 0.7, 0.6, '#FFE58A')

    if name == '동쪽 버섯 길':          # 이정표와 울타리
        C('SignPost', 4, 1.3, 8, 0.35, 2.6, '#7A5234', True)
        B('SignE', 4.9, 7.9, 2.2, 0.2, 2.5, '#E8B46E', 1.9)
        B('SignW', 3.2, 7.9, 1.9, 0.2, 1.7, '#C98A4B', 1.1)
        B('FenceRail', -7, 8, 9, 0.14, 0.95, '#F2D9A0', 0.75)
        B('FencePost', -11.5, 8, 0.28, 0.28, 1.2, '#E5C384', repeat=7, stepX=1.5)
    elif name == '주황갓 숲':           # 버섯 집
        C('HouseBody', 6, 1.5, 9, 3.4, 3.0, '#F7ECCF', True)
        S('HouseCap', 6, 4.0, 9, 6.6, 2.8, 4.4, '#FF8A33')
        B('HouseDoor', 6, 7.25, 1.1, 0.15, 1.7, '#8E5A32')
        S('HouseWinL', 4.9, 2.1, 7.4, 0.7, 0.7, 0.2, '#8FD8F0')
        S('HouseWinR', 7.1, 2.1, 7.4, 0.7, 0.7, 0.2, '#8FD8F0')
    elif name == '물방울 냇가':         # 냇물 위 나무다리
        for i in range(9):
            h = 0.45 + 0.85 * (1 - ((i - 4) / 4.5) ** 2)
            B('Arch%d' % i, -4.4 + i * 1.1, 7.6, 1.05, 2.4, h, '#C98A4B', h - 0.25)
            B('ArchPost%d' % i, -4.4 + i * 1.1, 8.7, 0.16, 0.16, h + 1.0, '#8F6436', h)
    elif name == '푸른 이끼 길':        # 이끼 낀 바위 문
        for side in (-1, 1):
            for i in range(3):
                S('Arch%d_%d' % (side, i), side * (3.4 - i * 0.25), 0.8 + i * 1.4, 9, 2.0 - i * 0.15, 1.8, 1.8, '#8A968C', i == 0)
        S('ArchTop', 0, 4.8, 9, 7.6, 1.6, 1.8, '#7E8B7F')
        S('ArchMoss', 0, 5.4, 9, 6.4, 0.8, 1.6, '#4FA86A')
        for i, x in enumerate((-2.2, 0.3, 2.4)):
            B('Hang%d' % i, x, 8.1, 0.18, 0.1, 4.4, '#3E9B55', 2.9 + i * 0.3)
    elif name == '초록갓 골짜기':       # 초록 버섯 무리
        mushroom('Big', 5, 9, 2.5, '#4FB84A')
        mushroom('Mid', 1.6, 8.4, 1.4, '#8FD14F')
        mushroom('Small', 8.4, 8, 1.1, '#3E9B45')
    elif name == '방울 늪가':           # 큰 늪과 솟아오르는 방울
        C('Marsh', 0, 0.04, 8, 12, 0.02, '#4F8F7A')
        for i, (x, y, r) in enumerate(((-4, 0.6, 0.8), (-2.2, 1.9, 1.2), (0.4, 0.9, 0.7), (1.6, 3.2, 1.5), (3.8, 1.5, 1.0), (-0.8, 4.3, 0.6), (4.6, 3.9, 0.8))):
            S('Orb%d' % i, x, y, 8.4, r, r, r, '#BFE9FF')
            S('Shine%d' % i, x - r * 0.18, y + r * 0.2, 8.4 - r * 0.5, r * 0.25, r * 0.25, r * 0.1, '#FFFFFF')
    elif name == '덩굴 다리':           # 높은 밧줄 다리와 버팀 기둥
        for x in (-8, 8):
            C('Tower%d' % x, x, 2.8, 8, 0.9, 5.6, '#7A5234', True)
        for i in range(15):
            y = 4.2 - 1.2 * (1 - ((i - 7) / 7.0) ** 2)
            B('Plank%d' % i, -7 + i, 8, 0.85, 1.6, y, '#B58A4E', y - 0.2)
            B('Rope%d' % i, -7 + i, 7.3, 1.0, 0.08, y + 1.1, '#3E7D2A', y + 1.0)
            B('Stay%d' % i, -7 + i, 7.3, 0.08, 0.08, y + 1.0, '#3E7D2A', y)
    elif name == '큰 나무 아랫길':      # 속이 빈 거목과 뿌리
        C('GreatTrunk', 4, 4.5, 9.2, 4.6, 9, '#9A6A3E', True)
        S('Hollow', 4, 1.3, 6.95, 2.0, 2.8, 0.3, '#2A170C')
        S('EyeL', 3.6, 1.7, 6.75, 0.22, 0.22, 0.1, '#FFE58A')
        S('EyeR', 4.4, 1.7, 6.75, 0.22, 0.22, 0.1, '#FFE58A')
        for i, x in enumerate((0.8, 2.0, 6.0, 7.4)):
            S('Root%d' % i, x, 0.2, 7.6, 2.4, 0.8, 1.2, '#8A5A34')
    elif name == '엘리니아 남쪽 숲':    # 마을 입구를 알리는 나무 문과 등
        for x in (-4, 4):
            C('GatePost%d' % x, x, 2.4, 8, 0.8, 4.8, '#B5651D', True)
        B('GateBeam', 0, 8, 10.4, 0.8, 5.0, '#C8753A', 4.3)
        B('GateRoof', 0, 8, 11.6, 1.4, 5.55, '#3E9B45', 5.0)
        B('GateBoard', 0, 7.5, 3.4, 0.15, 4.25, '#FFE3A6', 3.35)
        for x in (-7.5, -5.6, 5.6, 7.5):
            lantern('Lamp%d' % int(x * 10), x, 7.4)
    elif name == '버섯 둥지':           # 둥글게 모인 버섯과 둥지
        for i, x in enumerate((-6.5, -3.8, 3.8, 6.5)):
            mushroom('Ring%d' % i, x, 8 if abs(x) > 5 else 9, 1.3 if abs(x) > 5 else 1.7, '#FF8A33')
        C('Nest', 0, 0.3, 8.6, 4.4, 0.6, '#B58A4E', True)
        for i, x in enumerate((-1.0, 0.1, 1.1)):
            S('Egg%d' % i, x, 1.05, 8.4, 0.9, 1.15, 0.9, '#FFF4D6')
    elif name == '개울 바위터':         # 쌓인 바위
        for i, (x, y, r) in enumerate(((-3, 1.0, 3.0), (0.4, 1.3, 3.8), (3.8, 0.8, 2.6), (-1.4, 3.2, 2.2), (1.6, 3.6, 2.0), (0.2, 5.1, 1.4))):
            S('Stack%d' % i, x, y, 9, r, r * 0.8, r * 0.7, ('#A7AFB8', '#8F98A3', '#B9C0CC')[i % 3], y < 1.5)
    elif name == '개울 상류':           # 폭포
        for x in (-4.2, 4.2):
            B('Cliff%d' % int(x), x, 9.2, 4.4, 1.6, 6.0, '#8A8F86', col=True, cap='#5E9448')
        B('Fall', 0, 9.5, 4.0, 0.5, 5.6, '#7FD4F0')
        for i, x in enumerate((-1.2, 0.2, 1.3)):
            B('Foam%d' % i, x, 9.2, 0.35, 0.1, 5.4, '#E8FAFF', 0.4)
        C('Basin', 0, 0.05, 8, 7, 0.02, '#4FB8D8')
        for i, x in enumerate((-1.8, -0.6, 0.7, 1.9)):
            S('Splash%d' % i, x, 0.35, 8.8, 1.0, 0.7, 0.8, '#E8FAFF')
    elif name == '안개 웅덩이':         # 죽은 나무와 푸른 도깨비불
        for k, x in enumerate((-5, 5)):
            C('Dead%d' % k, x, 2.0, 8.8, 0.9, 4.0, '#6B6660', True)
            B('BranchA%d' % k, x - 0.9, 8.8, 1.9, 0.25, 3.2, '#6B6660', 2.9)
            B('BranchB%d' % k, x + 0.8, 8.8, 1.6, 0.25, 4.1, '#6B6660', 3.8)
        C('Mere', 0, 0.04, 8, 9, 0.02, '#8FB8B0')
        for i, (x, y) in enumerate(((-3, 1.6), (-0.8, 2.8), (1.4, 1.3), (3.2, 2.4))):
            S('Wisp%d' % i, x, y, 8, 0.45, 0.6, 0.45, '#BFFFF0')
    elif name == '야자 언덕':           # 언덕 위 야자나무
        S('Hill', 0, -0.4, 9.4, 13, 4.6, 3.6, '#6FBF4A', True)
        for k, (x, h) in enumerate(((-3, 3.4), (0.6, 4.4), (3.6, 3.0))):
            C('Palm%d' % k, x, 1.4 + h / 2, 9.2, 0.45, h, '#A8824C')
            top = 1.4 + h
            for i, dx in enumerate((-1.1, 1.1, 0)):
                S('Frond%d_%d' % (k, i), x + dx, top - abs(dx) * 0.2 + (0.4 if dx == 0 else 0), 9.1, 2.2, 0.45, 1.0, '#2E9440')
            S('Coco%d' % k, x + 0.2, top - 0.35, 8.8, 0.5, 0.5, 0.5, '#8A5A2C')
    elif name == '정글 유적 터':        # 무너진 돌문
        for x in (-4.6, -1.6):
            B('RuinPost%d' % int(x), x, 8.4, 1.1, 1.1, 4.6, '#A9A58C', col=True)
        B('RuinLintel', -3.1, 8.4, 4.8, 1.3, 5.4, '#8F8B74', 4.6, cap='#5E8A3C')
        S('Rubble1', 0.4, 0.5, 7.8, 1.8, 1.1, 1.2, '#8F8B74', True)
        S('Rubble2', -6.6, 0.4, 7.6, 1.3, 0.9, 1.0, '#A9A58C', True)
    elif name == '나무 위 둥지길':      # 나무 위의 집과 사다리
        C('TreeHouseTrunk', 0, 2.0, 9.4, 1.6, 4.0, '#7A5234', True)
        B('TreeDeck', 0, 8.6, 7.6, 2.2, 3.2, '#B58A4E', 2.85)
        B('TreeHouse', 0.8, 9, 3.6, 1.6, 5.4, '#D8A862', 3.2)
        B('TreeRoof', 0.8, 9, 4.6, 2.0, 6.1, '#C8553D', 5.4)
        B('TreeDoor', 0.8, 8.15, 0.9, 0.12, 4.6, '#6B3F22', 3.2)
        for x in (-2.9, -2.1):
            B('Ladder%d' % int(x * 10), x, 7.4, 0.14, 0.14, 3.2, '#8F6436')
        for i in range(6):
            B('Rung%d' % i, -2.5, 7.4, 0.9, 0.12, 0.55 + i * 0.5, '#E8B46E', 0.45 + i * 0.5)
        lantern('Lamp', 4.6, 7.6, 2.0)
    return out

# 늪·냇가·유적은 하늘빛과 안개를 달리한다
MOOD = {
    '물방울 냇가': dict(sky='#A8E4FF'),
    '방울 늪가': dict(sky='#9FD8C4', fog=True, fogColor='#9FD8C4', fogStart=18, fogEnd=55, ground='#5C9E5A', patch='#74B56A'),
    '안개 웅덩이': dict(sky='#C3D2D6', fog=True, fogColor='#C3D2D6', fogStart=14, fogEnd=38, ground='#6E9A7A', patch='#86AE8C', path='#A8A690', sunColor='#DCE8F0'),
    '개울 상류': dict(sky='#BFE4F2', fog=True, fogColor='#BFE4F2', fogStart=24, fogEnd=65),
    '야자 언덕': dict(ground='#7DBB3C', patch='#A2D455', path='#EBCB86', sunColor='#FFE9B8'),
    '정글 유적 터': dict(sky='#F2D9A0', fog=True, fogColor='#D9C68C', fogStart=20, fogEnd=60, sunColor='#FFD98A', path='#B8AC86'),
    '나무 위 둥지길': dict(sky='#5B6FB0', fog=True, fogColor='#47598C', fogStart=20, fogEnd=62, sunColor='#C8D4FF', sunIntensity=0.85),
}

def pieces(index, style, t):
    rng = random.Random(400 + index)
    # 앞쪽 절반은 언덕, 뒤쪽 절반은 거대한 나무 벽
    if t < 0.5:
        color = mix(hill['color'], '#2F6B32', t * 1.4)
        out = [dict(hill, color=color, colorAlt=color, cap=mix(hill.get('cap', '#A8E06C'), '#4F9A3C', t * 1.4))]
        out += [dict(w, color=color) for w in ends]
    else:
        out = [dict(p) for p in trunks]
    wood, top = mix('#C98A4B', '#7A5234', t), mix('#E8B46E', '#B58A4E', t)
    for k, x in enumerate((rng.uniform(-22, -12), rng.uniform(12, 22))):
        out.append(box('Deck%d' % k, round(x, 1), 5.8, 6, 2.6, 0.9 if k == 0 else 0.7, wood, collider=True, cap=top))

    def giant_mushroom(k, x, z, size, color):
        out.append(shape('cylinder', 'BigStem%d' % k, x, size * 0.7, z, size * 0.5, size * 0.7, size * 0.5, '#F2E8CC', True))
        out.append(shape('sphere', 'BigCap%d' % k, x, size * 1.55, z, size * 2.1, size, size * 1.8, color))
        for n, (dx, dy) in enumerate(((-0.5, 0.2), (0.35, 0.35), (0.6, -0.05))):
            out.append(shape('sphere', 'BigDot%d_%d' % (k, n), x + dx * size, size * 1.55 + dy * size, z - size * 0.82,
                             size * 0.28, size * 0.2, size * 0.16, '#FFF8E0'))

    if style == 'mushroom':
        color = {'초록갓 골짜기': '#4FB84A'}.get(NAMES['e%02d' % (index + 1)], '#FF8A33')
        for k, x in enumerate((-30, -7, 9, 29)):
            giant_mushroom(k, x + round(rng.uniform(-2, 2), 1), 8.4, round(rng.uniform(1.3, 2.3), 2), color)
    if style in ('creek', 'bog'):
        water = '#4FB8D8' if style == 'creek' else '#6FA88A'
        if style == 'creek':
            out.append(box('Stream', 0, 7.6, 92, 1.6, 0.04, water))
        else:
            for k, x in enumerate((-32, -10, 11, 31)):
                out.append(shape('cylinder', 'Pool%d' % k, x, 0.03, 6.8, 7, 0.02, 3.2, water))
                for n in range(3):
                    r = 0.35 + n * 0.18
                    out.append(shape('sphere', 'Bubble%d_%d' % (k, n), x - 1.5 + n * 1.4, 0.5 + n * 0.7, 7, r, r, r, '#BFE9FF'))
        for k in range(10):
            x = round(-42 + k * 9.2 + rng.uniform(-2, 2), 1)
            s = round(rng.uniform(0.7, 1.6), 2)
            out.append(shape('sphere', 'Stone%d' % k, x, s * 0.25, 9, s * 1.5, s, s, mix('#B9C0CC', '#7E8B72', t)))
    if style == 'moss':
        for k, x in enumerate((-31, -13, 14, 30)):
            r = round(rng.uniform(2.0, 3.0), 2)
            out.append(shape('sphere', 'Rock%d' % k, x, r * 0.3, 8.6, r * 1.4, r, r, '#8A968C', True))
            out.append(shape('sphere', 'Moss%d' % k, x, r * 0.68, 8.5, r * 1.05, r * 0.4, r * 0.8, '#4FA86A'))
    if style == 'vine':
        for k, x in enumerate((-26, 0, 26)):
            out.append(box('BridgeDeck%d' % k, x, 8.4, 14, 1.4, 2.4, '#8F6436', bottom=2.1))
            for n in range(8):
                out.append(box('BridgePost%d_%d' % (k, n), x - 6.5 + n * 1.85, 7.8, 0.18, 0.18, 3.3, '#B58A4E', bottom=2.4))
            out.append(box('BridgeRail%d' % k, x, 7.8, 14, 0.14, 3.4, '#B58A4E', bottom=3.2))
    if style == 'ruins':
        for k, x in enumerate((-30, -18, 18, 30)):
            h = round(rng.uniform(2.2, 4.4), 1)
            out.append(box('Pillar%d' % k, x, 8.2, 1.4, 1.4, h, '#A9A58C', collider=True, cap='#5E8A3C'))
        out.append(box('Altar', 4, 8.6, 6, 2, 0.9, '#8F8B74', collider=True, cap='#A9A58C'))
        out.append(shape('sphere', 'IdolHead', 4, 2.3, 8.8, 2.6, 2.8, 2, '#8F8B74'))
        out.append(shape('sphere', 'IdolEyeL', 3.4, 2.6, 7.8, 0.45, 0.45, 0.2, '#FFD23F'))
        out.append(shape('sphere', 'IdolEyeR', 4.6, 2.6, 7.8, 0.45, 0.45, 0.2, '#FFD23F'))
    return out

def props(index, style, t):
    s = 500 + index * 10
    leaf, leaf2 = mix('#4FC95E', '#1F7A2E', t), mix('#6FD85E', '#3E9B35', t)
    out = [dict(kind='bush', count=16, seed=s, xMin=-44, xMax=44, zMin=-10.2, colors=[leaf, leaf2])]
    out.append(dict(kind='tree', count=int(8 + 6 * t), seed=s + 1, xMin=-44, xMax=44, zMin=9.6, zMax=10.8, skipX=4,
                    minScale=0.9, maxScale=1.6, trunkW=0.65, trunkH=1.4, crownY=3.6, crownW=3.2, crownH=3.3, crown2=True,
                    colors=[mix('#A8724F', '#7A5234', t), leaf, leaf2, '#8BCB3E']))
    out.append(dict(kind='flower', count=int(90 - 60 * t), seed=s + 2, zMax=9, avoidZ=2.4,
                    colors=['#FF8FB1', '#FFFFFF', '#FFD23F'] if t < 0.5 else ['#FF5A3C', '#FF9F1C', '#FF4F8B']))
    out.append(dict(kind='fern', count=int(10 + 60 * t), seed=s + 3, zMax=9.5, avoidZ=2.6, minScale=0.6, maxScale=1.2, colors=[leaf, leaf2]))
    out.append(dict(kind='grass', count=60, seed=s + 4, zMax=9.5, colors=[leaf2, leaf]))
    if style == 'mushroom':
        out.append(dict(kind='mushroom', count=30, seed=s + 5, zMax=9.4, avoidZ=3.2, minScale=0.5, maxScale=1.3,
                        colors=['#FF8A33', '#FF5A45', '#FFC23F'] if '초록' not in NAMES['e%02d' % (index + 1)] else ['#4FB84A', '#8FD14F']))
    if style in ('moss', 'creek', 'ruins'):
        out.append(dict(kind='boulder', count=14, seed=s + 6, zMax=9.5, avoidZ=3.5, minScale=0.4, maxScale=1.1, colors=['#8FA08E']))
    if t >= 0.5:
        out.append(dict(kind='palm', count=9, seed=s + 7, xMin=-44, xMax=44, zMin=7.2, zMax=9.4, skipX=6, minScale=0.8, maxScale=1.2,
                        colors=['#8A6A3C', '#2E9440', '#58B83A']))
        out.append(dict(kind='bigleaf', count=26, seed=s + 8, xMin=-45, xMax=45, zMin=6.8, zMax=9.8, minScale=0.7, maxScale=1.4,
                        colors=['#1F7A2E', '#2E9440', '#58B83A']))
        out.append(dict(kind='canopy', count=16, seed=s + 9, xMin=-46, xMax=46, zMin=8.6, zMax=9.8, y=10, y2=2.5, colors=['#14581F', '#1F7A2E', '#2E9440']))
        out.append(dict(kind='firefly', count=30, seed=s + 10, zMin=-6, zMax=9, y=1, y2=6, colors=['#D8FF7AE6']))
    if style in ('vine', 'jungle', 'ruins'):
        out.append(dict(kind='vine', count=34 if style == 'vine' else 20, seed=s + 11, xMin=-44, xMax=44, zMin=8.0, y=11, colors=['#2F7D2A', '#58B83A']))
    return out

def spawns(index, kinds, branch_here):
    rng = random.Random(600 + index)
    total = 12
    pool = [kinds[i % len(kinds)] for i in range(total)]
    rng.shuffle(pool)
    out = []
    for i, kind in enumerate(pool):
        x = -24 + 48 * i / (total - 1)
        if branch_here:                                   # 가운데 갈림길 도착 지점 둘레는 비운다
            x = -26 + 13 * i / 5 if i < 6 else 13 + 13 * (i - 6) / 5
        out.append(dict(kind=kind, x=round(x, 1), z=round(rng.uniform(-3.5, 2.5), 1)))
    return out

# 연결표에서 맵마다 나올 몬스터를 읽는다
rows = list(csv.reader(open(TABLE, encoding='utf-8-sig')))
kind_of = {m['name']: m['kind'] for m in json.load(open(os.path.join(ROOT, 'Assets', 'Resources', 'Game', 'monsters.json'), encoding='utf-8-sig'))['monsters']}
table_kinds = {r[2]: [kind_of[n.strip()] for n in r[5].split(',')] for r in rows[1:] if r[2] in ID}

parents = {p for p, _ in BRANCHES}
for index, (mid, name, style, t) in enumerate(FIELDS):
    save(mid, dict(id=mid, name=name, halfWidth=46, halfDepth=10, spawnX=-38, spawnZ=0, backWall=henesys.get('backWall', True),
                   theme=dict(theme(index, t), **MOOD.get(name, {})), pieces=pieces(index, style, t) + landmark(name), props=props(index, style, t),
                   potionChance=forest.get('potionChance', 0), potions=forest.get('potions', []), etcChance=0, etc='',
                   monsters=spawns(index, table_kinds[name], mid in parents), portals=portals[mid], npcs=[]))

def retarget(town, old, new, ax, az):
    """마을 파일의 모양을 두고 해당 포탈만 바꾼다."""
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

retarget('henesys', 'forest', main_ids[0], -38, 0)
retarget('forest', 'henesys', main_ids[-1], 38, 0)

for r in rows[1:]:
    if r[2] in ID:
        r[7], r[8] = '구현', ID[r[2]]
with open(TABLE, 'w', encoding='utf-8-sig', newline='') as f:
    csv.writer(f).writerows(rows)
print('완료', len(FIELDS))
