"""Таблица предметов для художника: world_list.py <папка набора> <Docs/world/OBJECTS.md>"""
import json,pathlib,sys
O=pathlib.Path(sys.argv[1]); info=json.loads((O/"objects.json").read_text(encoding="utf8")); G={"01_houses": "Дома и постройки", "02_nature": "Зелень, камни, небо", "03_yard": "Двор, стройка, парк, рынок", "04_road": "Дорога", "05_events": "Места, куда герой заходит", "06_obstacles": "Препятствия на дороге", "07_transport_animals": "Животные и машины", "08_items": "Предметы", "09_finale_chaos": "Финиш и внезапности"}
lim=lambda n:max(300,int(n*1.5/50+1)*50)
o=["# Список предметов мира","","Размер — ширина × глубина × высота в метрах. Лимит — сколько треугольников можно в новой версии. Части составных предметов перечислены под таблицами: их имена и точки опоры надо сохранить.",""]
for g,ru in G.items():
    o+=[f"## {g} — {ru}","","| Имя | Что это | Размер, м | Сейчас треугольников | Лимит |","|---|---|---|---:|---:|"]
    for i in info:
        if i["group"]==g: o.append(f"| `{i['id']}` | {i['ru']} | {' × '.join(map(str,i['size']))} | {i['tris']} | {lim(i['tris'])} |")
    o.append("")
    for i in info:
        if i["group"]==g and i["scene"] and len(i["parts"])>1:
            o+=[f"**`{i['id']}`** — части:",""]+[f"- `{p['name']}`"+(f" — {p['ru']}" if p["ru"] and p["ru"]!=i["ru"] else "")+f", {p['tris']} тр." for p in i["parts"]]+[""]
t="\n".join(o); (O/"OBJECTS.md").write_text(t,encoding="utf8"); pathlib.Path(sys.argv[2]).write_text(t,encoding="utf8"); print(len(info),"предметов в списке")
