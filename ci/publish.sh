#!/usr/bin/env bash
# Публикует содержимое папки (логи, кадры, отчёт) в ветку ci-results: latest/ и runs/<N>/.
set -u
RUN="$1"; SHA="$2"; SRC="$3"
[ -d "$SRC" ] || { echo "нет $SRC"; exit 0; }
mkdir -p /tmp/pub && cp -r "$SRC"/. /tmp/pub/
cd /tmp && rm -rf cires && git clone -q --depth 1 --branch ci-results "https://x-access-token:$GITHUB_TOKEN@github.com/$GITHUB_REPOSITORY" cires 2>/dev/null || { mkdir cires && cd cires && git init -q && git checkout -q -b ci-results && git remote add origin "https://x-access-token:$GITHUB_TOKEN@github.com/$GITHUB_REPOSITORY"; cd ..; }
cd cires
git config user.name "mamalyga-ci"; git config user.email "ci@users.noreply.github.com"
if [ "$(cat latest/COMMIT 2>/dev/null)" != "$SHA" ]; then rm -rf latest; fi
mkdir -p latest "runs/$RUN"
cp -r /tmp/pub/. latest/; cp -r /tmp/pub/. "runs/$RUN/"
echo "$SHA" > latest/COMMIT
find latest "runs/$RUN" -name '*.log' -size +3M -exec sh -c 'tail -c 3000000 "$1" > "$1.tail" && mv "$1.tail" "$1"' _ {} \;
git add -A latest "runs/$RUN"
git commit -q -m "CI #$RUN для $SHA" || { echo "нечего коммитить"; exit 0; }
for i in 1 2 3; do git push -q origin ci-results && break; git pull -q --rebase origin ci-results || true; done
