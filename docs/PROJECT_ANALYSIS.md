# TRPG-001 — 기존 프로젝트 분석

- **작성일:** 2026-12-20
- **기준:** `main` / `b53339c` + 당시 미커밋 변경(`FloatingMenuButton.cs`, `PlayScene.unity`, 프리팹 3개, `EditorBuildSettings.asset`, `TextingRPG.slnx`)
- **환경:** Unity 6000.3.10f1, URP, Newtonsoft.Json 3.2.1, DOTween Pro
- **방법:** 코드 읽기, Unity 씬 조회, EditMode 테스트 실행. Play 모드 실행과 실제 Gemini 호출은 하지 않았다.
- **비교 대상:** Notion "TextRPG — AI 협업 개발 허브"의 통합 기획 요약과 개발 범위

## 1. 요약

채팅 UI, Gemini 통신, 저장 입출력은 대부분 재사용할 수 있다. 게임 규칙을 처리하는 C# 엔진은 사실상 없다.
지금은 주사위 등급만 코드가 정하고 이야기, 자유 입력의 성패, 확정 사실, 엔딩은 AI가 정한다.
따라서 V0.1은 기존 코드를 고치는 일보다 **독립된 Core를 새로 만들고 기존 UI를 연결하는 일**에 가깝다.

착수 전에 [8장의 결정 사항](#8-결정이-필요한-사항)을 먼저 정해야 한다.

## 2. 폴더 구조

| 경로 | 내용 |
|---|---|
| `Assets/01_Scene/PlayScene.unity` | 빌드에 포함된 유일한 씬 |
| `Assets/02_Script/Runtime/Core` | 메시지, 주사위, 히스토리 자르기, 키워드, 로컬 키 읽기 |
| `Assets/02_Script/Runtime/LLM` | Provider 인터페이스, Gemini, Mock, 응답 타입 |
| `Assets/02_Script/Runtime/Systems` | 런타임 데이터, 프롬프트, 저장, 판정 문장, 오디오 |
| `Assets/02_Script/Runtime/UI` | 부트스트랩, 턴 진행, 채팅·메뉴 화면 |
| `Assets/02_Script/Tests/EditMode` | EditMode 테스트 8개 파일 |
| `Assets/04_Prefab` | 채팅, 메뉴, 설정 프리팹 |
| `Assets/05_Data/Keyword` | `DefaultKeywordSet.asset`(키워드 6개) |
| `docs/superpowers` | 기존 기능별 설계(`specs`)와 구현 계획(`plans`) |

`Assets/Dark UI`, `Assets/Plugins/Demigiant`, `Assets/TextMesh Pro`는 외부 에셋이다.

어셈블리는 `TextingRPG.Runtime`과 `TextingRPG.EditModeTests` 두 개다.
`Runtime` 하나에 모든 코드가 들어 있어 폴더 간 의존 방향을 컴파일러가 막아 주지 않는다.

## 3. 주요 클래스와 의존성

| 클래스 | 역할 |
|---|---|
| [`ChatBootstrap`](../Assets/02_Script/Runtime/UI/ChatBootstrap.cs) | 화면 전환, 객체 생성, 이벤트 연결 |
| [`ChatController`](../Assets/02_Script/Runtime/UI/ChatController.cs) | 턴 진행, 선택지 해석, 판정 호출, 저장, 엔딩, 성향 집계, 표시 문구 |
| [`DataManager`](../Assets/02_Script/Runtime/Systems/DataManager.cs) | 개요·사실·대화를 보관하는 씬 싱글턴 |
| [`PromptBuilder`](../Assets/02_Script/Runtime/Systems/PromptBuilder.cs) | 개요용·턴용 프롬프트 생성 |
| [`ILLMProvider`](../Assets/02_Script/Runtime/LLM/ILLMProvider.cs) | `GenerateStoryOutline`, `ContinueStory` |
| [`SaveSystem`](../Assets/02_Script/Runtime/Systems/SaveSystem.cs) | 진행 중 1개와 완료 히스토리의 JSON 파일 입출력 |
| [`ChatBubbleListView`](../Assets/02_Script/Runtime/UI/ChatBubbleListView.cs) | 말풍선 재생 큐, 입력 가능 상태 판단 |

### 실제 의존 방향

```text
UI      -> Core, LLM, Systems
LLM     -> Core, Systems        (ILLMProvider가 DataManager.StoryOutline을 사용)
Systems -> Core, LLM, UI        (GameSaveData가 Choice와 ChatController.Tally를, AudioManager가 ButtonHoverSound를 사용)
Core    -> UnityEngine          (Random, Mathf, ScriptableObject 등)
```

`LLM ↔ Systems`, `Systems ↔ UI`가 서로 참조한다. 이 상태로는 어셈블리를 나눌 수 없다.

- [`ILLMProvider.cs:9`](../Assets/02_Script/Runtime/LLM/ILLMProvider.cs): Provider 계약이 `MonoBehaviour` 내부 타입에 묶여 있다.
- [`GameSaveData.cs:17`](../Assets/02_Script/Runtime/Systems/GameSaveData.cs): 저장 형식이 UI 클래스의 내부 구조체를 쓴다.

## 4. 실행 흐름

### 시작

1. `ChatBootstrap.Start`가 로컬 파일에서 API 키를 읽는다. 키가 없으면 [메뉴 이벤트를 연결하기 전에 종료한다](../Assets/02_Script/Runtime/UI/ChatBootstrap.cs)(`ChatBootstrap.cs:35`).
2. 메인 메뉴 → 키워드 3개 선택 → 플레이어 이름 입력.
3. `GeminiProvider`와 `ChatController`를 생성하고 UI를 연결한다(`ChatBootstrap.cs:119`).
4. `BeginAdventure`가 AI에게 이야기 개요와 도입부를 요청한다(`ChatController.cs:95`).

### 한 턴

1. 입력이 직전 선택지 번호면 그 선택지로, 아니면 자유 입력으로 처리한다(`ChatController.cs:126`).
2. 플레이어 메시지를 히스토리에 추가한다(`ChatController.cs:131`).
3. 위험·무모 선택이면 2d6를 굴리고 연출을 재생한다. 안전 선택과 자유 입력은 굴리지 않는다(`ChatController.cs:140`).
4. 개요, 확정 사실, 최근 메시지 8개, 판정 문장으로 프롬프트를 만들어 AI를 호출한다(`ChatController.cs:192`).
5. 서술, NPC 대사, 새 사실, 다음 선택지를 반영한다.
6. 계속이면 현재 게임을 저장하고, 엔딩이면 히스토리로 옮긴 뒤 성향 평가를 보여준다(`ChatController.cs:235`).

"나가기"는 씬을 다시 불러온다(`FloatingMenuButton.cs:172`). `DataManager`와 화면 상태는 이때 초기화된다.

## 5. 기능별 분석

### 5.1 LLM 요청과 응답

- 기본 모델은 `gemini-3.5-flash-lite`이고 `ChatUI.prefab`의 인스펙터 값으로 바꿀 수 있다(`ChatBootstrap.cs:18`).
- `responseSchema`로 JSON 응답을 강제하고 직접 파싱한다.
- 턴 응답: `narration`, `npcLine`, `speakerName`, `newFacts`, `choices`, `isEnding`, `endingTone`, `offTopic`.
- 요청 타임아웃, 취소, 자동 재시도가 없다.
- `newFacts`는 중복 제거나 개수 제한 없이 쌓이고 매 턴 전부 프롬프트에 들어간다(`DataManager.cs:68`). 최대 120턴 동안 프롬프트가 계속 커질 수 있다.
- `MockLLMProvider`는 정해 둔 응답을 돌려주는 테스트용이다. 현재 사용하는 곳이 없고 게임에서 선택할 방법도 없다.

### 5.2 주사위

[`DiceRoll.cs`](../Assets/02_Script/Runtime/Core/DiceRoll.cs)는 2d6 합만으로 등급을 정한다. 능력치, 보정, 난이도는 없다.

| 등급 | 현재 "위험" | 현재 "무모" | 기획(합+능력치+보정-난이도) |
|---|---|---|---|
| 대성공 | 12 | 11~12 | 4 이상 |
| 성공 | 10~11 | 9~10 | 0~3 |
| 부분 성공 | 7~9 | 7~8 | -2~-1 |
| 실패 | 3~6 | 4~6 | -5~-3 |
| 대실패 | 2 | 2~3 | -6 이하 |

아래는 36가지 주사위 조합 중 각 등급이 나오는 수다. "실질 난이도"는 난이도에서 능력치와 보정을 뺀 값이다.

| 규칙 | 대성공 | 성공 | 부분 성공 | 실패 | 대실패 |
|---|---|---|---|---|---|
| 현재 위험 | 1 | 5 | 15 | 14 | 1 |
| 현재 무모 | 3 | 7 | 11 | 12 | 3 |
| 기획, 실질 난이도 6 | 6 | 20 | 7 | 3 | 0 |
| 기획, 실질 난이도 7 | 3 | 18 | 9 | 6 | 0 |
| 기획, 실질 난이도 8 | 1 | 14 | 11 | 9 | 1 |
| 기획, 실질 난이도 9 | 0 | 10 | 11 | 12 | 3 |
| 기획, 실질 난이도 10 | 0 | 6 | 9 | 15 | 6 |

- 실질 난이도가 7 이하면 대실패가, 9 이상이면 대성공이 나오지 않는다.
- 양쪽 폭이 모두 넓은 "무모"는 난이도 조절만으로 재현할 수 없다.

### 5.3 선택지

- AI가 매 턴 3~5개를 만들고 안전·위험·무모를 붙인다. 개수는 프롬프트로만 요청하고 코드에서 검증하지 않는다.
- 선택지에 고유 ID가 없고, 플레이어가 번호를 입력해 고른다(`ChatController.cs:301`).
- 선택지 목록도 대화 메시지로 저장되어 최근 메시지 8개 중 한 자리를 차지한다.

### 5.4 저장

- 위치는 `Application.persistentDataPath/saves`다. 진행 중 게임은 `current.json`, 완료 게임은 `history/`에 둔다.
- AI 응답을 성공적으로 처리한 뒤에만 저장한다. 판정 직후 앱을 끄면 그 주사위 결과는 남지 않는다.
- 저장 형식에 버전 번호가 없다.
- `LoadCurrent`와 `HasCurrent`는 테스트에서만 쓴다. "이어하기" 버튼은 비활성 상태다.
- 새 게임을 시작하면 기존 진행 저장을 경고 없이 덮어쓴다.

### 5.5 테스트

2026-12-20 Unity에서 EditMode 테스트를 실행해 **57개 모두 통과**했다.

| 대상 | 개수 |
|---|---|
| 주사위 등급·굴림 | 19 |
| 판정 문장 | 9 |
| 주사위 글리프 | 7 |
| Gemini 요청·응답 처리 | 7 |
| 저장 | 6 |
| 프롬프트 | 5 |
| 히스토리 자르기 | 3 |
| 키워드 에셋 | 1 |

`ChatController` 테스트는 없다. 이전 테스트 18개는 `f90a532`에서 파일째 삭제됐다.
PlayMode 테스트도 없어 화면과 턴 흐름은 자동으로 검증되지 않는다.

## 6. 재사용 범위

| 구분 | 대상 | 비고 |
|---|---|---|
| 그대로 사용 | `ChatBubble`, `DiceRollAnimation`, `FloatingMenuButton`, `SettingsPanel`, `AudioManager`, `HistoryWindow`, `DiceFaces` | 게임 규칙과 무관 |
| 연결부만 수정 | `ChatBubbleListView`, `ChatInputView`, `DiceRollOverlayView` | `ChatController` 타입에 직접 묶여 있음 |
| 일부 수정 | `SaveSystem` | 파일 입출력 유지, 저장 내용과 버전 교체 |
| 일부 수정 | `DiceRoll`, `DiceDirectionText` | 5단계 유지, 판정식 교체, 난수 주입 |
| 일부 수정 | `GeminiProvider`, `ILLMProvider` | 통신부 유지, 의도 분석·서술 계약으로 교체 |
| 일부 수정 | `ChatBootstrap` | Provider 선택, 시나리오 선택 추가 |
| 분해 후 교체 | `ChatController`, `DataManager`, `GameSaveData`, `PromptBuilder` | 엔진과 새 상태 모델로 책임 이동 |
| 결정 필요 | `KeywordIntroPanel`, `KeywordSet`, `StoryOutline` | 작가 시나리오에서 역할이 불분명함 |

### 기획 중 현재 없는 것

`ScenarioDefinition`, `GameState`, typed ID, Catalog/Registry, DTO/Mapper, `GameStateFactory`,
조건·효과·사건 처리, 능력치와 난이도, 엔진의 엔딩 판정, 중복 실행 방지.

과거의 `StoryGraph`, `PlayerState`, `EffectApplier`, 이벤트 시스템은 삭제되어 Git 이력에만 있다.

## 7. 리팩토링 위험과 발견한 결함

### 위험

1. **테스트 없는 중심 클래스:** `ChatController`가 책임 대부분을 가지고 있다. 분해하기 전에 현재 동작을 고정하는 테스트가 필요하다.
2. **순환 의존:** 3장의 참조를 끊어야 Core를 별도 어셈블리로 만들 수 있다.
3. **가려지는 오류:** Provider가 성공 콜백까지 `try`로 감싼다(`GeminiProvider.cs:172`). 게임 로직 예외도 "Failed to parse Gemini response"로 표시된다. 상태 일부가 바뀐 뒤 실패로 처리될 수도 있다.
4. **씬과 프리팹 연결:** UI 참조가 직렬화되어 있어 클래스나 필드를 옮기면 연결이 끊길 수 있다.
5. **저장 호환성:** 버전이 없어 형식을 바꾸면 기존 파일을 구분하기 어렵다.
6. **미커밋 변경:** 씬과 프리팹이 수정된 상태다. 작업 브랜치를 만들기 전에 정리해야 한다.

### 결함 (코드로 확인, 실행 재현은 하지 않음)

| 결함 | 원인 |
|---|---|
| 응답이 4초를 넘으면 입력이 다시 열리고, 이때 보낸 글이 사라진다 | 입력 상태가 응답 대기를 모른다(`ChatBubbleListView.cs:158`). 입력창을 먼저 비운 뒤(`ChatInputView.cs:34`) 컨트롤러가 전송을 무시한다(`ChatController.cs:123`) |
| 도입부가 오기 전이나 개요 생성이 실패한 뒤에도 턴을 시작할 수 있다 | `BeginAdventure`가 응답 대기 상태를 설정하지 않는다(`ChatController.cs:95`) |
| AI 호출 실패 후 다시 입력하면 메시지와 집계가 중복된다 | 호출 전에 추가한 메시지와 주사위 집계를 되돌리지 않는다(`ChatController.cs:253`) |

## 8. 결정이 필요한 사항

### 착수 전

1. **고정 시나리오의 자유도:** 예전 `StoryGraph`는 이야기가 "너무 정해진 틀 안에서만" 움직여 제거됐다([설계 기록](superpowers/specs/2026-08-25-remove-story-graph-design.md)). 작가 시나리오에서 같은 문제를 어떻게 피할 것인가?
2. **안전·위험·무모:** 없앨지, 난이도로 바꿀지, 별도 규칙으로 남길지.
3. **판정 수치:** 능력치·보정·난이도의 범위와 기본값. 극단 등급이 나오지 않는 구간을 허용할지.
4. **AI 호출 횟수:** 의도 분석과 서술을 나누면 턴당 2회가 된다. 현재 4초 전송 간격은 분당 15회 한도에 턴당 1회를 가정한다(`ChatBubbleListView.cs:26`).

### V0.1 설계 중

5. 키워드 선택, 이름 입력, 무관한 입력 처리, 120턴 제한, 성향 평가, `endingTone`의 유지 여부
6. AI가 실패하거나 잘못된 의도를 반환했을 때의 재시도와 상태 복구 규칙
7. V0.1에 기존 저장 기능을 연결할지, 기존 저장 파일을 버릴지 변환할지
8. Mock AI를 API 키 없이 선택하는 방법

### V1.0 전

9. 배포용 API 키 관리. 현재 `LocalSecrets`는 프로젝트 루트의 로컬 파일을 읽는 개발용 방식이다.
10. 이어하기와 여러 저장 슬롯의 지원 범위

### 명세 정리

- TRPG-001의 완료 기준, 작업 브랜치, Unity 테스트 담당이 적혀 있지 않다.
- 명세의 문서 경로는 `Docs/`지만 저장소는 `docs/`를 쓴다. 대소문자만 다른 폴더가 생기지 않도록 `docs/PROJECT_ANALYSIS.md`로 작성했다.

## 9. 권장 순서 (제안)

1. 미커밋 변경을 정리하고 작업 브랜치를 만든다.
2. 8장 1~4번을 결정한다.
3. 현재 `ChatController`의 턴, 실패, 엔딩 동작을 테스트로 고정한다.
4. `UnityEngine`을 참조하지 않는 Core 어셈블리를 만들고 판정, 상태, 조건, 효과, 엔딩을 테스트와 함께 구현한다.
5. JSON 시나리오 1개와 Mock AI로 시작부터 엔딩까지 실행한다.
6. 기존 채팅 UI를 새 엔진에 연결하고, 7장의 입력 결함을 함께 해결한다.
7. Gemini를 의도 분석과 서술 계약에 맞춰 연결한다.

## 10. 결과 보고

| 항목 | 내용 |
|---|---|
| Task ID | TRPG-001 |
| 변경 파일 | `docs/PROJECT_ANALYSIS.md`(신규) |
| 구현 내용 | 기존 프로젝트 분석 문서. 소스 변경 없음 |
| 테스트 | EditMode 57개 통과. Play 모드 미실행 |
| 미해결 문제 | 7장 결함 3건, 8장 결정 사항 |
| 설계 차이 | 문서 경로를 `Docs/`에서 `docs/`로 변경 |
| 커밋 해시 | 없음(미커밋) |
| 검토 요청 | 8장 1~4번 결정, 6장 재사용 범위 확인 |
