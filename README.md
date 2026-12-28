# Tevlib

Unity 6.7용 기능별 UPM 라이브러리입니다. Git URL로 설치할 수 있습니다.

## 간편 설치 (권장)

Unity Package Manager의 `+ > Install package from git URL`에 아래 주소를 입력하세요.

```text
https://github.com/kimstar2/Tevlib.git?path=/UPM/installer#v0.1.2
```

Unity 메뉴 `Tools > Tevlib > Install Packages`에서 **Full** 또는 **Modules**를 고르고 설치 버튼을 누르면 선택한 패키지, 필요한 Tevlib 모듈 및 UniTask(미설치 시)의 Git URL이 함께 등록됩니다. Cinemachine 등 Unity Registry 패키지는 UPM이 해결합니다. 설치 도구는 Editor 전용이며 기존 패키지를 자동 제거하지 않습니다.

Full과 Modules는 동일한 어셈블리와 에셋을 제공하므로 동시에 설치하지 마세요.

## 개별 Git URL 설치

각 패키지에 아래 URL을 입력해도 됩니다. Git으로 제공되는 선행 패키지는 먼저 직접 설치하거나 위 설치 도구를 이용하세요. Unity는 `package.json` 안에서 다른 Git URL을 전이 종속성으로 해결하는 기능을 지원하지 않습니다.

기본 URL:

```text
https://github.com/kimstar2/Tevlib.git?path=/UPM/<key>#v0.1.2
```

| 기능 | key | 필요 패키지 |
|---|---|---|
| 전체 | full | UniTask |
| Core | corelib | 없음 |
| Utility | utility | 없음 |
| Hash Data | hashdata | 없음 |
| Module System | module | 없음 |
| Sound | sound | UniTask |
| Service Locator | service-locator | Sound, UniTask |
| Feedback | feedback | Sound, Service Locator (UniTask 포함) |
| FSM | fsm | Hash Data |
| Poly NavMesh | polynavmesh | Core, UniTask |
| Tile Astar | tileastar | Core, Utility, UniTask |

UniTask 2.5.12 (고정 Git 리비전):

```text
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#bb18bb4a2cf4ecd48514823b6a9b29a1574e9b72
```

예를 들어 Core는 아래 주소 하나로 설치할 수 있습니다.

```text
https://github.com/kimstar2/Tevlib.git?path=/UPM/corelib#v0.1.2
```

## 개발과 배포

- `Packages/com.tevlib.core/`: 개발용 Embedded Package (Unity 프로젝트 소스)
- `UPM/full/`: Git 배포용 통합 패키지
- `UPM/<key>/`: Git 배포용 기능별 소스 패키지
- `UPM/installer/`: 의존성을 포함해 설치하는 Editor 도구
- GitHub Releases: 기존 `.tgz` 오프라인 배포본

UPM 경로는 Unity가 자동으로 개발 프로젝트에 가져오는 `Packages/`와 `Assets/` 밖에 두었습니다. 원본 개발 코드를 변경했을 때는 다음 배포 전 UPM 배포용 스냅샷도 갱신해야 합니다.

v0.1.1은 기존 v0.1.0 릴리스의 런타임/Inspector 동작을 유지하고 Git 설치 경로와 설치 도구를 추가한 배포 버전입니다. 실제 새 프로젝트에서의 Git 설치는 별도 검증이 필요합니다.

v0.1.2: SoundClipSO Inspector의 UXML에 남아 있던 잘못된 DevLib 타입 정보를 제거했습니다. 기존 v0.1.1 Git 설치에서 Tevlib URL의 태그를 v0.1.2로 갱신하면 됩니다.
