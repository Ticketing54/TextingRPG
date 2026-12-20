# 핵심 데이터 구조

`TextRPG.Core`의 정의 데이터, 플레이 상태, ID, Registry, 행동 처리 타입을 설명한다.
어셈블리 구조와 의존 규칙은 [ARCHITECTURE.md](ARCHITECTURE.md)에 있다.

## 한눈에 보기

```text
ScenarioDefinition (불변, 시나리오마다 하나)
├─ Identity: ScenarioIdentity        ScenarioId, Key, Version, SchemaVersion
├─ Metadata: ScenarioMetadata        Title
├─ Stats:    IReadOnlyRegistry<StatDefinition>
├─ Presets:  IReadOnlyRegistry<CharacterPresetDefinition>
└─ InitialState: InitialStateDefinition   모든 능력치의 공통 초기값
        │
        │  GameStateFactory.Create(scenario, presetId)
        ▼
GameState (가변, 플레이마다 하나)
   PlaythroughId, ScenarioId, ScenarioVersion, PresetId, Stats
```

| 폴더 | 네임스페이스 | 내용 |
|---|---|---|
| `Core/Common` | `TextRPG.Core` | ID, Registry, `RiskLevel` |
| `Core/Definitions` | `TextRPG.Core.Definitions` | 작가가 정의하는 불변 데이터 |
| `Core/State` | `TextRPG.Core.State` | 플레이 중 바뀌는 상태와 생성 |
| `Core/Actions` | `TextRPG.Core.Actions` | 행동 요청, 검증, 계획, 결과 |

`Actions`는 `State`를, `State`는 `Definitions`를, `Definitions`는 `Common`을 참조한다. 반대 방향은 없다.

## ID

| 타입 | 가리키는 대상 |
|---|---|
| `EntityId<T>` | 시나리오 안의 정의 한 건. 예: `EntityId<StatDefinition>` |
| `ScenarioId` | 시나리오. 버전이 올라가도 그대로다 |
| `PlaythroughId` | 플레이 한 판. `PlaythroughId.New()`로 만든다 |
| `ActionId` | 행동 요청 하나. 추적용이며 중복 처리를 막지는 않는다 |

- 모두 GUID를 감싼 `readonly struct`이며 값으로 비교한다.
- `T`가 다르면 다른 타입이라 서로 대입하거나 `==`로 비교하는 코드는 컴파일되지 않는다.
- 생성자는 빈 GUID를 거부한다. C# 구조체의 `default` 값은 막을 수 없어서, 정의와 Registry가 `default` ID를 받으면 거부한다.
- `Key`와 `DisplayName`은 사람이 읽는 이름이다. 데이터끼리 참조할 때는 항상 ID를 쓴다.
- `Key`는 같은 시나리오의 같은 종류 안에서 겹칠 수 없다. 종류가 다르면(능력치와 프리셋) 같은 `Key`를 써도 된다.
- `Key`는 문자 그대로 비교한다(`StringComparer.Ordinal`). 대소문자나 앞뒤 공백이 다르면 다른 `Key`다. 비어 있거나 공백뿐인 `Key`는 거부한다.

## Registry

`Registry<T>`는 ID로 정의를 찾는 읽기 전용 목록이다. 전역이 아니며 `ScenarioDefinition`이 소유한다.

| 메서드 | 없는 ID일 때 |
|---|---|
| `Contains` | `false` |
| `TryGet` | `false`, 결과는 `null` |
| `GetRequired` | `KeyNotFoundException` |
| `GetAll` | 해당 없음. 등록 순서대로 반환 |

중복 ID, 중복 `Key`, 빈 ID, `null` 항목이 있으면 생성할 때 `ArgumentException`이 발생한다.

## 정의 데이터

- 생성자에서 모든 검사를 끝낸다. 따라서 존재하는 `ScenarioDefinition`은 항상 유효하다.
- 입력 컬렉션은 복사해서 보관하고, 읽기 전용 형태로만 내보낸다.
- 능력치 범위는 능력치마다 정하며 기본값은 0~5다.

`ScenarioDefinition`이 거부하는 경우:

- 공통 초기 상태에 값이 빠진 능력치가 있다.
- 공통 초기 상태나 프리셋이 정의되지 않은 능력치를 참조한다.
- 초기값이 능력치 범위를 벗어난다.
- 프리셋이 하나도 없다.

### 초기 능력치 결정

`InitialState`가 모든 능력치의 공통값을 갖고, 프리셋은 **다른 값만** `StatOverrides`에 적는다.
프리셋에 없는 능력치는 공통값을 쓴다.

## 플레이 상태

- `GameState`는 `GameStateFactory`로만 만든다. 만들 때마다 `PlaythroughId`가 새로 생기고 능력치도 따로 복사된다.
- 시나리오와 프리셋은 ID로 가리킨다. 능력치 변경을 검사하려고 불변인 능력치 Registry만 내부에서 참조한다.
- 밖에서는 읽기만 할 수 있다. 변경 메서드(`SetStat`)는 `internal`이라 AI와 UI 어셈블리에서 호출할 수 없다.
- `SetStat`은 정의된 능력치인지, 값이 범위 안인지 검사한다. 어긋나면 예외를 던지고 상태는 그대로 둔다. 값을 범위에 맞춰 자르지 않는다.
- 상태를 바꾸는 담당 시스템(StatSystem)은 후속 작업에서 Core 안에 만들고, 그쪽에서도 같은 검사를 한다.
- 테스트 어셈블리만 `InternalsVisibleTo`로 변경 메서드에 접근한다.

## 행동 처리 타입

모두 불변이다. 처리 순서와 권한은 [ARCHITECTURE.md](ARCHITECTURE.md#행동-처리-흐름)에 있다.

| 타입 | 내용 |
|---|---|
| `ActionRequest` | `ActionId`, 입력 출처, 주체, 행동 종류, 원문, 대상(선택), 파라미터(선택) |
| `ActionValidation` | `Valid`, `Clarify`, `Invalid`와 오류 코드 |
| `ActionPlan` | 요청, 예정 시간, 판정 정보 `ActionCheck`(판정이 없으면 `null`) |
| `ActionCheck` | 능력치 ID와 값, 난이도(5~19, 기본 10), 상황 보정(-3~+3), `RiskLevel` |
| `ActionResolution` | 판정 등급 `CheckOutcome`(판정이 없으면 `null`)과 성공 여부 |
| `ActionExecution` | 적용 전 결과. 상태 변경 요청 최대 한 건, 사건, 종료 여부 |
| `ActionResult` | `ActionId`, 처리 상태, 오류, 계획, 판정, 적용된 변경, 사건, 종료 여부 |

- **주체:** 지금은 플레이어만 행동하므로 `PlaythroughId`로 식별한다. 현재 `GameState`의 것과 다르면 거부한다.
- **대상:** `ActionTarget`은 어떤 정의의 ID든 담을 수 있고, 넣은 종류의 ID로만 꺼낼 수 있다.
- **파라미터:** 행동마다 `IActionParameters`를 구현한 불변 타입을 만들고, 그 행동의 규칙이 타입을 확인한다.
- **능력치 값:** `ActionCheck`가 계획을 세울 때 상태에서 직접 읽어 보관한다.

### 처리 상태

| `ActionStatus` | 의미 |
|---|---|
| `Completed` | 끝까지 처리했다. **판정에 실패한 행동도 여기에 속한다** |
| `NeedsClarification` | 정보가 부족해 플레이어에게 되물어야 한다 |
| `Rejected` | 검증에서 거부했다 |
| `SystemError` | 처리 중 예외가 났다. 원래 예외는 `Exception`에 있고 상태는 바뀌지 않았다 |

`request`나 `state`가 `null`이면 호출한 코드의 잘못이므로 결과로 돌려주지 않고 예외를 던진다.

## 설계 선택

| 선택 | 이유 |
|---|---|
| 행동 종류는 enum이 아닌 `ActionKind`(문자열 이름) | 새 행동을 추가할 때 공통 타입을 고치지 않고 규칙만 등록한다 |
| 잘못된 요청도 `ActionRequest`로 만들 수 있음 | AI가 만든 잘못된 요청을 예외가 아니라 오류 코드로 돌려준다 |
| 부분 성공은 `Succeeded = true` | 대가가 있어도 목적은 이룬 것으로 본다. 세부 차이는 `CheckOutcome`으로 구분한다 |
| 잘못된 데이터는 예외로 거부 | 잘못된 정의로 게임이 시작되지 않게 한다. 첫 오류에서 멈추며, 여러 오류를 한 번에 보고하는 일은 향후 `ScenarioValidator`가 맡는다 |
| `record` 대신 일반 클래스 | Unity에서 `init` 속성을 쓰려면 별도 보조 타입이 필요하다. get 전용 속성으로 충분하다 |
| `ScenarioId`, `PlaythroughId`를 `EntityId<T>`와 분리 | Registry에 담기는 정의가 아니라서 별도 타입으로 둔다 |
| 없는 ID는 `KeyNotFoundException`, 잘못된 입력은 `ArgumentException` | .NET 표준 예외로 원인을 구분한다 |

## 아직 없는 것

JSON 로딩과 DTO/Mapper, 저장, 실제 행동 종류와 판정, 조건, 효과, 사건, 나머지 정의 모듈.
