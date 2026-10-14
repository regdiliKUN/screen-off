"""
Package the project into a distributable zip under dist/.

The archive contains only the files a user needs to run the tool plus the
documentation - never .git, caches, or editor folders.

Usage:
    python package_release.py                 # version from VERSION file
    python package_release.py --version 1.0.1
    python package_release.py --out D:\\tmp
"""
import argparse
import datetime
import os
import sys
import zipfile

BASE = os.path.dirname(os.path.abspath(__file__))

# Directories that must never end up in the archive.
EXCLUDE_DIRS = {'.git', '.github', '.idea', '.vscode', '__pycache__',
                'dist', 'build', '.pytest_cache', '.workbuddy-ai', 'node_modules'}

# Junk files that must never end up in the archive.
EXCLUDE_FILES = {'.DS_Store', 'Thumbs.db', 'desktop.ini', 'verify.log',
                 'install.log'}

# Everything is shipped; this list only controls the order for readability.
PREFERRED_ORDER = ['README.md', 'LICENSE', 'ScreenOff.ps1', 'ScreenOff.vbs',
                   'ScreenOff-Lock.vbs', '一键息屏.bat',
                   '创建桌面快捷方式.vbs', 'ScreenOff.ico',
                   'ScreenOff-preview.png', 'build_launcher.py',
                   'gen_icon.py', 'test_screenoff.py']


def read_version(default='1.0.0') -> str:
    path = os.path.join(BASE, 'VERSION')
    if os.path.isfile(path):
        with open(path, encoding='utf-8') as f:
            return f.read().strip() or default
    return default


def collect(root):
    """Yield (absolute_path, relative_path) for every file to ship."""
    found = []
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = [d for d in dirnames
                       if d not in EXCLUDE_DIRS and not d.startswith('.')]
        for name in filenames:
            if name in EXCLUDE_FILES or name.startswith('.'):
                continue
            abs_path = os.path.join(dirpath, name)
            rel_path = os.path.relpath(abs_path, root)
            found.append((abs_path, rel_path))

    def sort_key(item):
        rel = item[1].replace('\\', '/')
        try:
            rank = PREFERRED_ORDER.index(rel)
        except ValueError:
            rank = len(PREFERRED_ORDER)
        return (rank, rel)

    found.sort(key=sort_key)
    return found


def main(argv=None):
    ap = argparse.ArgumentParser(description='Build a release zip.')
    ap.add_argument('--version', default=read_version(),
                    help='version string used in the archive name')
    ap.add_argument('--out', default=os.path.join(BASE, 'dist'),
                    help='output directory (default: ./dist)')
    args = ap.parse_args(argv)

    files = collect(BASE)
    if not files:
        print('ERROR: nothing to package.')
        return 1

    os.makedirs(args.out, exist_ok=True)
    name = 'screen-off-v%s.zip' % args.version
    out_path = os.path.join(args.out, name)

    total = 0
    with zipfile.ZipFile(out_path, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for abs_path, rel_path in files:
            # Forward slashes keep the archive portable across platforms.
            arcname = rel_path.replace(os.sep, '/')
            z.write(abs_path, arcname)
            total += os.path.getsize(abs_path)

    print('Packaged %d files  (%s raw)' % (len(files), human(total)))
    print('Archive : %s' % out_path)
    print('Size    : %s' % human(os.path.getsize(out_path)))
    print('Built   : %s' % datetime.datetime.now().strftime('%Y-%m-%d %H:%M:%S'))

    print('\nContents:')
    for _, rel in files:
        print('  ' + rel.replace(os.sep, '/'))
    return 0


def human(n: int) -> str:
    for unit in ('B', 'KB', 'MB', 'GB'):
        if n < 1024 or unit == 'GB':
            return '%.1f %s' % (n, unit) if unit != 'B' else '%d B' % n
        n /= 1024.0


if __name__ == '__main__':
    sys.exit(main())
