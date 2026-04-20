$filePath = "Code\UI\VeloxNeoDriveTuneHud.razor.cs"
$content = Get-Content $filePath -Raw -Encoding UTF8

$pattern = '(?s)/// <summary>\s*/// [^\r\n]*\s*/// </summary>\s*public static class Lada2107NewWheelDefaults\s*\{.*?\}\s*'
$content = $content -replace $pattern, ""

$content = $content -replace "Lada2107NewWheelDefaults", "VeloxNeo.Vehicles.Lada2107.Lada2107Tune.Wheel"

[IO.File]::WriteAllText($filePath, $content, [System.Text.Encoding]::UTF8)
Write-Host "Updated Code\UI\VeloxNeoDriveTuneHud.razor.cs"
