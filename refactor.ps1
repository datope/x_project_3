$oldName = "Lada2108"
$newName = "VeloxNeo"

# Rename base directory
$basePath = "Code\Game\Vehicle\Lada2108"
if (Test-Path $basePath) {
    Rename-Item -Path $basePath -NewName "VeloxNeo"
}

# Replace contents in Code and Assets
$extensions = @("*.cs", "*.razor", "*.scss", "*.prefab", "*.scene", "*.py")
foreach ($ext in $extensions) {
    Get-ChildItem -Path "Code", "Assets" -Filter $ext -Recurse | ForEach-Object {
        $content = Get-Content $_.FullName -Raw
        if ($content -match $oldName -or $content -match "lada2108") {
            $content = $content -replace $oldName, $newName
            $content = $content -replace "lada2108", "veloxneo"
            [IO.File]::WriteAllText($_.FullName, $content, [System.Text.Encoding]::UTF8)
            Write-Host "Updated content in $($_.FullName)"
        }
    }
}

# Rename files
function RenameFiles($path) {
    Get-ChildItem -Path $path -Recurse | Where-Object { $_.Name -match $oldName -or $_.Name -match "lada2108" } | Sort-Object -Property @{Expression={$_.FullName.Length}; Descending=$true} | ForEach-Object {
        $newNameFile = $_.Name -replace $oldName, $newName
        $newNameFile = $newNameFile -replace "lada2108", "veloxneo"
        Rename-Item -Path $_.FullName -NewName $newNameFile
        Write-Host "Renamed $($_.FullName) -> $newNameFile"
    }
}

RenameFiles "Code"
RenameFiles "Assets"
