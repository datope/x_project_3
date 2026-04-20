$filePath = "Code/UI/VehicleMusicPanel.cs"
$text = Get-Content $filePath -Raw -Encoding UTF8

# Check if the file has mojibake (e.g. Р)
if ($text -match 'Р') {
    # It has mojibake. Convert to Win1251 bytes.
    $bytes = [System.Text.Encoding]::GetEncoding(1251).GetBytes($text)
    # Decode those bytes as UTF-8
    $fixedText = [System.Text.Encoding]::UTF8.GetString($bytes)
    
    # Save back
    Set-Content -Path $filePath -Value $fixedText -Encoding UTF8
    Write-Host "Fixed: $filePath"
} else {
    Write-Host "No mojibake found in $filePath"
}
