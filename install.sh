#!/bin/sh
# Install or update the `mantis` command from the newest GitHub release, on macOS and Linux.
#
#   curl -fsSL https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.sh | sh
#
# MANTIS_VERSION=0.4.0-beta.13  installs that version, also an older one.
# MANTIS_NO_PATH=1              leaves your shell profile alone.
# GITHUB_TOKEN                  is sent to api.github.com only, if it is set, for a higher rate limit.
#
# Windows has install.ps1 beside this file. Keep the two in step. tests/install.cs runs both.
set -eu

repo=TorstenDittmann/mantis

say() { printf '%s\n' "$@"; }
fail() { printf 'install.sh: %s\n' "$*" >&2; exit 1; }

# Read release data on standard input and print the newest version that has a kit: the newest stable one, or the newest
# beta while there is no stable one. GitHub's own order and its "latest" link do not say this for prereleases.
newest() {
    grep -Eo '/releases/download/v[^/"]+/Mantis-[^/"]+\.zip"' | sed -E 's|^/releases/download/v([^/]+)/.*|\1|' |
        grep -E '^[0-9]+\.[0-9]+\.[0-9]+(-(beta|rc)\.[0-9]+)?$' |
        awk -F '[.-]' '{ rank = NF == 3 ? 3 : $4 == "rc" ? 2 : 1; print (NF == 3), $1, $2, $3, rank, $5 + 0, $0 }' |
        sort -k1,1n -k2,2n -k3,3n -k4,4n -k5,5n -k6,6n | tail -n 1 | cut -d ' ' -f 7
}

releases() {
    if [ -n "${GITHUB_TOKEN:-}" ]; then
        # A header on standard input keeps the token out of the process list.
        printf 'Authorization: Bearer %s\n' "$GITHUB_TOKEN" | curl -fsSL -H @- "https://api.github.com/repos/$repo/releases?per_page=100"
    else
        curl -fsSL "https://api.github.com/repos/$repo/releases?per_page=100"
    fi
}

# Add the tool folder, and DOTNET_ROOT when the command needs it, to the profile of the person's shell.
add_to_profile() {
    case "$(basename "${SHELL:-sh}")" in
        zsh) profile="${ZDOTDIR:-$HOME}/.zshrc" ;;
        bash) if [ "$(uname -s)" = Darwin ]; then profile="$HOME/.bash_profile"; else profile="$HOME/.bashrc"; fi ;;
        fish) profile="${XDG_CONFIG_HOME:-$HOME/.config}/fish/conf.d/mantis.fish" ;;
        *) profile="$HOME/.profile" ;;
    esac
    case "$profile" in
        *.fish) lines="set -gx PATH \$PATH \"$tools\""; [ -z "$root" ] || lines="$lines
set -gx DOTNET_ROOT \"$root\"" ;;
        *) lines="export PATH=\"\$PATH:$tools\""; [ -z "$root" ] || lines="$lines
export DOTNET_ROOT=\"$root\"" ;;
    esac
    if [ -n "${MANTIS_NO_PATH:-}" ]; then
        say "" "Add this to your shell profile:" "" "$lines"
    elif [ -f "$profile" ] && grep -qF "$lines" "$profile"; then
        say "" "$profile already sets this up. Open a new terminal to use mantis."
    else
        mkdir -p "$(dirname "$profile")"
        printf '\n# Mantis\n%s\n' "$lines" >> "$profile"
        say "" "Added $tools to the PATH in $profile." "Open a new terminal, or run this in the current one:" "" "$lines"
    fi
}

main() {
    for command in curl unzip; do
        command -v "$command" > /dev/null || fail "$command is needed. Install it and run this again."
    done

    version="${MANTIS_VERSION:-}"
    version="${version#v}"
    if [ -z "$version" ]; then
        list=$(releases) || fail "GitHub did not list the releases. Try again later, or name a version with MANTIS_VERSION=0.4.0-beta.13."
        version=$(printf '%s\n' "$list" | newest)
        [ -n "$version" ] || fail "no release with a download was found at https://github.com/$repo/releases"
    fi

    work=$(mktemp -d)
    trap 'rm -rf "$work"' EXIT
    trap 'exit 1' HUP INT TERM
    # A global.json in the current folder must not choose the SDK for this.
    cd "$work"

    say "Downloading Mantis $version"
    zip="Mantis-$version.zip"
    for file in "$zip" "$zip.sha256"; do
        curl -fsSL -o "$file" "https://github.com/$repo/releases/download/v$version/$file" ||
            fail "could not download $file. See https://github.com/$repo/releases"
    done
    if command -v sha256sum > /dev/null; then sum=$(sha256sum "$zip"); else sum=$(shasum -a 256 "$zip"); fi
    [ "${sum%% *}" = "$(cut -d ' ' -f 1 "$zip.sha256")" ] || fail "the download does not match its checksum. Nothing was installed."
    unzip -q "$zip"
    kit="$work/Mantis-$version"

    major=$(sed -nE 's/.*"version": *"([0-9]+)\..*/\1/p' "$kit/global.json")
    if ! command -v dotnet > /dev/null || ! dotnet --list-sdks | grep -q "^$major\."; then
        fail "Mantis needs the .NET $major SDK. Install it and run this again:
  https://dotnet.microsoft.com/download/dotnet/$major.0
  or, with mise: mise use -g dotnet@$major"
    fi

    # The kit holds the tool as a package. This configuration makes its folder the only source, so nothing is looked up
    # on NuGet and the person's own NuGet settings do not matter.
    cat > nuget.config << 'EOF'
<configuration>
  <packageSources><clear /><add key="mantis" value="packages" /></packageSources>
  <packageSourceMapping><clear /></packageSourceMapping>
</configuration>
EOF
    mv "$kit/packages" packages
    dotnet tool update Mantis.Cli.Local --global --version "$version" --allow-downgrade --configfile nuget.config > log 2>&1 ||
        { cat log >&2; fail "dotnet could not install the tool."; }

    tools="${DOTNET_CLI_HOME:-$HOME}/.dotnet/tools"
    root=
    if ! "$tools/mantis" --version > /dev/null 2>&1; then
        # The command looks for .NET in its usual places. Homebrew and others put it elsewhere.
        root=$(dotnet --list-runtimes | sed -nE "s|^Microsoft\.NETCore\.App $major\.[^[]*\[(.*)/shared/Microsoft\.NETCore\.App\]\$|\1|p" | tail -n 1)
        DOTNET_ROOT="$root" "$tools/mantis" --version > /dev/null || fail "mantis was installed in $tools but does not start."
    fi
    say "Installed Mantis $version in $tools"

    found=$(command -v mantis || true)
    if [ -n "$found" ] && [ "$found" != "$tools/mantis" ]; then
        say "" "Another mantis comes first on your PATH: $found"
    fi
    case ":$PATH:" in
        *":$tools:"*) [ -z "$root" ] || add_to_profile ;;
        *) add_to_profile ;;
    esac
    say "" "Make a game and play it:" "" "mantis new MyGame" "mantis play --project MyGame --watch"
}

# Nothing runs before the whole file has arrived.
main
