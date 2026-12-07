-- =============================================
-- WEBSITE BÁN HÀNG TRỰC TUYẾN - DATABASE SCRIPT
-- SQL Server 2019+
-- =============================================

USE master;
GO

-- Tạo database nếu chưa có
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ShopDB')
BEGIN
    CREATE DATABASE ShopDB;
END
GO

USE ShopDB;
GO

-- =============================================
-- XÓA BẢNG CŨ THEO THỨ TỰ KHÓA NGOẠI (NẾU TỒN TẠI)
-- =============================================
IF OBJECT_ID('dbo.ChiTietDonHang', 'U') IS NOT NULL DROP TABLE dbo.ChiTietDonHang;
IF OBJECT_ID('dbo.DonHang', 'U') IS NOT NULL DROP TABLE dbo.DonHang;
IF OBJECT_ID('dbo.GioHang', 'U') IS NOT NULL DROP TABLE dbo.GioHang;
IF OBJECT_ID('dbo.SanPham', 'U') IS NOT NULL DROP TABLE dbo.SanPham;
IF OBJECT_ID('dbo.NguoiDung', 'U') IS NOT NULL DROP TABLE dbo.NguoiDung;
IF OBJECT_ID('dbo.DanhMuc', 'U') IS NOT NULL DROP TABLE dbo.DanhMuc;
GO

-- =============================================
-- BẢNG DANH MỤC SẢN PHẨM
-- =============================================
CREATE TABLE DanhMuc (
    MaDanhMuc   INT IDENTITY(1,1) PRIMARY KEY,
    TenDanhMuc  NVARCHAR(100) NOT NULL,
    MoTa        NVARCHAR(500) NULL,
    HinhAnh     NVARCHAR(255) NULL,
    TrangThai   BIT DEFAULT 1   -- 1: Hiện, 0: Ẩn
);
GO

-- =============================================
-- BẢNG SẢN PHẨM
-- =============================================
IF OBJECT_ID('dbo.SanPham', 'U') IS NOT NULL DROP TABLE dbo.SanPham;
CREATE TABLE SanPham (
    MaSanPham   INT IDENTITY(1,1) PRIMARY KEY,
    MaDanhMuc   INT NOT NULL,
    TenSanPham  NVARCHAR(200) NOT NULL,
    MoTa        NVARCHAR(MAX) NULL,
    Gia         DECIMAL(18,2) NOT NULL DEFAULT 0,
    SoLuong     INT NOT NULL DEFAULT 0,
    HinhAnh     NVARCHAR(255) NULL,
    NgayTao     DATETIME DEFAULT GETDATE(),
    TrangThai   BIT DEFAULT 1,
    FOREIGN KEY (MaDanhMuc) REFERENCES DanhMuc(MaDanhMuc)
);
GO

-- =============================================
-- BẢNG NGƯỜI DÙNG
-- =============================================
IF OBJECT_ID('dbo.NguoiDung', 'U') IS NOT NULL DROP TABLE dbo.NguoiDung;
CREATE TABLE NguoiDung (
    MaNguoiDung INT IDENTITY(1,1) PRIMARY KEY,
    HoTen       NVARCHAR(100) NOT NULL,
    Email       VARCHAR(150) NOT NULL UNIQUE,
    MatKhau     VARCHAR(255) NOT NULL,  -- Lưu dạng hash BCrypt
    SoDienThoai VARCHAR(15) NULL,
    DiaChi      NVARCHAR(300) NULL,
    VaiTro      VARCHAR(20) DEFAULT 'KhachHang', -- 'Admin' / 'KhachHang'
    NgayDangKy  DATETIME DEFAULT GETDATE(),
    TrangThai   BIT DEFAULT 1
);
GO

-- =============================================
-- BẢNG GIỎ HÀNG
-- =============================================
IF OBJECT_ID('dbo.GioHang', 'U') IS NOT NULL DROP TABLE dbo.GioHang;
CREATE TABLE GioHang (
    MaGioHang   INT IDENTITY(1,1) PRIMARY KEY,
    MaNguoiDung INT NOT NULL,
    MaSanPham   INT NOT NULL,
    SoLuong     INT NOT NULL DEFAULT 1,
    NgayThem    DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung),
    FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham)
);
GO

-- =============================================
-- BẢNG ĐƠN HÀNG
-- =============================================
IF OBJECT_ID('dbo.DonHang', 'U') IS NOT NULL DROP TABLE dbo.DonHang;
CREATE TABLE DonHang (
    MaDonHang   INT IDENTITY(1,1) PRIMARY KEY,
    MaNguoiDung INT NOT NULL,
    NgayDat     DATETIME DEFAULT GETDATE(),
    TongTien    DECIMAL(18,2) NOT NULL,
    DiaChi      NVARCHAR(300) NOT NULL,
    TrangThai   NVARCHAR(50) DEFAULT N'Chờ xác nhận',  -- Chờ xác nhận / Đang giao / Hoàn thành / Hủy
    GhiChu      NVARCHAR(500) NULL,
    FOREIGN KEY (MaNguoiDung) REFERENCES NguoiDung(MaNguoiDung)
);
GO

-- =============================================
-- BẢNG CHI TIẾT ĐƠN HÀNG
-- =============================================
IF OBJECT_ID('dbo.ChiTietDonHang', 'U') IS NOT NULL DROP TABLE dbo.ChiTietDonHang;
CREATE TABLE ChiTietDonHang (
    MaChiTiet   INT IDENTITY(1,1) PRIMARY KEY,
    MaDonHang   INT NOT NULL,
    MaSanPham   INT NOT NULL,
    SoLuong     INT NOT NULL,
    DonGia      DECIMAL(18,2) NOT NULL,
    FOREIGN KEY (MaDonHang) REFERENCES DonHang(MaDonHang),
    FOREIGN KEY (MaSanPham) REFERENCES SanPham(MaSanPham)
);
GO

-- =============================================
-- DỮ LIỆU MẪU - DANH MỤC
-- =============================================
INSERT INTO DanhMuc (TenDanhMuc, MoTa, HinhAnh) VALUES
(N'Điện thoại',     N'Điện thoại thông minh các loại',  '/images/iphone-15-pro-max.webp'),
(N'Laptop',         N'Máy tính xách tay',                '/images/macbook-pro-m3.webp'),
(N'Phụ kiện',       N'Phụ kiện điện tử đa dạng',         '/images/airpods.jpg'),
(N'Thời trang',     N'Quần áo, giày dép thời trang',     '/images/polo-shirt.jpg'),
(N'Gia dụng',       N'Đồ dùng thiết bị gia đình',        '/images/may-loc-khong-khi.jpg');
GO

-- =============================================
-- DỮ LIỆU MẪU - SẢN PHẨM (Giá tham khảo thị trường 12/2026)
-- =============================================
INSERT INTO SanPham (MaDanhMuc, TenSanPham, MoTa, Gia, SoLuong, HinhAnh) VALUES
(1, N'iPhone 15 Pro Max', N'Màn hình 6.7 inch, chip A17 Pro, camera 48MP, pin 4422mAh. Thiết kế titan cao cấp.', 22990000, 50, '/images/iphone-15-pro-max.webp'),
(1, N'Samsung Galaxy S24 Ultra', N'Màn hình 6.8 inch Dynamic AMOLED 2X, camera 200MP, bút S Pen tích hợp.', 21490000, 35, '/images/samsung-galaxy-s24-ultra.webp'),
(1, N'Xiaomi 14 Pro', N'Màn hình LTPO 6.73 inch, chip Snapdragon 8 Gen 3, ống kính Leica đỉnh cao.', 16490000, 40, '/images/xiaomi-14-pro.webp'),
(2, N'MacBook Pro M3', N'Chip Apple M3 Pro, RAM 18GB, SSD 512GB, màn hình Liquid Retina XDR 14.2 inch.', 36990000, 20, '/images/macbook-pro-m3.webp'),
(2, N'Dell XPS 15', N'Intel Core i9, RAM 32GB, SSD 1TB, màn hình OLED 4K 15.6 inch.', 42990000, 15, '/images/dell-xps-15.webp'),
(2, N'ASUS ROG Zephyrus G14', N'AMD Ryzen 9, RTX 4060, RAM 16GB, màn hình 165Hz. Gaming laptop siêu mỏng nhẹ.', 38990000, 25, '/images/asus-rog-zephyrus-g14.webp'),
(3, N'Tai nghe AirPods Pro 2', N'Chống ồn chủ động ANC, chip H2, chống nước IPX4, âm thanh không gian đa chiều.', 5090000, 60, '/images/airpods.jpg'),
(3, N'Chuột Logitech MX Master 3', N'Chuột không dây công thái học, nút cuộn MagSpeed, sạc Type-C dùng 70 ngày.', 2190000, 80, '/images/logitech-mx-master-3.webp'),
(4, N'Áo Polo Nam Classic', N'Chất liệu cotton pique cao cấp, co giãn thoải mái, thoáng mát, phong cách lịch lãm.', 390000, 200, '/images/polo-shirt.jpg'),
(4, N'Giày Sneaker Thể Thao', N'Đế air êm ái đàn hồi tốt, vải dệt thoáng khí, kiểu dáng trẻ trung hiện đại.', 2490000, 100, '/images/sneaker.webp'),
(5, N'Nồi Cơm Điện Cao Tần 1.8L', N'Công nghệ nấu IH giữ nhiệt, lòng nồi chống dính tráng ceramic, 12 chế độ nấu.', 3890000, 70, '/images/noi-com-dien-cao-tan.webp'),
(5, N'Máy Lọc Không Khí Smart Air', N'Màng lọc HEPA 3 lớp lọc bụi mịn PM2.5, khử mùi hiệu quả, kết nối điều khiển qua app.', 3690000, 30, '/images/may-loc-khong-khi.jpg');
GO

-- =============================================
-- DỮ LIỆU MẪU - ADMIN (mật khẩu: Admin@123)
-- =============================================
INSERT INTO NguoiDung (HoTen, Email, MatKhau, SoDienThoai, DiaChi, VaiTro) VALUES
(N'Quản Trị Viên', 'admin@shop.com', '$2a$11$JaXb0E5LjRkUcMGJOXca/e.x1LwbxaJIZBgWra6OjiC04zm.jQv6W', '0901234567', N'123 Nguyễn Huệ, Q.1, TP.HCM', 'Admin');
GO

-- =============================================
-- STORED PROCEDURES
-- =============================================

-- Lấy danh sách sản phẩm theo danh mục
CREATE OR ALTER PROCEDURE sp_GetSanPhamByDanhMuc
    @MaDanhMuc INT = NULL,
    @TuKhoa NVARCHAR(200) = NULL
AS
BEGIN
    SELECT sp.*, dm.TenDanhMuc
    FROM SanPham sp
    INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
    WHERE sp.TrangThai = 1
      AND (@MaDanhMuc IS NULL OR sp.MaDanhMuc = @MaDanhMuc)
      AND (@TuKhoa IS NULL OR sp.TenSanPham LIKE '%' + @TuKhoa + '%')
    ORDER BY sp.NgayTao DESC;
END
GO

-- Đăng ký người dùng
CREATE OR ALTER PROCEDURE sp_DangKyNguoiDung
    @HoTen NVARCHAR(100),
    @Email VARCHAR(150),
    @MatKhau VARCHAR(255),
    @SoDienThoai VARCHAR(15),
    @DiaChi NVARCHAR(300)
AS
BEGIN
    IF EXISTS (SELECT 1 FROM NguoiDung WHERE Email = @Email)
    BEGIN
        SELECT -1 AS KetQua, N'Email đã được sử dụng' AS ThongBao;
        RETURN;
    END

    INSERT INTO NguoiDung (HoTen, Email, MatKhau, SoDienThoai, DiaChi)
    VALUES (@HoTen, @Email, @MatKhau, @SoDienThoai, @DiaChi);

    SELECT SCOPE_IDENTITY() AS KetQua, N'Đăng ký thành công' AS ThongBao;
END
GO

PRINT N'✅ Database ShopDB đã được tạo thành công!';
GO
