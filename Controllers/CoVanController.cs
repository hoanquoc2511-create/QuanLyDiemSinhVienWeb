using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class CoVanController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CoVanController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: CoVan/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            if (!CheckPermission("CoVan"))
                return RedirectToAction("Login", "Account");

            var maGV = HttpContext.Session.GetString("MaNguoiDung");

            // Lấy lớp cố vấn đang phụ trách
            var coVan = await _context.CoVanHocTap
                .Include(cv => cv.LopHoc)
                    .ThenInclude(l => l!.Khoa)
                .FirstOrDefaultAsync(cv => cv.MaGV == maGV && cv.NgayKetThuc == null);

            if (coVan == null)
            {
                TempData["Error"] = "Bạn chưa được phân công làm cố vấn lớp nào!";
                return View("NoClass");
            }

            var maLop = coVan.MaLop;
            ViewBag.LopHoc = coVan.LopHoc;
            ViewBag.TenGV = HttpContext.Session.GetString("HoTen");

            // Lấy danh sách sinh viên
            var sinhViens = await _context.SinhVien
                .Where(s => s.MaLop == maLop)
                .Include(s => s.Diems)
                    .ThenInclude(d => d.MonHoc)
                .ToListAsync();

            // Thống kê
            var thongKe = new DashboardCoVanViewModel
            {
                TongSoSinhVien = sinhViens.Count,
                MaLop = maLop,
                TenLop = coVan.LopHoc?.TenLop ?? "",
                TenKhoa = coVan.LopHoc?.Khoa?.TenKhoa ?? ""
            };

            // Tính GPA và phân loại
            foreach (var sv in sinhViens)
            {
                var gpa = CalculateGPA(sv.Diems.ToList());

                if (gpa.SoMonHoc > 0)
                {
                    thongKe.DiemTrungBinh += gpa.GPA10;

                    // ✅ ĐÃ SỬA: Xếp loại theo thang 10
                    if (gpa.GPA10 >= 8.0) thongKe.SoSinhVienGioi++;           // GPA >= 8.0
                    else if (gpa.GPA10 >= 7.0) thongKe.SoSinhVienKha++;        // GPA >= 7.0
                    else if (gpa.GPA10 >= 5.5) thongKe.SoSinhVienTrungBinh++;  // GPA >= 5.5
                    else if (gpa.GPA10 >= 4.0) thongKe.SoSinhVienYeu++;        // GPA >= 4.0
                    else thongKe.SoSinhVienKem++;                               // GPA < 4.0

                    // Cảnh báo GPA < 1.5
                    if (gpa.GPA10 < 1.5)
                    {
                        thongKe.CanhBaoHocLuc.Add(new CanhBaoItem
                        {
                            MaSV = sv.MaSV,
                            HoTen = sv.HoTen,
                            LoaiCanhBao = "GPA thấp",
                            NoiDung = $"GPA: {gpa.GPA10:F2} (< 1.5)",
                            MucDo = "Nghiêm trọng"
                        });
                    }
                }
            }

            if (sinhViens.Count > 0)
                thongKe.DiemTrungBinh = Math.Round(thongKe.DiemTrungBinh / sinhViens.Count, 2);

            // Cảnh báo nghỉ học (giả định - cần bảng DiemDanh thực tế)
            var random = new Random();
            foreach (var sv in sinhViens.Take(3))
            {
                var soNgayNghi = random.Next(15, 25);
                thongKe.CanhBaoVangMat.Add(new CanhBaoItem
                {
                    MaSV = sv.MaSV,
                    HoTen = sv.HoTen,
                    LoaiCanhBao = "Vắng mặt nhiều",
                    NoiDung = $"Nghỉ {soNgayNghi}/100 buổi ({soNgayNghi}%)",
                    MucDo = soNgayNghi > 20 ? "Nghiêm trọng" : "Cảnh báo"
                });
            }

            return View(thongKe);
        }

        // GET: CoVan/DanhSachSinhVien
        public async Task<IActionResult> DanhSachSinhVien()
        {
            if (!CheckPermission("CoVan"))
                return RedirectToAction("Login", "Account");

            var maGV = HttpContext.Session.GetString("MaNguoiDung");

            var coVan = await _context.CoVanHocTap
                .Include(cv => cv.LopHoc)
                .FirstOrDefaultAsync(cv => cv.MaGV == maGV && cv.NgayKetThuc == null);

            if (coVan == null)
            {
                TempData["Error"] = "Bạn chưa được phân công làm cố vấn!";
                return RedirectToAction("Dashboard");
            }

            var sinhViens = await _context.SinhVien
                .Where(s => s.MaLop == coVan.MaLop)
                .Include(s => s.Diems)
                    .ThenInclude(d => d.MonHoc)
                .OrderBy(s => s.MaSV)
                .ToListAsync();

            // Tính GPA cho từng sinh viên
            var danhSach = new List<SinhVienGPAViewModel>();
            foreach (var sv in sinhViens)
            {
                var gpa = CalculateGPA(sv.Diems.ToList());
                danhSach.Add(new SinhVienGPAViewModel
                {
                    MaSV = sv.MaSV,
                    HoTen = sv.HoTen,
                    NgaySinh = sv.NgaySinh,
                    GioiTinh = sv.GioiTinh,
                    SoDienThoai = sv.SoDienThoai,
                    Email = sv.Email,
                    GPA10 = gpa.GPA10,
                    GPA4 = gpa.GPA4,
                    XepLoai = gpa.XepLoai10,
                    TongTinChi = gpa.TongTinChi,
                    SoMonHoc = gpa.SoMonHoc
                });
            }

            // Xếp hạng
            danhSach = danhSach.OrderByDescending(s => s.GPA10).ToList();
            int rank = 1;
            foreach (var sv in danhSach)
            {
                sv.XepHang = rank++;
            }

            ViewBag.LopHoc = coVan.LopHoc;
            ViewBag.TongSinhVien = danhSach.Count;
            ViewBag.DiemTrungBinh = danhSach.Any() ? danhSach.Average(s => s.GPA10) : 0;

            return View(danhSach);
        }

        // GET: CoVan/KetQuaHocTap/20220001
        public async Task<IActionResult> KetQuaHocTap(string maSV)
        {
            if (!CheckPermission("CoVan"))
                return RedirectToAction("Login", "Account");

            var maGV = HttpContext.Session.GetString("MaNguoiDung");

            // Kiểm tra sinh viên có thuộc lớp cố vấn không
            var coVan = await _context.CoVanHocTap
                .FirstOrDefaultAsync(cv => cv.MaGV == maGV && cv.NgayKetThuc == null);

            if (coVan == null)
                return RedirectToAction("Dashboard");

            var sinhVien = await _context.SinhVien
                .Include(s => s.Diems)
                    .ThenInclude(d => d.MonHoc)
                .Include(s => s.LopHoc)
                .FirstOrDefaultAsync(s => s.MaSV == maSV && s.MaLop == coVan.MaLop);

            if (sinhVien == null)
            {
                TempData["Error"] = "Sinh viên không thuộc lớp bạn phụ trách!";
                return RedirectToAction("DanhSachSinhVien");
            }

            // Tính GPA
            var gpa = CalculateGPA(sinhVien.Diems.ToList());
            ViewBag.GPA = gpa;

            // Phân tích theo học kỳ
            var ketQuaTheoKy = sinhVien.Diems
                .GroupBy(d => new { d.HocKy, d.NamHoc })
                .Select(g => new
                {
                    HocKy = g.Key.HocKy,
                    NamHoc = g.Key.NamHoc,
                    Diems = g.ToList()
                })
                .OrderBy(g => g.NamHoc)
                .ThenBy(g => g.HocKy)
                .ToList();

            var gpaTheoKy = new List<GPATheoKyViewModel>();
            foreach (var ky in ketQuaTheoKy)
            {
                var gpaKy = CalculateGPA(ky.Diems);
                gpaTheoKy.Add(new GPATheoKyViewModel
                {
                    HocKy = ky.HocKy,
                    NamHoc = ky.NamHoc,
                    GPA10 = gpaKy.GPA10,
                    GPA4 = gpaKy.GPA4,
                    SoMonHoc = gpaKy.SoMonHoc,
                    TongTinChi = gpaKy.TongTinChi
                });
            }

            ViewBag.GPATheoKy = gpaTheoKy;

            return View(sinhVien);
        }

        // HÀM TÍNH GPA
        private GPAViewModel CalculateGPA(List<Diem> diems)
        {
            var gpaResult = new GPAViewModel();

            if (!diems.Any() || !diems.Any(d => d.DiemTongKet.HasValue))
                return gpaResult;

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
                gpaResult.XepLoai4 = GetXepLoai4(gpaResult.GPA4);  // ✅ ĐÃ SỬA
            }

            return gpaResult;
        }

        // ✅ ĐÃ SỬA: Convert GPA thang 10 sang thang 4
        private double ConvertToGPA4(double gpa10)
        {
            if (gpa10 >= 9.0) return 4.0;   // A+
            if (gpa10 >= 8.5) return 3.7;   // A
            if (gpa10 >= 8.0) return 3.5;   // B+
            if (gpa10 >= 7.0) return 3.0;   // B
            if (gpa10 >= 6.5) return 2.5;   // C+
            if (gpa10 >= 5.5) return 2.0;   // C
            if (gpa10 >= 5.0) return 1.5;   // D+
            if (gpa10 >= 4.0) return 1.0;   // D
            return 0;                        // F
        }

        // ✅ ĐÃ SỬA: Xếp loại theo thang 10
        private string GetXepLoai10(double gpa)
        {
            if (gpa >= 8.0) return "Giỏi";          // GPA >= 8.0
            if (gpa >= 7.0) return "Khá";           // GPA >= 7.0
            if (gpa >= 5.5) return "Trung bình";    // GPA >= 5.5
            if (gpa >= 4.0) return "Yếu";           // GPA >= 4.0
            return "Kém";                            // GPA < 4.0
        }

        // ✅ THÊM MỚI: Xếp loại theo thang 4
        private string GetXepLoai4(double gpa4)
        {
            if (gpa4 >= 3.5) return "Giỏi";         // A, A+
            if (gpa4 >= 3.0) return "Khá";          // B, B+
            if (gpa4 >= 2.0) return "Trung bình";   // C, C+
            if (gpa4 >= 1.0) return "Yếu";          // D, D+
            return "Kém";                            // F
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

    // VIEW MODELS
    public class DashboardCoVanViewModel
    {
        public string MaLop { get; set; } = "";
        public string TenLop { get; set; } = "";
        public string TenKhoa { get; set; } = "";
        public int TongSoSinhVien { get; set; }
        public int SoSinhVienGioi { get; set; }
        public int SoSinhVienKha { get; set; }
        public int SoSinhVienTrungBinh { get; set; }
        public int SoSinhVienYeu { get; set; }
        public int SoSinhVienKem { get; set; }
        public double DiemTrungBinh { get; set; }
        public List<CanhBaoItem> CanhBaoHocLuc { get; set; } = new List<CanhBaoItem>();
        public List<CanhBaoItem> CanhBaoVangMat { get; set; } = new List<CanhBaoItem>();
    }

    public class CanhBaoItem
    {
        public string MaSV { get; set; } = "";
        public string HoTen { get; set; } = "";
        public string LoaiCanhBao { get; set; } = "";
        public string NoiDung { get; set; } = "";
        public string MucDo { get; set; } = "";
    }

    public class SinhVienGPAViewModel
    {
        public string MaSV { get; set; } = "";
        public string HoTen { get; set; } = "";
        public DateTime NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
        public string? SoDienThoai { get; set; }
        public string? Email { get; set; }
        public double GPA10 { get; set; }
        public double GPA4 { get; set; }
        public string XepLoai { get; set; } = "";
        public int TongTinChi { get; set; }
        public int SoMonHoc { get; set; }
        public int XepHang { get; set; }
    }

    public class GPATheoKyViewModel
    {
        public int HocKy { get; set; }
        public int NamHoc { get; set; }
        public double GPA10 { get; set; }
        public double GPA4 { get; set; }
        public int SoMonHoc { get; set; }
        public int TongTinChi { get; set; }
    }
}