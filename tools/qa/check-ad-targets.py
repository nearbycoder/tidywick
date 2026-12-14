#!/usr/bin/env python3
"""Check the built players for the iOS-only ad bridge and its SDKs."""
import gzip
from pathlib import Path
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[2]
BUILDS = ROOT / 'Builds'
MARKERS = (b'TidywickRequest', b'TidywickBasketAdUnit', b'GADRewardedAd', b'GoogleMobileAds',
           b'ca-app-pub-', b'com/google/android/gms/ads/', b'com/google/android/ump/')


def check(label, data):
    for marker in MARKERS:
        if marker in data:
            raise ValueError(f'{label} contains {marker.decode()}')


for platform in ('macOS', 'Linux', 'Windows'):
    data_dir = 'Tidywick.app/Contents/Resources/Data' if platform == 'macOS' else 'Tidywick_Data'
    assembly = BUILDS / platform / data_dir / 'Managed/Assembly-CSharp.dll'
    check(platform, assembly.read_bytes())
    print(platform, 'game assembly passed')

for suffix in ['apk', 'aab']:
    with ZipFile(BUILDS / f'Android/Tidywick.{suffix}') as package:
        names = package.namelist()
        for required in ('classes.dex', 'global-metadata.dat', 'libil2cpp.so'):
            if not any(name.endswith(required) for name in names):
                raise ValueError(f'Missing {required} from {suffix}')
        for name in names:
            check(name, name.encode())
            if name.endswith(('.dex', '.so', '.xml', 'global-metadata.dat')):
                check(name, package.read(name))
    print('Android', suffix, 'passed')

web = ROOT / 'site/play'
for path in [web / 'play.js', web / 'Build/Tidywick.loader.js']:
    check(path.name, path.read_bytes())
for asset in ('framework.js', 'wasm', 'data'):
    with gzip.open(web / f'Build/Tidywick.{asset}.unityweb') as file:
        check(asset, file.read())
print('Web loader, framework, module and data passed')
