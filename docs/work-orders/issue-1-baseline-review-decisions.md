Baseline 측정 결과 및 Issue #1 진행 상황을 확인했습니다.

다음과 같이 결정합니다.

## 1. Baseline 기록 및 Git 관리

작업지시서와 Baseline 측정 문서, 측정 스크린샷의 커밋 및 Push를 승인합니다.

Issue #1에도 관련 문서 링크를 추가합니다.

다만 기존 GameMain.unity의 변경사항은 XR Origin 위치, Controller Visual 비활성화, Racket AttachPoint 보정에 해당하므로 성능 최적화 변경사항과 섞지 않습니다.

기존 XR 변경사항은 별도의 기능 커밋으로 분리하고, 이후 Baseline 및 성능 최적화 커밋을 관리합니다.

기존 카메라 위치 및 파지 설정은 유지합니다.

## 2. Profiler 원본 데이터 관리

51MB 및 80MB의 Profiler .data 파일은 Git에 포함하지 않습니다.

원본 측정 데이터는 로컬에 보존하고, 필요한 경우 다시 열어볼 수 있도록 저장 경로를 측정 문서에 기록합니다.

Git에는 다음 자료만 포함합니다.

- 측정 결과 요약
- 측정 환경 및 조건
- Profiler 스크린샷
- Frame Debugger 스크린샷
- 성능 비교표
- 주요 분석 결과

Profiler 원본 데이터가 저장소 내부에 있다면 로컬 Git 제외 규칙을 적용합니다.

## 3. Meshy 에셋 관리 정책

기존 Assets/Imports/에 대한 .gitignore 정책은 유지합니다.

Imports는 원본 고해상도 에셋 및 가공 전 데이터를 보관하는 작업 공간으로 사용합니다.

실제 게임에서 사용하는 최종 에셋은 Git 추적 경로에 배치합니다.

목표 구조:

```text
Assets/RallyRoom/
├── Meshes/
│   └── Optimized/
├── Materials/
│   └── Meshy/
├── Textures/
│   └── Meshy/
└── Prefabs/
```

기존 프로젝트 폴더 구조에 맞춰 세부 경로는 조정해도 됩니다.

### 요구사항

- 원본 FBX와 고해상도 Mesh 보존
- 원본 Material 및 Texture 보존
- 경량 Mesh를 Git 추적 경로에 생성
- 필요한 Material과 Texture를 Git 추적 경로로 복사
- 복사된 Material이 Git 추적 경로의 Texture를 참조하도록 설정
- Scene 및 Prefab이 최종 경량 에셋을 참조하도록 변경
- 기존 에셋 GUID 보존
- 신규 에셋의 .meta 파일 포함
- 중복 에셋 생성 최소화
- Speaker_L과 Speaker_R의 Mesh 및 Material 공유 유지
- 경량화 전후 Transform, Pivot, Collider 및 XR 설정 유지

Imports 전체를 Git에 올리거나 불필요한 원본 에셋까지 복사하지 않습니다.

최종적으로 새로 Clone한 프로젝트에서도 필요한 모델, Material 및 Texture가 누락되지 않도록 구성합니다.

## 4. XR Origin Prefab 의존성

현재 XR Origin Prefab이 Git 제외 경로에 있다는 문제도 확인했습니다.

해당 Prefab의 실제 원본과 참조 관계, 하위 에셋 및 패키지 의존성을 조사합니다.

XR Origin의 실행에 필요한 에셋이 누락되지 않도록 해결 방안을 제시하되, 이번 Geometry 최적화와 무관한 XR 기능 변경이나 Prefab 구조 변경은 진행하지 않습니다.

필요한 경우 별도의 작업으로 분리합니다.

## 5. HMD Baseline 측정

Geometry 최적화를 진행하기 전에 실제 HMD를 연결한 VR 환경에서 Baseline을 추가 측정합니다.

측정 조건:

- HMD 연결 및 XR 활성화 확인
- 동일한 카메라 위치 및 시선 방향
- 동일한 HMD 주사율
- 동일한 Render Scale 및 해상도
- 동일한 조명 및 Shadow 설정
- 동일한 URP 설정
- Game View 최대화
- Scene View의 추가 렌더링 부하 배제
- 가능한 경우 동일한 HMD 움직임 및 테스트 시나리오

측정 항목:

- Application FPS
- CPU Frame Time
- GPU Frame Time
- Median / P95 / Max Frame Time
- Frame Spike
- Triangles / Vertices
- Batches / SetPass Calls
- Shadow Casters
- XR Runtime의 Reprojection 또는 Dropped Frame 정보(측정 가능한 경우)

기존 Editor Baseline은 유지하고 HMD Baseline을 별도 기록합니다.

Editor에서 HMD 없이 측정한 약 101 FPS와 실제 VR 성능을 동일한 조건의 측정값으로 취급하지 않습니다.

HMD 착용 및 조작이 필요한 시점에 사용자에게 구체적인 측정 절차를 안내해 주세요.

## 6. 기존 Normal Map 활용

Meshy 모델 모두에 이미 2048×2048 Normal Map이 존재한다는 점을 확인했습니다.

따라서 Phase 3의 Normal Baking은 무조건 진행하지 않습니다.

Phase 2에서 Decimation을 수행할 때 기존 UV, Normal Map 및 Tangent Space 호환성을 유지하는 것을 우선합니다.

경량화 이후 다음 항목을 비교합니다.

- 실루엣 손실
- 표면 디테일 손실
- UV 왜곡
- Normal Map Artifact
- UV Seam
- 조명 반응

기존 Normal Map만으로 충분한 품질을 유지할 수 있다면 추가 Baking은 생략합니다.

High Poly → Low Poly Normal Baking이 필요한 모델만 별도로 식별하여 기존 Normal Map의 디테일을 보존할 수 있는 방식을 제안합니다.

## 7. Frame Debugger 분석

Geometry 최적화 전에 Frame Debugger를 사용하여 실제 렌더링 패스 구조를 확인합니다.

- Directional Light Shadow Caster Pass
- Spot Light Shadow Caster Pass
- Depth / DepthNormal Pass
- SSAO
- Opaque Forward Rendering Pass
- 기타 반복 렌더링

원본 Geometry 620만 Triangles가 Game View에서 2,140만 Triangles로 증가하는 과정을 실제 렌더링 근거로 분석합니다.

Scene View가 기존 5,290만 Triangles 측정값에 영향을 주었을 가능성은 가설로 기록하고, 검증되지 않은 내용을 확정적으로 기술하지 않습니다.

## 8. 다음 작업

우선 다음 순서로 진행합니다.

1. 기존 XR Scene 변경사항 별도 관리
2. Baseline 문서 커밋 및 Push
3. Frame Debugger 분석
4. 실제 HMD Baseline 측정
5. 에셋 의존성 및 최종 Git 관리 구조 확정
6. Phase 2 Mesh Decimation

Geometry 최적화 전까지 기존 조명, Shadow, SSAO 및 URP 설정은 유지합니다.

Generate Lighting, Clear Baked Data, Reflection Probe 재베이킹도 진행하지 않습니다.

위 내용을 반영하여 Issue #1을 계속 진행해 주세요.
