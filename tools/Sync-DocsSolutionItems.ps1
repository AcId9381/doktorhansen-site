[CmdletBinding(SupportsShouldProcess = $true)]
param(
  [Parameter(Mandatory = $true)]
  [string]$SlnPath,

  [string]$DocsFolder = "docs",

  # The visible name of the Solution Folder in the .sln (usually "docs")
  [string]$FolderName = "docs",

  # Glob-like patterns to INCLUDE (any match includes the file). Defaults to everything under docs/.
  [string[]]$IncludePatterns = @("**/*"),

  # Glob-like patterns to EXCLUDE (any match excludes the file). Defaults to bin/ and obj/.
  [string[]]$ExcludePatterns = @("bin/**","obj/**")
)

# Constants
$SolutionFolderTypeGuid = "{2150E333-8FDC-42A3-9474-1A3956D46DE8}"

# Normalize paths
$SlnPath = [System.IO.Path]::GetFullPath($SlnPath)
$SlnDir  = [System.IO.Path]::GetDirectoryName($SlnPath)

# If DocsFolder is absolute, use it as-is; otherwise resolve relative to the .sln dir
if ([System.IO.Path]::IsPathRooted($DocsFolder)) {
  $DocsPath = [System.IO.Path]::GetFullPath($DocsFolder)
} else {
  $DocsPath = [System.IO.Path]::GetFullPath((Join-Path $SlnDir $DocsFolder))
}

# --- Helpers ---

function Get-RelativePath($base, $path) {
  $uriBase = (New-Object System.Uri ($base + [System.IO.Path]::DirectorySeparatorChar))
  $uriPath = New-Object System.Uri ($path)
  $rel = $uriBase.MakeRelativeUri($uriPath).ToString()
  return $rel -replace '/', [System.IO.Path]::DirectorySeparatorChar
}

# Build WildcardPattern objects (case-insensitive). Normalize patterns and candidate paths to forward slashes.
function Build-WildcardList([string[]]$patterns) {
  $list = @()
  foreach ($p in $patterns) {
    if ([string]::IsNullOrWhiteSpace($p)) { continue }
    $norm = $p.Replace('\','/')
    # Help folks who type ** by habit; pattern applies to the WHOLE relative path anyway.
    $norm = $norm -replace '\*\*/', '*'
    $norm = $norm -replace '/\*\*', '/*'
    $list += New-Object System.Management.Automation.WildcardPattern($norm, 'IgnoreCase')
  }
  return ,$list
}
function Any-WildcardMatch($patterns, [string]$text) {
  foreach ($pat in $patterns) { if ($pat.IsMatch($text)) { return $true } }
  return $false
}

$includeWc = Build-WildcardList $IncludePatterns
$excludeWc = Build-WildcardList $ExcludePatterns

function Is-Included([string]$relForward) {
  $includePass = ($includeWc.Count -eq 0) -or (Any-WildcardMatch $includeWc $relForward)
  if (-not $includePass) { return $false }
  $excludeHit = Any-WildcardMatch $excludeWc $relForward
  return (-not $excludeHit)
}

# --- Load solution ---
$solutionText = Get-Content -LiteralPath $SlnPath -Raw

# --- Build a robust, line-anchored regex for the Solution Folder block ---
$guidEsc   = [regex]::Escape($SolutionFolderTypeGuid)
$fnameEsc  = [regex]::Escape($FolderName)

# Capture the PROJECT GUID (the 3rd GUID) as a named group 'pid'
$projectBlockPattern = [regex]::new(
  "(?ms)^\s*Project\(""$guidEsc""\)\s=\s""$fnameEsc"",\s*""$fnameEsc"",\s*""\{(?<pid>[0-9A-Fa-f\-]{36})\}""\s*\r?\n.*?^\s*EndProject\s*$"
)

$existingMatch = $projectBlockPattern.Match($solutionText)
if ($existingMatch.Success) {
  $projectGuid = $existingMatch.Groups['pid'].Value.ToUpper()
} else {
  $projectGuid = ([guid]::NewGuid()).ToString().ToUpper()
}

if ($projectGuid -ieq $SolutionFolderTypeGuid) {
  $projectGuid = ([guid]::NewGuid()).ToString().ToUpper()
}

# --- Enumerate and filter files ---
$allFiles = Get-ChildItem -LiteralPath $DocsPath -Recurse -File | Sort-Object FullName

$solutionItemLines = @()
$matchedCount = 0
foreach ($f in $allFiles) {
  $relPath = Get-RelativePath $SlnDir $f.FullName
  $relForward = $relPath.Replace('\','/')
  if (Is-Included $relForward) {
    $matchedCount++
    $relSln = $relForward.Replace('/','\')
    $solutionItemLines += "        $relSln = $relSln"
  }
}

# Build the ProjectSection only if we have items
$itemsBlock =
  if ($solutionItemLines.Count -gt 0) {
    "    ProjectSection(SolutionItems) = preProject`r`n" +
    ($solutionItemLines -join "`r`n") + "`r`n" +
    "    EndProjectSection`r`n"
  } else {
    ""
  }

# Compose the full block: Project header, optional ProjectSection, then EndProject on its own line
$newProjectBlock =
  "Project(`"$SolutionFolderTypeGuid`") = `"$FolderName`", `"$FolderName`", `"{${projectGuid}}`"`r`n" +
  $itemsBlock +
  "EndProject"

# --- Replace or insert ---
if ($existingMatch.Success) {
  if ($PSCmdlet.ShouldProcess($SlnPath, "Replace existing '$FolderName' Solution Folder contents")) {
    $solutionText =
      $solutionText.Remove($existingMatch.Index, $existingMatch.Length).
                   Insert($existingMatch.Index, $newProjectBlock)
  }
} else {
  # Insert before the 'Global' section
  $globalIndex = $solutionText.IndexOf("Global`r`n")
  if ($globalIndex -lt 0) { $globalIndex = $solutionText.IndexOf("Global`n") }
  if ($globalIndex -lt 0) { throw "'Global' section not found in the solution file. Cannot insert Solution Folder." }
  if ($PSCmdlet.ShouldProcess($SlnPath, "Insert new '$FolderName' Solution Folder")) {
    $solutionText = $solutionText.Insert($globalIndex, $newProjectBlock + "`r`n")
  }
}

# --- One-time cleanup: collapse accidental duplicate EndProjectSection lines before EndProject ---
$solutionText = [regex]::Replace(
  $solutionText,
  "(?ms)^(?<indent>\s*)EndProjectSection\s*(?:\r?\n\k<indent>EndProjectSection\s*)+(?=\r?\n\k<indent>EndProject\s*$)",
  '${indent}EndProjectSection'
)

# --- Save ---
if ($PSCmdlet.ShouldProcess($SlnPath, "Save updated solution")) {
  Set-Content -LiteralPath $SlnPath -Value $solutionText -NoNewline
}
Write-Host "Updated solution with Solution Folder '$FolderName' referencing $matchedCount file(s)."
