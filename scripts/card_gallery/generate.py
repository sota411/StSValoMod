#!/usr/bin/env python3
"""Render the Japanese card catalogue with a disposable copy of the Linux game."""
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
STEAM = Path.home() / ".local/share/Steam/steamapps"
GAME = Path(os.environ.get("Sts2Path", STEAM / "common/Slay the Spire 2"))
BASELIB = Path(os.environ.get("BASELIB_PATH", STEAM / "workshop/content/2868840/3737335127/BaseLib"))
AGENTS = {"jett": "ジェット", "chamber": "チェンバー", "fade": "フェイド"}
SECTIONS = {"Basic": "基本カード", "Token": "トークン", "Common": "コモン",
            "Uncommon": "アンコモン", "Rare": "レア", "Ancient": "エンシェント",
            "Buy": "武器購入", "Weapon": "特注武器"}
RELICS = {
    "jett": [
        ("windwalkers_crest", "スターター", {"AirbornePower": 1, "Kunai": 1}),
        ("galewalkers_crest", "スターター", {"AirbornePower": 2, "Kunai": 2}),
        ("spare_kunai_holster", "コモン", {"Kunai": 2}),
        ("updraft_boots", "アンコモン", {}),
        ("radiant_gun_buddy", "レア", {}),
        ("unleashed_gale", "エンシェント", {}),
    ],
    "chamber": [
        ("bespoke_pocket_watch", "スターター", {}),
        ("golden_tourbillon", "スターター", {}),
        ("weapon_keep_case", "コモン", {}),
        ("trademark_sensor", "アンコモン", {}),
        ("kingdom_vip_pass", "レア", {}),
        ("radianite_core", "エンシェント", {}),
    ],
    "fade": [
        ("nightmares_eye", "スターター", {}),
        ("mark_of_karabasan", "スターター", {}),
        ("prowlers_collar", "コモン", {}),
        ("blackmail_dossier", "アンコモン", {}),
        ("range_cell_key", "レア", {}),
        ("abyssal_nightmare", "エンシェント", {}),
    ],
}


def render(source, game):
    mods = game / "mods"
    gallery = mods / "Gallery"
    gallery.mkdir(parents=True)
    shutil.copy2(GAME / "SlayTheSpire2", game)
    for path in [GAME / "SlayTheSpire2.pck", GAME / "data_sts2_linuxbsd_x86_64",
                 GAME / "release_info.json", *GAME.glob("lib*.so*")]:
        (game / path.name).symlink_to(path.resolve(strict=True))
    shutil.copytree(BASELIB, mods / "BaseLib")
    (gallery / "Gallery.json").write_text(json.dumps(dict(
        id="Gallery", name="Gallery", author="StSValoMod", version="1.0.0",
        description="Card catalogue", has_pck=False, has_dll=True,
        dependencies=[{"id": "StSValoMod"}], affects_gameplay=True)))
    env = os.environ.copy()
    for name in ("DATA", "CONFIG", "CACHE"):
        env[f"XDG_{name}_HOME"] = str(game / name)
    data = game / "DATA/SlayTheSpire2"
    settings = data / "default/1/settings.save"
    settings.parent.mkdir(parents=True)
    enabled = [dict(id=name, is_enabled=True, source="mods_directory")
               for name in ("BaseLib", "StSValoMod", "Gallery")]
    settings.write_text(json.dumps(dict(schema_version=8, language="jpn",
        mod_settings=dict(mods_enabled=True, mod_list=enabled))))
    (data / "mod_configs").mkdir()
    (data / "mod_configs/BaseLib.cfg").write_text('{"ShowCardModSource":"False","OpenLogWindowOnError":"False"}')
    build = ["dotnet", "build", "-c", "Release", "--nologo"]
    subprocess.run([*build, f"-p:ModsPath={mods}/", f"-p:Sts2Path={GAME}"], cwd=source, check=True)
    subprocess.run([*build, "scripts/card_gallery/Gallery.csproj", f"-p:Game={game}",
                    "-o", gallery], cwd=source, check=True)
    subprocess.run([sys.executable, "scripts/build_pck.py", mods / "StSValoMod/StSValoMod.pck"],
                   cwd=source, check=True)
    result = subprocess.run(["timeout", "-k", "5", "360", "xvfb-run", "-a", "./SlayTheSpire2",
        "--force-steam=off", "--display-driver", "x11", "--rendering-method", "gl_compatibility",
        "--audio-driver", "Dummy", "--fixed-fps", "30", "--windowed", "--resolution", "960x540",
        "--log-file", game / "render.log"], cwd=game, env=env, stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT, text=True)
    for line in result.stdout.splitlines():
        if line.startswith(("ERROR: System.", "SHADER ERROR:")):
            raise RuntimeError(line)
    if result.returncode or "GALLERY PASS" not in result.stdout:
        failure = result.stdout.partition("GALLERY FAIL")[2]
        raise RuntimeError(failure[:2000] or result.stdout[-3000:])


def pages(source, game, output):
    titles = json.loads((source / "StSValoMod/localization/jpn/cards.json").read_text())
    relics = json.loads((source / "StSValoMod/localization/jpn/relics.json").read_text())
    expected = {k[:-6]: v for k, v in titles.items() if k.endswith(".title")}
    seen = {}
    groups = {key: {} for key in AGENTS}
    for row in (game / "cards.tsv").read_text().splitlines():
        agent, section, sheet, key, title = row.split("\t")
        if key in seen or section not in SECTIONS or expected.get(key) != title:
            raise ValueError(f"Unexpected card: {row}")
        seen[key] = title
        groups[agent].setdefault(section, {}).setdefault(sheet, []).append(title)
    if seen != expected:
        raise ValueError(f"Missing cards: {expected.keys() - seen.keys()}")

    fade_counts = {section: sum(map(len, sheets.values())) for section, sheets in groups["fade"].items()}
    if fade_counts != {"Basic": 5, "Common": 20, "Uncommon": 38, "Rare": 30, "Ancient": 2, "Token": 1, "Buy": 4}:
        raise ValueError(f"Unexpected Fade pool: {fade_counts}")

    output.mkdir()
    for agent, name in AGENTS.items():
        sections = groups[agent]
        total = sum(len(cards) for sheets in sections.values() for cards in sheets.values())
        if not total:
            raise ValueError(f"No cards for {name}")
        others = " · ".join(f"[{label}のカード一覧]({key}.md)" for key, label in AGENTS.items() if key != agent)
        entries = RELICS[agent]
        sheet = Image.new("RGB", (900, 560), "#101b27")
        for i, (slug, _, _) in enumerate(entries):
            with Image.open(source / "StSValoMod/images/relics/big" / f"{slug}.png") as image:
                icon = image.convert("RGBA")
            sheet.paste(icon, (i % 3 * 300 + 22, i // 3 * 280 + 12), icon)
        sheet.save(output / f"{agent}-relics-1.jpg", quality=94)
        lines = ["<!-- scripts/card_gallery/generate.py -->", f"# {name}のカード一覧（全{total}枚）", "",
                 f"[README](../../README.md#カード一覧) · {others}", "",
                 " ｜ ".join([*(f"[{text}](#{text})" for key, text in SECTIONS.items() if key in sections),
                               "[レリック](#レリック)"]), ""]
        for section, label in SECTIONS.items():
            if section not in sections:
                continue
            lines += [f"## {label}", ""]
            for sheet, cards in sections[section].items():
                path = game / f"{sheet}.jpg"
                with Image.open(path) as image:
                    if image.size != (2008, 48 + 673 * ((len(cards) + 3) // 4)):
                        raise ValueError(f"Unexpected dimensions: {sheet}")
                    image.verify()
                digest = hashlib.sha256(path.read_bytes()).hexdigest()[:12]
                filename = f"{sheet}-{digest}.jpg"
                shutil.copyfile(path, output / filename)
                lines += [f"![{'、'.join(cards)}]({filename})", ""]
        lines += ["## レリック", "", f"![{'、'.join(relics[f'STSVALOMOD-{slug.upper()}.title'] for slug, _, _ in entries)}]({agent}-relics-1.jpg)", ""]
        for slug, rarity, values in entries:
            title = relics[f"STSVALOMOD-{slug.upper()}.title"]
            description = relics[f"STSVALOMOD-{slug.upper()}.description"]
            description = re.sub(r"\[(?:gold|blue)\](.*?)\[/\w+\]", r"\1", description)
            for key, value in values.items():
                description = description.replace("{" + key + "}", str(value))
            if "{" in description:
                raise ValueError(f"Unresolved relic variable: {slug}")
            lines.append(f"- **{title}**（{rarity}）: {description.replace(chr(10), ' ')}")
        lines.append("")
        (output / f"{agent}.md").write_text("\n".join(lines))
        print(f"{name} {total}枚")


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT).decode().strip()


def main():
    if sys.argv[1:] not in ([], ["--staged"]):
        raise SystemExit("usage: generate.py [--staged]")
    staged = sys.argv[1:] == ["--staged"]
    if staged and not git("diff", "--cached", "--name-only", "--", "StSValoModCode",
                          "StSValoMod", "StSValoMod.csproj", "scripts/card_gallery", "scripts/build_pck.py"):
        return
    docs = ROOT / "docs/cards"
    if staged and git("diff", "--name-only", "--", "scripts/card_gallery"):
        raise SystemExit("一覧生成スクリプトの変更をすべてステージしてください。")
    print("カード一覧を隔離環境で生成しています。", flush=True)
    with tempfile.TemporaryDirectory(prefix="sts-gallery-") as temp:
        work = Path(temp)
        source = ROOT
        if staged:
            source = work / "source"
            git("checkout-index", "--all", f"--prefix={source}/")
        render(source, work / "game")
        output = work / "cards"
        pages(source, work / "game", output)
        if git("diff", "--name-only", "--", "docs/cards") or git("ls-files", "--others", "--exclude-standard", "docs/cards"):
            raise SystemExit("docs/cards に未ステージの変更があります。自動更新を中止しました。")
        docs.mkdir(exist_ok=True)
        for path in output.iterdir():
            shutil.copyfile(path, docs / path.name)
        for agent in AGENTS:
            for old in docs.glob(f"{agent}-*.jpg"):
                if not (output / old.name).exists():
                    old.unlink()
        if staged:
            git("add", "-A", "--", "docs/cards")


if __name__ == "__main__":
    main()
