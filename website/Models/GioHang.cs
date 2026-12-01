namespace website.Models
{
    public class GioHangItem
    {
        public int MaSanPham { get; set; }
        public string TenSanPham { get; set; } = "";
        public string? HinhAnh { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }
        public decimal ThanhTien => DonGia * SoLuong;
        public string ThanhTienFormatted => ThanhTien.ToString("N0") + " ₫";
    }

    public class GioHangViewModel
    {
        public List<GioHangItem> Items { get; set; } = new();
        public decimal TongTien => Items.Sum(i => i.ThanhTien);
        public string TongTienFormatted => TongTien.ToString("N0") + " ₫";
        public int TongSoLuong => Items.Sum(i => i.SoLuong);
    }
}
