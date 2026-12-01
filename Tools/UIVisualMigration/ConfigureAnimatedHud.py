"""Catalogue UI silhouette geometry; never rewrites source image pixels."""
from pathlib import Path
import json
import math

ROOT = Path(__file__).resolve().parents[2]
TARGET = ROOT / "Integration/ApprovedEditorV2/UnityProject/Assets/Resources/BistroBuilder/UI/AnimatedHud/catalog.json"

def point(x, y):
    return {"x": round(x, 3), "y": round(y, 3)}

def shape(points, part):
    return {"part": part, "points": [point(*p) for p in points]}

def ellipse(x, y, rx, ry, part):
    return shape([(x + rx * math.cos(i * math.tau / 64), y + ry * math.sin(i * math.tau / 64)) for i in range(64)], part)

def bubble(left, top, width, height, tail, part):
    radius = height * .43
    points = []
    for x, y, start in [(left+radius,top+radius,180),(left+width-radius,top+radius,270),
                        (left+width-radius,top+height-radius,0),(left+radius,top+height-radius,90)]:
        for i in range(9):
            angle = math.radians(start + i*90/8)
            points.append((x+radius*math.cos(angle), y+radius*math.sin(angle)))
        if start == 0:
            points.extend(tail)
    return shape(points, part)

def stroke(points, thickness, part):
    sides = [[], []]
    for i, (x,y) in enumerate(points):
        before = points[max(0,i-1)]; after = points[min(len(points)-1,i+1)]
        dx,dy = after[0]-before[0],after[1]-before[1]
        length=math.hypot(dx,dy)
        for side,sign in enumerate([1,-1]):
            sides[side].append((x-sign*dy/length*thickness/2,y+sign*dx/length*thickness/2))
    return shape(sides[0]+list(reversed(sides[1])),part)

shapes = [
    stroke([(376,562),(401,500),(441,439),(481,399),(529,368),(600,326),(675,296),(754,279),(825,274),(895,278),
            (974,299),(1041,332),(1100,383),(1150,431),(1180,465),(1220,535),(1248,607),(1258,670)],27,-1),
    ellipse(788,674,280,282,4), ellipse(320,678,128,132,0),
    bubble(359,126,261,150,[(543,275),(532,308),(502,276)],1),ellipse(529,368,60,60,1),
    bubble(775,39,235,140,[(922,177),(899,224),(875,178)],2),ellipse(895,280,46,47,2),
    bubble(1169,234,243,151,[(1270,384),(1234,418),(1241,381)],3),ellipse(1178,462,47,48,3),
]
config = {
    "coins":{"x":92,"y":170,"width":1020,"height":906},
    "gauge":{"x":120,"y":250,"width":985,"height":700},
    "weather":{"x":20,"y":20,"width":480,"height":480},
    "speed":{"x":0,"y":0,"width":1536,"height":1024},
    "needleCenter":point(620,744),"needleRestAngle":35.5,"hubRadius":70,
    "needle":[point(628,723),point(926,518),point(937,519),point(936,529),point(677,738),point(640,753)],
    "speedShapes":shapes,
    "controls":[
        {"name":"Pause","x":190,"y":543,"width":266,"height":268,"part":0,"multiplier":0},
        {"name":"Speed1","x":350,"y":120,"width":280,"height":190,"part":1,"multiplier":1},
        {"name":"Speed2","x":766,"y":32,"width":253,"height":199,"part":2,"multiplier":2},
        {"name":"Speed3","x":1162,"y":226,"width":264,"height":199,"part":3,"multiplier":3},
        {"name":"Play","x":503,"y":390,"width":570,"height":568,"part":4,"multiplier":0},
    ]
}
TARGET.write_text(json.dumps(config,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
print(TARGET)
