# Publish only Unity-ready Atbara GIS assets; raw source data stays local under Temp.
$ErrorActionPreference = "Stop"

$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..\")).Path
$unityImport = Join-Path $repo "Temp\AtbaraGIS\unity_import"
$attributionSource = Join-Path $repo "Temp\AtbaraGIS\processed\ATTRIBUTION.txt"
$projectAssets = Join-Path $repo "Assets\HeavyHaulers"
$destination = Join-Path $projectAssets "World\Atbara\GISData"
$unityDestination = Join-Path $destination "unity_import"
$maxFileBytes = 95MB

function Require-Command([string]$name) {
    if (-not (Get-Command $name -ErrorAction SilentlyContinue)) {
        throw "Required command not found: $name"
    }
}

function Get-TreeCopyPlan([string]$sourceRoot, [string]$targetRoot, [string]$repoRelativeRoot) {
    $sourcePrefix = (Resolve-Path -LiteralPath $sourceRoot).Path.TrimEnd([char]92)
    $plan = @()
    foreach ($sourceFile in Get-ChildItem -LiteralPath $sourceRoot -File -Recurse) {
        if ($sourceFile.Length -ge $maxFileBytes) {
            throw "Unity-ready file exceeds the safe GitHub file limit (95 MB): $($sourceFile.FullName). Nothing was staged."
        }
        $relativePath = $sourceFile.FullName.Substring($sourcePrefix.Length).TrimStart([char[]]@([char]92, [char]47))
        $targetFile = Join-Path $targetRoot $relativePath
        $normalizedRelativePath = $relativePath -replace "\\\\", "/"
        $repoRelativePath = $repoRelativeRoot.TrimEnd("/") + "/" + $normalizedRelativePath
        $plan += [pscustomobject]@{
            Source = $sourceFile.FullName
            Target = $targetFile
            RepoPath = $repoRelativePath
        }
    }
    return $plan
}

function Assert-SafeReplacement($item, [string]$baseCommit) {
    if (-not (Test-Path -LiteralPath $item.Target)) { return }

    $sourceHash = (Get-FileHash -LiteralPath $item.Source -Algorithm SHA256).Hash
    $targetHash = (Get-FileHash -LiteralPath $item.Target -Algorithm SHA256).Hash
    if ($sourceHash -eq $targetHash) { return }

    $spec = $baseCommit + ":" + $item.RepoPath
    $trackedBlob = (git -C $repo rev-parse $spec 2>$null).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $trackedBlob) {
        throw "A different untracked file already exists at $($item.Target). Nothing was overwritten."
    }

    $targetBlob = (git -C $repo hash-object -- $item.Target).Trim()
    if ($LASTEXITCODE -ne 0 -or $targetBlob -ne $trackedBlob) {
        throw "A different locally modified file exists at $($item.Target). Nothing was overwritten."
    }
}

function Apply-CopyPlan($plan) {
    foreach ($item in $plan) {
        $sourceHash = (Get-FileHash -LiteralPath $item.Source -Algorithm SHA256).Hash
        if (Test-Path -LiteralPath $item.Target) {
            $targetHash = (Get-FileHash -LiteralPath $item.Target -Algorithm SHA256).Hash
            if ($sourceHash -eq $targetHash) { continue }
        }
        $targetDirectory = Split-Path -Parent $item.Target
        New-Item -ItemType Directory -Force -Path $targetDirectory | Out-Null
        Copy-Item -LiteralPath $item.Source -Destination $item.Target -Force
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
if (-not (Test-Path -LiteralPath $unityImport)) { throw "Missing folder: $unityImport" }
if (-not (Test-Path -LiteralPath $attributionSource)) { throw "Missing attribution file: $attributionSource" }

$unityFiles = @(Get-ChildItem -LiteralPath $unityImport -File -Recurse)
if ($unityFiles.Count -eq 0) { throw "Unity conversion output is empty. Nothing was uploaded." }
foreach ($required in @(
    "unity_gis_manifest.json",
    "terrain\atbara_heightmap_float32.raw",
    "terrain\atbara_heightmap_float32.hdr"
)) {
    if (-not (Test-Path -LiteralPath (Join-Path $unityImport $required))) {
        throw "Required Unity conversion output is missing: $required"
    }
}
$oversized = @($unityFiles | Where-Object { $_.Length -ge $maxFileBytes })
if ($oversized.Count -gt 0) {
    throw "At least one Unity-ready file exceeds 95 MB. Nothing was staged: $($oversized[0].FullName)"
}

# Confirm the remote base before making a GIS-only commit.
git -C $repo fetch origin chatgpt-edits
if ($LASTEXITCODE -ne 0) { throw "Could not fetch origin/chatgpt-edits. No project files were staged." }
$base = (git -C $repo rev-parse FETCH_HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or -not $base) { throw "Could not resolve the latest remote branch." }

# Copy only converted runtime inputs and attribution. The 1.7 GB FABDEM archive,
# PBF, GeoPackage, original DEM and handoff ZIP remain under ignored Temp/AtbaraGIS.
$copyPlan = @(Get-TreeCopyPlan $unityImport $unityDestination "Assets/HeavyHaulers/World/Atbara/GISData/unity_import")
$attributionTarget = Join-Path $destination "ATTRIBUTION.txt"
$copyPlan += [pscustomobject]@{
    Source = $attributionSource
    Target = $attributionTarget
    RepoPath = "Assets/HeavyHaulers/World/Atbara/GISData/ATTRIBUTION.txt"
}

# Preflight every collision before changing any destination file.
foreach ($item in $copyPlan) {
    Assert-SafeReplacement $item $base
}

New-Item -ItemType Directory -Force -Path $unityDestination | Out-Null
Apply-CopyPlan $copyPlan

# Stage only the two approved Unity-ready paths in an isolated index.
$tempIndex = Join-Path $env:TEMP ("hh-gis-index-" + [guid]::NewGuid().ToString("N"))
$oldIndex = $env:GIT_INDEX_FILE
try {
    $env:GIT_INDEX_FILE = $tempIndex
    git -C $repo read-tree $base
    if ($LASTEXITCODE -ne 0) { throw "Could not prepare an isolated Git index." }
    git -C $repo add -- "Assets/HeavyHaulers/World/Atbara/GISData/unity_import" "Assets/HeavyHaulers/World/Atbara/GISData/ATTRIBUTION.txt"
    if ($LASTEXITCODE -ne 0) { throw "Could not stage the approved Unity-ready GIS files." }
    $tree = (git -C $repo write-tree).Trim()
    if ($LASTEXITCODE -ne 0 -or -not $tree) { throw "Could not write the GIS-only tree." }
    $commit = (git -C $repo -c user.name="Heavy Haulers GIS Publisher" -c user.email="gis-publisher@users.noreply.github.com" commit-tree $tree -p $base -m "Add Atbara Unity-ready GIS assets")
    $commit = $commit.Trim()
    if ($LASTEXITCODE -ne 0 -or -not $commit) { throw "Could not create the GIS-only commit." }
} finally {
    if ($oldIndex) { $env:GIT_INDEX_FILE = $oldIndex } else { Remove-Item Env:GIT_INDEX_FILE -ErrorAction SilentlyContinue }
    Remove-Item $tempIndex -Force -ErrorAction SilentlyContinue
}

git -C $repo push origin ($commit + ":refs/heads/chatgpt-edits")
if ($LASTEXITCODE -ne 0) {
    throw "GIS-only commit was created but push failed. Local data remains safe. Resolve the push issue and rerun."
}

Write-Host ""
Write-Host "SUCCESS: Unity-ready Atbara GIS assets committed and pushed." -ForegroundColor Green
Write-Host "Unity destination: Assets/HeavyHaulers/World/Atbara/GISData"
Write-Host "Uploaded Unity conversion files: $($unityFiles.Count)"
Write-Host "Raw source archive, PBF, GeoPackage and original DEM were NOT uploaded."
