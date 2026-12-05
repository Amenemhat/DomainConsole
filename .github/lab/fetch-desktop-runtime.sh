#!/usr/bin/env bash
set -euo pipefail

lab="${RUNNER_TEMP:?}/dc-wsus-lab"
mkdir -p "$lab"
metadata="https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json"
installer="$(curl --fail --silent --show-error --retry 2 --max-time 60 "$metadata" |
  jq -cer '[.releases[].windowsdesktop.files[]? | select(.rid=="win-x64" and (.url|endswith(".exe")))][0]
    | select((.url|startswith("https://builds.dotnet.microsoft.com/")) and (.hash|test("^[A-Fa-f0-9]{128}$")))')"
url="$(jq -er '.url' <<<"$installer")"
hash="$(jq -er '.hash' <<<"$installer")"
curl --fail --silent --show-error --location --retry 2 --max-time 240 "$url" -o "$lab/desktop-runtime-x64.exe.tmp"
printf '%s  %s\n' "$hash" "$lab/desktop-runtime-x64.exe.tmp" | sha512sum -c
mv "$lab/desktop-runtime-x64.exe.tmp" "$lab/desktop-runtime-x64.exe"
