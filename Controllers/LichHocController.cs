using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class LichHocController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LichHocController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: LichHoc/Index
        public async Task<IActionResult> Index(int? hocKy, int? namHoc)
        {
            if (!CheckPermission("SinhVien", "GiangVien", "Admin"))
                return RedirectToAction("Login", "Account");

            var vaiTro = HttpContext.Session.GetString("VaiTro");
            var maNguoiDung = HttpContext.Session.GetString("MaNguoiDung");

            // Lấy học kỳ hiện tại nếu không có filter
            if (!hocKy.HasValue)
                hocKy = GetCurrentHocKy();

            if (!namHoc.HasValue)
                namHoc = DateTime.Now.Year;

            ViewBag.HocKy = hocKy;
            ViewBag.NamHoc = namHoc;

            if (vaiTro == "SinhVien")
            {
                // Lấy danh sách môn học sinh viên đã đăng ký
                var monHocDaDangKy = await _context.DangKyMonHoc
                    .Where(dk => dk.MaSV == maNguoiDung &&
                                 dk.HocKy == hocKy &&
                                 dk.NamHoc == namHoc)
                    .Include(dk => dk.MonHoc)
                        .ThenInclude(m => m!.Khoa)
                    .Select(dk => new
                    {
                        MaMH = dk.MaMH,
                        TenMH = dk.MonHoc!.TenMH,
                        SoTinChi = dk.MonHoc.SoTinChi,
                        TenKhoa = dk.MonHoc.Khoa!.TenKhoa,
                        NgayDangKy = dk.NgayDangKy
                    })
                    .ToListAsync();

                // Lấy lịch giảng dạy của các môn đã đăng ký
                var maMonHocs = monHocDaDangKy.Select(m => m.MaMH).ToList();
                var lichHocs = await _context.GiangDay
                    .Where(gd => maMonHocs.Contains(gd.MaMH) &&
                                 gd.HocKy == hocKy &&
                                 gd.NamHoc == namHoc)
                    .Include(gd => gd.GiangVien)
                    .Include(gd => gd.MonHoc)
                    .ToListAsync();

                ViewBag.MonHocDaDangKy = monHocDaDangKy;
                return View(lichHocs);
            }
            else if (vaiTro == "GiangVien")
            {
                // Giảng viên xem lịch dạy của mình
                var lichHocs = await _context.GiangDay
                    .Where(gd => gd.MaGV == maNguoiDung &&
                                 gd.HocKy == hocKy &&
                                 gd.NamHoc == namHoc)
                    .Include(gd => gd.MonHoc)
                    .ToListAsync();

                return View(lichHocs);
            }
            else // Admin
            {
                // Admin xem tất cả
                var lichHocs = await _context.GiangDay
                    .Where(gd => gd.HocKy == hocKy && gd.NamHoc == namHoc)
                    .Include(gd => gd.GiangVien)
                    .Include(gd => gd.MonHoc)
                    .ToListAsync();

                return View(lichHocs);
            }
        }

        private int GetCurrentHocKy()
        {
            var month = DateTime.Now.Month;
            if (month >= 9 || month <= 1) return 1; // Học kỳ 1: tháng 9-1
            if (month >= 2 && month <= 5) return 2; // Học kỳ 2: tháng 2-5
            return 3; // Học kỳ 3 (hè): tháng 6-8
        }

        private bool CheckPermission(params string[] vaiTros)
        {
            var tenDangNhap = HttpContext.Session.GetString("TenDangNhap");
            if (string.IsNullOrEmpty(tenDangNhap))
                return false;

            if (vaiTros.Length == 0)
                return true;

            var vaiTro = HttpContext.Session.GetString("VaiTro");
            return vaiTros.Contains(vaiTro ?? "");
        }
    }
}