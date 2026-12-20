# Releasing Codewise

Codewise uses SemVer 2.0 versions, three release channels, and branch-driven publication.
The version in `Directory.Build.props` (`VersionPrefix`) is the base version for the next
release; `dotnet build` and `codewise --version` report the version stamped at build time
(`--version --full` also prints the commit build metadata).

## Version policy

- Version format: `MAJOR.MINOR.PATCH[-PRERELEASE]`, for example `0.2.0-alpha.1`,
  `0.2.0-beta.2`, `0.2.0`. Build metadata (`+sha`) is added by the SDK and ignored when
  comparing versions.
- Before `1.0.0`, incompatible model/MCP/CLI changes bump the minor version and fixes bump
  the patch version. After `1.0.0`, standard SemVer rules apply.
- Precedence: `alpha.N < beta.N < rc.N < stable`. Each pre-release increments its numeric
  suffix; the tags `vX.Y.Z-alpha.N`, `vX.Y.Z-beta.N`, and `vX.Y.Z` are the source of truth.
- Bump `VersionPrefix` on `main` when starting the next version, and on a release branch
  when preparing a patch release.

## Channels and branches

| Branch | Channel | Published version | GitHub Release |
|---|---|---|---|
| `main` | `alpha` | `X.Y.Z-alpha.<run_number>` | pre-release, tag `vX.Y.Z-alpha.N` |
| `release/X.Y` | `beta` | `X.Y.Z-beta.<run_number>` | pre-release, tag `vX.Y.Z-beta.N` |
| `hotfix/X.Y.Z` | `beta` (or stable dispatch) | explicit version | pre-release or stable |
| tag `vX.Y.Z` | `stable` | `X.Y.Z` | latest release |

Workflow:
1. Merge feature/fix pull requests into `main`; every push to `main` publishes an alpha
   pre-release automatically.
2. When the features for `X.Y` are complete, cut `release/X.Y` from `main`; pushes to it
   publish beta pre-releases.
3. When the release is accepted, push the annotated tag `vX.Y.Z` on `release/X.Y` (or run
   the Release workflow manually with `channel=stable` and `version=X.Y.Z`). The final
   release is marked the GitHub latest release.
4. Merge the release branch back into `main`.
5. Patch a released version from a `hotfix/X.Y.Z` branch cut from the release tag.

Protect `main` and `release/**`; only CI should create tags and releases. Workflow
`workflow_dispatch` accepts `channel` and `version` for manual releases.

## Release artifacts

The Release workflow builds self-contained single-file archives for each runtime
identifier and attaches them to the GitHub Release:

- `codewise-<version>-win-x64.zip`, `codewise-<version>-win-arm64.zip`
- `codewise-<version>-linux-x64.tar.gz`, `codewise-<version>-linux-arm64.tar.gz`
- `codewise-<version>-osx-arm64.tar.gz`, `codewise-<version>-osx-x64.tar.gz`

The archive contains `Codewise.Cli`/`Codewise.Cli.exe` plus the `wwwroot` UI files.
Each release also carries:

- `checksums.txt` — `sha256  filename` for every archive;
- `latest.json` — channel manifest consumed by the installer scripts and
  `codewise update`:

```json
{
  "channel": "stable",
  "version": "0.2.0",
  "publishedAt": "2026-12-20T00:00:00.0000000+00:00",
  "assets": {
    "win-x64": {
      "file": "codewise-0.2.0-win-x64.zip",
      "url": "https://github.com/codewise-ai/codewise/releases/download/v0.2.0/codewise-0.2.0-win-x64.zip",
      "sha256": "..."
    }
  }
}
```

### Channel manifests

Manifest URLs are stable:

- stable: `releases/latest/download/latest.json`
- alpha: `releases/download/channel-alpha/latest.json`
- beta: `releases/download/channel-beta/latest.json`
- specific version: `releases/download/v<version>/latest.json`

Alpha and beta tags are GitHub pre-releases and also update a rolling pre-release
(`channel-alpha` / `channel-beta`) that carries only `latest.json`. Prerelease releases
never become GitHub's "latest", so the stable URL always points to the latest stable
release. Set `CODEWISE_RELEASES_URL` to point installers and `codewise update` at a mirror
or a local test feed.

## Scripts

- `scripts/release/version.ps1` — computes `version`, `tag`, `channel`, `prerelease` from
  the branch, tag, or explicit input and writes them to `GITHUB_OUTPUT`.
- `scripts/release/package.ps1` — packages one published RID into zip (Windows) or tar.gz
  (Unix).
- `scripts/release/manifest.ps1` — hashes archives, writes `checksums.txt` and `latest.json`.
- `scripts/install.ps1` / `scripts/install.sh` — install and update on Windows / Unix using
  the same layout and manifests.

## Local verification

```powershell
dotnet test tests\Codewise.Application.Tests\Codewise.Application.Tests.csproj -c Release
pwsh ./scripts/release/version.ps1 -Channel alpha -BuildNumber 42
pwsh ./scripts/release/version.ps1 -Channel stable -Tag v0.2.0
pwsh ./scripts/release/manifest.ps1 -Version 0.2.0-alpha.1 -Channel alpha -ArtifactsDir <dir>
```
