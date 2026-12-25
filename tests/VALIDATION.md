# SHUVI LoadKit v0.9.2 — Validation Report

Validation date: December 25, 2026

Release status: Public Beta

## Automated validation

| Test | Result |
|---|---|
| Windows x64 compilation | PASS |
| PresentMon integration | PASS |
| Frame statistics | PASS |
| Relative stutter detection | PASS |
| Sustained performance degradation detection | PASS |
| Performance level transition detection | PASS |
| GPU power correlation | PASS |
| Stable-power negative test | PASS |
| Synthetic-load negative test | PASS |
| GUI language and layout | PASS |
| Thermal protection policy | PASS |
| Anonymized field regression | PASS |
| Portable release integrity | PASS |

## Field regression

A real-world performance degradation event was captured approximately 74 seconds into a game recording.

The anonymized regression fixture preserves the relevant frame-time and GPU telemetry measurements.

Observed results:

- GPU power: 129.56 W to 47.03 W.
- GPU active time: 6.42 ms to 51.26 ms.
- GPU utilization: 98% to 100%.
- Performance degradation transition successfully detected.
- Stutter candidates after v0.9.2 threshold improvement: 330.
- Long gaps: 2.

The production C# field regression completed successfully on Windows.

The physical cause of the original degradation remains unconfirmed.

## Windows live recording

Test hardware:

- Intel Core i9-12900K
- NVIDIA GeForce RTX 3070
- 32 GB DDR5 memory

| Metric | Recording 1 | Recording 2 |
|---|---:|---:|
| Duration | 600 seconds | 600 seconds |
| Average present FPS | 18.26 | 84.43 |
| P99 frame interval | 328.03 ms | 25.61 ms |
| Stutter candidates | 2,171 | 152 |
| GPU power-drop candidates | 0 | 0 |

Both recordings completed successfully.

The first recording demonstrated significant memory pressure. The recordings were not conducted as a controlled comparative benchmark.

## Public release verification

- [x] Final Windows build completed
- [x] Automated self-tests passed
- [x] Anonymized field regression passed
- [x] SHA256 checksum generated
- [x] Release package independently inspected
- [x] Required third-party license notices included
- [x] Raw session logs excluded
- [x] GitHub noreply commit identity used
- [x] Public source repository published
- [x] Public Beta release published

## Known limitations

Scene transitions and window switching may temporarily distort local frame-time baselines, causing excessive stutter or drop candidates.

Zero GPU power-drop candidates in the two owner-PC recordings does not establish a universal zero-false-positive rate.

Additional CPU, GPU, operating system and hardware configuration compatibility remains subject to community beta testing.

## Conclusion

SHUVI LoadKit v0.9.2 successfully completed its initial automated regression testing, Windows build validation and real-world recording trials.

The project is suitable for public beta evaluation. It is not a hardware certification or guaranteed fault-identification tool.

© 2026 SHUVI Creative Studio.
