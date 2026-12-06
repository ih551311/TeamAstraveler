# Astraveler 제작 내용 정리

달 기지 탈출 3D 복셀 게임. 기지의 방 7개에서 글자를 모아 암호를 풀면 끝난다. 산소가 계속 줄고, 바깥에서 적과 싸운다.
(코드 위치는 `Assets/Scripts/` 아래 폴더 기준)

## 코딩으로 구현한 기능

| 영역 | 기능 | 코드 위치 |
|---|---|---|
| 플레이어 | 이동(걷기·달리기), 점프, 중력 | `GravityPlayerController`, `PlayerStatus` |
| 카메라 | 1인칭·3인칭 전환, 벽에 닿으면 카메라 당김, 어깨 너머 시점 | `ThirdPersonCamera`, `Battle/FirstPersonView`, `Battle/ShoulderCameraOffset` |
| 전투 | 근접 공격(공격 중 느린 이동, 카메라 방향으로 휘두름), 투사체 | `Battle/BattlePlayer`, `Battle/BattleProjectile` |
| 타격감 | 맞으면 잠깐 멈춤, 화면 흔들림, 복셀 불꽃 | `Battle/HitFeel`, `Battle/HitSpark` |
| 적 | 플레이어를 쫓아와 공격, 원거리 공격, 스폰, 처치 시 재료 드롭 | `Battle/BattleEnemy`, `Battle/BattleSpawner`, `Battle/EnemyProjectile`, `Battle/ResourceDrop`, `Enemy/*` |
| 생존 | 체력·산소, 기지에서 멀수록 산소가 빨리 닳음, 산소 부족 안내 | `Battle/OxygenSystem`, `Battle/OxygenNotice`, `PlayerSliderUpdate` |
| 아이템 | 핫바(무기 교체), Tab 인벤토리, 줍기 | `Hotbar`, `InventoryScreen`, `PickupItem`, `Battle/PickupToast` |
| 제작 | 제작대에서 재료로 소비 아이템·방 열쇠 제작 | `Crafting/*` |
| 기지 | 열쇠를 들면 열리는 문, 자동 미닫이 정문, 정문 통과 화면 가림 | `Door`, `Battle/BaseGate`, `Battle/GateFade`, `Battle/BaseInteriorZone` |
| 퍼즐 | 방마다 글자 조각 수집, 7칸에 맞춰 암호 풀기 | `Puzzle/*`, `Battle/CipherPuzzle` |
| 지도 | 모니터 지도, 가 본 곳만 밝혀지는 안개, 화면 위 기지 방향·거리 표시 | `Battle/MapView`, `Battle/MapFog`, `Battle/BaseCompass`, `Battle/MonitorMenu` |
| 저장 | 자동 저장, 이어하기, 새로 시작 | `Puzzle/ProgressSaver` |
| 화면 | 타이틀, 로딩, 일시정지, 옵션, 튜토리얼 | `TitleMenu/*`, `Loading/*`, `Options/*`, `Tutorial/*` |
| 소리 | 효과음 재생, 발소리, 씬 배경음 | `Audio/*` |
| 도구 | 씬·UI 자동 생성, 효과음 생성 | `Assets/Editor/*` |

## 직접 만든 것
- 적 캐릭터와 아이템 모델

## 외부 에셋
- 효과음: RPG Essentials, Door/Cabinet/Locker Sound Pack, 직접 구운 소리
- 출처와 라이선스는 `docs/ASSET_LICENSES.md`에 기록

## 참고
- 산소·적 수치는 `docs/BALANCE.md`
- 이 문서는 커밋 기록과 코드 구조로 정리했다. 기획 단계에서 누가 무엇을 했는지는 담지 못했다.
