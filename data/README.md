# data — DICE BREAKER 게임 데이터

스테이지별 보스 밸런스와 아이템 정보를 C# 코드와 분리하여 관리하는 폴더이다. 게임을 처음 설계할 때부터 JSON을 사용하도록 구성하였으며, 이후 과제 3의 `v1` · `v2` 브랜치에서 공통 코드는 유지하고 이 폴더의 데이터만 변경하여 비교한다.

## 1. 파일 구성

| 파일 | 하는 일 |
| --- | --- |
| `stages.json` | 전체 목표 플레이 타임과 스테이지별 보스 체력, 공격력, 보상 및 목표 시간. 게임에서 직접 읽는다. |
| `items.json` | 아이템 11종의 식별자, 이름, 가격 및 설명. 게임에서 직접 읽는다. |
| `stages-plan.csv` | 엑셀 등에서 확인하거나 수정할 수 있는 스테이지별 밸런스 계획표. 게임에서 직접 읽지는 않는다. |

## 2. 스테이지 데이터

| JSON 키 | C# 속성 | 뜻 |
| --- | --- | --- |
| `targetMinutes` | `StageTable.TargetMinutes` | 전체 목표 플레이 타임(분) |
| `stages` | `StageTable.Stages` | 스테이지 목록 |
| `stage` | `StageDef.Stage` | 스테이지 번호(1~5) |
| `name` | `StageDef.Name` | 보스 이름 |
| `targetSeconds` | `StageDef.TargetSeconds` | 해당 스테이지 목표 시간(초) |
| `hp` | `StageDef.Hp` | 보스 체력 |
| `attack` | `StageDef.Attack` | 보스 일반 공격력 |
| `chargeAttack` | `StageDef.ChargeAttack` | 보스 강공격력 |
| `reward` | `StageDef.Reward` | 보스 처치 보상 골드 |

현재 기준 버전의 첫 두 스테이지 데이터는 다음과 같다(전체 파일 중 일부 발췌).

```json
{
  "targetMinutes": 15,
  "stages": [
    { "stage": 1, "name": "해골 경비병", "targetSeconds": 120, "hp": 220, "attack": 12, "chargeAttack": 26, "reward": 100 },
    { "stage": 2, "name": "철갑 골렘", "targetSeconds": 150, "hp": 300, "attack": 15, "chargeAttack": 32, "reward": 130 }
  ]
}
```

실제 `stages.json`은 반드시 5개 스테이지를 포함해야 한다. 위 예시는 설명용 발췌이므로 그대로 덮어쓰면 검증에 실패한다.

| 스테이지 | 보스 | 목표 시간(초) | HP | 일반 공격 | 강공격 | 보상 골드 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 해골 경비병 | 120 | 220 | 12 | 26 | 100 |
| 2 | 철갑 골렘 | 150 | 300 | 15 | 32 | 130 |
| 3 | 심연의 마법사 | 180 | 380 | 18 | 38 | 160 |
| 4 | 핏빛 기사 | 210 | 460 | 21 | 44 | 190 |
| 5 | 주사위의 군주 | 240 | 540 | 24 | 50 | 220 |
| **합계** | | **900** | | | | |

목표 시간은 전투의 제한 시간이 아니라 실제 측정값과 비교하기 위한 계획값이다.

## 3. 아이템 데이터

| JSON 키 | C# 속성 | 뜻 |
| --- | --- | --- |
| `id` | `ItemDef.Id` | `ItemId` 열거형에 대응하는 아이템 식별자 |
| `name` | `ItemDef.Name` | 화면에 표시되는 이름 |
| `price` | `ItemDef.Price` | 상점 구매 가격 |
| `description` | `ItemDef.Description` | 아이템 효과 설명 |

예시 (`items.json`에서 한 항목 발췌):

```json
{
  "id": "Double",
  "name": "묻고 더블로",
  "price": 65,
  "description": "최종 공격 피해 2배"
}
```

가격은 JSON으로 조정할 수 있지만, 실제 아이템 효과와 배율은 `Rules.cs`의 전투 규칙에 구현되어 있다. 설명 문자열만 수정해도 실제 효과가 변경되는 것은 아니다.

## 4. 프로젝트 연결

`DiceBreaker.csproj`에 다음 설정이 이미 적용되어 있다.

```xml
<ItemGroup>
  <None Include="../data/*.json" Link="data/%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

`data/` 폴더는 `DiceBreaker.sln`과 같은 위치에 있으며, 빌드하면 JSON 파일이 `DiceBreaker/bin/Debug/net9.0/data/` 등 실행 폴더로 복사된다. 배포 시에도 실행 파일과 함께 `data/` 폴더를 유지한다.

## 5. 데이터를 읽는 코드

- [`Program.cs`](../DiceBreaker/Program.cs): 프로그램 시작 시 `GameData.Load()`를 호출한다. 오류가 발생하면 `실행 오류: ...`를 출력하고 종료 코드 1을 설정한다.
- [`GameData.cs`](../DiceBreaker/GameData.cs): 실행 폴더의 두 JSON 파일을 읽고 `StageTable`, `StageDef`, `ItemDef`로 역직렬화한 뒤 검증한다.
- [`Rules.cs`](../DiceBreaker/Rules.cs): `BattleSystem.Stage`를 통해 현재 스테이지 데이터를 조회하고 전투, 보상 및 아이템 구매에 사용한다.
- [`GameApp.cs`](../DiceBreaker/GameApp.cs): 보스 및 상점·인벤토리 정보를 화면에 표시한다.

실제 데이터 로딩 코드의 핵심 부분 (`GameData.Load()` 발췌):

```csharp
T Read<T>(string name) where T : class =>
    JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"data",name)),Options)
    ?? throw new InvalidDataException(name);
Table=Read<StageTable>("stages.json");
Items=Read<List<ItemDef>>("items.json");
```

`GameData.Stage(int index)`는 0부터 시작하는 목록 인덱스를 받는다. JSON의 `stage` 번호는 1부터 시작한다.

### 데이터 검증 조건

- 스테이지는 정확히 5개이고 `stage` 번호는 순서대로 1~5이다.
- `targetMinutes`, 각 `targetSeconds`, `hp`, `attack`, `chargeAttack`은 양수이다. `reward`는 0 이상이다.
- `targetSeconds`의 합은 `targetMinutes` × 60과 일치한다.
- 아이템은 `ItemId`의 개수(현재 11개)와 일치하고 ID가 중복되지 않으며 정의된 열거형 값이어야 한다. 가격은 양수이고 이름은 공백이 아니어야 한다.
- 알 수 없는 JSON 키는 `UnmappedMemberHandling.Disallow` 설정에 의해 오류로 처리된다. JSON 형식 오류, 파일 누락 및 위 검증 조건 위반은 정상 실행을 중단시킨다.

## 6. 데이터 수정 및 확인 방법

1. 저장소 최상위 `data/`의 JSON 파일을 수정한다. 빌드 폴더의 복사본을 직접 수정하지 않는다.
2. 키 이름은 영어 camelCase로 유지하고 JSON에 주석을 넣지 않는다. 새 키를 추가하려면 대응하는 C# 클래스에도 속성을 추가해야 하므로, 데이터만 비교하는 브랜치에서는 기존 키를 사용한다.
3. `stages.json`을 변경했다면 `stages-plan.csv`도 동일한 수치로 갱신한다.
4. 솔루션 최상위 폴더에서 다음 명령을 실행한다.

```bash
dotnet build
dotnet run --project DiceBreaker -- --self-test
```

5. Windows에서 실제 게임을 실행하여 변경된 보스 수치, 상점 가격, 스테이지 진행 및 플레이 시간을 확인한다.

## 7. 기준 버전 및 브랜치 비교

현재 데이터의 목표 시간은 총 15분이다. 확인된 최초 플레이 시간은 14분 14초(1회 클리어)이며, 반복 측정 평균 및 구간별 실측 시간은 아직 확정되지 않았다.

`main`에서는 현재 기본 게임의 밸런스를 유지한다. 이후 `v1`과 `v2`는 같은 C# 코드를 사용하고 `data/`의 보스 체력, 공격력, 보상 또는 아이템 가격 등 기존 값만 조정하여 비교한다. 추정 수치나 AI 시뮬레이션 결과를 실제 플레이 기록으로 대체하지 않는다.

상세 분석 및 측정 기록은 [플레이 타임과 데이터](../docs/2-playtime-data.md)에서 관리한다.
