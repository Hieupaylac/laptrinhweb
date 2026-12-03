using Microsoft.AspNetCore.Mvc;
using website.Data;
using website.Models;

namespace website.Controllers
{
    public class HomeController : Controller
    {
        private readonly DatabaseHelper _db;

        public HomeController(DatabaseHelper db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            // Lấy sản phẩm mới nhất
            var sanPhams = await _db.QueryAsync<SanPham>(
                @"SELECT TOP 8 sp.*, dm.TenDanhMuc 
                  FROM SanPham sp
                  INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                  WHERE sp.TrangThai = 1 AND dm.TrangThai = 1
                  ORDER BY sp.NgayTao DESC, sp.MaSanPham DESC");

            var danhMucs = await _db.QueryAsync<DanhMuc>(
                @"SELECT dm.*, COUNT(sp.MaSanPham) AS SoSanPham
                  FROM DanhMuc dm
                  LEFT JOIN SanPham sp ON dm.MaDanhMuc = sp.MaDanhMuc AND sp.TrangThai = 1
                  WHERE dm.TrangThai = 1
                  GROUP BY dm.MaDanhMuc, dm.TenDanhMuc, dm.MoTa, dm.HinhAnh, dm.TrangThai
                  ORDER BY dm.MaDanhMuc");

            ViewBag.DanhMucs = danhMucs.ToList();
            ViewBag.SoLuongGio = HttpContext.Session.GetString("GioHang") != null
                ? System.Text.Json.JsonSerializer.Deserialize<List<GioHangItem>>(
                    HttpContext.Session.GetString("GioHang")!)?.Count ?? 0
                : 0;

            return View(sanPhams.ToList());
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
