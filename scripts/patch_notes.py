"""Check one balance commit, or prepare its staged patch notes after gallery generation."""
import argparse
import os
import re
import subprocess
from pathlib import Path

ROOT = Path("docs/patches")
AGENTS = {"ジェット": "jett", "チェンバー": "chamber", "フェイド": "fade"}


def git(*args):
    return subprocess.check_output(["git", *args]).decode()


def require(ok, message):
    if not ok:
        raise SystemExit("パッチノート: " + message)


def changed(diff):
    names = set()
    for line in git("diff", *diff, "-U0", "--", "StSValoModCode/Characters", "StSValoModCode/Core", "StSValoModCode/Events").splitlines():
        if line.startswith("@@"):
            match = re.search(r'\b(?:class|record|struct|enum) (\w+)', line)
            if match:
                names.add(match[1])
        elif line.startswith(("+", "-")):
            match = re.search(r'\b(?:class|record|struct|enum) (\w+)', line)
            if match:
                names.add(match[1])
    return names


def card(rev, agent, title):
    from io import BytesIO
    from PIL import Image

    page = git("show", f"{rev}:docs/cards/{agent}.md")
    for labels, sheet in re.findall(r'!\[(.*?)\]\((.*?\.jpg)\)', page):
        titles = labels.split("、")
        if title not in titles or "-relics-" in sheet:
            continue
        row, col = divmod(titles.index(title), 4)
        # Gallery.cs centers the last row in a four-column viewport.
        x = 24 + col * 490 + max(0, 4 - (len(titles) - row * 4)) * 245
        y = 24 + row * 673
        data = subprocess.check_output(["git", "show", f"{rev}:docs/cards/{sheet}"])
        with Image.open(BytesIO(data)) as image:
            require(image.size == (2008, 48 + 673 * ((len(titles)+3)//4)), sheet)
            return image.crop((x, y, x+490, y+673))
    raise SystemExit(f"カード一覧にありません: {agent} / {title}")


def prepare(path, text, base):
    from PIL import Image

    require(path.read_text() == text, f"{path} の未ステージ変更を確認してください")
    sections = re.split(r'(?=^## )', text, flags=re.M)
    files = []
    for i, section in enumerate(sections):
        agent = AGENTS.get(section.splitlines()[0][3:])
        if not agent:
            continue
        body = re.sub(r"<!-- gallery -->\n<details>.*?</details>\s*\Z", "", section, flags=re.S).rstrip()
        require("<!-- gallery -->" not in body, "比較画像の後にある本文を画像の前に移してください")
        lines = []
        for title, key in re.findall(r'^\| ([^|]+?) \|.*<!-- (\w+)', body, re.M):
            pair = Image.new("RGB", (980, 673))
            for x, rev in [(0, base), (490, "")]:
                pair.paste(card(rev, agent, title), (x, 0))
            file = path.with_suffix("") / (key + ".jpg")
            file.parent.mkdir(exist_ok=True)
            pair.save(file, quality=93)
            files.append(file)
            lines.append(f"**{title}**\n\n![{title}の変更前と変更後]({file.relative_to(ROOT)})")
        if lines:
            sections[i] = body + "\n\n<!-- gallery -->\n<details>\n<summary>カードを比較する（左が変更前、右が変更後）</summary>\n\n" + "\n\n".join(lines) + "\n\n</details>\n\n"
    path.write_text("".join(sections).rstrip()+"\n")
    git("add", "--", str(path), *map(str, files))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--base", default="HEAD")
    parser.add_argument("--commit", default="")
    parser.add_argument("--prepare", action="store_true")
    args = parser.parse_args()
    diff = [args.base, args.commit] if args.commit else ["--cached", args.base]
    if not git("diff", *diff, "--name-only", "--", "StSValoModCode/Characters", "StSValoModCode/Core", "StSValoModCode/Events", "StSValoMod/localization"):
        return
    reason = (git("show", "-s", "--format=%(trailers:key=Patch-Note-Skip,valueonly)", args.commit)
              if args.commit else os.environ.get("PATCH_NOTE_SKIP", ""))
    if reason.strip():
        print("調整対象外: " + reason.strip())
        return
    added = git("diff", *diff, "--name-only", "--diff-filter=A", "--", str(ROOT)).splitlines()
    notes = [Path(p) for p in added if re.fullmatch(r'docs/patches/\d+\.md', p)]
    required = changed(diff)
    require(len(notes) == 1, "新しい記事を1件追加してください " + " ".join(sorted(required)))
    path = notes[0]
    def read(p):
        return git("show", f"{args.commit}:{p}")

    require(f"]({path.name})" in read(ROOT/"README.md"), "一覧にリンクがありません")
    text = read(path)
    seen = set()
    for line in text.splitlines():
        match = re.fullmatch(r'\|([^|]+)\|([^|]+)\|([^|]+)\|([^|]+)\| <!-- (@?)([\w ]+) -->', line)
        if not match:
            continue
        name, old, new, why, other, ids = map(str.strip, match.groups())
        require(all([name, old, new, why, ids]) and old != new, line)
        seen.update(ids.split())
        if not other and not args.prepare:
            image = f"{path.stem}/{ids.split()[0]}.jpg"
            require(f"]({image})" in text and str(ROOT/image) in added, image + " がありません")
    require(seen and not required-seen, "未記載 " + " ".join(sorted(required-seen)))
    if args.prepare:
        require(not args.commit, "画像生成はステージ済みの変更だけが対象です")
        prepare(path, text, args.base)


if __name__ == "__main__":
    main()
