using Microsoft.AspNetCore.Mvc;
using website.Data;
using website.Models;

namespace website.Controllers
{
    public class SanPhamController : Controller
    {
        private readonly DatabaseHelper _db;

        public SanPhamController(DatabaseHelper db)
        {
            _db = db;
        }

        // GET: /SanPham hoặc /SanPham?maDanhMuc=1&tuKhoa=iphone
        public async Task<IActionResult> Index(int? maDanhMuc, string? tuKhoa, int trang = 1)
        {
            int soMoiTrang = 9;

            var danhMucs = await _db.QueryAsync<DanhMuc>("SELECT * FROM DanhMuc WHERE TrangThai = 1");
            ViewBag.DanhMucs = danhMucs.ToList();
            ViewBag.MaDanhMucHienTai = maDanhMuc;
            ViewBag.TuKhoa = tuKhoa;

            var sql = @"SELECT sp.*, dm.TenDanhMuc
                        FROM SanPham sp
                        INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                        WHERE sp.TrangThai = 1
                          AND (@MaDanhMuc IS NULL OR sp.MaDanhMuc = @MaDanhMuc)
                          AND (@TuKhoa IS NULL OR sp.TenSanPham LIKE '%' + @TuKhoa + '%')
                        ORDER BY sp.NgayTao DESC
                        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var countSql = @"SELECT COUNT(*) FROM SanPham sp
                             WHERE sp.TrangThai = 1
                               AND (@MaDanhMuc IS NULL OR sp.MaDanhMuc = @MaDanhMuc)
                               AND (@TuKhoa IS NULL OR sp.TenSanPham LIKE '%' + @TuKhoa + '%')";

            var param = new { MaDanhMuc = maDanhMuc, TuKhoa = tuKhoa, Offset = (trang - 1) * soMoiTrang, PageSize = soMoiTrang };
            var paramCount = new { MaDanhMuc = maDanhMuc, TuKhoa = tuKhoa };

            var sanPhams = await _db.QueryAsync<SanPham>(sql, param);
            var tongSo = await _db.ExecuteScalarAsync<int>(countSql, paramCount);

            ViewBag.TrangHienTai = trang;
            ViewBag.TongTrang = (int)Math.Ceiling((double)tongSo / soMoiTrang);
            ViewBag.TongSo = tongSo;

            return View(sanPhams.ToList());
        }

        // GET: /SanPham/ChiTiet/5
        public async Task<IActionResult> ChiTiet(int id)
        {
            var sanPham = await _db.QueryFirstOrDefaultAsync<SanPham>(
                @"SELECT sp.*, dm.TenDanhMuc 
                  FROM SanPham sp
                  INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                  WHERE sp.MaSanPham = @Id AND sp.TrangThai = 1",
                new { Id = id });

            if (sanPham == null) return NotFound();

            // Sản phẩm liên quan
            var lienQuan = await _db.QueryAsync<SanPham>(
                @"SELECT TOP 4 sp.*, dm.TenDanhMuc FROM SanPham sp
                  INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                  WHERE sp.MaDanhMuc = @MaDanhMuc AND sp.MaSanPham != @MaSanPham AND sp.TrangThai = 1
                  ORDER BY NEWID()",
                new { MaDanhMuc = sanPham.MaDanhMuc, MaSanPham = id });

            ViewBag.SanPhamLienQuan = lienQuan.ToList();

            return View(sanPham);
        }
    }
}
