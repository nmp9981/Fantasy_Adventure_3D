# 서부 길 11곳(커닝시티 → 리스항구)을 만든다. 실행: python -I Design/gen_west.py
# 북서 고원 생성 도구(gen_northwest.py)의 함수(도시 배경, 벽, 몬스터 배치)를 그대로 쓴다.
import os, random, csv, json

HERE = os.path.dirname(os.path.abspath(__file__))
source = open(os.path.join(HERE, 'gen_northwest.py'), encoding='utf-8').read()
W = {'__file__': os.path.join(HERE, 'gen_northwest.py')}
exec(source.split('\nrows = list(csv.reader')[0], W)
N = W['N']
box, shape, mix, portal = N['box'], N['shape'], N['mix'], N['portal']

# 이름, 모양, 마릿수. 본길은 순서대로 r01~r08, 갈림길은 r09~r11
MAIN_FIELDS = [
    ('커닝시티 서쪽 골목', 'alley', 10), ('배수로 길', 'drain', 10), ('낡은 선로변', 'oldrail', 12), ('박쥐 터널', 'battunnel', 12),
    ('해안 절벽길', 'seacliff', 10), ('갯바위 길', 'rocky', 12), ('파도 언덕', 'wavehill', 12), ('리스항구 북쪽 길', 'northroad', 10),
]
BRANCH_FIELDS = [('하수도 웅덩이', 'sewer', 12), ('폐열차 차고', 'depot', 11), ('물거품 동굴', 'foam', 14)]
FIELDS = [('r%02d' % (i + 1),) + f for i, f in enumerate(MAIN_FIELDS + BRANCH_FIELDS)]
ID = {name: mid for mid, name, _, _ in FIELDS}
NAMES = N['NAMES']
NAMES.update({mid: name for mid, name, _, _ in FIELDS})
NAMES.update(kerning='커닝시티', lith='리스항구')

MAIN = [ID[n] for n, _, _ in MAIN_FIELDS]
BRANCHES = [(ID['배수로 길'], ID['하수도 웅덩이']), (ID['낡은 선로변'], ID['폐열차 차고']), (ID['갯바위 길'], ID['물거품 동굴'])]

LEFT, RIGHT, SIDE = W['LEFT'], W['RIGHT'], W['SIDE']
TOWN_X, TOWN_Z = -16, -4          # 마을에 새로 놓는 서부 길 포탈 자리
portals = {mid: [] for mid, *_ in FIELDS}
for a, b in zip(MAIN, MAIN[1:]):
    portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    portals[b].append(portal(a, -44, 0, 38, 0, LEFT))
portals[MAIN[0]].append(portal('kerning', -44, 0, TOWN_X, 0, LEFT))
portals[MAIN[-1]].append(portal('lith', 44, 0, TOWN_X, 0, RIGHT))
for parent, child in BRANCHES:
    portals[parent].append(portal(child, 0, 6, -38, 0, SIDE, True))
    portals[child].append(portal(parent, -44, 0, 0, 3, LEFT))

# 바닥, 무늬, 길, 뒤 벽, 벽 덮개, 하늘, 안개, 햇빛
N['LOOK'].update({
    'alley':     ('#7E7C88', '#8E8C98', '#ABA498', '#5A4A5E', '#8A7A92', '#8C9AD0', (26, 70), '#E4E4FF'),
    'drain':     ('#7C887A', '#8C988A', '#A8A894', '#4C5A52', '#6E8A72', '#AFC4B8', (22, 62), '#E4F4E4'),
    'oldrail':   ('#9C8C74', '#AC9C84', '#C4B498', '#66564A', '#94806A', '#D8C8B0', None, '#FFE8C0'),
    'battunnel': ('#54485A', '#645668', '#80707E', '#2C2234', '#4C3C58', '#160F20', (18, 56), '#C8A8FF'),
    'seacliff':  ('#C8A470', '#D8B682', '#F0D4A4', '#8A6A52', '#8AB060', '#BCE6FF', None, '#FFF4D0'),
    'rocky':     ('#D8C496', '#E4D2A8', '#F4E6C4', '#6E727E', '#9AA0AC', '#C4E8F8', None, '#FFF8E0'),
    'wavehill':  ('#72B45A', '#86C46A', '#E0C890', '#5E8A54', '#8CC864', '#C8ECFF', None, '#FFF6D8'),
    'northroad': ('#8AB85C', '#9CC86E', '#D8BC84', '#8A6A48', '#90C060', '#D4F0FF', None, '#FFF2CC'),
    'sewer':     ('#566258', '#667268', '#848A74', '#26342E', '#3E5A48', '#0E1812', (18, 56), '#B8FFC8'),
    'depot':     ('#8A8276', '#9A9286', '#B0A694', '#4E4844', '#7E726A', '#B8B0C0', (24, 64), '#F0E4D4'),
    'foam':      ('#5E90A0', '#70A2B0', '#A8C8C4', '#24485A', '#3E7A8E', '#10283A', (20, 60), '#B8F0FF'),
})
N['BACKDROP'].update({
    'alley': 'city', 'drain': 'city', 'oldrail': 'terrace', 'battunnel': 'cave', 'seacliff': 'sea', 'rocky': 'sea',
    'wavehill': 'sea', 'northroad': 'hills', 'sewer': 'cave', 'depot': 'city', 'foam': 'cave',
})

base_backdrop = N['backdrop']
def backdrop(index, style):
    if N['BACKDROP'][style] != 'sea':
        return base_backdrop(index, style)
    rng = random.Random(1500 + index)
    wall, cap, sky = N['LOOK'][style][3], N['LOOK'][style][4], N['LOOK'][style][5]
    out = [box('BackBase', 0, 12.8, 104, 3, 2.4, mix(wall, '#000000', 0.18), collider=True, cap=cap),
           box('Sea', 0, 26, 110, 24, 2.3, '#3FA0D8'),
           box('SeaFar', 0, 40, 130, 5, 2.6, mix('#3FA0D8', sky, 0.45))]
    for i in range(34):                       # 파도 거품
        out.append(box('Wave%d' % i, round(rng.uniform(-50, 50), 1), round(rng.uniform(15, 36), 1),
                       round(rng.uniform(1.2, 3.4), 1), 0.35, 2.42, '#E8F8FF', 2.3))
    for k, x in enumerate((-34, -12, 17, 40)):     # 먼 바위섬
        h = rng.uniform(3.5, 7.0)
        out.append(shape('sphere', 'Isle%d' % k, x + round(rng.uniform(-4, 4), 1), 2.2, 33, round(rng.uniform(6, 10), 1), round(h, 1), 4,
                         mix(wall, sky, 0.4)))
    for k, x in enumerate((-46, -38, 37, 45)):     # 양옆의 해안 바위
        r = rng.uniform(3.5, 5.0)
        out.append(shape('sphere', 'Shore%d' % k, x, 2.0, 14, round(r * 1.3, 2), round(r, 2), 3.5, wall))
        out.append(shape('sphere', 'ShoreTop%d' % k, x, round(2.0 + r * 0.4, 2), 13.6, round(r * 0.8, 2), round(r * 0.3, 2), 2.8, cap))
    return out
N['backdrop'] = backdrop

def landmark(style):
    """맵마다 가운데 뒤쪽에 두는 하나뿐인 지형물."""
    out = []
    S = lambda n, x, y, z, sx, sy, sz, c, col=False: out.append(shape('sphere', n, x, y, z, sx, sy, sz, c, col))
    C = lambda n, x, y, z, d, h, c, col=False: out.append(shape('cylinder', n, x, y, z, d, h / 2, d, c, col))
    B = lambda n, x, z, sx, sz, top, c, bottom=0, col=False, **m: out.append(box(n, x, z, sx, sz, top, c, bottom, col, **m))

    def lamp(n, x, z, glow):
        C(n + 'Post', x, 1.9, z, 0.22, 3.8, '#3A3650')
        S(n + 'Light', x, 4.0, z, 0.75, 0.75, 0.75, glow)

    def train(n, x, z, color, windows=True):
        B(n + 'Body', x, z, 6.4, 1.8, 3.4, color, 0.8, col=True, cap=mix(color, '#FFFFFF', 0.25))
        if windows:
            for i in range(4):
                B('%sWin%d' % (n, i), x - 2.1 + i * 1.4, z - 0.95, 0.9, 0.1, 2.9, '#BFE4F4', 1.9)
        for i, dx in enumerate((-2.2, -0.9, 0.9, 2.2)):
            S('%sWheel%d' % (n, i), x + dx, 0.65, z - 0.9, 0.95, 0.95, 0.35, '#3A3230')

    def bubbles(n, spots):
        for i, (x, y, z, r) in enumerate(spots):
            S('%s%d' % (n, i), x, y, z, r, r, r, '#C8F4FF')
            S('%sShine%d' % (n, i), x - r * 0.22, y + r * 0.22, z - r * 0.48, r * 0.24, r * 0.24, r * 0.1, '#FFFFFF')

    if style == 'alley':             # 벽돌 담, 네온 간판, 쓰레기통
        B('Wall', 0, 9.6, 12, 0.8, 4.2, '#A8604A', col=True, cap='#C98A6A')
        for i in range(4):
            B('Mortar%d' % i, 0, 9.15, 12, 0.08, 0.95 + i * 0.95, '#D8B8A0', 0.87 + i * 0.95)
        B('SignFrame', -2.4, 9.05, 4.2, 0.1, 3.7, '#2A2440', 2.0)
        B('SignNeon', -2.4, 8.95, 3.4, 0.08, 3.2, '#40F0E0', 2.9)
        B('SignNeon2', -2.4, 8.95, 2.4, 0.08, 2.6, '#FF5AD0', 2.3)
        for i, x in enumerate((2.2, 3.8, 5.2)):
            C('Bin%d' % i, x, 0.7, 8.2, 1.2, 1.4, ('#5E8A62', '#6E7A8A', '#8A6A5A')[i], True)
            C('Lid%d' % i, x, 1.48, 8.2, 1.35, 0.18, '#3A3A44')
        lamp('L', -7.4, 8.0, '#FFE890')
    elif style == 'drain':           # 큰 배수관과 흘러나오는 물
        for x in (-4.5, 4.5):
            B('PipeHouse%d' % int(x), x, 9.6, 4.6, 1.4, 3.8, '#6E7A72', col=True, cap='#8E9A8E')
            S('PipeRim%d' % int(x), x, 1.9, 8.85, 3.0, 3.0, 0.5, '#9AA6A0')
            S('PipeHole%d' % int(x), x, 1.9, 8.68, 2.2, 2.2, 0.4, '#141C18')
            B('Flow%d' % int(x), x, 8.45, 1.1, 0.25, 1.6, '#7ADCA0', 0.1)
            S('Splash%d' % int(x), x, 0.15, 8.0, 2.6, 0.35, 1.4, '#9AF0B8')
        B('LongPipe', 0, 9.4, 5.0, 0.6, 3.4, '#A8785A', 2.8)
        C('Valve', 0, 3.1, 8.95, 1.2, 0.3, '#C8403A')
    elif style == 'oldrail':         # 녹슨 선로, 급수탑, 신호기
        for i in range(19):
            B('Tie%d' % i, -13.5 + i * 1.5, 8.2, 0.6, 2.4, 0.18, '#5E4230')
        for z in (7.5, 8.9):
            B('Rail%d' % int(z * 10), 0, z, 28, 0.16, 0.36, '#A86A4E', 0.18)
        for x in (-6.2, -3.8):
            B('TowerLeg%d' % int(x * 10), x, 9.8, 0.35, 0.35, 3.6, '#6B4A2E', col=True)
        C('Tank', -5, 5.0, 9.8, 3.6, 2.8, '#9A5E48')
        S('TankTop', -5, 6.4, 9.8, 3.8, 1.1, 3.8, '#6E4A3A')
        C('SignalPost', 5, 2.2, 9.6, 0.25, 4.4, '#4A4A52', True)
        B('SignalBox', 5, 9.5, 0.9, 0.5, 5.4, '#2E2E36', 3.8)
        S('Red', 5, 5.0, 9.15, 0.45, 0.45, 0.2, '#FF4A3A')
        S('Yellow', 5, 4.3, 9.15, 0.45, 0.45, 0.2, '#FFD040')
    elif style == 'battunnel':       # 터널 입구와 거꾸로 매달린 박쥐
        for x in (-3.8, 3.8):
            B('Jamb%d' % int(x * 10), x, 9.2, 1.8, 1.4, 4.0, '#6E5E6A', col=True, cap='#8A7A86')
        for i, (x, y) in enumerate(((-3.0, 4.4), (-1.6, 5.2), (0, 5.5), (1.6, 5.2), (3.0, 4.4))):
            S('Arch%d' % i, x, y, 9.2, 2.2, 1.3, 1.5, '#7A6A76')
        B('Dark', 0, 9.8, 6.0, 0.3, 4.6, '#0E0814')
        for i, (x, y) in enumerate(((-6.6, 5.6), (-5.0, 6.4), (5.2, 6.2), (6.8, 5.4), (0.2, 3.9))):
            S('Bat%d' % i, x, y, 8.6, 0.55, 0.8, 0.45, '#2A1C38')
            for side in (-1, 1):
                S('Wing%d_%d' % (i, side), x + side * 0.55, y + 0.1, 8.65, 0.8, 0.45, 0.15, '#3E2A52')
                S('Eye%d_%d' % (i, side), x + side * 0.12, y - 0.2, 8.34, 0.1, 0.1, 0.08, '#FF4040')
    elif style == 'seacliff':        # 등대
        S('Base', 0, 0.4, 10, 6.4, 2.2, 3.0, '#8A6A52', True)
        for i in range(5):
            C('Tower%d' % i, 0, 1.8 + i * 1.1, 10, 2.4 - i * 0.2, 1.1, '#E8504A' if i % 2 else '#F8F4EC', i == 0)
        C('Deck', 0, 6.85, 10, 2.2, 0.2, '#4A4A52')
        S('Lamp', 0, 7.45, 10, 1.1, 1.1, 1.1, '#FFE870')
        S('Roof', 0, 8.15, 10, 1.7, 0.8, 1.7, '#C8403A')
        for i, x in enumerate((-9, -7.6, -6.2, 6.2, 7.6, 9)):
            B('Fence%d' % i, x, 8.6, 0.25, 0.25, 1.3, '#8F6436', col=True)
        for i, x in enumerate((-7.6, 7.6)):
            B('Rope%d' % i, x, 8.6, 3.0, 0.1, 1.15, '#E8D4A0', 1.0)
    elif style == 'rocky':           # 갯바위에 얹힌 난파선 조각
        for i, (x, y, r) in enumerate(((-4.2, 0.6, 3.0), (-1.4, 0.5, 2.4), (3.6, 0.8, 3.2))):
            S('Rock%d' % i, x, y, 9.6, r * 1.3, r * 0.8, r, '#7A7E8A' if i % 2 else '#696D7A', True)
        B('Hull', 0.6, 8.8, 7.0, 1.4, 2.6, '#8A5A3A', 1.0, rotY=6, cap='#A8744A')
        B('Keel', 0.6, 8.7, 5.4, 1.2, 1.0, '#6B4430', 0.3, rotY=6)
        C('Mast', 0.2, 4.4, 9.2, 0.35, 4.0, '#6B4A2E')
        B('Sail', 1.4, 9.2, 2.2, 0.12, 6.0, '#F0E8D4', 3.6)
        for i, x in enumerate((-7.6, 7.2)):
            S('Star%d' % i, x, 0.25, 7.6, 1.0, 0.35, 1.0, '#FF8A50')
    elif style == 'wavehill':        # 풍향계가 있는 언덕과 파라솔
        S('Hill', 0, -0.4, 10, 11, 3.6, 3.4, '#6EB054', True)
        C('Pole', 0, 2.8, 9.4, 0.25, 2.6, '#8F6436')
        for i, (dx, dy) in enumerate(((0.75, 0), (-0.75, 0), (0, 0.75), (0, -0.75))):
            B('Vane%d' % i, dx, 9.1, 1.2 if dx else 0.35, 0.12, 4.1 + dy + (0.18 if dx else 0.6), '#F8F4EC', 4.1 + dy - (0.18 if dx else 0.6))
        S('Hub', 0, 4.1, 8.95, 0.45, 0.45, 0.3, '#E8504A')
        for i, (x, c) in enumerate(((-7, '#E8504A'), (7, '#3F8FE0'))):
            C('Umbrella%d' % i, x, 1.4, 8.4, 0.18, 2.8, '#E8E0D0')
            S('Canopy%d' % i, x, 2.9, 8.4, 3.0, 1.0, 2.4, c)
    elif style == 'northroad':       # 리스항구로 가는 이정표, 짐수레, 통
        B('SignPost', -3.4, 8.6, 0.35, 0.35, 3.4, '#7A5234', col=True)
        B('SignA', -2.6, 8.4, 2.4, 0.18, 3.2, '#E8C060', 2.5, cap='#F4D880')
        B('SignB', -4.1, 8.4, 2.0, 0.18, 2.3, '#D8A850', 1.7)
        B('Cart', 2.2, 8.8, 4.0, 1.6, 1.8, '#A8744A', 0.8, col=True, cap='#C9985E')
        for i, x in enumerate((0.8, 3.6)):
            S('Wheel%d' % i, x, 0.75, 7.85, 1.4, 1.4, 0.3, '#5E3E28')
            S('Hub%d' % i, x, 0.75, 7.68, 0.4, 0.4, 0.15, '#C9985E')
        for i, x in enumerate((1.4, 2.8)):
            S('Sack%d' % i, x, 2.3, 8.8, 1.4, 1.1, 1.2, '#D8C49A')
        for i, x in enumerate((6.2, 7.6)):
            C('Barrel%d' % i, x, 0.8, 8.4, 1.2, 1.6, '#9C6A44', True)
    elif style == 'sewer':           # 초록 웅덩이와 쇠창살
        S('Pool', 0, 0.05, 8.2, 11, 0.3, 3.4, '#5AC878')
        for i, (x, y, r) in enumerate(((-2.8, 0.35, 0.7), (-0.6, 0.3, 0.45), (1.8, 0.45, 0.9), (3.4, 0.3, 0.4))):
            S('Foam%d' % i, x, y, 7.6, r, r * 0.7, r, '#A8F0B8')
        B('Frame', 0, 10.2, 7.0, 0.6, 5.2, '#3A4A40', col=True, cap='#56705E')
        B('Hole', 0, 9.85, 5.6, 0.1, 4.6, '#08100A', 0.6)
        for i in range(7):
            B('Bar%d' % i, -2.4 + i * 0.8, 9.7, 0.18, 0.18, 4.6, '#8A948A', 0.6)
    elif style == 'depot':           # 차고에 서 있는 낡은 열차
        for x in (-8.4, 0, 8.4):
            B('Column%d' % int(x), x, 9.9, 0.6, 0.6, 5.2, '#6E625A', col=True)
        B('Roof', 0, 9.8, 18.4, 2.2, 5.9, '#7A4E40', 5.2, cap='#9A6A56')
        train('CarA', -4.2, 8.8, '#5E7A8A')
        train('CarB', 4.2, 8.8, '#8A5A46')
        B('Coupler', 0, 8.8, 2.0, 0.3, 1.6, '#3A3230', 1.3)
    elif style == 'foam':            # 물거품이 솟는 웅덩이와 산호
        S('Pool', 0, 0.05, 8.4, 10, 0.3, 3.2, '#4FC8E0')
        bubbles('Big', ((-2.2, 1.6, 8.6, 2.0), (0.6, 3.2, 8.8, 2.8), (2.8, 1.4, 8.4, 1.4), (-0.4, 5.6, 8.8, 1.2), (-4.6, 3.6, 9.0, 0.9), (4.6, 4.4, 9.0, 1.1)))
        for k, (x, c) in enumerate(((-6.8, '#FF7A9A'), (6.8, '#FF9A50'))):
            for i, (dx, h) in enumerate(((-0.6, 1.8), (0, 2.8), (0.7, 2.1))):
                C('Coral%d_%d' % (k, i), x + dx, h / 2, 8.8, 0.45, h, c, i == 1)
                S('CoralTip%d_%d' % (k, i), x + dx, h, 8.8, 0.7, 0.7, 0.6, c)
    return out
N['landmark'] = landmark

def add_town_portal(town, entry):
    """마을 파일의 모양을 두고 서부 길 포탈 하나를 더하거나 고친다."""
    path = os.path.join(N['MAPS'], town + '.json')
    text = open(path, encoding='utf-8-sig', newline='').read()
    data = json.loads(text)
    data['portals'] = [p for p in data['portals'] if p['target'] != entry['target']] + [entry]
    s = text.index('"portals"'); b = text.index('[', s); depth = 0
    for i in range(b, len(text)):
        depth += {'[': 1, ']': -1}.get(text[i], 0)
        if depth == 0: break
    body = '[\r\n' + ',\r\n'.join('    ' + json.dumps(p, ensure_ascii=False) for p in data['portals']) + '\r\n  ]'
    open(path, 'w', encoding='utf-8', newline='').write(text[:b] + body + text[i + 1:])

rows = list(csv.reader(open(N['TABLE'], encoding='utf-8-sig')))
kind_of = {m['name']: m['kind'] for m in json.load(open(os.path.join(N['ROOT'], 'Assets', 'Resources', 'Game', 'monsters.json'), encoding='utf-8-sig'))['monsters']}
table_kinds = {r[2]: [kind_of[n.strip()] for n in r[5].split(',')] for r in rows[1:] if r[2] in ID}

henesys, forest = N['henesys'], N['forest']
parents = {p for p, _ in BRANCHES}
for index, (mid, name, style, total) in enumerate(FIELDS):
    seed = 200 + index
    N['save'](mid, dict(id=mid, name=name, halfWidth=46, halfDepth=10, spawnX=-38, spawnZ=0, backWall=henesys.get('backWall', True),
                        theme=N['theme'](seed, style), pieces=N['pieces'](seed, style), props=N['props'](seed, style),
                        potionChance=forest.get('potionChance', 0), potions=forest.get('potions', []), etcChance=0, etc='',
                        monsters=N['spawns'](seed, table_kinds[name], total, mid in parents), portals=portals[mid], npcs=[]))

add_town_portal('kerning', portal(MAIN[0], TOWN_X, TOWN_Z, -38, 0, '#4FE0C0', True))
add_town_portal('lith', portal(MAIN[-1], TOWN_X, TOWN_Z, 38, 0, '#4FE0C0', True))

for r in rows[1:]:
    if r[2] in ID:
        r[7], r[8] = '구현', ID[r[2]]
with open(N['TABLE'], 'w', encoding='utf-8-sig', newline='') as f:
    csv.writer(f).writerows(rows)
print('완료', len(FIELDS))
