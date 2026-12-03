using System.ComponentModel.DataAnnotations;

namespace website.Models
{
    public class DanhMuc
    {
        public int MaDanhMuc { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        [Display(Name = "Tên danh mục")]
        public string TenDanhMuc { get; set; } = "";

        [Display(Name = "Mô tả")]
        public string? MoTa { get; set; }

        [Display(Name = "Hình ảnh")]
        public string? HinhAnh { get; set; }

        public bool TrangThai { get; set; } = true;

        // Navigation / Aggregate
        public int SoSanPham { get; set; }
        public List<SanPham>? SanPhams { get; set; }
    }
}
