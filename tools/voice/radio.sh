#!/bin/bash
# radio.sh in.wav out.wav : make a clean TTS line sound like a handheld railroad radio.
set -e
in=$1; out=$2; t=$(mktemp -d)
sox "$in" -r 16000 -c 1 $t/v.wav highpass 350 highpass 350 lowpass 3200 lowpass 3200 \
  compand 0.005,0.15 -70,-70,-40,-14,-20,-8,0,-5 -2 overdrive 6 12 gain -n -4 pad 0.09 0.03
d=$(soxi -D $t/v.wav)
sox -n -r 16000 -c 1 $t/bed.wav synth $d whitenoise vol 0.045 highpass 500 lowpass 3400
sox -m $t/v.wav $t/bed.wav $t/mix.wav
sox -n -r 16000 -c 1 $t/key.wav synth 0.012 square 180 vol 0.5 fade 0 0.012 0.008
sox -n -r 16000 -c 1 $t/tail.wav synth 0.20 whitenoise vol 0.38 highpass 600 lowpass 3600 fade q 0.005 0.20 0.13
sox $t/key.wav $t/mix.wav $t/tail.wav -b 16 "$out" gain -n -1.5
rm -rf $t
