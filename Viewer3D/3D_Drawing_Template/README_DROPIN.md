# TP2 3D IO 뷰어 — 데이터 드롭인 가이드

type3(KEMCO)의 3D IO 뷰어 **프레임워크만** TP2로 이식되었습니다.
웹 엔진(`Viewer3D/viewer.js`, `lib/…`)과 C# 플러밍(`Controls/Dio3DViewer`, `Services/Dio3D*`,
`Page3DIO`)은 그대로 동작하지만, **실제 3D 형상·센서 좌표는 TP2 장비 전용 데이터**라
아래 파일들을 준비해 넣어야 화면에 모델과 IO 마커가 표시됩니다.
데이터가 없으면 뷰어는 "3D 모델 미구성 …" 안내만 표시합니다(정상).

## 어디에 넣나

호기별 폴더:
```
<실행폴더>\SRM{호기번호}\3D_Drawing\
```
또는 `Config\Config.ini` 의 `[PATH] 3D_DrawingRoot=` 로 bin 밖 경로를 지정할 수 있습니다
(디버그/Clean 리빌드로 CAD가 지워지지 않게 하려면 이 방법 권장).

앱이 최초 실행 시 이 템플릿 폴더의 정의 파일을 `SRM{n}\3D_Drawing\` 으로 시드합니다.
(STP·GLB 등 대용량 CAD는 자동 복사하지 않으니 직접 넣으세요.)

## 넣을 파일

```
SRM{n}\3D_Drawing\
├─ assemblies.json                     # 어셈블리 카탈로그 (필수)
├─ srm_overview.glb                    # 전체 개요 모델 (선택)
├─ SRM_3D.pdf                          # 외부 뷰어용 3D PDF (선택)
└─ assemblies\
   └─ <AssyId>\
      ├─ <model>.glb                   # 표시용 형상 (사전 제작, ≤70MB)
      └─ io_manifest.json              # 센서 signalKey → 3D 좌표
```

### 1) assemblies.json
`assemblies.example.json` 을 복사해 수정하세요. 각 어셈블리 항목:

| 필드 | 의미 |
|---|---|
| `id` | 어셈블리 식별자 (뷰어 버튼/enterAssy 키) |
| `label` | 화면 표시명 |
| `detailModel` | 표시 GLB 경로 (3D_Drawing 폴더 기준 상대경로) |
| `ioManifest` | io_manifest.json 경로 (생략 시 detailModel 폴더의 io_manifest.json) |
| `camera` | `{ "pos": [x,y,z], "target": [x,y,z] }` 초기 카메라 |
| `signalKeys` | 이 어셈블리에 속한 IO 신호 목록 (**아래 규칙**) |

### 2) signalKeys 규칙 — IO 자동 연결
`signalKeys` 의 각 값은 **TP2 `SRM_IO` 구조체의 필드명과 동일**하게 지으면
라이브 값이 자동 연결됩니다 (`singletonClass.Instance.str.SRMIO[srmNum].<필드>`).
- 예: `FCL1`, `FCR1`, `GWL1`, `GWR1`, `LDU`, `LDD`, `LHP`, `DSTL1`, `RTF` …
  (전체 목록은 `singletonClass.cs` 의 `public struct SRM_IO` 참고)
- 매칭은 대소문자 무시.
- 필드명과 다른 이름을 쓰고 싶으면 `Services/SrmIoSignalResolver.cs` 의 alias 파라미터를
  통해 `signalKey → 필드명` 보정을 넣을 수 있습니다(현재 미사용).

### 3) io_manifest.json — 센서 좌표
`points` 객체가 signalKey → 3D 좌표 매핑입니다. **신뢰 매칭은 `stp_occurrence` 모드만** 사용됩니다.
```json
{
  "assyId": "carriage",
  "coordinateSystem": "cad_z_up_mm",
  "points": {
    "FCL1": { "x": 205.0, "y": 381.5, "z": -355.0, "radiusMm": 20, "matchMode": "stp_occurrence" },
    "GWL1": { "x": 120.0, "y": 400.0, "z":  310.0, "radiusMm": 20, "matchMode": "stp_occurrence" }
  }
}
```
- `x,y,z` = CAD mm (Z-up). 뷰어가 씬 좌표(Y-up)로 변환.
- 상태(ON/OFF)는 매니페스트에 넣지 않습니다 — 런타임에 `updateIo` 로 push 됩니다.
- 좌표는 TP2 CAD(STP) 기준으로 오프라인 도구로 산출하세요. (런타임 재생성은 비활성)

## GLB 준비 참고
- 표시용 GLB는 **사전 제작**해 넣습니다(현장 STP→GLB 변환은 이식 제외).
- 용량 가이드: 어셈 GLB ≤ 70MB, 개요 GLB ≤ 100MB, 텍스처 ≤ 50개, 메시 ≤ 3000개.

## 동작 확인
1. 모니터 메뉴 → **3D MAP** 선택 → `Page3DIO` 진입.
2. 데이터가 있으면 개요/어셈블리 표시, 어셈 진입 시 500ms 주기로 IO 마커 색상 갱신.
3. 데이터가 없으면 "3D 모델 미구성 — TP2 CAD(GLB)·assemblies.json 배치 필요" 안내.
