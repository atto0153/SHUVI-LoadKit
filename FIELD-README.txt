v0.9.2 공개 베타 / Public beta
- 게임 기록 전용 프리셋은 NVIDIA 상태 기록을 기본 활성화합니다(필요 시 해제 가능).
- 순간 끊김: 기준 중앙값이 있을 때 50ms 이상인 경우에도 1.5배 이상 및 10ms 이상 증가해야 후보로 분류합니다. 기존 2.5배 상대 기준 및 초기 50ms 기준은 유지합니다.
- 30초 이상 느린 수준 변화도 별도 대표 사건(level_change)으로 추출합니다.
- 게임 단독 측정에서 단일 NVIDIA GPU의 전력/활성 시간/사용률 변화 후보를 표시합니다.
- NVIDIA 상세 기록에 감속 사유 원시 비트마스크와 질의 별칭을 추가합니다(미지원 시 빈 값).
- 부품 고장이나 원인 확정이 아닙니다. 전력 자료가 없거나 표본이 부족하면 판정 불가입니다.
- 소스 MIT, SHUVI 로고는 MIT 적용 대상에서 제외(BRAND-NOTICE.txt). 외부 구성품은 각 원래 라이선스 적용.
- i9-12900K + RTX 3070에서 600초 게임 기록 2회 완료, 전력 급락 후보 0건. 첫 시험은 메모리 압박이 있었으며 장면 전환 시 끊김 후보가 과다 집계될 수 있습니다.
- 구버전 변경 이력 및 사용법은 아래 참조.

v0.8.6 GPU 보호 수정
- D3D9 어댑터 개수 제한 제거. D3D9의 PCI vendor/device + subsystem ID와
  NVIDIA 드라이버의 PCI ID를 비교하여 유일하게 대응하는 GPU를 선택.
- 동일 GPU에 여러 모니터가 연결되거나 Intel 내장 GPU가 존재해도 매칭이
  유일하면 허용. 동일 PCI/subsystem ID의 NVIDIA GPU가 여러 개이면
  물리 장치 매칭을 확정할 수 없으므로 그 후보는 차단.
- 선택된 NVIDIA UUID를 세션 동안 계속 검증하고 그 GPU 온도만 사용.
  센서 누락, 온도 한계, UUID 변경 시 부하 중단. GPU는 기본 85°C 유지.
- 실제 D3D9 인스턴스의 일치하는 어댑터 ordinal로 HAL device 생성.
  실기 GPU 부하 및 다중 모니터 확인은 Windows에서 별도 필요.

v0.8.6 빌드 수정: 빠른 자가 테스트 프로세스의 종료 코드/표준 출력/표준 오류를 직접 수집합니다. 실패 시 BuildFailure-*.txt에 진단 내용을 남깁니다. 모든 기존 자가 테스트와 온도 보호는 유지합니다.

SHUVI v0.9.2 | Portable + optional installed CPU sensor mode
기본은 무설치입니다. 게임 기록은 항상 무설치 프리셋을 사용하세요.
선택형 센서용 빌드의 sensors 폴더가 있고 공식 PawnIO 드라이버를 장비 소유자
동의 아래 설치한 경우에만 설치형 CPU 센서(PawnIO)를 사용할 수 있습니다.
LoadKit을 관리자 권한으로 실행하세요. 드라이버 설치 안내 버튼은 명시한
경우에만 설치 GUI 또는 공식 웹 사이트를 엽니다. 공식 서명 버전만 사용.
게임을 종료한 상태에서 모든 부하 체크를 끄고 센서 확인부터 시작하세요.
CPU 패키지 센서 미확인, 과열, 표본 지연에는 보호 부하를 중단합니다.
GPU/VRAM은 NVIDIA PCI/UUID 매칭으로 보호합니다. 설치형 모드에서 게임
프레임 기록은 차단합니다. 작업 후 센서 호스트는 종료되지만 설치한
드라이버는 남으므로 필요 시 공식 제거 방법으로 제거하세요.
The optional installed CPU sensor mode requires the prepared sensors folder,
administrator privileges, and an official signed PawnIO installation.
Do not install the unrestricted edition or disable security. Verify sensors
with no load first. Game recording remains driverless. Stop closes the owned
sensor process; an installed driver is not automatically removed.
Actual Windows driver/sensor and load tests remain required.

SHUVI Integrated LoadKit v0.9.2 | USB FIELD EDITION
=================================================
기본 무설치 모드에서는 대상 PC에 설치하지 않습니다. 인터넷 연결, PowerShell 빌드,
외부 도구 다운로드, 드라이버 설치 없이 이미 완성된 FieldKit에서
SHUVI_LoadKit.exe를 실행합니다. 일반 Windows 10/11 x64의 기존
Windows/.NET Framework 구성 요소가 필요합니다. Windows 구성 요소가
제거된 PC나 지원하지 않는 OS에서는 설치를 시도하지 않고 중단합니다.

게임 끊김 진단
1. 폴더 전체를 쓰기 가능한 USB에 보관합니다. 로그도 여기에 생성됩니다.
2. SHUVI_LoadKit.exe 실행. 필요한 경우 관리자 권한으로 실행합니다.
3. Game only preset 선택, 작업 관리자 > 세부 정보의 실제 게임 PID 입력.
4. Duration (sec)을 600으로 설정하고 START. 증상 재현 뒤 STOP.
5. 종료 후 Report (한국어) 또는 Report (EN)를 열어 결과 확인.
6. logs를 가져옵니다. 원본 ETW CSV, 시스템 CSV 및 사건 분석을 보존합니다.
   원본을 외부에 공유하기 전 WHEA/XML 및 시스템 정보에 개인정보가
   포함되어 있는지 확인합니다.

구성 및 제한
- tools/PresentMon.exe는 공식 v2.3.1 독립 콘솔 실행 파일입니다.
  LoadKit은 동봉 파일의 SHA256을 검사하고 필요한 경우에만 실행합니다.
  PresentMon 서비스/설치 프로그램을 설치하지 않습니다.
- 기본 무설치 모드에서는 LibreHardwareMonitor, 커널 센서 드라이버를 사용하지 않습니다.
- NVIDIA 기존 드라이버에 nvidia-smi가 있는 경우에만 GPU 온도/전력 등
  지원되는 항목을 조회합니다. 무설치 모드에서는 CPU 패키지 온도/전압은 측정하지 않습니다.
- 기존 GPU 온도 보호가 기본 활성화됩니다. 단, Game only preset은 측정 부담을
  줄이기 위해 온도 보호용 별도 조회를 끕니다. NVIDIA 상태 기록은 기본 활성화되며
  기존 nvidia-smi를 약 2초 간격으로 호출합니다. 측정 부담 비교가 필요하면
  상태 기록을 수동 해제할 수 있으나 전력 급락 및 감속 사유 분석은 비활성화됩니다.
  CPU/RAM/디스크 합성 부하는
  무설치 모드에서 자동 CPU 온도 보호가 불가능하므로 보호 활성 상태에서 차단됩니다.
  GPU/VRAM은 NVIDIA PCI/subsystem 및 UUID가 유일하게 일치하고 해당
  온도가 유효한 경우에만 보호 모드에서 실행합니다. 센서 누락은 차단.
- 보호를 해제한 수동 시험은 기존 기능을 유지하되 기술자 입회,
  명시적 확인 및 최대 60초로 제한합니다. 자동 온도 보호가 없으며
  안전을 보장하지 않습니다. 의심되는 시스템의 첫 진단은 게임 기록만
  사용하고, 온도 보호 없이 장시간/무인/복합 부하를 하지 마십시오.
- 디스크 부하는 선택한 고정 드라이브에 128MiB 새 임시 파일을 사용하며
  핸들 닫을 때 자동 삭제합니다. 전원 장애 등의 잔여물은 보장 불가.
- 프로그램은 레지스트리/서비스/드라이버/전원 설정을 변경하지 않습니다.
  권한/보안 정책을 우회하지 않습니다. Windows가 자체적으로 만드는
  이벤트 로그, 캐시, 실행 이력까지 없앤다는 의미는 아닙니다.
- 기록 종료 후 해당 실행의 고유 ETW 세션만 정리합니다. 강제 종료나
  전원 장애 후에는 운영체제 자원 정리가 완전하지 않을 수 있습니다.

보고서
- report-ko.html / report-en.html: 동일 데이터의 일반인용 요약.
- cores.csv, gpu-engines.csv, physical-disk.csv, paging.csv, whea.csv:
  전문가용 기록. 선택 NVIDIA 데이터는 nvidia.csv.
- frames.csv: 원본 Present 간격(표시 FPS와 다를 수 있음).
- incidents/stutters.csv: 순간 끊김 후보.
- incidents/drops.csv: 지속 하락(직전 5~30개 1초 중앙값 대비
  1.5배 이상, 2개 연속 완성 구간 이상).
- incidents/level-changes.csv: 느린 상태가 30초 이상 이어진 경우. 로비에서
  게임으로 전환 또는 장기 저하일 수 있어 하락 건수와 분리하며, 이후 이
  수준을 새 기준으로 사용합니다.
- 보고서의 평균 프레임과 P99는 가장 활발한 스왑체인 기준이며 1초 이상
  공백은 제외합니다.
- incidents/long-gaps.csv: 1초 이상 공백; 로딩/알트탭 등 원인 미확정.
- post_load: 공백 직후 약 3초 구간 후보. 일반 후보보다 후순위.
- incidents/index.csv, summary.csv: 최대 8개 순간 끊김과 최대 8개
  하락 사건의 상세 데이터. 전후 10초 및 지속 하락 전체 구간 포함.
- 활성 코어 클럭/성능%는 50~100% 사용률인 논리 CPU를 대상으로 집계.
  Windows 보고 클럭은 실제 Effective Clock이 아닙니다.
- DPC/ISR은 점유율이며 지연(µs)이 아닙니다.
- 미검출, 미측정, 오류 없음은 장비 정상/고장 확정 판정이 아닙니다.

ENGLISH
Run SHUVI_LoadKit.exe directly from the writable USB FieldKit folder.
In portable mode, no installer, downloader, PowerShell, or third-party sensor driver is run
on the target PC. Existing Windows x64/.NET Framework components and
graphics drivers are required. If unavailable, do not install anything.

Choose Game only preset, enter the game's PID, set a recording duration,
start recording, reproduce the issue, stop, and open Report (EN).
PresentMon is a locally bundled console collector. No new drivers.
CPU package temperature is not measured. Existing NVIDIA telemetry is
enabled by Game only preset (may be disabled manually; power correlation will be unavailable). Guarded CPU/RAM/disk stress is blocked; guarded GPU/VRAM stress
requires an unambiguous NVIDIA adapter and a valid single GPU sensor.
Manual unguarded stress is optional, explicitly confirmed and capped at
60 seconds; do not run unattended. Start with passive game recording.

Reports distinguish observations from diagnoses. Missing data is not a
pass. Check technical logs before sharing them; raw WHEA/system metadata
may contain personal information. Two 600-second v0.9.2 captures were completed on the owner PC. Other hardware and clean-Windows environments remain to be validated. The SHUVI logo is excluded from MIT; see BRAND-NOTICE.txt.
