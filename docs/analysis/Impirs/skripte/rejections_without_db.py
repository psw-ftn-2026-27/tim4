"""Integracioni testovi komandi koji očekuju odbijanje (400/404/409) a ne proveravaju da baza ostaje nepromenjena.
Odbijanja 401/403 se preskaču: middleware ih odbija pre servisa, pa je statusni kod dovoljan.
Upotreba: python3 rejections_without_db.py <backend/Modules> Modul ..."""
import re, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from scan_tests import methods
root = Path(sys.argv[1])
for module in sys.argv[2:]:
    hits = []
    total = 0
    for f in sorted((root / module / f'{module}.Tests' / 'Integration').rglob('*CommandTests.cs')):
        for name, body in methods(f.read_text()):
            m = re.search(r'StatusCode\.Should\(\)\.Be\(HttpStatusCode\.(\w+)\)', body)
            if not m or m.group(1) in ('OK', 'NoContent', 'Created', 'Unauthorized', 'Forbidden'):
                continue
            total += 1
            if 'CreateContext<' not in body:
                hits.append(f'{f.name}::{name} [{m.group(1)}]')
    print(f'=== {module}: {len(hits)} od {total} odbijanja bez provere baze')
    for h in hits: print('   ', h)
