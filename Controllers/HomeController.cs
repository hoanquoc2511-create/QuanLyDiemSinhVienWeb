using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;
using System.Diagnostics;

namespace QuanLyDiemSinhVien.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Home/Index - Dashboard
        public async Task<IActionResult> Index()
        {
            var tenDangNhap = HttpContext.Session.GetString("TenDangNhap");
            if (string.IsNullOrEmpty(tenDangNhap))
                return RedirectToAction("Login", "Account");

            var vaiTro = HttpContext.Session.GetString("VaiTro");

            if (vaiTro == "Admin")
            {
                var thongKe = new ThongKeViewModel
                {
                    TongSoSinhVien = await _context.SinhVien.CountAsync(),
                    TongSoGiangVien = await _context.GiangVien.CountAsync(),
                    TongSoMonHoc = await _context.MonHoc.CountAsync(),
                    TongSoLopHoc = await _context.LopHoc.CountAsync(),
                    SoSinhVienXuatSac = await _context.Diem.CountAsync(d => d.XepLoai == "Xuất sắc"),
                    SoSinhVienGioi = await _context.Diem.CountAsync(d => d.XepLoai == "Giỏi"),
                    SoSinhVienKha = await _context.Diem.CountAsync(d => d.XepLoai == "Khá"),
                    SoSinhVienTrungBinh = await _context.Diem.CountAsync(d => d.XepLoai == "Trung bình"),
                    SoSinhVienYeu = await _context.Diem.CountAsync(d => d.XepLoai == "Yếu")
                };

                thongKe.ThongKeTheoKhoa = await _context.Khoa
                    .Select(k => new ThongKeKhoa
                    {
                        MaKhoa = k.MaKhoa,
                        TenKhoa = k.TenKhoa,
                        SoSinhVien = k.SinhViens.Count,
                        SoGiangVien = k.GiangViens.Count,
                        SoMonHoc = k.MonHocs.Count
                    })
                    .ToListAsync();

                thongKe.ThongKeTheoMonHoc = await _context.MonHoc
                    .Where(m => m.Diems.Any())
                    .Select(m => new ThongKeMonHoc
                    {
                        MaMH = m.MaMH,
                        TenMH = m.TenMH,
                        DiemTrungBinh = m.Diems.Any()
                            ? (float)m.Diems.Average(d => d.DiemTongKet.HasValue ? (double)d.DiemTongKet.Value : 0.0)
                            : 0,
                        SoSinhVienDat = m.Diems.Count(d => d.DiemTongKet >= 5),
                        SoSinhVienKhongDat = m.Diems.Count(d => d.DiemTongKet < 5)
                    })
                    .ToListAsync();

                return View(thongKe);
            }

            return View();
        }

        // API: Lấy dữ liệu cho biểu đồ
        [HttpGet]
        public async Task<IActionResult> GetChartData(string type)
        {
            if (!CheckPermission("Admin", "CoVan"))
                return Json(new { success = false, message = "Không có quyền truy cập" });

            try
            {
                if (type == "xepLoai")
                {
                    // Biểu đồ xếp loại
                    var data = await _context.Diem
                        .GroupBy(d => d.XepLoai)
                        .Select(g => new
                        {
                            label = g.Key ?? "Chưa xếp loại",
                            value = g.Count()
                        })
                        .ToListAsync();

                    return Json(new { success = true, data });
                }
                else if (type == "khoa")
                {
                    // Biểu đồ số sinh viên theo khoa
                    var data = await _context.Khoa
                        .Select(k => new
                        {
                            label = k.TenKhoa,
                            value = k.SinhViens.Count
                        })
                        .ToListAsync();

                    return Json(new { success = true, data });
                }
                else if (type == "diemTrungBinh")
                {
                    // Biểu đồ điểm trung bình theo môn học
                    var data = await _context.MonHoc
                        .Select(m => new
                        {
                            label = m.TenMH,
                            value = m.Diems.Average(d => (double?)d.DiemTongKet) ?? 0
                        })
                        .ToListAsync();

                    return Json(new { success = true, data });
                }

                return Json(new { success = false, message = "Loại biểu đồ không hợp lệ" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy dữ liệu biểu đồ");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // API: Lấy thống kê nhanh
        [HttpGet]
        public async Task<IActionResult> GetQuickStats()
        {
            if (!CheckPermission("Admin"))
                return Json(new { success = false, message = "Không có quyền truy cập" });

            try
            {
                var stats = new
                {
                    tongSinhVien = await _context.SinhVien.CountAsync(),
                    tongGiangVien = await _context.GiangVien.CountAsync(),
                    tongMonHoc = await _context.MonHoc.CountAsync(),
                    tongLopHoc = await _context.LopHoc.CountAsync(),
                    diemTrungBinh = await _context.Diem.AverageAsync(d => (double?)d.DiemTongKet) ?? 0,
                    soSinhVienXuatSac = await _context.Diem.CountAsync(d => d.XepLoai == "Xuất sắc"),
                    soSinhVienYeu = await _context.Diem.CountAsync(d => d.XepLoai == "Yếu" || d.DiemTongKet < 5)
                };

                return Json(new { success = true, data = stats });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê nhanh");
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Trang Privacy (mặc định)
        public IActionResult Privacy()
        {
            return View();
        }

        // Trang Error (mặc định)
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Helper method: Kiểm tra quyền truy cập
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

    // ErrorViewModel (nếu chưa có)
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
