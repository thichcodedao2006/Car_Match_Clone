# CAR MATCH - CLONE
Một dự án nhỏ cho bài tập về nhà tại VNG
Trả lời các câu hỏi:
1. Bạn chọn game nào và vì sao?
Tôi chọn game Car Match. Có 2 lý do chính khiến tôi chọn game này và cả 2 đều được cân nhắc về các vấn đề liên quan đến thời gian thực hiện:
    + Thứ nhất là độ khó về mặt mechanic: Tôi cảm thấy với quỹ thời gian là 3 ngày để tìm hiểu và lựa chọn game phù hợp thì Car Match chính là sự lựa chọn hoàn hảo cho việc hiện thực hóa mechanic của game là chọn xe và xếp xe xuống dưới 1 hàng ngang. 3 xe có mặt trong hàng ngang (Không cần theo thứ tự) sẽ triệt tiêu nhau mà mất.
    + Thứ hai là độ khó về mặt level design: Với không quá nhiều kinh nghiệm cho level design trước đây thì việc lựa chọn Car Match là hợp lý. Với mechanic đơn giản sẽ giúp tôi có nhiều thời gian hơn tìm hiểu và thiết kế level cho game.

2. Bạn làm được gì và chưa làm được gì?
Những điểm đã hiện thực được:
- Hiện thực hóa được cơ chế gốc của game: chọn khối và cho khối di chuyển xuống hàng ngang, đủ 3 khối không nhất thiết theo thứ tự thì tự triệt tiêu nhau.
- Cơ chế thắng thua của game. Game thắng khi tất cả khối được dọn sạch ở cả trên và dưới hàng ngang. Thua khi hàng ngang đầy
- UI cho game: Có hiển thị level đang chơi, các nút chức năng như về main menu, dừng game, tiếp tục chơi và chơi lại màn vừa chơi.
- Âm thanh cho game: Thêm được các âm thanh cốt lõi như bấm nút và hiệu ứng âm thanh khi gộp các khối, âm thanh thắng thua.

Những điểm chưa thực hiện:
- Hiệu ứng shader và particle khi 3 khối merge nhau.
- Đánh giá màn chơi qua số bước thực hiện của người chơi.
- UI hoàn chỉnh cho main menu và HUD hoàn thiện cho game.
- Hệ thống âm thanh hoàn chỉnh
- Model đẹp hơn cho các khối và khu vực xung quanh.
- Phần dữ liệu cho 1 màn chơi hiện tại chỉ dừng ở mức thêm khối, bố trí khối và địa hình, chưa có các khối đặc biệt như máy sinh thêm khối

3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?
Các điểm khiến màn 5 khó hơn màn 1:
- Ma trận phức tạp hơn, các khối chặn di chuyển được bố trí cản tầm nhìn hơn.
- Tăng thêm 1 màu so với màn 1.
- Thiết kế để có khả năng thua nếu bấm đại hoặc thực hiện không đúng bước.
- Bố trí các khối màu lộn xộn hơn để tăng sự suy nghĩ của người chơi.

Tôi đã tăng độ khó bằng việc kết hợp lại những điểm giới thiệu mới ở các màn trước vào màn này:
- Màn 1: Sắp xếp các khối dễ và ma trận dễ nhìn
- Màn 2: Sắp xếp các khối dễ nhưng ma trận có sự thay đổi
- Màn 3: Ma trận dễ nhưng có sự sắp xếp khối hơn
- Màn 4: Ma trận mới hơn và bổ sung số lượng khối cho 1 màu
- Màn 5: Thêm một màu mới, địa hình khó nhìn và sắp xếp các khối lộn xộn hơn.

4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?
Nếu có thêm 1 tuần, tôi sẽ ưu tiên hơn cho việc đánh giá, thiết kế và cân bằng độ khó của các màn trong level design. Hiện tại phần level design đang được thực hiện dựa vào suy luận và cảm nghĩ qua việc chơi và xem game mẫu. Nếu có thêm thời gian, tôi sẽ muốn đào sâu hơn vào phần này: ghi chép lại các dữ liệu thay đổi của các màn, viết các tool kiểm tự động về tính khả thi để qua màn và độ khó trung bình của màn, tự chơi cũng như đem một số màn ra để cho người chơi ngoài test và cảm nhận. Vì cơ chế chính khá đơn giản nên điều cần thiết là tập trung và đầu tư thời gian hơn vào độ khó và cân bằng các level để người chơi cảm nhận được và hứng thú với những sự thay đổi ấy.


