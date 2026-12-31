# Pokreće analizu: ubacuje jednu po jednu grešku iz mutacije.py, pokreće sve testove Payment modula,
# beleži koji testovi su pali i vraća fajl. Rezultat je rezultati.jsonl, jedan red po grešci.
#
# Pokretanje iz korena repozitorijuma:  python3 docs/analysis/Kovacevic-M58/pokreni.py [OZNAKA ...]
# Bez oznaka pokreće sve greške. Traje oko pola sata.
#
# Vraćenom fajlu se postavlja novo vreme izmene. Bez toga .NET ne prevodi ponovo projekat čiji je
# fajl vraćen, pa greška ostaje u prevedenom kodu i kvari rezultate sledećih grešaka.
import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from mutacije import M  # noqa: E402

ROOT = HERE.parents[2] / 'backend' / 'Modules' / 'Payment'
OUT = HERE / 'rezultati.jsonl'


def main():
    only = set(sys.argv[1:])
    for mid, _, f, old, _, _ in M:
        count = (ROOT / f).read_text().count(old)
        assert count == 1, (mid, count)
    for _, _, f, _, _, _ in M:
        os.utime(ROOT / f, None)

    OUT.write_text('')
    for mid, group, f, old, new, desc in M:
        if only and mid not in only:
            continue
        path = ROOT / f
        backup = path.with_name(path.name + '.mutbak')
        shutil.copy2(path, backup)
        try:
            path.write_text(path.read_text().replace(old, new, 1))
            run = subprocess.run(['dotnet', 'test', str(ROOT / 'Payment.Tests'), '--nologo'],
                                 capture_output=True, text=True, timeout=900)
            output = run.stdout + run.stderr
            failed = sorted(set(re.findall(r'^\s+Failed (\S+)', output, re.M)))
            build_error = 'error CS' in output
            summary = re.findall(r'(Passed!|Failed!)\s+- Failed:\s+(\d+), Passed:\s+(\d+)', output)
            result = {'id': mid, 'group': group, 'file': f, 'desc': desc,
                      'killed': bool(failed) or build_error, 'build_error': build_error,
                      'failed': failed, 'summary': summary}
        finally:
            shutil.move(backup, path)
            os.utime(path, None)
        with OUT.open('a') as out:
            out.write(json.dumps(result, ensure_ascii=False) + '\n')
        print(mid, 'UHVAĆENA' if result['killed'] else 'PREŽIVELA', len(result['failed']), flush=True)


if __name__ == '__main__':
    main()
