# 월드맵 창의 데이터(Assets/Resources/Game/world_map.json)를 만든다. 실행: python -I Design/gen_worldmap.py
# 이름·지역·레벨·몬스터는 world_maps.csv, 연결은 각 맵 파일의 포탈, 자리는 아래의 배치표를 따른다.
import os, csv, json, math

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MAPS = os.path.join(ROOT, 'Assets', 'Resources', 'Maps')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Game', 'world_map.json')
WIDTH, HEIGHT = 32.0, 21.0                 # 배치 좌표의 크기(왼쪽 위가 0,0)
MIN_GAP = 46.0                             # 1680×820 화면에서 두 점 사이의 최소 거리(픽셀)

TOWNS = {'perion': None}
TOWN_POS = {'plateau': (16, 2), 'kerning': (4, 9), 'henesys': (16, 17), 'forest': (29, 9), 'lith': (4, 18), 'sleepywood': (15, 10)}

def seq(prefix, first, last): return ['%s%02d' % (prefix, i) for i in range(first, last + 1)]

# 본길: (차례대로의 맵, 꺾이는 점). 마을은 정해진 자리에 두고, 사이의 맵은 길 위에 고르게 놓는다.
PATHS = [
    (['lith'] + seq('s', 1, 8) + ['henesys'], [(4, 18), (7, 19.6), (13, 19.6), (16, 17)]),
    (['henesys'] + seq('e', 1, 9) + ['forest'], [(16, 17), (22, 19), (28, 16), (29, 9)]),
    (['forest'] + seq('n', 1, 12) + ['plateau'], [(29, 9), (30, 4), (25, 1.2), (16, 2)]),
    (['plateau'] + seq('w', 1, 11) + ['kerning'], [(16, 2), (9, 1.2), (5, 3), (4, 9)]),
    (['kerning'] + seq('r', 1, 8) + ['lith'], [(4, 9), (1, 11), (1, 17), (4, 18)]),
    (['kerning', 'swamp'] + seq('m', 1, 3) + ['sleepywood'], [(4, 9), (15, 10)]),
    (['sleepywood', 'm04', 'anthill'] + seq('m', 5, 9) + ['temple'], [(15, 10), (18, 13.4), (23, 12.6), (23.6, 7), (19, 5.4), (13, 5.8)]),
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
    pos[mid] = (pos[parent][0] + dx, pos[parent][1] + dy)

assert set(pos) == set(table), set(table) ^ set(pos)
pixel = lambda p: (p[0] / WIDTH * 1680, p[1] / HEIGHT * 820)
ids = sorted(pos)
close = [(a, b, round(math.dist(pixel(pos[a]), pixel(pos[b])))) for i, a in enumerate(ids) for b in ids[i + 1:] if math.dist(pixel(pos[a]), pixel(pos[b])) < MIN_GAP]
outside = [i for i in ids if not (0 <= pos[i][0] <= WIDTH and 0 <= pos[i][1] <= HEIGHT)]
if close or outside:
    raise SystemExit('겹치는 점: %s / 밖으로 나간 점: %s' % (close, outside))

regions = list(dict.fromkeys(r[1] for r in rows))
maps = [dict(id=r[8], name=r[2], x=round(pos[r[8]][0], 2), y=round(pos[r[8]][1], 2), region=regions.index(r[1]), town=r[3] == '마을',
             level='' if r[4] == '-' else r[4], monsters=r[5]) for r in rows]
body = json.dumps(dict(width=WIDTH, height=HEIGHT, regions=regions, maps=maps, links=[dict(a=a, b=b) for a, b in links]), ensure_ascii=False, indent=1)
open(OUT, 'w', encoding='utf-8', newline='\r\n').write(body + '\n')
print('완료', len(maps), '연결', len(links))
