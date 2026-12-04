#!/usr/bin/env python3
"""Create simple, valid PNG tile assets for the MSIX Store package."""
import struct
import zlib
from pathlib import Path

def png(path, size):
    rows = []
    for y in range(size):
        row = bytearray([0])
        for x in range(size):
            nx = (x / size - 0.5) * 2
            ny = (y / size - 0.5) * 2
            shield = abs(nx) < 0.62 and -0.62 < ny < 0.34 + 0.6 * abs(nx)
            check = (0.02 < nx < 0.45 and abs(ny - (0.08 - 0.42 * nx)) < 0.055) or (-0.42 < nx <= 0.02 and abs(ny - (-0.18 - 0.55 * nx)) < 0.055)
            row.extend((255, 255, 255, 255) if shield and check else (22, 105, 184, 255))
        rows.append(bytes(row))
    def chunk(kind, data):
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xffffffff)
    data = b"\x89PNG\r\n\x1a\n"
    data += chunk(b"IHDR", struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0))
    data += chunk(b"IDAT", zlib.compress(b"".join(rows), 9))
    data += chunk(b"IEND", b"")
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_bytes(data)

out = Path("store-assets")
png(out / "StoreLogo.png", 50)
png(out / "Square44x44Logo.png", 44)
png(out / "Square150x150Logo.png", 150)
