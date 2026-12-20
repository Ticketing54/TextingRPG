# 아키텍처

새 TRPG 엔진의 어셈블리 구조와 의존 방향을 기록한다.
기존 코드의 상세 분석은 [PROJECT_ANALYSIS.md](PROJECT_ANALYSIS.md)에 있다.

## 현재 어셈블리

| 어셈블리 | 경로 | 역할 |
|---|---|---|
| `TextRPG.Core` | `Assets/02_Script/Core` | 새 게임 규칙 엔진. 순수 C# |
| `TextRPG.Core.EditModeTests` | `Assets/02_Script/Tests/CoreEditMode` | Core 테스트 |
| `TextingRPG.Runtime` | `Assets/02_Script/Runtime` | 기존 게임 전체(UI, LLM, 저장, 턴 진행) |
| `TextingRPG.EditModeTests` | `Assets/02_Script/Tests/EditMode` | 기존 게임 테스트 |

```text
TextRPG.Core.EditModeTests  ->  TextRPG.Core  ->  (.NET 라이브러리만)

TextingRPG.EditModeTests    ->  TextingRPG.Runtime  ->  UnityEngine, TMP, DOTween, Newtonsoft.Json
```

두 묶음은 아직 연결되지 않았다. 기존 게임은 `TextRPG.Core`를 참조하지 않으며 동작도 바뀌지 않았다.

### 이름 구분

기존 코드에도 `TextingRPG.Core` 네임스페이스(`Runtime/Core` 폴더)가 있다. 새 엔진은 `TextRPG.Core`다.
기존 `Runtime/Core`는 Unity에 의존하는 이전 코드이므로 새 규칙을 추가하지 않는다.

## Core 규칙

1. `UnityEngine`, `UnityEditor`, 기존 게임 어셈블리, 외부 패키지를 참조하지 않는다.
2. 화면, 파일, 네트워크, 시간, 난수가 필요하면 Core가 인터페이스를 정의하고 바깥에서 구현을 넣는다.
3. Core는 테스트나 바깥 계층을 알지 못한다.

`TextRPG.Core.asmdef`의 설정이 이 규칙을 강제한다.

| 설정 | 값 | 효과 |
|---|---|---|
| `noEngineReferences` | `true` | Unity 엔진 참조 차단 |
| `references` | 비어 있음 | 다른 어셈블리 참조 없음 |
| `overrideReferences` + 빈 `precompiledReferences` | `true` | DOTween, Newtonsoft 같은 DLL의 자동 참조 차단 |
| `autoReferenced` | `false` | 명시적으로 참조한 어셈블리만 Core를 사용 |

`CoreAssemblyTests`가 설정과 컴파일 결과를 모두 검사하므로, 설정이 바뀌어 참조가 열리면 테스트가 실패한다.
Unity 에디터는 설치된 빌드 모듈의 DLL(`Unity.Android.*` 등)을 모든 어셈블리의 에디터 컴파일에 자동으로 넣는다.
그래서 설정 검사는 게임 빌드(Player) 구성을 기준으로 한다.

## 목표 의존 방향 (미구현)

```text
Presentation (Unity UI)  ─┐
                          ├─>  Application (턴 진행)  ─>  Core
Infrastructure (AI, 저장) ─┘
```

- 바깥 계층만 안쪽을 참조한다. 반대 방향과 순환 참조는 허용하지 않는다.
- Application, Infrastructure, Presentation 어셈블리는 실제 코드가 생기는 작업에서 추가한다.
- 기존 `TextingRPG.Runtime`은 한 번에 옮기지 않고 기능 단위로 점진적으로 연결한다.

## 현재 Core 내용

| 폴더 | 내용 |
|---|---|
| `Common` | `EntityId<T>`, `ScenarioId`, `PlaythroughId`, `Registry<T>`, `RiskLevel` |
| `Definitions` | `ScenarioDefinition`과 하위 정의. 작가가 만든 불변 데이터 |
| `State` | `GameState`, `GameStateFactory`. 플레이마다 따로 갖는 상태 |
| `Actions` | `ActionRequest`부터 `ActionResult`까지 플레이어 행동을 처리하는 단일 흐름 |

폴더 사이의 참조 방향은 `Actions -> State -> Definitions -> Common`이다. 타입별 설명은 [DATA_STRUCTURE.md](DATA_STRUCTURE.md)에 있다.

`RiskLevel`은 행동 위험도 `Safe`, `Dangerous`, `Reckless`다. 실패 결과의 위험성을 뜻하며 성공 확률을 직접 바꾸지 않는다.

`GameState`의 변경 메서드는 `internal`이다. Core 밖(AI, UI)에서는 상태를 읽을 수만 있다.

## 행동 처리 흐름

자유 입력과 선택지는 모두 `ActionRequest`가 되어 `ActionProcessor.Process`를 거친다.

```text
ActionRequest
   │  ActionValidator        형식·주체·지원 여부 검사 → IActionRule.Validate (행동별 검사)
   │                         통과하지 못하면 여기서 끝난다
   ▼
ActionPlan                   IActionRule.CreatePlan
   │  IActionJudge           판정이 필요할 때만 호출
   ▼
ActionResolution
   │  IActionExecutor        바꿀 내용을 정한다. 상태를 직접 바꾸지 않는다
   ▼
ActionExecution
   │  ActionProcessor        상태 변경을 최대 한 건 적용한다
   ▼
ActionResult
```

### 권한

- AI와 UI는 `ActionRequest`를 만들 뿐이다. 허용 여부, 난이도, 결과는 Core가 정한다.
- 이 흐름에서 상태를 바꾸는 곳은 `ActionProcessor`의 마지막 단계뿐이다. 그래서 중간에 오류가 나면 상태는 처음 그대로다.
- 규칙, 판정, 실행의 구현은 상태를 읽기만 해야 한다. Core 밖의 구현은 변경 메서드를 호출할 수 없지만, Core 안의 구현은 컴파일러가 막아 주지 않으므로 이 약속을 지켜야 한다.

### 후속 연결 지점

| 작업 | 연결할 곳 |
|---|---|
| TRPG-005 판정 | `IActionJudge` 구현. 2d6 공식 |
| TRPG-006 조건·효과 | `IActionRule`, `IActionExecutor` 구현. 여러 변경을 한 번에 적용하려면 `ActionExecution`을 확장한다 |
| TRPG-007 사건 | `IGameEvent`의 내용 |
| AI 연결 | 자유 입력을 해석해 `ActionRequest`를 만든다 |

위 인터페이스의 실제 구현은 아직 없고 테스트용 대역만 있다. 등록된 행동이 없으므로 지금은 모든 행동이 `UnsupportedAction`으로 거부된다.

## 테스트 실행

Unity의 **Window > General > Test Runner > EditMode**에서 전체를 실행한다.
