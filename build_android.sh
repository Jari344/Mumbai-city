#!/usr/bin/env bash
set -euo pipefail

# Mumbai - City of Dreams | Unity 6 LTS Android ARM64 Build Script
# Usage:
#   ./build_android.sh setup      # Bake URP assets, materials, scenes & Addressables
#   ./build_android.sh debug      # Build Debug ARM64 APK
#   ./build_android.sh release    # Build Release ARM64 APK (requires KEYSTORE_* env vars)
#   ./build_android.sh all        # Run setup + debug + release

MODE="${1:-debug}"
PROJECT_PATH="$(cd "$(dirname "$0")" && pwd)"
UNITY_BIN="${UNITY_BIN:-unity-editor}"
LOG_DIR="$PROJECT_PATH/Builds/Logs"
mkdir -p "$LOG_DIR" "$PROJECT_PATH/Builds/Android"

if ! command -v "$UNITY_BIN" >/dev/null 2>&1; then
  echo "ERROR: Unity 6 LTS executable not found ('$UNITY_BIN')."
  echo "Install Unity 6000.0.40f1 LTS with Android Build Support (SDK + NDK + OpenJDK 17)"
  echo "and set UNITY_BIN=/path/to/Unity before running this script."
  exit 1
fi

run_unity() {
  local method="$1"
  local logfile="$2"
  echo ">>> Running Unity method: $method"
  "$UNITY_BIN" \
    -batchmode \
    -quit \
    -nographics \
    -projectPath "$PROJECT_PATH" \
    -buildTarget Android \
    -executeMethod "$method" \
    -logFile "$logfile"
  echo ">>> Completed: $method (log: $logfile)"
}

case "$MODE" in
  setup)
    run_unity "Mumbai.Editor.MumbaiProjectBuilder.BuildEntireProject" "$LOG_DIR/setup.log"
    ;;
  debug)
    run_unity "Mumbai.Editor.MumbaiProjectBuilder.BuildEntireProject" "$LOG_DIR/setup.log"
    run_unity "Mumbai.Editor.MumbaiAndroidBuildPipeline.BuildDebugAPK" "$LOG_DIR/build_debug.log"
    ;;
  release)
    run_unity "Mumbai.Editor.MumbaiProjectBuilder.BuildEntireProject" "$LOG_DIR/setup.log"
    run_unity "Mumbai.Editor.MumbaiAndroidBuildPipeline.BuildReleaseAPK" "$LOG_DIR/build_release.log"
    ;;
  all)
    run_unity "Mumbai.Editor.MumbaiProjectBuilder.BuildEntireProject" "$LOG_DIR/setup.log"
    run_unity "Mumbai.Editor.MumbaiAndroidBuildPipeline.BuildDebugAPK" "$LOG_DIR/build_debug.log"
    run_unity "Mumbai.Editor.MumbaiAndroidBuildPipeline.BuildReleaseAPK" "$LOG_DIR/build_release.log"
    ;;
  *)
    echo "Unknown mode: $MODE (expected setup | debug | release | all)"
    exit 1
    ;;
esac

ls -lh "$PROJECT_PATH/Builds/Android" || true
