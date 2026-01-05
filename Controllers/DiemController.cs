using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;
using QuanLyDiemSinhVien.Services;

namespace QuanLyDiemSinhVien.Controllers
{
    public class DiemController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IExcelService _excelService;
        private readonly IPdfService _pdfService;

        public DiemController(ApplicationDbContext context, IEmailService emailService, IExcelService excelService, IPdfService pdfService)
        {
            _context = context;
            _emailService = emailService;
            _excelService = excelService;
            _pdfService = pdfService;
        }

        public async Task<IActionResult> Index(string search, string maKhoa, string maLop, string maSV, string maMH, int? hocKy, int? namHoc)
        {
            if (!CheckPermission("Admin", "GiangVien", "SinhVien"))
                return RedirectToAction("Login", "Account");

            var vaiTro = HttpContext.Session.GetString("VaiTro");
            var maNguoiDung = HttpContext.Session.GetString("MaNguoiDung");

            var query = _context.Diem
                .Include(d => d.SinhVien)
                    .ThenInclude(s => s!.Khoa)
                .Include(d => d.SinhVien)
                    .ThenInclude(s => s!.LopHoc)
                .Include(d => d.MonHoc)
                .AsQueryable();

            // Lọc theo vai trò
            if (vaiTro == "SinhVien")
            {
                query = query.Where(d => d.MaSV == maNguoiDung);

                // SINH VIÊN CHỈ LỌC ĐƯỢC THEO MÔN HỌC, HỌC KỲ, NĂM HỌC
                search = null;
                maKhoa = null;
                maLop = null;
                maSV = null;
            }
            else if (vaiTro == "GiangVien")
            {
                var monHocGiangDay = await _context.GiangDay
                    .Where(gd => gd.MaGV == maNguoiDung)
                    .Select(gd => gd.MaMH)
                    .ToListAsync();

                if (monHocGiangDay.Any())
                    query = query.Where(d => monHocGiangDay.Contains(d.MaMH));
                else
                    query = query.Where(d => false);
            }

            // TÌM KIẾM theo tên sinh viên, mã sinh viên, hoặc tên môn học
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(d =>
                    d.SinhVien!.HoTen.Contains(search) ||
                    d.SinhVien!.MaSV.Contains(search) ||
                    d.MonHoc!.TenMH.Contains(search)
                );
            }

            // LỌC theo khoa
            if (!string.IsNullOrEmpty(maKhoa))
            {
                query = query.Where(d => d.SinhVien!.MaKhoa == maKhoa);
            }

            // LỌC theo lớp
            if (!string.IsNullOrEmpty(maLop))
            {
                query = query.Where(d => d.SinhVien!.MaLop == maLop);
            }

            // Lọc theo sinh viên
            if (!string.IsNullOrEmpty(maSV))
                query = query.Where(d => d.MaSV == maSV);

            // Lọc theo môn học
            if (!string.IsNullOrEmpty(maMH))
                query = query.Where(d => d.MaMH == maMH);

            // Lọc theo học kỳ
            if (hocKy.HasValue)
                query = query.Where(d => d.HocKy == hocKy.Value);

            // Lọc theo năm học
            if (namHoc.HasValue)
                query = query.Where(d => d.NamHoc == namHoc.Value);

            // Load ViewBag theo vai trò
            if (vaiTro != "SinhVien")
            {
                ViewBag.SinhViens = await _context.SinhVien.OrderBy(s => s.HoTen).ToListAsync();
                ViewBag.Khoas = await _context.Khoa.OrderBy(k => k.TenKhoa).ToListAsync();
                ViewBag.LopHocs = await _context.LopHoc.OrderBy(l => l.TenLop).ToListAsync();
            }
            ViewBag.MonHocs = await _context.MonHoc.OrderBy(m => m.TenMH).ToListAsync();

            // TÍNH GPA CHO SINH VIÊN
            if (vaiTro == "SinhVien")
            {
                var sinhVien = await _context.SinhVien
                    .Include(s => s.Diems)
                        .ThenInclude(d => d.MonHoc)
                    .FirstOrDefaultAsync(s => s.MaSV == maNguoiDung);

                if (sinhVien != null)
                {
                    ViewBag.GPA = CalculateGPA(sinhVien.Diems.ToList());
                }
            }

            // Trả về kết quả
            var result = await query
                .OrderByDescending(d => d.NamHoc)
                .ThenByDescending(d => d.HocKy)
                .ToListAsync();

            return View(result);
        }

        public async Task<IActionResult> Create()
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            ViewBag.SinhViens = await _context.SinhVien.ToListAsync();
            ViewBag.MonHocs = await _context.MonHoc.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Diem diem)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            // TÍNH TOÁN ĐIỂM TỔNG KẾT
            var diemCC = diem.DiemChuyenCan ?? 0;
            var diemQK = diem.DiemQuaKy ?? 0;
            var diemThi = diem.DiemThi ?? 0;

            diem.DiemTongKet = diemCC * 0.1 + diemQK * 0.2 + diemThi * 0.7;

            // XẾP LOẠI THANG 10
            if (diem.DiemTongKet >= 9.0) diem.XepLoai = "Xuất sắc";
            else if (diem.DiemTongKet >= 8.0) diem.XepLoai = "Giỏi";
            else if (diem.DiemTongKet >= 6.5) diem.XepLoai = "Khá";
            else if (diem.DiemTongKet >= 5.0) diem.XepLoai = "Trung bình";
            else diem.XepLoai = "Yếu";

            // XẾP LOẠI THANG 4 (ĐIỂM CHỮ)
            if (diem.DiemTongKet >= 9.0) diem.XepLoai4 = "A+";
            else if (diem.DiemTongKet >= 8.5) diem.XepLoai4 = "A";
            else if (diem.DiemTongKet >= 8.0) diem.XepLoai4 = "B+";
            else if (diem.DiemTongKet >= 7.0) diem.XepLoai4 = "B";
            else if (diem.DiemTongKet >= 6.5) diem.XepLoai4 = "C+";
            else if (diem.DiemTongKet >= 5.5) diem.XepLoai4 = "C";
            else if (diem.DiemTongKet >= 5.0) diem.XepLoai4 = "D+";
            else if (diem.DiemTongKet >= 4.0) diem.XepLoai4 = "D";
            else diem.XepLoai4 = "F";

            _context.Add(diem);
            await _context.SaveChangesAsync();

            // GỬI EMAIL THÔNG BÁO
            var sinhVien = await _context.SinhVien.FindAsync(diem.MaSV);
            var monHoc = await _context.MonHoc.FindAsync(diem.MaMH);

            if (sinhVien != null && monHoc != null && !string.IsNullOrEmpty(sinhVien.Email))
            {
                await _emailService.SendGradeNotificationAsync(
                    sinhVien.Email,
                    sinhVien.HoTen,
                    monHoc.TenMH,
                    diem.DiemTongKet ?? 0,
                    diem.XepLoai ?? ""
                );
            }

            TempData["Success"] = "Thêm điểm thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var diem = await _context.Diem.FindAsync(id);
            if (diem == null)
                return NotFound();

            ViewBag.SinhViens = await _context.SinhVien.ToListAsync();
            ViewBag.MonHocs = await _context.MonHoc.ToListAsync();
            return View(diem);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Diem diem)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            if (id != diem.MaDiem)
                return NotFound();

            // TÍNH TOÁN ĐIỂM TỔNG KẾT
            var diemCC = diem.DiemChuyenCan ?? 0;
            var diemQK = diem.DiemQuaKy ?? 0;
            var diemThi = diem.DiemThi ?? 0;

            diem.DiemTongKet = diemCC * 0.1 + diemQK * 0.2 + diemThi * 0.7;

            // XẾP LOẠI THANG 10
            if (diem.DiemTongKet >= 9.0) diem.XepLoai = "Xuất sắc";
            else if (diem.DiemTongKet >= 8.0) diem.XepLoai = "Giỏi";
            else if (diem.DiemTongKet >= 6.5) diem.XepLoai = "Khá";
            else if (diem.DiemTongKet >= 5.0) diem.XepLoai = "Trung bình";
            else diem.XepLoai = "Yếu";

            // XẾP LOẠI THANG 4 (ĐIỂM CHỮ)
            if (diem.DiemTongKet >= 9.0) diem.XepLoai4 = "A+";
            else if (diem.DiemTongKet >= 8.5) diem.XepLoai4 = "A";
            else if (diem.DiemTongKet >= 8.0) diem.XepLoai4 = "B+";
            else if (diem.DiemTongKet >= 7.0) diem.XepLoai4 = "B";
            else if (diem.DiemTongKet >= 6.5) diem.XepLoai4 = "C+";
            else if (diem.DiemTongKet >= 5.5) diem.XepLoai4 = "C";
            else if (diem.DiemTongKet >= 5.0) diem.XepLoai4 = "D+";
            else if (diem.DiemTongKet >= 4.0) diem.XepLoai4 = "D";
            else diem.XepLoai4 = "F";

            _context.Update(diem);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật điểm thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var diem = await _context.Diem
                .Include(d => d.SinhVien)
                .Include(d => d.MonHoc)
                .FirstOrDefaultAsync(d => d.MaDiem == id);

            if (diem == null)
                return NotFound();

            return View(diem);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var diem = await _context.Diem.FindAsync(id);
            if (diem != null)
            {
                _context.Diem.Remove(diem);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Xóa điểm thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> ExportExcel(string search, string maKhoa, string maLop, string maSV, string maMH, int? hocKy, int? namHoc)
        {
            if (!CheckPermission("Admin", "GiangVien", "SinhVien"))
                return RedirectToAction("Login", "Account");

            var vaiTro = HttpContext.Session.GetString("VaiTro");
            var maNguoiDung = HttpContext.Session.GetString("MaNguoiDung");

            var query = _context.Diem
                .Include(d => d.SinhVien)
                    .ThenInclude(s => s!.Khoa)
                .Include(d => d.SinhVien)
                    .ThenInclude(s => s!.LopHoc)
                .Include(d => d.MonHoc)
                .AsQueryable();

            // Lọc theo vai trò
            if (vaiTro == "SinhVien")
            {
                query = query.Where(d => d.MaSV == maNguoiDung);
            }
            else if (vaiTro == "GiangVien")
            {
                var monHocGiangDay = await _context.GiangDay
                    .Where(gd => gd.MaGV == maNguoiDung)
                    .Select(gd => gd.MaMH)
                    .ToListAsync();

                if (monHocGiangDay.Any())
                    query = query.Where(d => monHocGiangDay.Contains(d.MaMH));
                else
                    query = query.Where(d => false);
            }

            // TÌM KIẾM
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(d =>
                    d.SinhVien!.HoTen.Contains(search) ||
                    d.SinhVien!.MaSV.Contains(search) ||
                    d.MonHoc!.TenMH.Contains(search)
                );
            }

            // LỌC theo khoa
            if (!string.IsNullOrEmpty(maKhoa))
            {
                query = query.Where(d => d.SinhVien!.MaKhoa == maKhoa);
            }

            // LỌC theo lớp
            if (!string.IsNullOrEmpty(maLop))
            {
                query = query.Where(d => d.SinhVien!.MaLop == maLop);
            }

            // Các bộ lọc khác
            if (!string.IsNullOrEmpty(maSV))
                query = query.Where(d => d.MaSV == maSV);

            if (!string.IsNullOrEmpty(maMH))
                query = query.Where(d => d.MaMH == maMH);

            if (hocKy.HasValue)
                query = query.Where(d => d.HocKy == hocKy.Value);

            if (namHoc.HasValue)
                query = query.Where(d => d.NamHoc == namHoc.Value);

            // Lấy dữ liệu
            var diems = await query
                .Select(d => new DiemViewModel
                {
                    MaDiem = d.MaDiem,
                    MaSV = d.MaSV ?? "",
                    HoTenSV = d.SinhVien!.HoTen,
                    MaMH = d.MaMH ?? "",
                    TenMH = d.MonHoc!.TenMH,
                    HocKy = d.HocKy,
                    NamHoc = d.NamHoc,
                    DiemChuyenCan = d.DiemChuyenCan,
                    DiemQuaKy = d.DiemQuaKy,
                    DiemThi = d.DiemThi,
                    DiemTongKet = d.DiemTongKet,
                    XepLoai = d.XepLoai
                })
                .ToListAsync();

            var excelData = await _excelService.ExportBangDiemAsync(diems);
            return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BangDiem_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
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