# 중앙 늪·던전 16곳(늪지대 → 슬리피우드 → 저주받은 신전)을 만든다. 실행: python -I Design/gen_central.py
# 동북 산길 생성 도구(gen_northeast.py)의 함수(벽, 먼 산, 몬스터 배치, 포탈 바꾸기)를 그대로 쓴다.
import os, random, csv, json

HERE = os.path.dirname(os.path.abspath(__file__))
source = open(os.path.join(HERE, 'gen_northeast.py'), encoding='utf-8').read()
N = {'__file__': os.path.join(HERE, 'gen_northeast.py')}
exec(source.split('\nrows = list(csv.reader')[0], N)
exec('def retarget' + source.split('\ndef retarget')[1].split("\nretarget('forest'")[0], N)
box, shape, mix, portal = N['box'], N['shape'], N['mix'], N['portal']

# 이름, 모양, 마릿수. 본길은 순서대로 m01~m09, 갈림길은 m10~m16
MAIN_FIELDS = [
    ('악어 물길', 'bayou', 10), ('썩은 통나무 늪', 'logswamp', 12), ('슬리피우드 숲 어귀', 'sleepforest', 10), ('던전 내려가는 길', 'descent', 10),
    ('개미굴 깊은 곳', 'deepnest', 12), ('유령 회랑', 'ghosthall', 9), ('마녀의 서재', 'library', 9), ('거대 버섯 왕의 방', 'kingroom', 5),
    ('신전 입구', 'templegate', 8),
]
BRANCH_FIELDS = [
    ('악어 소굴', 'gatorden', 9), ('주니어 유령의 늪', 'ghostswamp', 10), ('가라앉은 폐허', 'sunken', 10), ('뿔버섯 굴', 'hornycave', 14),
    ('좀비버섯 무덤', 'grave', 14), ('레이스의 감옥', 'prison', 10), ('푸른 석상 복도', 'statue', 8),
]
FIELDS = [('m%02d' % (i + 1),) + f for i, f in enumerate(MAIN_FIELDS + BRANCH_FIELDS)]
ID = {name: mid for mid, name, _, _ in FIELDS}
NAMES = N['NAMES']
NAMES.update({mid: name for mid, name, _, _ in FIELDS})
NAMES.update(swamp='늪지대', sleepywood='슬리피우드', anthill='개미굴', temple='저주받은 신전')

# 기존 맵 사이사이에 새 맵을 끼운 본길
CHAIN = ['swamp', 'm01', 'm02', 'm03', 'sleepywood', 'm04', 'anthill', 'm05', 'm06', 'm07', 'm08', 'm09', 'temple']
BRANCHES = [(ID['악어 물길'], ID['악어 소굴']), (ID['썩은 통나무 늪'], ID['주니어 유령의 늪']), (ID['던전 내려가는 길'], ID['뿔버섯 굴']),
            (ID['개미굴 깊은 곳'], ID['좀비버섯 무덤']), (ID['유령 회랑'], ID['레이스의 감옥']), (ID['신전 입구'], ID['푸른 석상 복도'])]
DEEPER = [(ID['주니어 유령의 늪'], ID['가라앉은 폐허'])]

LEFT, RIGHT, SIDE = '#4FD0FF', '#99FF99', '#FFE066'
portals = {mid: [] for mid, *_ in FIELDS}
for a, b in list(zip(CHAIN, CHAIN[1:])) + DEEPER:
    if a in portals: portals[a].append(portal(b, 44, 0, -38, 0, RIGHT))
    if b in portals: portals[b].append(portal(a, -44, 0, 38, 0, LEFT))
for parent, child in BRANCHES:
    portals[parent].append(portal(child, 0, 6, -38, 0, SIDE, True))
    portals[child].append(portal(parent, -44, 0, 0, 3, LEFT))

# 바닥, 무늬, 길, 뒤 벽, 벽 덮개, 하늘, 안개, 햇빛
N['LOOK'].update({
    'bayou':       ('#5E7E4C', '#6E8E58', '#948A60', '#3E5236', '#6A8A48', '#93AC92', (22, 62), '#EAF2C4'),
    'logswamp':    ('#6A7444', '#7A8450', '#98865A', '#46422C', '#6E7A3E', '#A8A888', (20, 58), '#F0E8B8'),
    'sleepforest': ('#4A7268', '#588478', '#9A8A70', '#2A4440', '#487A5E', '#3A4670', (22, 60), '#C8D8FF'),
    'descent':     ('#7A6656', '#8A7664', '#A8927A', '#41342E', '#6A5648', '#2A2028', (20, 58), '#FFDCB0'),
    'deepnest':    ('#7A5238', '#8C6244', '#B08A5E', '#3A2418', '#6E4A30', '#1E120C', (18, 56), '#FFD0A0'),
    'ghosthall':   ('#565870', '#666884', '#84869C', '#2C2E48', '#4C5078', '#141830', (18, 56), '#C0D0FF'),
    'library':     ('#6E4C5A', '#7E5A68', '#9C7478', '#38222E', '#5E3A50', '#1E1020', (22, 60), '#FFD8E8'),
    'kingroom':    ('#5A6A4A', '#6A7A56', '#9A8A66', '#33303A', '#6A4A5E', '#2A1E34', (22, 62), '#F0D8FF'),
    'templegate':  ('#38648E', '#4474A0', '#78A8CC', '#1E3A62', '#5A8ABA', '#122A4E', (22, 62), '#D0ECFF'),
    'gatorden':    ('#4E6646', '#5C7652', '#827854', '#2C3A28', '#4E6A3A', '#3E5446', (18, 56), '#D8F0B0'),
    'ghostswamp':  ('#4C6668', '#5A7678', '#7E8880', '#2A3C44', '#466060', '#26384A', (16, 52), '#C0F0E8'),
    'sunken':      ('#5C7270', '#6C8280', '#949A8C', '#344A4E', '#6E8A86', '#5A7680', (18, 56), '#D8F4F0'),
    'hornycave':   ('#8A6A48', '#9A7A54', '#BC9C70', '#4A3424', '#8A6A3A', '#2A1C10', (20, 58), '#FFE0A8'),
    'grave':       ('#63685A', '#737866', '#90907C', '#34362E', '#5A6248', '#1A201C', (18, 56), '#D0F0C0'),
    'prison':      ('#545660', '#62646E', '#7E808A', '#2A2A34', '#46465A', '#101018', (18, 56), '#C8C8F0'),
    'statue':      ('#2E567E', '#386490', '#6898C0', '#16304E', '#4A7AAA', '#08182E', (20, 60), '#C8E4FF'),
})
N['BACKDROP'].update({
    'bayou': 'swamp', 'logswamp': 'swamp', 'sleepforest': 'swamp', 'descent': 'cave', 'deepnest': 'cave', 'ghosthall': 'hall',
    'library': 'hall', 'kingroom': 'cave', 'templegate': 'hall', 'gatorden': 'swamp', 'ghostswamp': 'swamp', 'sunken': 'swamp',
    'hornycave': 'cave', 'grave': 'cave', 'prison': 'hall', 'statue': 'hall',
})

base_backdrop = N['backdrop']
def backdrop(index, style):
    kind = N['BACKDROP'][style]
    if kind not in ('swamp', 'hall'):
        return base_backdrop(index, style)
    rng = random.Random(1700 + index)
    wall, cap, sky = N['LOOK'][style][3], N['LOOK'][style][4], N['LOOK'][style][5]
    out = [box('BackBase', 0, 12.8, 104, 3, 2.4, mix(wall, '#000000', 0.18), collider=True, cap=cap)]
    if kind == 'swamp':                        # 굵은 나무 기둥과 늘어진 잎, 먼 숲
        x, k = -50.0, 0
        while x < 50:
            d, h = round(rng.uniform(1.0, 2.2), 2), round(rng.uniform(6, 10), 2)
            out.append(shape('cylinder', 'Trunk%d' % k, round(x, 2), h / 2, 15.0 + (k % 2), d, round(h / 2, 2), d, mix(wall, '#6A5038', 0.45)))
            out.append(shape('sphere', 'Crown%d' % k, round(x + rng.uniform(-1, 1), 2), round(h + 0.4, 2), 14.8 + (k % 2),
                             round(rng.uniform(5, 7.5), 2), round(rng.uniform(2.4, 3.6), 2), 3.5, (cap, mix(cap, '#000000', 0.18))[k % 2]))
            for j in range(3):
                length = round(rng.uniform(1.2, 3.2), 2)
                out.append(box('Vine%d_%d' % (k, j), round(x - 1.8 + j * 1.6, 2), 13.4, 0.18, 0.1, round(h - 0.4, 2), mix(cap, '#FFFFFF', 0.12), round(h - 0.4 - length, 2)))
            x += rng.uniform(4.5, 7.5); k += 1
        for k, x in enumerate(range(-48, 49, 9)):
            out.append(shape('sphere', 'Far%d' % k, x, 1.0, 27, round(rng.uniform(9, 13), 2), round(rng.uniform(9, 16), 2), 4, mix(wall, sky, 0.55)))
    else:                                      # 돌벽, 아치 창, 기둥
        glow = {'ghosthall': '#8FB8FF', 'library': '#FFC46A', 'templegate': '#7FE0FF', 'prison': '#7A80A8', 'statue': '#6FD0FF'}[style]
        out.append(box('HallWall', 0, 14.5, 104, 1.5, 10, wall, cap=cap))
        for k, x in enumerate(range(-44, 45, 8)):
            out.append(box('Window%d' % k, x, 13.7, 2.0, 0.1, 6.6, glow, 3.6))
            out.append(shape('sphere', 'Arch%d' % k, x, 6.6, 13.72, 2.0, 2.0, 0.1, glow))
            out.append(box('Sill%d' % k, x, 13.6, 2.6, 0.3, 3.6, cap, 3.3))
            out.append(shape('cylinder', 'Pillar%d' % k, x + 4, 5.0, 13.0, 1.4, 5.0, 1.4, mix(wall, '#FFFFFF', 0.18)))
            out.append(box('Capital%d' % k, x + 4, 13.0, 2.1, 1.8, 10.4, cap, 9.8))
    return out
N['backdrop'] = backdrop

def landmark(style):
    """맵마다 가운데 뒤쪽에 두는 하나뿐인 지형물."""
    out = []
    S = lambda n, x, y, z, sx, sy, sz, c, col=False: out.append(shape('sphere', n, x, y, z, sx, sy, sz, c, col))
    C = lambda n, x, y, z, d, h, c, col=False: out.append(shape('cylinder', n, x, y, z, d, h / 2, d, c, col))
    B = lambda n, x, z, sx, sz, top, c, bottom=0, col=False, **m: out.append(box(n, x, z, sx, sz, top, c, bottom, col, **m))

    def eyes(n, x, y, z, gap, size, c):
        for i, side in enumerate((-1, 1)):
            S('%s%d' % (n, i), x + side * gap, y, z, size, size, size * 0.5, c)

    def mushroom(n, x, z, size, color, horn=False):
        C(n + 'Stem', x, size * 0.6, z, size * 0.6, size * 1.2, '#EDE2C8', True)
        S(n + 'Cap', x, size * 1.45, z, size * 2.2, size, size * 1.6, color)
        for i, (dx, dy) in enumerate(((-0.55, 0.12), (0.1, 0.32), (0.6, 0.02))):
            S('%sDot%d' % (n, i), x + dx * size, size * 1.45 + dy * size, z - size * 0.72, size * 0.3, size * 0.22, size * 0.16, '#FFF0D8')
        if horn:
            for i in range(5):
                d = size * (0.42 - i * 0.07)
                S('%sHorn%d' % (n, i), x + i * size * 0.07, size * (1.95 + i * 0.17), z, d, d, d, '#F4E8C8')

    def gator(n, x, y, z, s):
        S(n + 'Body', x, y, z, s * 3.0, s * 0.8, s * 1.2, '#4E7A3A', y < 1)
        S(n + 'Snout', x - s * 1.9, y - s * 0.1, z, s * 1.6, s * 0.45, s * 0.7, '#5E8A44')
        for i in range(4):
            S('%sSpike%d' % (n, i), x - s * 0.6 + i * s * 0.55, y + s * 0.42, z, s * 0.28, s * 0.32, s * 0.28, '#38582A')
        for i, dx in enumerate((-1.25, -0.8)):
            S('%sEye%d' % (n, i), x + dx * s, y + s * 0.38, z - s * 0.4, s * 0.3, s * 0.3, s * 0.2, '#F4E060')

    def pillar(n, x, z, h, c, broken=False):
        C(n, x, h / 2, z, 1.3, h, c, True)
        if broken:
            S(n + 'Break', x + 0.2, h, z, 1.3, 0.6, 1.3, mix(c, '#000000', 0.2))
        else:
            B(n + 'Head', x, z, 1.9, 1.7, h + 0.4, mix(c, '#FFFFFF', 0.15), h)

    if style == 'bayou':             # 물길과 나무 다리, 엎드린 악어
        B('Water', 0, 9.0, 16, 3.0, 0.25, '#3E8A7A')
        for i in range(9):
            B('Plank%d' % i, -4.8 + i * 1.2, 8.2, 1.05, 2.0, 0.9 + (0.3 if 2 <= i <= 6 else 0), '#9A7248', 0.6)
        for x in (-4.8, 4.8):
            C('Post%d' % int(x), x, 1.1, 7.4, 0.35, 2.2, '#6B4A2E', True)
        gator('Gator', 7.6, 0.6, 8.6, 1.0)
        for i, x in enumerate((-9.6, -8.9, -8.2, -7.6)):
            C('Reed%d' % i, x, 1.0 + (i % 2) * 0.3, 8.4, 0.14, 2.0 + (i % 2) * 0.6, '#8AAE4A')
            S('ReedHead%d' % i, x, 2.1 + (i % 2) * 0.6, 8.4, 0.3, 0.7, 0.3, '#7A4A28')
    elif style == 'logswamp':        # 쓰러져 쌓인 썩은 통나무
        for i, (x, y, w, c) in enumerate(((-2.6, 0.7, 7.0, '#6E5232'), (2.8, 0.7, 6.0, '#5E462A'), (0.4, 1.9, 6.6, '#7A5C38'))):
            B('Log%d' % i, x, 8.8, w, 1.3, y + 0.65, c, max(0, y - 0.65), col=i < 2)
            S('End%d' % i, x - w / 2, y, 8.8, 0.35, 1.3, 1.3, '#C8A468')
            S('Ring%d' % i, x - w / 2 - 0.18, y, 8.8, 0.1, 0.6, 0.6, '#8A6A40')
        for i, (x, y) in enumerate(((-4.0, 1.5), (-1.2, 2.7), (2.2, 2.7), (4.8, 1.5))):
            C('FungusStem%d' % i, x, y + 0.15, 8.2, 0.18, 0.4, '#E8DCC0')
            S('Fungus%d' % i, x, y + 0.45, 8.2, 0.8, 0.4, 0.7, '#C86A9A')
    elif style == 'sleepforest':     # 잠든 얼굴의 고목과 빛 버섯
        C('Trunk', 0, 3.2, 9.6, 3.8, 6.4, '#6E5038', True)
        for i, (x, y, r) in enumerate(((-2.4, 6.6, 3.8), (0.2, 7.6, 4.6), (2.6, 6.5, 3.6))):
            S('Leaf%d' % i, x, y, 9.4, r, r * 0.75, 3.0, '#3E7A62' if i % 2 else '#4E8A6E')
        for x in (-0.75, 0.75):
            B('Lid%d' % int(x * 10), x, 7.65, 0.8, 0.1, 3.9, '#2A1C14', 3.75)
        S('Nose', 0, 3.0, 7.75, 0.6, 0.9, 0.5, '#8A6448')
        B('Mouth', 0, 7.65, 1.0, 0.1, 2.2, '#2A1C14', 1.95)
        for i, x in enumerate((-6.4, -5.0, 5.2, 6.6)):
            mushroom('Glow%d' % i, x, 8.4, 0.55 + (i % 2) * 0.25, '#6AD8E8')
    elif style == 'descent':         # 지하로 내려가는 돌 입구와 횃불
        for i, (w, c) in enumerate(((9, '#7A6656'), (7.4, '#6A5648'), (5.8, '#5A483C'))):
            B('Step%d' % i, 0, 8.6 + i * 0.5, w, 0.6, 0.35 * (i + 1), c)
        for x in (-3.6, 3.6):
            B('Jamb%d' % int(x * 10), x, 9.8, 1.6, 1.4, 4.6, '#8A7664', col=True, cap='#A8927A')
            B('TorchStick%d' % int(x * 10), x * 1.5, 8.6, 0.25, 0.25, 2.4, '#6B4A2E')
            S('Flame%d' % int(x * 10), x * 1.5, 2.9, 8.6, 0.7, 1.1, 0.6, '#FF8A30')
            S('Core%d' % int(x * 10), x * 1.5, 2.8, 8.3, 0.35, 0.6, 0.3, '#FFE070')
        B('Lintel', 0, 9.8, 9.2, 1.5, 5.6, '#98826C', 4.6)
        B('Dark', 0, 10.4, 5.6, 0.2, 4.6, '#0C0806')
    elif style == 'deepnest':        # 흙더미 개미집과 알
        for i, (x, y, w) in enumerate(((-4.6, 0.6, 4.6), (0, 1.2, 6.4), (4.8, 0.5, 4.0))):
            S('Mound%d' % i, x, y, 9.6, w, w * 0.62, 3.0, '#8C6244' if i % 2 else '#7A5238', True)
            S('Hole%d' % i, x, y + w * 0.08, 9.6 - 1.45, w * 0.22, w * 0.18, 0.3, '#160C06')
        for i, (x, y) in enumerate(((-2.6, 0.45), (-1.9, 0.4), (-2.2, 0.95), (2.4, 0.45), (3.0, 0.4))):
            S('Egg%d' % i, x, y, 7.9, 0.65, 0.85, 0.65, '#F4EAD0')
    elif style == 'ghosthall':       # 떠 있는 혼불과 큰 초상
        B('Frame', 0, 12.4, 5.2, 0.4, 7.4, '#B89A4E', 2.2)
        B('Canvas', 0, 12.15, 4.4, 0.1, 7.0, '#232744', 2.6)
        S('Face', 0, 5.0, 12.0, 2.4, 2.8, 0.2, '#C8D4F4')
        eyes('Eye', 0, 5.3, 11.85, 0.5, 0.4, '#1A1C30')
        for i, (x, y) in enumerate(((-5.6, 2.6), (-3.8, 4.2), (4.0, 3.6), (6.0, 2.2))):
            S('Soul%d' % i, x, y, 8.6, 0.9, 0.9, 0.8, '#A8F0FF')
            S('Tail%d' % i, x + 0.2, y - 0.6, 8.6, 0.45, 0.7, 0.4, '#70C8E8')
        for i, x in enumerate((-8, 8)):
            pillar('Col%d' % i, x, 9.4, 3.2, '#70748E', True)
    elif style == 'library':         # 책장, 솥, 마법 모자
        for k, x in enumerate((-5.4, 5.4)):
            B('Shelf%d' % k, x, 9.6, 5.0, 1.0, 5.4, '#6A4230', col=True, cap='#8A5A40')
            for row in range(4):
                B('Board%d_%d' % (k, row), x, 9.05, 4.6, 0.1, 0.55 + row * 1.25, '#3E2418', 0.4 + row * 1.25)
                for i in range(9):
                    B('Book%d_%d_%d' % (k, row, i), x - 2.0 + i * 0.5, 9.0, 0.36, 0.1, 1.3 + row * 1.25 + (i % 3) * 0.08,
                      ('#C8403A', '#3F8FE0', '#E8B030', '#5EA860', '#9A5AC0')[(i + row + k) % 5], 0.55 + row * 1.25)
        S('Pot', 0, 1.3, 8.6, 3.2, 2.4, 2.4, '#2E2A38', True)
        S('Brew', 0, 2.35, 8.5, 2.6, 0.5, 2.0, '#8AF060')
        for i, (x, y, r) in enumerate(((-0.6, 3.1, 0.5), (0.4, 3.7, 0.7), (-0.1, 4.6, 0.35))):
            S('Bubble%d' % i, x, y, 8.5, r, r, r, '#B8FF80')
    elif style == 'kingroom':        # 거대 버섯 옥좌
        C('Stem', 0, 2.2, 9.8, 3.6, 4.4, '#EDE2C8', True)
        S('Cap', 0, 5.6, 9.6, 11, 4.0, 4.4, '#D8782E')
        for i, (x, y, r) in enumerate(((-3.2, 5.6, 1.2), (-0.8, 6.6, 1.5), (2.0, 6.1, 1.1), (3.8, 5.1, 0.8))):
            S('Dot%d' % i, x, y, 7.6, r, r * 0.7, r * 0.3, '#F8D8A0')
        for i, x in enumerate((-1.0, 0, 1.0)):
            B('Crown%d' % i, x, 9.6, 0.6, 0.4, 8.6 + (0.5 if i == 1 else 0), '#FFD040', 7.5)
        B('CrownBase', 0, 9.6, 2.8, 0.5, 7.9, '#FFD040', 7.4)
        mushroom('SmallL', -7.4, 8.6, 1.0, '#E89038')
        mushroom('SmallR', 7.4, 8.6, 1.2, '#D86A2A')
    elif style == 'templegate':      # 푸른 신전의 큰 문
        for x in (-5.2, -3.4, 3.4, 5.2):
            pillar('Col%d' % int(x * 10), x, 9.4, 5.4, '#5A8ABA')
        B('Beam', 0, 9.4, 12.8, 1.6, 6.8, '#4474A0', 5.8, cap='#78A8CC')
        for i, w in enumerate((10, 7, 4)):
            B('Gable%d' % i, 0, 9.4, w, 1.2, 7.5 + i * 0.6, '#38648E', 6.9 + i * 0.6)
        B('Door', 0, 10.0, 4.4, 0.3, 5.0, '#0E2444')
        S('Rune', 0, 3.4, 9.7, 1.2, 1.2, 0.2, '#7FE8FF')
        for x in (-1.4, 1.4):
            B('Line%d' % int(x * 10), x, 9.75, 0.18, 0.1, 4.4, '#7FE8FF', 0.4)
    elif style == 'gatorden':        # 뼈와 알이 있는 악어 둥지
        S('Nest', 0, 0.2, 9.0, 8.0, 1.2, 3.2, '#6A5A34', True)
        for i, x in enumerate((-1.8, -0.4, 1.0, 2.2)):
            S('Egg%d' % i, x, 1.1, 8.4, 0.9, 1.2, 0.9, '#E8E4C0')
        gator('GatorL', -6.8, 0.7, 8.8, 1.2)
        gator('GatorR', 7.6, 0.6, 9.2, 1.0)
        for i in range(4):
            C('Rib%d' % i, -1.2 + i * 0.8, 2.0, 10.2, 0.22, 2.4 - abs(i - 1.5) * 0.4, '#EDE2C8')
    elif style == 'ghostswamp':      # 묘한 등불과 작은 무덤
        B('Water', 0, 9.0, 15, 3.0, 0.2, '#2E6A72')
        for i, x in enumerate((-6, -2, 2.5, 6.5)):
            B('Stone%d' % i, x, 8.6, 1.5, 0.6, 1.5 + (i % 2) * 0.4, '#8A96A0', col=True)
            S('Top%d' % i, x, 1.5 + (i % 2) * 0.4, 8.6, 1.5, 1.0, 0.6, '#8A96A0')
            B('CrossV%d' % i, x, 8.25, 0.18, 0.1, 1.5, '#4A5660', 0.6)
            B('CrossH%d' % i, x, 8.25, 0.7, 0.1, 1.25, '#4A5660', 1.05)
        for i, (x, y) in enumerate(((-4, 3.4), (0.2, 4.4), (4.6, 3.0))):
            S('Wisp%d' % i, x, y, 8.8, 0.9, 1.1, 0.8, '#9CFFE8')
    elif style == 'sunken':          # 물에 잠긴 기둥과 무너진 벽
        B('Water', 0, 8.8, 18, 3.4, 0.25, '#4E8E92')
        for i, (x, h, broken) in enumerate(((-6.6, 4.8, False), (-3.4, 2.6, True), (3.2, 3.4, True), (6.6, 4.8, False))):
            pillar('Col%d' % i, x, 9.4, h, '#9AA8A0', broken)
        B('FallenWall', 0, 9.6, 3.6, 0.8, 2.2, '#7E8C86', col=True)
        B('Chunk', 1.2, 8.4, 1.4, 1.0, 0.9, '#8E9C94', rotY=28)
        S('Head', -0.6, 0.9, 7.8, 1.8, 1.6, 1.4, '#A8B4AC', True)
        eyes('Eye', -0.6, 1.1, 7.1, 0.35, 0.28, '#2A3A38')
    elif style == 'hornycave':       # 뿔 달린 큰 버섯 무리
        mushroom('Big', 0, 9.2, 2.2, '#C88A3E', True)
        mushroom('Left', -5.2, 8.8, 1.3, '#B87830', True)
        mushroom('Right', 5.0, 8.6, 1.5, '#D89A48', True)
    elif style == 'grave':           # 비석과 시든 버섯
        for i, x in enumerate((-6.4, -4.0, -1.4, 1.6, 4.2, 6.6)):
            h = 1.6 + (i % 3) * 0.35
            B('Tomb%d' % i, x, 8.8 + (i % 2) * 0.6, 1.3, 0.5, h, '#8A8E84', col=True, rotY=(i * 7) % 17 - 8)
            S('TombTop%d' % i, x, h, 8.8 + (i % 2) * 0.6, 1.3, 0.8, 0.5, '#8A8E84')
        mushroom('Dead', 0, 10.2, 2.0, '#6E8A52')
        eyes('Eye', 0, 1.4, 9.55, 0.3, 0.3, '#D8FF60')
    elif style == 'prison':          # 쇠창살 감방과 사슬
        for k, x in enumerate((-6, 0, 6)):
            B('Cell%d' % k, x, 10.6, 4.6, 0.3, 4.6, '#0C0C14')
            for i in range(6):
                B('Bar%d_%d' % (k, i), x - 2.0 + i * 0.8, 9.8, 0.16, 0.16, 4.6, '#8A8E9A')
            B('Top%d' % k, x, 9.8, 4.8, 0.5, 5.1, '#4A4A5A', 4.6, col=False)
            eyes('Eye%d_' % k, x + (k - 1) * 0.5, 2.6, 10.3, 0.3, 0.25, '#FF5060')
        for k, x in enumerate((-3, 3)):
            for i in range(7):
                S('Chain%d_%d' % (k, i), x, 5.6 - i * 0.42, 8.8, 0.3 if i % 2 else 0.16, 0.46, 0.16 if i % 2 else 0.3, '#B8BCC8')
    elif style == 'statue':          # 푸른 석상
        for k, x in enumerate((-6.4, 0, 6.4)):
            s = 1.25 if k == 1 else 1.0
            B('Plinth%d' % k, x, 9.4, 3.0 * s, 1.8, 1.0 * s, '#2E5A86', col=True, cap='#6898C0')
            B('Body%d' % k, x, 9.4, 1.8 * s, 1.1, 3.4 * s, '#4A7AAA', 1.0 * s)
            S('Head%d' % k, x, 4.2 * s, 9.4, 1.6 * s, 1.6 * s, 1.3, '#5A8ABA')
            for i, side in enumerate((-1, 1)):
                S('Horn%d_%d' % (k, i), x + side * 0.8 * s, 4.9 * s, 9.4, 0.4, 1.1 * s, 0.4, '#A8CCE8')
                S('Arm%d_%d' % (k, i), x + side * 1.2 * s, 2.4 * s, 9.3, 0.7, 1.8 * s, 0.7, '#4A7AAA')
            eyes('Eye%d_' % k, x, 4.3 * s, 8.7, 0.32 * s, 0.26, '#8FF8FF')
    return out
N['landmark'] = landmark

# 늪은 풀과 덩굴, 동굴·유적은 빛 알갱이를 더한다
base_props = N['props']
GLOW = {'sleepforest': '#B8F0FFE6', 'ghosthall': '#A8D8FFE6', 'library': '#FFD890E6', 'kingroom': '#E8B0FFE6', 'templegate': '#9CE8FFE6',
        'ghostswamp': '#A0FFE0E6', 'sunken': '#C0FFF0E6', 'grave': '#C8FF80E6', 'statue': '#9CE8FFE6', 'deepnest': '#FFD890E6'}
def props(seed, style):
    out = base_props(seed, style)
    s = 3000 + seed * 10
    ground, patch = N['LOOK'][style][0], N['LOOK'][style][1]
    if N['BACKDROP'][style] == 'swamp':
        out.append(dict(kind='fern', count=26, seed=s, zMax=9.5, avoidZ=2.6, minScale=0.6, maxScale=1.1, colors=[patch, mix(patch, '#FFFFFF', 0.2)]))
        out.append(dict(kind='grass', count=60, seed=s + 1, zMax=9.5, colors=[patch, ground]))
    if style in ('hornycave', 'deepnest', 'kingroom'):
        out.append(dict(kind='mushroom', count=18, seed=s + 2, zMax=9.4, avoidZ=3.2, minScale=0.4, maxScale=1.0, colors=['#D89A48', '#C86A3A', '#E8C070']))
    if style in GLOW:
        out.append(dict(kind='firefly', count=30, seed=s + 3, zMin=-6, zMax=9, y=1, y2=6, colors=[GLOW[style]]))
    return out

rows = list(csv.reader(open(N['TABLE'], encoding='utf-8-sig')))
kind_of = {m['name']: m['kind'] for m in json.load(open(os.path.join(N['ROOT'], 'Assets', 'Resources', 'Game', 'monsters.json'), encoding='utf-8-sig'))['monsters']}
table_kinds = {r[2]: [kind_of[n.strip()] for n in r[5].split(',')] for r in rows[1:] if r[2] in ID}

henesys, forest = N['henesys'], N['forest']
parents = {p for p, _ in BRANCHES}
for index, (mid, name, style, total) in enumerate(FIELDS):
    seed = 300 + index
    N['save'](mid, dict(id=mid, name=name, halfWidth=46, halfDepth=10, spawnX=-38, spawnZ=0, backWall=henesys.get('backWall', True),
                        theme=N['theme'](seed, style), pieces=N['pieces'](seed, style), props=props(seed, style),
                        potionChance=forest.get('potionChance', 0), potions=forest.get('potions', []), etcChance=0, etc='',
                        monsters=N['spawns'](seed, table_kinds[name], total, mid in parents), portals=portals[mid], npcs=[]))

# 기존 맵의 포탈을 새 이웃으로 바꾼다
N['retarget']('swamp', 'sleepywood', 'm01', -38, 0)
N['retarget']('sleepywood', 'swamp', 'm03', 38, 0)
N['retarget']('sleepywood', 'anthill', 'm04', -38, 0)
N['retarget']('anthill', 'sleepywood', 'm04', 38, 0)
N['retarget']('anthill', 'temple', 'm05', -38, 0)
N['retarget']('temple', 'anthill', 'm09', 38, 0)

for r in rows[1:]:
    if r[2] in ID:
        r[7], r[8] = '구현', ID[r[2]]
with open(N['TABLE'], 'w', encoding='utf-8-sig', newline='') as f:
    csv.writer(f).writerows(rows)
print('완료', len(FIELDS))
