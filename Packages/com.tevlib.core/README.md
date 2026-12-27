# Tevlib 0.1.0

Unity 6.7용 재사용 라이브러리입니다. 기존 `_TevLib` 네임스페이스와 기존 asmdef 이름 및 에셋 GUID를 유지합니다.

## 설치 및 종속성

개발 프로젝트의 `Packages/com.tevlib.core`는 Embedded Package입니다. 다른 프로젝트에서 사용하려면 Package Manager의 Install package from disk에서 이 폴더의 `package.json`을 선택하거나 별도의 Git 저장소로 배포하세요. Unity 기본 Registry 패키지는 package.json의 dependencies에 의해 해결됩니다.

UniTask 2.5.12는 필수입니다. 이 개발 프로젝트는 이미 `Packages/manifest.json`에 UniTask Git URL을 지정하고 있습니다. 일반 UPM 패키지의 package.json은 Git URL 종속성을 지원하지 않으므로 다른 프로젝트에서 Tevlib을 설치하기 전에 UniTask를 Package Manager의 Install package from git URL로 설치하세요.

```
https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#bb18bb4a2cf4ecd48514823b6a9b29a1574e9b72
```

또는 해당 버전을 제공하는 Scoped Registry를 소비 프로젝트에 설정해야 합니다. Unity UI와 Audio, Animation, Particlesystem, Tilemap 모듈은 package.json에 명시합니다. ZLinq를 사용하던 두 곳은 기본 컬렉션 연산으로 변경했으며, 프로젝트에서 사용하지 않는 ZLinq.Unity 패키지는 필수 ZLinq.dll이 누락되어 있어 프로젝트 manifest 및 lock에서 제거했습니다.

## 구조

- Runtime/CoreLib: `Tevlib.Core` — 이벤트, 싱글톤, 힙, 알림 값
- Runtime/CustomUtility: `Tevlib.Utility`
- Runtime/PropertyAttribute: 런타임 ReadOnlyAttribute (기존 어셈블리 이름 유지)
- Runtime/{ModuleSystem, HashDataSystem, FsmSystem, SoundSystem, FeedbackSystem, ServiceLocatorSystem}: 기존 시스템별 어셈블리
- Runtime/{PolyNavMesh, TileAstar}: 경로 탐색 어셈블리
- Runtime/Extension/Particle 및 Feedbacks: 파티클 및 피드백 어셈블리
- Editor: 에디터 전용 Inspector, 상태 생성기, 의존성 검사
- Samples~/RandomTweenSteps: DOTween 프리셋 샘플 (DOTween 활성화 후 Package Manager에서 Import)

## 선택적 통합

기본 라이브러리는 DOTween, Cinemachine 없이 컴파일하도록 구성했습니다. 선택적 어셈블리는 해당 조건이 충족될 때만 컴파일됩니다. 누락은 에디터 세션 최초 1회 경고하며 Tools > Tevlib > Check Dependencies에서 다시 확인할 수 있습니다.

- Cinemachine 3.x: Package Manager에서 `com.unity.cinemachine`을 설치하면 Version Defines(`TEVLIB_CINEMACHINE`)로 자동 활성화합니다.
- DOTween: compatible `com.demigiant.dotween` package can define `TEVLIB_DOTWEEN` automatically. For Asset Store DOTween, install it, run DOTween Utility Panel > Setup DOTween, generate assembly definitions (including `DOTween.Modules`), then add `TEVLIB_DOTWEEN` to Project Settings > Player > Scripting Define Symbols. If your DOTween distribution uses another modules assembly name, update the reference in `Runtime/Extension/DoT/Tevlib.DOTween.asmdef`. DOTween's core DLL must be auto-referenced. Activate before importing samples.

Optional integrations have not been compiled against the missing third-party packages in this development environment. Existing scripts and presets are retained; no third-party implementation is bundled.
