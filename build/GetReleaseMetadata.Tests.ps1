BeforeAll {
    $scriptPath = Join-Path $PSScriptRoot 'GetReleaseMetadata.ps1'
    $changelog = Join-Path $TestDrive 'CHANGELOG.md'
    $repository = 'https://github.com/MADE-Apps/legerity'

    function Get-TestReleaseMetadata($tag, $notes) {
        Set-Content -LiteralPath $changelog -Value $notes -Encoding utf8 -NoNewline
        & $scriptPath -TagRef $tag -ChangelogPath $changelog -RepositoryUrl $repository
    }
}

Describe 'Release metadata' {
    It 'uses the real v1 changelog heading, driver feature, docs link, and code' {
        $result = & $scriptPath -TagRef 'refs/tags/v1.0.0' `
            -ChangelogPath (Join-Path $PSScriptRoot '..' 'CHANGELOG.md') -RepositoryUrl $repository

        $result.Version | Should -BeExactly '1.0.0'
        $result.IsPrerelease | Should -BeFalse
        $result.Notes | Should -Match '^## v1\.0\.0\r?\n'
        $result.Notes | Should -Match '#### Standalone Windows Driver'
        $result.Notes | Should -Match ([regex]::Escape("$repository/blob/v1.0.0/docs/articles/tools/windows-driver.md"))
        $result.Notes | Should -Match '(?m)^```csharp\r?\n// Before'
    }

    It 'preserves Markdown and fenced code, and stops at the next real H2' {
        $result = Get-TestReleaseMetadata 'refs/tags/v1.2.3' @'
# Changelog

## v1.2.4

Newer version.

## v1.2.3

### Feature

[Guide](<./docs/my guide.md#setup> "Title") and [Guide][ref].

[ref]: docs/guide.md

```markdown
## v1.2.3
[Example](docs/example.md)
```

~~~~text
## Another heading in code
~~~
## Still in code
~~~~

`[Example](docs/inline-example.md)`

Older version
-------------

## v1.2.2

Older release notes.
'@

        $expected = @'
## v1.2.3

### Feature

[Guide](<https://github.com/MADE-Apps/legerity/blob/v1.2.3/docs/my guide.md#setup> "Title") and [Guide][ref].

[ref]: https://github.com/MADE-Apps/legerity/blob/v1.2.3/docs/guide.md

```markdown
## v1.2.3
[Example](docs/example.md)
```

~~~~text
## Another heading in code
~~~
## Still in code
~~~~

`[Example](docs/inline-example.md)`
'@
        $result.Notes | Should -BeExactly $expected
    }

    It 'requires an exact stable heading and does not fall back to another version' {
        { Get-TestReleaseMetadata 'refs/tags/v1.2.3' @'
## v1.2.30

Different release.

## v1.2.3-preview1

Preview only.
'@ } | Should -Throw "*missing the required '## v1.2.3' section*"
    }

    It 'rejects duplicate matching sections, including after a different release' {
        { Get-TestReleaseMetadata 'refs/tags/v1.2.3' @'
## v1.2.3

First copy.

## v1.2.2

Different release.

## v1.2.3 ##

Second copy.
'@ } | Should -Throw "*more than one '## v1.2.3' section*"
    }

    It 'rejects a stable section with no notes' {
        { Get-TestReleaseMetadata 'refs/tags/v1.2.3' @'
## v1.2.3

<!-- Fill in before tagging. -->

## v1.2.2

Older notes.
'@ } | Should -Throw "*section '## v1.2.3' is empty*"
    }

    It 'classifies a preview and uses its exact section when present' {
        $result = Get-TestReleaseMetadata 'refs/tags/v1.2.3-rc.1' @'
## v1.2.3

Stable release notes.

## v1.2.3-rc.1

Preview release notes.
'@

        $result.Version | Should -BeExactly '1.2.3-rc.1'
        $result.IsPrerelease | Should -BeTrue
        $result.Notes | Should -Match '^## v1\.2\.3-rc\.1\r?\n'
        $result.Notes | Should -Match 'Preview release notes'
        $result.Notes | Should -Not -Match 'Stable release notes'
    }

    It 'returns no notes for a preview without its own section' {
        $result = Get-TestReleaseMetadata 'refs/tags/v1.2.3-preview1' "## v1.2.3`n`nStable release notes."

        $result.IsPrerelease | Should -BeTrue
        $result.Notes | Should -BeNullOrEmpty
    }

    It 'rejects non-tag refs and invalid v-tag versions' {
        { Get-TestReleaseMetadata 'refs/heads/v1.2.3' '# Changelog' } | Should -Throw '*Expected a v* tag ref*'
        { Get-TestReleaseMetadata 'refs/tags/v1.2.3-01' '# Changelog' } | Should -Throw '*optional SemVer prerelease*'
    }
}
