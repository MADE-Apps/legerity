param (
    [Parameter(Mandatory)] [string] $TagRef,
    [Parameter(Mandatory)] [string] $ChangelogPath,
    [Parameter(Mandatory)] [string] $RepositoryUrl
)

$ErrorActionPreference = 'Stop'
if ($TagRef -cnotlike 'refs/tags/v*') {
    throw "Expected a v* tag ref, got '$TagRef'."
}

Import-Module (Join-Path $PSScriptRoot 'GetBuildVersion.psm1')
$version = GetBuildVersion -VersionString $TagRef
$tag = $TagRef.Substring('refs/tags/'.Length)
$isPrerelease = $version.Contains('-')

# PowerShell ships Markdig for ConvertFrom-Markdown; source spans let us keep the original Markdown.
Add-Type -Path (Join-Path $PSHOME 'Markdig.Signed.dll')
$pipelineBuilder = [Markdig.MarkdownPipelineBuilder]::new()
$null = [Markdig.MarkdownExtensions]::UsePreciseSourceLocation($pipelineBuilder)
$pipeline = $pipelineBuilder.Build()
[string] $source = Get-Content -LiteralPath $ChangelogPath -Raw
$document = [Markdig.Markdown]::Parse($source, $pipeline)
$tagHeading = '^[ ]{0,3}##[ \t]+' + [regex]::Escape($tag) + '[ \t]*$'
$headingIndex = -1
$nextHeadingIndex = $document.Count

for ($i = 0; $i -lt $document.Count; $i++) {
    $block = $document[$i]
    if ($block -isnot [Markdig.Syntax.HeadingBlock] -or $block.Level -ne 2) {
        continue
    }

    if ($headingIndex -ge 0 -and $nextHeadingIndex -eq $document.Count) {
        $nextHeadingIndex = $i
    }

    if (-not $block.IsSetext -and $source.Substring($block.Span.Start, $block.Span.Length) -cmatch $tagHeading) {
        if ($headingIndex -ge 0) {
            throw "CHANGELOG contains more than one '## $tag' section."
        }
        $headingIndex = $i
    }
}

$notes = $null
if ($headingIndex -lt 0) {
    if (-not $isPrerelease) {
        throw "CHANGELOG is missing the required '## $tag' section."
    }
} else {
    $hasContent = $false
    for ($i = $headingIndex + 1; $i -lt $nextHeadingIndex; $i++) {
        $block = $document[$i]
        if ($block -isnot [Markdig.Syntax.LinkReferenceDefinitionGroup] -and
            -not ($block -is [Markdig.Syntax.HtmlBlock] -and $block.Type -eq 'Comment')) {
            $hasContent = $true
            break
        }
    }
    if (-not $hasContent) {
        throw "CHANGELOG section '## $tag' is empty."
    }

    $start = $document[$headingIndex].Span.Start
    $end = if ($nextHeadingIndex -lt $document.Count) { $document[$nextHeadingIndex].Span.Start } else { $source.Length }
    $notes = $source.Substring($start, $end - $start).TrimEnd("`r", "`n")

    $section = [Markdig.Markdown]::Parse($notes, $pipeline)
    $blobUrl = "$($RepositoryUrl.TrimEnd('/'))/blob/$tag/"
    $links = @([Markdig.Syntax.MarkdownObjectExtensions]::Descendants($section) |
        Where-Object { $_ -is [Markdig.Syntax.Inlines.LinkInline] -and -not $_.IsImage -and $_.Url -cmatch '^(?:\./)?docs/' } |
        Sort-Object -Property { $_.UrlSpan.Start } -Descending -Unique)
    foreach ($link in $links) {
        $span = $link.UrlSpan
        $destination = $notes.Substring($span.Start, $span.Length) -creplace '^(<?)(?:\./)?(?=docs/)', "`$1$blobUrl"
        $notes = $notes.Remove($span.Start, $span.Length).Insert($span.Start, $destination)
    }
}

[pscustomobject] @{
    Version = $version
    IsPrerelease = $isPrerelease
    Notes = $notes
}
