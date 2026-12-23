#!/usr/bin/env bash
# Telefondaki Modelist'in yeni sürümünü derler, imzalar ve depoya hazırlar: apk/Modelist-X.Y.Z.apk, guncelleme.json ve
# README'deki bağlantılar. Commit ve push elle yapılır; sürüm numarası bilgisayardaki Modelist ile aynı olmalıdır.
#
# Önce app/build.gradle.kts içinde versionCode'u 1 artır, versionName'i yükselt.
# Gerekenler: ANDROID_HOME, gizli imza deposunun yeri ANAHTAR_DIZINI (varsayılan ../../cikti-anahtar). Anahtar buraya girmez.
set -euo pipefail
cd "$(dirname "$0")"

ANAHTAR_DIZINI="$(cd "${ANAHTAR_DIZINI:-../../cikti-anahtar}" && pwd)"
SERTIFIKA="95ef20a61a9f40036d1a23f5804087dfc1afe1ce0e119d2c172a777569ba7b93"
: "${ANDROID_HOME:?ANDROID_HOME ayarlı değil}"

SURUM=$(sed -n 's/.*versionName = "\([^"]*\)".*/\1/p' app/build.gradle.kts)
KOD=$(sed -n 's/.*versionCode = \([0-9]*\).*/\1/p' app/build.gradle.kts)
PC=$(sed -n 's/.*const string Surum = "\([^"]*\)".*/\1/p' ../src/Program.cs | tail -1)   # ilki yalnız güncelleme denemesinin
[ "$SURUM" = "$PC" ] || { echo "Sürümler farklı: telefon $SURUM, bilgisayar $PC"; exit 1; }
ESKI=$(python3 -c 'import json;print(json.load(open("guncelleme.json"))["kod"])' 2>/dev/null || echo 0)
[ "$KOD" -gt "$ESKI" ] || { echo "versionCode ($KOD) yayındakinden ($ESKI) büyük olmalı"; exit 1; }

trap 'rm -f imza.properties' EXIT
sed "s#^storeFile=.*#storeFile=$ANAHTAR_DIZINI/cikti.jks#" "$ANAHTAR_DIZINI/imza.properties" > imza.properties
echo "sdk.dir=$ANDROID_HOME" > local.properties
./gradlew --no-daemon -q clean :cekirdek:test :app:assembleRelease

APK=app/build/outputs/apk/release/app-release.apk
IMZA=$("$ANDROID_HOME"/build-tools/35.0.0/apksigner verify --print-certs "$APK" | sed -n 's/.*SHA-256 digest: //p' | head -1)
[ "$IMZA" = "$SERTIFIKA" ] || { echo "APK yanlış anahtarla imzalanmış: $IMZA"; exit 1; }

rm -rf apk && mkdir apk && cp "$APK" "apk/Modelist-$SURUM.apk"
sed -i -E "s#mobil/apk/Modelist-[0-9.]+\.apk#mobil/apk/Modelist-$SURUM.apk#g" ../README.md
python3 - "$SURUM" "$KOD" <<'PY'
import hashlib, json, sys
surum, kod = sys.argv[1], int(sys.argv[2])
apk = f"apk/Modelist-{surum}.apk"
veri = open(apk, "rb").read()
json.dump({"surum": surum, "kod": kod, "apk": apk, "boyut": len(veri), "sha256": hashlib.sha256(veri).hexdigest()}, open("guncelleme.json", "w"), indent=2)
open("guncelleme.json", "a").write("\n")
PY
echo "Hazır: apk/Modelist-$SURUM.apk (kod $KOD)"
