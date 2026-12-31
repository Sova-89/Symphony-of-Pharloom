#!/usr/bin/env python3
"""Собирает файл symphony_icons из папки icons_export (её пишет мод по Ctrl+Shift+E в окне снаряжения).

    python3 pack_icons.py <папка icons_export> <куда записать symphony_icons>

Формат: строка "SYMI1", число картинок (int32), на каждую: длина ключа (int32), ключ в UTF-8, длина PNG (int32);
после списка сами PNG подряд, в том же порядке. Числа little-endian. Читает его LoadoutPack.cs.
"""
import os
import struct
import sys


def main(src, dst):
    index = os.path.join(src, "index.txt")
    items = []
    with open(index, encoding="utf-8") as f:
        for line in f:
            line = line.rstrip("\r\n")
            if not line:
                continue
            name, key = line.split("\t", 1)
            with open(os.path.join(src, name), "rb") as png:
                data = png.read()
            if data[:8] != b"\x89PNG\r\n\x1a\n":
                raise SystemExit("not a PNG: " + name)
            items.append((key, data))
    keys = [k for k, _ in items]
    if len(set(keys)) != len(keys):
        raise SystemExit("the index has the same key twice")
    out = bytearray(b"SYMI1")
    out += struct.pack("<i", len(items))
    for key, data in items:
        kb = key.encode("utf-8")
        out += struct.pack("<i", len(kb)) + kb + struct.pack("<i", len(data))
    for _, data in items:
        out += data
    with open(dst, "wb") as f:
        f.write(out)
    print("%d pictures, %d bytes -> %s" % (len(items), len(out), dst))


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2])
