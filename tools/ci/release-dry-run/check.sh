set -euo pipefail
tools="$ANDROID_HOME/build-tools/36.0.0"
fingerprint() {
  "$tools/apksigner" verify --print-certs "$1" | awk '/certificate SHA-256 digest/ {print $NF}'
}
version() {
  "$tools/aapt" dump badging "$1" | sed -n "1s/.*versionCode='\([0-9]*\)'.*/\1/p"
}
hash=$(fingerprint candidate.apk)
code=$(version candidate.apk)
size=$(wc -c < candidate.apk)
printf 'candidate code=%s bytes=%s certificate=%s\n' "$code" "$size" "$hash" | tee upgrade.txt
[[ "$code" == "$LC_BUILD_NUMBER" ]] || { echo 'APK version code must match the CI build number (#357)'; exit 1; }
[[ -n "$hash" && "$size" -gt 0 ]]
unzip -tq candidate.apk
while read -r tag; do
  rm -f long-century-debug.apk
  gh release download "$tag" -p long-century-debug.apk || continue
  old=$(version long-century-debug.apk)
  [[ -n "$old" && "$old" -lt "$code" ]] || continue
  [[ "$(fingerprint long-century-debug.apk)" == "$hash" ]] || continue
  mv long-century-debug.apk previous.apk
  previous_size=$(wc -c < previous.apk)
  printf 'previous tag=%s code=%s bytes=%s size_change_bytes=%+d\n' \
    "$tag" "$old" "$previous_size" "$((size - previous_size))" | tee -a upgrade.txt
  exit 0
done < candidates
echo 'No numbered APK has a lower code and the same signing certificate.'
exit 1
