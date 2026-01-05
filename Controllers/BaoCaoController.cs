using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class BaoCaoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BaoCaoController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: BaoCao/Index
        public async Task<IActionResult> Index()
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var model = new ThongKeViewModel();

            // Thống kê tổng quan
            model.TongSoSinhVien = await _context.SinhVien.CountAsync();
            model.TongSoGiangVien = await _context.GiangVien.CountAsync();
            model.TongSoMonHoc = await _context.MonHoc.CountAsync();
            model.TongSoLopHoc = await _context.LopHoc.CountAsync();

            // Thống kê theo xếp loại
            var allDiems = await _context.Diem
                .Where(d => d.DiemTongKet.HasValue)
                .ToListAsync();

            model.SoSinhVienXuatSac = allDiems.Count(d => d.DiemTongKet >= 9.0);
            model.SoSinhVienGioi = allDiems.Count(d => d.DiemTongKet >= 8.0 && d.DiemTongKet < 9.0);
            model.SoSinhVienKha = allDiems.Count(d => d.DiemTongKet >= 6.5 && d.DiemTongKet < 8.0);
            model.SoSinhVienTrungBinh = allDiems.Count(d => d.DiemTongKet >= 5.0 && d.DiemTongKet < 6.5);
            model.SoSinhVienYeu = allDiems.Count(d => d.DiemTongKet < 5.0);

            // Thống kê theo khoa
            var khoas = await _context.Khoa.ToListAsync();
            foreach (var khoa in khoas)
            {
                model.ThongKeTheoKhoa.Add(new ThongKeKhoa
                {
                    MaKhoa = khoa.MaKhoa,
                    TenKhoa = khoa.TenKhoa,
                    SoSinhVien = await _context.SinhVien.CountAsync(s => s.MaKhoa == khoa.MaKhoa),
                    SoGiangVien = await _context.GiangVien.CountAsync(g => g.MaKhoa == khoa.MaKhoa),
                    SoMonHoc = await _context.MonHoc.CountAsync(m => m.MaKhoa == khoa.MaKhoa)
                });
            }

            // Thống kê theo môn học
            var monHocs = await _context.MonHoc.Take(10).ToListAsync();
            foreach (var monHoc in monHocs)
            {
                var diemsMon = await _context.Diem
                    .Where(d => d.MaMH == monHoc.MaMH && d.DiemTongKet.HasValue)
                    .ToListAsync();

                if (diemsMon.Any())
                {
                    model.ThongKeTheoMonHoc.Add(new ThongKeMonHoc
                    {
                        MaMH = monHoc.MaMH,
                        TenMH = monHoc.TenMH,
                        DiemTrungBinh = Math.Round(diemsMon.Average(d => d.DiemTongKet.Value), 2),
                        SoSinhVienDat = diemsMon.Count(d => d.DiemTongKet >= 5.0),
                        SoSinhVienKhongDat = diemsMon.Count(d => d.DiemTongKet < 5.0)
                    });
                }
            }

            return View(model);
        }

        // GET: BaoCao/ThongKeTheoKhoa
        public async Task<IActionResult> ThongKeTheoKhoa(string maKhoa)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var khoa = await _context.Khoa.FindAsync(maKhoa);
            if (khoa == null)
                return NotFound();

            ViewBag.TenKhoa = khoa.TenKhoa;
            ViewBag.MaKhoa = maKhoa;

            // Thống kê sinh viên theo lớp
            var lopHocs = await _context.LopHoc
                .Where(l => l.MaKhoa == maKhoa)
                .ToListAsync();

            var thongKeLops = new List<dynamic>();
            foreach (var lop in lopHocs)
            {
                var sinhViens = await _context.SinhVien
                    .Where(s => s.MaLop == lop.MaLop)
                    .Include(s => s.Diems)
                        .ThenInclude(d => d.MonHoc)
                    .ToListAsync();

                var gpaList = new List<double>();
                foreach (var sv in sinhViens)
                {
                    var gpa = CalculateGPA(sv.Diems.ToList());
                    if (gpa.SoMonHoc > 0)
                        gpaList.Add(gpa.GPA10);
                }

                thongKeLops.Add(new
                {
                    TenLop = lop.TenLop,
                    SiSo = sinhViens.Count,
                    DiemTrungBinh = gpaList.Any() ? Math.Round(gpaList.Average(), 2) : 0,
                    SoSinhVienXuatSac = gpaList.Count(g => g >= 9.0),
                    SoSinhVienGioi = gpaList.Count(g => g >= 8.0 && g < 9.0),
                    SoSinhVienKha = gpaList.Count(g => g >= 6.5 && g < 8.0),
                    SoSinhVienTrungBinh = gpaList.Count(g => g >= 5.0 && g < 6.5),
                    SoSinhVienYeu = gpaList.Count(g => g < 5.0)
                });
            }

            ViewBag.ThongKeLops = thongKeLops;

            return View();
        }

        // GET: BaoCao/ThongKeTheoMonHoc
        public async Task<IActionResult> ThongKeTheoMonHoc(string maMH)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var monHoc = await _context.MonHoc.FindAsync(maMH);
            if (monHoc == null)
                return NotFound();

            ViewBag.TenMonHoc = monHoc.TenMH;
            ViewBag.MaMonHoc = maMH;

            // Lấy tất cả điểm của môn học
            var diems = await _context.Diem
                .Where(d => d.MaMH == maMH && d.DiemTongKet.HasValue)
                .Include(d => d.SinhVien)
                    .ThenInclude(s => s!.LopHoc)
                .OrderByDescending(d => d.DiemTongKet)
                .ToListAsync();

            // Thống kê phân bổ điểm
            ViewBag.TongSoSinhVien = diems.Count;
            ViewBag.DiemTrungBinh = diems.Any() ? Math.Round(diems.Average(d => d.DiemTongKet.Value), 2) : 0;
            ViewBag.DiemCaoNhat = diems.Any() ? diems.Max(d => d.DiemTongKet.Value) : 0;
            ViewBag.DiemThapNhat = diems.Any() ? diems.Min(d => d.DiemTongKet.Value) : 0;

            // Phân bổ theo điểm chữ
            ViewBag.SoSinhVienAPlus = diems.Count(d => d.XepLoai4 == "A+");
            ViewBag.SoSinhVienA = diems.Count(d => d.XepLoai4 == "A");
            ViewBag.SoSinhVienBPlus = diems.Count(d => d.XepLoai4 == "B+");
            ViewBag.SoSinhVienB = diems.Count(d => d.XepLoai4 == "B");
            ViewBag.SoSinhVienCPlus = diems.Count(d => d.XepLoai4 == "C+");
            ViewBag.SoSinhVienC = diems.Count(d => d.XepLoai4 == "C");
            ViewBag.SoSinhVienDPlus = diems.Count(d => d.XepLoai4 == "D+");
            ViewBag.SoSinhVienD = diems.Count(d => d.XepLoai4 == "D");
            ViewBag.SoSinhVienF = diems.Count(d => d.XepLoai4 == "F");

            return View(diems);
        }

        // GET: BaoCao/BangDiemTongKet
        public async Task<IActionResult> BangDiemTongKet(string maLop, int? hocKy, int? namHoc)
        {
            if (!CheckPermission("Admin", "GiangVien", "CoVan"))
                return RedirectToAction("Login", "Account");

            ViewBag.LopHocs = await _context.LopHoc.OrderBy(l => l.TenLop).ToListAsync();

            if (string.IsNullOrEmpty(maLop))
                return View(new List<SinhVien>());

            var lopHoc = await _context.LopHoc.FindAsync(maLop);
            ViewBag.TenLop = lopHoc?.TenLop;

            var sinhViens = await _context.SinhVien
                .Where(s => s.MaLop == maLop)
                .Include(s => s.Diems)
                    .ThenInclude(d => d.MonHoc)
                .OrderBy(s => s.MaSV)
                .ToListAsync();

            // Tính GPA cho từng sinh viên
            foreach (var sv in sinhViens)
            {
                var diems = sv.Diems.AsQueryable();

                if (hocKy.HasValue)
                    diems = diems.Where(d => d.HocKy == hocKy.Value);

                if (namHoc.HasValue)
                    diems = diems.Where(d => d.NamHoc == namHoc.Value);

                var gpa = CalculateGPA(diems.ToList());
                ViewData[$"GPA_{sv.MaSV}"] = gpa;
            }

            ViewBag.HocKy = hocKy;
            ViewBag.NamHoc = namHoc;

            return View(sinhViens);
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