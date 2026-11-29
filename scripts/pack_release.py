"""Builds the release tarball of the Poetix SDK, for Package Manager > + > Add package from tarball.

    python scripts/pack_release.py

Writes Releases/com.poetix.sdk-<version>.tgz (the version comes from Poetix/package.json). Like `npm pack`, every
file of the package goes under "package/"; Tests~ and build output are left out.
"""
import json
import os
import sys
import tarfile

repo = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
src = os.path.join(repo, 'Poetix')
version = json.load(open(os.path.join(src, 'package.json'), encoding='utf-8'))['version']
os.makedirs(os.path.join(repo, 'Releases'), exist_ok=True)
out = os.path.join(repo, 'Releases', f'com.poetix.sdk-{version}.tgz')
SKIP_DIRS = {'Tests~', 'bin', 'obj', '.artifacts'}

count = 0
with tarfile.open(out, 'w:gz', format=tarfile.GNU_FORMAT) as tar:
    for root, dirs, files in os.walk(src):
        dirs[:] = sorted(d for d in dirs if d not in SKIP_DIRS)
        for name in sorted(files):
            full = os.path.join(root, name)
            rel = os.path.relpath(full, src).replace(os.sep, '/')
            info = tar.gettarinfo(full, 'package/' + rel)
            info.uid = info.gid = 0
            info.uname = info.gname = ''
            info.mode = 0o644
            with open(full, 'rb') as f:
                tar.addfile(info, f)
            count += 1
print(f'{out} ({count} files)')
