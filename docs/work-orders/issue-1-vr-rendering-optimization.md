# RallyRoomVR — VR 렌더링 성능 최적화 작업 승인 및 범위 조정

조사 결과와 구현 브리핑을 확인했습니다.

GitHub Issue 생성은 승인합니다. 기존 ai-harness의 작업 관리 규칙에 따라 Issue 및 브랜치를 생성해 주세요.

다만 최적화 작업 순서와 검증 요구사항을 다음과 같이 조정합니다.

## 1. 기존 미커밋 변경사항

GameMain.unity의 미커밋 변경사항은 먼저 내용을 확인하고 보고해 주세요.

기존 사용자 작업과 이번 최적화 작업을 구분해야 하므로 임의로 삭제하거나 커밋하지 않습니다.

## 2. Baseline 측정

기존 FPS 15.9, Triangles 52.9M 등의 수치는 최초 문제 발견 당시의 참고 자료로 사용합니다.

정식 최적화 전후 비교를 위해 새로운 Baseline을 확보합니다.

측정 항목:

- FPS
- Frame Time
- CPU Main Thread Time
- CPU Render Thread Time
- GPU Frame Time (측정 가능한 경우)
- Triangles
- Vertices
- Batches
- SetPass Calls
- Shadow Casters
- Mesh 에셋별 Triangle Count
- Mesh 에셋별 메모리 및 파일 용량

동일한 카메라 위치, XR 실행 조건, 해상도, 렌더링 설정을 기준으로 비교합니다.

가능하면 평균 FPS뿐 아니라 Frame Time의 변동 및 스파이크도 기록합니다.

Unity Editor MCP를 통해 측정 가능한 항목은 직접 측정하고, 실제 HMD 착용이 필요한 테스트는 별도로 요청해 주세요.

Frame Debugger에서는 실제 렌더링 패스 및 반복 렌더링 구조를 분석합니다. Frame Debugger 활성화 상태에서의 성능 수치는 일반 플레이 성능과 구분합니다.

## 3. 최적화 순서 변경

기존 제안과 달리 Geometry 최적화를 먼저 진행합니다.

### Phase 1. Baseline Profiling

현재 Scene 및 렌더링 설정을 변경하지 않은 상태에서 기준 성능을 확보합니다.

### Phase 2. Mesh Decimation

Blender CLI를 활용하여 Meshy 모델을 경량화합니다.

초기 Triangle Budget:

- Racket: 20,000
- Sofa: 50,000
- TableTennisTable: 40,000
- TVCabinet: 40,000
- Speaker: 25,000
- TVDisplay: 30,000

목표값을 무조건 충족시키기보다는 시각적 품질과 성능을 고려하여 조정합니다.

요구사항:

- 원본 FBX 및 고해상도 Mesh 보존
- 경량 Mesh를 별도 에셋으로 생성
- 기존 에셋의 GUID 유지 및 신규 에셋의 독립적인 GUID 관리
- 기존 Material, Texture, UV 및 외형 유지
- 기존 모델의 Transform, Pivot, 로컬 축 방향 유지
- Collider 및 XR Interaction 설정 유지
- Racket의 Blade, Handle, AttachPoint 유지
- Speaker_L과 Speaker_R는 동일한 경량 Mesh 공유
- 기존 Prefab 참조 관계 보존

경량화 이후 다른 PC에서 프로젝트를 Clone했을 때 Mesh 참조가 누락되지 않도록 에셋의 Git 추적 여부도 확인합니다.

특히 기존 Racket_Baked.asset이 Git 제외 경로에 존재하는 문제를 고려합니다.

Geometry 최적화 이후 기존 조명 및 URP 설정을 유지한 상태에서 성능을 다시 측정합니다.

### Phase 3. Normal Baking

Decimation 결과에서 표면 디테일 손실이 발생하는 모델을 식별합니다.

필요한 모델에 한해 High Poly → Low Poly Normal Baking을 진행합니다.

- 기존 Texture 및 UV 호환성 확인
- Tangent Space Normal Map 사용
- URP Normal Map Import 설정 확인
- Baking Artifact 및 UV Seam 확인
- 기존 Normal Map이 있다면 충돌 여부 확인
- Normal Baking 적용 전후 시각적 품질 비교
- Normal Map 추가에 따른 메모리 및 렌더링 비용 확인

단순한 형태의 모델이나 디테일 손실이 없는 모델에는 불필요한 Normal Baking을 적용하지 않습니다.

### Phase 4. Shadow Optimization

Geometry 최적화 이후 별도의 단계로 진행합니다.

검토 대상:

- Shadow Distance
- Shadow Cascade Count
- Directional Light Shadow
- Spot Light Shadow Resolution
- Soft Shadow
- 오브젝트별 Cast Shadows

각 설정이 그림자 품질과 성능에 미치는 영향을 측정합니다.

설정 변경 전후의 비교 결과를 확보하고, 단순히 그림자를 모두 제거하여 FPS를 높이는 방식은 지양합니다.

### Phase 5. SSAO 및 Rendering Pass 분석

SSAO 활성화 여부에 따른 성능 및 시각적 품질을 비교합니다.

DepthNormal Pass, Shadow Pass, Forward Rendering Pass 등 실제 렌더링 구조를 Frame Debugger로 확인합니다.

현재 OpenXR Single Pass Instanced 설정은 유지합니다.

Geometry 최적화, Shadow 최적화, SSAO 변경의 효과를 각각 구분할 수 있도록 독립적으로 측정합니다.

### Phase 6. 최종 성능 측정

모든 최적화 적용 이후 동일한 조건으로 성능을 측정합니다.

최종 목표는 HMD 주사율에 대응할 수 있는 안정적인 Frame Time 확보입니다.

실제 달성 여부는 측정 결과로 판단하며, 목표 FPS 달성을 미리 보장하지 않습니다.

## 4. 기존 Lighting 환경 보호

이전에 Generate Lighting 및 Clear Baked Data로 인해 Ambient Probe의 Spherical Harmonics 데이터가 변경되면서 벽면이 어두워지는 문제가 발생했습니다.

해당 문제는 이미 분석 및 복구된 상태입니다.

따라서 다음 작업은 이번 최적화에 포함하지 않습니다.

- Generate Lighting
- Clear Baked Data
- Lighting Data Asset 교체
- Ambient Probe 재생성
- Skybox 변경
- Reflection Probe 재베이킹
- Baked GI 및 APV 적용

Shadow Optimization에 필요한 설정만 해당 단계에서 변경합니다.

## 5. 기술문서 작성을 위한 기록

이번 작업은 단순한 성능 개선뿐만 아니라 그래픽스 기술 학습과 포트폴리오 제작을 목적으로 합니다.

각 단계에서 다음 자료를 확보합니다.

- 문제 상황
- 원인 가설
- 실제 측정 근거
- 관련 그래픽스 기술 및 동작 원리
- 적용한 최적화 기법
- 변경 전후 설정값
- Profiler 및 Frame Debugger 캡처
- 모델 경량화 전후 Wireframe
- Normal Baking 전후 렌더링 비교
- 성능 측정 결과
- 품질과 성능 사이의 Trade-off

측정 기록과 검증 자료는 docs/perf/에 정리합니다.

최종 기술문서는 최적화 완료 후 ai-harness의 write-tech-doc Skill을 사용하여 별도로 작성합니다.

추정값과 실제 측정값을 반드시 구분합니다.

## 6. Git 및 커밋 관리

각 단계의 변경사항을 독립적으로 관리합니다.

커밋 메시지 예시:

- docs: VR 렌더링 성능 Baseline 측정 기록
- perf: Meshy 모델 Decimation을 통한 Geometry 경량화
- feat: 경량 모델의 표면 디테일 복원을 위한 Normal Baking 적용
- perf: Shadow Cascade 및 Shadow Distance 최적화
- perf: SSAO 및 Rendering Pass 최적화
- docs: VR 렌더링 최적화 전후 성능 비교

AI Harness 프리셋 및 에이전트 설정은 로컬 Git 제외 정책을 유지합니다.

실제 프로젝트 산출물과 기술문서 및 경량 Mesh는 Git에서 관리합니다.

## 7. 작업 진행

우선 다음 작업부터 진행해 주세요.

1. GitHub Issue 생성
2. GameMain.unity 미커밋 변경사항 확인 및 보고
3. 정식 Baseline 측정 계획 수립
4. Baseline 측정 및 결과 기록

이후 Geometry 최적화 단계로 진행합니다.

모델과 Scene 변경 전에는 기존 프로젝트의 보호 대상 변경 승인 절차를 따릅니다.
