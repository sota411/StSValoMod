#!/usr/bin/env python3
"""Package the built mod and installers into a release ZIP."""
from __future__ import annotations

import argparse
import json
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SCRIPTS = ROOT / "scripts"
REQUIRED_FILES = ("StSValoMod.dll", "StSValoMod.json", "StSValoMod.pck")
INSTALLERS = (
    "Install-StSValoMod.bat",
    "Install-StSValoMod.ps1",
    "install-stsvalomod.sh",
)

README_TEXT = """StSValoMod かんたん導入
========================

1. このZIPをすべて展開します。
2. Windows: 「Install-StSValoMod.bat」をダブルクリックします。
   Linux:   「bash install-stsvalomod.sh」を実行します。
3. 画面の案内に従います。BaseLib が未導入の場合はワークショップページが開くので、
   「サブスクライブ」を押してください。導入が終わるまで自動で待ちます。
4. インストール完了後、Steam から Slay the Spire 2 を起動します。

インストーラーを使うと、起動時に新版を取得し、ゲーム終了後に更新します。
自動更新を止めるには mods/StSValoMod/.auto-update を削除してください。

メモ:
- 初回起動時だけ、ゲーム内の「Mods」で BaseLib と StSValoMod を有効にして再起動してください。
- ゲームを起動したことがある場合は、Modの有効化設定も自動で更新します。
- 詳しい手順は README.md を確認してください。
"""


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--source",
        type=Path,
        default=ROOT / "tmp" / "dist" / "StSValoMod",
        help="built mod directory containing StSValoMod.dll/.json/.pck",
    )
    parser.add_argument(
        "--output",
        type=Path,
        help="output ZIP path (default: dist/StSValoMod-<version>.zip)",
    )
    parser.add_argument("--version", help="release tag to embed in the packaged manifest")
    args = parser.parse_args()

    source: Path = args.source
    missing = [name for name in REQUIRED_FILES if not (source / name).is_file()]
    if missing:
        raise SystemExit(
            f"Built mod files are missing in {source}: {', '.join(missing)}\n"
            "Build first (see README.md) or pass --source."
        )
    for name in INSTALLERS:
        if not (SCRIPTS / name).is_file():
            raise SystemExit(f"Installer is missing: {SCRIPTS / name}")

    manifest = json.loads((source / "StSValoMod.json").read_text(encoding="utf-8-sig"))
    if args.version:
        manifest["version"] = args.version
    version = manifest["version"]
    output: Path = args.output or ROOT / "dist" / f"StSValoMod-{version}.zip"
    output.parent.mkdir(parents=True, exist_ok=True)

    with zipfile.ZipFile(output, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        for name in REQUIRED_FILES:
            if name == "StSValoMod.json" and args.version:
                archive.writestr(f"StSValoMod/{name}", json.dumps(manifest, indent=2) + "\n")
            else:
                archive.write(source / name, f"StSValoMod/{name}")
        for name in INSTALLERS:
            if name.endswith((".bat", ".ps1")):
                data = (SCRIPTS / name).read_bytes().replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
                archive.writestr(name, data)
            else:
                archive.write(SCRIPTS / name, name)
        archive.writestr("はじめにお読みください.txt", README_TEXT.encode("utf-8"))

    print(f"OK: created {output}")


if __name__ == "__main__":
    main()
