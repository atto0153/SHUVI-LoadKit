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
- Reported GPU clock remained near 2.7 GHz.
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

Three 600-second game recordings were completed using SHUVI LoadKit v0.9.2.

| Metric | Recording 1 | Recording 2 | Recording 3 |
|---|---:|---:|---:|
| Duration | 600 s | 600 s | 600 s |
| Average present FPS | 18.26 | 59.31 | 84.43 |
| P99 frame interval | 328.03 ms | 31.86 ms | 25.61 ms |
| Minimum available RAM | 769 MiB | 4,996 MiB | 5,407 MiB |
| Stutter candidates | 2,171 | 34 | 152 |
| GPU power-drop candidates | 0 | 0 | 0 |

### Recording 1 — Memory pressure

Significant memory pressure and paging activity were observed during gameplay.

### Recording 2 — After memory cleanup

Background memory usage was reduced before another web-swinging-focused gameplay recording.

Compared with Recording 1:

- Average present FPS increased approximately 3.25 times.
- P99 frame interval decreased by approximately 90%.
- Stutter candidates decreased by approximately 98%.

The recordings were not a fully controlled benchmark. The comparison does not independently establish the exact contribution of each hardware or software factor.

### Recording 3 — Scene transition validation

The third recording included combat, window switching, map navigation, cutscenes and different gameplay sequences.

Zero GPU power-drop candidates were detected.

Certain scene transitions temporarily produced excessive stutter candidates while the frame-time baseline adapted.

This remains a known limitation of v0.9.2.

## Public release verification

- [x] Final Windows build completed
- [x] Automated self-tests passed
- [x] Anonymized field regression passed
- [x] Three 600-second real-world recordings completed
- [x] SHA256 checksum generated
- [x] Release package independently inspected
- [x] Required third-party license notices included
- [x] Raw session logs excluded
- [x] GitHub noreply commit identity used
- [x] Public source repository published
- [x] Public Beta release published

## Known limitations

Scene transitions and window switching may temporarily distort local frame-time baselines, causing excessive stutter or drop candidates.

Zero GPU power-drop candidates in the three owner-PC recordings does not establish a universal zero-false-positive rate. Prolonged background-idle power transitions require additional validation.

Additional CPU, GPU, operating system and hardware configuration compatibility remains subject to community beta testing.

## Conclusion

SHUVI LoadKit v0.9.2 successfully completed its initial automated regression testing, Windows build validation and three real-world recording trials.

The project is suitable for public beta evaluation. It is not a hardware certification or guaranteed fault-identification tool.

© 2026 SHUVI Creative Studio.
