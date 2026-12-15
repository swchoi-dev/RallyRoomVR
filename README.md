# RallyRoomVR

Unity 기반의 1인 VR 탁구 연습 및 랠리 콘텐츠입니다.

가상 실내 공간에서 탁구공과 라켓을 직접 조작하여 서브를 연습하거나,
자동 리시브 시스템을 통해 연속 랠리를 진행할 수 있습니다.
플레이 기록과 게임 진행 상황은 공간 내 TV UI를 통해 확인할 수 있습니다.

## 개발 환경

- Unity 6.3 LTS (6000.3.9f1)
- URP (Forward+)
- OpenXR
- XR Interaction Toolkit
- Windows PC VR
- C#

## 주요 기능

- **XR Interaction**  
  컨트롤러를 이용한 이동 및 시점 회전, 탁구공 Grab / Throw, 라켓 Grab 및 타격

- **Practice Mode**  
  자유로운 서브 연습 및 공의 자동 초기화

- **Rally Mode**  
  상대 코트 바운스 판정, 자동 리시브 및 연속 랠리 기록 관리

- **World Space UI**  
  TV UI를 통한 게임 모드 제어 및 랠리 횟수, 경과 시간, 공의 속도 표시

- **Haptic Feedback**  
  탁구공 파지 및 라켓 타격 강도에 따른 컨트롤러 진동

- **Visual Feedback**  
  네트 충돌 시 흔들림, 자동 리시브 시 발광 효과, 탁구공 이동 궤적 표현

## Screenshots

### Room Overview

![Room Overview](./docs/images/readme_01_overview.png)

### Rally & Receive Effect

![Rally & Receive Effect](./docs/images/readme_02_rally_receive_flash.png)

### Serve & Ball Trail

![Serve & Ball Trail](./docs/images/readme_03_serve_trail.png)

### TV Scoreboard

![TV Scoreboard](./docs/images/readme_04_tv_ui_front.png)

*스크린샷은 Unity Editor Play Mode에서 촬영되었습니다.*