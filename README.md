# Biển Đảo & Em

Game câu cá pixel art màn hình dọc (Unity 6000.5.8f1, URP 2D, bản chơi WebGL trên itch.io).

## Mở dự án
1. Mở bằng Unity Hub, đúng phiên bản **6000.5.8f1**.
2. Mở scene `Assets/Scenes/Beach.unity` (scene chính duy nhất).
3. Bấm Play. Nút test nằm ở menu **BienDao → Test** (cộng xu, dịch chuyển tới hải đăng, xoá save).

## Nguyên tắc của dự án
- **Mọi thứ thấy được là object trong Hierarchy hoặc prefab.** Muốn chỉnh gì thì kéo trong Scene view hoặc sửa ô trong Inspector, không cần sửa code.
- **Không có gì ẩn.** Mọi file dữ liệu / bộ hình game dùng đều nằm trong một ô Inspector trên hệ thống phụ trách nó (vd. `Systems/Fishing` → Fish Database, Fish Sprites; `Systems/Boat` → Boat Database, Ship Art, Zones). Code không tự tải file theo đường dẫn, không tự chạy khi mở Unity. Ô trống thì Console báo lỗi đỏ ghi rõ ô nào. Điền ô trống: **BienDao → Công cụ → Nối file dữ liệu + hình vào hệ thống**.
- **Mọi hình là file PNG** trong `Assets/Art`. Code chỉ vẽ hình trong các công cụ Editor (menu BienDao), để xuất ra PNG một lần. Sau đó PNG có thể vẽ lại bằng tay (Aseprite, Photoshop…). Công cụ xuất hình sẽ **không ghi đè** PNG đã sửa tay.
- **Code lúc chạy chỉ điều khiển**: bật/tắt, di chuyển, đổi khung hình. Hệ thống nào còn tự tạo object hay vẽ hình lúc chạy sẽ hiện dòng `[Audit]` trong Console khi Play. Đích cần đạt: không còn dòng nào (xem mục Công cụ kiểm tra).

## Hierarchy của scene Beach
| Gốc | Chứa gì | Ghi chú |
|---|---|---|
| `World` | Bản đồ **riêng Đảo Dừa**: cát, biển, bến, lều, cây, đá ngầm, thủy cung, tàu phá băng, bộ câu, bộ xương Mosa | Có component `IslandMap`. Đang ở Đảo Băng thì game bỏ cả gốc này |
| `Offshore` | Vật ngoài khơi **dùng chung mọi đảo** (đảo hải đăng) | |
| `Systems` | **Chỉ logic**: mỗi object một hệ thống (Shop, Boat, Sharks…) | Hệ thống giữ ô tham chiếu tới hình trong World / Offshore / prefab |
| `NPCs` | Các NPC (prefab trong `Assets/Prefabs/NPC`) | Vùng chạm / chỗ đứng chỉnh ở component `Interactable` |
| `Main Camera` | Camera (Pixel Perfect + `CameraFollow`), viền tối, phòng thủy cung, phần HUD bám màn hình | |
| `UI` | Canvas giao diện: các màn trong `UI/View/…` | |
| `BeachGame` | Điểm khởi động: **giữ ô nối trực tiếp** tới bản đồ, nhân vật, camera, ánh sáng và từng hệ thống trong `Systems`, rồi bật chúng theo thứ tự | Ô trống → Console liệt kê ô nào, game dừng. Màu ánh sáng đêm chỉnh ở đây |

Quy ước này nằm trong code tại `Assets/Editor/Scene/SceneRoots.cs`. Nếu Hierarchy lộn xộn, chạy **BienDao → Công cụ → Sắp xếp Hierarchy**: menu chỉ đổi cha, giữ nguyên vị trí và tham chiếu, đồng thời gộp các nhóm bị trùng tên.

## Thư mục
```
Assets/
  Scenes/            Beach.unity
  Art/               PNG theo chủ đề (Characters, Fish, Boats, Offshore, UI, Lights…) + Materials
  Prefabs/           Characters, NPC, Sea (cá mập, lao, xác tàu, xoáy nước, thuyền…)
  Resources/         ScriptableObject tải lúc chạy: Data/ (cá, cần, thuyền, thông số kéo cá), *Art.asset (bộ hình), Audio, Shaders
  Animations/        Animator của Player, NPC, lửa trại
  Scripts/           Assembly "BienDao" – code game (namespace Beach)
    Beach/Core/        BeachGame (khởi động), BeachLayout (toạ độ, thứ tự vẽ), Progress / SaveStore (lưu game), Islands
    Beach/Player/      PlayerController
    Beach/Camera/      CameraFollow, VignetteFit
    Beach/Fishing/     câu cá, dữ liệu cá, thông số kéo cá
    Beach/Sea/         thuyền, cá mập, lao, kéo xác, kỳ quan biển, hải đăng, phà
    Beach/Aquarium/    thủy cung
    Beach/Audio/       GameAudio (bộ máy phát) + AudioLibrary (thông số âm thanh)
    Beach/Shop, Upgrade, Inventory, Quest/   các hệ thống gameplay
    Beach/UI/          các View (Canvas) + HeadBadge (icon trên đầu)
    Beach/Scene/       khung chung: IslandMap, PrefabPool, SpriteRig, Interactable, ProceduralAudit…
    Beach/Fx/          hiệu ứng nhỏ gắn vào object: FrameLoop, SineFlicker, Bob, Firefly, WaterSurface…
    Beach/Art/         BeachArt – code vẽ hình gốc (chỉ dùng để xuất PNG và làm đường dự phòng)
    Beach/Pixel/       PixelCanvas, PixelFont (công cụ vẽ pixel)
  Editor/            Assembly "BienDao.Editor" – công cụ trong menu BienDao
    Art/               xuất PNG (ArtBaker + các *ArtBuilder)
    Scene/             đặt object vào scene (*SceneBuilder, SceneRoots)
    Prefabs/           tạo prefab (SeaPrefabBuilder, Player, NPC, Badge)
    UI/                dựng Canvas (Ui*Builder)
    Audio/             luật nhập file âm thanh + tạo thư viện / prefab âm thanh
    Tools/             build itch.io, log, kiểm tra, dữ liệu
  Plugins/WebGL/     cầu nối JavaScript cho bản web
  WebGLTemplates/    trang HTML cho itch.io (mobile)
```

## Menu BienDao
| Menu | Dùng khi |
|---|---|
| **Build WebGL cho itch.io** (test / thật) | Xuất bản chơi web |
| **Dữ liệu/** | Mở bảng dữ liệu cá, cần câu, thuyền, thông số kéo cá để cân bằng game |
| **Test/** | Lúc Play: cộng xu, dịch chuyển thuyền, xoá save |
| **Công cụ/** | Sắp xếp Hierarchy; bật/tắt kiểm tra `[Audit]`; cho phép xuất hình ghi đè PNG đã sửa tay |
| **Đưa vào scene/** | Đặt nhóm object mới vào scene (chạy một lần, chạy lại an toàn) |
| **Dựng lại (đã chạy)/** | Các công cụ đã dùng để tạo PNG / prefab / scene. Chỉ chạy lại khi cần làm lại từ đầu |

Mọi menu dựng scene đều **chỉ thêm thứ còn thiếu**, không đè lên chỉnh tay, có Undo (Ctrl+Z) và tự lưu scene. Bản "dựng lại từ đầu" luôn hỏi trước.

## Cách làm thường gặp
- **Đổi vị trí / hình một vật trên đảo**: chọn trong `World/…`, kéo trong Scene view hoặc thay Sprite trong Inspector.
- **Đổi hình một con vật / vật ngoài biển**: mở prefab trong `Assets/Prefabs/Sea`, hoặc vẽ lại PNG tương ứng trong `Assets/Art`.
- **Âm thanh**: mở `Assets/Resources/Audio/AudioLibrary.asset`. Mỗi hiệu ứng có các biến thể (file + độ to riêng), độ to chung, cao độ, độ lệch cao độ; thêm nhạc nền, chỉnh tiếng sóng / máy thuyền / hải âu ở đây. File mới bỏ vào `Assets/Resources/Audio/Sfx` hoặc `Music` (tự nén đúng chuẩn).
- **Cân bằng game** (độ khó kéo, cần câu, tốc độ thuyền): **BienDao → Dữ liệu**.
- **Cá**: mỗi loài một file trong `Assets/Data/Fish` (số liệu + ô **Hình** kéo PNG vào). Thêm loài: Ctrl+D một file → đổi Mã, số liệu, hình → kéo vào `Systems/Fishing → Fish Database → Species`. Bỏ loài: xoá khỏi danh sách (file lưu ghi theo Mã nên không lệch). Cá thưởng đầu game: `Systems/Fishing → Starter …`; loài của thú săn bằng lao: `Systems/Sharks → Hunted Species`.
- **Thanh kéo cá**: shader `Assets/Art/FightArc/FightArc.shader`. Mọi màu, bán kính, độ dày chỉnh trên `FightArc.mat` (chỉnh lúc Play thấy ngay); 2 con cá nhỏ ở hai đầu = `FightArcFrame.png`. Xem thử không cần Play: object "Xem thử thanh kéo (chỉ Editor)".
- **Nhiệm vụ**: mỗi nhiệm vụ một file trong `Assets/Data/Quests` (Mã, Kiểu, tên, biểu tượng, số lần, thưởng). Chuỗi nhiệm vụ = danh sách trong `Assets/Data/QuestDatabase.asset` (ô `Systems/Quests → Quest Database`), làm từ trên xuống. Thêm: Ctrl+D một file → đổi Mã + nội dung → kéo vào danh sách. File lưu ghi theo Mã nên đổi chỗ / thêm / bỏ không lệch tiến độ.
- **Hội thoại**: mỗi đoạn một file trong `Assets/Data/Dialogues` (người nói, mã chân dung, các câu). Lời chào / lời kết thuyền trưởng gắn trong Quest Database; lời Lão Khải ở `Systems/Lighthouse → Khai Dialogue`.
- **Vùng biển lái thuyền**: chọn `World/Sea/SeaArea`, kéo tay cầm trong Scene view (tâm/đáy, bề ngang, độ xiên, mốc bến, mép từng vùng). Tên + mét từng vùng: **BienDao → Dữ liệu → Mở vùng biển …**. Mỗi đảo một SeaArea riêng.
- **Thêm vật mới cho hệ thống**: đặt object vào `World` (hoặc tạo prefab), thêm ô `[SerializeField]` kèm `[Tooltip]` vào hệ thống trong `Systems`, rồi kéo object vào ô.

## Công cụ kiểm tra (chỉ trong Editor)
- `Logs/biendao_console.txt`: lỗi, cảnh báo, log `[Beach]`/`[BienDao]`/`[Audit]` của lần Play gần nhất.
- `Logs/biendao_editor.txt`: kết quả các menu BienDao và lỗi ngoài lúc Play.
- `[Audit] dựng bằng code lúc chạy: <Hệ thống>.<Hàm> → …`: chỗ còn tạo object / vẽ hình bằng code. Chỉ có trong Editor, bản build bỏ hẳn.

## Đang làm dở
- **Đảo Băng** chưa có scene riêng: đang dựng toàn bộ bằng code (đường dự phòng của các hệ thống). Kế hoạch: scene `Ice.unity` theo đúng quy ước trên. Sau đó sẽ bỏ các đường dự phòng và chuyển `Beach/Art` sang Editor.
