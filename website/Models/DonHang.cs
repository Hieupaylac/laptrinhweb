namespace website.Models
{
    public class DonHang
    {
        public int MaDonHang { get; set; }
        public int MaNguoiDung { get; set; }
        public DateTime NgayDat { get; set; }
        public decimal TongTien { get; set; }
        public string DiaChi { get; set; } = "";
        public string TrangThai { get; set; } = "Chờ xác nhận";
        public string? GhiChu { get; set; }

        // Join fields
        public string? TenKhachHang { get; set; }
        public string? EmailKhachHang { get; set; }
        public string? SoDienThoai { get; set; }

        public string TongTienFormatted => TongTien.ToString("N0") + " ₫";
    }

    public class ChiTietDonHangView
    {
        public int MaChiTiet { get; set; }
        public int MaDonHang { get; set; }
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; } = "";
        public string? HinhAnh { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public decimal ThanhTien => DonGia * SoLuong;
        public string DonGiaFormatted => DonGia.ToString("N0") + " ₫";
        public string ThanhTienFormatted => ThanhTien.ToString("N0") + " ₫";
    }

    public class AdminDashboardViewModel
    {
        public int TongSanPham { get; set; }
        public int TongDanhMuc { get; set; }
        public int TongDonHang { get; set; }
        public int TongNguoiDung { get; set; }
        public decimal TongDoanhThu { get; set; }
        public List<DonHang> DonHangGanDay { get; set; } = new();
    }
}
