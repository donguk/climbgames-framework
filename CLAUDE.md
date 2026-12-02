# ClimbGames Framework

## 프로젝트 설명
- Unity 게임 프로젝트에서 공통으로 쓰는 UPM 패키지 `com.climbgames.framework`를 개발하는 저장소
- 패키지 본체: `Assets/ClimbGames Framework/` (package.json, Runtime, Editor)
- `Assets/ClimbGames/`: 패키지를 시험하는 샘플/테스트용 씬과 스크립트 (패키지에 포함되지 않음)
- 사용 프로젝트: project-f (`C:\climbgames\project-f`)
  - `Packages/manifest.json`에서 `...climbgames-framework.git?path=/Assets/ClimbGames Framework#develop`로 참조
  - develop에 push하면 project-f에서 패키지를 업데이트할 때 반영된다. package.json 버전은 사용자가 요청할 때만 올린다.

## 기술 스택
- **Engine:** Unity 6000.3.11f1
- **Dependencies:** UniTask 2.5.10, Addressables 2.9.1, ExcelDataReader 3.6.0
- **Assembly:** `ClimbGames.Framework` (Runtime), `ClimbGames.Framework.Editor` (Editor)

## 코딩 및 개발 규칙
- **Namespace:** 패키지 스크립트는 모두 `namespace ClimbGames`
- **Naming:** private field `camelCase`, property/public method `PascalCase`
- Field, Property, Method 순서로 배치
- 비동기는 `UniTask` 사용
- 로그는 `ClimbGames.Debug` 사용 (`Runtime/Core/Debug/Debug.cs`)
  - `UNITY_EDITOR` / `DEV_BUILD` / `QA_BUILD`에서만 컴파일되는 Conditional 메서드라서 릴리스 빌드에서는 호출이 제거된다.
- Addressable 에셋 접근과 핸들 관리는 `AssetManager`가 맡는다. 외부에서는 AssetManager를 통해서만 로드/해제한다.
- 공개 API 동작이 바뀌면(시그니처, 기본값, 예외/무시 정책) 사용 프로젝트(project-f)에 미치는 영향을 함께 적는다.
- 새 `.cs` 파일의 `.meta`는 Unity가 만든다. 커밋할 때 함께 넣는다.

## 검증
- Unity MCP(`unity-mcp`)는 루트 `.mcp.json`에서 `--project-path`로 이 프로젝트에 고정되어 있다(.gitignore 대상).
- 테스트 폴더가 없다. 변경은 MCP `Unity_RunCommand`로 `AssetDatabase.Refresh()`를 실행한 뒤 콘솔 에러를 확인한다.

## 폴더 구조
```text
Assets/
├── ClimbGames Framework/       # UPM 패키지 본체
│   ├── Runtime/
│   │   ├── Core/
│   │   │   ├── Addressable/    # AssetManager (Addressables 로드/인스턴스/해제, 카탈로그 업데이트)
│   │   │   ├── Attributes/     # AssetPath, ReadOnly, SingletonConfig
│   │   │   ├── Debug/          # Conditional 로그 래퍼
│   │   │   ├── Extensions/     # GameObject, Path, Vector(IsFinite, Flatten, TryFlatNormalize, FlatNormalized) 확장
│   │   │   ├── FSM/            # 제네릭 FSM, StateBase, FSMUpdater
│   │   │   ├── GUI/
│   │   │   ├── Singleton/      # Singleton, MonoSingleton, ScriptableSingleton
│   │   │   ├── TaskSequencer/
│   │   │   ├── Transition/     # UniTask 기반 씬 전환
│   │   │   └── Utilities/      # ListPoolScope, SerializableDictionary, NormalizedTimer, WeightedRandom, MathUtility(NaN 방어: OrDefault, ClampFinite, NonNegative, IsPositive, PositiveOr), Easing
│   │   ├── Table/              # 테이블 데이터 런타임
│   │   └── UI/                 # UIManager, UIBase, SafeArea, InputBlocker 등
│   └── Editor/
│       ├── Build/              # 빌드 윈도우, ProjectBuilder, Jenkins 연동
│       ├── Core/               # 설정, 초기화, CodeGen, Script Templates
│       ├── Table/              # Excel → 테이블 변환, 코드 생성
│       └── UI/                 # UI 프리팹 변환/툴킷
└── ClimbGames/                 # 샘플/테스트 (패키지 외부)
```
