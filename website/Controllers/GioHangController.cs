using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using website.Data;
using website.Models;

namespace website.Controllers
{
    public class GioHangController : Controller
    {
        private readonly DatabaseHelper _db;
        private const string GIO_HANG_KEY = "GioHang";

        public GioHangController(DatabaseHelper db)
        {
            _db = db;
        }

        private List<GioHangItem> LayGioHang()
        {
            var json = HttpContext.Session.GetString(GIO_HANG_KEY);
            if (string.IsNullOrEmpty(json)) return new List<GioHangItem>();
            return JsonSerializer.Deserialize<List<GioHangItem>>(json) ?? new List<GioHangItem>();
        }

        private void LuuGioHang(List<GioHangItem> items)
        {
            HttpContext.Session.SetString(GIO_HANG_KEY, JsonSerializer.Serialize(items));
        }

        // GET: /GioHang
        public IActionResult Index()
        {
            var gioHang = new GioHangViewModel { Items = LayGioHang() };
            return View(gioHang);
        }

        // POST: /GioHang/Them
        [HttpPost]
        public async Task<IActionResult> Them(int maSanPham, int soLuong = 1)
        {
            var sanPham = await _db.QueryFirstOrDefaultAsync<SanPham>(
                "SELECT * FROM SanPham WHERE MaSanPham = @Id AND TrangThai = 1",
                new { Id = maSanPham });

            if (sanPham == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại" });

            var gioHang = LayGioHang();
            var item = gioHang.FirstOrDefault(i => i.MaSanPham == maSanPham);

            if (item != null)
                item.SoLuong += soLuong;
            else
                gioHang.Add(new GioHangItem
                {
                    MaSanPham = sanPham.MaSanPham,
                    TenSanPham = sanPham.TenSanPham,
                    HinhAnh = sanPham.HinhAnh,
                    DonGia = sanPham.Gia,
                    SoLuong = soLuong
                });

            LuuGioHang(gioHang);

            return Json(new
            {
                success = true,
                message = "Đã thêm vào giỏ hàng!",
                soLuongGio = gioHang.Count
            });
        }

        // POST: /GioHang/CapNhat
        [HttpPost]
        public IActionResult CapNhat(int maSanPham, int soLuong)
        {
            var gioHang = LayGioHang();
            var item = gioHang.FirstOrDefault(i => i.MaSanPham == maSanPham);
            if (item != null)
            {
                if (soLuong <= 0) gioHang.Remove(item);
                else item.SoLuong = soLuong;
            }
            LuuGioHang(gioHang);
            return RedirectToAction("Index");
        }

        // POST: /GioHang/Xoa
        [HttpPost]
        public IActionResult Xoa(int maSanPham)
        {
            var gioHang = LayGioHang();
            var item = gioHang.FirstOrDefault(i => i.MaSanPham == maSanPham);
            if (item != null) gioHang.Remove(item);
            LuuGioHang(gioHang);
            return RedirectToAction("Index");
        }

        // GET: /GioHang/ThanhToan
        public IActionResult ThanhToan()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/GioHang/ThanhToan" });

            var gioHang = new GioHangViewModel { Items = LayGioHang() };
            if (!gioHang.Items.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn đang trống!";
                return RedirectToAction("Index");
            }

            ViewBag.DiaChi = HttpContext.Session.GetString("UserDiaChi") ?? "";
            return View(gioHang);
        }

        // POST: /GioHang/XacNhanThanhToan
        [HttpPost]
        public async Task<IActionResult> XacNhanThanhToan(string diaChi, string? ghiChu)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap", "TaiKhoan");

            var gioHang = LayGioHang();
            if (!gioHang.Any()) return RedirectToAction("Index");

            decimal tongTien = gioHang.Sum(i => i.DonGia * i.SoLuong);

            // Tạo đơn hàng
            var maDonHang = await _db.ExecuteScalarAsync<int>(
                @"INSERT INTO DonHang (MaNguoiDung, TongTien, DiaChi, GhiChu)
                  VALUES (@MaNguoiDung, @TongTien, @DiaChi, @GhiChu);
                  SELECT SCOPE_IDENTITY();",
                new { MaNguoiDung = int.Parse(userId), TongTien = tongTien, DiaChi = diaChi, GhiChu = ghiChu });

            // Tạo chi tiết đơn hàng
            foreach (var item in gioHang)
            {
                await _db.ExecuteAsync(
                    @"INSERT INTO ChiTietDonHang (MaDonHang, MaSanPham, SoLuong, DonGia)
                      VALUES (@MaDonHang, @MaSanPham, @SoLuong, @DonGia)",
                    new { MaDonHang = maDonHang, MaSanPham = item.MaSanPham, SoLuong = item.SoLuong, DonGia = item.DonGia });
            }

            // Xóa giỏ hàng
            HttpContext.Session.Remove(GIO_HANG_KEY);

            TempData["Success"] = $"🎉 Đặt hàng thành công! Mã đơn hàng #{maDonHang}";
            return RedirectToAction("DatHangThanhCong", new { id = maDonHang });
        }

        // GET: /GioHang/GetCount (AJAX)
        public IActionResult GetCount()
        {
            var count = LayGioHang().Count;
            return Json(new { count });
        }

        public async Task<IActionResult> DatHangThanhCong(int id)
        {
            var donHang = await _db.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT * FROM DonHang WHERE MaDonHang = @Id",
                new { Id = id });
            ViewBag.MaDonHang = id;
            return View();
        }
    }
}
