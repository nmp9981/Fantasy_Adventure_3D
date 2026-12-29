# 월드맵 창의 데이터(Assets/Resources/Game/world_map.json)를 만든다. 실행: python -I Design/gen_worldmap.py
# 이름·지역·레벨·몬스터는 world_maps.csv, 연결은 각 맵 파일의 포탈, 자리는 아래의 배치표를 따른다.
import os, csv, json, math

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MAPS = os.path.join(ROOT, 'Assets', 'Resources', 'Maps')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Game', 'world_map.json')
WIDTH, HEIGHT = 500.0, 429.0              # 배경 그림(Resources/Game/world_map_bg.png)의 크기. 자리는 그림의 픽셀 좌표
SCALE = 788.0 / HEIGHT                    # 화면에서 그림이 커지는 비율(지도 영역 높이 788)
MIN_GAP = 34.0                            # 화면에서 두 점 사이의 최소 거리(픽셀)
BRANCH_UNIT = 17.0                        # 갈림길 거리 1칸의 그림 픽셀
LAND = (28.0, 40.0, 466.0, 392.0)         # 점을 둘 수 있는 섬의 범위(왼, 위, 오른, 아래)

TOWN_POS = {'plateau': (185, 63), 'kerning': (100, 160), 'henesys': (250, 345), 'forest': (400, 180), 'lith': (92, 332), 'sleepywood': (248, 191)}
# 포탈은 있지만 지도를 가로질러서 선은 그리지 않는 연결
HIDDEN = {('henesys', 'kerning')}

def seq(prefix, first, last): return ['%s%02d' % (prefix, i) for i in range(first, last + 1)]

# 본길: (차례대로의 맵, 그림의 길을 따라 꺾이는 점). 마을은 정해진 자리에 두고, 사이의 맵은 길 위에 고르게 놓는다.
PATHS = [
    (['lith'] + seq('s', 1, 8) + ['henesys'], [(92, 332), (112, 305), (165, 296), (196, 312), (204, 332), (250, 345)]),
    (['henesys'] + seq('e', 1, 9) + ['forest'], [(250, 345), (298, 338), (352, 305), (354, 262), (330, 235), (362, 215), (400, 180)]),
    (['forest'] + seq('n', 1, 12) + ['plateau'], [(400, 180), (375, 168), (335, 157), (310, 140), (270, 123), (245, 92), (215, 74), (185, 63)]),
    (['plateau'] + seq('w', 1, 11) + ['kerning'], [(185, 63), (168, 98), (135, 108), (125, 135), (148, 155), (125, 174), (100, 160)]),
    (['kerning'] + seq('r', 1, 8) + ['lith'], [(100, 160), (135, 178), (150, 215), (145, 250), (122, 278), (92, 332)]),
    (['kerning', 'swamp'] + seq('m', 1, 3) + ['sleepywood'], [(100, 160), (150, 182), (190, 197), (248, 191)]),
    (['sleepywood', 'm04', 'anthill'] + seq('m', 5, 9) + ['temple'], [(248, 191), (288, 200), (302, 240), (272, 275), (225, 280), (192, 255), (200, 222)]),
]
# 갈림길: 맵 -> (붙어 있는 맵에서의 거리)
BRANCHES = {
    's09': (0, -2), 's10': (0, -2), 's11': (0, -2), 's12': (-2, -0.6),
    'e10': (0, -2), 'e11': (-0.4, -2), 'e12': (-2, -0.4), 'e13': (-1.8, -1.2), 'e14': (-2, -0.6), 'e15': (-1.8, -1), 'e16': (-2.2, 0),
    'n13': (-1.6, 1.4), 'n14': (-2, 0.8), 'n15': (-1.4, -1.2), 'n16': (-1.2, 1.8), 'n17': (0, 2), 'n18': (2, 0.2), 'n19': (2, 0.2),
    'w12': (-0.2, 1.8), 'w13': (0.6, 2), 'w14': (0.2, 2), 'w15': (1.9, 0.6), 'w16': (0.2, 3.4), 'w17': (2, 0),
    'r09': (2.2, 0.2), 'r10': (2.2, 0), 'r11': (2.2, 0),
    'm10': (-0.3, -2), 'm11': (0, 2.2), 'm12': (2, 0.2), 'm13': (-1.2, 2), 'm14': (1.9, 0.8), 'm15': (2, -0.4), 'm16': (-0.4, -2),
}

def along(points, t):
    lengths = [math.dist(a, b) for a, b in zip(points, points[1:])]
    d = t * sum(lengths)
    for (a, b), length in zip(zip(points, points[1:]), lengths):
        if d <= length:
            u = d / length
            return (a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u)
        d -= length
    return points[-1]

rows = list(csv.reader(open(os.path.join(ROOT, 'Design', 'world_maps.csv'), encoding='utf-8-sig')))[1:]
table = {r[8]: r for r in rows}
portals = {i: [p['target'] for p in json.load(open(os.path.join(MAPS, i + '.json'), encoding='utf-8-sig'))['portals']] for i in table}
links = sorted({tuple(sorted((a, b))) for a, targets in portals.items() for b in targets})

pos = dict(TOWN_POS)
for ids, points in PATHS:
    for k, mid in enumerate(ids):
        if mid not in pos:
            pos[mid] = along(points, k / (len(ids) - 1))
for mid, (dx, dy) in BRANCHES.items():          # 위에 적은 차례대로(먼 갈림길은 가까운 것 뒤)
    parent = next(t for t in portals[mid] if t in pos)
    pos[mid] = (pos[parent][0] + dx * BRANCH_UNIT, pos[parent][1] + dy * BRANCH_UNIT)

# 겹치는 점은 서로 밀어낸다. 마을은 그림의 마을 표시 위에 그대로 둔다.
want = (MIN_GAP + 1.5) / SCALE
order = sorted(pos)
for _ in range(3000):
    moved = False
    for i, a in enumerate(order):
        for b in order[i + 1:]:
            dx, dy = pos[b][0] - pos[a][0], pos[b][1] - pos[a][1]
            d = math.hypot(dx, dy)
            if d >= want or (a in TOWN_POS and b in TOWN_POS):
                continue
            ux, uy = (dx / d, dy / d) if d > 1e-6 else (1.0, 0.0)
            push = (want - d) * 0.5
            wa, wb = (0, 2) if a in TOWN_POS else (2, 0) if b in TOWN_POS else (1, 1)
            pos[a] = (pos[a][0] - ux * push * wa, pos[a][1] - uy * push * wa)
            pos[b] = (pos[b][0] + ux * push * wb, pos[b][1] + uy * push * wb)
            moved = True
    for mid in order:
        if mid not in TOWN_POS:
            pos[mid] = (min(max(pos[mid][0], LAND[0]), LAND[2]), min(max(pos[mid][1], LAND[1]), LAND[3]))
    if not moved:
        break

assert set(pos) == set(table), set(table) ^ set(pos)
pixel = lambda p: (p[0] * SCALE, p[1] * SCALE)
ids = sorted(pos)
close = [(a, b, round(math.dist(pixel(pos[a]), pixel(pos[b])))) for i, a in enumerate(ids) for b in ids[i + 1:] if math.dist(pixel(pos[a]), pixel(pos[b])) < MIN_GAP]
outside = [i for i in ids if not (0 <= pos[i][0] <= WIDTH and 0 <= pos[i][1] <= HEIGHT)]
if close or outside:
    raise SystemExit('겹치는 점: %s / 밖으로 나간 점: %s' % (close, outside))

regions = list(dict.fromkeys(r[1] for r in rows))
maps = [dict(id=r[8], name=r[2], x=round(pos[r[8]][0], 2), y=round(pos[r[8]][1], 2), region=regions.index(r[1]), town=r[3] == '마을',
             hidden=r[1] == '중앙 늪·던전' and r[3] != '마을',   # 슬리피우드 지역은 마을만 점으로 보인다
             level='' if r[4] == '-' else r[4], monsters=r[5]) for r in rows]
body = json.dumps(dict(width=WIDTH, height=HEIGHT, regions=regions, maps=maps, links=[dict(a=a, b=b, hidden=(a, b) in HIDDEN) for a, b in links]), ensure_ascii=False, indent=1)
open(OUT, 'w', encoding='utf-8', newline='\r\n').write(body + '\n')
print('완료', len(maps), '연결', len(links))
