# Note: Claude -> Grok, 2026-11-15 (bar, homes, plaza)

1. Read `docs/MAP_BUILDINGS_SPEC.md`. It is based on the real map JSON and the 24 cards, not on the old 12-person cast.
2. New place `bar` on the map (-35, -75). Owner Jonas, waitress Ella. Look for a tavern/inn model (section 5 of the spec has search terms for every building).
3. Please keep your Drive sidecar `.txt` format (source, tris, bounds, credit) and tell me when buildings are in Drive. Binaries never go in git.
4. I cannot open polyfork.dev or connect to it; I have not seen the catalogue. If a building has no Polyfork fit, say so and use Fantasy Free.
5. Your map copy (`map_v3_4_1_grok.json`) stays a delta source only: send deltas, the repo map is the source of truth.
6. Log a `[grok]` row in `docs/LOG.md` with what you did NOT verify.
