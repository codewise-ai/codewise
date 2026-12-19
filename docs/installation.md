# Installing Codewise

Codewise ships as self-contained archives on GitHub Releases:

- Windows: `codewise-<version>-win-x64.zip` or `win-arm64.zip`
- macOS: `codewise-<version>-osx-arm64.tar.gz` or `osx-x64.tar.gz`
- Linux: `codewise-<version>-linux-x64.tar.gz` or `linux-arm64.tar.gz`

## Windows installer script

Run one line in PowerShell:

```powershell
irm https://github.com/codewise-ai/codewise/releases/latest/download/install.ps1 | iex
```

Release channels:

```powershell
# Beta channel
& ([scriptblock]::Create((irm https://github.com/codewise-ai/codewise/releases/latest/download/install.ps1))) -Channel beta
# Alpha channel
& ([scriptblock]::Create((irm https://github.com/codewise-ai/codewise/releases/latest/download/install.ps1))) -Channel alpha
# Pinned version
& ([scriptblock]::Create((irm https://github.com/codewise-ai/codewise/releases/latest/download/install.ps1))) -Version 0.2.0-beta.1
```

What the script does:

1. Detects `win-x64` or `win-arm64` and reads the channel manifest.
2. Downloads the archive, verifies its SHA-256, and extracts it to
   `%LOCALAPPDATA%\Programs\Codewise\versions\<version>\`.
3. Points the `current` directory junction at the active version and writes
   `%LOCALAPPDATA%\Programs\Codewise\bin\codewise.cmd` (added to the user `PATH`).
4. Writes `install.json` with the install method, channel, and version. Old versions
   are removed except the previous version.

Options: `-InstallDir`, `-NoPath`, `-DryRun`, `-Force`. The same script is the updater:
re-run it to install the latest version of the channel.

## macOS / Linux installer script

```sh
curl -fsSL https://github.com/codewise-ai/codewise/releases/latest/download/install.sh | sh
```

With options:

```sh
curl -fsSL https://github.com/codewise-ai/codewise/releases/latest/download/install.sh | sh -s -- --channel beta
curl -fsSL https://github.com/codewise-ai/codewise/releases/latest/download/install.sh | sh -s -- --version 0.2.0-beta.1
```

Options: `--channel stable|beta|alpha`, `--version <semver>`, `--dir <path>`,
`--no-path`, `--dry-run`, `--force`. The default install directory is
`~/.local/share/codewise` with a `codewise` symlink in `~/.local/bin`. If `~/.local/bin`
is not on `PATH`, the script prints the `export PATH=...` line to add.

## Updating

Script-installed copies update in place:

```powershell
codewise update              # latest version on the installed channel
codewise update --check      # compare versions only
codewise update --channel beta
codewise update --version 0.2.0-beta.1
```

`codewise update` reads `install.json`, follows the installed channel unless `--channel`
is passed, downloads the manifest archive, verifies SHA-256, extracts it into
`versions/<version>/`, switches the `current` link, and keeps the previous version for
manual rollback. It refuses to update installs made by package managers (npm, Homebrew,
winget) and asks you to update them with that package manager instead.

The download base URL can be overridden with `CODEWISE_RELEASES_URL` (for mirrors or
tests). A GitHub token can be supplied with `GITHUB_TOKEN` for private release downloads.

## Manual (portable) use

Extract an archive anywhere and run `Codewise.Cli.exe` (Windows) or `Codewise.Cli`
(macOS/Linux). From the extracted folder:

```powershell
.\Codewise.Cli.exe --version
.\Codewise.Cli.exe run C:\Projects\MyApp
```

Manual installs are not managed by `codewise update`; repeat the download to update.

## MCP client configuration

For an HTTP connection, start the host and point the client at `/mcp`:

```powershell
codewise run C:\Projects\MyApp
# MCP endpoint: http://localhost:43127/mcp
```

For a stdio connection, point the client at the installed executable:

```json
{
  "mcpServers": {
    "codewise": {
      "command": "codewise",
      "args": ["mcp", "C:\\Projects\\MyApp"]
    }
  }
}
```

Paste the UI's **Agent instruction** into your agent's system prompt or `AGENTS.md` so it
reads the `codewise://docs/guide` resource before editing code.
