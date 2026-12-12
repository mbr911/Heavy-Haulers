# Publish the locally generated Atbara GIS data to the chatgpt-edits branch.
$ErrorActionPreference = "Stop"

$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$processed = Join-Path $repo "Temp\AtbaraGIS\processed"
$unityImport = Join-Path $repo "Temp\AtbaraGIS\unity_import"
$destination = Join-Path $repo "Assets\HeavyHaulers\World\Atbara\GISData"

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

$changes = git -C $repo status --porcelain
if ($LASTEXITCODE -ne 0) { throw "Could not read Git status." }
if ($changes) {
    throw "Your working tree has other changes. Commit or stash them before publishing GIS data; nothing was changed."
}

New-Item -ItemType Directory -Force -Path (Join-Path $destination "source") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $destination "unity_import") | Out-Null
Copy-Item (Join-Path $processed "*") (Join-Path $destination "source") -Recurse -Force
Copy-Item (Join-Path $unityImport "*") (Join-Path $destination "unity_import") -Recurse -Force

git -C $repo lfs version | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Git LFS is not installed. Install Git LFS before publishing; source files remain untouched." }
git -C $repo lfs install
if ($LASTEXITCODE -ne 0) { throw "Git LFS initialization failed." }
git -C $repo lfs track "Assets/Heavy-Haulers/World/Atbara/GISData/**/*.pbf"
git -C $repo lfs track "Assets/Heavy-Haulers/World/Atbara/GISData/**/*.gpkg"
git -C $repo lfs track "Assets/Heavy-Haulers/World/Atbara/GISData/**/*.tif"
git -C $repo lfs track "Assets/Heavy-Haulers/World/Atbara/GISData/**/*.geojson"
if ($LASTEXITCODE -ne 0) { throw "Could not configure Git LFS patterns." }

git -C $repo add ".gitattributes" "Assets/Heavy-Haulers/World/Atbara/GISData"
if ($LASTEXITCODE -ne 0) { throw "Git staging failed." }

git -C $repo commit -m "Add Atbara GIS source and Unity conversion data"
if ($LASTEXITCODE -ne 0) { throw "Git commit failed. Check Git identity and staged changes." }

git -C $repo push origin chatgpt-edits
if ($LASTEXITCODE -ne 0) {
    throw "Commit created locally, but push failed. Check network access and Git LFS quota, then push chatgpt-edits."
}

Write-Host ""
Write-Host "SUCCESS: Atbara GIS data committed and pushed to origin/chatgpt-edits." -ForegroundColor Green
Write-Host "Uploaded source files: $($processedFiles.Count)"
Write-Host "Uploaded Unity conversion files: $($unityFiles.Count)"
