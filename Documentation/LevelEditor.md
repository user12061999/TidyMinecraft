# Thiết kế và kiểm tra màn chơi

## Chơi theo tiến trình

Chọn **Blocky Tidy → Play Cedar Cabin** với `Level File` để trống. Ba màn đầu là `FirstSteps` (6 món), `Stacks` (12 món) và `Bedroom` (30 món). Màn đầu hướng dẫn cách nhặt táo và dùng khay, màn thứ hai giới thiệu vật phẩm bị che. Bảy màn tiếp theo đều có 30 món: `PottingBench`, `Toadstools`, `Harvest`, `BrewRoom`, `Crossroads`, `NightShift`, `MasterCrafter`. Để thiết kế trong xưởng, nhân bản `PottingBench` rồi mở bản sao. Các màn dùng `workshop: true` tải prefab `Workshop` từ ItemCatalog.

Khi thắng, game lưu mốc màn tiếp theo trong PlayerPrefs (`BlockyTidy.Campaign.v1`). Bấm **Next Level** hoặc chờ 2,5 giây. Sau màn 10, **Play From Start** bắt đầu lại từ màn đầu. Nếu thoát ở màn cuối rồi mở lại, game cho chơi lại màn cuối. Tiến trình giữa chừng trong một màn không được lưu. **Restart** chơi lại màn hiện tại.

## Trợ giúp

Chờ đồ bay xong trước khi dùng. **Restart** khôi phục bố cục và số ô ban đầu.

- **Undo** hoàn tác một lần nhặt gần nhất, kể cả khi vừa thua vì đầy khay. Không hoàn tác liên tiếp hai lần.
- **Hint** tô sáng một món theo lời giải tìm được từ trạng thái hiện tại. Nếu vượt thời gian tìm kiếm, game báo chưa có gợi ý.
- **Shuffle** đổi nhóm vật phẩm còn trong phòng, giữ nguyên khay và rương. Chỉ áp dụng khi tìm được lời giải, một lần mỗi lượt chơi. Khi xáo thành công, lịch sử Undo được xóa.
- **+1 Slot** tăng thêm một ô khay, một lần mỗi lượt chơi. Cần dùng trước khi khay đầy.

## Công cụ thiết kế

**Levels** liệt kê các tệp JSON trong `Assets/_Game/Resources`. **Duplicate** sao chép tệp đang chọn trên đĩa. Bấm **Load** để mở bản sao. Dùng **Save As** để sao chép cả thay đổi chưa lưu của bản nháp. Muốn thêm màn vào tiến trình, bổ sung đường dẫn tương đối trong `Campaign.Rooms` theo đúng thứ tự chơi, bỏ đuôi `.json`.

**IDs & blocker links** hiện số thứ tự và đường nối giữa các món che nhau. Cảnh báo bao gồm vật phẩm vượt khỏi giới hạn ngang của `Shell`, collider giao nhau và vùng chạm ban đầu quá nhỏ. Cảnh báo mang tính gợi ý vì collider có thể rộng hơn hình hiển thị. Chọn biểu tượng trên bảng vật phẩm để xem trước mô hình tại con trỏ.

**Auto Play** tìm lời giải rồi thử từng lần chạm trong Play Mode. Nếu không chạm được, xem số ID trong Console. **Restart** dừng tự chơi. Cả **Auto Play**, **Playtest** và scene có `Level File` được gán riêng đều không lưu tiến trình chiến dịch.

## Quy trình

1. Mở **Blocky Tidy → Level Editor**. Chọn `Bedroom` rồi bấm **Load**, hoặc bấm **New**. Unity sẽ mở scene thiết kế riêng. Lưu thay đổi ở scene hiện tại nếu được hỏi.
2. Chọn biểu tượng vật phẩm, đặt **Brush layer**, rồi nhấp trong Scene View. Nhấn `Esc` để trở lại chế độ chọn. Dùng **Align scene to gameplay camera** để xem theo góc camera của game.
3. Chọn một món và bấm **Inspect selected blockers** để xem những món phải nhặt trước. Số thứ tự bắt đầu từ 1, tính theo danh sách con của `Items` trong Hierarchy. Di chuyển hoặc sắp xếp lại vật phẩm có thể làm thay đổi kết quả.
4. Bấm **Rebuild orders from item counts** nếu muốn thay toàn bộ danh sách đơn bằng các nhóm tối đa ba món. Chỉnh thứ tự đơn, số rương mở và sức chứa khay trước khi kiểm tra.
5. Bấm **Validate** sau mỗi lần sửa. Khi có đường thắng, nhặt theo dãy số hiển thị. Chờ mọi vật phẩm bay xong, kể cả từ khay vào rương, trước khi nhặt món tiếp theo.
6. Dùng **Playtest** để kiểm tra khả năng chạm từng món trong bản nháp. Dùng **Save As** để lưu màn mới vào `Assets/_Game/Resources`; **Save JSON** ghi lại vào tệp nguồn. Để dùng màn mới trong scene `Gameplay`, gán JSON vào `Level File` của `CabinGame`.

## Đọc kết quả Validate

- **Winning order**: tìm được một cách thắng theo luật rương, khay và vật phẩm che nhau. Kiểm tra bằng Playtest để xác nhận vùng chạm thực tế.
- **No winning order**: đã thử hết các lựa chọn khi chờ từng lượt hoàn tất. Thử đưa đơn của các món phía trên lên trước hoặc tăng sức chứa khay.
- **Search limit reached**: chưa kết luận được. Công cụ giới hạn tìm kiếm ở 20.000 lượt thử, 500 ms hoặc độ sâu 512 lượt để tránh giữ Unity Editor quá lâu.

## Đổi hình vật phẩm, phòng và rương

Các mesh trong `Assets/_Game/Prefabs/Models` được tạo bằng `Tools/VoxelModels` (cần Python có `numpy` và `numba`). Sửa hình hoặc màu trong `items.py`, `room.py` hoặc `hud.py`, rồi chạy `python Tools/VoxelModels/build.py`. Unity tự nạp lại mesh, prefab và ItemCatalog giữ nguyên liên kết. Biểu tượng trên bảng vật phẩm là ảnh riêng trong `Assets/_Game/Prefabs/Items`.
