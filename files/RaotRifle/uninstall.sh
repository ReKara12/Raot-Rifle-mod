#!/bin/sh
# RaotRifle for Linux - uninstaller
STATE=$(cd "$(dirname "$0")" && pwd -P) || exit 1
GAME=$(dirname "$STATE")
LIST="$STATE/files.txt"

done_with() {
	printf '%s\n' "$2"
	if [ -t 0 ] && [ -z "$UNATTENDED" ]; then
		printf '\nPress Enter to close '
		read -r _
	fi
	exit "$1"
}

[ -f "$LIST" ] && [ -f "$GAME/raot" ] || done_with 1 "The list of installed files is missing. Nothing was changed."
for p in /proc/[0-9]*/exe; do
	[ "$(readlink "$p" 2>/dev/null)" = "$GAME/raot" ] && done_with 1 "RAOT is running. Close the game first."
done
cd "$GAME" || exit 1
if [ -n "$(find BepInEx/plugins -type f ! -path 'BepInEx/plugins/RaotRifle/*' 2>/dev/null | head -n 1)" ]; then
	rm -rf BepInEx/plugins/RaotRifle
	done_with 0 "RaotRifle was removed. BepInEx stays because other mods in BepInEx/plugins use it. RaotRifle.sh still starts the game with them."
fi
# The loader builds these from the game.
rm -rf BepInEx/interop BepInEx/unity-libs BepInEx/cache
rm -f BepInEx/LogOutput.log* BepInEx/config/BepInEx.cfg
while IFS= read -r f; do
	case "$f" in "" | /* | *..*) continue ;; esac
	rm -f -- "$f"
done <"$LIST"
rm -f "$STATE/files.txt" "$STATE/version.txt"
for d in BepInEx dotnet RaotRifle; do
	[ -d "$d" ] && find "$d" -depth -type d -exec rmdir {} + 2>/dev/null
done
done_with 0 "RaotRifle was removed."
