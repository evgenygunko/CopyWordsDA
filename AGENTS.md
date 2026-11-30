# CopyWordsDA repository instructions

This repository contains the .NET MAUI client and its shared application logic.

## Validation

- For client-only logic changes, run `dotnet test tests/CopyWords.Core.Tests/CopyWords.Core.Tests.csproj` from this repository root.
- For changes affecting the MAUI application, also run the smallest relevant `dotnet build` that supports the current platform.
- For MAUI UI features and fixes, use DevFlow MCP when available to inspect the running Debug app and verify the affected screen or interaction. For bug fixes, reproduce the issue before editing when practical. If MCP is unavailable, use the `maui devflow` CLI and report any live checks you could not perform.
- If validation cannot run because of environment limitations, report that explicitly.

## Git and Azure DevOps pull request workflow

Before every commit, run `npm run prettier:fix-changed` from the repository root. Review the resulting diff and stage the formatting changes that belong to the commit.

Before creating a PR or completing (merging) an existing PR in this repository:

- Ask whether the user wants to run `npm run test:ui:android`, unless they have already answered for this PR operation. If they opt in, run it against the final changes. This builds and deploys the current Debug app and runs the Android Appium tests locally.
- The Android check uses PowerShell 7 (`pwsh`) on macOS and Windows PowerShell (`powershell.exe`) on Windows. Set `JAVA_HOME` and `ANDROID_HOME`, install Appium and its UiAutomator2 driver, and start one authorized Android emulator or device.
- Before creating a PR from a macOS host, also ask whether the user wants to run `npm run test:ui:macos`, unless they have already answered for this PR creation. Treat this as a separate choice from the Android check. If they opt in, run it against the final changes. It uses PowerShell 7 (`pwsh`), Xcode, and Appium with its Mac2 driver to build and test the Debug Mac Catalyst app.
- For each suite the user opts into, require all UI tests to pass. Failed, skipped, or zero tests do not satisfy the check. Rerun the affected suites if application or test code changes after validation. If a run is blocked or fails, report what happened and ask whether to proceed.
- If the user chooses to skip a suite, proceed with the other required validation. Record each applicable suite's outcome or the user's choice to skip in the PR description and final response. Include the timestamped directory under `TestResults/AndroidUI/` or `TestResults/MacOSUI/` when generated.
- These choices apply to the local Codex workflow. Azure DevOps branch policies and the other validation requirements still apply.

When the user explicitly asks to commit a change and create a pull request:

- Preserve unrelated and pre-existing user changes. Commit only files belonging to the requested change.
- Create a new branch named `codex/<short-kebab-case-description>`. Never commit directly to the default branch.
- Use the repository's configured writable remote, currently `origin`, and target its default branch, currently `master`.
- Commit the requested change with a concise commit message.
- Push the new branch and establish tracking with `git push -u <remote> <branch>`.
- Create an active, non-draft pull request using the Azure DevOps MCP server's `repo_pull_request_write` operation with action `create`.
- Use `refs/heads/<branch>` as the source and `refs/heads/master` as the target.
- Do not use a browser, Azure CLI, `az repos pr`, or another API client to create the pull request.
- If Azure DevOps MCP is unavailable or rejects the request, stop and report the failure instead of silently using another PR creation method.
- Report the repository, branch, commit SHA, validation results, and Azure DevOps pull request link or ID.

If a change also affects the `Translations` repository, create a separate branch, commit, push, and pull request in that repository.
