# AGENT.md — AfterDark-Protocol (Unity 6.7 LTS)

Tài liệu này định nghĩa bối cảnh dự án, kiến trúc kỹ thuật và các quy tắc bắt buộc dành cho AI Agent khi hỗ trợ lập trình trong dự án **AfterDark-Protocol** (cập nhật theo **GDD V2**).

---

## 1. Tổng quan dự án (Project Context — GDD V2)
- **Tên dự án:** AfterDark-Protocol
- **Thể loại:** 3D Top-Down Action Shooter kết hợp Tower Defense (Phòng thủ căn cứ sinh tồn trong bóng tối).
- **Nền tảng & Chế độ:** PC (Windows - Chuột & Phím) | **Solo / Single-player**.
- **Engine & Render Pipeline:** **Unity 6.7 LTS (`6000.7.1f1`)** — **Universal Render Pipeline (URP) — Forward+**.
- **Vòng lặp cốt lõi (Core Loop — 1 bản đồ duy nhất chuyển đổi Sáng ↔ Tối):**
  1. **Buổi sáng (Chuẩn bị & Chiến thuật):** Nâng cấp nhân vật/vũ khí, tự do bố trí/sửa/nâng cấp/bán hệ thống Tháp (Tháp Súng DPS, Tháp Đèn Vision, Tháp Chắn Barricade) quanh **Căn cứ chính (`BaseCore`)**. Khi sẵn sàng, người chơi chủ động bấm **`START NIGHT`** để chuyển ánh sáng sang ban đêm.
  2. **Buổi tối (Phòng thủ & Giao tranh):** Bản đồ chìm vào bóng tối (chỉ còn ánh trăng xanh rất mờ để dò đường). Người chơi dùng **Đèn pin bật/tắt bằng phím `F`**, vùng sáng Căn cứ, Tháp Đèn và **Minimap vùng sáng (Fog of War)** để vừa bắn xả đạn dồn dập, vừa bảo vệ Căn cứ chính trước các đợt quái đông (30–50 con) và Boss. Người chơi vẫn có thể xây/sửa tháp khẩn cấp trong đêm nếu đủ tài nguyên.
  3. **Auto-loot & Hồi sinh / Thất bại:**
     - Hạ quái cộng thẳng vật phẩm vào kho (**Auto-loot** kèm chữ bay), vượt qua đêm nhận xu thưởng Round.
     - **Player chết:** Tự hồi sinh tại Căn cứ chính sau **6 giây** (tháp tiếp tục tự chống đỡ).
     - **Game Over:** Chỉ xảy ra khi **Căn cứ chính (`BaseCore`) vỡ** — Retry sẽ tải lại checkpoint đầu buổi sáng trước khi vào đêm đó.

---

## 2. Lộ trình triển khai chuẩn (GDD V2)
- **Đã hoàn thành:** `Movement_System` (PR #1), `Combat_System` (PR #2), `Enemy_System` (PR #3), `Wave_Boss_System` (PR #4), `UI_HUD_System` (PR #5), `chore/project-structure` (PR #6).
- **Các giai đoạn tiếp theo:**
  - **Giai đoạn A1:** Lighting & Flashlight System (URP Forward+ Day/Night Transition, Post-Processing, Đèn pin bật/tắt phím `F`).
  - **Giai đoạn A2:** Base Core System (Căn cứ chính `BaseCore`, vùng sáng trung tâm, luật hồi sinh Player 6s, Game Over khi Base vỡ).
  - **Giai đoạn B:** Free Placement & 3 Core Towers (Ghost Preview Xanh/Đỏ, `OverlapBox`, Bán/Sửa tháp; Tháp Súng, Tháp Đèn, Tháp Chắn).
  - **Giai đoạn C:** Smart Target AI & Tower Destruction (`NavMeshObstacle` Carve + xử lý `PathPartial` để quái phá tháp khi bị bịt đường).
  - **Giai đoạn D:** Vision Minimap (Fog of War thuần toán học theo nguồn sáng) & Day–Night Loop (`START NIGHT`).
  - **Giai đoạn E:** Auto-Loot Economy, Upgrade UI (Player & Towers), Checkpoint Save/Load JSON & Final Map.

---

## 3. Kiến trúc kỹ thuật bắt buộc (Technical Architecture)
1. **Data-Driven với `ScriptableObject`:**
   - Mọi thông số cấu hình vũ khí (`WeaponDataSO`), quái vật (`EnemyDataSO`, `BossDataSO`), đợt quái (`WaveDataSO`), ánh sáng (`LightingPresetSO`), tháp (`TowerDataSO`), chuỗi UI (`UIStringTableSO`) phải tách ra `ScriptableObject`.
2. **Input System:**
   - Bắt buộc dùng **Unity New Input System** (`InputAction` / `Keyboard.current` / `Mouse.current`), KHÔNG dùng `Input.GetKey` / `Input.GetAxis` cũ.
3. **URP Forward+ & Hiệu năng Ánh sáng:**
   - Giữ `PC_Renderer` ở chế độ **Forward+** để hỗ trợ nhiều đèn real-time không bị chớp tắt.
   - Chỉ bật **Real-time Shadows** cho nguồn sáng trọng tâm (như **Đèn pin Player**); các đèn tháp/fill light tắt shadow để giữ 60+ FPS.
4. **Tối ưu hiệu năng (Horde Performance):**
   - Bắt buộc dùng **Object Pooling** (`UnityEngine.Pool.ObjectPool<T>`) cho: Đạn, Quái vật, VFX (Explosion, Telegraph), và Floating Text Auto-loot.
   - **CẤM** gọi `Instantiate()` và `Destroy()` liên tục trong lúc chiến đấu.
   - **CẤM** gọi `Camera.main`, `GetComponent()`, `GameObject.Find()` bên trong `Update()` hoặc `FixedUpdate()`. Cache toàn bộ tham chiếu trong `Awake()` hoặc `Start()`.
5. **Tách bạch Logic & UI (Decoupling):**
   - Sử dụng C# Events (`event Action<...>`) để giao tiếp giữa Gameplay và UI/Audio/VFX. Script gameplay không được tham chiếu trực tiếp tới UI Text/Slider.
6. **Di chuyển & AI:**
   - Nhân vật dùng `CharacterController`; AI Quái dùng `NavMeshAgent` + FSM; Tháp dùng `NavMeshObstacle` (`carving = true`, `carveOnlyStationary = true`).

---

## 4. Quy chuẩn Code C# & Cấu trúc thư mục
### Quy tắc đặt tên (Naming Conventions)
- **Class / Struct / Method / Property:** `PascalCase` (VD: `PlayerFlashlight`, `TransitionToNight()`).
- **Private Field:** `_camelCase` (VD: `_spotLight`, `_dayPreset`).
- **SerializeField Private Field:** `[SerializeField] private float _fireRate;` (không dùng `public` tràn lan chỉ để hiện trong Inspector).
- **Interface:** Bắt đầu bằng chữ `I` (VD: `IDamageable`, `IInteractable`).
- **Namespace:** Sử dụng namespace `AfterDarkProtocol.<Module>` (VD: `AfterDarkProtocol.Core`, `AfterDarkProtocol.Player`, `AfterDarkProtocol.Environment`, `AfterDarkProtocol.Combat`, `AfterDarkProtocol.Enemies`, `AfterDarkProtocol.Towers`, `AfterDarkProtocol.UI`).

### Cấu trúc thư mục chuẩn (`Assets/`)
Tách biệt rõ tài nguyên tự phát triển (`Assets/_Project/`) và tài nguyên bên ngoài (`Assets/ThirdParty/`):
```text
Assets/
├── _Project/
│   ├── Art/
│   │   ├── Materials/         # Materials tự tạo
│   │   └── UI/                # Sprites & Textures cho UI
│   ├── Audio/                 # SFX, BGM
│   ├── Input/                 # InputSystem_Actions.inputactions
│   ├── Prefabs/               # Enemies/, Projectiles/, Towers/, UI/, Player/, VFX/
│   ├── Scenes/                # Scene_Sandbox, Scene_MainMenu, Scene_MainMap
│   ├── ScriptableObjects/     # Weapons/, Projectiles/, FirePatterns/, StatusEffects/, Enemies/, Waves/, Environment/, Towers/, UI/
│   ├── Scripts/
│   │   ├── Core/              # RaidGameManager, HealthComponent, IDamageable, DamageInfo, SaveSystem
│   │   ├── Environment/       # LightingPresetSO, DayNightLightingController, VisionManager
│   │   ├── Player/            # PlayerMovement, PlayerAim, PlayerDash, PlayerFlashlight, PlayerInputHandler, TopDownCameraController
│   │   ├── Combat/            # Weapons/, Projectiles/, StatusEffects/, Dummy/
│   │   ├── Enemies/           # EnemyController, EnemyPool, Attacks/, Waves/, Boss/
│   │   ├── Towers/            # BaseCore, PlacementSystem, TowerController, TowerDataSO
│   │   └── UI/                # CombatHUDController, CrosshairUI, RaidOverlayMenuController, UIStringTableSO
│   └── Settings/              # URP Pipeline Assets & Volume Profiles
└── ThirdParty/                # TextMesh Pro, Asset Store, Models ngoài (Tripo Pro), Plugins
```

### Cấu trúc Hierarchy chuẩn trong Scene
Mọi Scene gameplay tổ chức theo 5 root container ở `(0,0,0)` scale `(1,1,1)`:
```text
--- MANAGERS ---          # RaidGameManager, WaveSpawner, DayNightLighting, Pools/ (ProjectilePool, EnemyPool)
--- CAMERA & LIGHTING --- # Main Camera, Directional Light, Global Volume
--- ENVIRONMENT ---       # Ground (NavMeshSurface), BaseCore, CoverWalls/, Props/
--- ENTITIES ---          # Player, Towers/
--- UI ---                # EventSystem (InputSystemUIInputModule), UI_CombatCanvas
```

---

## 5. Quy tắc làm việc của Agent (Workflow Rules)
1. **Hỏi hoặc lập kế hoạch trước khi sửa lớn:** Với các tính năng mới hoặc cần sửa từ 3 file trở lên, hãy trình bày ngắn gọn kế hoạch (tên file sẽ tạo/sửa và luồng hoạt động) để xác nhận trước khi viết code.
2. **Code gọn, đơn trách nhiệm (Single Responsibility):** Mỗi script chỉ làm tốt 1 việc. Không viết God-class dài hàng trăm dòng.
3. **Không tự ý phá vỡ scene/prefab:** Khi thêm `[SerializeField]` mới hoặc thay đổi kiến trúc, luôn nhắc người chơi những bước cần kéo thả/gán lại trong Unity Inspector.
4. **Ngôn ngữ giao tiếp:**
   - Giải thích, thảo luận và ghi chú hướng dẫn cho người dùng bằng **Tiếng Việt** ngắn gọn, dễ hiểu.
   - Tên biến, tên hàm, tên class và comment trong code viết bằng **Tiếng Anh** chuẩn xác.
5. **Tương thích Unity 6.7 LTS:** Không sử dụng các API đã bị deprecated của Unity cũ (VD: dùng `FindFirstObjectByType` / `FindAnyObjectByType` thay cho `FindObjectOfType`, dùng `linearVelocity` thay cho `velocity` trên Rigidbody).
6. **Đặc biệt các phần cần thao tác thủ công hãy lập hướng dẫn với tôi để tôi tự thực hiện. Vì mục đích chính là học tập.**
