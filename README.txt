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

SHUVI LoadKit v0.9.2 | 선택형 설치 센서 모드
================================================
기존 무설치 모드가 기본값입니다. 게임 기록은 항상 무설치 모드로 진행합니다.
설치형 모드는 사용자가 명시적으로 선택하며, CPU 센서 접근용 공식 PawnIO
드라이버가 별도로 설치되어 있어야 합니다. LoadKit 자체는 설치하지 않습니다.

[본인 PC 준비 - 둘 중 하나]
A. 무설치만: 기존 BuildUSB.cmd (변경 없음).
B. CPU 온도 보호 부하도 사용: .NET 10 SDK를 본인 PC에 설치한 뒤
   BuildUSB-Sensors.cmd 실행. 기존 PresentMon + 선택형 센서 호스트를
   함께 준비합니다. 이미 FieldKit이 있으면 새 압축 해제 폴더에서 진행.
   센서 호스트는 .NET 10 자체 포함 배포이므로 대상 PC에 SDK/런타임을
   별도로 설치할 필요가 없습니다. NuGet 공식 LibreHardwareMonitorLib
   0.9.6을 사용하며 예전 WMI/WinRing0 방식은 사용하지 않습니다.
   FieldKit 전체를 USB에 복사합니다.

[공식 PawnIO 드라이버 준비 - 설치형 모드에만 필요]
- https://pawnio.eu/ 에서 Windows 11에 맞는 공식 서명된 최신 지원 설치
  파일을 준비하고, 장비 소유자 동의 후 수동으로 설치하세요. Unrestricted
  (서명 제한 해제) 버전은 사용하지 마십시오. Windows 보안 정책을
  끄거나 우회하지 마십시오.
- 대상 PC에서 인터넷이 없을 경우, 공식 설치 파일을 USB에 별도로
  복사하거나 본인 PC 빌드 시 아래 옵션으로 준비할 수 있습니다.
  BuildUSB-Sensors.cmd -PawnIOInstallerPath "C:\path\PawnIO_setup.exe" -PawnIOExpectedSha256 "신뢰할 수 있는 공식 SHA256 (64자리)"
  이 옵션은 서명과 해시를 확인한 사본만 FieldKit/driver에 포함합니다.
  GUI의 드라이버 설치 안내 버튼은 확인 후 해당 공식 설치 GUI를
  실행합니다. 파일이 없으면 공식 사이트를 여는 선택지만 표시합니다.
  자동/무음 설치, 보안 변경, 자동 제거는 하지 않습니다.
- 드라이버 제거가 필요하면 작업 후 Windows 설치된 앱에서 해당 드라이버
  제거 기능을 사용하세요. 기존에 설치된 드라이버는 임의로 제거하지 않습니다.
- 드라이버 설치 완료 뒤 프로그램을 관리자 권한으로 다시 실행하세요.

[본인 PC -> 대상 PC 시험]
1. 센서 모드에서 설치형 CPU 센서(PawnIO)를 선택.
2. 게임/센서 프로그램 종료. 부하 체크를 전부 끄고 30초 START.
3. CPU 온도가 실제 모니터링 값과 일치하는지 확인. 미측정/실패는
   드라이버 준비 또는 지원 상태를 확인합니다. 이 상태로 부하를 우회하지 마세요.
4. CPU/RAM/디스크 각각 짧은 보호 부하부터 시험. CPU 90°C, GPU 85°C
   기본 중단 설정은 기술자 도구의 기준이며 하드웨어 보증 온도는 아닙니다.
   GPU/VRAM 부하는 유일하게 대응되는 NVIDIA PCI/UUID 매칭이 필요합니다.
5. STOP 후 센서 호스트는 종료되지만 설치한 PawnIO는 남습니다.
6. 게임 프레임 기록은 게임 기록 전용 프리셋으로 전환.

[한계]
실제 Windows/.NET 10 SDK 빌드, 서명된 PawnIO 설치, 12900K/14600KF 센서
갱신, 온도 비교 및 중단 동작은 현 개발 환경에서 검증하지 못했습니다.
빌드 PC에서 두 자가 테스트가 통과하고 실제 동작을 검증한 후 사용하세요.
센서 호스트는 CPU 센서만 활성화하고 CPU 온도/전압/전력/클럭/사용률 중
실제로 제공되는 값을 기록합니다. 센서 샘플 수신은 실제 하드웨어
갱신을 절대 보장하지 않으므로 다른 검증된 온도값과 대조가 필요합니다.

SHUVI Integrated LoadKit v0.9.2 | OWNER BUILD KIT
================================================
이 ZIP은 Windows x64에서 현장용 포터블 폴더를 만드는 빌드 킷입니다.
현재 개발 환경에는 Windows C# 컴파일러 및 공식 PresentMon 바이너리가
없으므로 이 ZIP에 완성된 EXE나 PresentMon을 동봉하지 못했습니다.
대상 PC에서 이 ZIP을 빌드하거나 다운로드하지 마십시오.

빌드 PC에서 1회 준비
1. 전체 압축 해제. BuildUSB.cmd 실행 (인터넷 필요, 설치 없음).
2. 공식 PresentMon v2.3.1 콘솔 실행 파일과 라이선스/고지 파일을
   공식 릴리스에서 받아 확인합니다. upstream SHA256 digest 또는
   Intel Authenticode 유효 서명이 필요합니다. 둘 다 없으면 신뢰할 수
   있는 예상 SHA256을 직접 제공해야 하며 검증을 생략하지 않습니다.
3. 기존 Windows .NET Framework csc로 x64 GUI EXE를 컴파일합니다.
4. 동봉 C# SelfTest 및 PresentMon --help 실행이 성공하면 FieldKit
   폴더를 생성합니다. 실패 시 불완전한 FieldKit을 내보내지 않습니다.
5. FieldKit만 USB에 복사합니다. 빌더, 다운로드 스크립트, 소스는 FieldKit에 들어가지 않습니다.
   선택형 드라이버 설치 파일은 명시적으로 준비한 경우에만 포함됩니다.
6. 기존 v0.9.2는 실기 600초 기록 2회 완료. 아이콘 적용 빌드의 자가 테스트 및 짧은 실행 확인 후 대상 PC에서 사용합니다.
   새 Windows x64 환경에서의 실제 ETW, 드라이버 API, GUI 테스트는
   별도로 필요합니다. 빌드 PC에서 --help가 실행됐다는 사실만으로
   깨끗한 대상 PC에서 실행된다고 확정할 수 없습니다.

기존 공식 바이너리를 보유한 경우(빌드 PC, 오프라인)
PowerShell:
  .\BuildUSB.ps1 -PresentMonPath 'C:\path\PresentMon-2.3.1-x64.exe' -ExpectedSha256 '<신뢰할 수 있는 64자리 SHA256>' -LocalNoticesDirectory 'C:\path\notices'
해당 버전 LICENSE.txt, THIRD_PARTY.txt를 함께 준비해야 합니다.
기존 FieldKit은 덮어쓰지 않습니다. 필요하면 -OutputDirectory로 새 경로 지정.

현장용 폴더
  FieldKit/
    SHUVI_LoadKit.exe
    tools/PresentMon.exe
    tools/PresentMon.sha256
    tools/LICENSE.txt
    tools/THIRD_PARTY.txt
    LICENSE
    BRAND-NOTICE.txt
    SelfTest-result.txt
    SHA256SUMS.txt
    README.txt
    logs/ (실행 후)

FIELD-README.txt에는 대상 PC에서의 실제 사용 방법 및 온도 보호 제한이
기록되어 있습니다. 무설치 모드에서는 CPU 온도와 전압을 수집하지 않습니다. GPU 온도는 기존
NVIDIA 드라이버의 nvidia-smi만 이용합니다. 무설치 보호 모드의 CPU/RAM/디스크
부하는 차단되며, 기존 수동 부하 모드는 확인 후 60초로 제한합니다.
선택형 설치 센서 모드에서는 CPU 센서 확인 후 보호 부하를 허용합니다.
ImportHWiNFO.*는 기존 로그를 기술자 PC에서 가져오는 옵션이며
현장용 FieldKit에는 포함하지 않습니다. 자동 실행하지 않습니다.

검증 범위: 독립 Python 회귀 시험 / 소스 정적 검증 / ZIP 확인 / 기존 v0.9.2 Windows 실기 기록 2회. 최종 아이콘 및 고지 개정 빌드는 Windows에서 재검증 필요.
빌드 및 SelfTest 실행은 Windows 빌드 PC에서 반드시 성공해야 합니다.
