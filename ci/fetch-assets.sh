#!/usr/bin/env bash
# Скачивает сторонние ассеты из первоисточников и раскладывает нужное в MamalygaUnity/Assets/Resources/TP (в git не хранится:
# лицензия Hornbill запрещает перезаливку моделей). Повторный запуск берёт архивы из $TP_DL.
# Источники и лицензии — в README, раздел «Сторонние ассеты».
set -euo pipefail
cd "$(dirname "$0")/.."
OUT=MamalygaUnity/Assets/Resources/TP
DL=${TP_DL:-/tmp/tp-dl}
mkdir -p "$DL"
rm -rf "$OUT"; mkdir -p "$OUT"
trap 'echo "ОШИБКА в строке $LINENO — частичные ассеты удалены"; rm -rf "$OUT"' ERR
itch() { # user game dir
  if ! ls "$DL/$3"/*.zip >/dev/null 2>&1; then
    for i in 1 2 3 4; do python3 ci/itch_fetch.py "$1" "$2" "$DL/$3" "${@:4}" && break; echo "повтор itch $2 через $((i*20)) с"; sleep $((i*20)); done
  fi
  ls "$DL/$3"/*.zip >/dev/null
}
itch hornbillgames lowpoly-hypercasual hb
itch thcyrax customizable-stickman-hypercasual st Blender
itch skozyart stylized-convenience-store-free-low-poly-3d-assets cvs
itch akashjikadra warehouse-essentials-40-stylized-3d-props wh
itch kureca panelka-pack pk

X="$DL/x"; rm -rf "$X"; mkdir -p "$X"
unzip -q -o "$DL"/hb/*.zip 'fbx/hc_runner/smooth/*' 'fbx/hc_crowd/smooth/*' 'fbx/hc_course/smooth/*' -d "$X/hb"
unzip -q -o "$DL"/st/*.zip -d "$X/st"
unzip -q -o "$DL"/cvs/*.zip -d "$X/cvs"
unzip -q -o "$DL"/wh/*.zip 'Models/Static_LOD1_FBX/*' 'Textures/*' -d "$X/wh"
unzip -q -o "$DL"/pk/*.zip 'Panelka/Panels/*' 'Panelka/Doors/BlueMetalDoordiffuse.png' 'Panelka/VodaVendingMachinwFront.png' 'Panelka/WhiteBricks.png' -d "$X/pk"

# Hornbill: трасса, ворота, пушка, декор
H="$X/hb/fbx"; mkdir -p "$OUT/Props/hb"
for f in hc_runner/smooth/lanes_city/lane_city_straight hc_runner/smooth/scenery/city_building_side_a hc_runner/smooth/scenery/city_building_side_b \
         hc_runner/smooth/scenery/street_lamp_runner hc_runner/smooth/obstacles/barrier_low_slide hc_crowd/smooth/gates/gate_frame_single \
         hc_crowd/smooth/shooters/crowd_cannon hc_crowd/smooth/shooters/spawner_pad hc_course/smooth/decor/tree_lollipop hc_course/smooth/decor/bush_round \
         hc_course/smooth/decor/cloud_prop_floating hc_course/smooth/track_ends/podium_steps hc_course/smooth/decor/balloon_arch; do
  cp "$H/$f.fbx" "$OUT/Props/hb/"
done
# Магазин (Skozy): стойка, сканер, терминал, стеллаж, холодильник, бутылки
mkdir -p "$OUT/Props/cvs/Textures"; cp "$X"/cvs/Textures/*.png "$OUT/Props/cvs/Textures/"
find "$X/cvs" -name '*.fbx' -exec cp {} "$OUT/Props/cvs/" \;
# Склад (Akash Jikadra, CC0): коробки и полки
mkdir -p "$OUT/Props/wh"
for f in Box_Medium Box_Small Box_Tall Storage_Shelf Pallet Hand_Trolley Traffic_Cone Safety_Barrier Parcel_Scale Open_Carton; do
  cp "$X/wh/Models/Static_LOD1_FBX/$f"*.fbx "$OUT/Props/wh/" 2>/dev/null || true
done
cp "$X"/wh/Textures/Warehouse_BaseColor.png "$OUT/Props/wh/"
# Панельки (Kureca, CC0)
mkdir -p "$OUT/Tex/panelka"
cp "$X"/pk/Panelka/Panels/{II-68.png,Panel1.png,Panel2.png,Panel3.png,Panel5.png,Panel6.png,Panel1Edge.png} "$X"/pk/Panelka/Doors/BlueMetalDoordiffuse.png "$X"/pk/Panelka/WhiteBricks.png "$OUT/Tex/panelka/"

# Герой: Customizable Stickman (thcyrax, CC BY 4.0) — Blender переименовывает кости в Mixamo
BL=$(ls -d "$DL"/blender-3.6*/ 2>/dev/null | head -1 || true)
if [ -z "$BL" ]; then curl -sSL --retry 4 -o "$DL/blender.tar.xz" https://download.blender.org/release/Blender3.6/blender-3.6.15-linux-x64.tar.xz; tar -xf "$DL/blender.tar.xz" -C "$DL"; rm "$DL/blender.tar.xz"; BL=$(ls -d "$DL"/blender-3.6*/ | head -1); fi
mkdir -p "$OUT/Hero/Tex" "$OUT/Anim"
"$BL/blender" -b --factory-startup --python ci/assets.py -- "$X/st/Fbx/Hypercasual Customizable Stickman.fbx" "$OUT/Hero/Stickman.fbx" | grep -E 'renamed|exported'
cp "$X"/st/Textures/*_texture.png "$OUT/Hero/Tex/"
for a in "Idle" "Idle 2" "Walking" "Run" "Jump" "Dance 1" "Wave" "Cheers" "Clap" "Sad" "Sitting" "Pushing" "Boxing" "Floating"; do
  cp "$X/st/Animations/Stickman $a.fbx" "$OUT/Anim/$(echo "$a" | tr -d ' ').fbx"
done

# Мемные персонажи: 100 Avatars R2 (Polygonal Mind) — FBX с риггом Mixamo + текстура
mkdir -p "$OUT/Chars"
while read -r n; do
  [ -z "$n" ] && continue; id=${n%%_*}
  for ext in fbx png; do
    f="$DL/av/100Avatars_$n.$ext"
    [ -s "$f" ] || { mkdir -p "$DL/av"; curl -sSfL --retry 4 -o "$f" "https://raw.githubusercontent.com/PolygonalMind/100Avatars/master/100Avatars_$id/100Avatars_$n.$ext"; }
    cp "$f" "$OUT/Chars/$n.$ext"
  done
done < ci/avatars.txt

echo "Ассеты: $(find "$OUT" -type f | wc -l) файлов, $(du -sh "$OUT" | cut -f1)"
