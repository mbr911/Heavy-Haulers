# Publish the locally generated Atbara GIS data without disturbing other local work.
$ErrorActionPreference = "Stop"

$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..\")).Path
$processed = Join-Path $repo "Temp\AtbaraGIS\processed"
$unityImport = Join-Path $repo "Temp\AtbaraGIS\unity_import"
$projectAssets = Join-Path $repo "Assets\HeavyHaulers"
$destination = Join-Path $projectAssets "World\Atbara\GISData"

function Require-Command($name) {
    if (-not (Get-Command $name -ErrorAction SilentlyContinue)) {
        throw "Required command not found: $name"
    }
}

function Copy-TreeWithoutOverwrite([string]$sourceRoot, [string]$targetRoot) {
    $sourcePrefix = (Resolve-Path -LiteralPath $sourceRoot).Path.TrimEnd([char]92)
    foreach ($sourceFile in Get-ChildItem -LiteralPath $sourceRoot -File -Recurse) {
        $relativePath = $sourceFile.FullName.Substring($sourcePrefix.Length).TrimStart([char[]]@([char]92, [char]47))
        $targetFile = Join-Path $targetRoot $relativePath
        if (Test-Path -LiteralPath $targetFile) {
            $sourceHash = (Get-FileHash -LiteralPath $sourceFile.FullName -Algorithm SHA256).Hash
            $targetHash = (Get-FileHash -LiteralPath $targetFile -Algorithm SHA256).Hash
            if ($sourceHash -ne $targetHash) {
                throw "A different file already exists at $targetFile. Nothing was overwritten; inspect this file before retrying."
            }
            continue
        }
        $targetDirectory = Split-Path -Parent $targetFile
        New-Item -ItemType Directory -Force -Path $targetDirectory | Out-Null
        Copy-Item -LiteralPath $sourceFile.FullName -Destination $targetFile
    }
}

Require-Command "git"

if (-not (Test-Path -LiteralPath $projectAssets)) {
    throw "Unity asset root not found: $projectAssets. Open the correct Heavy-Haulers repository folder."
}

$branch = (git -C $repo branch --show-current).Trim()
if ($branch -ne "chatgpt-edits") {
    throw "Open the chatgpt-edits branch first. Current branch: $branch"
}
if (-not (Test-Path -LiteralPath $processed)) { throw "Missing folder: $processed" }
if (-not (Test-Path -LiteralPath $unityImport)) { throw "Missing folder: $unityImport" }

$processedFiles = @(Get-ChildItem -LiteralPath $processed -File -Recurse)
$unityFiles = @(Get-ChildItem -LiteralPath $unityImport -File -Recurse)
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

# Resume safely after an interrupted copy: identical files are retained, missing files are copied,
# and conflicting files stop the publisher without overwriting either copy.
$sourceDestination = Join-Path $destination "source"
$unityDestination = Join-Path $destination "unity_import"
New-Item -ItemType Directory -Force -Path $sourceDestination, $unityDestination | Out-Null
Copy-TreeWithoutOverwrite $processed $sourceDestination
Copy-TreeWithoutOverwrite $unityImport $unityDestination

$attributesPath = Join-Path $destination ".gitattributes"
$attributesContent = @"
*.pbf filter=lfs diff=lfs merge=lfs -text
*.gpkg filter=lfs diff=lfs merge=lfs -text
*.tif filter=lfs diff=lfs merge=lfs -text
*.geojson filter=lfs diff=lfs merge=lfs -text
"@
if (Test-Path -LiteralPath $attributesPath) {
    if ((Get-Content -LiteralPath $attributesPath -Raw).Trim() -ne $attributesContent.Trim()) {
        throw "GISData .gitattributes already exists with different rules. It was not overwritten."
    }
} else {
    Set-Content -LiteralPath $attributesPath -Value $attributesContent -Encoding ascii
}

# A temporary index isolates this publication from every unrelated staged or unstaged file.
$tempIndex = Join-Path $env:TEMP ("hh-gis-index-" + [guid]::NewGuid().ToString("N"))
$oldIndex = $env:GIT_INDEX_FILE
try {
    $env:GIT_INDEX_FILE = $tempIndex
    git -C $repo read-tree $base
    if ($LASTEXITCODE -ne 0) { throw "Could not prepare an isolated Git index." }
    git -C $repo add -- "Assets/HeavyHaulers/World/Atbara/GISData"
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
    throw "GIS-only commit was created but push failed. Your unrelated working-tree changes remain untouched. The local GISData copy is safe; rerun after resolving the push issue. Check network access and Git LFS quota."
}

Write-Host ""
Write-Host "SUCCESS: Atbara GIS data committed and pushed to origin/chatgpt-edits." -ForegroundColor Green
Write-Host "Unity destination: Assets/HeavyHaulers/World/Atbara/GISData"
Write-Host "Uploaded source files: $($processedFiles.Count)"
Write-Host "Uploaded Unity conversion files: $($unityFiles.Count)"
