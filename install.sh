#!/bin/sh
# RaotRifle for Linux - installer
# Usage: sh install.sh [game folder]
VERSION="1.1.1"
HERE=$(cd "$(dirname "$0")" && pwd -P) || exit 1
FILES="$HERE/files"
STATE="RaotRifle"
GAME_HASH="6547d9b6be9dc1c946d38984ba9cdbd639f3d1a33417c2e24c3ca86fac44c30a"

say() { printf '%s\n' "$@"; }

fail() {
	say "" "$@"
	pause
	exit 1
}

# Keeps the window open when the script was started from a file manager.
pause() {
	if [ -t 0 ] && [ -z "$UNATTENDED" ]; then
		printf '\nPress Enter to close '
		read -r _
	fi
}

is_game() { [ -f "$1/raot" ] && [ -f "$1/GameAssembly.so" ] && [ -f "$1/UnityPlayer.so" ]; }

find_game() {
	for d in "$1" "$PWD" "$HERE" "$HERE/.."; do
		if [ -n "$d" ] && is_game "$d"; then
			(cd "$d" && pwd -P)
			return
		fi
	done
	[ -n "$1" ] && return
	for d in "$HOME/Games" "$HOME/games" "$HOME/Downloads" "$HOME/Desktop" "$HOME/Documents" "$HOME/.config/itch/apps" "$HOME"; do
		[ -d "$d" ] || continue
		found=$(find "$d" -maxdepth 4 -name GameAssembly.so -type f 2>/dev/null | while IFS= read -r f; do
			is_game "$(dirname "$f")" && dirname "$f" && break
		done)
		if [ -n "$found" ]; then
			(cd "$found" && pwd -P)
			return
		fi
	done
}

say "RaotRifle v$VERSION for Linux - installer" "----------------------------------------"

[ "$(uname -s)" = "Linux" ] || fail "This package is for Linux. Use the Windows package on Windows."
case "$(uname -m)" in
	x86_64 | amd64) ;;
	*) fail "RAOT and this mod need a 64-bit Intel or AMD computer. This one is $(uname -m)." ;;
esac
for f in libdoorstop.so dotnet/libcoreclr.so BepInEx/core/BepInEx.Unity.IL2CPP.dll BepInEx/plugins/RaotRifle/RaotRifle.dll BepInEx/patchers/RaotRifle.LinuxFix.dll RaotRifle.sh; do
	[ -f "$FILES/$f" ] || fail "Some package files are missing ($f)." "Extract the whole archive to a folder first, then run install.sh from there."
done

GAME=$(find_game "$1")
if [ -z "$GAME" ] && [ -t 0 ] && [ -z "$UNATTENDED" ]; then
	say "" "Could not find RAOT. Type or drop the path of the game folder here" "(the folder that contains the file 'raot'):"
	read -r answer
	answer=$(printf '%s' "$answer" | sed "s/^ *['\"]\{0,1\}//; s/['\"]\{0,1\} *\$//; s/^file:\/\///; s/%20/ /g")
	case "$answer" in "~"*) answer="$HOME${answer#\~}" ;; esac
	is_game "$answer" && GAME=$(cd "$answer" && pwd -P)
fi
if [ -z "$GAME" ]; then
	[ -n "$1" ] && [ -f "$1/raot.exe" ] && fail "That is the Windows version of RAOT. Use the Windows package, or download the Linux version of the game."
	fail "RAOT for Linux was not found. The folder must contain raot, GameAssembly.so and UnityPlayer.so." "Run it like this:  sh install.sh \"/path/to/raot 2.086\""
fi
say "Game folder: $GAME"

[ -w "$GAME" ] || fail "You are not allowed to write to the game folder." "Move the game to a folder of your own, for example $HOME/Games."
for p in /proc/[0-9]*/exe; do
	[ "$(readlink "$p" 2>/dev/null)" = "$GAME/raot" ] && fail "RAOT is running. Close the game and run the installer again."
done
if command -v sha256sum >/dev/null 2>&1; then
	set -- $(sha256sum "$GAME/GameAssembly.so")
	[ "$1" = "$GAME_HASH" ] || fail "This is not the Linux version of RAOT 2.086 the mod was made for." "Download it again from https://roarkdev.itch.io/raot-build"
fi

cd "$GAME" || exit 1
if [ -d BepInEx ] && [ ! -f "$STATE/files.txt" ]; then
	backup="BepInEx_backup_$(date +%Y%m%d-%H%M%S)"
	say "BepInEx is already installed. This mod needs its own version, so the old one is kept in $backup."
	mkdir "$backup" || fail "Could not create the backup folder."
	for f in BepInEx dotnet libdoorstop.so run_bepinex.sh .doorstop_version; do
		if [ -e "$f" ]; then mv "$f" "$backup/" || fail "Could not move $f."; fi
	done
fi

say "Installing..."
mkdir -p "$STATE" || fail "Could not write to the game folder."
[ -f "$STATE/files.txt" ] && mv "$STATE/files.txt" "$STATE/files.old"
(cd "$FILES" && find . -type f | sed 's/^\.\///') >"$STATE/files.txt"
cp -R "$FILES/." . || fail "Copying failed. Is the disk full?"
if [ -f "$STATE/files.old" ]; then
	while IFS= read -r f; do
		grep -qxF -- "$f" "$STATE/files.txt" || rm -f -- "$f"
	done <"$STATE/files.old"
	rm -f "$STATE/files.old"
fi
# Made from the game by an older loader version.
rm -rf BepInEx/interop BepInEx/cache
chmod +x raot RaotRifle.sh "$STATE/uninstall.sh"
printf '%s\n' "$VERSION" >"$STATE/version.txt"

say "" "Done. RaotRifle v$VERSION is installed." "" \
	"Start the game with RaotRifle.sh in the game folder." \
	"The first start needs internet and takes about a minute. The window stays black meanwhile." \
	"Starting 'raot' directly runs the game without the mod." "" \
	"Everyone in the match needs the mod. F ready, hold left click = fire bar, hold right click = zoom." \
	"To remove the mod, run RaotRifle/uninstall.sh in the game folder."
pause
