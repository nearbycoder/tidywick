#!/usr/bin/env python3
"""Run the isolated Unity journey on disposable Apple simulators and exact-size canvases."""
import argparse
import csv
import json
import plistlib
import re
import shutil
import subprocess
import tempfile
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / '.work/store-sim-data'
APP = DATA / 'Build/Products/Release-iphonesimulator/Tidywick.app'
BUNDLE = 'com.nearbycoder.tidywick.qa'
# Pixel width, height and safe-area insets in left, bottom, right, top order.
# These are render targets. They do not impersonate an OS, device or physical hinge.
CANVASES = {
    'DuoOpen': (2007, 2853, 0, 102, 0, 246),
    'DuoTablet': (2007, 2853, 0, 102, 0, 0),
    'DuoLeft': (2853, 2007, 252, 102, 0, 0),
    'DuoSpread': (2853, 2007, 0, 102, 252, 0),
    'DuoSmall': (2034, 1398, 0, 102, 0, 246),
    'DuoSplit': (1320, 2007, 0, 102, 252, 0),
    'MiniTrue': (1080, 2340, 0, 102, 0, 150),
    'FivePlus': (1242, 2208, 0, 0, 0, 0),
    'Four': (640, 1136, 0, 0, 0, 0),
    'Three': (640, 960, 0, 0, 0, 0),
    'Small': (320, 480, 0, 0, 0, 0),
    'Pad105': (1668, 2224, 0, 0, 0, 0),
    'TabletOld': (1536, 2048, 0, 0, 0, 0),
    'TabletSD': (768, 1024, 0, 0, 0, 0),
}
DEFAULTS = ['iPhone-16-Pro', 'iPad-Pro-11-inch-M4-8GB', 'DuoOpen']


def sim(*args, check=True):
    return subprocess.run(['xcrun', 'simctl', *args], stdout=subprocess.PIPE,
                          text=True, timeout=240, check=check).stdout.strip()


def installed():
    models = {}
    runtimes = json.loads(sim('list', '-j', 'runtimes'))['runtimes']
    for runtime in sorted(runtimes, key=lambda r: tuple(map(int, r['version'].split('.')))):
        if not runtime['isAvailable'] or '.iOS-' not in runtime['identifier']:
            continue
        for device in runtime['supportedDeviceTypes']:
            model = device['identifier'].split('.')[-1]
            if model.startswith(('iPhone-', 'iPad-')):
                models[model] = (device['identifier'], runtime['identifier'])
    return models


def build():
    subprocess.run(['./tools/build.sh', 'verify-simulator'], cwd=ROOT, check=True)
    subprocess.run(['xcodebuild', '-project', '.work/players/Simulator/Unity-iPhone.xcodeproj',
                    '-scheme', 'Unity-iPhone', '-configuration', 'Release', '-jobs', '7',
                    '-destination', 'generic/platform=iOS Simulator', '-sdk', 'iphonesimulator',
                    '-derivedDataPath', DATA, 'ARCHS=arm64', 'ONLY_ACTIVE_ARCH=YES',
                    'CODE_SIGNING_ALLOWED=NO'], cwd=ROOT, check=True)


def capture(uid, folder, name):
    folder.mkdir()
    docs = Path(sim('get_app_container', uid, BUNDLE, 'data')) / 'Documents'
    viewport = CANVASES.get(name)
    if viewport:
        (docs / 'viewport.txt').write_text(' '.join(map(str, viewport)))
    sim('launch', uid, BUNDLE)
    deadline = time.monotonic() + 150
    while not any((docs / f).is_file() for f in ('done.txt', 'fail.txt')):
        if time.monotonic() >= deadline:
            raise TimeoutError(f'{name} did not finish')
        time.sleep(.4)
    sim('terminate', uid, BUNDLE, check=False)
    for file in ['frames', 'geometry.txt', 'viewport.txt', 'done.txt', 'fail.txt']:
        if (docs / file).exists():
            shutil.move(str(docs / file), folder / file)
    if (folder / 'fail.txt').exists():
        raise RuntimeError((folder / 'fail.txt').read_text()[:800])
    result = (folder / 'done.txt').read_text().strip()
    match = re.fullmatch(r'(\d+x\d+) safe (.+) source (simulator|canvas) (\d+) frames', result)
    if not match:
        raise ValueError(result)
    size, safe, source, count = match.groups()
    frames = folder / 'frames'
    required = ['hall', 'inspect', 'privacy', 'offer', 'seven', 'rotate', 'finale', 'music']
    if size == '1398x2034':
        required += ['unfold', 'fold']
    if source != ('canvas' if viewport else 'simulator') or (viewport and size != '%dx%d' % viewport[:2]):
        raise ValueError(result)
    if int(count) != len(list(frames.glob('*.jpg'))) or int(count) < 28:
        raise ValueError(f'{name} incomplete frames')
    if not all((frames / (key + '.jpg')).stat().st_size > 4096 for key in required):
        raise ValueError(f'{name} incomplete images')
    print(f'{name} {result}', flush=True)
    return [name, source, size, safe, count]


def run_device(model, runtime, cases, output):
    device, os_id = runtime
    uid = sim('create', 'Tidywick QA ' + model, device, os_id)
    try:
        sim('bootstatus', uid, '-b')
        sim('install', uid, APP)
        return [capture(uid, output / case, case) + [model, os_id] for case in cases]
    finally:
        # Only this invocation's newly created, disposable device is touched.
        sim('shutdown', uid, check=False)
        sim('delete', uid)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--all', action='store_true', help='all installed models and additional layouts')
    parser.add_argument('--reuse', action='store_true', help='reuse the last QA build')
    parser.add_argument('cases', nargs='*', help='device type names or keys from CANVASES')
    args = parser.parse_args()
    models = installed()
    if not models or (args.all and args.cases):
        parser.error('Install iOS Simulator runtimes and select either --all or named cases.')
    cases = list(models) + list(CANVASES) if args.all else (args.cases or DEFAULTS)
    plan = {}
    host = DEFAULTS[0] if DEFAULTS[0] in models else next(iter(models))
    for case in dict.fromkeys(cases):
        model = host if case in CANVASES else case
        if model not in models:
            parser.error(f'No installed iOS runtime for {model}')
        plan.setdefault(model, []).append(case)
    if not args.reuse:
        build()
    with (APP / 'Info.plist').open('rb') as f:
        info = plistlib.load(f)
    if info['CFBundleIdentifier'] != BUNDLE or info['DTPlatformName'] != 'iphonesimulator':
        parser.error('Expected the isolated Simulator build. Run again without --reuse.')
    base = ROOT / 'Builds/QA/Apple'
    base.mkdir(exist_ok=True, parents=True)
    output = Path(tempfile.mkdtemp(prefix='build-' + info['CFBundleVersion'] + '-', dir=base))
    print(output, flush=True)
    failures = []
    with (output / 'display-checks.csv').open('w', newline='') as report:
        write = csv.writer(report)
        write.writerow(['Case', 'Source', 'Pixels', 'Safe area', 'Frames', 'Host model', 'Runtime'])
        # One new device at a time keeps first-boot services from competing for the Mac.
        for model, group in plan.items():
            try:
                write.writerows(run_device(model, models[model], group, output))
                report.flush()
            except Exception as exc:
                failures.append(model)
                print(f'{model} failed: {exc}', flush=True)
    if failures:
        raise SystemExit('Failed devices: ' + ', '.join(failures))
    print(f'Passed {len(set(cases))} layouts. Report in {output}')


if __name__ == '__main__':
    main()
