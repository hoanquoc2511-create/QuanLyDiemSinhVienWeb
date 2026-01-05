using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class LichThiController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LichThiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: LichThi/Index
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
                // Lấy lịch thi của sinh viên (các môn đã đăng ký)
                var monHocDaDangKy = await _context.DangKyMonHoc
                    .Where(dk => dk.MaSV == maNguoiDung &&
                                 dk.HocKy == hocKy &&
                                 dk.NamHoc == namHoc)
                    .Include(dk => dk.MonHoc)
                    .ToListAsync();

                var lichThi = new List<dynamic>();
                foreach (var dk in monHocDaDangKy)
                {
                    lichThi.Add(new
                    {
                        MaMH = dk.MaMH,
                        TenMH = dk.MonHoc!.TenMH,
                        SoTinChi = dk.MonHoc.SoTinChi,
                        // Giả định lịch thi (có thể thêm bảng LichThi riêng)
                        NgayThi = GetNgayThi(hocKy.Value, namHoc.Value),
                        GioThi = "08:00",
                        PhongThi = $"P{new Random().Next(101, 120)}",
                        HinhThuc = "Thi viết"
                    });
                }

                return View(lichThi);
            }
            else
            {
                // Giảng viên và Admin xem tất cả lịch thi
                var monHocs = await _context.MonHoc.Take(20).ToListAsync();
                var lichThi = new List<dynamic>();

                foreach (var mh in monHocs)
                {
                    lichThi.Add(new
                    {
                        MaMH = mh.MaMH,
                        TenMH = mh.TenMH,
                        SoTinChi = mh.SoTinChi,
                        NgayThi = GetNgayThi(hocKy.Value, namHoc.Value),
                        GioThi = "08:00",
                        PhongThi = $"P{new Random().Next(101, 120)}",
                        HinhThuc = "Thi viết"
                    });
                }

                return View(lichThi);
            }
        }

        private DateTime GetNgayThi(int hocKy, int namHoc)
        {
            // Giả định ngày thi
            if (hocKy == 1) return new DateTime(namHoc + 1, 1, 15); // Cuối học kỳ 1
            if (hocKy == 2) return new DateTime(namHoc, 6, 15); // Cuối học kỳ 2
            return new DateTime(namHoc, 8, 15); // Cuối học kỳ 3
        }

        private int GetCurrentHocKy()
        {
            var month = DateTime.Now.Month;
            if (month >= 9 || month <= 1) return 1;
            if (month >= 2 && month <= 5) return 2;
            return 3;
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