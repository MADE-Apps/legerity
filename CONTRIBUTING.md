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
