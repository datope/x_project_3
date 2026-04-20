import re

filepath = 'Code/UI/VeloxNeoDriveTuneHud.razor.cs'
with open(filepath, 'r', encoding='utf-8') as f:
    content = f.read()

# Regex to remove the class definition
content = re.sub(r'/// <summary>\s*/// Р”РµС„РѕР»С‚С‹.*?public static class Lada2107NewWheelDefaults\s*\{.*?\}(?=\s*/// <summary>)', '', content, flags=re.DOTALL)
# It didn't match because of the russian characters. Let's match just public static class Lada2107NewWheelDefaults { ... } and the comments before it loosely
content = re.sub(r'/// <summary>[^/]*/// [^/]*/// </summary>\s*public static class Lada2107NewWheelDefaults\s*\{[^}]*\}\s*', '', content, flags=re.DOTALL)

# Replace all occurrences of Lada2107NewWheelDefaults
content = content.replace('Lada2107NewWheelDefaults', 'VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel')

with open(filepath, 'w', encoding='utf-8') as f:
    f.write(content)

print(f"Updated {filepath}")
