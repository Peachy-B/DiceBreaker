# data — DICE BREAKER 게임 데이터

스테이지별 보스 능력치와 아이템 정보를 C# 코드와 분리하여 관리한다. 현재 `main`은 최종 선정 버전 `v3`를 병합한 상태이다. `v1`·`v2`는 데이터 중심의 밸런스 비교 버전이며, `v3`에서는 데이터와 일부 아이템 효과 처리 코드도 수정하였다.

## 1. 파일 구성

| 파일 | 하는 일 |
| --- | --- |
| `stages.json` | 스테이지별 보스 체력, 공격력, 보상 및 초기 목표 시간. 게임에서 직접 읽는다. |
| `items.json` | 아이템 11종의 ID, 이름, 가격 및 설명. 게임에서 직접 읽는다. |
| `stages-plan.csv` | 현재 v3 JSON과 동일한 스테이지 수치를 정리한 엑셀용 계획표. 게임에서 직접 읽지 않는다. |

## 2. 스테이지 데이터

| JSON 키 | C# 속성 | 뜻 |
| --- | --- | --- |
| `targetMinutes` | `StageTable.TargetMinutes` | 초기 전체 목표 시간(분) |
| `stages` | `StageTable.Stages` | 스테이지 목록 |
| `stage` | `StageDef.Stage` | 스테이지 번호(1~5) |
| `name` | `StageDef.Name` | 보스 이름 |
| `targetSeconds` | `StageDef.TargetSeconds` | 초기 구간별 목표 시간(초) |
| `hp` | `StageDef.Hp` | 보스 체력 |
| `attack` | `StageDef.Attack` | 보스 일반 공격력 |
| `chargeAttack` | `StageDef.ChargeAttack` | 보스 강공격력 |
| `reward` | `StageDef.Reward` | 보스 처치 보상 골드 |

최종 v3 데이터 중 첫 두 스테이지 발췌:

```json
{
  "targetMinutes": 15,
  "stages": [
    { "stage": 1, "name": "해골 경비병", "targetSeconds": 120, "hp": 240, "attack": 10, "chargeAttack": 20, "reward": 100 },
    { "stage": 2, "name": "철갑 골렘", "targetSeconds": 150, "hp": 280, "attack": 12, "chargeAttack": 25, "reward": 130 }
  ]
}
```

실제 `stages.json`에는 정확히 5개 스테이지가 필요하다. 위 발췌본으로 전체 파일을 덮어쓰면 검증에 실패한다.

| 스테이지 | 보스 | 초기 목표 시간(초) | HP | 일반 공격 | 강공격 | 보상 골드 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 해골 경비병 | 120 | 240 | 10 | 20 | 100 |
| 2 | 철갑 골렘 | 150 | 280 | 12 | 25 | 130 |
| 3 | 심연의 마법사 | 180 | 380 | 15 | 30 | 160 |
| 4 | 핏빛 기사 | 210 | 480 | 17 | 35 | 190 |
| 5 | 주사위의 군주 | 240 | 600 | 20 | 40 | 220 |
| **합계** | | **900** | **1980** | | | |

JSON의 15분(900초)은 초기 비교 기준으로 유지한 계획값이다. 제한 시간이 아니며 실제 전투 시간을 강제하지 않는다. 최종 평가 목표는 5~10분이다.

## 3. 아이템 데이터

| JSON 키 | C# 속성 | 뜻 |
| --- | --- | --- |
| `id` | `ItemDef.Id` | `ItemId` 열거형에 대응하는 식별자 |
| `name` | `ItemDef.Name` | 화면 표시 이름 |
| `price` | `ItemDef.Price` | 상점 구매 가격 |
| `description` | `ItemDef.Description` | 아이템 효과 설명 |

예시 (`items.json`의 v3 항목 발췌):

```json
{
  "id": "Double",
  "name": "묻고 더블로",
  "price": 80,
  "description": "최종 공격 피해 2배"
}
```

| 아이템 | v3 가격(G) | 효과 |
| --- | ---: | --- |
| 깨진 주사위 | 50 | 적용 족보 한 단계 상승 (최대 야추) |
| 묻고 더블로 | 80 | 정수 공격 점수 2배 (방어 점수 유지) |
| 모포 깔기 | 20 | 이번 턴 이후 굴리기에서 1 제외 |
| 탑과 바텀 | 45 | 공격과 방어막 동시 적용 |
| 타임 스토뿌 | 20 | 이번 보스 반격 생략 |
| 든든한 국밥 | 25 | 최대 HP의 30% 회복 |
| 대물 주사위 | 30 | 선택한 주사위 눈금을 6으로 변경 |
| 판 엎기 | 20 | 기회 소모 없이 전체 리롤 |
| 밑장 빼기 | 20 | 임의 눈금 공개 후 원하는 주사위 교체 |
| 양자역학 주사위 | 35 | 두 후보 중 높은 족보 우선, 동률이면 높은 점수 우선 |
| 핏빛 주사위 | 55 | 실제 보스 HP 감소량의 100% 회복 (최대 HP 제한) |

가격은 JSON에서 조정한다. 실제 아이템 효과와 족보 배율은 `Rules.cs`에서 구현하므로 설명 문자열만 변경해도 실제 효과는 바뀌지 않는다.

## 4. 프로젝트 연결

`DiceBreaker/DiceBreaker.csproj`에는 다음 설정이 적용되어 있다.

```xml
<ItemGroup>
  <None Include="../data/*.json" Link="data/%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

`data/`는 솔루션과 같은 위치에 있다. 빌드하면 JSON이 `DiceBreaker/bin/Debug/net9.0/data/` 등 실행 폴더로 복사된다. 배포 시 실행 파일과 함께 `data/` 폴더를 유지한다.

## 5. 데이터를 읽는 코드

- [`Program.cs`](../DiceBreaker/Program.cs): 시작 시 `GameData.Load()`를 호출한다. 오류 발생 시 `실행 오류: ...`를 출력하고 종료 코드 1을 설정한다.
- [`GameData.cs`](../DiceBreaker/GameData.cs): 실행 폴더의 JSON 두 파일을 읽고 역직렬화 및 검증을 수행한다.
- [`Rules.cs`](../DiceBreaker/Rules.cs): `BattleSystem.Stage`로 현재 스테이지 데이터를 조회하고 전투, 보상 및 아이템 구매에 사용한다.
- [`GameApp.cs`](../DiceBreaker/GameApp.cs): 보스와 상점·인벤토리 정보를 표시한다.

`GameData.Load()`의 핵심 코드:

```csharp
T Read<T>(string name) where T : class => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"data",name)),Options) ?? throw new InvalidDataException(name);
Table=Read<StageTable>("stages.json"); Items=Read<List<ItemDef>>("items.json");
```

`GameData.Stage(int index)`는 0부터 시작하는 목록 인덱스를 사용한다. JSON의 `stage`는 1부터 시작한다.

### 데이터 검증 조건

- 스테이지는 정확히 5개이며 `stage`는 순서대로 1~5이다.
- `targetMinutes`, 각 `targetSeconds`, `hp`, `attack`, `chargeAttack`은 양수이며 `reward`는 0 이상이다.
- `targetSeconds` 합계는 `targetMinutes` × 60과 일치한다.
- 아이템 수는 `ItemId`의 개수(11개)와 같아야 한다. ID는 중복되지 않고 정의된 값이어야 하며 가격은 양수, 이름은 공백이 아니어야 한다.
- 알 수 없는 JSON 키는 `UnmappedMemberHandling.Disallow`로 오류 처리한다. 파일 누락, JSON 오류 및 검증 조건 위반은 실행을 중단시킨다.

## 6. 데이터 수정 및 확인 방법

1. 저장소 최상위 `data/`의 JSON을 수정한다. 빌드 폴더의 복사본은 직접 수정하지 않는다.
2. 기존 camelCase 키를 사용하고 JSON에 주석을 넣지 않는다. 새 키를 추가하려면 대응하는 C# 속성도 추가해야 한다.
3. 스테이지 수치 변경 시 `stages-plan.csv`도 동일하게 갱신한다.
4. 저장소 최상위 폴더에서 다음 명령을 실행한다.

```powershell
dotnet build
dotnet run --project DiceBreaker/DiceBreaker.csproj -- --self-test
```

5. Windows에서 실제 게임을 실행해 변경된 보스 수치, 상점 가격과 플레이 시간을 확인한다.

## 7. 기준 버전 및 브랜치 비교

| 버전 | 변경 방향 |
| --- | --- |
| 초기 main | 기본 게임 및 초기 밸런스 |
| v1 | 보스 체력 및 공격력 조정 |
| v2 | v1의 보스 체력을 유지하고 공격력 강화 |
| v3 (최종 main) | 보스 수치 완화, 아이템 가격 및 일부 효과 개선 |

v1·v2는 공통 게임 규칙 아래 스테이지 데이터를 비교한 버전이다. v3는 아이템 효과 처리, 화면 표시 및 자체 테스트 코드도 변경한 종합 개선 버전이다.

초기 목표 15분을 비교 기준으로 유지하되 최종 목표는 5~10분으로 변경하였다. 제작자의 v3 실측 기록은 07:44, 07:15, 06:07이며 평균 07:02, 3회 모두 클리어이다. 일반 사용자 전체의 클리어율과 아이템 미사용 클리어율은 검증하지 않았다.

상세 기록: [플레이 타임과 데이터](../docs/2-playtime-data.md) · [브랜치별 비교](../docs/3-branch-compare.md).
