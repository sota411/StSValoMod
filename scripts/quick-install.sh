#!/usr/bin/env bash
set -euo pipefail

release=$(curl -fsSL https://api.github.com/repos/sota411/StSValoMod/releases/latest)
read -r tag sha256 < <(python3 -c '
import json, re, sys
release = json.load(sys.stdin)
tag = release["tag_name"]
if tag == "v0.1.0":
    sys.exit("Auto-update release is not available yet. Please try again later.")
asset, = [a for a in release["assets"] if a["name"] == "StSValoMod.zip"]
if not re.fullmatch(r"v[0-9]+[.][0-9]+[.][0-9]+", tag) or not re.fullmatch(r"sha256:[0-9a-f]{64}", asset["digest"]):
    sys.exit("Invalid release tag or SHA256")
print(tag, asset["digest"][7:])' <<< "$release")
url="https://github.com/sota411/StSValoMod/releases/download/$tag/StSValoMod.zip"
dir=$(mktemp -d "${TMPDIR:-/tmp}/StSValoMod-XXXXXXXX")
trap 'rm -r -- "$dir"' EXIT

curl -fL "$url" -o "$dir/StSValoMod.zip"
if ! (cd -- "$dir" && printf '%s  StSValoMod.zip\n' "$sha256" | sha256sum --check --status); then
    echo 'StSValoMod.zip SHA256 mismatch.' >&2
    exit 1
fi
unzip -q "$dir/StSValoMod.zip" -d "$dir"
bash "$dir/install-stsvalomod.sh"
