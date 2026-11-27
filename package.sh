#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mode=${1:-demo}
case "$mode" in
  public) app="build/public/App Opening.app" ;;
  demo) app="build/App Opening.app" ;;
  *) echo "Usage: ./package.sh [public|demo]" >&2; exit 2 ;;
esac
./build.sh "$mode"
version=$(/usr/libexec/PlistBuddy -c 'Print CFBundleShortVersionString' Info.plist)
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/image" dist
ditto "$app" "$tmp/image/App Opening.app"
ln -s /Applications "$tmp/image/Applications"
volume="App Opening"
hdiutil create -quiet -format UDZO -fs HFS+ -volname "$volume" -srcfolder "$tmp/image" "$tmp/installer.dmg"
hdiutil verify -quiet "$tmp/installer.dmg"
mv "$tmp/installer.dmg" "dist/App-Opening-$version-$mode-universal.dmg"
