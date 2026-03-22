param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("dp", "jsonstore")]
    [string]$Target,

    [int]$Seconds = 15
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot

switch ($Target) {
    "dp" {
        $project = Join-Path $root "Fuzzing\LevenshteinAlgorithm.Fuzzing.Dp\LevenshteinAlgorithm.Fuzzing.Dp.csproj"
        $assemblyName = "LevenshteinAlgorithm.Fuzzing.Dp"
        $instrumentPrefix = "LevenshteinAlgorithm.LevenshteinDp"
        $seedCorpus = Join-Path $root "datasets\seed-corpus\dp"
        $artifactRoot = Join-Path $root "artifacts\fuzz\dp"
    }
    "jsonstore" {
        $project = Join-Path $root "Fuzzing\LevenshteinAlgorithm.Fuzzing.JsonStore\LevenshteinAlgorithm.Fuzzing.JsonStore.csproj"
        $assemblyName = "LevenshteinAlgorithm.Fuzzing.JsonStore"
        $instrumentPrefix = "LevenshteinAlgorithm.JsonStore"
        $seedCorpus = Join-Path $root "datasets\seed-corpus\jsonstore"
        $artifactRoot = Join-Path $root "artifacts\fuzz\jsonstore"
    }
}

$runId = Get-Date -Format "yyyyMMdd-HHmmss"
$publishDir = Join-Path $root ("artifacts\publish\" + $assemblyName + "\" + $runId)
$artifactDir = Join-Path $artifactRoot $runId
$corpusDir = Join-Path $artifactDir "corpus"
$nugetConfig = Join-Path $root "NuGet.Config"
$env:DOTNET_ROLL_FORWARD = "Major"

New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
New-Item -ItemType Directory -Force -Path $artifactDir | Out-Null
New-Item -ItemType Directory -Force -Path $corpusDir | Out-Null
Copy-Item (Join-Path $seedCorpus "*") $corpusDir -Force

Write-Host "[0/3] Restore local dotnet tools"
dotnet tool restore --configfile $nugetConfig

Write-Host "[1/3] Publish $assemblyName"
dotnet publish $project -c Release -r win-x64 --self-contained true -o $publishDir --configfile $nugetConfig

$assemblyPath = Join-Path $publishDir ($assemblyName + ".dll")
$targetPath = Join-Path $publishDir ($assemblyName + ".exe")

Write-Host "[2/3] Instrument $assemblyPath"
dotnet tool run winsharpfuzz-instrument -- $assemblyPath $instrumentPrefix

Write-Host "[3/3] Run WinSharpFuzz for $Seconds s"
dotnet tool run winsharpfuzz -- "--target_path=$targetPath" $corpusDir "-artifact_prefix=$artifactDir\" "-max_total_time=$Seconds" "-timeout=5" "-print_final_stats=1" "-use_value_profile=1"
