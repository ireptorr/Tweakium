# Signing Tweakium.exe for free (SignPath Foundation)

Without a signature, Windows SmartScreen shows "Windows protected your PC" on first launch, and some antivirus software distrusts an unknown exe. **SignPath Foundation** signs open source software for free with its own certificate: the exe then shows a verified publisher.

## What is already in the repository

- `.github/workflows/build.yml`: GitHub builds `Tweakium.exe` on a Windows machine on every change to `main` and on every pull request (this also checks that everything compiles). The exe is kept in the **Actions** tab › the run › **Artifacts**.
- The **sign** job is already written. It stays off as long as the `SIGNPATH_ORGANIZATION_ID` variable does not exist.
- The exe already has a product name and a version (`AssemblyProduct`, `AssemblyVersion` in `app/Programme.cs`), as SignPath requires.
- MIT license (accepted by SignPath), public repository.
- `.github/workflows/release.yml` ("Prepare a release (draft)"): builds the exe on GitHub from `main`, checks that the tag matches the version in `app/Programme.cs`, signs it with SignPath when signing is set up, then creates a **draft** release with the exe and its SHA-256. SignPath only signs what GitHub Actions built from this repository, so releases must come from this workflow, not from an exe built on a personal PC.
- `.signpath/artifact-configuration.xml`: what SignPath signs (only `Tweakium.exe`, product name `Tweakium`). Paste it into the SignPath project.
- [`SECURITY.md`](../SECURITY.md) (how to report a vulnerability) and the **Privacy** and **Uninstall** sections of the README, which SignPath's terms ask for (no hidden data transfer, uninstall instructions).

## What the maintainer has to do (once)

1. **Turn on two-factor authentication** on the GitHub account (Settings › Password and authentication). SignPath requires it for the whole team.
2. **Apply** at [signpath.org/apply](https://signpath.org/apply): project name Tweakium, repository `github.com/ireptorr/Tweakium`, MIT license, download page = GitHub Releases.
3. Once the project is accepted, SignPath gives an organization ID and a token. In GitHub › Settings › **Secrets and variables › Actions**:
   - secret `SIGNPATH_API_TOKEN` = the token,
   - variable `SIGNPATH_ORGANIZATION_ID` = the ID.
   If SignPath picks other names than `tweakium` (project) and `release-signing` (signing policy), change them in `build.yml`.
4. Add the section below to the README (required by SignPath), then make each release with **Actions › Prepare a release (draft)**: approve the signing request on signpath.io, check the draft on GitHub, then publish it.

Before applying, read SignPath's terms once more: they refuse software that changes system settings **without proper warnings**. Every orange or red Tweakium setting asks before applying, and the 13 settings that weaken a Windows protection (Defender, UAC, SmartScreen, firewall, security updates…) say so in orange or red under their name and again in the confirmation window (`$Script:Protections` in `engine/catalogue/Themes.ps1`). The setting that turns off Microsoft Defender is still the one a reviewer is most likely to question.

Every signature must be **approved by hand** by the maintainer on the SignPath website: nothing is signed without them.

## Section to add to the README once accepted

```markdown
## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- Author, reviewer and approver: [ireptorr](https://github.com/ireptorr)
- Every release is built by GitHub Actions from this repository, then signed after manual approval.
- Privacy: Tweakium sends no data. It only connects to the official websites it needs (Microsoft, GitHub, driver and software publishers) when you ask it to.
```

Sources: [SignPath Foundation terms](https://signpath.org/terms), [SignPath GitHub integration](https://docs.signpath.io/trusted-build-systems/github).
