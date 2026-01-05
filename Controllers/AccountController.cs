using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;
using System.Security.Cryptography;
using System.Text;

namespace QuanLyDiemSinhVien.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            // Nếu đã đăng nhập, chuyển về Home
            if (HttpContext.Session.GetString("TenDangNhap") != null)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kiểm tra tài khoản
            var taiKhoan = await _context.TaiKhoan
                .FirstOrDefaultAsync(t => t.TenDangNhap == model.TenDangNhap);

            if (taiKhoan == null)
            {
                ModelState.AddModelError("", "Tên đăng nhập không tồn tại!");
                return View(model);
            }

            // Kiểm tra tài khoản bị khóa
            if (!taiKhoan.TrangThai)
            {
                ModelState.AddModelError("", "Tài khoản đã bị khóa!");
                return View(model);
            }

            // Kiểm tra mật khẩu (tạm thời so sánh trực tiếp, sau này nên hash)
            if (taiKhoan.MatKhau != model.MatKhau)
            {
                ModelState.AddModelError("", "Mật khẩu không đúng!");
                return View(model);
            }

            // Lưu thông tin vào Session
            HttpContext.Session.SetString("TenDangNhap", taiKhoan.TenDangNhap);
            HttpContext.Session.SetString("VaiTro", taiKhoan.VaiTro);
            HttpContext.Session.SetString("MaNguoiDung", taiKhoan.MaNguoiDung ?? "");

            // Lấy tên người dùng
            string hoTen = "";
            switch (taiKhoan.VaiTro)
            {
                case "Admin":
                    hoTen = "Administrator";
                    break;
                case "GiangVien":
                    var gv = await _context.GiangVien.FindAsync(taiKhoan.MaNguoiDung);
                    hoTen = gv?.HoTen ?? "";
                    break;
                case "SinhVien":
                    var sv = await _context.SinhVien.FindAsync(taiKhoan.MaNguoiDung);
                    hoTen = sv?.HoTen ?? "";
                    break;
                case "CoVan":
                    var cv = await _context.GiangVien.FindAsync(taiKhoan.MaNguoiDung);
                    hoTen = cv?.HoTen ?? "";
                    break;
            }

            HttpContext.Session.SetString("HoTen", hoTen);

            // Chuyển hướng về trang chủ
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // GET: Account/ChangePassword
        [HttpGet]
        public IActionResult ChangePassword()
        {
            if (!CheckPermission())
                return RedirectToAction("Login");

            return View();
        }

        // POST: Account/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            if (!CheckPermission())
                return RedirectToAction("Login");

            var tenDangNhap = HttpContext.Session.GetString("TenDangNhap");
            var taiKhoan = await _context.TaiKhoan.FindAsync(tenDangNhap);

            if (taiKhoan == null)
            {
                return RedirectToAction("Login");
            }

            // Kiểm tra mật khẩu cũ
            if (taiKhoan.MatKhau != matKhauCu)
            {
                ModelState.AddModelError("", "Mật khẩu cũ không đúng!");
                return View();
            }

            // Kiểm tra mật khẩu mới
            if (matKhauMoi != xacNhanMatKhau)
            {
                ModelState.AddModelError("", "Mật khẩu mới và xác nhận không khớp!");
                return View();
            }

            if (matKhauMoi.Length < 6)
            {
                ModelState.AddModelError("", "Mật khẩu phải có ít nhất 6 ký tự!");
                return View();
            }

            // Cập nhật mật khẩu
            taiKhoan.MatKhau = matKhauMoi;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Profile
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var tenDangNhap = HttpContext.Session.GetString("TenDangNhap");
            if (string.IsNullOrEmpty(tenDangNhap))
                return RedirectToAction("Login");

            var vaiTro = HttpContext.Session.GetString("VaiTro");
            var maNguoiDung = HttpContext.Session.GetString("MaNguoiDung");

            // SINH VIÊN XEM THÔNG TIN CÁ NHÂN
            if (vaiTro == "SinhVien")
            {
                var sinhVien = await _context.SinhVien
                    .Include(s => s.Khoa)
                    .Include(s => s.LopHoc)
                    .Include(s => s.Diems)
                        .ThenInclude(d => d.MonHoc)
                    .FirstOrDefaultAsync(s => s.MaSV == maNguoiDung);

                if (sinhVien == null)
                    return NotFound();

                // TÍNH GPA
                ViewBag.GPA = CalculateGPA(sinhVien.Diems.ToList());

                return View("ProfileSinhVien", sinhVien);
            }

            // Admin và Giảng viên
            if (vaiTro == "Admin" || vaiTro == "GiangVien")
            {
                var giangVien = await _context.GiangVien
                    .Include(g => g.Khoa)
                    .FirstOrDefaultAsync(g => g.MaGV == maNguoiDung);

                if (giangVien == null)
                    return NotFound();

                return View("ProfileGiangVien", giangVien);
            }

            return RedirectToAction("Index", "Home");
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

        // Chuyển đổi GPA thang 10 sang thang 4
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

        // Xếp loại thang 10
        private string GetXepLoai10(double gpa)
        {
            if (gpa >= 9.0) return "Xuất sắc";
            if (gpa >= 8.0) return "Giỏi";
            if (gpa >= 6.5) return "Khá";
            if (gpa >= 5.0) return "Trung bình";
            return "Yếu";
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
}