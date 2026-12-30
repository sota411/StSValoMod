"""Exercise the installers and release packaging in isolated temporary environments."""
from __future__ import annotations

import hashlib
import json
import os
import shutil
import stat
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
INSTALLER = ROOT / "scripts" / "install-stsvalomod.sh"
BUILT_FILES = ("StSValoMod.dll", "StSValoMod.json", "StSValoMod.pck")


def write_exec(path: Path, text: str) -> None:
    path.write_text(text, encoding="utf-8")
    path.chmod(path.stat().st_mode | stat.S_IXUSR | stat.S_IXGRP | stat.S_IXOTH)


def make_case(root: Path, name: str, *, baselib: bool, settings: bool):
    base = root / name
    home = base / "home"
    package = base / "package"
    fakebin = base / "fakebin"
    steam = home / ".local/share/Steam"
    library = home / ".local/share/SteamLibrary"
    game = library / "steamapps/common/Slay the Spire 2"
    user_data = home / ".local/share/SlayTheSpire2"
    for folder in (
        package / "StSValoMod",
        fakebin,
        steam / "steamapps",
        library / "steamapps",
        game / "data_sts2_linuxbsd_x86_64",
        user_data / "steam/123",
    ):
        folder.mkdir(parents=True, exist_ok=True)
    shutil.copy2(INSTALLER, package / INSTALLER.name)
    for file_name in BUILT_FILES:
        (package / "StSValoMod" / file_name).write_bytes(f"dummy-{file_name}".encode())
    (game / "SlayTheSpire2").write_text("", encoding="utf-8")
    (steam / "steamapps/libraryfolders.vdf").write_text(
        f'"libraryfolders"\n{{\n  "0" {{ "path" "{steam}" }}\n  "1" {{ "path" "{library}" }}\n}}\n',
        encoding="utf-8",
    )
    if baselib:
        baselib_dir = steam / "steamapps/workshop/content/2868840/3737335127/BaseLib"
        baselib_dir.mkdir(parents=True, exist_ok=True)
        (baselib_dir / "BaseLib.dll").write_text("", encoding="utf-8")
    if settings:
        original = {
            "language": "jpn",
            "mod_settings": {
                "mod_list": [
                    {"id": "BaseLib", "is_enabled": False, "source": "steam_workshop"},
                    {"id": "StSValoMod", "is_enabled": False, "source": "mods_directory"},
                    {"id": "OtherMod", "is_enabled": False, "source": "mods_directory"},
                ],
                "mods_enabled": False,
            },
        }
        (user_data / "steam/123/settings.save").write_text(
            json.dumps(original, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
        )
    write_exec(fakebin / "pgrep", "#!/bin/sh\nexit 1\n")
    write_exec(
        fakebin / "xdg-open",
        f'#!/bin/sh\nprintf "%s\\n" "$1" >> "{base}/xdg.log"\nexit 0\n',
    )
    return base, home, package, fakebin, game, user_data


def run_installer(home: Path, package: Path, fakebin: Path) -> subprocess.CompletedProcess[str]:
    env = os.environ.copy()
    env["HOME"] = str(home)
    env["XDG_DATA_HOME"] = str(home / ".local/share")
    env["PATH"] = str(fakebin) + os.pathsep + env["PATH"]
    return subprocess.run(
        ["bash", str(package / INSTALLER.name)],
        env=env,
        text=True,
        capture_output=True,
        timeout=20,
        check=False,
    )


def check_installer(root: Path) -> None:
    base, home, package, fakebin, game, user_data = make_case(
        root, "base", baselib=True, settings=True
    )
    result = run_installer(home, package, fakebin)
    assert result.returncode == 0, (result.stdout, result.stderr)
    assert "BaseLib を確認しました。" in result.stdout
    assert "Modが有効な状態で始まります。" in result.stdout
    assert not (base / "xdg.log").exists()
    target = game / "mods/StSValoMod"
    for file_name in BUILT_FILES:
        assert (target / file_name).read_bytes() == f"dummy-{file_name}".encode()
    assert (target / ".auto-update").is_file()
    settings_path = user_data / "steam/123/settings.save"
    updated = json.loads(settings_path.read_text(encoding="utf-8"))
    assert updated["language"] == "jpn"
    assert updated["mod_settings"]["mods_enabled"] is True
    mods = {item["id"]: item for item in updated["mod_settings"]["mod_list"]}
    assert mods["BaseLib"]["is_enabled"] is True
    assert mods["StSValoMod"]["is_enabled"] is True
    assert mods["OtherMod"]["is_enabled"] is False
    assert (settings_path.parent / "settings.save.installer-backup").exists()

    settings_bytes = settings_path.read_bytes()
    result = run_installer(home, package, fakebin)
    assert result.returncode == 0, (result.stdout, result.stderr)
    assert "すでにオンです。" in result.stdout
    assert settings_path.read_bytes() == settings_bytes

    base, home, package, fakebin, game, _ = make_case(
        root, "missing-baselib", baselib=False, settings=True
    )
    baselib_dir = home / ".local/share/Steam/steamapps/workshop/content/2868840/3737335127/BaseLib"
    write_exec(
        fakebin / "xdg-open",
        f'#!/bin/sh\nprintf "%s\\n" "$1" >> "{base}/xdg.log"\n'
        f'(sleep 0.5; mkdir -p "{baselib_dir}"; : > "{baselib_dir}/BaseLib.dll") &\n',
    )
    result = run_installer(home, package, fakebin)
    assert result.returncode == 0, (result.stdout, result.stderr)
    assert (base / "xdg.log").read_text(encoding="utf-8").strip() == (
        "steam://url/CommunityFilePage/3737335127"
    )
    assert "BaseLib の導入を確認しました。" in result.stdout
    assert (game / "mods/StSValoMod/StSValoMod.dll").exists()

    _, home, package, fakebin, game, _ = make_case(root, "no-settings", baselib=True, settings=False)
    result = run_installer(home, package, fakebin)
    assert result.returncode == 0, (result.stdout, result.stderr)
    assert "自動更新していません。" in result.stdout
    assert "再起動してください。" in result.stdout
    assert (game / "mods/StSValoMod/StSValoMod.pck").exists()


def check_quick_install(root: Path) -> None:
    base, home, package, fakebin, game, _ = make_case(root, "quick", baselib=True, settings=True)
    archive = base / "latest.zip"
    with zipfile.ZipFile(archive, "w") as out:
        for path in package.rglob("*"):
            if path.is_file():
                out.write(path, path.relative_to(package))
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    write_exec(fakebin / "curl", f"""#!/bin/sh
case "$2" in
  https://api.github.com/repos/sota411/StSValoMod/releases/latest) cat "{base}/latest.json" ;;
  https://github.com/sota411/StSValoMod/releases/download/v0.1.23/StSValoMod.zip) cp "{archive}" "$4" ;;
  *) exit 1 ;;
esac
""")
    quick = base / "quick"
    quick.mkdir()
    shutil.copy2(ROOT / "scripts/quick-install.sh", quick / INSTALLER.name)
    for valid in (False, True):
        asset = {"name": "StSValoMod.zip", "digest": "sha256:" + (digest if valid else "0" * 64)}
        (base / "latest.json").write_text(json.dumps({"tag_name": "v0.1.23", "assets": [asset]}))
        result = run_installer(home, quick, fakebin)
        assert (result.returncode == 0) == valid, result.stderr
        assert (game / "mods/StSValoMod/.auto-update").exists() == valid


def check_package(root: Path) -> None:
    source = root / "built/StSValoMod"
    source.mkdir(parents=True)
    for file_name in BUILT_FILES:
        (source / file_name).write_bytes(b"dummy")
    (source / "StSValoMod.json").write_text(
        json.dumps({"id": "StSValoMod", "version": "v0.1.0"}), encoding="utf-8"
    )
    output = root / "dist/StSValoMod.zip"
    result = subprocess.run(
        [
            sys.executable,
            str(ROOT / "scripts/package_release.py"),
            "--version", "v0.1.42",
            "--source",
            str(source),
            "--output",
            str(output),
        ],
        text=True,
        capture_output=True,
        check=False,
    )
    assert result.returncode == 0, (result.stdout, result.stderr)
    with zipfile.ZipFile(output) as archive:
        assert json.loads(archive.read("StSValoMod/StSValoMod.json"))["version"] == "v0.1.42"
        names = set(archive.namelist())
        assert {"StSValoMod/StSValoMod.dll", "StSValoMod/StSValoMod.json", "StSValoMod/StSValoMod.pck"} <= names
        assert {"Install-StSValoMod.bat", "Install-StSValoMod.ps1", "install-stsvalomod.sh"} <= names
        assert "はじめにお読みください.txt" in names
        bat = archive.read("Install-StSValoMod.bat")
        ps1 = archive.read("Install-StSValoMod.ps1")
        assert b"\r\n" in bat and b"\n" not in bat.replace(b"\r\n", b"")
        assert b"\r\n" in ps1 and ps1.startswith(b"\xef\xbb\xbf")


def main() -> None:
    assert (ROOT / "scripts/Install-StSValoMod.ps1").read_bytes().startswith(b"\xef\xbb\xbf")
    assert (ROOT / "scripts/Install-StSValoMod.bat").read_bytes().isascii()
    with tempfile.TemporaryDirectory(prefix="stsvalomod-install-") as tmp:
        root = Path(tmp)
        check_installer(root)
        check_package(root)
        check_quick_install(root)
    print("OK: installer and release packaging checks passed")


if __name__ == "__main__":
    main()
