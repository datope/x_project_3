# one-off rename script
import pathlib
root = pathlib.Path(__file__).resolve().parent
for p in root.rglob("*.cs"):
    if p.name.startswith("_rename"):
        continue
    t = p.read_text(encoding="utf-8")
    t = t.replace("VeloXWheel", "Lada2108Wheel")
    t = t.replace("VeloXCar", "Lada2108Chassis")
    t = t.replace("VeloXBase", "Lada2108Base")
    t = t.replace("namespace VeloX.Utils", "namespace Lada2108.Utils")
    t = t.replace("namespace VeloX.Audio", "namespace Lada2108.Audio")
    t = t.replace("namespace VeloX;", "namespace Lada2108;")
    t = t.replace("using VeloX.Audio", "using Lada2108.Audio")
    t = t.replace("using VeloX.Utils", "using Lada2108.Utils")
    t = t.replace("using VeloX;", "using Lada2108;")
    t = t.replace("static VeloX.", "static Lada2108.")
    t = t.replace('Group( "VeloX" )', 'Group( "Lada2108" )')
    t = t.replace("VeloX - ", "Lada 2108 - ")
    t = t.replace('Category = "VeloX"', 'Category = "Lada2108"')
    t = t.replace("Audio.Controller", "Lada2108.Audio.Controller")
    p.write_text(t, encoding="utf-8")
