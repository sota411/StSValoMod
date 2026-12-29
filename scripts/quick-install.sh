#!/usr/bin/env bash
set -euo pipefail

url='https://github.com/sota411/StSValoMod/releases/download/v0.1.0/StSValoMod.zip'
sha256='9a9baea692a2d52fa166e64ee09c82c4d2842db09aa77db106d45e3b6fedfd0f'
dir=$(mktemp -d "${TMPDIR:-/tmp}/StSValoMod-XXXXXXXX")
trap 'rm -r -- "$dir"' EXIT

curl -fL "$url" -o "$dir/StSValoMod.zip"
if ! (cd -- "$dir" && printf '%s  StSValoMod.zip\n' "$sha256" | sha256sum --check --status); then
    echo 'StSValoMod.zip SHA256 mismatch.' >&2
    exit 1
fi
unzip -q "$dir/StSValoMod.zip" -d "$dir"
bash "$dir/install-stsvalomod.sh"
