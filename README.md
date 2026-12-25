# SHUVI LoadKit v0.9.2 — Public Beta

USB-portable Windows PC diagnostic and integrated stress toolkit.  
Windows PC 현장 진단·개별 및 통합 부하 시험 도구 (공개 베타).

**Distribution / 배포:** the repository contains source, build scripts and anonymized regression fixtures. GitHub Releases is intended to host the prebuilt portable FieldKit ZIP, with required third-party notices and a SHA256 checksum. Build from source if preferred. Raw field logs are never distributed. Do not treat a report as a hardware-health certificate.

## Download / 다운로드

For a prebuilt release, download its FieldKit ZIP from Releases, verify the published SHA256, extract the entire folder and run `SHUVI_LoadKit.exe`. No new drivers or build tools are required in portable mode. The unsigned executable may trigger Windows SmartScreen or antivirus warnings; verify the source and checksum before running it. Do not disable system protection.

릴리스 ZIP을 다운로드한 뒤 SHA256을 확인하고 폴더 전체를 압축 해제하세요. 무설치 실행 파일에는 디지털 서명이 없어 보안 경고가 표시될 수 있습니다.

## Build from source / 소스 빌드

1. Extract the repository on a Windows x64 build PC. Run `BuildUSB.cmd` with internet access. The build downloads pinned PresentMon 2.3.1 and its notices; it validates the executable and runs self-tests.
2. For optional CPU sensors on the owner PC, use `BuildUSB-Sensors.cmd` (.NET 10 SDK needed on the build PC). This does not install a sensor driver. PawnIO requires separate, explicit authorization and installation.
3. Copy **FieldKit** to USB. Run `SHUVI_LoadKit.exe` on the target PC; administrator rights may be needed for frame capture. No build tools are required on the target PC. The normal portable mode installs no new drivers.
4. For gameplay recording, use Game only preset, enter the correct game PID and choose the duration. Keep synthetic CPU/GPU/RAM/disk/VRAM workloads off for an uncontaminated baseline. Game only preset enables NVIDIA telemetry by default; uncheck it to compare recording overhead (power correlation and clock-event reasons will then be unavailable). Keep temperature protection according to the mode's requirements.
5. On completion, open the Korean or English report. Preserve local raw logs privately for troubleshooting.

상세 한국어 사용법은 [README.txt](README.txt), [FIELD-README.txt](FIELD-README.txt)를 참고하세요.

## What changed / 변경 사항

- v0.9.2: Game only preset enables NVIDIA telemetry by default. Existing nvidia-smi is polled approximately every two seconds when available; no additional driver is installed.
- v0.9.2: A 50 ms or longer interval also requires at least 1.5× the local baseline and a 10 ms increase when a baseline exists. The 2.5× relative rule and initial 50 ms warm-up fallback are unchanged. This separates persistent low FPS from isolated spikes.
- v0.9.2: Public-facing wording and CRLF attributes for Windows scripts.

- Long slower levels (30+ completed seconds) are now independently represented in `incidents/index.csv` as `level_change`, separate from recovered short `drop` events and `stutter` events. Up to 8 representative events per category; a level change can be a legitimate scene transition.
- NVIDIA power correlation: on a game-only capture with one identifiable NVIDIA device, evaluate aligned primary-swapchain sustained/level transitions. Baseline and post-event median GPU utilization both ≥80%; post utilization no more than 10 percentage points below baseline; power ≤50% of baseline; GPU active time ≥2× baseline. Windows use 10 s before (excluding the last boundary second), and +2 to +12 s after within the observed event. Require at least 3 distinct telemetry samples per window, adequate coverage (no gap >4 s), 20 valid GPU-active frames per window. Short or sparse events are not evaluated. Output: `gpu-power-events.csv`, incident text and bilingual reports. **Correlation only; not proof of power limiting or component failure.** The render adapter is not independently identified on hybrid systems.
- Raw clock-event reason bitmask or text is logged as `clocks_throttle_reasons.active` with the originating query alias. Prefer `clocks_event_reasons.active`, fall back to `clocks_throttle_reasons.active`, then continue base telemetry with explicit unsupported status. No extra stable-session polling process. Missing reasons are not interpreted as no throttling.
- Anonymized field regression for a real ~74 s slowdown with a power drop, plus negative checks. No original customer file or personal identifiers are included.

## Safety and limitations / 안전 및 한계

- Use passive recording first. Stress tests can impact gameplay and are not a full hardware certification. Guarded CPU/RAM/disk tests require a usable CPU temperature sensor. Never override thermal safeguards just to complete a test.
- NVIDIA details depend on installed driver telemetry; AMD/Intel GPU details and CPU temperature in portable mode are limited. Reported clock/temperature values are samples, not proof of electrical behavior. No WHEA errors does not imply healthy hardware.
- USB writes, counters, and recording can introduce overhead. Use a local SSD for comparison when appropriate. Frame submission intervals do not necessarily equal displayed frames.
- Field case validated with earlier v0.8.6 on Windows. v0.9.2 completed two 600-second Windows game recordings on i9-12900K + RTX 3070; both yielded zero GPU power-drop candidates (5 and 2 eligible transitions). The first capture had significant memory pressure; the second had more available RAM. This is not proof of zero false positives in all scenarios. See [validation details](tests/VALIDATION.md).
- Known issue: a rapid change to a stable, slower scene may temporarily overcount stutters, and returning from another window may produce drop candidates while a baseline adapts. These are observational candidates, not automatic hardware diagnoses.
- The icon/branding-only revision still needs a clean Windows build, self-test and icon display check before publishing its binary. Compatibility on additional hardware is deferred to community testing.

## Tests / 시험

`BuildUSB.ps1` runs synthetic self-tests, then the anonymized field regression through the production analysis path before creating FieldKit. A failure blocks the build. The fixture is excluded from the FieldKit.
Run `SelfTest.cmd` on the built package for its regular self-test. For field fixture replay on a build PC:
```powershell
& .\FieldKit\SHUVI_LoadKit.exe --field-regression "$PWD\tests\fixtures\field-case-01"
```
Read `FieldKit\FieldRegression-result.txt` after the process exits. This replay performs no hardware load or live ETW.

## Release preparation / 릴리스 준비

See [RELEASE.md](RELEASE.md) for the clean build, privacy checks, ZIP packaging and checksum procedure.

## Issues / 제보

Use the issue template. Do not publicly upload raw customer logs, full hardware identifiers, WHEA XML or private paths. Share redacted minimal samples only.

## License / 라이선스

SHUVI source and documentation: [MIT](LICENSE). **The SHUVI logo is excluded from the MIT license.** See [BRAND-NOTICE.txt](BRAND-NOTICE.txt) for the separate logo terms. SHUVI 로고는 MIT 라이선스 적용 대상에서 제외됩니다. Third-party components are separately licensed. PresentMon and notices are fetched from the pinned upstream release; optional LibreHardwareMonitor and PawnIO retain their own licenses and redistribution conditions. See [SENSOR-NOTICES.txt](SENSOR-NOTICES.txt). NVIDIA utilities are supplied by the installed driver, not redistributed here.
