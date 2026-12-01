using Microsoft.AspNetCore.Mvc;
using BCrypt.Net;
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

            // Kiểm tra email đã tồn tại
            var existUser = await _db.QueryFirstOrDefaultAsync<NguoiDung>(
                "SELECT * FROM NguoiDung WHERE Email = @Email",
                new { Email = model.Email });

            if (existUser != null)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng. Vui lòng chọn email khác.");
                return View(model);
            }

            // Hash mật khẩu
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(model.MatKhau);

            await _db.ExecuteAsync(
                @"INSERT INTO NguoiDung (HoTen, Email, MatKhau, SoDienThoai, DiaChi)
                  VALUES (@HoTen, @Email, @MatKhau, @SoDienThoai, @DiaChi)",
                new
                {
                    HoTen = model.HoTen,
                    Email = model.Email,
                    MatKhau = hashedPassword,
                    SoDienThoai = model.SoDienThoai,
                    DiaChi = model.DiaChi
                });

            TempData["Success"] = $"🎉 Chào mừng {model.HoTen}! Đăng ký thành công. Vui lòng đăng nhập.";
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
                new { Email = model.Email });

            if (user == null || !BCrypt.Net.BCrypt.Verify(model.MatKhau, user.MatKhau))
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            // Lưu session
            HttpContext.Session.SetString("UserId", user.MaNguoiDung.ToString());
            HttpContext.Session.SetString("UserName", user.HoTen);
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("UserRole", user.VaiTro);

            TempData["Success"] = $"Chào mừng trở lại, {user.HoTen}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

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

            var user = await _db.QueryFirstOrDefaultAsync<NguoiDung>(
                "SELECT * FROM NguoiDung WHERE MaNguoiDung = @Id",
                new { Id = int.Parse(userId) });

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatThongTin(NguoiDung model)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction("DangNhap");

            await _db.ExecuteAsync(
                @"UPDATE NguoiDung SET HoTen=@HoTen, SoDienThoai=@SoDienThoai, DiaChi=@DiaChi
                  WHERE MaNguoiDung=@MaNguoiDung",
                new { model.HoTen, model.SoDienThoai, model.DiaChi, MaNguoiDung = int.Parse(userId) });

            HttpContext.Session.SetString("UserName", model.HoTen);
            TempData["Success"] = "Cập nhật thông tin thành công!";
            return RedirectToAction("ThongTin");
        }
    }
}
