using Dapper;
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
            try
            {
                return JsonSerializer.Deserialize<List<GioHangItem>>(json) ?? new List<GioHangItem>();
            }
            catch
            {
                return new List<GioHangItem>();
            }
        }

        private void LuuGioHang(List<GioHangItem> items)
        {
            HttpContext.Session.SetString(GIO_HANG_KEY, JsonSerializer.Serialize(items));
        }

        private bool IsLoggedIn() => HttpContext.Session.GetString("UserId") != null;

        private string GetSafeReturnUrl(string? fallbackUrl = null)
        {
            var referer = Request.Headers["Referer"].ToString();
            if (Uri.TryCreate(referer, UriKind.Absolute, out var uri)
                && string.Equals(uri.Host, Request.Host.Host, StringComparison.OrdinalIgnoreCase))
            {
                return uri.PathAndQuery;
            }
            return fallbackUrl ?? "/";
        }

        // GET: /GioHang
        public IActionResult Index()
        {
            if (!IsLoggedIn())
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem giỏ hàng và mua sắm.";
                return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/GioHang" });
            }
            return View(new GioHangViewModel { Items = LayGioHang() });
        }

        // POST: /GioHang/Them
        [HttpPost]
        public async Task<IActionResult> Them(int maSanPham, int soLuong = 1)
        {
            if (!IsLoggedIn())
            {
                var returnUrl = GetSafeReturnUrl($"/SanPham/ChiTiet/{maSanPham}");
                return Json(new
                {
                    success = false,
                    requireLogin = true,
                    loginUrl = Url.Action("DangNhap", "TaiKhoan", new { returnUrl }),
                    message = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng."
                });
            }

            if (soLuong <= 0)
                return Json(new { success = false, message = "Số lượng phải lớn hơn 0." });

            var sanPham = await _db.QueryFirstOrDefaultAsync<SanPham>(
                "SELECT * FROM SanPham WHERE MaSanPham = @Id AND TrangThai = 1",
                new { Id = maSanPham });

            if (sanPham == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại." });

            if (sanPham.SoLuong <= 0)
                return Json(new { success = false, message = "Sản phẩm đã hết hàng." });

            var gioHang = LayGioHang();
            var item = gioHang.FirstOrDefault(i => i.MaSanPham == maSanPham);
            int tongMoi = (item?.SoLuong ?? 0) + soLuong;

            if (tongMoi > sanPham.SoLuong)
                return Json(new { success = false, message = $"Chỉ còn {sanPham.SoLuong} sản phẩm trong kho." });

            if (item != null)
            {
                item.SoLuong = tongMoi;
                item.DonGia = sanPham.Gia;
                item.TenSanPham = sanPham.TenSanPham;
                item.HinhAnh = sanPham.HinhAnh;
            }
            else
            {
                gioHang.Add(new GioHangItem
                {
                    MaSanPham = sanPham.MaSanPham,
                    TenSanPham = sanPham.TenSanPham,
                    HinhAnh = sanPham.HinhAnh,
                    DonGia = sanPham.Gia,
                    SoLuong = soLuong
                });
            }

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
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(int maSanPham, int soLuong)
        {
            if (!IsLoggedIn()) return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/GioHang" });
            var gioHang = LayGioHang();
            var item = gioHang.FirstOrDefault(i => i.MaSanPham == maSanPham);
            if (item != null)
            {
                if (soLuong <= 0)
                {
                    gioHang.Remove(item);
                }
                else
                {
                    var sanPham = await _db.QueryFirstOrDefaultAsync<SanPham>(
                        "SELECT SoLuong, Gia FROM SanPham WHERE MaSanPham = @Id AND TrangThai = 1",
                        new { Id = maSanPham });

                    if (sanPham == null)
                    {
                        gioHang.Remove(item);
                        TempData["Error"] = "Sản phẩm không còn kinh doanh và đã được xóa khỏi giỏ.";
                    }
                    else if (soLuong > sanPham.SoLuong)
                    {
                        item.SoLuong = sanPham.SoLuong;
                        item.DonGia = sanPham.Gia;
                        TempData["Error"] = $"Sản phẩm \"{item.TenSanPham}\" chỉ còn {sanPham.SoLuong} cái trong kho.";
                    }
                    else
                    {
                        item.SoLuong = soLuong;
                        item.DonGia = sanPham.Gia;
                    }
                }
            }
            LuuGioHang(gioHang);
            return RedirectToAction("Index");
        }

        // POST: /GioHang/Xoa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Xoa(int maSanPham)
        {
            if (!IsLoggedIn()) return RedirectToAction("DangNhap", "TaiKhoan", new { returnUrl = "/GioHang" });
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
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhanThanhToan(string diaChi, string? ghiChu, string? phuongThuc)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap", "TaiKhoan");

            if (string.IsNullOrWhiteSpace(diaChi))
            {
                TempData["Error"] = "Vui lòng nhập địa chỉ giao hàng.";
                return RedirectToAction("ThanhToan");
            }

            var gioHang = LayGioHang();
            if (!gioHang.Any()) return RedirectToAction("Index");

            string ptLabel = phuongThuc == "bank" ? "[Chuyển khoản]" : "[COD]";
            string fullNote = string.IsNullOrWhiteSpace(ghiChu) ? ptLabel : $"{ptLabel} {ghiChu.Trim()}";

            using var conn = _db.GetConnection();
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();

            try
            {
                var verifiedItems = new List<(int MaSanPham, int SoLuong, decimal DonGia)>();
                decimal tongTien = 0;

                foreach (var item in gioHang)
                {
                    if (item.SoLuong <= 0) continue;

                    var sp = await conn.QueryFirstOrDefaultAsync<SanPham>(
                        "SELECT MaSanPham, TenSanPham, Gia, SoLuong FROM SanPham WHERE MaSanPham = @Id AND TrangThai = 1",
                        new { Id = item.MaSanPham }, tx);

                    if (sp == null || sp.SoLuong < item.SoLuong)
                    {
                        tx.Rollback();
                        TempData["Error"] = sp == null
                            ? $"Sản phẩm \"{item.TenSanPham}\" không còn kinh doanh."
                            : $"Sản phẩm \"{sp.TenSanPham}\" chỉ còn {sp.SoLuong} trong kho.";
                        return RedirectToAction("Index");
                    }

                    // Atomic stock decrement inside transaction prevents overselling under concurrency
                    int updated = await conn.ExecuteAsync(
                        "UPDATE SanPham SET SoLuong = SoLuong - @SoLuong WHERE MaSanPham = @Id AND SoLuong >= @SoLuong",
                        new { Id = sp.MaSanPham, SoLuong = item.SoLuong }, tx);

                    if (updated == 0)
                    {
                        tx.Rollback();
                        TempData["Error"] = $"Sản phẩm \"{sp.TenSanPham}\" vừa hết hàng.";
                        return RedirectToAction("Index");
                    }

                    verifiedItems.Add((sp.MaSanPham, item.SoLuong, sp.Gia));
                    tongTien += sp.Gia * item.SoLuong;
                }

                if (!verifiedItems.Any())
                {
                    tx.Rollback();
                    return RedirectToAction("Index");
                }

                var maDonHang = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO DonHang (MaNguoiDung, TongTien, DiaChi, GhiChu)
                      VALUES (@MaNguoiDung, @TongTien, @DiaChi, @GhiChu);
                      SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    new { MaNguoiDung = int.Parse(userId), TongTien = tongTien, DiaChi = diaChi.Trim(), GhiChu = fullNote },
                    tx);

                foreach (var v in verifiedItems)
                {
                    await conn.ExecuteAsync(
                        @"INSERT INTO ChiTietDonHang (MaDonHang, MaSanPham, SoLuong, DonGia)
                          VALUES (@MaDonHang, @MaSanPham, @SoLuong, @DonGia)",
                        new { MaDonHang = maDonHang, v.MaSanPham, v.SoLuong, v.DonGia }, tx);
                }

                tx.Commit();
                HttpContext.Session.Remove(GIO_HANG_KEY);

                TempData["Success"] = $"Đặt hàng thành công! Mã đơn hàng #{maDonHang}";
                return RedirectToAction("DatHangThanhCong", new { id = maDonHang });
            }
            catch
            {
                tx.Rollback();
                TempData["Error"] = "Có lỗi xảy ra khi xử lý đơn hàng. Vui lòng thử lại.";
                return RedirectToAction("ThanhToan");
            }
        }

        // GET: /GioHang/GetCount (AJAX)
        public IActionResult GetCount()
        {
            if (!IsLoggedIn()) return Json(new { count = 0 });
            return Json(new { count = LayGioHang().Count });
        }

        public async Task<IActionResult> DatHangThanhCong(int id)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap", "TaiKhoan");

            var donHang = await _db.QueryFirstOrDefaultAsync<DonHang>(
                "SELECT * FROM DonHang WHERE MaDonHang = @Id AND MaNguoiDung = @Uid",
                new { Id = id, Uid = int.Parse(userId) });

            if (donHang == null) return RedirectToAction("Index", "Home");

            return View(donHang);
        }
    }
}
