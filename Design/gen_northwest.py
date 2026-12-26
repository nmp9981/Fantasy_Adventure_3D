# 북서 고원 17곳(페리온 → 커닝시티)을 만든다. 실행: python -I Design/gen_northwest.py
# 동북 산길 생성 도구(gen_northeast.py)의 함수(벽, 먼 산, 몬스터 배치, 마을 포탈)를 그대로 쓴다.
import os, random, csv, json

HERE = os.path.dirname(os.path.abspath(__file__))
source = open(os.path.join(HERE, 'gen_northeast.py'), encoding='utf-8').read()
N = {'__file__': os.path.join(HERE, 'gen_northeast.py')}
exec(source.split('\nrows = list(csv.reader')[0], N)
exec('def retarget' + source.split('\ndef retarget')[1].split("\nretarget('forest'")[0], N)
box, shape, mix, portal = N['box'], N['shape'], N['mix'], N['portal']

# 이름, 모양, 마릿수. 본길은 순서대로 w01~w11, 갈림길은 w12~w17
MAIN_FIELDS = [
    ('페리온 서쪽 벼랑', 'westcliff', 10), ('마른 뿔 평원', 'drought', 10), ('타는 바위 지대', 'burnrock', 10), ('카파 등성이', 'copper', 8),
    ('용의 발자국', 'tracks', 8), ('붉은 비늘 골짜기', 'redvalley', 8), ('녹슨 철길', 'rail', 10), ('폐자재 언덕', 'scrap', 10),
    ('공사장 외곽', 'site', 10), ('원숭이 비계촌', 'scaffold', 11), ('커닝시티 북쪽 입구', 'gate', 10),
]
BRANCH_FIELDS = [
    ('저주의 눈 둥지', 'eyenest', 12), ('드레이크 협곡', 'gorge', 8), ('황소 전사의 터', 'bull', 6), ('창잡이 황소 고원', 'spear', 6),
    ('카고의 사냥터', 'cargo', 7), ('바나나 창고 지붕', 'roof', 12),
]
FIELDS = [('w%02d' % (i + 1),) + f for i, f in enumerate(MAIN_FIELDS + BRANCH_FIELDS)]
ID = {name: mid for mid, name, _, _ in FIELDS}
NAMES = N['NAMES']
NAMES.update({mid: name for mid, name, _, _ in FIELDS})
NAMES.update(kerning='커닝시티')

MAIN = [ID[n] for n, _, _ in MAIN_FIELDS]
BRANCHES = [(ID['마른 뿔 평원'], ID['저주의 눈 둥지']), (ID['용의 발자국'], ID['드레이크 협곡']),
            (ID['붉은 비늘 골짜기'], ID['카고의 사냥터']), (ID['원숭이 비계촌'], ID['바나나 창고 지붕'])]
DEEPER = [(ID['드레이크 협곡'], ID['황소 전사의 터']), (ID['황소 전사의 터'], ID['창잡이 황소 고원'])]

LEFT, RIGHT, SIDE = '#4FD0FF', '#99FF99', '#FFE066'
portals = {mid: [] for mid, *_ in FIELDS}
for a, b in list(zip(MAIN, MAIN[1:])) + DEEPER:
    portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    portals[b].append(portal(a, -44, 0, 38, 0, LEFT))
portals[MAIN[0]].append(portal('plateau', -44, 0, 38, 0, LEFT))
portals[MAIN[-1]].append(portal('kerning', 44, 0, -38, 0, RIGHT))
for parent, child in BRANCHES:
    portals[parent].append(portal(child, 0, 6, -38, 0, SIDE, True))
    portals[child].append(portal(parent, -44, 0, 0, 3, LEFT))

# 바닥, 무늬, 길, 뒤 벽, 벽 덮개, 하늘, 안개, 햇빛
N['LOOK'].update({
    'westcliff': ('#D89A62', '#E8AE76', '#F5CC94', '#9A5540', '#D9A26F', '#CDE8FF', None, '#FFF0C8'),
    'drought':   ('#D8B878', '#E4C88C', '#F0DCA8', '#A8824E', '#D8B878', '#F4E2B8', (26, 70), '#FFE8A8'),
    'burnrock':  ('#8A5A4A', '#A06A54', '#C08A6A', '#4E2E2A', '#B04A2E', '#F0A078', (22, 62), '#FFB878'),
    'copper':    ('#B98A5E', '#C99C6E', '#E0B888', '#7A5A48', '#4FA890', '#D0E8E0', None, '#FFF0D0'),
    'tracks':    ('#9C8468', '#AC9478', '#C8AE8C', '#6A5648', '#A89070', '#C8D0DC', (26, 72), '#F0F0FF'),
    'redvalley': ('#A84A3A', '#BC5A46', '#D8846A', '#6E2420', '#C8503A', '#F4B0A0', (22, 60), '#FFC0A0'),
    'rail':      ('#A89478', '#B8A488', '#C8B89C', '#72604E', '#A8906E', '#E4D4B0', None, '#FFE8B8'),
    'scrap':     ('#8E8C78', '#9E9C88', '#B8B298', '#5E6056', '#8A9A62', '#C4D0C0', (24, 64), '#E8F0D8'),
    'site':      ('#C4AA80', '#D0B890', '#E0CCA4', '#8A8478', '#B8B0A0', '#BFE4FF', None, '#FFF4D8'),
    'scaffold':  ('#B8A07C', '#C6B08C', '#D8C4A0', '#7A6858', '#C8A060', '#FFD8A0', None, '#FFDCA0'),
    'gate':      ('#8C8A92', '#9A98A0', '#BCB4A4', '#56526A', '#8A86A0', '#A8B4E0', (26, 70), '#E0E4FF'),
    'eyenest':   ('#5A4458', '#6A5268', '#8A7080', '#342438', '#6A4A78', '#22162A', (18, 56), '#E0A8FF'),
    'gorge':     ('#8E7C68', '#9E8C76', '#BCA68A', '#54483E', '#8A7A62', '#B8C4D4', (20, 58), '#E8ECFF'),
    'bull':      ('#C07E50', '#D09060', '#E8B888', '#7E3E2A', '#D9A26F', '#FFD0A0', None, '#FFD8A0'),
    'spear':     ('#B8A468', '#C8B478', '#E0CC96', '#806A40', '#9AAA50', '#FFE4B0', None, '#FFE4A0'),
    'cargo':     ('#7E9A58', '#8EAA66', '#B8A074', '#4E5A34', '#8AAE50', '#D4E8B8', (24, 66), '#FFF4C8'),
    'roof':      ('#6E7286', '#7C8094', '#989CAE', '#3C3E56', '#5C607C', '#2E3458', (26, 72), '#C0C8FF'),
})
N['BACKDROP'].update({
    'westcliff': 'strata', 'drought': 'mesa', 'burnrock': 'spires', 'copper': 'boulders', 'tracks': 'columns', 'redvalley': 'overhang',
    'rail': 'terrace', 'scrap': 'hills', 'site': 'city', 'scaffold': 'city', 'gate': 'city', 'eyenest': 'cave', 'gorge': 'columns',
    'bull': 'mesa', 'spear': 'dunes', 'cargo': 'palisade', 'roof': 'city',
})

base_backdrop = N['backdrop']
def backdrop(index, style):
    if N['BACKDROP'][style] != 'city':
        return base_backdrop(index, style)
    rng = random.Random(1300 + index)
    wall, cap, sky = N['LOOK'][style][3], N['LOOK'][style][4], N['LOOK'][style][5]
    out = [box('BackBase', 0, 12.8, 104, 3, 2.4, mix(wall, '#000000', 0.18), collider=True, cap=cap)]
    lit = '#FFE58A' if style in ('roof', 'gate', 'scaffold') else '#CFE8F8'
    for row, (z, colors, low, high) in enumerate(((15.5, (wall, mix(wall, '#FFFFFF', 0.16)), 3.5, 7.5),
                                                  (27, (mix(wall, sky, 0.5), mix(wall, sky, 0.62)), 7, 13))):
        x, k = -52.0, 0
        while x < 52:
            w, h = round(rng.uniform(5, 10), 2), round(rng.uniform(low, high), 2)
            cx = round(x + w / 2, 2)
            out.append(box('House%d_%d' % (row, k), cx, z, w, 3, h, colors[k % 2], cap=mix(colors[k % 2], '#FFFFFF', 0.2)))
            if row == 0:
                for i in range(int(w // 1.8)):
                    for j in range(int((h - 2.6) // 1.4)):
                        if rng.random() < 0.6:
                            out.append(box('Win%d_%d_%d' % (k, i, j), round(cx - w / 2 + 1.1 + i * 1.8, 2), z - 1.55, 0.7, 0.1,
                                           round(3.6 + j * 1.4, 2), lit, round(2.9 + j * 1.4, 2)))
            x += w + rng.uniform(0.3, 1.6); k += 1
    return out
N['backdrop'] = backdrop

def landmark(style):
    """맵마다 가운데 뒤쪽에 두는 하나뿐인 지형물."""
    out = []
    S = lambda n, x, y, z, sx, sy, sz, c, col=False: out.append(shape('sphere', n, x, y, z, sx, sy, sz, c, col))
    C = lambda n, x, y, z, d, h, c, col=False: out.append(shape('cylinder', n, x, y, z, d, h / 2, d, c, col))
    B = lambda n, x, z, sx, sz, top, c, bottom=0, col=False, **m: out.append(box(n, x, z, sx, sz, top, c, bottom, col, **m))

    def horn(n, x, y, z, side, size):
        # 조각이 서로 겹치도록 잘게 나눠, 위로 휘어 올라가는 뿔을 만든다
        for i in range(12):
            u = i / 11
            d = size * (0.55 - u * 0.4)
            S('%s%d' % (n, i), x + side * u * size * 1.05, y + u * u * size * 0.8, z, d, d, d * 0.8, '#EDE2C8')

    def bullhead(n, x, y, z, s):
        S(n + 'Head', x, y, z, s * 1.2, s * 1.3, s, '#8A5A3A')
        S(n + 'Nose', x, y - s * 0.4, z - s * 0.5, s * 0.7, s * 0.45, s * 0.3, '#C99A78')
        S(n + 'EyeL', x - s * 0.25, y + s * 0.15, z - s * 0.48, s * 0.18, s * 0.14, s * 0.1, '#FFD040')
        S(n + 'EyeR', x + s * 0.25, y + s * 0.15, z - s * 0.48, s * 0.18, s * 0.14, s * 0.1, '#FFD040')
        horn(n + 'HornL', x - s * 0.5, y + s * 0.4, z, -1, s * 0.8)
        horn(n + 'HornR', x + s * 0.5, y + s * 0.4, z, 1, s * 0.8)

    if style == 'westcliff':         # 벼랑의 나무 도르래
        for x in (-4, 4):
            B('Tower%d' % x, x, 8.6, 0.6, 0.6, 5.4, '#8F6436', col=True)
        B('Beam', 0, 8.6, 9.6, 0.5, 5.8, '#A8804E', 5.3)
        C('Wheel', 0, 4.6, 8.4, 1.6, 0.3, '#6B4A2E')
        B('Rope', 0, 8.2, 0.12, 0.12, 4.4, '#E8D4A0', 1.8)
        B('Basket', 0, 8.2, 2.0, 1.4, 1.8, '#C98A4B', 0.7, col=True)
    elif style == 'drought':         # 거대한 뿔뼈와 마른 나무
        horn('L', -1.2, 0.8, 9, -1, 3.4)
        horn('R', 1.2, 0.8, 9, 1, 3.4)
        S('Skull', 0, 1.0, 9, 2.8, 2.2, 1.8, '#F2E8D0', True)
        S('EyeL', -0.55, 1.2, 8.05, 0.5, 0.55, 0.2, '#3A2A20')
        S('EyeR', 0.55, 1.2, 8.05, 0.5, 0.55, 0.2, '#3A2A20')
        for k, x in enumerate((-9, 9)):
            C('Dry%d' % k, x, 1.5, 8.8, 0.5, 3.0, '#8A6A48', True)
            B('DryA%d' % k, x - 0.6, 8.8, 1.3, 0.18, 2.4, '#8A6A48', 2.2)
            B('DryB%d' % k, x + 0.5, 8.8, 1.1, 0.18, 3.0, '#8A6A48', 2.8)
    elif style == 'burnrock':        # 불타는 큰 바위
        S('Rock', 0, 1.8, 9.2, 5.4, 4.2, 3.2, '#3E2A28', True)
        for i, (x, y, w) in enumerate(((-1.4, 1.6, 0.25), (0.2, 2.6, 0.2), (1.5, 1.4, 0.3))):
            B('Vein%d' % i, x, 7.55, w, 0.1, y + 0.9, '#FF7A30', y - 0.9, rotY=0)
        for i, (x, y, r) in enumerate(((-1.2, 4.3, 1.1), (0.4, 4.8, 1.4), (1.7, 4.1, 0.9))):
            S('Fire%d' % i, x, y, 8.8, r, r * 1.5, r * 0.8, '#FF6A20')
            S('Core%d' % i, x, y - 0.1, 8.45, r * 0.5, r * 0.8, r * 0.4, '#FFD040')
    elif style == 'copper':          # 구리 광맥
        for i, (x, y, r) in enumerate(((-3.4, 1.0, 2.6), (0, 1.5, 3.4), (3.4, 0.9, 2.4))):
            S('Ore%d' % i, x, y, 9.2, r * 1.2, r, r * 0.8, '#6E5446', True)
            for j, (dx, dy) in enumerate(((-0.25, 0.2), (0.2, 0.3), (0.1, -0.1))):
                S('Vein%d_%d' % (i, j), x + dx * r, y + dy * r, 9.2 - r * 0.4, r * 0.3, r * 0.22, r * 0.14, '#4FC8A8' if j % 2 else '#E8905A')
    elif style == 'tracks':          # 커다란 발자국이 찍힌 돌판
        B('Slab', 0, 9, 9, 1.4, 5.0, '#8C7A68', col=True, cap='#A89478')
        for k, (x, y) in enumerate(((-2.2, 1.8), (2.0, 3.2))):
            S('Pad%d' % k, x, y, 8.28, 1.6, 1.4, 0.15, '#3E3028')
            for i, dx in enumerate((-0.8, 0, 0.8)):
                S('Toe%d_%d' % (k, i), x + dx, y + 1.05 - abs(dx) * 0.2, 8.28, 0.5, 0.8, 0.15, '#3E3028')
    elif style == 'redvalley':       # 용의 알과 붉은 비늘 언덕
        S('Mound', 0, 0.1, 9.2, 8.4, 1.8, 3.0, '#8E2E28', True)
        for i, (x, s) in enumerate(((-2.0, 1.4), (0.2, 2.2), (2.3, 1.2))):
            S('Egg%d' % i, x, 0.7 + s * 0.6, 8.6, s, s * 1.35, s, '#F4DCC0')
            for j, (dx, dy) in enumerate(((-0.2, 0.2), (0.18, -0.15))):
                S('Spot%d_%d' % (i, j), x + dx * s, 0.7 + s * 0.6 + dy * s, 8.6 - s * 0.45, s * 0.22, s * 0.26, s * 0.12, '#D8402E')
    elif style == 'rail':            # 철길과 버려진 광차
        for i in range(17):
            B('Tie%d' % i, -12 + i * 1.5, 8.2, 0.6, 2.4, 0.18, '#6B4A2E')
        for z in (7.5, 8.9):
            B('Rail%d' % int(z * 10), 0, z, 25, 0.16, 0.36, '#B0785A', 0.18)
        B('CartBody', 1.5, 8.2, 3.6, 1.8, 2.2, '#8A5240', 0.8, col=True, cap='#A86A52')
        for i, x in enumerate((0.3, 2.7)):
            S('Wheel%d' % i, x, 0.7, 7.2, 0.9, 0.9, 0.3, '#4A3A32')
        B('SignPost', -5, 7.6, 0.25, 0.25, 2.6, '#7A5234')
        B('SignBoard', -5, 7.5, 1.4, 0.15, 3.0, '#E8C060', 2.1)
    elif style == 'scrap':           # 폐자재 더미
        for i, (x, sx, top, bottom, c) in enumerate(((-3.5, 2.6, 1.6, 0, '#8E5A46'), (-0.6, 3.0, 1.9, 0, '#5E7A8A'), (2.6, 2.4, 1.4, 0, '#8A8A60'),
                                                     (-2.0, 2.2, 3.3, 1.6, '#7A7A84'), (1.0, 2.6, 3.4, 1.9, '#A87A3E'), (-0.4, 1.6, 4.6, 3.4, '#6E4A40'))):
            B('Junk%d' % i, x, 8.8, sx, 1.8, top, c, bottom, col=bottom == 0, rotY=(i * 13) % 30 - 15)
        for i, x in enumerate((-5.6, 4.8)):
            C('Barrel%d' % i, x, 0.8, 8.0, 1.2, 1.6, '#C8553D', True)
        B('Pipe', 0.4, 7.6, 7.0, 0.3, 4.3, '#8A929E', 4.0, rotY=8)
    elif style == 'site':            # 타워 크레인
        for x in (-0.7, 0.7):
            B('Mast%d' % int(x * 10), x - 3, 9, 0.3, 0.3, 8.0, '#F2B030', col=True)
        for i in range(8):
            B('Brace%d' % i, -3, 9, 1.7, 0.2, 0.9 + i, '#D89420', 0.7 + i)
        B('Jib', 1.0, 9, 11, 0.6, 8.3, '#F2B030', 7.8)
        B('Cable', 4.5, 8.8, 0.1, 0.1, 7.8, '#3A3A3A', 4.2)
        B('Load', 4.5, 8.8, 2.6, 1.2, 4.2, '#B0A89A', 3.2)
        for i in range(3):
            B('Bricks%d' % i, 3.5 + i * 0.2, 8.4, 3.0 - i * 0.6, 1.4, 0.6 * (i + 1), '#C0603E', 0.6 * i, col=i == 0)
    elif style == 'scaffold':        # 여러 층 비계
        for x in (-6, -2, 2, 6):
            B('Pole%d' % x, x, 8.8, 0.22, 0.22, 6.6, '#8A929E', col=True)
        for i, y in enumerate((2.2, 4.2, 6.2)):
            B('Board%d' % i, (-1) ** i * 1.0, 8.8, 11, 1.4, y, '#C98A4B', y - 0.22)
        for i, (x, y) in enumerate(((-4, 2.2), (3, 4.2), (-2, 6.2), (4.5, 2.2))):
            for j in range(3):
                S('Banana%d_%d' % (i, j), x + j * 0.3, y + 0.22 + (j % 2) * 0.12, 8.2, 0.6, 0.26, 0.26, '#FFD83A')
    elif style == 'gate':            # 커닝시티 입구 철문과 네온 간판
        for x in (-4.5, 4.5):
            B('Post%d' % int(x), x, 8.4, 1.2, 1.2, 5.6, '#4A4660', col=True, cap='#8A86A0')
        B('Top', 0, 8.4, 10.4, 0.8, 6.4, '#3A3650', 5.4)
        B('Neon', 0, 7.9, 6.4, 0.15, 6.15, '#FF4FD0', 5.65)
        for i in range(9):
            B('Bar%d' % i, -3.6 + i * 0.9, 8.8, 0.16, 0.16, 3.6, '#7A7690')
        B('BarTop', 0, 8.8, 7.8, 0.18, 3.7, '#7A7690', 3.45)
        for x in (-6.4, 6.4):
            C('Lamp%d' % int(x), x, 1.7, 7.8, 0.2, 3.4, '#3A3650')
            S('Light%d' % int(x), x, 3.6, 7.8, 0.7, 0.7, 0.7, '#8FF0FF')
    elif style == 'eyenest':         # 노려보는 큰 눈알과 알
        S('Stalk', 0, 1.2, 9.4, 2.2, 3.2, 2.0, '#4A2E52', True)
        S('Eye', 0, 4.0, 9.0, 3.6, 3.6, 2.6, '#F4E8F0')
        S('Iris', 0, 4.0, 7.75, 1.7, 1.7, 0.4, '#C02860')
        S('Pupil', 0, 4.0, 7.55, 0.45, 1.3, 0.2, '#14060E')
        S('Shine', -0.35, 4.45, 7.45, 0.35, 0.35, 0.1, '#FFFFFF')
        for i, x in enumerate((-5.4, -3.8, 3.6, 5.2)):
            S('Egg%d' % i, x, 0.7, 8.4, 1.1, 1.5, 1.0, '#B89AC8', True)
    elif style == 'gorge':           # 드레이크의 갈비뼈 다리
        for i in range(7):
            x = -5.4 + i * 1.8
            h = 4.6 - abs(i - 3) * 0.6
            C('Rib%d' % i, x, h / 2, 9.4, 0.4, h, '#E8DCC0', i in (0, 6))
            S('RibTip%d' % i, x, h, 8.9, 0.45, 0.45, 1.4, '#E8DCC0')
        B('Spine', 0, 9.5, 12, 0.5, 1.0, '#D8CCB0', 0.6)
        S('Head', -7.6, 1.0, 8.6, 2.6, 1.8, 1.6, '#E8DCC0', True)
        S('Socket', -8.0, 1.3, 7.85, 0.55, 0.45, 0.2, '#2A1E18')
    elif style == 'bull':            # 황소 머리 석상과 깃발
        B('Plinth', 0, 9.2, 4.4, 2.0, 1.6, '#8F8578', col=True, cap='#A89C8C')
        bullhead('Idol', 0, 3.4, 9.0, 2.8)
        for k, x in enumerate((-7, 7)):
            B('FlagPole%d' % k, x, 8.6, 0.25, 0.25, 5.6, '#6B4A2E', col=True)
            B('Flag%d' % k, x + 1.0, 8.6, 1.8, 0.12, 5.4, '#C8403A', 3.8)
    elif style == 'spear':           # 창이 꽂힌 진지
        for i, x in enumerate((-6, -4.6, -3.2, 3.2, 4.6, 6)):
            C('Spear%d' % i, x, 2.4, 9 - (i % 2) * 0.4, 0.2, 4.8, '#6B4A2E')
            S('Tip%d' % i, x, 5.1, 9 - (i % 2) * 0.4, 0.45, 1.0, 0.25, '#D8DEE8')
            S('Tassel%d' % i, x, 4.45, 9 - (i % 2) * 0.4, 0.6, 0.45, 0.5, '#C8403A')
        for i, (w, y) in enumerate(((3.6, 0.9), (2.6, 2.2), (1.4, 3.3))):
            C('Tent%d' % i, 0, y - 0.2, 9.2, w, 1.4, '#C89858' if i % 2 else '#A87840', i == 0)
        B('TentDoor', 0, 7.35, 1.1, 0.12, 1.3, '#4A2E1C')
    elif style == 'cargo':           # 짐 상자 더미와 덫
        for i, (x, y, s) in enumerate(((-4, 0, 2.2), (-1.6, 0, 1.8), (-3.2, 2.2, 1.6), (3.0, 0, 2.4), (5.2, 0, 1.6), (3.4, 2.4, 1.4))):
            B('Crate%d' % i, x, 8.8, s, 1.8, y + s, '#B58A4E', y, col=y == 0, cap='#D8B070')
            B('Strap%d' % i, x, 7.85, s * 0.16, 0.1, y + s, '#6B4A2E', y)
        for i in range(9):
            B('Net%d' % i, -0.2 + i * 0.25, 9.6, 0.08, 0.08, 4.2, '#D8CCA0')
    elif style == 'roof':            # 창고 지붕의 물탱크와 바나나 상자
        for x in (-1.2, 1.2):
            B('Leg%d' % int(x * 10), x - 2.5, 9, 0.3, 0.3, 2.0, '#4A4E66', col=True)
        C('Tank', -2.5, 3.6, 9, 3.4, 3.2, '#8A6A52')
        S('TankTop', -2.5, 5.2, 9, 3.6, 1.2, 3.6, '#5C607C')
        for i, (x, y) in enumerate(((2.0, 0), (4.0, 0), (3.0, 1.2))):
            B('Box%d' % i, x, 8.4, 1.8, 1.4, y + 1.2, '#B58A4E', y, col=y == 0)
            for j in range(4):
                S('Ban%d_%d' % (i, j), x - 0.5 + j * 0.34, y + 1.3, 8.0, 0.55, 0.28, 0.28, '#FFD83A')
        S('Moon', 8, 8.5, 20, 2.6, 2.6, 0.4, '#FFF4C0')
    return out
N['landmark'] = landmark

rows = list(csv.reader(open(N['TABLE'], encoding='utf-8-sig')))
kind_of = {m['name']: m['kind'] for m in json.load(open(os.path.join(N['ROOT'], 'Assets', 'Resources', 'Game', 'monsters.json'), encoding='utf-8-sig'))['monsters']}
table_kinds = {r[2]: [kind_of[n.strip()] for n in r[5].split(',')] for r in rows[1:] if r[2] in ID}

henesys, forest = N['henesys'], N['forest']
parents = {p for p, _ in BRANCHES}
for index, (mid, name, style, total) in enumerate(FIELDS):
    seed = 100 + index
    N['save'](mid, dict(id=mid, name=name, halfWidth=46, halfDepth=10, spawnX=-38, spawnZ=0, backWall=henesys.get('backWall', True),
                        theme=N['theme'](seed, style), pieces=N['pieces'](seed, style), props=N['props'](seed, style),
                        potionChance=forest.get('potionChance', 0), potions=forest.get('potions', []), etcChance=0, etc='',
                        monsters=N['spawns'](seed, table_kinds[name], total, mid in parents), portals=portals[mid], npcs=[]))

N['retarget']('plateau', 'kerning', MAIN[0], -38, 0)
N['retarget']('kerning', 'plateau', MAIN[-1], 38, 0)

for r in rows[1:]:
    if r[2] in ID:
        r[7], r[8] = '구현', ID[r[2]]
with open(N['TABLE'], 'w', encoding='utf-8-sig', newline='') as f:
    csv.writer(f).writerows(rows)
print('완료', len(FIELDS))
