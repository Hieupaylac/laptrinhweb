using Microsoft.AspNetCore.Mvc;
using website.Data;
using website.Models;

namespace website.Controllers
{
    public class DanhMucController : Controller
    {
        private readonly DatabaseHelper _db;

        public DanhMucController(DatabaseHelper db)
        {
            _db = db;
        }

        // GET: /DanhMuc
        public async Task<IActionResult> Index()
        {
            var danhMucs = await _db.QueryAsync<DanhMuc>(
                @"SELECT dm.*, COUNT(sp.MaSanPham) AS SoSanPham
                  FROM DanhMuc dm
                  LEFT JOIN SanPham sp ON dm.MaDanhMuc = sp.MaDanhMuc AND sp.TrangThai = 1
                  WHERE dm.TrangThai = 1
                  GROUP BY dm.MaDanhMuc, dm.TenDanhMuc, dm.MoTa, dm.HinhAnh, dm.TrangThai
                  ORDER BY dm.MaDanhMuc");
            return View(danhMucs.ToList());
        }

        // GET: /DanhMuc/SanPham/1
        public async Task<IActionResult> SanPham(int id)
        {
            var danhMuc = await _db.QueryFirstOrDefaultAsync<DanhMuc>(
                "SELECT * FROM DanhMuc WHERE MaDanhMuc = @Id AND TrangThai = 1",
                new { Id = id });

            if (danhMuc == null) return NotFound();

            var sanPhams = await _db.QueryAsync<SanPham>(
                @"SELECT sp.*, dm.TenDanhMuc FROM SanPham sp
                  INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                  WHERE sp.MaDanhMuc = @MaDanhMuc AND sp.TrangThai = 1
                  ORDER BY sp.NgayTao DESC, sp.MaSanPham DESC",
                new { MaDanhMuc = id });

            ViewBag.DanhMuc = danhMuc;
            ViewBag.AllDanhMucs = (await _db.QueryAsync<DanhMuc>("SELECT * FROM DanhMuc WHERE TrangThai = 1 ORDER BY MaDanhMuc")).ToList();

            return View(sanPhams.ToList());
        }
    }
}
