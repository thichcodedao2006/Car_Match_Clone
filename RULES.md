Tên game: Car Match Clone
Thể loại: Hybrid Casual 3D
Cách chơi và mechanic: Trên một ma trận lưới n x n, ta có các khối block tượng trưng cho các ô trên lưới. Một hàng ngang với m ô trống ở dưới. Luật chơi như sau: Bấm vào một ô bất kì, nếu ô đó tìm được đường đi đến ô trống gần nhất trên hàng ngang m ô thì ô đó sẽ di chuyển xuống dưới. Cứ 3 ô trùng màu ở dưới hàng ngang thì sẽ tự động được gộp lại và biến mất. Điều kiện qua màn là làm biến mất toàn bộ các ô trên lưới ma trận và hàng ngang phải trống, thua khi hàng ngang đầy.
Cách thiết kế hệ thống tạm thời: 
Lưu hệ thống lưới vào một ma trận n x n bằng code, các ô có dữ liệu data về một khối thì được hiểu là đã tồn tại khối ở đó, các ô chưa có dữ liệu thì coi là trống.
Dữ liệu tạm thời của 1 ô sẽ bao gồm: màu và thuộc tính có thể di chuyển do sẽ có các khối block.
Khi bấm vào 1 ô thì kiểm tra nếu dữ liệu hợp lệ thì sẽ cho di chuyển
Điều kiện để ô di chuyển được xuống dưới hàng ngang là tìm được một đường đi đến vị trí hàng cuối của ma trận.
Hàng ngang sẽ tự động kiểm tra điều kiện có 3 ô trùng màu khi có signal thêm 1 ô mới vào hàng ngang.