# Analysis scripts

Run the first three on a copy of the repository, never on the working tree.

- `mutate.py <backend-copy> <exploration|payment|games>`: plants bugs one at a time and runs the module's tests. Needs local PostgreSQL; writes `mut-<group>.jsonl` next to the copy.
- `cov.py <results-dir>`: merges Cobertura reports and leaves out test files.
- `smell.py`: run from the copy's root; looks for weak patterns in tests.
- `export.py <scratch-dir> <output-dir> <session-log>`: produced these documents.
