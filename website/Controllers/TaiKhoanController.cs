using Microsoft.AspNetCore.Mvc;
using website.Data;
using website.Models;

namespace website.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly DatabaseHelper _db;

        public TaiKhoanController(DatabaseHelper db)
        {
            _db = db;
        }

        // ==================== ĐĂNG KÝ ====================

        [HttpGet]
        public IActionResult DangKy()
        {
            if (HttpContext.Session.GetString("UserId") != null)
                return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangKy(DangKyViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var existUser = await _db.QueryFirstOrDefaultAsync<NguoiDung>(
                "SELECT * FROM NguoiDung WHERE Email = @Email",
                new { Email = model.Email.Trim() });

            if (existUser != null)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng. Vui lòng chọn email khác.");
                return View(model);
            }

            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(model.MatKhau);

            await _db.ExecuteAsync(
                @"INSERT INTO NguoiDung (HoTen, Email, MatKhau, SoDienThoai, DiaChi)
                  VALUES (@HoTen, @Email, @MatKhau, @SoDienThoai, @DiaChi)",
                new
                {
                    HoTen = model.HoTen.Trim(),
                    Email = model.Email.Trim(),
                    MatKhau = hashedPassword,
                    SoDienThoai = model.SoDienThoai?.Trim(),
                    DiaChi = model.DiaChi?.Trim()
                });

            TempData["Success"] = $"Chào mừng {model.HoTen}! Đăng ký thành công. Vui lòng đăng nhập.";
            return RedirectToAction("DangNhap");
        }

        // ==================== ĐĂNG NHẬP ====================

        [HttpGet]
        public IActionResult DangNhap(string? returnUrl)
        {
            if (HttpContext.Session.GetString("UserId") != null)
                return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangNhap(DangNhapViewModel model, string? returnUrl)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _db.QueryFirstOrDefaultAsync<NguoiDung>(
                "SELECT * FROM NguoiDung WHERE Email = @Email AND TrangThai = 1",
                new { Email = model.Email.Trim() });

            bool isValidPassword = false;
            if (user != null)
            {
                try
                {
                    isValidPassword = BCrypt.Net.BCrypt.Verify(model.MatKhau, user.MatKhau);
                }
                catch
                {
                    isValidPassword = false;
                }
            }

            if (user == null || !isValidPassword)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            // Lưu session
            HttpContext.Session.SetString("UserId", user.MaNguoiDung.ToString());
            HttpContext.Session.SetString("UserName", user.HoTen);
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("UserRole", user.VaiTro);
            HttpContext.Session.SetString("UserDiaChi", user.DiaChi ?? "");

            TempData["Success"] = $"Chào mừng trở lại, {user.HoTen}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (user.VaiTro == "Admin")
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index", "Home");
        }

        // ==================== ĐĂNG XUẤT ====================

        public IActionResult DangXuat()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "Bạn đã đăng xuất thành công.";
            return RedirectToAction("Index", "Home");
        }

        // ==================== THÔNG TIN CÁ NHÂN ====================

        public async Task<IActionResult> ThongTin()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap");

            int uid = int.Parse(userId);
            var user = await _db.QueryFirstOrDefaultAsync<NguoiDung>(
                "SELECT * FROM NguoiDung WHERE MaNguoiDung = @Id",
                new { Id = uid });

            var donHangs = await _db.QueryAsync<DonHang>(
                "SELECT * FROM DonHang WHERE MaNguoiDung = @Id ORDER BY NgayDat DESC",
                new { Id = uid });

            ViewBag.DonHangs = donHangs.ToList();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatThongTin(NguoiDung model)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap");

            if (string.IsNullOrWhiteSpace(model.HoTen))
            {
                TempData["Error"] = "Họ và tên không được để trống.";
                return RedirectToAction("ThongTin");
            }

            string hoTen = model.HoTen.Trim();
            await _db.ExecuteAsync(
                @"UPDATE NguoiDung SET HoTen=@HoTen, SoDienThoai=@SoDienThoai, DiaChi=@DiaChi
                  WHERE MaNguoiDung=@MaNguoiDung",
                new { HoTen = hoTen, SoDienThoai = model.SoDienThoai?.Trim(), DiaChi = model.DiaChi?.Trim(), MaNguoiDung = int.Parse(userId) });

            HttpContext.Session.SetString("UserName", hoTen);
            HttpContext.Session.SetString("UserDiaChi", model.DiaChi?.Trim() ?? "");
            TempData["Success"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("ThongTin");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiMatKhau(string matKhauCu, string matKhauMoi, string xacNhanMatKhauMoi)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap");

            if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 6)
            {
                TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                return RedirectToAction("ThongTin");
            }

            if (matKhauMoi != xacNhanMatKhauMoi)
            {
                TempData["Error"] = "Xác nhận mật khẩu mới không khớp.";
                return RedirectToAction("ThongTin");
            }

            int uid = int.Parse(userId);
            var user = await _db.QueryFirstOrDefaultAsync<NguoiDung>(
                "SELECT * FROM NguoiDung WHERE MaNguoiDung = @Id",
                new { Id = uid });

            bool ok = false;
            if (user != null)
            {
                try { ok = BCrypt.Net.BCrypt.Verify(matKhauCu ?? "", user.MatKhau); }
                catch { ok = false; }
            }

            if (!ok)
            {
                TempData["Error"] = "Mật khẩu hiện tại không đúng.";
                return RedirectToAction("ThongTin");
            }

            string newHash = BCrypt.Net.BCrypt.HashPassword(matKhauMoi);
            await _db.ExecuteAsync(
                "UPDATE NguoiDung SET MatKhau = @MatKhau WHERE MaNguoiDung = @Id",
                new { MatKhau = newHash, Id = uid });

            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("ThongTin");
        }
    }
}
