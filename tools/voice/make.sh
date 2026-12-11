#!/bin/bash
# Regenerate Brakeman/Voice/*.wav. Runs on a machine with Kokoro (kokoro-onnx) installed:
#   python venv with `pip install kokoro-onnx soundfile`, plus kokoro-v1.0.onnx and voices-v1.0.bin
#   from https://github.com/thewh1teagle/kokoro-onnx/releases, and sox.
# Usage: make.sh <kokoro dir> <voice> <out dir>     e.g. make.sh ~/opt/kokoro am_michael ../../Brakeman/Voice
# gen.py expects the model files in /home/jamesp/opt/kokoro; edit it for another location.
set -e
here=$(cd "$(dirname "$0")" && pwd); k=$1; voice=${2:-am_michael}; out=$3
raw=$(mktemp -d)
"$k/venv/bin/python" -I "$here/gen.py" "$voice" "$raw" "$here/lines.txt"
mkdir -p "$out"
for f in "$raw"/*.wav; do "$here/radio.sh" "$f" "$out/$(basename "$f")"; done
rm -rf "$raw"
