# 아스트랄 가디언즈 (Astral Guardians)

Unity 기반 모바일 타워 디펜스 게임 전체 소스 코드 및 다국어·노코드 아키텍처 패키지입니다.

## 캠페인 진행

레오나의 수호대가 피난민을 지키며 별빛을 빼앗은 세 보스를 추적합니다.

| 챕터 | 스테이지 | 웨이브 | 챕터 보스 |
| --- | --- | ---: | --- |
| 새벽의 전초선 | 꺼져 가는 봉화 · 광산의 경고 · 철의 파수꾼 | 12 | 아이어노스 |
| 폭풍의 회랑 | 안개 속 신호 · 두 번째 바람 · 폭풍의 눈 | 15 | 볼텍스 |
| 별빛의 심장 | 닫힌 성소 · 별빛의 봉인 · 마지막 새벽 | 18 | 글라키에스 |

가로 화면의 작전실에서 스테이지를 선택합니다. 우측 도크에서 수호자를 길 옆 잔디로 끌어 배치합니다.
도크를 한 번 누른 뒤 잔디를 터치해도 배치할 수 있습니다. 배치된 수호자를 누르면 강화와 판매 메뉴가 열립니다.
좌하단에서 레오나의 화염 범위 공격과 격려를 사용할 수 있습니다. 격려는 레오나가 3레벨에 도달하면 열립니다.
포수와 마법사는 철갑에 대응할 수 있고, 마법사는 처음부터 은신을 탐지합니다. 보스가 코어에 도달하면 패배합니다.
최종 웨이브를 막으면 다음 스테이지가 열리며, 남은 코어 체력에 따른 최고 별 기록은 기기에 저장됩니다.

스테이지별 이야기와 웨이브 구성은 `Assets/Scripts/Gameplay/Campaign.cs`에서 수정합니다.

## 포함된 시스템
1. **Core (`Assets/Scripts/Core/`)**
   - `GameManager.cs`: 에테르 코어 체력, 골드, 웨이브 진행, 1x/2x 배속, 일시정지 및 노코드 `UnityEvent` 브로드캐스트
   - `PoolManager.cs`: 적과 투사체를 재사용하는 오브젝트 풀링 매니저
   - `SafeAreaFitter.cs`: 노치, 다이내믹 아일랜드, 펀치홀, 폴더블·태블릿 다중 해상도 자동 대응
2. **Localization (`Assets/Scripts/Localization/`)**
   - `LocalizationManager.cs`: **한국어(`ko-KR`) 기본 디폴트** + 영어(`en-US`), 일본어(`ja-JP`) 실시간 전환과 내장 번역 테이블
   - `LocalizedTMPText.cs`: TextMeshProUGUI 자동 번역 바인딩 컴포넌트
3. **Gameplay (`Assets/Scripts/Gameplay/`)**
   - `PathManager.cs`: Catmull-Rom 스플라인 룩업 테이블(LUT) 고속 경로 연산
   - `BloomEntity.cs`: 다중 겹(Layer) 분열, 철갑·은신·세라믹과 둔화 처리
   - `ProjectileEntity.cs`: 기본 타워 4종(관통 화살, 곡선 부메랑, 범위 폭발 포탄, 빙결 파동) 고유 투사체 로직
   - `TowerController.cs`: 기본 타워 4종 특화 공격, 타겟 우선순위(`First/Last/Strong/Close`), 3경로 5티어 업그레이드(최대 2경로 제한)
   - `TowerDragHandler.cs`: 모바일 터치 오프셋 드래그 앤 드롭 배치 및 설치 가능 구역 판정
   - `HeroController.cs`: 영웅 4종(레오나, 실비아, 볼트, 아르카나) 자동 성장, 패시브 오라, 액티브 스킬 2종
   - `BossBloomBehaviour.cs`: 챕터 보스 3종(아이어노스, 볼텍스, 글라키에스) 특수 패턴 및 체력 구간 트리거
   - `WaveSpawner.cs`: 인스펙터 편집형 웨이브 편성 및 무한 자유 모드 자동 난이도 스케일링
4. **UI (`Assets/Scripts/UI/`)**
   - `InGameHUDController.cs`: 상단 자원 HUD, 영웅 스킬 쿨타임 게이지, 배속/일시정지 버튼 제어
   - `UpgradePanelController.cs`: 타워 화면 위치에 따른 좌·우 자동 반전 3경로 업그레이드 패널

## Unity Cloud Build에서 Android 빌드

1. GitHub 저장소를 연결하고 브랜치를 `main`으로 지정합니다.
2. 프로젝트 경로는 저장소 루트입니다. 하위 폴더 경로는 비워 둡니다.
3. Unity 버전은 자동 감지를 사용합니다. 직접 선택할 경우 `6000.0.38f1`을 지정합니다.
4. Android 빌드 타깃에서 기본 씬 목록을 사용합니다. 씬 목록을 직접 지정할 경우 `Assets/Scenes/BuildDemo.unity`를 선택합니다.

기본 빌드 씬을 실행하면 캠페인 작전실이 열립니다.
