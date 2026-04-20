# one-off rename script
import pathlib
root = pathlib.Path(__file__).resolve().parent
for p in root.rglob("*.cs"):
    if p.name.startswith("_rename"):
        continue
    t = p.read_text(encoding="utf-8")
    t = t.replace("VeloXWheel", "VeloxNeoWheel")
    t = t.replace("VeloXCar", "VeloxNeoChassis")
    t = t.replace("VeloXBase", "VeloxNeoBase")
    t = t.replace("namespace VeloX.Utils", "namespace VeloxNeo.Utils")
    t = t.replace("namespace VeloX.Audio", "namespace VeloxNeo.Audio")
    t = t.replace("namespace VeloX;", "namespace VeloxNeo;")
    t = t.replace("using VeloX.Audio", "using VeloxNeo.Audio")
    t = t.replace("using VeloX.Utils", "using VeloxNeo.Utils")
    t = t.replace("using VeloX;", "using VeloxNeo;")
    t = t.replace("static VeloX.", "static VeloxNeo.")
    t = t.replace('Group( "VeloX" )', 'Group( "VeloxNeo" )')
    t = t.replace("VeloX - ", "Lada 2108 - ")
    t = t.replace('Category = "VeloX"', 'Category = "VeloxNeo"')
    t = t.replace("Audio.Controller", "VeloxNeo.Audio.Controller")
    p.write_text(t, encoding="utf-8")
