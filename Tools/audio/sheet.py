import os, zlib, struct, numpy as np
here = os.path.dirname(os.path.abspath(__file__)); S = os.path.join(here, "spec")
def read(p):
    b = open(p, "rb").read(); w, h = struct.unpack(">II", b[16:24]); i = b.index(b"IDAT"); n = struct.unpack(">I", b[i-4:i])[0]
    a = np.frombuffer(zlib.decompress(b[i+4:i+4+n]), np.uint8).reshape(h, 1 + 3*w)[:, 1:].reshape(h, w, 3)
    return a[::2][:, np.linspace(0, w-1, 320).astype(int)]
names = sorted(f for f in os.listdir(S) if f.endswith(".png"))
img = np.full((6*206, 6*326, 3), 255, np.uint8)
for k, f in enumerate(names[:36]):
    y, x = k//6*206, k%6*326; img[y:y+200, x:x+320] = read(os.path.join(S, f))
h, w, _ = img.shape
c = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
open(os.path.join(here, "sheet.png"), "wb").write(b"\x89PNG\r\n\x1a\n" + c(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
    + c(b"IDAT", zlib.compress(b"".join(b"\0" + r.tobytes() for r in img))) + c(b"IEND", b""))
for i in range(0, len(names), 6): print([n[:-4] for n in names[i:i+6]])
