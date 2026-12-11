# Phase 1. Baseline Profiling

- Issue: #1 VR 렌더링 성능 최적화
- 측정일: 2026-12-11
- 기준 커밋: `d3fa954` + Working Tree의 미커밋 `GameMain.unity` 변경(아래 "측정 조건" 참고)
- 상태 표기: **[측정]** 도구로 실제 측정한 값 / **[추정]** 측정값에서 추론한 값 / **[미측정]** 아직 측정하지 않은 항목

## 1. 측정 조건

| 항목 | 값 |
|---|---|
| Unity / URP | 6000.3.9f1 / 17.3.0, Forward+ |
| Graphics API | Direct3D 12 (Profiler 마커 `BufferD3D12` 기준) |
| Quality Level / URP Asset | `PC` / `PC_RPAsset`, Renderer `PC_Renderer` |
| 실행 방식 | Unity Editor Play Mode (Development Player 아님) |
| XR | **비활성**. HMD·OpenXR Runtime 미연결 (`XRSettings.isDeviceActive = false`) → Mono 렌더링 |
| 해상도 | Game View 1920×1080 |
| VSync / Target FPS | 0 / -1 (제한 없음) |
| 카메라 | `Main Camera` 위치 (0, 1.36, -2.30), 회전 (0, 0, 0), 고정 |
| Editor 창 | **Game View 최대화** (Scene View 렌더링 제외). 아래 2장 참고 |
| Profiler | Unity Editor MCP `diagnostics profiler_record`, 300 프레임, CPU·GPU·Rendering·Memory 모듈 |
| Frame Debugger | 미사용 (성능 측정과 분리) |

카메라 위치는 Working Tree의 미커밋 변경(XR Origin `m_LocalPosition.z` -3.91 → -2.3)을 반영한 상태다. 이후 Phase 측정도 같은 Working Tree 상태와 같은 카메라 위치로 맞춘다.

측정 화면: [`captures/phase1-baseline-gameview.png`](captures/phase1-baseline-gameview.png)

## 2. 측정 조건 이슈: Scene View 렌더링 혼입

최초 측정(Scene View와 Game View 동시 표시)에서 Render Thread에 `SceneCamera.Render`가 함께 기록되었다. Editor Stats·Profiler 렌더링 카운터는 해당 프레임에 렌더링된 모든 카메라를 합산하므로 Game 카메라만의 수치가 아니다.

| 항목 | Scene View 표시 (오염) | Game View 최대화 (정식 Baseline) |
|---|---|---|
| Triangles | 51,358,913 | 21,395,402 |
| Vertices | 27,683,441 | 11,527,371 |
| Batches | 425 | 190 |
| SetPass Calls | 199 | 95 |
| Shadow Casters | 168 | 77 |
| CPU Frame Time (median) | 19.35 ms | 9.86 ms |
| 300 프레임 소요 | 6.4 s | 3.1 s |

- 두 측정 모두 **[측정]**. 최초 문제 발견 시 관측값(Triangles 52.9M, Batches 191)과 비교하면 Triangles는 오염 조건과, Batches는 정식 조건과 비슷하다.
- **가설 (미검증):** 최초 관측값 52.9M Triangles에 Scene View 렌더링이 포함되었을 수 있다. 당시 Editor 창 상태 기록이 없어 확정하지 않는다.
- 이후 모든 Editor 측정은 **Game View 최대화** 조건으로 한다.
- 오염 조건 캡처(`phase1-baseline-editor-nonxr.data`)는 비교용으로만 보관한다.

## 3. 정식 Baseline (Editor, 비XR, Game View 최대화) [측정]

캡처: `captures/phase1-baseline-editor-nonxr-gameview-max.data` (299 프레임 분석, 첫 프레임 제외)

### 3.1 Frame Time

| 항목 | min | median | p95 | max | mean |
|---|---|---|---|---|---|
| CPU Total Frame Time (ms) | 7.35 | 9.86 | 11.26 | 45.79 | 10.06 |
| CPU Main Thread Frame Time (ms) | 2.25 | 6.92 | 7.79 | 8.29 | 6.62 |
| CPU Render Thread Frame Time (ms) | 1.72 | 1.92 | 3.19 | 6.38 | 2.21 |
| GPU Frame Time (ms) | 9.22 | 9.90 | 10.25 | 10.90 | 9.84 |

- FPS: median Frame Time 9.86 ms 기준 약 101 FPS, mean 10.06 ms 기준 약 99 FPS **[측정값에서 환산]**
- 스파이크: 11.1 ms(90 Hz 예산) 초과 16/299 프레임(5.4%). 중앙값의 2배 이상 Hiccup 1회(frame 9, CPU 22.4 ms). CPU Total max 45.79 ms 1회.
- GC: 프레임당 약 29 KB 할당(299/299 프레임). 일부 프레임 최대 2.9 MB.
- GPU 신뢰도: Profiler가 "GPU 시간이 프레임 시간보다 큼"으로 **신뢰도 낮음** 판정. GPU median 9.90 ms ≈ CPU Frame 9.86 ms이므로 **GPU-bound** 상태로 판단한다 **[추정]**. Render Thread는 대부분 `Gfx.WaitForGfxCommandsFromMainThread`에서 대기한다 **[측정]**.

### 3.2 렌더링 카운터

| 항목 | 값 |
|---|---|
| Triangles | 21,395,402 |
| Vertices | 11,527,371 |
| Batches / Draw Calls | 190 / 190 |
| SetPass Calls | 95 |
| Shadow Casters | 77 |
| Mesh Memory | 596.7 MB (625,717,972 B) |
| Texture Memory | 706.9 MB (median 741,197,993 B) |
| Gfx Used Memory | 1,339 MB (median) |

### 3.3 GPU 패스별 시간 (median frame 199, GPU 9.51 ms) [측정]

| 패스 (Profiler 마커) | GPU ms | 비고 |
|---|---|---|
| Draw Main Light Shadowmap | 2.77 | Directional, Cascade 4개 (`Shadows.ExecuteDrawShadows` ×4) |
| Draw Additional Lights Shadowmap | 약 1.27 | Spot Light 2개 (`Shadows.ScheduleRenderJobs` 총 6회 4.04 ms − Main 2.77 ms) |
| `RenderLoop.ScheduleDraw` 합계 | 3.94 | 8회 중 최대 1회 2.47 ms(`DrawOpaqueObjects`). 나머지 1.47 ms는 DepthNormals Prepass 등으로 보이나 귀속 **[미확인]** |
| SSAO | 1.19 | `Graphics.DrawProcedural` |
| 기타 (Skybox, CopyColor, Blit 등) | 0.1 미만 | |

- Shadow 패스 약 4.0 ms(42%) + Opaque·Depth 패스 약 3.9 ms(41%). Geometry 양에 비례하는 패스가 GPU 시간의 약 80%다.

## 4. Scene Geometry 및 Mesh 에셋 [측정]

`GameMain` 활성 MeshRenderer 29개, 합계 6,215,864 Triangles / 3,346,460 Vertices. LODGroup 0개. 28개가 Shadow Caster.

| 오브젝트 | Mesh | Triangles | Vertices | 런타임 메모리 | 원본 파일 | Base / Normal Map |
|---|---|---|---|---|---|---|
| Racket/RacketModel | `Racket_Baked.asset` | 1,812,014 | 981,049 | 131.3 MB | 131.3 MB | 2048² / 2048² |
| Furniture/Sofa | FBX `Mesh_0` | 1,130,132 | 611,581 | 81.9 MB | 60.6 MB | 2048² / 2048² |
| TableTennisTable/TableModel | `TableTennisTable_Regulation.asset` | 775,606 | 423,501 | 56.5 MB | 56.5 MB | 2048² / 2048² |
| Furniture/TVCabinet | FBX `Mesh_0` | 755,802 | 403,731 | 54.3 MB | 39.6 MB | 2048² / 2048² |
| Furniture/Speaker_L, Speaker_R (공유) | FBX `Mesh_0` | 580,934 ×2 | 306,887 ×2 | 41.4 MB | 42.3 MB | 2048² / 2048² |
| Furniture/TVDisplay | FBX `Mesh_0` | 567,196 | 300,566 | 40.5 MB | 32.7 MB | 2048² / 2048² |
| 나머지 22개 (네트, 공, 컨트롤러 등) | | 약 14,000 | | | | |

- 공통 정점 속성: Position + Normal + Tangent + TexCoord0, Index Format UInt32, Submesh 1, Material `Universal Render Pipeline/Lit`.
- Meshy 모델 6종 모두 `meshy_normal`(2048²) Normal Map을 이미 사용한다 → Phase 3에서 기존 Normal Map과의 관계 확인 필요.
- 런타임 메모리: `Profiler.GetRuntimeMemorySizeLong` (Editor 기준. `Racket_Baked`, `TableTennisTable_Regulation`은 Read/Write 상태라 CPU 사본 포함 가능 **[추정]**).

### 4.1 Triangles 배율

- 렌더링 Triangles 21,395,402 / Scene Triangles 6,215,864 ≈ **3.44배** **[측정값에서 환산]**
- 같은 Geometry가 Shadow(Cascade·Spot)와 Opaque·Depth 패스에서 반복 렌더링된다. 모든 패스에 전체 Geometry가 그려지면 배율이 더 커져야 하므로, Cascade·Spot 절두체 Culling으로 일부 패스에서는 일부 오브젝트만 그려지는 것으로 보인다 **[추정, Frame Debugger로 확인 예정]**.

## 5. Git 추적 위험 (Phase 2 사전 확인)

`RallyRoomVR/.gitignore` 29행 `/[Aa]ssets/Imports*`로 `Assets/Imports/` 전체가 Git 제외 대상이다 **[측정: `git check-ignore`]**.

| 대상 | 위치 | 영향 |
|---|---|---|
| Meshy 원본 FBX, `Racket_Baked.asset`, `TableTennisTable_Regulation.asset` | `Assets/Imports/...` | Clone 시 Mesh 누락 |
| Meshy Material(`Material.001.mat`)·Texture(`meshy_basecolor`, `meshy_normal`) | `Assets/Imports/MeshyImports/...` | Clone 시 Material·Texture 누락 |
| XR Origin (XR Rig) Prefab (XRI Starter Assets) | `Assets/Imports/XR Interaction Toolkit/...` | Clone 시 XR Rig Prefab 누락 |

- 경량 Mesh는 Git 추적 경로(예: `Assets/RallyRoom/Meshes/Optimized/`)에 만든다.
- 경량 Mesh가 계속 `Assets/Imports/`의 Material·Texture를 참조하면 Clone 시 외형이 깨진다. Material·Texture 처리 방식은 Phase 2 착수 전에 결정한다.

## 6. Profiler 원본 데이터 (로컬 보존, Git 미포함)

| 파일 | 조건 | 크기 |
|---|---|---|
| `D:\swchoi\UnityProject\RallyRoomVR\docs\perf\captures\phase1-baseline-editor-nonxr-gameview-max.data` | 정식 Baseline (Game View 최대화) | 51.2 MB |
| `D:\swchoi\UnityProject\RallyRoomVR\docs\perf\captures\phase1-baseline-editor-nonxr.data` | Scene View 혼입 (비교용) | 79.7 MB |

- `.git/info/exclude`의 `/docs/perf/captures/*.data` 규칙으로 로컬에서만 Git 제외한다.
- 다시 열기: Unity Profiler 창 → Load, 또는 MCP `diagnostics profiler_session --capture <경로>`.

## 7. 미측정 항목

| 항목 | 이유 | 계획 |
|---|---|---|
| HMD 실사용 조건 (XR Stereo, Single Pass Instanced, HMD 해상도·주사율) | HMD 미연결 | 사용자 HMD 착용 측정 요청 (아래) |
| Frame Debugger 패스·Draw Call 목록 | 성능 측정과 분리 | 별도 캡처 (성능 수치 미기록) |
| 빌드(Player) 성능 | Editor 오버헤드 제외 측정 | 필요 시 Development Build로 측정 |

### HMD 측정 절차 (요청)
1. HMD를 연결하고 OpenXR Runtime(예: Meta Quest Link / SteamVR)을 활성화한다.
2. Editor에서 Game View 최대화 후 Play Mode 진입. HMD를 착용하고 탁구대 정면(기본 시작 위치)에서 정면을 바라본 채 약 10초 유지한다.
3. 그동안 Agent가 MCP로 Profiler 300 프레임을 녹화한다. 이후 Phase도 같은 자세·시선으로 측정한다.
