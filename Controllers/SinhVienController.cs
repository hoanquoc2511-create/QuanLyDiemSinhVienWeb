using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;
using QuanLyDiemSinhVien.Services;

namespace QuanLyDiemSinhVien.Controllers
{
    public class SinhVienController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IExcelService _excelService;

        public SinhVienController(ApplicationDbContext context, IEmailService emailService, IExcelService excelService)
        {
            _context = context;
            _emailService = emailService;
            _excelService = excelService;
        }

        public async Task<IActionResult> Index(string search, string maKhoa, string maLop, int? khoaHoc)
        {
            if (!CheckPermission("Admin", "GiangVien", "CoVan"))
                return RedirectToAction("Login", "Account");

            var query = _context.SinhVien
                .Include(s => s.Khoa)
                .Include(s => s.LopHoc)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(s => s.HoTen.Contains(search) || s.MaSV.Contains(search));

            if (!string.IsNullOrEmpty(maKhoa))
                query = query.Where(s => s.MaKhoa == maKhoa);

            if (!string.IsNullOrEmpty(maLop))
                query = query.Where(s => s.MaLop == maLop);

            // LỌC theo khóa học
            if (khoaHoc.HasValue)
                query = query.Where(s => s.KhoaHoc == khoaHoc.Value);

            ViewBag.Khoas = await _context.Khoa.ToListAsync();
            ViewBag.LopHocs = await _context.LopHoc.ToListAsync();

            // Lấy danh sách các khóa học
            ViewBag.KhoaHocs = await _context.SinhVien
                .Where(s => s.KhoaHoc.HasValue)
                .Select(s => s.KhoaHoc.Value)
                .Distinct()
                .OrderBy(k => k)
                .ToListAsync();

            return View(await query.OrderBy(s => s.KhoaHoc).ThenBy(s => s.MaSV).ToListAsync());
        }

        public async Task<IActionResult> Details(string id)
        {
            if (!CheckPermission("Admin", "GiangVien", "CoVan"))
                return RedirectToAction("Login", "Account");

            var sinhVien = await _context.SinhVien
                .Include(s => s.Khoa)
                .Include(s => s.LopHoc)
                .Include(s => s.Diems)
                    .ThenInclude(d => d.MonHoc)
                .FirstOrDefaultAsync(s => s.MaSV == id);

            if (sinhVien == null)
                return NotFound();

            var gpa = CalculateGPA(sinhVien.Diems.ToList());
            ViewBag.GPA = gpa;

            return View(sinhVien);
        }

        public async Task<IActionResult> Create()
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            ViewBag.Khoas = await _context.Khoa.ToListAsync();
            ViewBag.LopHocs = await _context.LopHoc.ToListAsync();

            // Tạo mã sinh viên tự động
            var nextMaSV = await GenerateNextMaSV(DateTime.Now.Year);
            var model = new SinhVien
            {
                MaSV = nextMaSV,
                KhoaHoc = CalculateKhoaFromYear(DateTime.Now.Year)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SinhVien sinhVien, IFormFile? anhDaiDien)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (await _context.SinhVien.AnyAsync(s => s.MaSV == sinhVien.MaSV))
            {
                ModelState.AddModelError("MaSV", "Mã sinh viên đã tồn tại!");
                ViewBag.Khoas = await _context.Khoa.ToListAsync();
                ViewBag.LopHocs = await _context.LopHoc.ToListAsync();
                return View(sinhVien);
            }

            // Tự động tính khóa từ mã sinh viên
            if (sinhVien.MaSV.Length >= 4)
            {
                var year = int.Parse(sinhVien.MaSV.Substring(0, 4));
                sinhVien.KhoaHoc = CalculateKhoaFromYear(year);
            }

            if (anhDaiDien != null && anhDaiDien.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/avatars");
                Directory.CreateDirectory(uploadsFolder);
                var fileName = $"{sinhVien.MaSV}_{Path.GetFileName(anhDaiDien.FileName)}";
                var filePath = Path.Combine(uploadsFolder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await anhDaiDien.CopyToAsync(stream);
                }
                sinhVien.AnhDaiDien = $"/uploads/avatars/{fileName}";
            }

            _context.Add(sinhVien);
            await _context.SaveChangesAsync();

            var taiKhoan = new TaiKhoan
            {
                TenDangNhap = sinhVien.MaSV,
                MatKhau = "123456",
                VaiTro = "SinhVien",
                MaNguoiDung = sinhVien.MaSV,
                TrangThai = true,
                NgayTao = DateTime.Now
            };
            _context.TaiKhoan.Add(taiKhoan);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(sinhVien.Email))
            {
                await _emailService.SendWelcomeEmailAsync(sinhVien.Email, sinhVien.HoTen, sinhVien.MaSV, "123456");
            }

            TempData["Success"] = "Thêm sinh viên thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var sinhVien = await _context.SinhVien.FindAsync(id);
            if (sinhVien == null)
                return NotFound();

            ViewBag.Khoas = await _context.Khoa.ToListAsync();
            ViewBag.LopHocs = await _context.LopHoc.ToListAsync();
            return View(sinhVien);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, SinhVien sinhVien, IFormFile? anhDaiDien)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (id != sinhVien.MaSV)
                return NotFound();

            if (anhDaiDien != null && anhDaiDien.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/avatars");
                Directory.CreateDirectory(uploadsFolder);
                var fileName = $"{sinhVien.MaSV}_{Path.GetFileName(anhDaiDien.FileName)}";
                var filePath = Path.Combine(uploadsFolder, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await anhDaiDien.CopyToAsync(stream);
                }
                sinhVien.AnhDaiDien = $"/uploads/avatars/{fileName}";
            }

            _context.Update(sinhVien);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật sinh viên thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var sinhVien = await _context.SinhVien
                .Include(s => s.Khoa)
                .Include(s => s.LopHoc)
                .FirstOrDefaultAsync(s => s.MaSV == id);

            if (sinhVien == null)
                return NotFound();

            return View(sinhVien);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var sinhVien = await _context.SinhVien.FindAsync(id);
            if (sinhVien != null)
            {
                _context.SinhVien.Remove(sinhVien);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Xóa sinh viên thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> ExportExcel(string search, string maKhoa, string maLop, int? khoaHoc)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var query = _context.SinhVien
                .Include(s => s.Khoa)
                .Include(s => s.LopHoc)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(s => s.HoTen.Contains(search) || s.MaSV.Contains(search));

            if (!string.IsNullOrEmpty(maKhoa))
                query = query.Where(s => s.MaKhoa == maKhoa);

            if (!string.IsNullOrEmpty(maLop))
                query = query.Where(s => s.MaLop == maLop);

            if (khoaHoc.HasValue)
                query = query.Where(s => s.KhoaHoc == khoaHoc.Value);

            var sinhViens = await query.ToListAsync();

            var excelData = await _excelService.ExportDanhSachSinhVienAsync(sinhViens);
            return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"DanhSachSinhVien_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
        }

        // TẠO MÃ SINH VIÊN TỰ ĐỘNG
        private async Task<string> GenerateNextMaSV(int year)
        {
            var prefix = year.ToString();
            var lastMaSV = await _context.SinhVien
                .Where(s => s.MaSV.StartsWith(prefix))
                .OrderByDescending(s => s.MaSV)
                .Select(s => s.MaSV)
                .FirstOrDefaultAsync();

            if (lastMaSV == null)
            {
                return $"{year}0001";
            }

            var lastNumber = int.Parse(lastMaSV.Substring(4));
            var nextNumber = lastNumber + 1;
            return $"{year}{nextNumber:D4}";
        }

        // TÍNH KHÓA TỪ NĂM (2022 = K1, 2023 = K2...)
        private int CalculateKhoaFromYear(int year)
        {
            const int baseYear = 2022; // Năm bắt đầu K1
            return year - baseYear + 1;
        }

        // HÀM TÍNH GPA
        private GPAViewModel CalculateGPA(List<Diem> diems)
        {
            var gpaResult = new GPAViewModel();

            if (!diems.Any() || !diems.Any(d => d.DiemTongKet.HasValue))
            {
                return gpaResult;
            }

            var validDiems = diems.Where(d => d.DiemTongKet.HasValue && d.MonHoc != null).ToList();

            if (!validDiems.Any())
                return gpaResult;

            double tongDiemNhan = 0;
            int tongTinChi = 0;

            foreach (var diem in validDiems)
            {
                var monHoc = _context.MonHoc.Find(diem.MaMH);
                if (monHoc != null)
                {
                    tongDiemNhan += diem.DiemTongKet.Value * monHoc.SoTinChi;
                    tongTinChi += monHoc.SoTinChi;
                }
            }

            if (tongTinChi > 0)
            {
                gpaResult.GPA10 = Math.Round(tongDiemNhan / tongTinChi, 2);
                gpaResult.TongTinChi = tongTinChi;
                gpaResult.SoMonHoc = validDiems.Count;
                gpaResult.GPA4 = ConvertToGPA4(gpaResult.GPA10);
                gpaResult.XepLoai10 = GetXepLoai10(gpaResult.GPA10);
                gpaResult.XepLoai4 = GetXepLoai10(gpaResult.GPA10);
            }

            return gpaResult;
        }

        private double ConvertToGPA4(double gpa10)
        {
            if (gpa10 >= 9.0) return 4.0;
            if (gpa10 >= 8.5) return 3.7;
            if (gpa10 >= 8.0) return 3.5;
            if (gpa10 >= 7.0) return 3.0;
            if (gpa10 >= 6.5) return 2.5;
            if (gpa10 >= 5.5) return 2.0;
            if (gpa10 >= 5.0) return 1.5;
            if (gpa10 >= 4.0) return 1.0;
            return 0;
        }

        private string GetXepLoai10(double gpa)
        {
            if (gpa >= 9.0) return "Xuất sắc";
            if (gpa >= 8.0) return "Giỏi";
            if (gpa >= 6.5) return "Khá";
            if (gpa >= 5.0) return "Trung bình";
            return "Yếu";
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