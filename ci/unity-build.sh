#!/usr/bin/env bash
# Сборка Unity в docker-образе game-ci с явным логом (game-ci не сохраняет лог в файл).
# Использование: ci/unity-build.sh <образ> <метод> <имя-лога>
# Лицензия: серийный номер извлекается из Unity_lic.ulf (как в game-ci), активация → сборка → возврат лицензии.
set -u
IMAGE="$1"; METHOD="$2"; LOG="$3"
mkdir -p logs
SERIAL=$(printf '%s' "$UNITY_LICENSE" | grep -o 'DeveloperData Value="[^"]*"' | sed 's/.*Value="//; s/"$//' | base64 -d 2>/dev/null | tail -c +5)
if [ -z "$SERIAL" ]; then echo "::error::Не удалось извлечь серийный номер из UNITY_LICENSE"; exit 1; fi
docker pull -q "$IMAGE"
docker run --rm -v "$PWD:/project" -w /project -e UNITY_EMAIL -e UNITY_PASSWORD -e SERIAL="$SERIAL" -e METHOD="$METHOD" -e LOG="$LOG" -e BUILD_NUMBER "$IMAGE" bash -c '
  mkdir -p /root/.cache/unity3d /root/.local/share/unity3d/Unity /tmp/blank
  unity-editor -batchmode -nographics -quit -logFile /project/logs/activate-$LOG.log -serial "$SERIAL" -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -projectPath /tmp/blank
  echo "активация: код $?"
  unity-editor -batchmode -nographics -quit -logFile /project/logs/$LOG.log -projectPath /project/MamalygaUnity -executeMethod "$METHOD"
  code=$?; echo "сборка: код $code"
  unity-editor -batchmode -nographics -quit -logFile /project/logs/return-$LOG.log -returnlicense -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -projectPath /tmp/blank || true
  chmod -R a+rwX /project/logs /project/MamalygaUnity/Builds /project/MamalygaUnity/Library 2>/dev/null || true
  exit $code
'
code=$?
grep -iv "password\|serial" logs/activate-$LOG.log 2>/dev/null | grep -E "Licens|entitlement|Error" | tail -n 8 || true
echo "---- ошибки компиляции/сборки ----"
grep -E "error CS|Error building|BuildFailedException|Сборка|Scripts have compiler errors|Exception" logs/$LOG.log | head -n 80 || true
exit $code
