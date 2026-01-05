using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class DangKyHocPhanController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DangKyHocPhanController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: DangKyHocPhan/Index
        public async Task<IActionResult> Index()
        {
            if (!CheckPermission("SinhVien"))
                return RedirectToAction("Login", "Account");

            var maSV = HttpContext.Session.GetString("MaNguoiDung");

            // Lấy thông tin sinh viên
            var sinhVien = await _context.SinhVien
                .Include(s => s.Khoa)
                .FirstOrDefaultAsync(s => s.MaSV == maSV);

            ViewBag.SinhVien = sinhVien;

            // Lấy học kỳ hiện tại
            var hocKy = GetCurrentHocKy();
            var namHoc = DateTime.Now.Year;

            ViewBag.HocKy = hocKy;
            ViewBag.NamHoc = namHoc;

            // Lấy danh sách môn học đã đăng ký
            var monHocDaDangKy = await _context.DangKyMonHoc
                .Where(dk => dk.MaSV == maSV && dk.HocKy == hocKy && dk.NamHoc == namHoc)
                .Include(dk => dk.MonHoc)
                .ToListAsync();

            ViewBag.MonHocDaDangKy = monHocDaDangKy;

            // Tính tổng tín chỉ đã đăng ký
            ViewBag.TongTinChi = monHocDaDangKy.Sum(dk => dk.MonHoc!.SoTinChi);

            // Lấy danh sách môn học đã đăng ký
            var maMHDaDangKy = monHocDaDangKy.Select(dk => dk.MaMH).ToList();

            // Lấy danh sách môn học đã có điểm (không cho đăng ký lại)
            var maMHDaCoDiem = await _context.Diem
                .Where(d => d.MaSV == maSV && d.DiemTongKet.HasValue)
                .Select(d => d.MaMH)
                .Distinct()
                .ToListAsync();

            // Loại bỏ cả môn đã đăng ký VÀ môn đã có điểm
            var monHocCoTheDangKy = await _context.MonHoc
                .Where(m => m.MaKhoa == sinhVien!.MaKhoa &&
                            !maMHDaDangKy.Contains(m.MaMH) &&
                            !maMHDaCoDiem.Contains(m.MaMH))
                .OrderBy(m => m.TenMH)
                .ToListAsync();

            ViewBag.MonHocDaCoDiem = maMHDaCoDiem;

            return View(monHocCoTheDangKy);
        }

        // POST: DangKyHocPhan/DangKy
        [HttpPost]
        public async Task<IActionResult> DangKy(string maMH)
        {
            try
            {
                if (!CheckPermission("SinhVien"))
                    return Json(new { success = false, message = "Không có quyền" });

                var maSV = HttpContext.Session.GetString("MaNguoiDung");
                var hocKy = GetCurrentHocKy();
                var namHoc = DateTime.Now.Year;

                // Kiểm tra đã đăng ký chưa
                var daDangKy = await _context.DangKyMonHoc
                    .AnyAsync(dk => dk.MaSV == maSV && dk.MaMH == maMH &&
                                   dk.HocKy == hocKy && dk.NamHoc == namHoc);

                if (daDangKy)
                    return Json(new { success = false, message = "Bạn đã đăng ký môn học này!" });

                // Kiểm tra đã có điểm chưa
                var daCoDiem = await _context.Diem
                    .AnyAsync(d => d.MaSV == maSV && d.MaMH == maMH && d.DiemTongKet.HasValue);

                if (daCoDiem)
                    return Json(new { success = false, message = "Môn học này đã có điểm, không thể đăng ký lại!" });

                // Kiểm tra số tín chỉ tối đa (24 tín chỉ/học kỳ)
                var tongTinChi = await _context.DangKyMonHoc
                    .Where(dk => dk.MaSV == maSV && dk.HocKy == hocKy && dk.NamHoc == namHoc)
                    .Include(dk => dk.MonHoc)
                    .SumAsync(dk => dk.MonHoc!.SoTinChi);

                var monHoc = await _context.MonHoc.FindAsync(maMH);
                if (monHoc == null)
                    return Json(new { success = false, message = "Không tìm thấy môn học" });

                if (tongTinChi + monHoc.SoTinChi > 24)
                    return Json(new { success = false, message = "Vượt quá số tín chỉ tối đa (24 TC/học kỳ)" });

                // Đăng ký
                var dangKy = new DangKyMonHoc
                {
                    MaSV = maSV!,
                    MaMH = maMH,
                    HocKy = hocKy,
                    NamHoc = namHoc,
                    NgayDangKy = DateTime.Now
                };

                _context.DangKyMonHoc.Add(dangKy);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Đăng ký thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        // POST: DangKyHocPhan/HuyDangKy
        [HttpPost]
        public async Task<IActionResult> HuyDangKy(string maMH)
        {
            try
            {
                if (!CheckPermission("SinhVien"))
                    return Json(new { success = false, message = "Không có quyền" });

                var maSV = HttpContext.Session.GetString("MaNguoiDung");
                var hocKy = GetCurrentHocKy();
                var namHoc = DateTime.Now.Year;

                var dangKy = await _context.DangKyMonHoc
                    .FirstOrDefaultAsync(dk => dk.MaSV == maSV && dk.MaMH == maMH &&
                                              dk.HocKy == hocKy && dk.NamHoc == namHoc);

                if (dangKy == null)
                    return Json(new { success = false, message = "Không tìm thấy đăng ký" });

                _context.DangKyMonHoc.Remove(dangKy);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Hủy đăng ký thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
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