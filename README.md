# Equipment Control Simulator

포트폴리오용 **.NET 8 WPF 가상 장비 제어 프로그램**입니다. 실제 모션보드나 카메라 없이도 자동 검사 장비의 시퀀스, I/O 상태, 장비 이동, 검사 결과를 확인할 수 있도록 구성했습니다.

## 기술 스택

- Visual Studio 2022
- .NET 8 WPF
- C# 12
- WPF UI 4.3.0 (Fluent Design)
- CommunityToolkit.Mvvm 8.4.2
- MVVM / ObservableProperty / RelayCommand
- async/await / CancellationToken
- Service abstraction 기반 시뮬레이션

## 실행 방법

1. Visual Studio 2022에서 `EquipmentControlSimulator.sln`을 엽니다.
2. NuGet 패키지 복원을 기다립니다.
3. 시작 프로젝트가 `EquipmentControlSimulator`인지 확인합니다.
4. `F5`로 실행합니다.

필요한 Visual Studio 워크로드:

- **.NET 데스크톱 개발**
- .NET 8 SDK

## 조작 방법

- `START`: Initialize → Home → Load → Align → Inspect → Unload → Complete 자동 실행
- `STOP`: 진행 중인 시퀀스를 CancellationToken으로 정지
- `RESET`: 장비 상태, I/O, 알람 초기화
- `EMERGENCY STOP`: 즉시 시퀀스 취소 및 Alarm 활성화
- `AUTO / MANUAL`: 운전 모드 전환
- `X− / X+`: Manual 모드에서 검사 헤드 Jog 이동
- `SIMULATION SPEED`: 시뮬레이션 속도 0.5x~2.0x 변경

## 프로젝트 구조

```text
EquipmentControlSimulator
├─ Models
│  ├─ SequenceStepKind.cs
│  ├─ SequenceVisualState.cs
│  └─ SimulationFrame.cs
├─ Services
│  ├─ IEquipmentSimulationService.cs
│  └─ EquipmentSimulationService.cs
├─ ViewModels
│  ├─ MainViewModel.cs
│  ├─ IoPointViewModel.cs
│  ├─ SequenceStepViewModel.cs
│  └─ LogEntryViewModel.cs
├─ Resources
│  ├─ Colors.xaml
│  └─ Styles.xaml
├─ MainWindow.xaml
└─ App.xaml
```

## 포트폴리오 설명 예시

> 실제 하드웨어가 없는 환경에서도 장비 시퀀스와 UI 동작을 검증할 수 있도록 가상 장비 서비스 계층을 설계했습니다. WPF UI 기반 Fluent 화면과 CommunityToolkit.Mvvm의 Source Generator를 적용했으며, 자동 운전 시퀀스를 async/await 및 CancellationToken으로 구현해 UI 응답성과 정지 안전성을 확보했습니다.

## 확장 아이디어

- Alarm History 및 알람 확인(Acknowledge)
- JSON Recipe 저장/불러오기
- CSV 검사 결과 저장
- SkiaSharp 기반 검사 Map
- PostgreSQL 검사 이력 연동
- 실제 Motion/Camera 서비스 구현체 교체
