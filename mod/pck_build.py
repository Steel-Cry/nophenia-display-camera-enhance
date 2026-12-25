# -*- coding: utf-8 -*-
"""Build a Godot 4.7 PCK (format 4) from an extracted directory, and assemble an embedded-PCK exe.

Usage:
  python pck_build.py --src DIR --out out.pck [--index pck_index.json] [--order index]
  python pck_build.py --assemble ORIGINAL_EXE out.pck OUTPUT_EXE
"""
import os, sys, struct, hashlib, argparse, json

PACK_HEADER_MAGIC = b'GDPC'
PACK_FORMAT_VERSION = 4
PACK_REL_FILEBASE = 2
ALIGN = 16


def _pad(n, a=ALIGN):
    r = n % a
    return (a - r) % a


def build(src_dir, out_pck, index_path=None):
    """Index order: original pck directory order for files still present, then new files."""
    order = []
    if index_path and os.path.exists(index_path):
        idx = json.load(open(index_path, encoding='utf-8'))
        for e in idx:
            p = e['path']
            if os.path.isfile(os.path.join(src_dir, *p.split('/'))):
                order.append(p)
    seen = set(order)
    # gather any new files not in index
    extra = []
    for dp, dn, fn in os.walk(src_dir):
        for f in fn:
            p = os.path.relpath(os.path.join(dp, f), src_dir).replace('\\', '/')
            if p not in seen:
                extra.append(p)
    extra.sort()
    order += extra

    tmp = out_pck + '.tmp'
    with open(tmp, 'wb') as f:
        # header placeholder
        f.write(PACK_HEADER_MAGIC)
        f.write(struct.pack('<IIIII', PACK_FORMAT_VERSION, 4, 7, 2, PACK_REL_FILEBASE))
        file_base_ofs = f.tell()
        f.write(struct.pack('<Q', 0))  # file base
        dir_base_ofs = f.tell()
        f.write(struct.pack('<Q', 0))  # dir offset
        f.write(b'\0' * 64)
        # align for first file
        f.write(b'\0' * _pad(f.tell(), ALIGN))
        file_base = f.tell()
        entries = []
        for p in order:
            full = os.path.join(src_dir, *p.split('/'))
            data = open(full, 'rb').read()
            ofs = f.tell() - file_base
            f.write(data)
            md5 = hashlib.md5(data).digest()
            entries.append((p, ofs, len(data), md5, 0))
            f.write(b'\0' * _pad(f.tell(), ALIGN))
        # directory
        f.write(b'\0' * _pad(f.tell(), ALIGN))
        dir_offset = f.tell()
        f.write(struct.pack('<I', len(entries)))
        for p, ofs, size, md5, flags in entries:
            pb = p.encode('utf-8')
            pad = (4 - len(pb) % 4) % 4
            f.write(struct.pack('<I', len(pb) + pad))
            f.write(pb)
            f.write(b'\0' * pad)
            f.write(struct.pack('<QQ', ofs, size))
            f.write(md5)
            f.write(struct.pack('<I', flags))
        # trailing padding to 16
        f.write(b'\0' * _pad(f.tell(), 16))
        pck_size = f.tell()
        # patch header
        f.seek(file_base_ofs)
        f.write(struct.pack('<Q', file_base))
        f.seek(dir_base_ofs)
        f.write(struct.pack('<Q', dir_offset))
    os.replace(tmp, out_pck)
    return dict(files=len(entries), file_base=file_base, dir_offset=dir_offset, pck_size=pck_size)


def assemble(original_exe, pck_path, out_exe):
    orig = open(original_exe, 'rb').read()
    size = len(orig)
    old_pck_size, magic = struct.unpack_from('<Q4s', orig, size - 12)
    assert magic == b'GDPC', 'no embedded pck footer in original exe'
    pck_start = size - 12 - old_pck_size
    assert orig[pck_start:pck_start + 4] == b'GDPC', 'bad pck start'
    prefix = orig[:pck_start]
    pck = open(pck_path, 'rb').read()
    with open(out_exe, 'wb') as f:
        f.write(prefix)
        f.write(pck)
        f.write(struct.pack('<Q', len(pck)))
        f.write(b'GDPC')
    return dict(prefix=len(prefix), pck=len(pck), total=len(prefix) + len(pck) + 12)


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest='cmd')
    b = sub.add_parser('build')
    b.add_argument('--src', required=True)
    b.add_argument('--out', required=True)
    b.add_argument('--index', default=None)
    a = sub.add_parser('assemble')
    a.add_argument('original_exe')
    a.add_argument('pck')
    a.add_argument('out_exe')
    ns = ap.parse_args()
    if ns.cmd == 'build':
        print(build(ns.src, ns.out, ns.index))
    elif ns.cmd == 'assemble':
        print(assemble(ns.original_exe, ns.pck, ns.out_exe))
    else:
        ap.print_help()
