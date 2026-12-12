# Nghỉ Lễ · Đếm ngược ngày lễ

Nghỉ Lễ là widget nổi cho Windows. Bản portable v2 có giao diện riêng cho chín dịp ở cả hai bố cục đồng hồ, **Dọc** (200 × 250 px) và **Ngang** (360 × 84 px). Đồng hồ và hiệu ứng chạy offline. Hiệu ứng trên đồng hồ chạy tối đa 12 khung hình mỗi giây ở giao diện gốc và 24 ở Phiên bản 2. Hiệu ứng dừng khi đồng hồ được ẩn.

## Tạo `NghiLe.exe` từ mã nguồn trên Windows

Bản portable WPF cần Windows PowerShell và trình biên dịch `csc.exe` của .NET Framework 4.x. Nếu lấy mã nguồn bằng lệnh bên dưới, máy cần có Git.

1. Mở **Windows PowerShell** tại thư mục bạn muốn lưu dự án, rồi chạy hai lệnh sau.

   ```powershell
   git clone https://github.com/hung-np/NghiLe.git
   cd NghiLe
   ```

   Bạn cũng có thể chọn **Code → Download ZIP** trên GitHub, giải nén và mở PowerShell tại thư mục chứa `README.md` và `portable`.

2. Nếu Nghỉ Lễ đang chạy, chọn **Thoát Nghỉ Lễ** từ biểu tượng ở khay hệ thống. Chạy lệnh sau từ thư mục dự án.

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\portable\Build.ps1
   ```

3. Khi build xong, tệp `NghiLe.exe` nằm cùng thư mục với `README.md`. Bấm đúp vào tệp để mở widget hoặc chạy lệnh dưới đây.

   ```powershell
   .\NghiLe.exe
   ```

## Mở trên Windows

1. Bấm đúp `NghiLe.exe` trong thư mục này. Bản portable dùng WPF và .NET Framework có sẵn trên máy kiểm tra. Bạn có thể chạy từ Downloads.
2. Kéo mặt đồng hồ để di chuyển. Kéo trực tiếp một cạnh hoặc góc widget để đổi kích thước theo tỉ lệ của bố cục hiện tại, xuống tới **45%**. Con trỏ đổi hướng theo cạnh đang chọn. Ở bố cục dọc từ **160 × 200 px** trở xuống, widget ẩn dòng ngày và múi giờ rồi tăng cỡ tên năm và số ngày. Bạn cũng có thể dùng phím mũi tên trên thanh **Kích thước widget** trong **Tùy chọn → Hiển thị**. **F2** mở cài đặt và **Esc** quay về đồng hồ.
3. **Cài đặt** mở trong cửa sổ riêng có thể kéo giãn. Các tab **Ngày lễ**, **Sắp tới**, **Thêm ngày**, **Tùy chọn**, **Nhạc** và **Hẹn giờ** nằm bên trái khi đủ chỗ và chuyển lên đầu khi cửa sổ nhỏ. Trong tab **Ngày lễ**, tờ lịch phía trên cho biết dịp đang đếm ngược, ngày dương lịch và số ngày còn lại. Bên dưới là bảy ngày nghỉ lễ và hai ngày kỷ niệm. Mỗi thẻ có tranh minh họa, tên dịp và ngày âm hoặc dương lịch. Bấm vào thẻ để theo dõi hoặc bỏ theo dõi. Các thẻ xếp thành một cột khi thu hẹp cửa sổ. Khi dùng lần đầu, **Tết Nguyên đán** được tích sẵn. Bộ đếm mặc định chọn dịp gần nhất trong các dịp bạn theo dõi. Trong **Tùy chọn → Hiển thị**, có thể đổi bố cục **Dọc** hoặc **Ngang**, **Luôn nổi**, **Mô hình 3D**, **Chuyển động** và **Độ đậm kính**. Mô hình 3D bật mặc định cho chín dịp có sẵn. Tắt công tắc để dùng hình minh họa 2D. Lựa chọn này lưu tự động. Bấm **Xong** để quay về đồng hồ.
4. Nút × ẩn cửa sổ. Bấm biểu tượng hoa ở khay hệ thống, xem thêm trong dấu mũi tên ^ nếu cần, hoặc mở lại `NghiLe.exe` để hiện widget. Bấm phải vào biểu tượng và chọn **Thoát Nghỉ Lễ** để dừng ứng dụng.
5. Để Nghỉ Lễ tự mở lúc đăng nhập, bật **Mở cùng Windows** trong **Tùy chọn → Khởi động**. Công tắc mặc định tắt trên máy mới và chỉ áp dụng cho tài khoản Windows đang dùng. Khi nâng cấp từ Hẹn Tết hoặc Nhịp Ngày, thoát phiên bản cũ rồi mở `NghiLe.exe` từ cùng thư mục. Mục khởi động do bản cũ tạo trong thư mục đó sẽ trỏ sang tệp mới. Nếu chuyển ứng dụng sang thư mục khác, mở tệp ở vị trí mới rồi bật công tắc lại.

Ứng dụng tiếp tục dùng `%LOCALAPPDATA%\HenTet\settings.json` sau khi đổi tên. Tệp này lưu đơn vị hiển thị bộ đếm, vị trí, kích thước, bố cục, các dịp đã chọn, chế độ luôn nổi, hiệu ứng và độ đậm kính. Nếu tệp chưa có, ứng dụng vẫn đọc tùy chọn từ `%LOCALAPPDATA%\Nocturne\settings.json` để giữ vị trí và kích thước của bản cũ hơn.

Dùng công tắc **Đào / Mai** trên thẻ **Tết Nguyên đán** trong tab **Ngày lễ** để đổi giữa **Cành đào và bánh chưng** và **Cành mai và bánh tét**. Ở giao diện gốc, cả hai cảnh 3D đặt tờ lịch Tết trên khay sơn mài. Phiên bản 2 có tiểu cảnh 3D riêng cho cả chín dịp. Cảnh Tết Âm lịch dùng cổng xuân và đôi đèn lồng, Giỗ Tổ có chim Lạc chạm nổi, Trung thu có đèn ông sao bên vầng trăng khảm trai và Giáng sinh có quả châu pha lê dưới nhánh thông. Tết Dương lịch có pháo hoa trên phố ven sông. Dinh Độc Lập có sân vườn và hồ nước, Quốc tế Lao động có bánh răng bọc viền đồng và mũ bảo hộ, Quốc khánh có cờ và bậc thềm Quảng trường Ba Đình, còn Nhà hát Lớn có đèn hắt và cửa vòm sáng. Lựa chọn được lưu và áp dụng cho cả màn đếm ngược lẫn lời chúc năm mới. Khi bật **Chuyển động**, cành hoa đung đưa và cánh hoa rơi nhẹ. Các cảnh 3D khác có chuyển động riêng, như cờ bay, bánh răng quay và đèn lồng đung đưa.

Bật **Phiên bản 2** ở đầu cửa sổ **Cài đặt**, cạnh nút đóng, để đổi bố cục của widget chính và các widget bổ sung. Widget dọc đặt tên dịp lên đầu, tranh ở giữa và số đếm bên dưới. Widget ngang đưa tranh sang mép phải, với số đếm chính bên trái và giờ, phút, giây ở giữa. Lựa chọn áp dụng cho cả chế độ 2D lẫn 3D, mặc định tắt và được lưu khi mở lại ứng dụng. Khung tranh V2 lên ánh vàng khi còn 7 ngày, sáng hơn trong 24 giờ cuối và thêm ánh lấp lánh trong ngày lễ theo giờ Việt Nam. Công tắc **Chuyển động** điều khiển chuyển động của các hiệu ứng.

## Ngày cá nhân

Mở **Cài đặt → Thêm ngày**, chọn **Sinh nhật** hoặc **Ngày đặc biệt**, chọn ngày và tháng dương lịch rồi bấm **Thêm ngày**. Bạn có thể đặt tên hiển thị, sửa ngày đã lưu hoặc bỏ chọn để tạm dừng theo dõi. Ngày cá nhân tự lặp lại. Riêng ngày 29/02 đếm đến lần xuất hiện tiếp theo trong năm nhuận.

Trong **Thêm ngày → Lịch**, chọn **Âm lịch Việt Nam** để thêm ngày giỗ, sinh nhật hoặc ngày kỷ niệm theo âm lịch. Chọn lặp theo **Tháng thường**, **Chỉ tháng nhuận** hoặc **Tháng thường và tháng nhuận**. Với ngày 30, chọn dùng ngày cuối tháng (29) khi tháng thiếu hoặc chờ tháng có ngày 30. Mặc định dùng tháng thường và ngày cuối tháng. Form hiển thị ngày dương của lần tới trước khi lưu. Ngày âm dùng dữ liệu ngoại tuyến 2026–2036 và hỗ trợ ghim widget, nhắc ngày, lịch tháng, sao lưu và khôi phục. Nếu hết ngày phù hợp trong dữ liệu, form sẽ báo rõ.

Widget ưu tiên lời chúc ngày cá nhân khi đến đúng ngày theo giờ Việt Nam. Giao diện sinh nhật có ánh nến lung linh, sao nhấp nháy và hoa giấy rơi. Tùy chọn **Chuyển động** áp dụng cho widget và khung xem trước trong tab **Thêm ngày**.

## Thêm widget độc lập

Mở **Cài đặt → Tùy chọn**, rồi bấm **Thêm widget** trong mục **Widget bổ sung** ở đầu tab. Bạn cũng có thể chọn **Thêm widget** từ biểu tượng Nghỉ Lễ ở khay hệ thống. Mỗi lần bấm sẽ mở thêm một cửa sổ đếm ngược. Trong cửa sổ cài đặt của widget đó, chọn **Dịp đếm ngược**, **Bố cục** và kích thước. Danh sách dùng chung các ngày lễ và ngày cá nhân đang bật trong Nghỉ Lễ.

Kéo mặt đồng hồ để di chuyển từng widget, hoặc kéo viền để đổi kích thước. Bấm **×** trên một widget để ẩn riêng nó. Vào mục **Widget bổ sung** ở khay hệ thống để mở lại từng cửa sổ hoặc **Hiện tất cả widget**. Muốn gỡ một widget, mở cài đặt ngay trên widget đó và chọn **Gỡ widget này**. Mỗi cửa sổ nhớ dịp, vị trí, bố cục, kích thước và trạng thái ẩn qua lần mở sau.

## Tiết kiệm pin và giảm sáng

Trong **Cài đặt → Tùy chọn → Tiết kiệm pin**, bật **Dừng chuyển động khi dùng pin** để giữ hình tĩnh khi laptop chạy bằng pin. Chuyển động tự tiếp tục khi cắm điện nếu bạn đã bật **Chuyển động**. Bộ đếm và lời nhắc vẫn hoạt động.

Bật **Giảm sáng theo giờ** và chọn giờ bắt đầu, giờ kết thúc theo đồng hồ Windows. Khung giờ có thể qua nửa đêm, chẳng hạn từ 22:00 đến 06:00.

## Sao lưu và khôi phục

Trong **Cài đặt → Tùy chọn → Sao lưu và khôi phục**, bấm **Sao lưu** để lưu tệp JSON. Tệp chứa ngày cá nhân, dịp theo dõi, dịp ghim, lời nhắc và tùy chọn widget, kể cả tùy chọn thú cưng. Khi đổi máy hoặc cần lấy lại cấu hình, bấm **Khôi phục**, chọn tệp rồi xác nhận. Widget áp dụng ngay sau khi lưu thành công. Tệp nhạc được quản lý trong thư mục `nhac`.

## Ghim dịp lên widget

Vào **Cài đặt → Sắp tới** và bấm **Ghim** cạnh dịp muốn theo dõi trên mặt widget. Bạn có thể ghim đến ba dịp, gồm ngày lễ hoặc ngày cá nhân đang theo dõi. Nếu bạn chưa chọn dịp chính, bộ đếm lớn ưu tiên dịp ghim đầu tiên có mốc sắp tới. Các dịp ghim còn lại hiện tên và số ngày trong một hàng ở dưới. Chọn một ô trong hàng này để đưa dịp đó lên bộ đếm lớn.

Bấm **Bỏ ghim** trong **Sắp tới** để bỏ một dịp. Widget tự lưu các dịp ghim. Khi bỏ theo dõi hoặc xóa một ngày cá nhân, dịp đó cũng được gỡ khỏi danh sách ghim.

## Dịp sắp tới và nhắc ngày

Mở tab **Sắp tới** trong Cài đặt, nhấn **F3** khi widget nhận tiêu điểm, hoặc chọn **Dịp sắp tới** từ biểu tượng ở khay hệ thống. Danh sách xếp các dịp đang theo dõi theo thứ tự ngày, kèm ngày dương lịch và số ngày còn lại. Dịp đã bắt đầu vẫn hiện trong thời gian diễn ra.

Trên mặt đồng hồ, cuộn xuống để xem dịp kế tiếp hoặc cuộn lên để xem dịp trước. Khi Cài đặt đang mở, đặt con trỏ lên các chữ số của đồng hồ để chuyển dịp. Cuộn bên trong Cài đặt sẽ cuộn nội dung của tab. Khi dùng bàn phím, nhấn **Page Down** hoặc **Page Up**. Với ít nhất hai dịp đang theo dõi, bạn có thể lướt theo vòng. Đồng hồ giữ dịp bạn vừa cuộn tới, kể cả khi ẩn widget hoặc mở lại ứng dụng. Cuộn tiếp để đổi dịp. Khi dịp đã hết hoặc bạn bỏ theo dõi, đồng hồ tự chọn lại dịp gần nhất.

Trong tab **Sắp tới**, bấm **Xem lịch tháng** để mở lịch âm – dương Việt Nam từ tháng 1/2026 đến tháng 12/2036. Số lớn là ngày dương, số nhỏ là ngày/tháng âm, chữ N chỉ tháng nhuận. Ngày có dịp đang theo dõi có dấu chấm. Bấm vào ngày đó để xem tất cả các dịp trùng ngày và đặt nhắc cho từng dịp. Hai nút mũi tên chuyển tháng, **Hôm nay** trở về ngày hiện tại và **Xem danh sách** mở lại danh sách sắp tới. Dữ liệu đầu tháng âm được nhúng trong tệp thực thi để dùng offline. [Bảng ngày sóc và tiết khí theo giờ Việt Nam của Hồ Ngọc Đức](https://www.informatik.uni-leipzig.de/~duc/amlich/DuLieu/Sun-Moon-2020.html)

Trên mỗi dòng, chọn **Trước 7 ngày**, **Trước 1 ngày**, **Đúng ngày** hoặc **Không nhắc**. Mặc định các dịp đều tắt nhắc. Nghỉ Lễ gửi thông báo Windows từ **9:00 giờ Việt Nam** vào ngày nhắc khi ứng dụng đang chạy, kể cả lúc widget ẩn. Nếu bạn mở ứng dụng sau 9:00 trong ngày đó, thông báo sẽ xuất hiện khi mở. Bấm thông báo để xem danh sách.

## Chế độ thú cưng

Tab **Thú cưng** hiện được ẩn khỏi Cài đặt. Hướng dẫn dưới đây dành cho phiên bản có tab này.

Mở **Cài đặt → Thú cưng** và bật chế độ. Bạn có thể chọn **Mèo**, **Chó** hoặc **Hắc Long**, thời gian chờ **1, 5 hoặc 15 phút**, vị trí gần đầu hoặc cuối thanh tác vụ chính, và chế độ chuyển động. Thanh **Kích thước thú cưng** chỉnh từ **50% đến 200%** và cập nhật hình xem trước. Với chế độ **Thỉnh thoảng**, chó xen kẽ đi bộ với vẫy đuôi, đánh hơi, vươn vai, nhảy và nằm ngủ. Chọn **Đi qua lại** để Hắc Long đi liên tục bằng bộ 15 khung đi bộ. Chọn **Ở yên** để thú cưng đậu tại một chỗ. Rồng đi từ đầu đến cuối thanh tác vụ rồi quay mặt để đi về.

Chọn **Hiện cả hai** trong Cài đặt hoặc ở khay hệ thống để giữ đồng hồ cùng thú cưng trên màn hình. **Hiện thú cưng ngay** chuyển sang chỉ hiện thú cưng. Khi chỉ hiện đồng hồ, thời gian chờ được tính từ lần cuối bạn thao tác với đồng hồ hoặc từ lúc đóng Cài đặt.

Thú cưng chạy và đậu ngay phía trên thanh tác vụ. Nhập **Tên thú cưng** rồi bấm **Lưu tên** trong tab **Thú cưng**. Bấm nhẹ vào thú cưng để hiện tên. Chó vẫy đuôi, mèo dụi đầu. Giữ chuột rồi kéo để nhấc thú cưng lên. Chó và mèo co chân, quẫy nhẹ, quay mặt theo hướng kéo và giữ hướng đó khi đáp xuống vị trí mới. Khi Windows tự ẩn thanh tác vụ, thú cưng đậu gần mép màn hình và chừa lối để gọi thanh tác vụ lên. Khi thanh tác vụ hiện lại, thú cưng trở về mép trên. Thú cưng tạm ẩn khi có ứng dụng toàn màn hình.

Nhắc ngày vẫn chạy. Bấm biểu tượng Nghỉ Lễ ở khay hệ thống để mở lại đồng hồ, hoặc chọn **Ẩn khỏi màn hình** để ẩn cả đồng hồ lẫn thú cưng.

## Hẹn giờ

Mở **Cài đặt → Hẹn giờ** hoặc chọn **Hẹn giờ** từ khay hệ thống. Nhập giờ, phút, giây, hoặc chọn **5 phút**, **30 phút** hay **1 giờ**, rồi bấm **Bắt đầu**. Khi sửa thời lượng bằng **Áp dụng** hoặc Enter, bộ đếm dùng thời lượng mới và giữ trạng thái đang chạy hoặc tạm dừng.

- **Nhiều bộ hẹn giờ.** Bấm **+ Thêm bộ hẹn giờ**, nhập **Tên bộ đếm** rồi bấm **Lưu tên**. Danh sách hiển thị trạng thái và nút điều khiển của từng bộ. Chọn một bộ để sửa thời lượng, mở widget riêng hoặc xóa bộ đó.
- **Mốc đã lưu.** Nhập thời lượng và **Tên mốc**, rồi bấm **Lưu mốc**. Chọn mốc đã lưu và bấm **Dùng** để áp dụng tên và thời lượng cho bộ đang chọn. Lưu lại cùng tên để cập nhật mốc. Các mốc có trong tệp sao lưu.
- **Chu kỳ tập trung.** Bấm **Dùng chu kỳ tập trung** để dùng mặc định 25 phút tập trung, 5 phút nghỉ. Chỉnh thời lượng và bấm **Lưu chu kỳ**. Bật **Tự chuyển chặng** để tự bắt đầu chặng kế tiếp. Khi tắt tùy chọn này, nút chính sẽ bắt đầu chặng kế tiếp khi bạn bấm. **Đặt lại** đưa chu kỳ về đầu chặng tập trung.

**Mở widget nổi** hoặc **Thu gọn** để xem từng bộ đếm trên màn hình. Dải thu gọn hiển thị tên, số đếm và vạch tiến độ. Nút chính dùng để bắt đầu, tạm dừng, tiếp tục hoặc bắt đầu lại. Bấm chuột phải để chọn **+1 phút** khi đang chạy hoặc tạm dừng, hoặc **Đặt lại**. Kéo phần trống để di chuyển và kéo cạnh hoặc góc để đổi kích thước. Có thể dùng Ctrl + phím mũi tên để di chuyển, Ctrl + dấu cộng hoặc trừ để đổi kích thước và Ctrl + M để chuyển dạng hiển thị.

Khi một bộ hết giờ, Nghỉ Lễ phát âm báo và gửi thông báo Windows có tên bộ đó. Bấm thông báo để mở đúng bộ hẹn giờ. Bộ đếm thường hiện thời gian quá giờ với dấu cộng, ví dụ **+00:02:18**. Trạng thái và vị trí từng widget được lưu trên máy. Nếu một mốc kết thúc đã qua trong lúc ứng dụng thoát hoặc máy ngủ, Nghỉ Lễ gửi thông báo khi hoạt động trở lại. Nếu đã bật tự chuyển chặng, chặng kế tiếp bắt đầu tại thời điểm ứng dụng xử lý mốc hết giờ.

### Đồng hồ bấm giờ

Trong **Cài đặt → Hẹn giờ → Bấm giờ**, bấm **Bắt đầu** để đếm lên. Khi đồng hồ đang chạy, bấm **Ghi mốc** để lưu thời gian của vòng vừa kết thúc và tổng thời gian từ lúc bắt đầu. **Tạm dừng** giữ thời gian và các vòng đã ghi. **Tiếp tục** đếm tiếp từ vị trí đã dừng. **Đặt lại** xóa thời gian và các vòng của phiên hiện tại.

Phiên bấm giờ được lưu trên máy. Đổi tab hoặc đóng cửa sổ Cài đặt vẫn giữ phiên. Khi mở lại Nghỉ Lễ, phiên đang chạy tính thêm thời gian đã trôi qua.

### Hẹn giờ nâng cao

Chọn một bộ hẹn giờ, rồi bấm **Nâng cao…**. Các tab trong cửa sổ này gồm:

- **Chuỗi** cho phép thêm các chặng có tên và thời lượng riêng. Kéo thả hoặc dùng **Lên** và **Xuống** để sắp xếp. Với mỗi chặng, chọn tự chuyển hoặc chờ bấm nút chính. **Bỏ qua chặng** nằm ở tab Hẹn giờ, menu chuột phải của dải thu gọn và khay hệ thống.
- **Lịch chạy** đặt một lần hoặc theo các ngày trong tuần. Có thể **Bỏ qua lần tới** và **Tạm dừng lịch**. Lịch dùng múi giờ của Windows. Nếu bỏ lỡ khi ứng dụng đã thoát, Nghỉ Lễ xử lý lần đến hạn gần nhất khi mở lại. Nếu bộ hẹn giờ đang bận, ứng dụng báo đã đến lịch và giữ phiên đang chạy.
- **Cảnh báo** nhận nhiều mốc báo trước, ví dụ `5, 1`, và có âm báo riêng cho mỗi bộ. Bấm thông báo hết giờ hoặc mở danh sách cảnh báo để chọn **Đã xong** hay **Nhắc lại sau 5 phút**.
- **Phím tắt** gán một tổ hợp **Ctrl + Alt + phím chức năng** để chạy một mốc đã lưu khi Nghỉ Lễ đang mở. Từ khay, chọn **Điều khiển hẹn giờ** để xem các bộ đang chạy theo thứ tự sắp hết giờ, mở bộ đếm, tạm dừng hoặc cộng thêm một phút.
- **Nhật ký** ghi thời lượng dự kiến, thời gian thực tế và trạng thái các chặng tập trung. Bật **Ghi vào nhật ký tập trung** cho các chặng tùy chỉnh cần ghi. Có thể xem hôm nay, 7 ngày qua hoặc toàn bộ và xuất khoảng đang xem ra CSV. Thời gian tạm dừng được trừ khỏi thời gian thực tế.

Trong **Thêm ngày**, nhập **Giờ sự kiện** theo giờ Việt Nam. Để trống để dùng 00:00. Bấm **Hẹn giờ** trên dòng sự kiện để chọn nhắc trước hoặc đếm đến giờ hẹn. Nếu sửa ngày hoặc giờ sự kiện, mốc liên kết cập nhật theo. Lịch nhắc theo ngày cá nhân tiếp tục áp dụng cho các lần lặp, còn chế độ đếm đến giờ sự kiện có thể lưu lịch lại để đếm đến kỳ kế tiếp.

## Phát nhạc

Đặt tệp MP3, WAV hoặc M4A trực tiếp vào thư mục `nhac` cạnh `NghiLe.exe`. Vào **Cài đặt → Nhạc**, chọn bài rồi bấm **Bắt đầu phát**. Bấm nút này khi chưa chọn bài sẽ phát từ đầu danh sách. Khi đang nghe, chọn bài khác sẽ dừng bài hiện tại và chờ bạn bấm **Bắt đầu phát**. Danh sách sắp theo tên tệp và tự cập nhật khi mở mục Nhạc hoặc khi chuyển bài. Sau khi bắt đầu phát, ứng dụng phát lần lượt và quay về bài đầu khi hết danh sách. Nhạc tiếp tục khi quay về đồng hồ và dừng khi thoát ứng dụng.

Bản portable có nút **Thêm nhạc…** để chọn nhiều tệp và sao chép vào thư mục `nhac`. Tệp trùng tên được bỏ qua. **Mở thư mục nhạc** mở nơi quản lý tệp. Bấm đúp bài hát hoặc nhấn Enter để phát ngay. Dùng **Bài trước**, **Bài sau**, **Tạm dừng/Tiếp tục** và **Dừng** để điều khiển, kéo thanh tiến độ để tua và thanh âm lượng để chỉnh tiếng. **Ngẫu nhiên** chọn bài tiếp theo ngẫu nhiên, **Lặp một bài** phát lại bài hiện tại khi hết. Nếu tắt lặp một bài, danh sách tiếp tục lặp như trước. Âm lượng và hai chế độ phát được lưu khi mở lại ứng dụng.

Bản Tauri dùng thư mục `nhac` ở gốc dự án khi chạy chế độ phát triển hoặc cạnh tệp thực thi khi build. Các tệp nhạc riêng nằm ngoài Git và gói phát hành.

## Lịch đếm ngược

Trong **Tùy chọn → Đếm ngược → Đơn vị hiển thị**, chọn **Theo ngày**, **Theo tuần** hoặc **Theo tháng** để đổi cách hiển thị thời gian tới cùng một dịp. Tuần gồm bảy ngày. Tháng được tính theo lịch từ thời điểm hiện tại đến ngày lễ. Số ngày lẻ hiện cạnh đơn vị, và bộ đếm vẫn hiển thị giờ, phút, giây. Lựa chọn được lưu tự động và mặc định là **Theo ngày**.

Bản portable đếm tới 00:00 giờ Việt Nam, giữ giao diện của dịp đang diễn ra và tự chuyển sau khi hết ngày hoặc kỳ nghỉ. **Tết Nguyên đán**, **Trung thu** và **Giáng sinh** hiện lời chúc khi bộ đếm về 0.

**Ngày Văn hóa Việt Nam** là ngày nghỉ 24/11 Dương lịch hằng năm, bắt đầu từ 2026. Widget dùng hình Nhà hát Lớn Hà Nội cách điệu và hiển thị màn hình kỷ niệm trong ngày 24/11. [Nghị quyết 28/2026/QH16](https://xaydungchinhsach.chinhphu.vn/toan-van-nghi-quyet-so-28-2026-qh16-ve-phat-trien-van-hoa-viet-nam-119260508142130402.htm)

Các bảng âm lịch bao phủ **2026–2036** cho [Tết Nguyên đán](https://www.qppstudio.net/global-holidays-observances/tet-nguyen-dan-vietnamese-new-year.htm), [Giỗ Tổ Hùng Vương](https://time.so/holidays/vietnam/hung-kings-commemoration-day/) và [Trung thu](https://vietnam-calendar.com/holidays/mid-autumn-festival).

Bộ đếm **Tết Nguyên đán** luôn về 0 lúc 00:00 mùng 1 Tết. Năm Đinh Mùi 2027, mốc là **06/02/2027**. Lời chúc Tết hiển thị từ mùng 1 đến hết ngày **10/02/2027**. Giao diện **Quốc khánh 2027** giữ từ **02/09** đến hết **05/09** theo lịch nghỉ khối hành chính. Các năm ngoài lịch nghỉ đã nhập dùng ngày chính lễ. [Thông báo của Bộ Nội vụ](https://baochinhphu.vn/nghi-tet-am-lich-2027-keo-dai-7-ngay-nghi-quoc-khanh-4-ngay-102261010095648278.htm)

## Phát triển bản Tauri 2 + React + TypeScript

Máy kiểm tra có Windows ARM64, WebView2 Runtime và Node v24 do Codex cung cấp. Để build Tauri, cài [Node.js 24 LTS hoặc mới hơn có npm](https://nodejs.org/en/download), [Rust qua rustup](https://rustup.rs/), và [Microsoft C++ Build Tools theo hướng dẫn Tauri](https://v2.tauri.app/start/prerequisites/). Trong Visual Studio Installer chọn **Desktop development with C++**, Windows SDK và bộ công cụ C++ ARM64 nếu build cho ARM64. Mở terminal mới sau khi cài.

```powershell
node --version
npm.cmd --version
rustup show
npm.cmd install
npm.cmd test
npm.cmd run tauri dev
```

Build bộ cài NSIS cho ARM64:

```powershell
rustup target add aarch64-pc-windows-msvc
npm.cmd run tauri build -- --target aarch64-pc-windows-msvc
```

Trên máy Windows x64, thay target bằng `x86_64-pc-windows-msvc`. Tauri ghi bộ cài vào `src-tauri/target/<target>/release/bundle/nsis/`. Dự án cấu hình kèm bộ cài offline WebView2 để cài được trên máy chưa có runtime. [Đóng gói Tauri trên Windows](https://v2.tauri.app/distribute/windows-installer/).

Giao diện Tauri dùng tên Nghỉ Lễ. Cấu hình đóng gói giữ tên bộ cài Hẹn Tết, tên binary Rust và định danh ứng dụng cũ để duy trì đường dẫn cài đặt và vùng dữ liệu của phiên bản trước.

Chỉnh giao diện React trong `src/style.css`, cành đào và hạt mưa trong `src/Weather.tsx`, kích thước cửa sổ và cấu hình đóng gói trong `src-tauri/tauri.conf.json`. Nếu đổi kích thước, cập nhật cả CSS và cấu hình Tauri. `src/calendar.ts` và `src/settings.ts` xử lý lịch và tùy chọn. Bản Tauri có vùng lưu riêng trong WebView2 và plugin lưu vị trí.

## Phát triển bản portable WPF

Điểm vào và widget ở `portable/NghiLe.cs`. Hai bản dùng chung bảng ngày Tết và bản vẽ cành đào trong `data/`. Chỉnh cách vẽ và chuyển động của WPF trong `portable/PeachScene.cs`.

Xem [các bước tạo `NghiLe.exe`](#tạo-nghileexe-từ-mã-nguồn-trên-windows) để build bản portable. Tham số `-OutputPath` của `Build.ps1` cho phép chọn đường dẫn khác. Bước build dựng sẵn và nhúng các khung 3D vào tệp thực thi. Khi chạy, widget giải nén các khung của cảnh đang hiển thị.

## Trạng thái kiểm tra

- Bản portable có các lệnh `--self-test`, `--smoke-test`, `--music-test` và `--startup-test`. Chạy mỗi lệnh với `NghiLe.exe` và kiểm tra mã thoát bằng 0.
- Chạy `node --test tests/*.test.mjs` để kiểm tra lịch, cài đặt, kích thước và danh sách phát của bản Tauri.
- Bản Tauri chưa được biên dịch trên máy này vì thiếu npm, Rust MSVC và C++ Build Tools. Chạy cài phụ thuộc và build để tạo lockfile và bộ cài NSIS trước khi phát hành.
