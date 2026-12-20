#!/usr/bin/env bash
# 저장소(원본) <-> Unity가 여는 Windows 사본.  push: 저장소 -> Windows,  pull: Windows -> 저장소
set -e
here="$(cd "$(dirname "$0")/.." && pwd)"; win="${ROSE_CAFE_WIN:-/mnt/c/Users/dbcod/RoseCafe}"
case "$1" in push) from="$here"; to="$win";; pull) from="$win"; to="$here";; *) echo "push | pull"; exit 1;; esac
mkdir -p "$to"
for d in Assets Packages ProjectSettings; do rsync -rt --modify-window=2 --update "$from/$d" "$to/"; done
