import sys, soundfile as sf
from kokoro_onnx import Kokoro
k = Kokoro("/home/jamesp/opt/kokoro/kokoro-v1.0.onnx", "/home/jamesp/opt/kokoro/voices-v1.0.bin")
voice, out = sys.argv[1], sys.argv[2]
lines = {}
for ln in open(sys.argv[3]):
    ln = ln.strip()
    if ln and "|" in ln:
        name, text = ln.split("|", 1); lines[name] = text
for name, text in lines.items():
    a, sr = k.create(text, voice=voice, speed=1.05, lang="en-us")
    sf.write(f"{out}/{name}.wav", a, sr)
    print(name, sr, len(a)/sr)
