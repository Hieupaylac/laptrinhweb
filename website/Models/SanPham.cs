using System.ComponentModel.DataAnnotations;

namespace website.Models
{
    public class SanPham
    {
        public int MaSanPham { get; set; }
        public int MaDanhMuc { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
        [Display(Name = "Tên sản phẩm")]
        public string TenSanPham { get; set; } = "";

        [Display(Name = "Mô tả")]
        public string? MoTa { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá")]
        [Display(Name = "Giá (VNĐ)")]
        [Range(0, double.MaxValue, ErrorMessage = "Giá phải lớn hơn 0")]
        public decimal Gia { get; set; }

        [Display(Name = "Số lượng tồn kho")]
        public int SoLuong { get; set; }

        [Display(Name = "Hình ảnh")]
        public string? HinhAnh { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;
        public bool TrangThai { get; set; } = true;

        // Navigation
        public string? TenDanhMuc { get; set; }

        // Helper
        public string GiaFormatted => Gia.ToString("N0") + " ₫";
    }
}
