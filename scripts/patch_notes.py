"""Check one balance commit, or prepare its staged patch notes after gallery generation."""
import argparse
import json
import os
import re
import subprocess
from io import BytesIO
from pathlib import Path

ROOT = Path("docs/patches")
AGENTS = {"ジェット": "jett", "チェンバー": "chamber", "フェイド": "fade", "クローヴ": "clove"}


ROW = re.compile(r'\|([^|]+)\|([^|]+)\|([^|]+)\|([^|]+)\| <!-- (@?)([\w ]+) -->')
MEDIA = re.compile(r'!\[[^]\n]+\]\(([^)]+)\)')


def rows(text):
    for line in text.splitlines():
        match = ROW.fullmatch(line)
        if not match:
            if line.startswith("|") and ("<!--" in line or line.count("|") == 5):
                require(line.startswith(("| 対象 |", "|---", "| ---")), "項目の書式を確認してください " + line)
            continue
        name, old, new, why, other, ids = map(str.strip, match.groups())
        require(all([name, old, new, why, ids]) and old != new, line)
        yield name, old, new, other, ids.split()


def git(*args):
    return subprocess.check_output(["git", *args]).decode()


def require(ok, message):
    if not ok:
        raise SystemExit("パッチノート: " + message)


def changed(diff):
    names = set()
    for line in git("diff", *diff, "-U0", "--", "StSValoModCode").splitlines():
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
    from PIL import Image

    page = git("show", f"{rev}:docs/cards/{agent}.md")
    for labels, sheet in re.findall(r'!\[(.*?)\]\((.*?\.jpg)\)', page):
        if title not in labels or "-relics-" in sheet:
            continue
        # クローヴには読点を含むカード名がある。
        if agent == "clove":
            names = json.loads(git("show", f"{rev}:StSValoMod/localization/jpn/cards.json"))
            for key, name in names.items():
                if key.endswith(".title") and "、" in name:
                    labels = labels.replace(name, name.replace("、", "\0"))
        titles = [part.replace("\0", "、") for part in labels.split("、")]
        if title not in titles:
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

    require(path.read_text(encoding="utf-8") == text, f"{path} の未ステージ変更を確認してください")
    sections = re.split(r'(?=^## )', text, flags=re.M)
    files = []
    for i, section in enumerate(sections):
        if not section:
            continue
        agent = AGENTS.get(section.splitlines()[0][3:])
        if not agent:
            continue
        body = re.sub(r"<!-- gallery -->\n<details>.*?</details>\s*\Z", "", section, flags=re.S).rstrip()
        require("<!-- gallery -->" not in body, "比較画像の後にある本文を画像の前に移してください")
        lines = []
        for title, old, new, other, ids in rows(body):
            if other:
                continue
            key = ids[0]
            sides = [(base, "削除前"), ("", "追加後")]
            if old == "なし":
                sides = sides[1:]
            elif new == "なし":
                sides = sides[:1]
            pair = Image.new("RGB", (490 * len(sides), 673))
            for x, (rev, _) in enumerate(sides):
                pair.paste(card(rev, agent, title), (490 * x, 0))
            caption = "変更前と変更後" if len(sides) == 2 else sides[0][1]
            file = path.with_suffix("") / (key + ".jpg")
            file.parent.mkdir(exist_ok=True)
            pair.save(file, quality=93)
            files.append(file)
            lines.append(f"**{title}**\n\n![{title}の{caption}]({file.relative_to(ROOT).as_posix()})")
        if lines:
            sections[i] = body + "\n\n<!-- gallery -->\n<details>\n<summary>カードを見る（比較は左が変更前、右が変更後）</summary>\n\n" + "\n\n".join(lines) + "\n\n</details>\n\n"
    path.write_text("".join(sections).rstrip()+"\n")
    git("add", "--", str(path), *map(str, files))


def check_image(rev, number, image):
    from PIL import Image

    require(re.fullmatch(rf"{number}/[\w-]+\.(?:png|gif|jpe?g)", image), "画像のパスが不正です " + image)
    blob = subprocess.run(["git", "show", f"{rev}:{ROOT.as_posix()}/{image}"], capture_output=True)
    require(blob.returncode == 0, "Gitに画像がありません " + image)
    try:
        with Image.open(BytesIO(blob.stdout)) as frame:
            expected = Path(image).suffix[1:].upper()
            require(frame.format == ("JPEG" if expected == "JPG" else expected), "画像形式が異なります " + image)
            for i in range(getattr(frame, "n_frames", 1)):
                frame.seek(i)
                frame.load()
    except (OSError, EOFError) as exc:
        raise SystemExit(f"画像を読み込めません {image}: {exc}") from exc


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--base", default="HEAD")
    parser.add_argument("--commit", default="")
    parser.add_argument("--prepare", action="store_true")
    args = parser.parse_args()
    diff = [args.base, args.commit] if args.commit else ["--cached", args.base]
    require(not (args.prepare and args.commit), "画像生成はステージ済みの変更だけが対象です")
    files = git("diff", *diff, "--no-renames", "--name-only").splitlines()
    gameplay = any(f.startswith(("StSValoModCode/", "StSValoMod/")) for f in files)
    touched = {m[1] for f in files if (m := re.match(r"docs/patches/(\d+)(?:\.md$|/)", f))}
    if not gameplay and not touched:
        return
    reason = (git("show", "-s", "--format=%(trailers:key=Patch-Note-Skip,valueonly)", args.commit)
              if args.commit else os.environ.get("PATCH_NOTE_SKIP", ""))
    added = git("diff", *diff, "--no-renames", "--diff-filter=A", "--name-only", "--", str(ROOT)).splitlines()
    notes = [Path(p) for p in added if re.fullmatch(r'docs/patches/\d+\.md', p)]
    if gameplay and not reason.strip():
        require(len(notes) == 1, "新しい記事を1件追加してください " + " ".join(sorted(changed(diff))))
    for number in sorted(touched):
        path = ROOT / f"{number}.md"
        require(f"]({path.name})" in git("show", f"{args.commit}:{ROOT.as_posix()}/README.md"), "一覧にリンクがありません")
        article = git("show", f"{args.commit}:{path.as_posix()}")
        if args.prepare and path in notes:
            prepare(path, article, args.base)
            article = git("show", f":{path.as_posix()}")
        seen = set()
        media = set(MEDIA.findall(article))
        keys = set()
        for name, old, new, other, ids in rows(article):
            key = ids[0]
            require(key not in keys, "画像キーが重複しています " + key)
            keys.add(key)
            seen.update(ids)
            formats = ("png", "gif", "jpg", "jpeg") if other else ("jpg",)
            require(any(f"{number}/{key}.{ext}" in media for ext in formats),
                    f"{name} の画像がありません（{number}/{key}）")
        require(seen, f"{path} に変更項目がありません")
        if path in notes and gameplay:
            require(not (missing := changed(diff) - seen), "未記載 " + " ".join(sorted(missing)))
        for image in media:
            check_image(args.commit, number, image)


if __name__ == "__main__":
    main()
