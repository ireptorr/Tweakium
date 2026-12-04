# Signing Tweakium.exe for free (SignPath Foundation)

Without a signature, Windows SmartScreen shows "Windows protected your PC" on first launch, and some antivirus software distrusts an unknown exe. **SignPath Foundation** signs open source software for free with its own certificate: the exe then shows a verified publisher.

## What is already in the repository

- `.github/workflows/build.yml`: GitHub builds `Tweakium.exe` on a Windows machine on every change to `main` and on every pull request (this also checks that everything compiles). The exe is kept in the **Actions** tab › the run › **Artifacts**.
- The **sign** job is already written. It stays off as long as the `SIGNPATH_ORGANIZATION_ID` variable does not exist.
- The exe already has a product name and a version (`AssemblyProduct`, `AssemblyVersion` in `app/Programme.cs`), as SignPath requires.
- MIT license (accepted by SignPath), public repository.

## What the maintainer has to do (once)

1. **Turn on two-factor authentication** on the GitHub account (Settings › Password and authentication). SignPath requires it for the whole team.
2. **Apply** at [signpath.org/apply](https://signpath.org/apply): project name Tweakium, repository `github.com/ireptorr/Tweakium`, MIT license, download page = GitHub Releases.
3. Once the project is accepted, SignPath gives an organization ID and a token. In GitHub › Settings › **Secrets and variables › Actions**:
   - secret `SIGNPATH_API_TOKEN` = the token,
   - variable `SIGNPATH_ORGANIZATION_ID` = the ID.
   If SignPath picks other names than `tweakium` (project) and `release-signing` (signing policy), change them in `build.yml`.
4. Add the section below to the README (required by SignPath), then publish releases with the exe from the **sign** job (`Tweakium-signed`).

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
