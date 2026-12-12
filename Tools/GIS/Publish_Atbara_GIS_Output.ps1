# Publish the locally generated Atbara GIS data without disturbing other local work.
$ErrorActionPreference = "Stop"

$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..\")).Path
$processed = Join-Path $repo "Temp\AtbaraGIS\processed"
$unityImport = Join-Path $repo "Temp\AtbaraGIS\unity_import"
$destination = Join-Path $repo "Assets\Heavy-Haulers\World\Atbara\GISData"

function Require-Command($name) {
    if (-not (Get-Command $name -ErrorAction SilentlyContinue)) {
        throw "Required command not found: $name"
    }
}

Require-Command "git"

$branch = (git -C $repo branch --show-current).Trim()
if ($branch -ne "chatgpt-edits") {
    throw "Open the chatgpt-edits branch first. Current branch: $branch"
}
if (-not (Test-Path $processed)) { throw "Missing folder: $processed" }
if (-not (Test-Path $unityImport)) { throw "Missing folder: $unityImport" }

$processedFiles = @(Get-ChildItem $processed -File -Recurse)
$unityFiles = @(Get-ChildItem $unityImport -File -Recurse)
if ($processedFiles.Count -eq 0 -or $unityFiles.Count -eq 0) {
    throw "The processed source data or Unity conversion output is empty. Nothing was uploaded."
}

# Fetch the current remote tip; no checkout, stash, reset, or normal-index staging is performed.
git -C $repo fetch origin chatgpt-edits
if ($LASTEXITCODE -ne 0) { throw "Could not fetch origin/chatgpt-edits. Check network access; no project changes were staged." }
$base = (git -C $repo rev-parse FETCH_HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or -not $base) { throw "Could not resolve the latest remote branch." }

git -C $repo lfs version | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Git LFS is not installed. Install Git LFS before publishing; source files remain untouched." }
git -C $repo lfs install
if ($LASTEXITCODE -ne 0) { throw "Git LFS initialization failed." }

if (Test-Path $destination) {
    throw "GIS destination already exists: $destination. It was not overwritten. The source data is safe."
}
New-Item -ItemType Directory -Force -Path (Join-Path $destination "source") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $destination "unity_import") | Out-Null
Copy-Item (Join-Path $processed "*") (Join-Path $destination "source") -Recurse -Force
Copy-Item (Join-Path $unityImport "*") (Join-Path $destination "unity_import") -Recurse -Force

@"
*.pbf filter=lfs diff=lfs merge=lfs -text
*.gpkg filter=lfs diff=lfs merge=lfs -text
*.tif filter=lfs diff=lfs merge=lfs -text
*.geojson filter=lfs diff=lfs merge=lfs -text
"@ | Set-Content -Encoding ascii (Join-Path $destination ".gitattributes")

# A temporary index isolates this publication from every unrelated staged or unstaged file.
$tempIndex = Join-Path $env:TEMP ("hh-gis-index-" + [guid]::NewGuid().ToString("N"))
$oldIndex = $env:GIT_INDEX_FILE
try {
    $env:GIT_INDEX_FILE = $tempIndex
    git -C $repo read-tree $base
    if ($LASTEXITCODE -ne 0) { throw "Could not prepare an isolated Git index." }
    git -C $repo add -- "Assets/Heavy-Haulers/World/Atbara/GISData"
    if ($LASTEXITCODE -ne 0) { throw "Could not stage GIS data in the isolated index." }
    $tree = (git -C $repo write-tree).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $tree) { throw "Could not write the GIS-only tree." }
    $commit = (git -C $repo -c user.name="Heavy Haulers GIS Publisher" -c user.email="gis-publisher@users.noreply.github.com" commit-tree $tree -p $base -m "Add Atbara GIS source and Unity conversion data").Trim()
    if ($LASTEXITCODE -ne 0 -or -not $commit) { throw "Could not create the GIS-only commit." }
} finally {
    if ($oldIndex) { $env:GIT_INDEX_FILE = $oldIndex } else { Remove-Item Env:GIT_INDEX_FILE -ErrorAction SilentlyContinue }
    Remove-Item $tempIndex -Force -ErrorAction SilentlyContinue
}

git -C $repo push origin ($commit + ":refs/heads/chatgpt-edits")
if ($LASTEXITCODE -ne 0) {
    throw "GIS-only commit was created but push failed. Your unrelated working-tree changes remain untouched. Check network access and Git LFS quota."
}

Write-Host ""
Write-Host "SUCCESS: Atbara GIS data committed and pushed to origin/chatgpt-edits." -ForegroundColor Green
Write-Host "Uploaded source files: $($processedFiles.Count)"
Write-Host "Uploaded Unity conversion files: $($unityFiles.Count)"
