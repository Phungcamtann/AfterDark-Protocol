# AGENT.md — AfterDark-Protocol (Unity 6.7 LTS)

Tài liệu này định nghĩa bối cảnh dự án, kiến trúc kỹ thuật và các quy tắc bắt buộc dành cho AI Agent khi hỗ trợ lập trình trong dự án **AfterDark-Protocol**.

---

## 1. Tổng quan dự án (Project Context)
- **Tên dự án:** AfterDark-Protocol
- **Thể loại:** 3D Top-Down / Isometric Action Shooter, Horde Survival (lấy cảm hứng từ *SAS 4: Zombie Assault* và *Left 4 Dead*).
- **Nền tảng & Chế độ:** PC (Windows - Chuột & Phím) | **Solo / Single-player** (ưu tiên hoàn thiện MVP).
- **Engine & Render Pipeline:** **Unity 6.7 LTS** — **Universal Render Pipeline (URP)**.
- **Vòng lặp cốt lõi (Core Loop):**
  1. **Buổi sáng (`Scene_TrainHub`):** Toa tàu quân sự di động. Người chơi đi lại, tương tác với NPC Quân khí để mua/nâng cấp súng, sau đó ra cửa tàu để chọn điểm dừng (Start Raid).
  2. **Buổi tối (`Scene_Raid_XX`):** Khu vực dừng (sân ga/kho bãi tối). Người chơi dùng đèn pin, xả đạn vượt qua các đợt quái đông (30–50 con cùng lúc), nhặt tiền/nguyên liệu và hạ gục Boss cuối ải để rút về tàu.

---

## 2. Giới hạn phạm vi MVP (Strict Scope Control)
Agent **TUYỆT ĐỐI KHÔNG** tự ý thêm hoặc thiết kế quá mức (over-engineer) các tính năng nằm ngoài MVP:
- **CÓ trong MVP:** 1 nhân vật chính, 3 loại súng (Assault Rifle, Shotgun, SMG/Heavy), 3 loại quái thường + 1 Boss, 1 Hub Toa tàu, 1 Map ban đêm, hệ thống nâng cấp cơ bản, Save/Load JSON.
- **KHÔNG làm ở giai đoạn này:** Multiplayer / Online Co-op (Netcode), cây kỹ năng phức tạp, nhiều Class nhân vật, hệ thống Crafting/Loot Rarity phức tạp.

---

## 3. Kiến trúc kỹ thuật bắt buộc (Technical Architecture)
1. **Data-Driven với `ScriptableObject`:**
   - Mọi thông số cấu hình vũ khí (`WeaponData`), quái vật (`EnemyData`), đợt quái (`WaveData`) phải tách ra `ScriptableObject` để dễ cân bằng và mở rộng mà không cần sửa code.
2. **Input System:**
   - Bắt buộc dùng **Unity New Input System** (`InputAction`), KHÔNG dùng `Input.GetKey` / `Input.GetAxis` cũ.
3. **Tối ưu hiệu năng (Horde Performance):**
   - Bắt buộc dùng **Object Pooling** (ưu tiên `UnityEngine.Pool.ObjectPool<T>` có sẵn của Unity) cho: Đạn (Projectiles), Quái vật (Enemies), Hiệu ứng (VFX/Muzzle Flash/Blood), và Vật phẩm rơi ra.
   - **CẤM** gọi `Instantiate()` và `Destroy()` liên tục trong lúc chiến đấu.
   - **CẤM** gọi `Camera.main`, `GetComponent()`, `GameObject.Find()` bên trong `Update()` hoặc `FixedUpdate()`. Hãy cache toàn bộ tham chiếu trong `Awake()` hoặc `Start()`.
4. **Tách bạch Logic & UI (Decoupling):**
   - Sử dụng C# Events (`event Action<...>`) hoặc `ScriptableObject` Event Channels để giao tiếp giữa Gameplay và UI. Script vũ khí/máu không được tham chiếu trực tiếp tới UI Text/Slider.
5. **Di chuyển & AI:**
   - Nhân vật di chuyển bằng `CharacterController` hoặc `Rigidbody` (nhất quán 1 kiểu cho toàn bộ dự án).
   - AI Quái dùng **NavMesh** (AI Navigation) kết hợp **Finite State Machine (FSM)** đơn giản (Chase, Attack, Telegraph/Skill, Dead).

---

## 4. Quy chuẩn Code C# & Cấu trúc thư mục
### Quy tắc đặt tên (Naming Conventions)
- **Class / Struct / Method / Property:** `PascalCase` (VD: `PlayerController`, `TakeDamage()`).
- **Private Field:** `_camelCase` (VD: `_currentAmmo`, `_moveSpeed`).
- **SerializeField Private Field:** `[SerializeField] private float _fireRate;` (không dùng `public` tràn lan chỉ để hiện trong Inspector).
- **Interface:** Bắt đầu bằng chữ `I` (VD: `IDamageable`, `IInteractable`).
- **Namespace:** Sử dụng namespace `AfterDarkProtocol.<Module>` (VD: `AfterDarkProtocol.Combat`, `AfterDarkProtocol.AI`, `AfterDarkProtocol.UI`).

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
│   ├── Prefabs/               # Enemies/, Projectiles/, UI/, Player/, VFX/
│   ├── Scenes/                # Scene_Sandbox, Scene_MainMenu, Scene_TrainHub, Scene_Raid_01
│   ├── ScriptableObjects/     # Weapons/, Projectiles/, FirePatterns/, StatusEffects/, Enemies/, Waves/, UI/
│   ├── Scripts/
│   │   ├── Core/              # RaidGameManager, HealthComponent, IDamageable, DamageInfo, SaveSystem
│   │   ├── Player/            # PlayerMovement, PlayerAim, PlayerDash, PlayerInputHandler, TopDownCameraController
│   │   ├── Combat/            # Weapons/, Projectiles/, StatusEffects/, Dummy/
│   │   ├── Enemies/           # EnemyController, EnemyPool, Attacks/, Waves/, Boss/
│   │   ├── Hub/               # TrainInteractable, WeaponUpgradeNPC
│   │   └── UI/                # CombatHUDController, CrosshairUI, RaidOverlayMenuController, UIStringTableSO
│   └── Settings/              # URP Pipeline Assets & Volume Profiles
└── ThirdParty/                # TextMesh Pro, Asset Store, Models ngoài (Tripo Pro), Plugins
```

### Cấu trúc Hierarchy chuẩn trong Scene
Mọi Scene gameplay tổ chức theo 5 root container ở `(0,0,0)` scale `(1,1,1)`:
```text
--- MANAGERS ---          # RaidGameManager, WaveSpawner, Pools/ (ProjectilePool, EnemyPool)
--- CAMERA & LIGHTING --- # Main Camera, Directional Light, Post-Process Volumes
--- ENVIRONMENT ---       # Ground (NavMeshSurface), CoverWalls/, Props/
--- ENTITIES ---          # Player, NPCs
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
5. **Tương thích Unity 6.7 LTS:** Không sử dụng các API đã bị deprecated của Unity cũ (VD: dùng `FindFirstObjectByType` thay cho `FindObjectOfType`, dùng `linearVelocity` thay cho `velocity` trên Rigidbody).
6. **Đặc biết các phần cần thao tác thủ công hãy lập hướng dẫn với tôi để tôi tự thực hiện. Vì mục đích chính là học tập**