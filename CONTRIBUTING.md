# Contributing

These guidelines are designed to help you as a contributor to bring your code and skills to the Legerity project to make it better.

## What can I contribute to?

Our [issue tracker](https://github.com/MADE-Apps/legerity/issues) contains a collection of features and issues waiting to be worked on! If you see any item marked with **Help Wanted**, we'd like to see you put your skills to use and contribute whatever you can to help develop the feature.

This can be in the form of contributing to the conversation around the feature or issue, providing code and submitting a pull request, adding a new feature request or bug, or even helping to update our documentation. 

We know that not everyone can do everything, so any little helps. We accept any contribution whether big or small.

## Code Styling

We do have a coding style in place, but as a contributor, we're happy for you to code in a way that makes your feel comfortable. We will do the work to make sure everything is in tip top shape before we release to the public.

## Bug Hunting

We're more than happy for you to contribute to our project through testing. We're all developers and we often miss things so finding bugs in the project's code is definitely approved of. Please remember to start a new issue in our [issue tracker](https://github.com/MADE-Apps/legerity/issues) so we can keep an eye on them and get bugs fixed.

Even better, if you know how to fix it, follow up your issue with a pull request!

## Testing And Documentation

We're including sample UI tests for the project. While we will aim to have the best coverage as possible across the entire project, it could always be improved on. If you find an area that is missing tests or could have more tests for, feel free to raise an issue or help out by writing some tests!

As well as testing, we aim to document the entire project in terms of both developer guidelines such as these and our own API documentation. If you find something that is wrong or is missing, again, feel free to raise an issue or contribute towards the documentation.

### Pull request validation

Pull requests targeting `main` run the **Pull request validation** workflow. It runs the applicable CI, DocFX, and Windows Driver builds based on changed files. The top-level **PR validation** check passes only if change detection and all applicable validations succeed. Publishing still runs separately on qualifying pushes or release tags, never in the pull request workflow.

For rollout, first land the workflow and confirm that **PR validation** appears and passes on a real pull request targeting `main`. Then edit the `main-integrity` ruleset under **Settings > Rules > Rulesets** and add the exact **PR validation** check (source: **GitHub Actions**) under **Require status checks to pass**. Do not select the workflow name or an individual build job. If rolling back the workflow after enabling the requirement, remove the required check in coordination with the revert so pull requests are not blocked waiting for a check that no longer runs.

### Publishing a release

Legerity releases are triggered by version tags such as `v1.0.0` or `v1.0.1-preview1`. Pull requests, branch pushes, and manual workflow dispatches do not publish releases.

- **Stable:** The tagged commit must contain exactly one non-empty `## vMAJOR.MINOR.PATCH` section in [CHANGELOG.md](CHANGELOG.md). Only that section, including its heading, becomes the release body. Relative Markdown links to `docs/` point to the tagged version on GitHub. The release title is the tag, it is marked **Latest**, and one GitHub discussion is linked.
- **Preview:** An exact matching changelog section is optional. If it is absent, GitHub generates the notes; it never uses the stable changelog section as a fallback. The release title is the tag, it is marked **Pre-release** rather than **Latest**, and no discussion is created.

After CI validation and NuGet publishing succeed, the GitHub release includes the validated x64 and ARM64 Windows Driver ZIPs.

The changelog parser can be tested locally without a tag or any publishing credentials: `Invoke-Pester .\build\GetReleaseMetadata.Tests.ps1` (PowerShell 7 with Pester 5).

### Publishing the Windows Driver to winget

The **Prepare Windows Driver winget manifests** workflow generates multi-file manifests for `MADE-Apps.LegerityWindowsDriver` from the published x64 and ARM64 ZIPs, checks their root executable and SHA256 hashes, validates them with `winget validate`, smoke-tests portable installation, PATH discovery, server readiness and uninstallation on Windows x64, and uploads the manifests as a workflow artifact. It uses portable installation, so no MSI or separate .NET runtime is required.

Manifest preparation runs automatically after each stable GitHub release is published. For an existing release, run the workflow manually from `main` with its stable tag, such as `v1.0.0`. Preview releases are excluded. The workflow uses only the repository's built-in `GITHUB_TOKEN` to read release assets; no personal access token, protected environment or opt-in variable is needed. It never submits to an external repository.

To submit a version manually using your own GitHub account:

1. Download and extract the `windows-driver-winget-{version}` artifact from the successful workflow run.
2. Check `microsoft/winget-pkgs` for an existing catalog version or open submission to avoid duplicates.
3. Fork `microsoft/winget-pkgs` and create a branch in your fork. Copy the three generated YAML files into `manifests/m/MADE-Apps/LegerityWindowsDriver/{version}/`.
4. Commit the files and open a pull request targeting `microsoft/winget-pkgs`'s default branch, following its contribution guidelines. Resolve any validation feedback and wait for Microsoft to approve and merge the submission.

Catalog approval is required before `winget install` can find the version. If manifest preparation fails, inspect the workflow logs and rerun it with the same tag after fixing the cause. This does not undo an already-published GitHub or NuGet release.

Installation, driver readiness and uninstallation run as separate timed steps. If readiness fails, its log includes the resolved executable path and captured driver output. The complete preparation job has a 15-minute timeout.

Test manifest generation locally with `Invoke-Pester .\build\NewWindowsDriverWingetManifest.Tests.ps1` (PowerShell 7 with Pester 5). To generate manifests manually, download both release ZIPs to `archives` and run:

```powershell
$manifest = ./build/NewWindowsDriverWingetManifest.ps1 -Version 1.0.0 -ArchiveDirectory archives -OutputDirectory manifests
winget validate --manifest $manifest
```
