# Hướng Dẫn Ghép Ảnh Vào Game & Danh Mục Toàn Bộ Art 2D (Bước 13.1)

Tài liệu này giúp bạn nắm rõ **100% quy trình ghép ảnh (Sprite/Avatar) vào dự án `SurvivalGame`** mà không cần đụng vào logic gameplay, kèm **danh sách đầy đủ từng file ảnh + thông số kỹ thuật chuẩn xác theo code hiện tại** và **Prompt bàn giao sang đoạn hội thoại mới**.

---

## PHẦN 1: CÁCH GHÉP ẢNH VÀO GAME HOẠT ĐỘNG NHƯ THẾ NÀO?

Dự án đã được thiết kế theo **Flyweight Pattern (`ScriptableObject`) + Prefab chuẩn hóa**, nên logic game và hình ảnh tách biệt hoàn toàn. Khi thay ảnh mới:

1. **Ngoài bản đồ 2D (`02_Gameplay`):**
   - Mọi vật thể (Nhân vật, Quái, Thú hoang, Thú cưng, Công trình, Cây cối/Quặng) hiển thị qua component `SpriteRenderer` trên **Prefab** (`Assets/_Project/Prefabs/...`).
   - Địa hình đảo hiển thị qua 8 file **Tile** (`Assets/_Project/Art/Tilemaps/*.asset`).
2. **Trên Giao diện UI & Sảnh chờ (`01_MainMenu` & `02_Gameplay`):**
   - Túi đồ, Bảng chế tạo, Bảng nâng cấp đọc ô `icon` từ `ItemDataSO` / `EquipmentDataSO` / `BuildingDataSO`.
   - Sảnh chọn **Nhân vật & Thú cưng hàng ngang (Carousel)** đọc `CharacterDataSO.previewSprite` và `PetDataSO.icon`.
   - Đặc biệt: Khi một Nhân vật hoặc Thú cưng **chưa mở khóa**, code `CarouselItemSlotView` tự động lấy chính hình PNG nền trong suốt đó và tô thành **bóng đen (Silhouette)** giống hệt *Mine Survival* — bạn **không cần** tạo thêm ảnh bóng đen riêng!
3. **Vũ khí cầm trên tay nhân vật (`HandItemRenderer` — sẽ viết ở Bước 13.1):**
   - Gắn trực tiếp lên khớp `RightHand` của `Player.prefab`. Khi bạn bấm `1..9` chọn Rìu / Cúp / Kiếm / Búa / Cờ lê trên Hotbar, `HandItemRenderer` tự đọc `EquipmentDataSO.equippedVisualSprite` (hoặc `icon`) để vẽ món đồ nằm gọn trong bàn tay phải và vung chém theo tay!
4. **Cách đưa ảnh vào hàng loạt (KHÔNG cần kéo thả tay từng file):**
   - Bạn chỉ cần bỏ các file `.png` nền trong suốt vào đúng thư mục `Assets/_Project/Art/...` theo tên chuẩn bên dưới.
   - Ở đoạn hội thoại mới, AI sẽ tạo 1 menu duy nhất **`SurvivalGame -> Tools -> 3. Import & Auto-Bind All Art Sprites (1-Click)`** tự động chỉnh `Pixels Per Unit (PPU)`, `Pivot`, `Alpha Is Transparency` và gán tự động vào toàn bộ `ScriptableObject` + `Prefab` + `Tilemap` chỉ trong vài giây.

---

## PHẦN 2: BẠN LẤY / TẠO ẢNH BẰNG CÁCH NÀO? (3 LỰA CHỌN)

- **Cách 1 — Nhờ AI tự sinh trọn bộ ngay trong đoạn thoại mới (Nhanh & đồng bộ nhất):**
  - AI có công cụ `image-generator` để vẽ Avatar Chibi Sảnh chờ / Gacha sắc nét + Script sinh Vector Chibi 2D tròn chuẩn phong cách **`starve.io` kết hợp *Mine Survival*** (viền nét đậm sạch sẽ, nền trong suốt Alpha 100%, đúng hướng xoay `+Y` / `+X` tuyệt đối, tự động phân màu rõ 6 cấp vật liệu `Gỗ -> Đá -> Sắt -> Bạc -> Vàng -> Kim Cương`).
- **Cách 2 — Bạn tự tạo bằng AI tạo ảnh ngoài (ChatGPT / Gemini / Midjourney / Leonardo) hoặc tải Asset Pack 2D (Itch.io / Kenney):**
  - Xuất ảnh định dạng **`.png` nền trong suốt (Transparent Background, RGBA 32-bit)**, đặt tên khớp bảng dưới rồi chép vào `Assets/_Project/Art/...`.
- **Cách 3 — Kết hợp (Khuyên dùng):**
  - Bạn tự chọn/duyệt kỹ **6 Avatar Nhân vật + 4 Thú cưng + Zombie + 6 Thú hoang** cho thật ưng mắt, còn **45 Công trình theo bậc `T1..T6`, 20 Công cụ theo bậc vật liệu và 26 Icon nguyên liệu** để AI sinh đồng bộ theo bảng màu chuẩn của game.

---

## PHẦN 3: QUY TẮC KỸ THUẬT BẮT BUỘC (ĐỂ KHÔNG BỊ XOAY NGƯỢC TRONG GAME)

Do code xoay & di chuyển đã khóa chặt, ảnh PNG cần tuân thủ đúng **hướng nhìn mặc định** sau:

| Nhóm đối tượng | Hướng mặt mặc định trên ảnh PNG | Kích thước ảnh khuyên dùng | `Pixels Per Unit (PPU)` | Tâm `Pivot` | Lý do trong Code hiện tại |
| :--- | :--- | :---: | :---: | :---: | :--- |
| **Thân Player, Mũ Top-Down** | **Hướng LÊN TRÊN (`+Y` / 12 giờ)** | `128x128` hoặc `256x256` | Cùng cỡ ảnh (`128` / `256`) | Giữa `(0.5, 0.5)` | `PlayerController` xoay `VisualRoot` 360° theo chuột với góc `-90°` (`+Y` là mặt trước, 2 tay ở `y = +0.45`). |
| **Vũ khí cầm trên tay (`HandTool`)** | **Mũi hướng LÊN TRÊN (`+Y` / 12 giờ)** | `128x128` | `128` | Chuôi cầm `(0.5, 0.18)` | Gắn vào `RightHand`, khi xoay chuôi nằm đúng giữa nắm tay và vung chém về phía trước. |
| **Avatar Sảnh chờ (`Preview_Char_*`, `Preview_pet_*`)** | **Chính diện hoặc Chibi 3/4 đứng** | `256x256` | `128` (UI) | Giữa `(0.5, 0.5)` | Hiển thị trưng bày trên băng chuyền ngang `01_MainMenu`; cần nền trong suốt 100% để tự tạo bóng đen khi khóa. |
| **6 Thú hoang (`Spr_Animal_*`), 4 Pet trong trận (`Spr_Pet_*`) & `Zombie_Normal`** | **Top-Down từ đỉnh đầu hướng LÊN TRÊN (`+Y` / 12 giờ)** | `512x512` (Thú) / `256x256` (Pet, Zombie) | Tự động theo chiều dài loài | Giữa `(0.5, 0.5)` | `BaseAnimal.cs`, `BasePet.cs` và `BaseZombie.cs` xoay mượt **360°** theo hướng chạy / hướng tấn công (chuẩn `starve.io`), thanh máu vẫn giữ nằm ngang. |
| **Nòng Tháp Pháo (`TurretHead`)** | **Miệng nòng chĩa sang PHẢI (`+X` / 3 giờ)** | `128x128` | `128` | Tâm xoay `(0.35, 0.5)` | `BaseTower.cs` xoay theo `Atan2(y, x)` và điểm bắn `FirePoint` đặt tại `(+0.45, 0)`. |
| **Cửa (`Door_T1..T6`)** | **Thanh cửa nằm NGANG theo trục X** | `128x128` (vẽ dải ngang ở giữa cao ~42% khung) | `128` | Giữa `(0.5, 0.5)` | Khớp `BoxCollider2D (0.96 x 0.42)`; khi mở `DoorBuilding` tự bẻ góc `90°` quanh bản lề trái. |
| **Tường, Đế Tháp, Trạm, Mỏ tài nguyên** | **Top-Down nhìn từ trên xuống** | `128x128` | `128` | Giữa `(0.5, 0.5)` | Chiếm gọn 1 ô lưới `1x1m` tại tâm `(x.5, y.5)`. |
| **8 Ô Địa hình (`Tile_*`)** | **Seamless (ghép lặp không lộ viền)** | `256x256` | `256` | Giữa `(0.5, 0.5)` | Phủ kín khít lưới Tilemap `1x1m`, không bị hở khe sáng. |

> **Phong cách mỹ thuật thống nhất (Art Direction):**
> Chibi 2D bo tròn dễ thương lấy cảm hứng từ **`starve.io`** (trong trận Top-Down) kết hợp **`Mine Survival`** (ở Sảnh chờ & Thú cưng): đường viền ngoài (outline) dày vừa phải màu tối ấm, mảng màu tươi sáng rõ khối, độ tương phản cao để nhìn rõ ngay cả vào ban đêm dưới ánh lửa trại.

---

## PHẦN 4: DANH SÁCH ĐẦY ĐỦ CÁC ẢNH CẦN TẠO / CẬP NHẬT

### 1. Bộ Avatar Nhân Vật & Trang Phục Người Chơi (`Assets/_Project/Art/Characters/`)
Gồm **6 Nhân vật** (mỗi nhân vật có **1 Avatar đứng ở Sảnh chờ** + **1 Mũ/Tóc Top-Down xoay 360° trong trận** + tùy chọn thân Top-Down riêng):

1. **`Char_Survivor` — Người Sống Sót** *(Mở khóa mặc định)*
   - `Preview_Char_Survivor.png` (`256x256`): Chibi nhà thám hiểm trẻ mặc áo xanh lam bụi bặm, đeo khăn quàng cổ/băng đô đỏ cam, vẻ mặt kiên cường.
   - `HatTopDown_Char_Survivor.png` (`128x128`, hướng `+Y`): Tóc rối kèm băng đô sinh tồn cột đuôi phía sau (`-Y`).
2. **`Char_Warrior` — Chiến Binh** *(+40 MaxHP, +6 Sát thương cận chiến)*
   - `Preview_Char_Warrior.png` (`256x256`): Chibi chiến binh giáp sắt đỏ sẫm, đội mũ sắt Viking/Hiệp sĩ có tấm che trán.
   - `HatTopDown_Char_Warrior.png` (`128x128`, hướng `+Y`): Mũ giáp sắt chiến binh nhìn từ đỉnh đầu, mũi giáp hướng lên `+Y`, 2 sừng nhỏ hai bên.
3. **`Char_Scout` — Trinh Sát** *(+0.6 Tốc chạy, -15% Tụt Đói/Khát)*
   - `Preview_Char_Scout.png` (`256x256`): Chibi trinh sát rừng xanh mặc áo choàng lá cây nhẹ, đội mũ trùm hoặc mũ lông chim kèm kính gió.
   - `HatTopDown_Char_Scout.png` (`128x128`, hướng `+Y`): Mũ trinh sát xanh rừng gắn kính trên vành trước (`+Y`) và lông vũ bên hông.
4. **`Char_FrostGuard` — Thợ Săn Tuyết** *(+25 MaxHP, -35% Tụt Nhiệt ban đêm)*
   - `Preview_Char_FrostGuard.png` (`256x256`): Chibi mặc áo lông mùa đông xanh băng dày ấm, đội mũ lông gấu trắng/xanh có tai bông.
   - `HatTopDown_Char_FrostGuard.png` (`128x128`, hướng `+Y`): Mũ lông tuyết dày ấm nhìn từ trên xuống.
5. **`Char_Engineer` — Kỹ Sư** *(+20 MaxHP, +35% Tốc độ đặt công trình)*
   - `Preview_Char_Engineer.png` (`256x256`): Chibi kỹ sư mặc yếm jean cam/xanh, đội mũ bảo hộ công trường màu vàng có kính kỹ thuật.
   - `HatTopDown_Char_Engineer.png` (`128x128`, hướng `+Y`): Mũ bảo hộ kỹ sư màu vàng nghệ, vành lưỡi trai hướng lên `+Y`.
6. **`Char_Prospector` — Thợ Mỏ** *(+15 MaxHP, +25% Sát thương đào tài nguyên)*
   - `Preview_Char_Prospector.png` (`256x256`): Chibi thợ mỏ kỳ cựu râu quai nón vui nhộn, đội mũ sắt thợ mỏ gắn đèn pha sáng trước trán.
   - `HatTopDown_Char_Prospector.png` (`128x128`, hướng `+Y`): Mũ thợ mỏ có cụm đèn tròn phát sáng ở chính giữa phía trước (`+Y`).
7. **Thân & Bàn tay gốc Top-Down trong trận:**
   - `Spr_Player_Body_Chibi.png` (`128x128`, hướng `+Y`): Đầu/thân tròn phong cách `starve.io`, hai mắt đen tròn dễ thương nhìn về hướng `+Y` (có để mảng áo trắng/sáng hoặc 6 file thân riêng `BodyTopDown_Char_*.png` để nhận đúng màu áo từng nhân vật).
   - `Spr_Player_Hand_Chibi.png` (`64x64`): Bàn tay tròn nhỏ có viền tối sạch sẽ cho `LeftHand` và `RightHand`.

---

### 2. Bộ 4 Thú Cưng Đồng Hành (`Assets/_Project/Art/Pets/`)
*(Tách 2 góc nhìn: `Preview_pet_*.png` giữ Chibi 3/4 đứng để trưng bày Sảnh chờ & Gacha; `Spr_Pet_*.png` vẽ Top-Down từ đỉnh đầu **mũi hướng lên `+Y` / 12 giờ** xoay 360° trong trận)*

1. **`Pet_Miner` — Thú Khai Thác:** `Preview_pet_miner.png` (Sảnh chờ) & `Spr_Pet_Miner.png` (`256x256`, Top-Down `+Y`) — Chuột chũi Chibi đội mũ thợ mỏ vàng gắn đèn pha trước trán.
2. **`Pet_Lucky` — Thú May Mắn:** `Preview_pet_lucky.png` (Sảnh chờ) & `Spr_Pet_Lucky.png` (`256x256`, Top-Down `+Y`) — Mèo tam thể thần tài đeo chuông vàng và túi lộc đỏ trên lưng.
3. **`Pet_Mechanic` — Thú Thợ Máy:** `Preview_pet_mechanic.png` (Sảnh chờ) & `Spr_Pet_Mechanic.png` (`256x256`, Top-Down `+Y`) — Cáo thợ máy đeo kính bảo hộ xanh ngọc, khăn lam và cờ lê sau lưng.
4. **`Pet_Combat` — Thú Vệ Sĩ:** `Preview_pet_combat.png` (Sảnh chờ) & `Spr_Pet_Combat.png` (`256x256`, Top-Down `+Y`) — Cún Sói Husky đeo vòng cổ giáp gai sắt.

---

### 3. Quái Zombie & 6 Động Vật Hoang Dã (`Assets/_Project/Art/Entities/` & `Animals/`)
1. **Kẻ địch ban đêm (1):**
   - `Spr_Zombie_Normal.png` (`256x256`, Top-Down `+Y`, cỡ `1.0 x 1.0m`): Zombie Chibi tròn `starve.io` nhìn từ đỉnh đầu, da xanh rêu, mắt đỏ phát sáng, hai tay vươn về phía trước (`+Y`).
2. **6 Động vật hoang dã (`512x512`, Top-Down từ đỉnh đầu mũi hướng lên `+Y` / 12 giờ, phân cấp kích thước tự nhiên & `CapsuleCollider2D` dọc thân):**
   - `Spr_Animal_Chicken.png` (`1.0 x 1.0m`) — Gà trắng mào đỏ tròn trịa *(Hiền lành)*.
   - `Spr_Animal_Rabbit.png` (`1.0 x 1.1m`) — Thỏ trắng mũi hồng, hai tai dài áp dọc lưng *(Hiền lành)*.
   - `Spr_Animal_Wolf.png` (`1.1 x 1.8m`) — Sói hoang lông xám bạc, bờm lưng nhọn và răng nanh *(Hung dữ)*.
   - `Spr_Animal_Boar.png` (`1.2 x 2.0m`, ~`2x1`) — Heo rừng lông nâu sẫm, mõm hồng và cặp nanh trắng *(Trung lập)*.
   - `Spr_Animal_Deer.png` (`1.1 x 2.0m`, ~`2x1`) — Hươu nâu đốm trắng có cặp gạc hướng về trước *(Trung lập)*.
   - `Spr_Animal_Bear.png` (`1.5 x 2.4m`) — Gấu nâu thân hình đồ sộ nhất, bờm lưng dày và móng vuốt trước *(Hung dữ)*.

---

### 4. Bộ 20 Công Cụ / Vũ Khí Cầm Tay & 8 Trang Bị (`Assets/_Project/Art/Items/`)
> **Bảng màu 6 bậc vật liệu xuyên suốt toàn game:**
> `Wood` (Gỗ nâu ấm `#A46B3E`) -> `Stone` (Đá xám `#8C939E`) -> `Iron` (Sắt thép sáng `#C8D1DC`) -> `Silver` (Bạc ánh lam nhẹ `#E6F2FF`) -> `Gold` (Vàng hoàng kim `#FFD23F`) -> `Diamond` (Kim cương ngọc lục lam `#3CE8FF`).

- **6 Rìu chặt cây (`Axe`):** `Spr_Tool_WoodAxe`, `Spr_Tool_StoneAxe`, `Spr_Tool_IronAxe`, `Spr_Tool_SilverAxe`, `Spr_Tool_GoldAxe`, `Spr_Tool_DiamondAxe`.
- **6 Cúp đào quặng (`Pickaxe`):** `Spr_Tool_WoodPickaxe`, `Spr_Tool_StonePickaxe`, `Spr_Tool_IronPickaxe`, `Spr_Tool_SilverPickaxe`, `Spr_Tool_GoldPickaxe`, `Spr_Tool_DiamondPickaxe`.
- **6 Kiếm cận chiến (`Sword`):** `Spr_Tool_WoodSword`, `Spr_Tool_StoneSword`, `Spr_Tool_IronSword`, `Spr_Tool_SilverSword`, `Spr_Tool_GoldSword`, `Spr_Tool_DiamondSword`.
- **2 Dụng cụ xây dựng:** `Spr_Tool_Wrench` (Cờ lê thép sửa nhà), `Spr_Tool_Hammer` (Búa tháo dỡ đầu lớn).
- *(Mỗi công cụ trên có bản gắn tay `Held_Tool_*.png` mũi hướng thẳng lên `+Y`, `Pivot = (0.5, 0.18)` cho `HandItemRenderer`).*
- **4 Áo giáp (`Armor`):** `Spr_Equip_Armor_Iron`, `Spr_Equip_Armor_Silver`, `Spr_Equip_Armor_Gold`, `Spr_Equip_Armor_Diamond`.
- **4 Giày tăng tốc (`Shoes`):** `Spr_Equip_Shoes_Iron`, `Spr_Equip_Shoes_Silver`, `Spr_Equip_Shoes_Gold`, `Spr_Equip_Shoes_Diamond`.

---

### 5. Bộ 13 Mỏ Tài Nguyên Thiên Nhiên (`Assets/_Project/Art/Resources/`, `128x128` Top-Down)
1. `Spr_Resource_Tree.png` — Tán cây cổ thụ tròn xếp 2–3 tầng lá xanh mướt kiểu `starve.io`.
2. `Spr_Resource_Grass.png` — Cụm cỏ xanh mềm có vài lá non.
3. `Spr_Resource_WhiteFlower.png` — Bụi hoa cúc trắng nhụy vàng nổi bật trên nền cỏ.
4. `Spr_Resource_Sand.png` — Ụ cát vàng mịn điểm vỏ ốc nhỏ.
5. `Spr_Resource_Stone.png` — Khối đá tảng đa giác bo tròn xám sáng.
6. `Spr_Resource_Coal.png` — Tảng đá găm các vỉa than đen bóng.
7. `Spr_Resource_IronOre.png` — Tảng đá khảm mạch quặng sắt nâu đỏ/ánh kim.
8. `Spr_Resource_SilverOre.png` — Tảng đá khảm tinh thể bạc trắng sáng.
9. `Spr_Resource_GoldOre.png` — Tảng đá khảm vỉa vàng lấp lánh.
10. `Spr_Resource_DiamondOre.png` — Tảng đá sẫm mọc cụm tinh thể kim cương xanh băng.
11. `Spr_Resource_MagicRed.png` — Cụm pha lê ma thuật Đỏ rực.
12. `Spr_Resource_MagicBlue.png` — Cụm pha lê ma thuật Xanh lam.
13. `Spr_Resource_MagicYellow.png` — Cụm pha lê ma thuật Vàng kim.

---

### 6. Bộ 45 Công Trình Xây Dựng & Đạn Pháo (`Assets/_Project/Art/Buildings/`, `128x128` Top-Down)
- **Tường `T1 -> T6` (6 ảnh):** `Spr_Bld_Wall_T1` (Gỗ) .. `Spr_Bld_Wall_T6` (Kim cương) — khối vuông bo góc khít ô `1x1m`, vân vật liệu rõ từng bậc.
- **Cửa `T1 -> T6` (6 ảnh):** `Spr_Bld_Door_T1` .. `Spr_Bld_Door_T6` — cánh cửa thanh ngang có chốt bản lề bên trái để khi mở xoay `90°` cực thật.
- **Tháp Pháo `CannonTower_T1 -> T6` (6 Đế + 6 Nòng xoay + 1 Đạn):**
  - Đế tháp `Spr_Bld_CannonBase_T1..T6.png` (`128x128`)
  - Nòng đại bác `Spr_Bld_CannonHead_T1..T6.png` (`128x128`, miệng nòng chĩa sang **`+X` bên phải**)
  - Đạn đại bác `Spr_Projectile_CannonBall.png` (`64x64`)
- **Tháp Sét `TeslaTower_T1 -> T6` (6 ảnh):** `Spr_Bld_TeslaTower_T1..T6.png` — tháp trụ gắn quả cầu điện hồ quang xanh ở đỉnh.
- **Tháp Năng Lượng `PowerTower_P1 -> P6` (6 ảnh):** `Spr_Bld_PowerTower_P1..P6.png` — trụ lõi năng lượng phát sáng theo cấp `P1..P6`.
- **3 Tháp Hào Quang (`AuraTower`):**
  - `Spr_Bld_AuraTower_SpeedDown.png` (Biểu tượng bông tuyết/làm chậm xanh băng)
  - `Spr_Bld_AuraTower_PowerDown.png` (Biểu tượng khiên vỡ/suy yếu màu tím)
  - `Spr_Bld_AuraTower_Healing.png` (Biểu tượng chữ thập hồi phục công trình màu xanh ngọc)
- **2 Bẫy:** `Spr_Bld_WoodTrap.png` (Bẫy gai gỗ), `Spr_Bld_IronTrap.png` (Bẫy răng cưa thép).
- **4 Trạm chế tạo:** `Spr_Bld_Station_Worktable.png` (Bàn thợ mộc có cưa/bản vẽ), `Spr_Bld_Station_Factory.png` (Xưởng bánh răng cơ khí), `Spr_Bld_Station_Anvil.png` (Đe sắt thợ rèn), `Spr_Bld_Station_Laboratory.png` (Bàn giả kim có bình thuốc màu).
- **7 Công trình sinh tồn:** `Spr_Bld_Campfire.png` (Vòng đá + củi lửa đỏ cam), `Spr_Bld_Torch.png` (Đuốc lửa), `Spr_Bld_Tent.png` (Lều tam giác nhìn từ trên xuống), `Spr_Bld_Storage.png` (Rương gỗ nẹp sắt), `Spr_Bld_WaterPurifier.png` (Thùng lọc nước sạch trong suốt), `Spr_Bld_Toilet.png` (Nhà vệ sinh gỗ nhỏ có mái), `Spr_Bld_Sapling.png` (Chồi cây non 2 lá).

---

### 7. Bộ 27 Icon Vật Phẩm Nguyên Liệu & Nhu Yếu Phẩm (`Assets/_Project/Art/Items/`, `128x128`)
- **Nguyên liệu (13):** `Spr_Item_Wood`, `Spr_Item_Stone`, `Spr_Item_Grass`, `Spr_Item_WhiteFlower`, `Spr_Item_Sand`, `Spr_Item_Coal`, `Spr_Item_IronOre`, `Spr_Item_SilverOre`, `Spr_Item_GoldOre`, `Spr_Item_Diamond`, `Spr_Item_Sapling`, `Spr_Item_Bone`, `Spr_Item_Leather`.
- **Đá ma thuật (3):** `Spr_Item_MagicRed`, `Spr_Item_MagicBlue`, `Spr_Item_MagicYellow`.
- **Thức ăn, Nước uống, Y tế & Tiện ích (11):** `Spr_Item_RawMeat`, `Spr_Item_CookedMeat`, `Spr_Item_EmptyBottle`, `Spr_Item_DirtyBottle`, `Spr_Item_CleanBottle`, `Spr_Item_EmptyBucket`, `Spr_Item_DirtyBucket`, `Spr_Item_CleanBucket`, `Spr_Item_Bandage`, `Spr_Item_Poo`, `Spr_Item_Hearthstone`.

---

### 8. Bộ 8 Ô Nền Địa Hình Seamless (`Assets/_Project/Art/Tilemaps/`, `256x256`, `PPU = 256`)
- `Tile_Grass.png`, `Tile_DirtPath.png`, `Tile_Sand.png`, `Tile_Water.png`, `Tile_DryWater.png`, `Tile_Ocean.png`, `Tile_Hill.png`, `Tile_DarkRock.png`.

---

## PHẦN 5: PROMPT BÀN GIAO ĐỂ DÁN VÀO ĐOẠN HỘI THOẠI MỚI

Khi bạn mở đoạn hội thoại mới, chỉ cần **copy nguyên khung dưới đây** gửi cho AI là có thể bắt tay ngay vào tạo Avatar & ghép đồ họa Bước 13.1 mà không mất thời gian giải thích lại dự án:

```text
Tôi đang làm đồ án game sinh tồn 2D Top-Down Unity 6.2 (URP 2D Lighting, C#, New Input System) tại workspace D:\Semester_5\DoAnCSN\SurvivalGame.
Toàn bộ gameplay, lưu/tải JSON, UI Sảnh chờ 3-Tab Carousel và kiến trúc 7 tầng .asmdef một chiều (Core -> Data -> Systems -> Gameplay -> Systems.Orchestration -> UI -> Editor) đã hoàn thành 100% và đóng băng logic.

Bây giờ chúng ta thực hiện BƯỚC 13.1: Tạo bộ Đồ họa / Avatar 2D Chibi bo tròn phong cách starve.io kết hợp Mine Survival, viết HandItemRenderer hiển thị vũ khí cầm trên RightHand của Player, và viết công cụ Editor 1-Click tự động gán toàn bộ Sprite vào ScriptableObject, Prefab và Tilemap.

Trước khi làm bất kỳ việc gì, hãy đọc kỹ tài liệu đặc tả đầy đủ (danh sách ảnh, hướng xoay +Y/+X theo code, PPU, Pivot) tại:
Docs/Step13_1_Art_Checklist_And_Integration_Guide.md
và kiểm tra các file hiện có trong Assets/_Project/Scripts/Editor/ để giữ thư mục Editor thật gọn sạch. Sau khi đọc xong, hãy đề xuất lộ trình chia đợt tạo & ghép ảnh (ưu tiên Đợt 1: Avatar 6 Nhân vật + 4 Thú cưng + Vũ khí cầm tay HandItemRenderer) để tôi chốt trước khi chạy.
```

