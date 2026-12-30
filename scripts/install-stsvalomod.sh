#!/usr/bin/env bash
set -euo pipefail

APP_ID="2868840"
GAME_NAME="Slay the Spire 2"
BASELIB_ID="3737335127"
BASELIB_STEAM_URL="steam://url/CommunityFilePage/${BASELIB_ID}"
BASELIB_WEB_URL="https://steamcommunity.com/sharedfiles/filedetails/?id=${BASELIB_ID}"

info() { printf '%s\n' "$*"; }
warn() { printf '警告: %s\n' "$*" >&2; }
fail() { printf 'エラー: %s\n' "$*" >&2; exit 1; }

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"

find_mod_source() {
    local candidate
    for candidate in \
        "$script_dir/StSValoMod" \
        "$script_dir/../StSValoMod" \
        "$script_dir/../dist/StSValoMod" \
        "$script_dir/../tmp/dist/StSValoMod"
    do
        if [[ -f "$candidate/StSValoMod.dll" && -f "$candidate/StSValoMod.json" && -f "$candidate/StSValoMod.pck" ]]; then
            printf '%s\n' "$candidate"
            return 0
        fi
    done
    return 1
}

source_dir="$(find_mod_source)" || fail '配布用ZIPを展開したフォルダーで実行してください。StSValoMod.dll / StSValoMod.pck / StSValoMod.json が見つかりません。'

steam_roots=()
add_steam_root() {
    local root="$1"
    [[ -d "$root/steamapps" ]] || return 0
    local existing
    for existing in "${steam_roots[@]+"${steam_roots[@]}"}"; do
        [[ "$existing" == "$root" ]] && return 0
    done
    steam_roots+=("$root")
}

add_steam_root "$HOME/.local/share/Steam"
add_steam_root "$HOME/.steam/steam"
add_steam_root "$HOME/.steam/root"
add_steam_root "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam"

library_roots=()
add_library_root() {
    local library="$1"
    [[ -d "$library/steamapps" ]] || return 0
    local existing
    for existing in "${library_roots[@]+"${library_roots[@]}"}"; do
        [[ "$existing" == "$library" ]] && return 0
    done
    library_roots+=("$library")
}

for steam_root in "${steam_roots[@]+"${steam_roots[@]}"}"; do
    add_library_root "$steam_root"
    vdf="$steam_root/steamapps/libraryfolders.vdf"
    [[ -f "$vdf" ]] || continue
    while IFS= read -r line || [[ -n "$line" ]]; do
        if [[ "$line" =~ \"path\"[[:space:]]+\"([^\"]+)\" ]]; then
            add_library_root "${BASH_REMATCH[1]}"
        fi
    done < "$vdf"
done

if [[ ${#library_roots[@]} -eq 0 ]]; then
    fail 'Steam のフォルダーが見つかりませんでした。Steam版の Slay the Spire 2 をインストールしてから実行してください。'
fi

game_dir=""
for library_root in "${library_roots[@]}"; do
    candidate="$library_root/steamapps/common/$GAME_NAME"
    if [[ -f "$candidate/SlayTheSpire2" || -d "$candidate/data_sts2_linuxbsd_x86_64" ]]; then
        game_dir="$candidate"
        break
    fi
done

if [[ -z "$game_dir" ]]; then
    if [[ ! -t 0 ]]; then
        fail 'Slay the Spire 2 のインストール先が見つかりませんでした。'
    fi
    info 'Slay the Spire 2 のフォルダーが自動で見つかりませんでした。'
    info 'Steam の「管理 → ローカルファイルを閲覧」で開いたフォルダーを入力してください。'
    printf 'ゲームのフォルダー: '
    IFS= read -r game_dir || true
    game_dir="${game_dir/#\~/$HOME}"
fi

if [[ -z "$game_dir" || ! -d "$game_dir" ]]; then
    fail "Slay the Spire 2 のフォルダーが見つかりませんでした: ${game_dir:-（空欄）}"
fi
if [[ ! -f "$game_dir/SlayTheSpire2" && ! -d "$game_dir/data_sts2_linuxbsd_x86_64" ]]; then
    fail "Slay the Spire 2 のフォルダーではありません: $game_dir"
fi
game_dir="$(cd -- "$game_dir" && pwd)"

game_running() {
    pgrep -x SlayTheSpire2 >/dev/null 2>&1 || pgrep -x SlayTheSpire2.x86_64 >/dev/null 2>&1
}

if command -v pgrep >/dev/null 2>&1; then
    if game_running; then
        info 'Slay the Spire 2 が起動中です。ゲームを終了してください。'
        info '終了を検知したら自動でインストールを続行します…'
        while game_running; do
            sleep 2
        done
        info 'ゲームの終了を確認しました。'
    fi
else
    warn 'pgrep が見つからないため、ゲームが終了していることを確認できません。'
fi

baselib_installed() {
    local library_root
    for library_root in "${library_roots[@]}"; do
        if [[ -f "$library_root/steamapps/workshop/content/$APP_ID/$BASELIB_ID/BaseLib/BaseLib.dll" ]]; then
            return 0
        fi
    done
    [[ -f "$game_dir/mods/BaseLib/BaseLib.dll" ]]
}

open_url() {
    local url="$1"
    if command -v xdg-open >/dev/null 2>&1 && xdg-open "$url" >/dev/null 2>&1; then
        return 0
    fi
    return 1
}

if baselib_installed; then
    info 'BaseLib を確認しました。'
else
    info 'BaseLib が見つかりません。Steam のワークショップページを開きます。'
    info '開いたページで「サブスクライブ」を押すと、導入完了まで自動で待機します。'
    if ! open_url "$BASELIB_STEAM_URL"; then
        if ! open_url "$BASELIB_WEB_URL"; then
            info "ブラウザーで次のページを開いて「サブスクライブ」を押してください: $BASELIB_WEB_URL"
        fi
    fi
    printf 'BaseLib を待っています'
    until baselib_installed; do
        sleep 2
        printf '.'
    done
    printf '\nBaseLib の導入を確認しました。\n'
fi

target_dir="$game_dir/mods/StSValoMod"
mkdir -p "$target_dir"
for file in StSValoMod.dll StSValoMod.json StSValoMod.pck; do
    cp -f "$source_dir/$file" "$target_dir/$file"
    [[ -f "$target_dir/$file" ]] || fail "ファイルのコピーに失敗しました: $file"
done
touch "$target_dir/.auto-update"
info "StSValoMod を $target_dir にインストールしました。"

settings_state="none"

enable_mods_in_settings() {
    command -v python3 >/dev/null 2>&1 || return 1
    local data_dir="$HOME/.local/share/SlayTheSpire2"
    if [[ -n "${XDG_DATA_HOME:-}" ]]; then
        data_dir="$XDG_DATA_HOME/SlayTheSpire2"
    fi
    [[ -d "$data_dir" ]] || return 1
    [[ -n "$(find "$data_dir" -type f -name 'settings.save' -print -quit 2>/dev/null)" ]] || return 1

    local valid=0
    local settings_file
    local result
    while IFS= read -r -d '' settings_file; do
        if result="$(python3 - "$settings_file" <<'PY'
import json
import shutil
import sys
from pathlib import Path

path = Path(sys.argv[1])
data = json.loads(path.read_text(encoding="utf-8"))
mods = data.get("mod_settings")
changed = not isinstance(mods, dict)
if changed:
    mods = {}
    data["mod_settings"] = mods
if mods.get("mods_enabled") is not True:
    mods["mods_enabled"] = True
    changed = True
mod_list = mods.get("mod_list")
if not isinstance(mod_list, list):
    mod_list = []
    mods["mod_list"] = mod_list
    changed = True
for entry in mod_list:
    if (
        isinstance(entry, dict)
        and entry.get("id") in ("BaseLib", "StSValoMod")
        and entry.get("is_enabled") is not True
    ):
        entry["is_enabled"] = True
        changed = True
if changed:
    backup = path.with_name(path.name + ".installer-backup")
    if not backup.exists():
        shutil.copy2(path, backup)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print("changed" if changed else "already")
PY
)"; then
            valid=1
            if [[ "$result" == "changed" ]]; then
                settings_state="changed"
            elif [[ "$result" == "already" && "$settings_state" == "none" ]]; then
                settings_state="already"
            fi
        else
            warn "設定ファイルを自動更新できませんでした: $settings_file"
        fi
    done < <(find "$data_dir" -type f -name 'settings.save' -print0 2>/dev/null)
    [[ "$valid" -eq 1 ]]
}

if enable_mods_in_settings; then
    if [[ "$settings_state" == "changed" ]]; then
        info 'ゲーム内のMod有効化設定も自動でオンにしました（バックアップ: settings.save.installer-backup）。'
    else
        info 'ゲーム内のMod有効化設定はすでにオンです。'
    fi
    info 'Steam から Slay the Spire 2 を起動すると、Modが有効な状態で始まります。'
else
    info 'ゲーム内のMod有効化設定は自動更新していません。'
    info 'ゲームを起動し、「Mods」画面で BaseLib と StSValoMod を有効にしてから、ゲームを再起動してください。'
fi

info '完了しました。'
