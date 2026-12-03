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

        // GET: /SanPham hoặc /SanPham?maDanhMuc=1&tuKhoa=iphone&sapXep=gia-tang
        public async Task<IActionResult> Index(int? maDanhMuc, string? tuKhoa, string? sapXep, int trang = 1)
        {
            int soMoiTrang = 9;
            if (trang < 1) trang = 1;
            tuKhoa = string.IsNullOrWhiteSpace(tuKhoa) ? null : tuKhoa.Trim();

            var danhMucs = await _db.QueryAsync<DanhMuc>(
                @"SELECT dm.*, COUNT(sp.MaSanPham) AS SoSanPham
                  FROM DanhMuc dm
                  LEFT JOIN SanPham sp ON dm.MaDanhMuc = sp.MaDanhMuc AND sp.TrangThai = 1
                  WHERE dm.TrangThai = 1
                  GROUP BY dm.MaDanhMuc, dm.TenDanhMuc, dm.MoTa, dm.HinhAnh, dm.TrangThai
                  ORDER BY dm.MaDanhMuc");

            ViewBag.DanhMucs = danhMucs.ToList();
            ViewBag.MaDanhMucHienTai = maDanhMuc;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.SapXep = sapXep ?? "moi";

            string orderBy = sapXep switch
            {
                "gia-tang" => "sp.Gia ASC",
                "gia-giam" => "sp.Gia DESC",
                "ten-az" => "sp.TenSanPham ASC",
                _ => "sp.NgayTao DESC, sp.MaSanPham DESC"
            };

            var sql = $@"SELECT sp.*, dm.TenDanhMuc
                        FROM SanPham sp
                        INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                        WHERE sp.TrangThai = 1 AND dm.TrangThai = 1
                          AND (@MaDanhMuc IS NULL OR sp.MaDanhMuc = @MaDanhMuc)
                          AND (@TuKhoa IS NULL OR sp.TenSanPham LIKE '%' + @TuKhoa + '%' OR sp.MoTa LIKE '%' + @TuKhoa + '%')
                        ORDER BY {orderBy}
                        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var countSql = @"SELECT COUNT(*) FROM SanPham sp
                             INNER JOIN DanhMuc dm ON sp.MaDanhMuc = dm.MaDanhMuc
                             WHERE sp.TrangThai = 1 AND dm.TrangThai = 1
                               AND (@MaDanhMuc IS NULL OR sp.MaDanhMuc = @MaDanhMuc)
                               AND (@TuKhoa IS NULL OR sp.TenSanPham LIKE '%' + @TuKhoa + '%' OR sp.MoTa LIKE '%' + @TuKhoa + '%')";

            var paramCount = new { MaDanhMuc = maDanhMuc, TuKhoa = tuKhoa };
            var tongSo = await _db.ExecuteScalarAsync<int>(countSql, paramCount);
            int tongTrang = (int)Math.Ceiling((double)tongSo / soMoiTrang);
            if (tongTrang > 0 && trang > tongTrang) trang = tongTrang;

            var param = new { MaDanhMuc = maDanhMuc, TuKhoa = tuKhoa, Offset = (trang - 1) * soMoiTrang, PageSize = soMoiTrang };
            var sanPhams = await _db.QueryAsync<SanPham>(sql, param);

            ViewBag.TrangHienTai = trang;
            ViewBag.TongTrang = tongTrang;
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
