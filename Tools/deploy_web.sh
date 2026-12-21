#!/usr/bin/env bash
# 웹 버전 배포: Windows 사본의 WebGL 빌드를 저장소 Builds/WebGL(깃 제외)로 가져와 Cloudflare Workers에 올린다.
#   1) Unity에서 'Rose Cafe/웹(WebGL) 빌드' (또는 -executeMethod RoseCafe.Editor.WebBuilder.Build)
#   2) bash Tools/deploy_web.sh          (처음 한 번은 npx wrangler login)
set -e
here="$(cd "$(dirname "$0")/.." && pwd)"; win="${ROSE_CAFE_WIN:-/mnt/c/Users/dbcod/RoseCafe}"
src="$win/Builds/WebGL"
[ -f "$src/index.html" ] || { echo "WebGL 빌드가 없다: $src"; exit 1; }
mkdir -p "$here/Builds"
rsync -rt --delete "$src/" "$here/Builds/WebGL/"
# Workers 정적 파일은 한 파일 25 MiB까지
big=$(find "$here/Builds/WebGL" -type f -size +25M)
[ -z "$big" ] || { echo "25 MiB를 넘는 파일: $big"; exit 1; }
du -sh "$here/Builds/WebGL"
cd "$here/Tools/web" && npx -y wrangler@4 deploy
