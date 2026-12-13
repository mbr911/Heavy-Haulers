[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$gisRoot = Join-Path $repoRoot "Assets\HeavyHaulers\World\Atbara\GISData\unity_import"
$polygonPath = Join-Path $gisRoot "vectors\03_multipolygons.geojson"
$linePath = Join-Path $gisRoot "vectors\01_lines.geojson"
$scopePath = Join-Path $repoRoot "Assets\HeavyHaulers\World\Atbara\atbara_launch_area_scope.json"
$outputRoot = Join-Path $repoRoot "Temp\AtbaraGIS\analysis"

foreach ($required in @($polygonPath, $linePath, $scopePath)) {
    if (-not (Test-Path -LiteralPath $required -PathType Leaf)) {
        throw "Required Atbara GIS input is missing: $required"
    }
}

$scope = Get-Content -LiteralPath $scopePath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($scope.area_id -ne "atbara_north_bank_mvp") {
    throw "Unexpected Atbara launch scope ID; refusing to analyze a different scope."
}

New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null

function Get-OsmTags {
    param([Parameter(Mandatory=$true)]$Properties)

    $tags = @{}
    foreach ($property in $Properties.PSObject.Properties) {
        if ($null -ne $property.Value -and $property.Name -ne "other_tags") {
            $tags[$property.Name] = [string]$property.Value
        }
    }

    $raw = [string]$Properties.other_tags
    if ($raw) {
        $matches = [regex]::Matches($raw, '"((?:[^"\\]|\\.)*)"\s*=>\s*"((?:[^"\\]|\\.)*)"')
        foreach ($match in $matches) {
            try {
                $key = ConvertFrom-Json -InputObject ('"' + $match.Groups[1].Value + '"')
                $value = ConvertFrom-Json -InputObject ('"' + $match.Groups[2].Value + '"')
                $tags[[string]$key] = [string]$value
            } catch {
                # Ignore malformed optional hstore pairs; preserve the remaining source tags.
            }
        }
    }
    return $tags
}

function Get-FeatureBounds {
    param($Geometry)
    if ($null -eq $Geometry -or $null -eq $Geometry.coordinates) { return $null }

    $minX = [double]::PositiveInfinity
    $minY = [double]::PositiveInfinity
    $maxX = [double]::NegativeInfinity
    $maxY = [double]::NegativeInfinity
    $stack = [System.Collections.Stack]::new()
    $stack.Push($Geometry.coordinates)

    while ($stack.Count -gt 0) {
        $node = $stack.Pop()
        if ($null -eq $node) { continue }
        if ($node -is [System.Array] -or $node -is [System.Collections.IList]) {
            if ($node.Count -ge 2 -and $node[0] -is [ValueType] -and $node[1] -is [ValueType]) {
                $x = [double]$node[0]
                $y = [double]$node[1]
                if ($x -lt $minX) { $minX = $x }
                if ($x -gt $maxX) { $maxX = $x }
                if ($y -lt $minY) { $minY = $y }
                if ($y -gt $maxY) { $maxY = $y }
            } else {
                foreach ($child in $node) { $stack.Push($child) }
            }
        }
    }

    if ([double]::IsInfinity($minX)) { return $null }
    return @($minX, $minY, $maxX, $maxY)
}

function Get-FeatureName {
    param($Tags)
    foreach ($key in @("name:ar", "name", "name:en")) {
        if ($Tags.ContainsKey($key) -and $Tags[$key]) { return [string]$Tags[$key] }
    }
    return $null
}

Write-Host "Reading multipolygon layer (this may take a little while)..."
$polygonJson = Get-Content -LiteralPath $polygonPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($polygonJson.type -ne "FeatureCollection") { throw "Multipolygon input is not a GeoJSON FeatureCollection." }

$riverCandidates = [System.Collections.Generic.List[object]]::new()
$boundaryCandidates = [System.Collections.Generic.List[object]]::new()
$landuseCounts = @{}
$placeCounts = @{}
$polygonTotal = 0

foreach ($feature in $polygonJson.features) {
    $polygonTotal++
    $properties = $feature.properties
    $tags = Get-OsmTags -Properties $properties
    $bounds = Get-FeatureBounds -Geometry $feature.geometry
    if ($null -eq $bounds) { continue }

    $waterway = ([string]$tags["waterway"]).ToLowerInvariant()
    $natural = ([string]$tags["natural"]).ToLowerInvariant()
    $water = ([string]$tags["water"]).ToLowerInvariant()
    if ($waterway -in @("riverbank", "river") -or ($natural -eq "water" -and $water -in @("river", "canal"))) {
        $sourceId = $properties.osm_id
        if ($null -eq $sourceId) { $sourceId = $properties.osm_way_id }
        if ($null -eq $sourceId) { $sourceId = $properties.id }
        $riverCandidates.Add([pscustomobject]@{
            type = "Feature"
            properties = [pscustomobject]@{
                source_id = $sourceId
                name = Get-FeatureName -Tags $tags
                waterway = $(if ($waterway) { $waterway } else { $null })
                natural = $(if ($natural) { $natural } else { $null })
                water = $(if ($water) { $water } else { $null })
                bounds_wgs84 = $bounds
                candidate_role = "river_or_water_polygon_review_only"
            }
            geometry = $feature.geometry
        })
    }

    $landuse = ([string]$tags["landuse"]).ToLowerInvariant()
    if ($landuse) {
        if (-not $landuseCounts.ContainsKey($landuse)) { $landuseCounts[$landuse] = 0 }
        $landuseCounts[$landuse]++
    }

    $place = ([string]$tags["place"]).ToLowerInvariant()
    if ($place) {
        if (-not $placeCounts.ContainsKey($place)) { $placeCounts[$place] = 0 }
        $placeCounts[$place]++
    }

    $boundary = ([string]$tags["boundary"]).ToLowerInvariant()
    if ($boundary -eq "administrative" -or $place -in @("city", "town", "suburb", "quarter", "neighbourhood")) {
        $sourceId = $properties.osm_id
        if ($null -eq $sourceId) { $sourceId = $properties.osm_way_id }
        if ($null -eq $sourceId) { $sourceId = $properties.id }
        $boundaryCandidates.Add([pscustomobject]@{
            type = "Feature"
            properties = [pscustomobject]@{
                source_id = $sourceId
                name = Get-FeatureName -Tags $tags
                boundary = $(if ($boundary) { $boundary } else { $null })
                admin_level = $tags["admin_level"]
                place = $(if ($place) { $place } else { $null })
                landuse = $(if ($landuse) { $landuse } else { $null })
                bounds_wgs84 = $bounds
                candidate_role = "administrative_or_settlement_polygon_review_only"
            }
            geometry = $feature.geometry
        })
    }
}

$riverOutput = Join-Path $outputRoot "atbara_river_polygon_candidates.geojson"
$boundaryOutput = Join-Path $outputRoot "atbara_admin_settlement_candidates.geojson"
@{ type = "FeatureCollection"; features = @($riverCandidates) } |
    ConvertTo-Json -Depth 100 -Compress |
    Set-Content -LiteralPath $riverOutput -Encoding UTF8
@{ type = "FeatureCollection"; features = @($boundaryCandidates) } |
    ConvertTo-Json -Depth 100 -Compress |
    Set-Content -LiteralPath $boundaryOutput -Encoding UTF8

Write-Host "Reading line layer (this may take a little while)..."
$lineJson = Get-Content -LiteralPath $linePath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($lineJson.type -ne "FeatureCollection") { throw "Line input is not a GeoJSON FeatureCollection." }

$roadCounts = @{}
$nonRoadCounts = @{}
$lineTotal = 0
foreach ($feature in $lineJson.features) {
    $lineTotal++
    $tags = Get-OsmTags -Properties $feature.properties
    $highway = ([string]$tags["highway"]).ToLowerInvariant()
    $railway = ([string]$tags["railway"]).ToLowerInvariant()
    $power = ([string]$tags["power"]).ToLowerInvariant()
    $waterway = ([string]$tags["waterway"]).ToLowerInvariant()

    if ($highway) {
        if (-not $roadCounts.ContainsKey($highway)) { $roadCounts[$highway] = 0 }
        $roadCounts[$highway]++
    } elseif ($railway) {
        $key = "railway:$railway"
        if (-not $nonRoadCounts.ContainsKey($key)) { $nonRoadCounts[$key] = 0 }
        $nonRoadCounts[$key]++
    } elseif ($power) {
        $key = "power:$power"
        if (-not $nonRoadCounts.ContainsKey($key)) { $nonRoadCounts[$key] = 0 }
        $nonRoadCounts[$key]++
    } elseif ($waterway) {
        $key = "waterway:$waterway"
        if (-not $nonRoadCounts.ContainsKey($key)) { $nonRoadCounts[$key] = 0 }
        $nonRoadCounts[$key]++
    } else {
        $key = "other_non_highway_line"
        if (-not $nonRoadCounts.ContainsKey($key)) { $nonRoadCounts[$key] = 0 }
        $nonRoadCounts[$key]++
    }
}

$report = [ordered]@{
    scope_id = $scope.area_id
    scope_status = $scope.approval.status
    analysis_mode = "diagnostic_only_no_clipping_no_boundary_approval"
    counts = [ordered]@{
        multipolygon_features_scanned = $polygonTotal
        line_features_scanned = $lineTotal
        river_polygon_candidates = $riverCandidates.Count
        administrative_or_settlement_polygon_candidates = $boundaryCandidates.Count
    }
    landuse_polygon_counts = $landuseCounts
    place_polygon_counts = $placeCounts
    highway_line_counts = $roadCounts
    nonroad_line_counts_excluded_from_road_network = $nonRoadCounts
    candidate_files = @(
        "Temp/AtbaraGIS/analysis/atbara_river_polygon_candidates.geojson",
        "Temp/AtbaraGIS/analysis/atbara_admin_settlement_candidates.geojson"
    )
    safety = @(
        "Candidate geometries are not an approved playable boundary.",
        "Review river candidates to identify the correct Nile bank and connected shoreline.",
        "Review settlement/admin candidates against the approved north-bank urban scope.",
        "Only features with a highway tag are counted as road classes.",
        "No DEM/vector clipping, chunk registration, terrain placement, or map activation was performed."
    )
}

$reportPath = Join-Path $outputRoot "atbara_launch_boundary_analysis.json"
$report | ConvertTo-Json -Depth 30 |
    Set-Content -LiteralPath $reportPath -Encoding UTF8

Write-Host ""
Write-Host "Atbara boundary analysis completed."
Write-Host "Report: $reportPath"
Write-Host "River polygon candidates: $($riverCandidates.Count)"
Write-Host "Admin/settlement candidates: $($boundaryCandidates.Count)"
Write-Host "Highway classes:"
$roadCounts.GetEnumerator() | Sort-Object Name | Format-Table -AutoSize
Write-Host "Diagnostic only: no playable boundary was created or approved."
