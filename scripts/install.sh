#!/bin/sh
set -eu

VERSION=""
CHANNEL="stable"
INSTALL_DIR=""
BIN_DIR="${XDG_BIN_HOME:-$HOME/.local/bin}"
NO_PATH=0
DRY_RUN=0
FORCE=0
REPOSITORY_URL="${CODEWISE_RELEASES_URL:-https://github.com/codewise-ai/codewise/releases}"
REPOSITORY_URL="${REPOSITORY_URL%/}"

usage() {
  cat <<'EOF'
Usage: install.sh [options]

Options:
  --version <semver>    Install a specific version instead of the channel latest.
  --channel <name>      Channel to follow: stable (default), beta, or alpha.
  --dir <path>          Install directory (default: ~/.local/share/codewise).
  --no-path             Do not print PATH instructions.
  --dry-run             Print the resolved release without changing anything.
  --force               Reinstall even when the version directory already exists.
  --help                Show this help.

Environment:
  CODEWISE_RELEASES_URL Override the GitHub releases base URL.
  GITHUB_TOKEN          Optional token for private release downloads.
EOF
}

while [ $# -gt 0 ]; do
  case "$1" in
    --version)
      [ $# -ge 2 ] || { echo "--version requires a value." >&2; exit 1; }
      VERSION="$2"; shift 2 ;;
    --channel)
      [ $# -ge 2 ] || { echo "--channel requires a value." >&2; exit 1; }
      CHANNEL="$2"; shift 2 ;;
    --dir)
      [ $# -ge 2 ] || { echo "--dir requires a value." >&2; exit 1; }
      INSTALL_DIR="$2"; shift 2 ;;
    --no-path) NO_PATH=1; shift ;;
    --dry-run) DRY_RUN=1; shift ;;
    --force) FORCE=1; shift ;;
    --help|-h) usage; exit 0 ;;
    *) echo "Unknown option '$1'." >&2; usage >&2; exit 1 ;;
  esac
done

case "$CHANNEL" in
  stable|beta|alpha) ;;
  *) echo "Unknown channel '$CHANNEL'. Expected: stable, beta, alpha." >&2; exit 1 ;;
esac

if [ -n "$VERSION" ]; then
  VERSION="${VERSION#v}"
  VERSION="${VERSION#V}"
fi

if [ -z "$INSTALL_DIR" ]; then
  INSTALL_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/codewise"
fi
INSTALL_DIR="${INSTALL_DIR%/}"

detect_rid() {
  os="$(uname -s)"
  arch="$(uname -m)"
  case "$os" in
    Darwin) os_name="osx" ;;
    Linux) os_name="linux" ;;
    *) echo "Unsupported operating system '$os'." >&2; exit 1 ;;
  esac
  case "$arch" in
    x86_64|amd64) arch_name="x64" ;;
    arm64|aarch64) arch_name="arm64" ;;
    *) echo "Unsupported architecture '$arch'." >&2; exit 1 ;;
  esac
  printf '%s-%s' "$os_name" "$arch_name"
}

RID="$(detect_rid)"

if [ -n "$VERSION" ]; then
  MANIFEST_URL="$REPOSITORY_URL/download/v$VERSION/latest.json"
elif [ "$CHANNEL" = "stable" ]; then
  MANIFEST_URL="$REPOSITORY_URL/latest/download/latest.json"
else
  MANIFEST_URL="$REPOSITORY_URL/download/channel-$CHANNEL/latest.json"
fi

download() {
  url="$1"
  output="$2"
  if command -v curl >/dev/null 2>&1; then
    if [ -n "${GITHUB_TOKEN:-}" ]; then
      curl -fsSL --retry 3 -H "User-Agent: Codewise.Installer" -H "Authorization: Bearer $GITHUB_TOKEN" "$url" -o "$output"
    else
      curl -fsSL --retry 3 -H "User-Agent: Codewise.Installer" "$url" -o "$output"
    fi
  elif command -v wget >/dev/null 2>&1; then
    wget -q -O "$output" "$url"
  else
    echo "curl or wget is required." >&2
    exit 1
  fi
}

json_field() {
  sed -n "s/^[[:space:]]*\"$1\"[[:space:]]*:[[:space:]]*\"\\([^\"]*\\)\".*/\\1/p" "$2" | head -n 1
}

asset_field() {
  awk -v rid="\"$1\"" -v key="\"$2\"" '
    index($0, rid) { inside = 1 }
    inside && index($0, key) {
      line = $0
      sub(".*" key "[ \t]*:[ \t]*\"", "", line)
      sub("\".*", "", line)
      print line
      exit 0
    }
  ' "$3"
}

TMP_DIR="$(mktemp -d "${TMPDIR:-/tmp}/codewise-install.XXXXXX" 2>/dev/null || mktemp -d)"
cleanup() {
  rm -rf "$TMP_DIR"
}
trap cleanup EXIT HUP INT TERM

MANIFEST="$TMP_DIR/latest.json"
echo "Reading release manifest from $MANIFEST_URL"
download "$MANIFEST_URL" "$MANIFEST"

TARGET_VERSION="$(json_field version "$MANIFEST")"
ASSET_URL="$(asset_field "$RID" url "$MANIFEST")"
ASSET_FILE="$(asset_field "$RID" file "$MANIFEST")"
ASSET_SHA256="$(asset_field "$RID" sha256 "$MANIFEST")"
if [ -z "$TARGET_VERSION" ] || [ -z "$ASSET_URL" ] || [ -z "$ASSET_FILE" ] || [ -z "$ASSET_SHA256" ]; then
  echo "Release manifest is missing the '$RID' asset or version." >&2
  exit 1
fi

if [ "$DRY_RUN" -eq 1 ]; then
  echo "Dry run: would install Codewise $TARGET_VERSION ($CHANNEL) for $RID"
  echo "  archive: $ASSET_URL"
  echo "  sha256:  $ASSET_SHA256"
  echo "  target:  $INSTALL_DIR/versions/$TARGET_VERSION"
  exit 0
fi

ARCHIVE="$TMP_DIR/$ASSET_FILE"
echo "Downloading $ASSET_FILE..."
download "$ASSET_URL" "$ARCHIVE"

if command -v sha256sum >/dev/null 2>&1; then
  ACTUAL_SHA256="$(sha256sum "$ARCHIVE" | awk '{print $1}')"
elif command -v shasum >/dev/null 2>&1; then
  ACTUAL_SHA256="$(shasum -a 256 "$ARCHIVE" | awk '{print $1}')"
else
  echo "A SHA-256 tool (sha256sum or shasum) is required." >&2
  exit 1
fi
ACTUAL_SHA256="$(printf '%s' "$ACTUAL_SHA256" | tr '[:upper:]' '[:lower:]')"
EXPECTED_SHA256="$(printf '%s' "$ASSET_SHA256" | tr '[:upper:]' '[:lower:]')"
if [ "$ACTUAL_SHA256" != "$EXPECTED_SHA256" ]; then
  echo "Checksum mismatch for '$ASSET_FILE': expected $EXPECTED_SHA256, got $ACTUAL_SHA256." >&2
  exit 1
fi

PREVIOUS_VERSION=""
if [ -f "$INSTALL_DIR/install.json" ]; then
  PREVIOUS_VERSION="$(json_field version "$INSTALL_DIR/install.json" || true)"
fi

VERSIONS_DIR="$INSTALL_DIR/versions"
TARGET_DIR="$VERSIONS_DIR/$TARGET_VERSION"
mkdir -p "$VERSIONS_DIR"
if [ -d "$TARGET_DIR" ] && [ "$FORCE" -eq 0 ]; then
  echo "Version $TARGET_VERSION is already present; activating it."
else
  [ -d "$TARGET_DIR" ] && rm -rf "$TARGET_DIR"
  STAGING="$VERSIONS_DIR/.staging-$$"
  mkdir -p "$STAGING"
  tar -xzf "$ARCHIVE" -C "$STAGING"
  if [ ! -f "$STAGING/Codewise.Cli" ] && [ ! -f "$STAGING/Codewise.Cli.exe" ]; then
    rm -rf "$STAGING"
    echo "The release archive does not contain the Codewise.Cli executable." >&2
    exit 1
  fi
  chmod +x "$STAGING/Codewise.Cli" 2>/dev/null || true
  mv "$STAGING" "$TARGET_DIR"
fi

ln -s "versions/$TARGET_VERSION" "$INSTALL_DIR/.current.$$"
rm -f "$INSTALL_DIR/current"
mv "$INSTALL_DIR/.current.$$" "$INSTALL_DIR/current"

mkdir -p "$BIN_DIR"
ln -sf "$INSTALL_DIR/current/Codewise.Cli" "$BIN_DIR/codewise"

cat > "$INSTALL_DIR/install.json" <<EOF
{
  "method": "script",
  "channel": "$CHANNEL",
  "version": "$TARGET_VERSION",
  "previousVersion": "$PREVIOUS_VERSION",
  "installedAt": "$(date -u +%Y-%m-%dT%H:%M:%SZ)"
}
EOF

for dir in "$VERSIONS_DIR"/*; do
  [ -d "$dir" ] || continue
  name="$(basename "$dir")"
  case "$name" in
    .*) continue ;;
  esac
  if [ "$name" != "$TARGET_VERSION" ] && [ "$name" != "$PREVIOUS_VERSION" ]; then
    rm -rf "$dir" 2>/dev/null || true
  fi
done

if [ "$NO_PATH" -eq 0 ]; then
  case ":$PATH:" in
    *":$BIN_DIR:"*) ;;
    *)
      echo "Add this line to your shell profile to run 'codewise':"
      echo "  export PATH=\"$BIN_DIR:\$PATH\""
      ;;
  esac
fi

echo "Installed Codewise $TARGET_VERSION ($CHANNEL) in '$INSTALL_DIR'."
echo "Run '$BIN_DIR/codewise --version' or add '$BIN_DIR' to PATH."
