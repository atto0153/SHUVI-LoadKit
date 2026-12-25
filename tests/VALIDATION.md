# v0.9.2 validation status

## Completed in the development environment

- Independent Python fixture replay: PASS.
- Detected 73.99 s slower-level transition (relative to first frame), matching the approximately 74 s field incident.
- Median power 129.56 W → 47.025 W, GPU-active 6.41845 ms → 51.26335 ms, GPU utilization 98% → 100%. Threshold checks and stable-power negative case passed in the independent replay.
- Independent comparison of old and new stutter rules: 1,342 → 330 candidates; 2 long gaps unchanged. Exact counts are locked in the production C# field regression; the development environment has not executed that C# test.
- Slow-level threshold, exact threshold boundary, high-FPS relative spike and warm-up fallback checks: PASS (Python).
- Fixture schema/placeholder identity checks, source lexical delimiter check, Git ignore/attribute smoke tests and CRLF archive checks: PASS.

The independent Python check (`python tests/check_fixture.py`) mirrors the detection rules, but it is not execution of the C# implementation.

## Completed on Windows — 2026-12-25

Hardware: Intel Core i9-12900K, NVIDIA GeForce RTX 3070, 32 GiB RAM. Two v0.9.2 portable, passive game captures (600 s configured each; both completed). NVIDIA telemetry was enabled. The following is an aggregate summary of private original logs, not a redistribution of those logs.

| Metric | Capture 1 (memory pressure) | Capture 2 (more available RAM) |
|---|---:|---:|
| Valid present intervals | 10,954 | 50,308 |
| Average present FPS | 18.26 | 84.43 |
| P99 present interval (ms) | 328.03 | 25.61 |
| Minimum available RAM (MiB) | 768.97 | 5,407.32 |
| Stutter candidates | 2,171 | 152 |
| Sustained drop candidates | 45 | 6 |
| Eligible GPU power transitions | 5 | 2 |
| GPU power-drop candidates | 0 | 0 |
| Clock-event reason samples populated | 263/263 | 263/263 |

Both runs used the `clocks_event_reasons.active` query alias and successfully generated reports. The first run is not a healthy baseline: significant memory pressure was observed. Game scenes and activity differed, so this comparison is not a controlled RAM A/B benchmark. Zero power candidates in these two recordings is not proof that every genuine idle power transition will be rejected.

### Known limitations from the live review

- A scene change around 353.6 s in capture 2 produced approximately 60 stutter candidates while its baseline adapted; a stable slower scene is not necessarily repeated stuttering.
- Window/scene changes may produce sustained-drop candidates while the baseline adapts. Two examples occurred around 424 s and 440 s. These are not proven hardware faults.
- The review did not establish a prolonged background-idle power-drop negative case. More hardware and scenario coverage is deferred to community beta testing.

## Required before publishing the icon/branding-only binary

1. Use a fresh Windows build folder and run `BuildUSB.cmd`. Verify both normal self-test and production field regression report PASS.
2. Check the new EXE and window/taskbar icon, no new drivers in portable mode, and a brief runtime smoke test.
3. Package an untouched successful FieldKit with required notices and hashes following [RELEASE.md](../RELEASE.md). Do not include any raw logs.

The development environment has no C# compiler, Windows ETW or NVIDIA hardware. The two completed Windows captures above are from the owner PC on the preceding v0.9.2 build; the final branding/notice revision has not yet been built or run on Windows here.
