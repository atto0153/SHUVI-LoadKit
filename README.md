# SHUVI LoadKit v0.9.2 — Public Beta

Portable Windows hardware diagnostics and integrated stress testing toolkit.

Windows PC 현장 진단 및 개별·통합 부하 시험 도구입니다.

## Why SHUVI LoadKit?

**Similar symptoms do not always have the same cause.**

SHUVI LoadKit was developed to investigate real-world gaming performance problems by correlating frame-time irregularities with hardware telemetry.

Rather than relying solely on average FPS or hardware utilization, it records diagnostic evidence and generates structured incident reports.

## Real-world diagnostic cases / 실제 진단 사례

### Case 1 — Sustained GPU rendering degradation

A Windows gaming PC equipped with an Intel Core i5-14600KF and NVIDIA GeForce RTX 4060 Ti experienced intermittent performance degradation across multiple games.

The following conditions were observed after approximately 74 seconds:

| Metric | Before | After |
|---|---:|---:|
| GPU power consumption | 129.56 W | 47.03 W |
| GPU active time | 6.42 ms | 51.26 ms |
| GPU utilization | 98% | 100% |

- GPU active time increased approximately eightfold.
- GPU power consumption decreased by approximately 64%.
- Reported GPU clock remained near 2.7 GHz.
- The degradation persisted after a clean graphics driver installation.
- No thermal throttling indicators or new WHEA errors were observed.

**Result:** Sustained GPU rendering degradation accompanied by a significant power reduction was detected. The underlying physical cause was not confirmed.

An anonymized version of this recording is included in the automated regression tests.

### Case 2 — Memory pressure and gaming performance

A separate Windows PC equipped with an Intel Core i9-12900K, NVIDIA GeForce RTX 3070, and 32 GB of DDR5 memory was tested before and after reducing background memory usage.

Both recordings lasted 600 seconds and were primarily focused on web-swinging gameplay.

| Metric | Before cleanup | After cleanup |
|---|---:|---:|
| Average present FPS | 18.26 | 59.31 |
| P99 frame interval | 328.03 ms | 31.86 ms |
| Minimum available RAM | 769 MiB | 4,996 MiB |
| Stutter candidates | 2,171 | 34 |
| GPU power-drop candidates | 0 | 0 |

Observed improvements:

- Average present FPS increased approximately 3.25 times.
- P99 frame interval decreased by approximately 90%.
- Stutter candidates decreased by approximately 98%.

Significant memory pressure and paging activity were observed during the first recording.

**Result:** System memory pressure was identified as an important contributor to performance degradation. Although the recordings were more comparable than the mixed-scene trial, they were not a fully controlled memory benchmark.

### Additional validation — Scene transitions

A third 600-second recording included combat, window switching, map navigation, cutscenes and different gameplay sequences.

| Metric | Result |
|---|---:|
| Average present FPS | 84.43 |
| P99 frame interval | 25.61 ms |
| Stutter candidates | 152 |
| GPU power-drop candidates | 0 |

This recording demonstrated the ability to capture normal gameplay transitions while also revealing a known limitation: certain scene transitions can temporarily overcount stutter candidates.

All three owner-PC recordings completed without generating GPU power-drop candidates.

## Features / 주요 기능

- CPU stress testing
- RAM allocation and verification
- GPU rendering stress testing
- VRAM readback verification
- Disk performance testing
- Integrated and independent stress workloads
- Game frame-time recording
- Stutter and sustained performance degradation detection
- NVIDIA GPU power, clock and utilization telemetry
- GPU clock-event reason recording
- Per-core CPU utilization and performance monitoring
- Memory pressure and paging telemetry
- Windows hardware error monitoring (WHEA)
- Korean and English diagnostic reports
- USB-portable, installation-free operation
- Configurable thermal protection with supported sensors

## Download / 다운로드

[Download SHUVI LoadKit v0.9.2](https://github.com/atto0153/SHUVI-LoadKit/releases/tag/v0.9.2)

### Quick start

1. Download the FieldKit ZIP from GitHub Releases.
2. Verify its published SHA256 checksum.
3. Extract the entire folder.
4. Run `SHUVI_LoadKit.exe`.

The default portable mode requires no additional driver installation or build tools on the target PC.

The executable is currently unsigned. Windows SmartScreen or antivirus software may display warnings. Verify the source and checksum before execution. Do not disable system protection.

### Recording game stuttering

1. Run `SHUVI_LoadKit.exe` as administrator.
2. Select the Game only preset.
3. Open Windows Task Manager and navigate to the Details tab.
4. Find the game's process ID (PID) and enter it in LoadKit.
5. Set the recording duration to 600 seconds.
6. Start recording and play the game normally.
7. Review the generated Korean or English report.

### 게임 끊김 기록하기

1. `SHUVI_LoadKit.exe`를 관리자 권한으로 실행합니다.
2. **게임 기록 전용** 버튼을 누릅니다.
3. 작업 관리자에서 **세부 정보** 탭으로 이동합니다.
4. 게임의 PID를 확인하여 LoadKit에 입력합니다.
5. 시험 시간을 600초로 설정합니다.
6. 시작 버튼을 누르고 평소처럼 게임을 플레이합니다.
7. 측정 종료 후 한국어 또는 영어 보고서를 확인합니다.

게임 끊김을 진단할 때는 CPU, RAM, GPU 및 디스크의 인위적 부하 시험을 동시에 실행하지 않는 것을 권장합니다.

## Build from source / 소스 빌드

1. Download or clone this repository.
2. Extract the source to a Windows x64 PC.
3. Run `BuildUSB.cmd` with internet access.
4. The build process retrieves the pinned official PresentMon 2.3.1 binary and required license notices.
5. Automated self-tests and field regression tests run before the final FieldKit is created.
6. Copy the generated FieldKit folder to a USB drive.

For optional CPU sensor support, use `BuildUSB-Sensors.cmd` on the build PC. This requires the .NET 10 SDK.

PawnIO requires separate authorization and installation. The portable mode does not install it automatically.

Detailed Korean instructions:

- [README.txt](README.txt)
- [FIELD-README.txt](FIELD-README.txt)

## Diagnostic methodology / 진단 방식

### Frame-time analysis

SHUVI LoadKit distinguishes between isolated stutters, sustained frame-rate drops and long-term performance level changes.

- Relative stutter detection uses a 2.5× local frame-time baseline and a minimum 10 ms increase.
- Intervals of 50 ms or longer are also evaluated against a 1.5× local baseline and a minimum 10 ms increase when a baseline is available.
- Long-term performance level changes are reported separately from short frame-rate drops.

### GPU power correlation

During game-only recording on a system with one identifiable NVIDIA device, SHUVI LoadKit evaluates aligned hardware telemetry and frame-processing measurements.

GPU power-drop candidates require:

- GPU utilization of at least 80% before and after the transition.
- Post-transition utilization no more than 10 percentage points below the baseline.
- GPU power consumption reduced to 50% or less of the baseline.
- GPU active time increased by at least two times.
- Sufficient valid and time-aligned telemetry samples.

Insufficiently sampled events are not evaluated.

These conditions establish observed correlations, not proof of electrical faults or defective components.

### Hardware safety

Passive recording is recommended before synthetic stress testing.

Guarded CPU, RAM and disk stress tests require supported CPU temperature monitoring. GPU temperature protection requires an identifiable supported sensor.

Never bypass thermal protection simply to complete a test.

## Validation / 검증

Public Beta validation completed on December 25, 2026.

- Windows x64 build: PASS
- Automated self-tests: PASS
- Anonymized 74-second field regression: PASS
- Three 600-second real-world Windows game recordings: completed
- GPU power-drop candidates in all three owner-PC recordings: 0
- Public release SHA256 integrity: independently verified
- Original field logs and personal identifiers: excluded from the public package
- Required third-party notices: included

Additional hardware compatibility testing remains open to community contributions.

See [VALIDATION.md](tests/VALIDATION.md) for detailed validation results.

## Known limitations / 알려진 제한 사항

- Scene transitions may temporarily cause excessive stutter detection.
- Window switching may affect performance-drop classification.
- Dedicated CPU temperature monitoring is unavailable in the default portable mode.
- AMD and Intel GPU telemetry support is limited.
- Recording and storage activity may introduce measurement overhead.
- Frame submission intervals do not necessarily equal displayed frames.
- Absence of WHEA errors does not guarantee healthy hardware.
- Stress test completion does not certify hardware reliability.
- The software does not automatically establish component failure or causation.

SHUVI LoadKit is currently a public beta. Results should be interpreted alongside additional diagnostic evidence.

## Tests / 시험

The build process performs automated self-tests and replays the anonymized field recording through the production analysis path.

A failed test prevents completion of the build.

The regression fixtures are included in the source repository but excluded from the distributed FieldKit.

## Release preparation / 릴리스 준비

See [RELEASE.md](RELEASE.md) for clean build instructions, privacy checks, package preparation and SHA256 generation.

## Issues / 버그 제보

Bug reports, hardware compatibility findings and diagnostic improvements are welcome.

Please include:

- CPU and GPU model
- Windows version
- SHUVI LoadKit version
- Expected and observed behavior
- Minimal anonymized diagnostic evidence

Do not publicly upload raw customer logs, personal information, complete hardware identifiers or private file paths.

[Report an issue](https://github.com/atto0153/SHUVI-LoadKit/issues)

## License / 라이선스

SHUVI LoadKit source code and documentation are provided under the [MIT License](LICENSE).

**The SHUVI logo is excluded from the MIT License.**

See [BRAND-NOTICE.txt](BRAND-NOTICE.txt) for separate brand usage terms.

Third-party components retain their original licenses. PresentMon, LibreHardwareMonitor, PawnIO and NVIDIA driver utilities remain subject to their respective licensing conditions.

See [SENSOR-NOTICES.txt](SENSOR-NOTICES.txt) for additional information.

---

Developed by Atto0153

© 2026 SHUVI Creative Studio.
