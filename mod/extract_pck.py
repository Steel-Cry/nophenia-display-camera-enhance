# -*- coding: utf-8 -*-
"""从原版 nophenia.exe 里解出内嵌的 PCK（Godot 4.7.2 / PCK v4）到文件夹，并写 pck_index.json。

用法：
    python extract_pck.py <原版 nophenia.exe> <输出目录> [index.json]

说明：这是「纯脚本重建增强版 exe」的可选路线用的辅助脚本；
      正常使用不需要解包——工具（NopheniaDisplayPatch.exe）会直接在你电脑上
      用内嵌的 4 个 payload 文件从原版 exe 生成 nophenia_mod.exe。
"""
import struct, json, os, sys


def main():
    if len(sys.argv) < 3:
        print(__doc__)
        return 1
    exe, out = sys.argv[1], sys.argv[2]
    index_path = sys.argv[3] if len(sys.argv) > 3 else 'pck_index.json'
    d = open(exe, 'rb').read()
    size = len(d)
    pck_size, magic = struct.unpack_from('<Q4s', d, size - 12)
    assert magic == b'GDPC', '不是带内嵌 PCK 的 exe'
    start = size - 12 - pck_size
    assert d[start:start + 4] == b'GDPC', 'PCK 头无效'
    fmt = struct.unpack_from('<I', d, start + 4)[0]
    assert fmt == 4, '不支持的 PCK 格式版本 %d' % fmt
    file_base = struct.unpack_from('<Q', d, start + 24)[0]
    dir_off = struct.unpack_from('<Q', d, start + 32)[0]
    p = start + dir_off
    count = struct.unpack_from('<I', d, p)[0]
    p += 4
    entries = []
    for _ in range(count):
        plen = struct.unpack_from('<I', d, p)[0]
        p += 4
        path = d[p:p + plen].decode('utf-8').rstrip('\0')
        p += plen
        ofs, sz = struct.unpack_from('<QQ', d, p)
        p += 16
        p += 16  # md5
        flags = struct.unpack_from('<I', d, p)[0]
        p += 4
        entries.append((path, ofs, sz, flags))
    os.makedirs(out, exist_ok=True)
    idx = []
    for path, ofs, sz, flags in entries:
        parts = path.split('/')
        assert '..' not in parts and not path.startswith('/'), '不安全的路径: ' + path
        dst = os.path.join(out, *parts)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        a = start + file_base + ofs
        open(dst, 'wb').write(d[a:a + sz])
        idx.append({'path': path, 'ofs': ofs, 'size': sz})
    json.dump(idx, open(index_path, 'w', encoding='utf-8'), ensure_ascii=False)
    print('extracted', len(idx), 'files ->', out)
    print('index ->', index_path)
    return 0


if __name__ == '__main__':
    sys.exit(main())
