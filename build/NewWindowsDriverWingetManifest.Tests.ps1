BeforeAll {
    $scriptPath = Join-Path $PSScriptRoot 'NewWindowsDriverWingetManifest.ps1'
    $packageId = 'MADE-Apps.LegerityWindowsDriver'

    function New-TestArchives($version, $entryName = 'Legerity.WindowsDriver.exe') {
        $directory = Join-Path $TestDrive ([guid]::NewGuid().ToString())
        New-Item -ItemType Directory -Path $directory | Out-Null
        foreach ($architecture in 'x64', 'arm64') {
            $path = Join-Path $directory "Legerity.WindowsDriver-$version-win-$architecture.zip"
            $archive = [System.IO.Compression.ZipFile]::Open($path, 'Create')
            try {
                $writer = [System.IO.StreamWriter]::new($archive.CreateEntry($entryName).Open())
                try { $writer.Write("test executable for $architecture") } finally { $writer.Dispose() }
            } finally { $archive.Dispose() }
        }
        $directory
    }
}

Describe 'Windows driver winget manifests' {
    It 'generates versioned portable manifests with exact release URLs and archive hashes' {
        $archives = New-TestArchives '1.2.3'
        $output = & $scriptPath -Version '1.2.3' -ArchiveDirectory $archives -OutputDirectory $TestDrive
        $output | Should -Be (Join-Path $TestDrive 'm/MADE-Apps/LegerityWindowsDriver/1.2.3')
        @(Get-ChildItem $output -File).Count | Should -Be 3
        $installer = Get-Content (Join-Path $output "$packageId.installer.yaml") -Raw
        $installer | Should -Match '(?m)^NestedInstallerType: portable\r?$'
        $installer | Should -Match '(?m)^- RelativeFilePath: Legerity.WindowsDriver.exe\r?$'
        $installer | Should -Match '(?m)^  PortableCommandAlias: Legerity.WindowsDriver\r?$'
        $installer | Should -Not -Match '(?m)^\s*Scope:'
        foreach ($architecture in 'x64', 'arm64') {
            $archiveName = "Legerity.WindowsDriver-1.2.3-win-$architecture.zip"
            $hash = (Get-FileHash (Join-Path $archives $archiveName) -Algorithm SHA256).Hash
            $installer | Should -Match ([regex]::Escape("- Architecture: $architecture"))
            $installer | Should -Match ([regex]::Escape("https://github.com/MADE-Apps/legerity/releases/download/v1.2.3/$archiveName"))
            $installer | Should -Match ([regex]::Escape("InstallerSha256: $hash"))
        }
        foreach ($file in Get-ChildItem $output -File) {
            $content = Get-Content $file.FullName -Raw
            $content | Should -Match '(?m)^PackageIdentifier: MADE-Apps.LegerityWindowsDriver\r?$'
            $content | Should -Match '(?m)^PackageVersion: 1.2.3\r?$'
        }
    }

    It 'fails before writing manifests when an architecture archive is missing' {
        $archives = New-TestArchives '1.2.4'
        Remove-Item (Join-Path $archives 'Legerity.WindowsDriver-1.2.4-win-arm64.zip')
        { & $scriptPath -Version '1.2.4' -ArchiveDirectory $archives -OutputDirectory $TestDrive } | Should -Throw
        Test-Path (Join-Path $TestDrive 'm/MADE-Apps/LegerityWindowsDriver/1.2.4') | Should -BeFalse
    }

    It 'rejects archives whose executable is not at the declared path' {
        $archives = New-TestArchives '1.2.5' 'nested/Legerity.WindowsDriver.exe'
        { & $scriptPath -Version '1.2.5' -ArchiveDirectory $archives -OutputDirectory $TestDrive } |
            Should -Throw '*must contain Legerity.WindowsDriver.exe at the archive root*'
    }

    It 'rejects a version that could inject YAML or escape the output directory' {
        { & $scriptPath -Version "../1.2.3`nManifestType: installer" -ArchiveDirectory $TestDrive -OutputDirectory $TestDrive } |
            Should -Throw
    }
}
