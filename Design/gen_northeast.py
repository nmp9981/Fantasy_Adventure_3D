# 동북 산길 19곳(엘리니아 → 페리온)을 만든다. 실행: python -I Design/gen_northeast.py
import json, os, random, csv

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
MAPS = os.path.join(ROOT, 'Assets', 'Resources', 'Maps')
TABLE = os.path.join(ROOT, 'Design', 'world_maps.csv')

def load(i): return json.load(open(os.path.join(MAPS, i + '.json'), encoding='utf-8-sig'))
def save(i, d):
    with open(os.path.join(MAPS, i + '.json'), 'w', encoding='utf-8', newline='\r\n') as f:
        json.dump(d, f, ensure_ascii=False, indent=1)

# 이름, 모양, 마릿수. 본길은 순서대로 n01~n12, 갈림길은 n13~n19
MAIN_FIELDS = [
    ('정글 오르막', 'jungle', 12), ('푸른갓 비탈', 'bluecap', 12), ('뿌리 계단', 'roots', 11), ('돌무더기 길', 'rubble', 10),
    ('멧돼지 황야', 'waste', 10), ('붉은 눈 협곡', 'canyon', 10), ('바위 그늘길', 'shade', 10), ('불꽃 갈기 언덕', 'fire', 10),
    ('모래바람 고개', 'sand', 10), ('토템 언덕길', 'totem', 8), ('무너진 발굴지', 'dig', 9), ('페리온 동쪽 절벽', 'cliff', 9),
]
BRANCH_FIELDS = [
    ('푸른갓 동굴', 'bluecave', 14), ('멧돼지 우리터', 'pen', 12), ('강철 멧돼지 평원', 'iron', 9), ('잿빛 분지', 'ash', 10),
    ('발굴지 지하층', 'under', 7), ('돌거인 채석장', 'quarry', 5), ('검은 돌 채석장', 'blackquarry', 5),
]
FIELDS = [('n%02d' % (i + 1),) + f for i, f in enumerate(MAIN_FIELDS + BRANCH_FIELDS)]
ID = {name: mid for mid, name, _, _ in FIELDS}
NAMES = {mid: name for mid, name, _, _ in FIELDS}
NAMES.update(forest='엘리니아', plateau='페리온')

MAIN = [ID[n] for n, _, _ in MAIN_FIELDS]
BRANCHES = [(ID['푸른갓 비탈'], ID['푸른갓 동굴']), (ID['멧돼지 황야'], ID['멧돼지 우리터']),
            (ID['불꽃 갈기 언덕'], ID['잿빛 분지']), (ID['무너진 발굴지'], ID['발굴지 지하층'])]
DEEPER = [(ID['멧돼지 우리터'], ID['강철 멧돼지 평원']), (ID['발굴지 지하층'], ID['돌거인 채석장']), (ID['돌거인 채석장'], ID['검은 돌 채석장'])]

def portal(target, x, z, ax, az, color, flat=False):
    return dict(name='Portal_To_' + target, x=x, z=z, target=target, label=NAMES[target] + '(으)로',
                arrivalX=ax, arrivalY=1.1, arrivalZ=az, color=color, flat=flat)

LEFT, RIGHT, SIDE = '#4FD0FF', '#99FF99', '#FFE066'
portals = {mid: [] for mid, *_ in FIELDS}
for a, b in list(zip(MAIN, MAIN[1:])) + DEEPER:
    portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    portals[b].append(portal(a, -44, 0, 38, 0, LEFT))
portals[MAIN[0]].append(portal('forest', -44, 0, 38, 0, LEFT))
portals[MAIN[-1]].append(portal('plateau', 44, 0, -38, 0, RIGHT))
for parent, child in BRANCHES:
    portals[parent].append(portal(child, 0, 6, -38, 0, SIDE, True))
    portals[child].append(portal(parent, -44, 0, 0, 3, LEFT))

henesys, forest, perion = load('henesys'), load('forest'), load('plateau')

# 바닥, 무늬, 길, 뒤 벽, 벽 덮개, 하늘('' = 기본), 안개(시작, 끝) 또는 None, 햇빛
LOOK = {
    'jungle':      ('#4E9A3A', '#63B048', '#A8804E', None, None, '', None, '#FFF0CC'),
    'bluecap':     ('#5FAE6A', '#7CC583', '#C2A06A', '#3F6E66', '#5FA8A0', '#BFE8F4', None, '#F0F8FF'),
    'roots':       ('#6E8F3E', '#86A84E', '#B08A55', '#6B4A2E', '#7FA84A', '#C8E4D0', (24, 66), '#FFEFC0'),
    'rubble':      ('#9A9A62', '#AEAE74', '#C9AC78', '#7E7468', '#9DAA66', '', None, '#FFF2D6'),
    'waste':       ('#D7A862', '#E6BC7A', '#F2D39C', '#A8663E', '#D9A26F', '#FFE2B8', None, '#FFE6B0'),
    'canyon':      ('#C87A52', '#D9916A', '#E8B488', '#8E3F30', '#C4684A', '#F6C9A8', (26, 70), '#FFD0A0'),
    'shade':       ('#A88A6A', '#BA9C7C', '#D2B48E', '#5E4A42', '#8A7060', '#C9C2D0', (20, 58), '#D8D0E8'),
    'fire':        ('#B8583A', '#D0704A', '#E8A470', '#6E2E22', '#D4602E', '#FFB27A', (26, 70), '#FFB060'),
    'sand':        ('#E0BC78', '#EDD094', '#F6E0AE', '#B8864E', '#E0B87A', '#EAD6A8', (14, 46), '#FFE4A8'),
    'totem':       ('#D29458', '#E2A86E', '#F2CC92', '#8E5236', '#D9A26F', '#FFD8A8', None, '#FFDCA0'),
    'dig':         ('#B99A70', '#CAAC84', '#DCC49C', '#806244', '#B0946A', '', None, '#FFF0D0'),
    'cliff':       ('#E0A066', '#EBB47C', '#F7CF93', '#9C533B', '#D9A26F', '#BEE4FF', None, '#FFF0C8'),
    'bluecave':    ('#3E5A6E', '#4C6E84', '#7A8696', '#23303E', '#3C6A86', '#141E2C', (20, 60), '#9CC8FF'),
    'pen':         ('#C9A060', '#D8B476', '#E8CC94', '#8A5A3A', '#C9985E', '#FFE0B8', None, '#FFE6B0'),
    'iron':        ('#9C9284', '#AEA494', '#C6BBA6', '#5C5650', '#8E867A', '#C6CCD4', (26, 70), '#E8ECF4'),
    'ash':         ('#7C7474', '#8E8686', '#A89E98', '#3E3A40', '#6E666C', '#8A8290', (16, 50), '#D8C8D8'),
    'under':       ('#6E5844', '#806852', '#9A8064', '#382A22', '#5E4A38', '#1E1610', (20, 58), '#FFD090'),
    'quarry':      ('#A7A49C', '#B8B5AD', '#CCC8BC', '#6E6C68', '#989690', '#CFE0EC', None, '#F4F4FF'),
    'blackquarry': ('#5E5A66', '#6E6A78', '#8A8490', '#2A2632', '#4E4858', '#4A4460', (22, 62), '#C8B8FF'),
}

def theme(index, style):
    ground, patch, path, _, _, sky, fog, sun = LOOK[style]
    out = dict(henesys['theme'])
    out.update(ground=ground, patch=patch, path=path, sky=sky, sunColor=sun, patchSeed=90 + index,
               pathPhase=round(index * 1.3, 2), pathAmp=round(1.2 + (index % 4) * 0.3, 2),
               tufts={'jungle': 220, 'bluecap': 160, 'roots': 150, 'rubble': 90}.get(style, 30),
               clouds=0 if sky else 7, fog=bool(fog))
    if fog: out.update(fogColor=sky, fogStart=fog[0], fogEnd=fog[1])
    return out

def box(name, x, z, sx, sz, top, color, bottom=0, collider=False, cap=None, **more):
    d = dict(kind='box', name=name, x=x, z=z, sx=sx, sz=sz, bottom=bottom, top=top, color=color, collider=collider)
    if cap: d.update(cap=cap, capHeight=0.25)
    d.update(more)
    return d

def shape(kind, name, x, y, z, sx, sy, sz, color, collider=False):
    return dict(kind=kind, name=name, x=x, y=y, z=z, sx=sx, sy=sy, sz=sz, color=color, collider=collider)

cliffs = [p for p in perion['pieces'] if p['name'].startswith('Cliff')]
trunks = [p for p in forest['pieces'] if p['name'] in ('TrunkWall', 'Canopy', 'GiantTrunkL', 'GiantTrunkR', 'GiantCanopyL', 'GiantCanopyR')]

def landmark(style):
    """맵마다 가운데 뒤쪽에 두는 하나뿐인 지형물."""
    out = []
    S = lambda n, x, y, z, sx, sy, sz, c, col=False: out.append(shape('sphere', n, x, y, z, sx, sy, sz, c, col))
    C = lambda n, x, y, z, d, h, c, col=False: out.append(shape('cylinder', n, x, y, z, d, h / 2, d, c, col))
    B = lambda n, x, z, sx, sz, top, c, bottom=0, col=False, **m: out.append(box(n, x, z, sx, sz, top, c, bottom, col, **m))

    def rocks(n, spots, colors, z=9):
        for i, (x, y, r) in enumerate(spots):
            S('%s%d' % (n, i), x, y, z, r * 1.25, r * 0.85, r, colors[i % len(colors)], y - r * 0.4 < 0.3)

    def cap(n, x, z, size, color, dot='#DDF4FF'):
        C(n + 'Stem', x, size * 0.6, z, size * 0.6, size * 1.2, '#EDE6D0', True)
        S(n + 'Cap', x, size * 1.45, z, size * 2.2, size, size * 1.6, color)
        for i, (dx, dy) in enumerate(((-0.55, 0.15), (0.1, 0.35), (0.6, 0.05))):
            S('%sDot%d' % (n, i), x + dx * size, size * 1.45 + dy * size, z - size * 0.72, size * 0.3, size * 0.22, size * 0.16, dot)

    def skull(n, x, y, z, s):
        S(n + 'Head', x, y, z, s * 1.3, s, s, '#F2E8D0')
        S(n + 'EyeL', x - s * 0.28, y, z - s * 0.48, s * 0.26, s * 0.3, s * 0.1, '#3A2A20')
        S(n + 'EyeR', x + s * 0.28, y, z - s * 0.48, s * 0.26, s * 0.3, s * 0.1, '#3A2A20')
        for i, dx in enumerate((-0.8, 0.8)):
            S('%sHorn%d' % (n, i), x + dx * s, y + s * 0.4, z, s * 0.7, s * 0.25, s * 0.25, '#D8CCB0')

    if style == 'jungle':            # 올라가는 나무 계단
        for i in range(6):
            B('Stair%d' % i, -5 + i * 2.0, 8.6, 1.9, 2.0, 0.6 + i * 0.7, '#A8804E', i * 0.7, col=i < 2, cap='#C9A066')
            B('StairPost%d' % i, -5 + i * 2.0, 9.4, 0.3, 0.3, 0.1 + i * 0.7, '#6B4A2E')
    elif style == 'bluecap':         # 큰 파란 버섯
        cap('Big', 4.5, 9, 2.5, '#3F8FE0')
        cap('Mid', -1.5, 8.6, 1.5, '#5FB0F0')
        cap('Small', -5.5, 8, 1.0, '#2F6FC0')
    elif style == 'roots':           # 뿌리가 얽힌 계단
        C('RootTrunk', 0, 4.0, 9.6, 3.4, 8, '#7A5234', True)
        for i, (x, y, w) in enumerate(((-5.5, 0.5, 4), (-3.6, 1.4, 3.4), (-1.8, 2.4, 3), (2.2, 1.8, 3.2), (4.4, 0.9, 3.8), (6.4, 0.3, 3))):
            S('Root%d' % i, x, y, 8.6, w, 0.8, 1.2, '#8A5F38' if i % 2 else '#9A6E42', y < 0.6)
    elif style == 'rubble':          # 돌무더기
        rocks('Pile', ((-4, 0.9, 2.6), (-1.6, 1.0, 2.8), (1.2, 0.9, 2.4), (3.8, 0.7, 2.0), (-2.6, 2.6, 2.0), (0.2, 2.7, 2.2), (-1.2, 4.0, 1.5)), ('#8F8578', '#A89C8C', '#77706A'))
    elif style == 'waste':           # 짐승의 해골과 갈비뼈
        skull('Big', -3, 1.2, 8.4, 2.2)
        for i in range(5):
            x = 0.4 + i * 1.3
            C('Rib%d' % i, x, 1.3 - abs(i - 2) * 0.2, 9, 0.28, 2.6 - abs(i - 2) * 0.4, '#EDE2C8')
            S('RibTop%d' % i, x, 2.6 - abs(i - 2) * 0.4, 8.7, 0.3, 0.3, 0.9, '#EDE2C8')
        B('Spine', 3.0, 9.2, 6.4, 0.3, 0.35, '#E2D6BA')
    elif style == 'canyon':          # 붉은 눈이 박힌 바위 기둥
        for k, (x, h) in enumerate(((-6, 5.2), (0, 6.6), (6, 4.4))):
            for i in range(int(h)):
                w = 2.6 - i * 0.22
                C('Spire%d_%d' % (k, i), x, i + 0.5, 9.2, w, 1.0, '#A4503A' if i % 2 else '#8E3F30', i == 0)
            S('EyeL%d' % k, x - 0.35, h - 1.4, 8.3, 0.4, 0.3, 0.2, '#FF3030')
            S('EyeR%d' % k, x + 0.35, h - 1.4, 8.3, 0.4, 0.3, 0.2, '#FF3030')
    elif style == 'shade':           # 튀어나온 바위 지붕
        for x in (-4.5, 4.5):
            for i in range(3):
                S('Leg%d_%d' % (int(x), i), x, 0.8 + i * 1.3, 9.4, 2.4, 1.8, 1.8, '#6E5A50', i == 0)
        for i, (x, w) in enumerate(((-3, 5.5), (0.5, 7), (3.5, 5))):
            S('Roof%d' % i, x, 4.6 + (i % 2) * 0.4, 8.8, w, 1.6, 3.0, '#5E4A42' if i != 1 else '#7A6458')
    elif style == 'fire':            # 화톳불과 불길
        for x in (-5, 0, 5):
            for i in range(5):
                S('Coal%d_%d' % (x, i), x - 1.0 + i * 0.5, 0.2, 8.4, 0.7, 0.45, 0.6, '#4A2A22')
            for i, (dx, y, r, c) in enumerate(((0, 0.9, 1.3, '#FF6A20'), (-0.35, 1.6, 0.8, '#FF9A20'), (0.3, 1.9, 0.65, '#FFD040'), (0, 2.6, 0.4, '#FFE880'))):
                S('Flame%d_%d' % (x, i), x + dx, y, 8.4 - i * 0.05, r, r * 1.35, r * 0.8, c)
    elif style == 'sand':            # 모래 언덕과 선인장
        S('DuneL', -6, -0.3, 9.6, 9, 3.0, 3, '#EDCB86', True)
        S('DuneR', 5, -0.6, 9.8, 11, 4.0, 3, '#E2BC74', True)
        for k, (x, h) in enumerate(((-2.2, 3.6), (1.2, 2.6))):
            C('Cactus%d' % k, x, h / 2, 8.2, 0.9, h, '#4F9A4A', True)
            S('CactusTop%d' % k, x, h, 8.2, 0.9, 0.9, 0.9, '#4F9A4A')
            for side in (-1, 1):
                y = h * (0.55 if side < 0 else 0.7)
                B('Arm%d_%d' % (k, side), x + side * 0.65, 8.2, 0.8, 0.45, y, '#4F9A4A', y - 0.4)
                B('ArmUp%d_%d' % (k, side), x + side * 1.0, 8.2, 0.45, 0.45, y + 1.0, '#5FAE58', y - 0.4)
    elif style == 'totem':           # 토템 셋
        for k, (x, n) in enumerate(((-4.5, 3), (0, 4), (4.5, 3))):
            for i in range(n):
                y = 0.65 + i * 1.3
                B('T%d_%d' % (k, i), x, 8.8, 1.5, 1.2, y + 0.65, ('#C8553D', '#D89E42', '#3E8E8A', '#8E5236')[(i + k) % 4], y - 0.65, col=i == 0)
                S('TL%d_%d' % (k, i), x - 0.35, y + 0.15, 8.15, 0.3, 0.3, 0.15, '#FFF4D0')
                S('TR%d_%d' % (k, i), x + 0.35, y + 0.15, 8.15, 0.3, 0.3, 0.15, '#FFF4D0')
                B('TM%d_%d' % (k, i), x, 8.15, 0.8, 0.1, y - 0.2, '#3A2016', y - 0.4)
            B('TW%d' % k, x, 9, 3.4, 0.3, n * 1.3 - 0.2, '#E8B46E', n * 1.3 - 0.6)
    elif style == 'dig':             # 발굴 비계
        for i, x in enumerate((-5, -1.7, 1.7, 5)):
            B('Pole%d' % i, x, 8.6, 0.3, 0.3, 5.0, '#8F6436', col=True)
        for i, y in enumerate((2.2, 4.0)):
            B('Scaffold%d' % i, 0, 8.6, 10.6, 1.4, y, '#C98A4B', y - 0.2)
        for i, x in enumerate((-3.4, 0.6, 3.2)):
            C('Jar%d' % i, x, 2.6, 8.4, 0.8, 0.8, '#B06A44')
        S('Fossil', 0, 0.5, 8, 2.6, 1.0, 1.0, '#E8DCC0', True)
    elif style == 'cliff':           # 층진 절벽과 밧줄
        for i, (w, c) in enumerate(((13, '#8A4632'), (10.5, '#A45A3E'), (8, '#B86E4A'), (5, '#C8845A'))):
            B('Ledge%d' % i, -1 + i * 0.8, 9.2, w, 1.8, (i + 1) * 1.5, c, i * 1.5, col=i == 0, cap='#E8B47C')
        for i, x in enumerate((-3.2, 3.6)):
            B('Rope%d' % i, x, 8.0, 0.14, 0.14, 4.4, '#E8D4A0', 0.2)
    elif style == 'bluecave':        # 빛나는 버섯과 종유석
        cap('GlowA', -4, 9, 1.8, '#4FC8FF', '#FFFFFF')
        cap('GlowB', 3.6, 8.6, 1.3, '#7AA0FF', '#FFFFFF')
        for i, x in enumerate((-10, -6, -1, 2, 7, 11)):
            for j in range(3):
                C('Stal%d_%d' % (i, j), x, 8.6 - j * 0.7 - (i % 2) * 0.6, 9, 1.3 - j * 0.4, 0.7, '#5A7A90')
    elif style == 'pen':             # 나무 우리
        B('PenRail', 0, 8, 13, 0.2, 1.1, '#C98A4B', 0.85)
        B('PenRail2', 0, 8, 13, 0.2, 0.6, '#B57A40', 0.4)
        B('PenPost', -6.5, 8, 0.4, 0.4, 1.6, '#8F6436', repeat=9, stepX=1.625)
        B('PenShed', 0, 9.5, 5, 1.4, 2.6, '#8A5A3A', col=True)
        B('PenRoof', 0, 9.3, 6.2, 2.2, 3.2, '#D8B466', 2.6)
    elif style == 'iron':            # 버려진 갑옷 더미와 창
        for i, (x, y, r) in enumerate(((-2.4, 0.6, 1.8), (0, 0.9, 2.4), (2.4, 0.5, 1.6), (-0.8, 2.1, 1.4))):
            S('Scrap%d' % i, x, y, 8.8, r, r * 0.8, r * 0.8, '#8E96A4' if i % 2 else '#6E7684', y < 1)
        for i, x in enumerate((-4.6, -3.6, 3.6, 4.6)):
            C('Spear%d' % i, x, 1.9, 9, 0.18, 3.8, '#6B4A2E')
            S('SpearTip%d' % i, x, 4.1, 9, 0.35, 0.8, 0.2, '#D8DEE8')
    elif style == 'ash':             # 타 버린 나무와 화산
        for i, w in enumerate((11, 8.6, 6.2, 3.8)):
            C('Volcano%d' % i, 2, 0.6 + i * 1.2, 11, w, 1.2, '#4A424A')
        S('Lava', 2, 5.0, 10.8, 3.2, 0.7, 2.0, '#FF6A30')
        for i, (x, y) in enumerate(((1.6, 6.0), (2.8, 6.9), (1.9, 7.8))):
            S('Smoke%d' % i, x, y, 10.8, 1.2 + i * 0.5, 0.9 + i * 0.35, 1.0, '#9A929A')
        for k, x in enumerate((-7, -4.4)):
            C('Burnt%d' % k, x, 1.6, 8.6, 0.6, 3.2, '#2E2628', True)
            B('BurntB%d' % k, x + 0.6, 8.6, 1.2, 0.2, 2.6, '#2E2628', 2.35)
    elif style == 'under':           # 갱도 버팀목과 등불
        for x in (-6, 0, 6):
            for side in (-2.2, 2.2):
                B('Beam%d_%d' % (x, int(side * 10)), x + side, 9, 0.6, 0.6, 4.6, '#8F6436', col=True)
            B('Lintel%d' % x, x, 9, 5.6, 0.8, 5.3, '#A8804E', 4.6)
            S('Lamp%d' % x, x, 4.0, 8.4, 0.7, 0.8, 0.7, '#FFD860')
        B('Cart', 0, 7.8, 2.4, 1.2, 1.3, '#6E6660', 0.4, col=True)
        rocks('Ore', ((-0.5, 1.5, 0.8), (0.4, 1.6, 0.9)), ('#FFD040', '#B9C0CC'), 7.8)
    elif style == 'quarry':          # 깎다 만 돌덩이와 거인 머리
        for i, (x, sx, top, bottom) in enumerate(((-6, 3.2, 1.8, 0), (-5.4, 2.4, 3.4, 1.8), (6, 3.6, 2.2, 0), (6.6, 2.2, 3.6, 2.2))):
            B('Block%d' % i, x, 9, sx, 1.8, top, '#C2BEB4' if i % 2 else '#A7A49C', bottom, col=bottom == 0, cap='#DCD8CE')
        S('Head', 0, 1.9, 9.4, 4.6, 4.0, 3.0, '#9A968E', True)
        B('Brow', 0, 7.85, 3.4, 0.2, 3.0, '#6E6C68', 2.6)
        S('EyeL', -0.9, 2.3, 7.95, 0.6, 0.45, 0.2, '#4FD0FF')
        S('EyeR', 0.9, 2.3, 7.95, 0.6, 0.45, 0.2, '#4FD0FF')
    elif style == 'blackquarry':     # 검은 수정 기둥
        for i, (x, h, w) in enumerate(((-6, 3.0, 1.1), (-4.4, 5.0, 1.3), (-2.8, 2.4, 0.9), (2.6, 3.6, 1.0), (4.4, 6.0, 1.4), (6.2, 2.8, 1.0))):
            B('Crystal%d' % i, x, 9, w, w, h, '#3A2E55', col=True, rotY=45)
            B('Glow%d' % i, x, 9, w * 0.6, w * 0.6, h + 0.6, '#B070FF', h, rotY=45)
        S('Core', 0, 2.4, 9, 1.8, 2.6, 1.6, '#C890FF')
        S('CoreBase', 0, 0.5, 9, 3.4, 1.4, 2.2, '#2A2632', True)
    return out

def mix(a, b, t):
    return '#' + ''.join('%02X' % round(int(a[i:i + 2], 16) * (1 - t) + int(b[i:i + 2], 16) * t) for i in (1, 3, 5))

# 맵의 뒤 배경 모양
BACKDROP = {
    'waste': 'strata', 'cliff': 'strata', 'totem': 'mesa',
    'canyon': 'columns', 'shade': 'overhang', 'iron': 'columns',
    'sand': 'dunes', 'bluecap': 'hills', 'roots': 'hills', 'rubble': 'boulders',
    'fire': 'spires', 'ash': 'spires', 'blackquarry': 'spires',
    'bluecave': 'cave', 'under': 'cave', 'dig': 'terrace', 'quarry': 'terrace', 'pen': 'palisade',
}

def backdrop(index, style):
    """낮은 충돌 벽, 지형별 앞 배경, 옅은 색의 먼 산으로 뒤를 만든다."""
    rng = random.Random(1100 + index)
    wall, cap, sky = LOOK[style][3], LOOK[style][4], LOOK[style][5] or '#BFE6FF'
    dark, light = mix(wall, '#000000', 0.18), mix(wall, '#FFFFFF', 0.14)
    kind = BACKDROP[style]
    out = [box('BackBase', 0, 12.8, 104, 3, 2.4, dark, collider=True, cap=cap)]
    B = lambda n, x, z, sx, sz, top, c, bottom=0, **m: out.append(box(n, round(x, 2), z, round(sx, 2), sz, round(top, 2), c, round(bottom, 2), **m))
    S = lambda n, x, y, z, sx, sy, sz, c: out.append(shape('sphere', n, round(x, 2), round(y, 2), z, round(sx, 2), round(sy, 2), round(sz, 2), c))
    C = lambda n, x, y, z, d, h, c: out.append(shape('cylinder', n, round(x, 2), round(y, 2), z, round(d, 2), round(h / 2, 2), round(d, 2), c))
    U = rng.uniform

    if kind == 'strata':                       # 색 띠가 있는 층층 바위, 사이에 틈
        bands = (wall, light, dark, wall, light)
        x, k = -52.0, 0
        while x < 52:
            w, n = U(9, 17), rng.randint(3, 5)
            for i in range(n):
                B('Band%d_%d' % (k, i), x + w / 2 + U(-0.4, 0.4), 14.5, w - i * U(0.6, 1.4), 3, (i + 1) * 1.25, bands[i], i * 1.25)
            B('BandCap%d' % k, x + w / 2, 14.5, max(2, w - n * 1.2), 3, n * 1.25 + 0.3, cap, n * 1.25)
            x += w + U(1.5, 4); k += 1
    elif kind == 'mesa':                       # 따로 선 탁자 바위
        for k, x in enumerate(range(-44, 45, 14)):
            h, w = U(3.5, 7.5), U(5, 8)
            B('Mesa%d' % k, x + U(-2, 2), 15, w * 0.7, 3, h - 1.2, wall)
            B('MesaTop%d' % k, x + U(-2, 2), 15, w, 3.6, h, light, h - 1.2, cap=cap)
    elif kind == 'columns':                    # 높낮이가 다른 돌기둥 묶음
        x, k = -50.0, 0
        while x < 50:
            d, h = U(2.0, 3.4), U(2.5, 8.0)
            C('Col%d' % k, x, h / 2, 14.5 + (k % 3) * 0.6, d, h, (wall, dark, light)[k % 3])
            C('ColCap%d' % k, x, h + 0.15, 14.5 + (k % 3) * 0.6, d * 1.08, 0.3, cap)
            x += d * U(0.75, 1.05); k += 1
    elif kind == 'overhang':                   # 앞으로 튀어나온 바위 처마
        for k, x in enumerate(range(-46, 47, 11)):
            C('Leg%d' % k, x, 3.0, 15, U(2.2, 3.4), 6, dark)
            S('Shelf%d' % k, x + U(-1.5, 1.5), U(6.0, 7.2), 14, U(9, 13), U(1.8, 2.8), 4.5, wall if k % 2 else light)
    elif kind == 'dunes':                      # 겹친 모래 언덕
        for k, x in enumerate(range(-48, 49, 12)):
            S('Dune%d' % k, x + U(-3, 3), -0.5, 15 + (k % 2) * 2, U(16, 22), U(6, 11), 5, mix(wall, '#FFE9B0', 0.55 if k % 2 else 0.3))
    elif kind == 'hills':                      # 풀 덮인 둥근 바위 언덕
        for k, x in enumerate(range(-48, 49, 11)):
            w, h, hx = U(11, 16), U(7, 13), x + U(-2, 2)
            S('Hill%d' % k, hx, 0, 15.5 + (k % 2) * 1.5, w, h, 5, wall if k % 2 else dark)
            S('HillMoss%d' % k, hx, h * 0.33, 14.9 + (k % 2) * 1.5, w * 0.62, h * 0.34, 4.6, cap)
    elif kind == 'boulders':                   # 큰 바위를 쌓은 벽
        for row, (y, step) in enumerate(((1.6, 5.0), (4.0, 6.5), (6.0, 11.0))):
            x, k = -50.0 + row * 2, 0
            while x < 50:
                r = U(3.4, 5.4) - row * 0.7
                S('Boulder%d_%d' % (row, k), x, y + U(-0.5, 0.6), 14.5 + row * 0.5, r * 1.3, r * 0.85, r, (wall, light, dark)[(k + row) % 3])
                x += step * U(0.8, 1.15); k += 1
    elif kind == 'spires':                     # 뾰족한 바위 숲
        x, k = -50.0, 0
        while x < 50:
            h, w = U(3.0, 9.0), U(2.2, 3.6)
            for i, f in enumerate((1.0, 0.68, 0.4, 0.18)):
                B('Spire%d_%d' % (k, i), x, 14.5 + (k % 2), w * f, w * f, h * (0.4, 0.66, 0.86, 1.0)[i], dark if k % 2 else wall,
                  h * (0, 0.4, 0.66, 0.86)[i], rotY=45)
            if style != 'blackquarry' and k % 3 == 0:
                B('Crack%d' % k, x, 14.5 + (k % 2) - w * 0.72, 0.18, 0.1, h * 0.55, '#FF7A30', 0.3)
            x += w * U(0.9, 1.4); k += 1
    elif kind == 'cave':                       # 울퉁불퉁한 동굴 벽과 천장
        for row, y in enumerate((1.5, 4.2, 7.0, 9.8)):
            x, k = -50.0 + row * 1.7, 0
            while x < 50:
                r = U(4.0, 6.0)
                S('Cave%d_%d' % (row, k), x, y + U(-0.6, 0.6), 15 + U(-0.5, 0.8), r, r * 0.8, 3, (wall, dark, mix(wall, '#000000', 0.34))[(k + row) % 3])
                x += U(3.2, 4.4); k += 1
        for k, x in enumerate(range(-44, 45, 5)):
            h = U(1.0, 2.8)
            for i, f in enumerate((1.0, 0.65, 0.32)):
                C('Drip%d_%d' % (k, i), x + U(-0.1, 0.1), 10.2 - h * (i + 0.5) / 3, 12.6, 1.3 * f, h / 3, light)
    elif kind == 'terrace':                    # 깎아 낸 계단식 채석장
        x, k = -52.0, 0
        while x < 52:
            w, n = U(12, 20), rng.randint(2, 3)
            for i in range(n):
                B('Step%d_%d' % (k, i), x + w / 2 + i * 1.6 * (1 if k % 2 else -1), 13.6 + i * 1.6, w - i * 2.6, 2.2, (i + 1) * 2.0,
                  (dark, wall, light)[i], cap=cap)
            for j in range(3):
                B('Cut%d_%d' % (k, j), x + w * (0.25 + 0.25 * j), 12.4, 0.12, 0.1, 1.9, mix(wall, '#000000', 0.45), 0.2)
            x += w; k += 1
    elif kind == 'palisade':                   # 통나무 울타리 벽
        x, k = -50.0, 0
        while x < 50:
            h = U(3.4, 4.6)
            C('Stake%d' % k, x, h / 2, 13.2, 1.15, h, ('#8A5A3A', '#9C6A44')[k % 2])
            S('StakeTip%d' % k, x, h, 13.2, 1.15, 1.0, 1.15, '#C9985E')
            x += 1.2; k += 1
        B('Binder', 0, 12.5, 104, 0.25, 2.9, '#5E3E28', 2.5)

    # 낮은 벽이 평평한 띠로 보이지 않게 앞과 위에 잔바위를 깐다(울타리 맵은 제외)
    if kind != 'palisade':
        x, k = -50.0, 0
        while x < 50:
            r = U(1.4, 3.2)
            S('Foot%d' % k, x, r * 0.25, 11.2, r * 1.3, r * U(0.8, 1.3), 1.4, (wall, dark, light)[k % 3])
            S('Rim%d' % k, x + U(0.5, 1.5), 2.4, 12.2, U(1.6, 3.4), U(0.6, 1.8), 2.0, (dark, wall)[k % 2])
            x += r * U(0.8, 1.2); k += 1

    # 먼 산: 하늘색을 섞어 흐리게
    if kind != 'cave':
        far = mix(wall, sky, 0.5)
        for k, x in enumerate(range(-48, 49, 16)):
            h, w, fx = U(7, 13), U(9, 15), x + U(-4, 4)
            if kind in ('dunes', 'hills', 'boulders'):
                S('Far%d' % k, fx, 0, 27, w * 1.5, h * 2, 4, far)
            else:
                B('FarBase%d' % k, fx, 27, w, 3, h * 0.6, far)
                B('FarPeak%d' % k, fx + U(-1.5, 1.5), 27, w * 0.55, 3, h, mix(far, sky, 0.2), h * 0.6)
    return out

def pieces(index, style):
    rng = random.Random(700 + index)
    wall, cap = LOOK[style][3], LOOK[style][4]
    if style == 'jungle':
        out = [dict(p) for p in trunks]
    else:
        # 양옆 끝 벽만 페리온의 것을 쓴다
        out = [dict(c, color=mix(wall, '#000000', 0.1), cap=cap, sz=34, top=8) for c in cliffs if c['name'].startswith('CliffEnd')]
        out += backdrop(index, style)
    deck = '#8F6436' if style in ('jungle', 'roots', 'bluecap', 'pen') else cap
    for k, x in enumerate((rng.uniform(-23, -15), rng.uniform(15, 23))):
        out.append(box('Deck%d' % k, round(x, 1), 5.8, 6, 2.6, 0.9 if k == 0 else 0.7, deck, collider=True))
    # 양옆 뒤쪽의 작은 바위(맵 색을 따른다)
    for k, x in enumerate((-33, -28, 29, 34)):
        r = round(rng.uniform(1.1, 2.2), 2)
        out.append(shape('sphere', 'SideRock%d' % k, x, r * 0.3, 8.8, r * 1.4, r, r, wall or '#7E8B72', True))   # 벽 색이 없는 정글은 이끼 바위색
    return out + landmark(style)

def props(index, style):
    s = 800 + index * 10
    path = LOOK[style][2]
    out = [dict(kind='boulder', count={'rubble': 26, 'quarry': 22, 'blackquarry': 18, 'under': 16}.get(style, 8), seed=s, zMax=9.6,
                avoidZ=3.5, minScale=0.35, maxScale=0.75, colors=[LOOK[style][4] or '#7E8B72'])]
    out.append(dict(kind='grass', count={'jungle': 80, 'bluecap': 60, 'roots': 50, 'rubble': 30}.get(style, 8), seed=s + 1, zMax=9.5,
                    colors=[LOOK[style][1], LOOK[style][0]]))
    if style in ('jungle', 'bluecap', 'roots', 'rubble'):
        out.append(dict(kind='tree', count=10, seed=s + 2, xMin=-44, xMax=44, zMin=9.8, zMax=10.8, skipX=8, minScale=0.9, maxScale=1.5,
                        trunkW=0.65, trunkH=1.4, crownY=3.6, crownW=3.2, crownH=3.3, crown2=True,
                        colors=['#7A5234', '#2E7A34', '#3E9B45', '#8BCB3E']))
        out.append(dict(kind='fern', count=30, seed=s + 3, zMax=9.5, avoidZ=2.6, minScale=0.6, maxScale=1.2, colors=['#2E7A34', '#4FA84A']))
    if style == 'jungle':
        out.append(dict(kind='vine', count=24, seed=s + 4, xMin=-44, xMax=44, zMin=8.0, y=11, colors=['#2F7D2A', '#58B83A']))
    if style in ('bluecap', 'bluecave'):
        out.append(dict(kind='mushroom', count=34, seed=s + 5, zMax=9.4, avoidZ=3.2, minScale=0.5, maxScale=1.3,
                        colors=['#3F8FE0', '#5FB0F0', '#8FD0FF']))
    if style in ('bluecave', 'under', 'blackquarry', 'fire'):
        glow = {'bluecave': '#9CE8FFE6', 'under': '#FFD890E6', 'blackquarry': '#D0A0FFE6', 'fire': '#FFA040E6'}[style]
        out.append(dict(kind='firefly', count=34, seed=s + 6, zMin=-6, zMax=9, y=1, y2=6, colors=[glow]))
    return out

def spawns(index, kinds, total, branch_here):
    rng = random.Random(900 + index)
    pool = [kinds[i % len(kinds)] for i in range(total)]
    rng.shuffle(pool)
    out = []
    half = total // 2
    for i, kind in enumerate(pool):
        x = -24 + 48 * i / (total - 1)
        if branch_here:                                   # 가운데 갈림길 도착 지점 둘레는 비운다
            x = -26 + 13 * i / max(1, half - 1) if i < half else 13 + 13 * (i - half) / max(1, total - half - 1)
        out.append(dict(kind=kind, x=round(x, 1), z=round(rng.uniform(-3.5, 2.0), 1)))
    return out

rows = list(csv.reader(open(TABLE, encoding='utf-8-sig')))
kind_of = {m['name']: m['kind'] for m in json.load(open(os.path.join(ROOT, 'Assets', 'Resources', 'Game', 'monsters.json'), encoding='utf-8-sig'))['monsters']}
table_kinds = {r[2]: [kind_of[n.strip()] for n in r[5].split(',')] for r in rows[1:] if r[2] in ID}

parents = {p for p, _ in BRANCHES}
for index, (mid, name, style, total) in enumerate(FIELDS):
    save(mid, dict(id=mid, name=name, halfWidth=46, halfDepth=10, spawnX=-38, spawnZ=0, backWall=henesys.get('backWall', True),
                   theme=theme(index, style), pieces=pieces(index, style), props=props(index, style),
                   potionChance=forest.get('potionChance', 0), potions=forest.get('potions', []), etcChance=0, etc='',
                   monsters=spawns(index, table_kinds[name], total, mid in parents), portals=portals[mid], npcs=[]))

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

retarget('forest', 'plateau', MAIN[0], -38, 0)
retarget('plateau', 'forest', MAIN[-1], 38, 0)

for r in rows[1:]:
    if r[2] in ID:
        r[7], r[8] = '구현', ID[r[2]]
with open(TABLE, 'w', encoding='utf-8-sig', newline='') as f:
    csv.writer(f).writerows(rows)
print('완료', len(FIELDS))
