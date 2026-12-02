# Crée "MaisonM-a-envoyer.zip" : le projet SANS node_modules, bin, obj, dist, sauvegardes ni secrets.
#   .\creer-archive.ps1
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path (Split-Path $root -Parent) 'MaisonM-a-envoyer.zip'
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('maisonm-' + [guid]::NewGuid())

# Dossiers et fichiers exclus (/XD = dossiers, /XF = fichiers)
robocopy $root $tmp /E /NFL /NDL /NJH /NJS /NP `
    /XD node_modules bin obj dist .angular .vs .git uploads design-sources sauvegardes `
    /XF .env *.user secrets.json | Out-Null

if (Test-Path $out) { Remove-Item $out -Force }
Compress-Archive -Path (Join-Path $tmp '*') -DestinationPath $out
Remove-Item $tmp -Recurse -Force
'{0} créé ({1:N1} Mo)' -f $out, ((Get-Item $out).Length / 1MB)
