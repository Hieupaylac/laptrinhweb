using Microsoft.AspNetCore.Mvc;
using website.Data;
using website.Models;

namespace website.Controllers
{
    public class AdminController : Controller
    {
        private readonly DatabaseHelper _db;
        private readonly IWebHostEnvironment _env;

        public AdminController(DatabaseHelper db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserId") != null
                && HttpContext.Session.GetString("UserRole") == "Admin";
        }

        private IActionResult RedirectIfNotAdmin()
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/Admin" });

            TempData["Error"] = "Bạn không có quyền truy cập trang Quản trị.";
            return RedirectToAction("Index", "Home");
        }

        private async Task<string?> SaveImageAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext)) return null;

            var imagesDir = Path.Combine(_env.WebRootPath, "images");
            Directory.CreateDirectory(imagesDir);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            var filePath = Path.Combine(imagesDir, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/images/{fileName}";
        }

        // ==================== DASHBOARD ====================

        public async Task<IActionResult> Index()
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var model = new AdminDashboardViewModel
            {
                TongSanPham = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM SanPham"),
                TongDanhMuc = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM DanhMuc"),
                TongDonHang = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM DonHang"),
                TongNguoiDung = await _db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM NguoiDung"),
                TongDoanhThu = await _db.ExecuteScalarAsync<decimal>("SELECT ISNULL(SUM(TongTien), 0) FROM DonHang WHERE TrangThai != N'Hủy'"),
                DonHangGanDay = (await _db.QueryAsync<DonHang>(
                    @"SELECT TOP 6 dh.*, nd.HoTen AS TenKhachHang, nd.Email AS EmailKhachHang
                      FROM DonHang dh
                      INNER JOIN NguoiDung nd ON dh.MaNguoiDung = nd.MaNguoiDung
                      ORDER BY dh.NgayDat DESC")).ToList()
            };

            return View(model);
        }

        // ==================== QUẢN LÝ SẢN PHẨM ====================

        public async Task<IActionResult> SanPham()
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var sanPhams = await _db.QueryAsync<SanPham>(
                @"SELECT sp.*, dm.TenDanhMuc
                  FROM SanPham sp
                  INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                  ORDER BY sp.MaSanPham DESC");

            ViewBag.DanhMucs = (await _db.QueryAsync<DanhMuc>("SELECT * FROM DanhMuc ORDER BY MaDanhMuc")).ToList();
            return View(sanPhams.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LuuSanPham(SanPham model, IFormFile? hinhAnhFile)
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var uploadedPath = await SaveImageAsync(hinhAnhFile);
            if (!string.IsNullOrEmpty(uploadedPath))
                model.HinhAnh = uploadedPath;
            else if (string.IsNullOrWhiteSpace(model.HinhAnh))
                model.HinhAnh = "/images/no-image.svg";

            if (model.MaSanPham == 0)
            {
                await _db.ExecuteAsync(
                    @"INSERT INTO SanPham (MaDanhMuc, TenSanPham, MoTa, Gia, SoLuong, HinhAnh, TrangThai)
                      VALUES (@MaDanhMuc, @TenSanPham, @MoTa, @Gia, @SoLuong, @HinhAnh, @TrangThai)",
                    model);
                TempData["Success"] = "Đã thêm sản phẩm mới!";
            }
            else
            {
                await _db.ExecuteAsync(
                    @"UPDATE SanPham
                      SET MaDanhMuc = @MaDanhMuc, TenSanPham = @TenSanPham, MoTa = @MoTa,
                          Gia = @Gia, SoLuong = @SoLuong, HinhAnh = @HinhAnh, TrangThai = @TrangThai
                      WHERE MaSanPham = @MaSanPham",
                    model);
                TempData["Success"] = "Đã cập nhật sản phẩm!";
            }

            return RedirectToAction("SanPham");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaSanPham(int id)
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var used = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ChiTietDonHang WHERE MaSanPham = @Id", new { Id = id });

            if (used > 0)
            {
                await _db.ExecuteAsync("UPDATE SanPham SET TrangThai = 0 WHERE MaSanPham = @Id", new { Id = id });
                TempData["Success"] = "Sản phẩm đã có đơn hàng nên đã được chuyển sang trạng thái Ẩn.";
            }
            else
            {
                await _db.ExecuteAsync("DELETE FROM GioHang WHERE MaSanPham = @Id", new { Id = id });
                await _db.ExecuteAsync("DELETE FROM SanPham WHERE MaSanPham = @Id", new { Id = id });
                TempData["Success"] = "Đã xóa sản phẩm!";
            }

            return RedirectToAction("SanPham");
        }

        // ==================== QUẢN LÝ DANH MỤC ====================

        public async Task<IActionResult> DanhMuc()
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var danhMucs = await _db.QueryAsync<DanhMuc>(
                @"SELECT dm.*, COUNT(sp.MaSanPham) AS SoSanPham
                  FROM DanhMuc dm
                  LEFT JOIN SanPham sp ON dm.MaDanhMuc = sp.MaDanhMuc
                  GROUP BY dm.MaDanhMuc, dm.TenDanhMuc, dm.MoTa, dm.HinhAnh, dm.TrangThai
                  ORDER BY dm.MaDanhMuc DESC");

            return View(danhMucs.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LuuDanhMuc(DanhMuc model, IFormFile? hinhAnhFile)
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var uploadedPath = await SaveImageAsync(hinhAnhFile);
            if (!string.IsNullOrEmpty(uploadedPath))
                model.HinhAnh = uploadedPath;
            else if (string.IsNullOrWhiteSpace(model.HinhAnh))
                model.HinhAnh = "/images/no-image.svg";

            if (model.MaDanhMuc == 0)
            {
                await _db.ExecuteAsync(
                    @"INSERT INTO DanhMuc (TenDanhMuc, MoTa, HinhAnh, TrangThai)
                      VALUES (@TenDanhMuc, @MoTa, @HinhAnh, @TrangThai)",
                    model);
                TempData["Success"] = "Đã thêm danh mục mới!";
            }
            else
            {
                await _db.ExecuteAsync(
                    @"UPDATE DanhMuc
                      SET TenDanhMuc = @TenDanhMuc, MoTa = @MoTa, HinhAnh = @HinhAnh, TrangThai = @TrangThai
                      WHERE MaDanhMuc = @MaDanhMuc",
                    model);
                TempData["Success"] = "Đã cập nhật danh mục!";
            }

            return RedirectToAction("DanhMuc");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaDanhMuc(int id)
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var count = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM SanPham WHERE MaDanhMuc = @Id", new { Id = id });

            if (count > 0)
            {
                await _db.ExecuteAsync("UPDATE DanhMuc SET TrangThai = 0 WHERE MaDanhMuc = @Id", new { Id = id });
                TempData["Success"] = "Danh mục đang có sản phẩm nên đã được ẩn.";
            }
            else
            {
                await _db.ExecuteAsync("DELETE FROM DanhMuc WHERE MaDanhMuc = @Id", new { Id = id });
                TempData["Success"] = "Đã xóa danh mục!";
            }

            return RedirectToAction("DanhMuc");
        }

        // ==================== QUẢN LÝ ĐƠN HÀNG ====================

        public async Task<IActionResult> DonHang()
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var donHangs = await _db.QueryAsync<DonHang>(
                @"SELECT dh.*, nd.HoTen AS TenKhachHang, nd.Email AS EmailKhachHang, nd.SoDienThoai
                  FROM DonHang dh
                  INNER JOIN NguoiDung nd ON dh.MaNguoiDung = nd.MaNguoiDung
                  ORDER BY dh.NgayDat DESC");

            return View(donHangs.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatTrangThaiDon(int maDonHang, string trangThai)
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            await _db.ExecuteAsync(
                "UPDATE DonHang SET TrangThai = @TrangThai WHERE MaDonHang = @MaDonHang",
                new { MaDonHang = maDonHang, TrangThai = trangThai });

            TempData["Success"] = $"Đã cập nhật trạng thái đơn #{maDonHang} thành \"{trangThai}\".";
            return RedirectToAction("DonHang");
        }

        // ==================== QUẢN LÝ NGƯỜI DÙNG ====================

        public async Task<IActionResult> NguoiDung()
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var users = await _db.QueryAsync<NguoiDung>(
                "SELECT MaNguoiDung, HoTen, Email, SoDienThoai, DiaChi, VaiTro, NgayDangKy, TrangThai FROM NguoiDung ORDER BY MaNguoiDung ASC");

            return View(users.ToList());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatNguoiDung(int maNguoiDung, string vaiTro, bool trangThai)
        {
            if (!IsAdmin()) return RedirectIfNotAdmin();

            var currentId = int.Parse(HttpContext.Session.GetString("UserId")!);
            if (maNguoiDung == currentId && (!trangThai || vaiTro != "Admin"))
            {
                TempData["Error"] = "Không thể tự khóa hoặc hạ quyền tài khoản Admin đang đăng nhập.";
                return RedirectToAction("NguoiDung");
            }

            await _db.ExecuteAsync(
                "UPDATE NguoiDung SET VaiTro = @VaiTro, TrangThai = @TrangThai WHERE MaNguoiDung = @MaNguoiDung",
                new { MaNguoiDung = maNguoiDung, VaiTro = vaiTro, TrangThai = trangThai });

            TempData["Success"] = "Đã cập nhật quyền & trạng thái tài khoản.";
            return RedirectToAction("NguoiDung");
        }
    }
}
