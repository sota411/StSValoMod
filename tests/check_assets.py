"""Check the mod's shipped portraits, icons and translations without raw assets."""
import json
import re
from pathlib import Path

from PIL import Image

MOD = Path(__file__).resolve().parents[1] / "StSValoMod"
FULL_ART = {
    "finesse_classic", "neo_frontier_sheriff", "magepunk_guardian",
    "recon_phantom", "rgx_outlaw", "protocol_bulldog",
    "origin_operator", "prime_odin", "falling_star_sovereign_gun",
    "osty_doom_rifle", "tailwind_twin_guns", "demon_form_rifle",
    "noxious_fumes_dart_gun", "defrag_core_blaster", "one_in_the_chamber",
    "tour_de_force",
    "glitchpop_classic", "araxys_shorty", "oni_frenzy", "sovereign_ghost",
    "ion_spectre", "kuronami_marshal", "overdrive_bucky", "spectrum_classic",
    "gaias_vengeance_ghost", "sentinels_of_light_sheriff", "ruination_ghost",
    "prelude_to_chaos_stinger", "cryostasis_classic",
    "reaver_vandal", "chrono_void_judge", "mystbloom_phantom", "forsaken_vandal",
    "singularity_ares", "elderflame_operator",
}
errors = []
expected_by_dir: dict[Path, set[str]] = {}
for kind, folder, count, small, big in (
    ("cards", "card_portraits", 435, (250, 190), (500, 380)),
    ("relics", "relics", 25, (128, 128), (256, 256)),
    ("powers", "powers", 98, (64, 64), (256, 256)),
):
    eng, jpn = [
        json.loads((MOD / "localization" / lang / f"{kind}.json").read_text(encoding="utf-8"))
        for lang in ("eng", "jpn")
    ]
    assert eng.keys() == jpn.keys(), eng.keys() ^ jpn.keys()
    if kind == "powers":
        for name in ("DUELIST_ENTRY_POWER", "DEFENSE_COUNT_POWER", "RECON_COUNT_POWER",
                     "CONTROL_COUNT_POWER", "BIND_BREACH_POWER", "BOATHOUSE_DUEL_POWER"):
            key = f"STSVALOMOD-{name}.smartDescription"
            for loc in (eng, jpn):
                if "{Amount}" not in loc[key]:
                    errors.append(f"{key}: missing visible Amount")
    if kind == "cards":
        for cards, keywords in (
            (jpn, r"ブロック|弱体|脱力|侵食|痕跡|滞空|特注武器|迎撃|ヘッドハンター弾|トレードマーク|クナイ|仮HP|死後|仮死|霊体"),
            (eng, r"\b(?:Block|Weak|Vulnerable|Decay|Trail|Airborne|Bespoke Weapons?|Intercept|Headhunter Rounds?|Trademark|Kunai|Overheal|Afterlife|Not Dead Yet|Intangible)\b"),
        ):
            for key, text in cards.items():
                if not key.endswith(".description"):
                    continue
                # SmartFormat variable names such as {Block:diff()} are not visible text.
                plain = re.sub(r"\[gold\].*?\[/gold\]|\{[^{}]*\}", "", text)
                if missing := re.search(keywords, plain):
                    errors.append(f"{key}: missing gold highlight for {missing[0]}")
        attacks = ("STARE_INTO_THE_DARK", "DARK_TIDE", "WAKING_TERROR", "CRACKED_REFLECTION",
                   "WITCHING_HOUR", "SUNKEN_CITY", "FERAL_HOWL", "HEAVY_PRICE")
        skills = ("SLEEPLESS_NIGHT", "DROWNING_DREAM", "SILENT_SCREAM", "UNDER_THE_BED",
                  "FALSE_AWAKENING", "SLEEP_PARALYSIS", "NIGHTMARE_TAKE_THEM")
        for names, ja, en in ((attacks, "自身に[gold]弱体[/gold]1", "Gain 1 [gold]Vulnerable[/gold]"),
                              (skills, "自身に[gold]脱力[/gold]2", "Gain 2 [gold]Weak[/gold]")):
            for name in names:
                key = f"STSVALOMOD-{name}.description"
                if name != "HEAVY_PRICE":
                    for text, penalty, unseal in (
                        (jpn[key], "[gold]プレイ時のみ[/gold]、" + ja, "[gold]解呪時[/gold]、さらに"),
                        (eng[key], "[gold]Play only[/gold]: " + en, "[gold]Unseal bonus[/gold]: "),
                    ):
                        lines = text.splitlines()
                        if (len(lines) != 3 or ":diff()" not in lines[0]
                                or not lines[1].startswith(penalty)
                                or not lines[2].startswith(unseal) or ":diff()" not in lines[2]
                                or penalty in lines[0] or penalty in lines[2]):
                            errors.append(f"{key}: expected base effect, Play-only penalty and additive Unseal bonus")
                    continue
                for text, penalty, bonus in (
                    (jpn[key], "[gold]プレイ時のみ[/gold]、" + ja, "[gold]解呪時[/gold]"),
                    (eng[key], "[gold]Play only[/gold]: " + en, "[gold]Unseal bonus[/gold]"),
                ):
                    lines = text.splitlines()
                    if len(lines) < 3 or not lines[0] or not lines[1].startswith(penalty) or not lines[2].startswith(bonus):
                        errors.append(f"{key}: expected base effect, play penalty and Unseal bonus")
        for name in ("PROWLER", "PROWLER_AMBUSH", "IF_I_NEVER_SLEEP", "HUSH_MONEY", "NIGHTMARE_HOUND",
                     "BREAK_THE_SEAL", "FIRST_LIGHT", "TIDAL_SURGE", "TIGHTEN_THE_GRIP", "LOOSE_ENDS",
                     "PROWLER_POUNCE", "RAKE", "READ_THEIR_FEAR", "FORBIDDEN_GIFT", "DEFUSE_UNDER_FIRE"):
            key = f"STSVALOMOD-{name}.description"
            if "手札の悪夢を1枚選" not in jpn[key] or "from your hand" not in eng[key]:
                errors.append(f"{key}: missing Nightmare selection from hand")
        for name in ("ult_cutin", "chamber_cutin", "fade_cutin", "clove_cutin"):
            with Image.open(MOD / "images/charui" / f"{name}.png") as cutin:
                if cutin.width < 1500:
                    errors.append(f"{name} too small for fullscreen")
    ids = [k.removesuffix(".title") for k in eng if k.endswith(".title")]
    assert len(ids) == count, (kind, len(ids))
    fallback = {"cards": "card.png", "relics": "relic.png", "powers": "power.png"}[kind]
    for parent in (MOD / "images" / folder, MOD / "images" / folder / "big"):
        expected_by_dir.setdefault(parent, set()).add(fallback)
    if kind == "cards":
        for key in eng:
            assert set(re.findall(r"{(\w+):", eng[key])) == set(re.findall(r"{(\w+):", jpn[key])), key
        assert FULL_ART <= {key.removeprefix("STSVALOMOD-").lower() for key in ids}
        for loc in (eng, jpn):
            if "{Ult" not in loc["STSVALOMOD-OPERATOR_SHOT.description"]:
                errors.append("Missing Ultimate Point reward on Operator Shot")
    for key in ids:
        assert all(loc[f"{key}.title"] and loc[f"{key}.description"] for loc in (eng, jpn)), key
        name = key.removeprefix("STSVALOMOD-").lower()
        paths = {f"{name}.png": small, f"big/{name}.png": big}
        if kind == "cards" and name in FULL_ART:
            paths = {f"{name}.png": (250, 350), f"big/{name}.png": (500, 700)}
        if kind == "relics":
            paths[f"{name}_outline.png"] = small
        for path, size in paths.items():
            file = MOD / "images" / folder / path
            expected_by_dir.setdefault(file.parent, set()).add(file.name)
            if not file.exists():
                errors.append(f"Missing {folder}/{path}")
                continue
            with Image.open(file) as im:
                im.load()
                assert im.size == size, (file, im.size)
                if kind != "cards":
                    assert im.getchannel("A").getextrema() == (0, 255), file
    print(kind, len(ids))
for folder, expected in expected_by_dir.items():
    for extra in sorted({p.name for p in folder.glob("*.png")} - expected):
        errors.append(f"Unused {folder.relative_to(MOD / 'images')}/{extra}")

kills = [MOD / "audio" / f"kill_{i}.mp3" for i in range(1, 6)]
assert set(kills) == set((MOD / "audio").glob("kill_*.mp3")), "Expected all five kill sounds"
assert len({p.read_bytes() for p in kills if p.stat().st_size}) == 5, "Empty or duplicate kill sound"

charui = MOD / "images" / "charui"
for agent in ("fade", "clove"):
    for suffix in ("", "_locked"):
        with Image.open(charui / f"char_select_{agent}{suffix}.png") as icon:
            if icon.convert("RGBA").getchannel("A").getextrema() != (255, 255):
                errors.append(f"{agent.capitalize()} selection portrait{suffix} must fill the button")
references = "\n".join(
    path.read_text(encoding="utf-8")
    for root in (MOD, MOD.parent / "StSValoModCode")
    for path in root.rglob("*")
    if path.is_file() and path.suffix in {".cs", ".tscn", ".gdshader", ".json"}
)
with Image.open(charui / "kill_medal.png") as medal:
    assert medal.width == medal.height and medal.mode == "RGBA"
    assert medal.getchannel("A").getextrema() == (0, 255)
events = MOD / "images/events"
assert {p.stem for p in events.glob("*.png")} == set(re.findall(r'AgentEvent\("(\w+)", wide: true\)', references))
for image in events.glob("*.png"):
    with Image.open(image) as portrait:
        assert 1.76 < portrait.width / portrait.height < 1.79, image
for image in sorted(charui.glob("*.png")):
    if image.name not in references:
        errors.append(f"Unused charui/{image.name}")
if errors:
    raise SystemExit(f"{len(errors)} errors\n" + "\n".join(errors))

for table in ("characters", "ancients", "events", "static_hover_tips"):
    en, ja = [json.loads((MOD / "localization" / lang / f"{table}.json").read_text()) for lang in ("eng", "jpn")]
    assert en.keys() == ja.keys()
    if table == "events":
        for event in ("NIGHT_MARKET", "SPIKE", "RANGE", "LAB", "OMEGA", "CYPHER", "KILLJOY"):
            assert f"STSVALOMOD-VALO_{event}.title" in en
            intro = f"STSVALOMOD-VALO_{event}.pages.INITIAL.description"
            for loc in (en, ja):
                assert "\n\n" in loc[intro] and all(loc[intro].split("\n\n")), intro
        for loc in (en, ja):
            assert loc["STSVALOMOD-VALO_RANGE.ui.counter"] == "{Amount}", "Keep the range score numeric beside the attack icon"
        for event, fields in {
            "SPIKE": "counter detonated done",
            "RANGE": "counter done gold card upgrade",
            "NIGHT_MARKET": "all",
        }.items():
            for field in fields.split():
                key = f"STSVALOMOD-VALO_{event}.ui.{field}"
                assert en[key].strip() and ja[key].strip(), key
        for page in ("MAP", "LOOT"):
            for suffix in (f"INITIAL.options.{page}", page):
                key = f"STSVALOMOD-VALO_CYPHER.pages.{suffix}.description"
                assert "全章" in ja[key] and "all acts" in en[key], key
        for key in ("STSVALOMOD-VALO_CYPHER.intel.event_title", "STSVALOMOD-VALO_CYPHER.intel.event_description",
                    "STSVALOMOD-VALO_CYPHER.intel.treasure_title", "STSVALOMOD-VALO_CYPHER.intel.treasure_description",
                    "STSVALOMOD-VALO_CYPHER.intel.enemies_title", "STSVALOMOD-VALO_CYPHER.intel.routes_title",
                    "STSVALOMOD-VALO_CYPHER.intel.left", "STSVALOMOD-VALO_CYPHER.intel.middle", "STSVALOMOD-VALO_CYPHER.intel.right",
                    "STSVALOMOD-VALO_NIGHT_MARKET.ui.limit",
                    "STSVALOMOD-VALO_NIGHT_MARKET.ui.package", "STSVALOMOD-VALO_NIGHT_MARKET.ui.buy",
                    "STSVALOMOD-VALO_NIGHT_MARKET.ui.sold", "STSVALOMOD-VALO_NIGHT_MARKET.ui.poor",
                    "STSVALOMOD-VALO_NIGHT_MARKET.ui.discount",
                    "STSVALOMOD-VALO_NIGHT_MARKET.ui.leave"):
            assert en[key].strip() and ja[key].strip(), key
        for key in en:
            assert sorted(re.findall(r"{\w+}", en[key])) == sorted(re.findall(r"{\w+}", ja[key])), key
    if table == "static_hover_tips":
        for loc in (en, ja):
            for field in ("title", "retainedTitle", "description", "retainedDescription"):
                assert loc[f"STSVALOMOD-BESPOKE_WEAPON.{field}"].strip()
    for agent in ("CHAMBER_CHARACTER", "FADE_CHARACTER", "CLOVE_CHARACTER"):
        assert {k.replace("JETT_CHARACTER", agent) for k in en if "JETT_CHARACTER" in k} <= en.keys()
for agent in ("chamber", "fade", "clove"):
    for name, size in {f"{agent}_text_energy": (24, 24), f"map_marker_{agent}": (49, 64), f"char_select_{agent}": (132, 195),
                       f"character_icon_{agent}": (64, 64), f"char_select_{agent}_locked": (132, 195)}.items():
        with Image.open(charui / f"{name}.png") as im:
            assert im.size == size
    with Image.open(charui / f"{agent}_fall.png") as sheet:
        assert sheet.width == sheet.height and sheet.width % 3 == 0
        cell = sheet.width // 3
        for y in range(3):
            for x in range(3):
                assert sheet.crop((x*cell, y*cell, (x+1)*cell, (y+1)*cell)).getchannel("A").getextrema() == (0, 255)
