#!/usr/bin/env bash
# Run from any directory. All Python packages and browser binaries stay in promo_ad.
set -euo pipefail

cd -- "$(dirname -- "$0")"

ffmpeg -version >/dev/null
ffprobe -version >/dev/null
export PLAYWRIGHT_BROWSERS_PATH=0

if [[ ! -x .venv/bin/python ]]; then
    python3 -m venv --without-pip .venv
fi
if python3 -m pip --version >/dev/null 2>&1; then
    python3 -m pip --python .venv/bin/python install -r requirements.txt
else
    .venv/bin/python -m ensurepip
    .venv/bin/python -m pip install -r requirements.txt
fi
.venv/bin/playwright install chromium

voice_args=()
if [[ -f recorded_voiceover.wav ]]; then
    voice_args=(--recorded)
else
    .venv/bin/python generate_voiceover.py
fi
.venv/bin/python record_scenes.py "$@"
.venv/bin/python render_ad.py "${voice_args[@]}" "$@"
