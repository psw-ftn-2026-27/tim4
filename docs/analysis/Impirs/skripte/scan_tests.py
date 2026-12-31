"""Statička analiza test metoda (xUnit + FluentAssertions) u modulima.

Za svaki [Fact]/[Theory] izdvaja telo metode i beleži signale koji ukazuju na
slabe ili krhke provere. Ne razume C# u potpunosti; brojevi su orijentacioni.
Upotreba: python3 scan_tests.py <backend/Modules> [Modul ...]
"""
import re
import sys
from pathlib import Path
from collections import Counter, defaultdict

ATTR = re.compile(r'\[(Fact|Theory)\b')
NAME = re.compile(r'public\s+(?:async\s+Task|void)\s+(\w+)\s*\(')


def methods(text):
    for m in ATTR.finditer(text):
        nm = NAME.search(text, m.end())
        if not nm:
            continue
        start = text.index('{', nm.end())
        depth, i = 0, start
        while True:
            c = text[i]
            if c == '{':
                depth += 1
            elif c == '}':
                depth -= 1
                if depth == 0:
                    break
            i += 1
        yield nm.group(1), text[start:i + 1]


def signals(kind, body):
    s = set()
    asserts = len(re.findall(r'\.Should\(\)', body))
    if asserts == 0:
        s.add('bez_provere')
    if 'WithMessage' in body:
        s.add('provera_poruke')
    if kind == 'Integration':
        status = len(re.findall(r'StatusCode\.Should\(\)', body))
        reads_body = bool(re.search(r'ReadFromJsonAsync|ReadAsStringAsync|Content\.Read', body))
        reads_db = bool(re.search(r'CreateContext<', body))
        if status and asserts == status and not reads_db:
            s.add('samo_status')
        is_command = bool(re.search(r'Post|Put|Patch|Delete', body))
        if is_command and not reads_db:
            s.add('komanda_bez_provere_baze')
        if re.search(r'HaveCount\(\d+\)|Count\(\)\.Should\(\)\.Be\(\d+\)', body):
            s.add('apsolutan_broj_redova')
    if re.search(r'BeOfType<|NotBeNull\(\)', body) and asserts <= 1:
        s.add('trivijalna_provera')
    if re.search(r'\b(Mock<|Substitute\.For|\.Verify\()', body):
        s.add('mock')
    if re.search(r'Thread\.Sleep|Task\.Delay', body):
        s.add('cekanje')
    return s, asserts


def main():
    root = Path(sys.argv[1])
    modules = sys.argv[2:]
    for module in modules:
        tests = root / module / f'{module}.Tests'
        per_kind = Counter()
        flags = defaultdict(list)
        assert_total = Counter()
        for f in sorted(tests.rglob('*Tests.cs')):
            kind = 'Unit' if '/Unit/' in str(f) else 'Integration' if '/Integration/' in str(f) else 'Other'
            for name, body in methods(f.read_text()):
                per_kind[kind] += 1
                s, a = signals(kind, body)
                assert_total[kind] += a
                for x in s:
                    flags[x].append(f'{f.relative_to(tests)}::{name}')
        print(f'=== {module}: ' + ', '.join(f'{k}={v} (prosek provera {assert_total[k]/v:.1f})' for k, v in per_kind.items()))
        for k in sorted(flags):
            print(f'  {k}: {len(flags[k])}')
            for x in flags[k][:6]:
                print(f'      {x}')


if __name__ == '__main__':
    main()
