using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TaiKhoanController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: TaiKhoan/Index
        public async Task<IActionResult> Index(string search, string vaiTro, bool? trangThai)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var query = _context.TaiKhoan.AsQueryable();

            // Tìm kiếm
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(t => t.TenDangNhap.Contains(search) ||
                                        (t.MaNguoiDung != null && t.MaNguoiDung.Contains(search)));
            }

            // Lọc theo vai trò
            if (!string.IsNullOrEmpty(vaiTro))
            {
                query = query.Where(t => t.VaiTro == vaiTro);
            }

            // Lọc theo trạng thái
            if (trangThai.HasValue)
            {
                query = query.Where(t => t.TrangThai == trangThai.Value);
            }

            var taiKhoans = await query.OrderByDescending(t => t.NgayTao).ToListAsync();

            // Lấy thông tin người dùng
            foreach (var tk in taiKhoans)
            {
                switch (tk.VaiTro)
                {
                    case "SinhVien":
                        var sv = await _context.SinhVien.FindAsync(tk.MaNguoiDung);
                        ViewData[$"HoTen_{tk.TenDangNhap}"] = sv?.HoTen ?? "";
                        break;
                    case "GiangVien":
                    case "CoVan":
                        var gv = await _context.GiangVien.FindAsync(tk.MaNguoiDung);
                        ViewData[$"HoTen_{tk.TenDangNhap}"] = gv?.HoTen ?? "";
                        break;
                    case "Admin":
                        ViewData[$"HoTen_{tk.TenDangNhap}"] = "Administrator";
                        break;
                }
            }

            return View(taiKhoans);
        }

        // GET: TaiKhoan/Create
        public async Task<IActionResult> Create()
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            ViewBag.SinhViens = await _context.SinhVien.ToListAsync();
            ViewBag.GiangViens = await _context.GiangVien.ToListAsync();
            return View();
        }

        // POST: TaiKhoan/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaiKhoan taiKhoan)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (await _context.TaiKhoan.AnyAsync(t => t.TenDangNhap == taiKhoan.TenDangNhap))
            {
                ModelState.AddModelError("TenDangNhap", "Tên đăng nhập đã tồn tại!");
                ViewBag.SinhViens = await _context.SinhVien.ToListAsync();
                ViewBag.GiangViens = await _context.GiangVien.ToListAsync();
                return View(taiKhoan);
            }

            taiKhoan.NgayTao = DateTime.Now;
            taiKhoan.TrangThai = true;

            _context.Add(taiKhoan);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm tài khoản thành công!";
            return RedirectToAction(nameof(Index));
        }

        // GET: TaiKhoan/Edit/username
        public async Task<IActionResult> Edit(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var taiKhoan = await _context.TaiKhoan.FindAsync(id);
            if (taiKhoan == null)
                return NotFound();

            ViewBag.SinhViens = await _context.SinhVien.ToListAsync();
            ViewBag.GiangViens = await _context.GiangVien.ToListAsync();
            return View(taiKhoan);
        }

        // POST: TaiKhoan/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, TaiKhoan taiKhoan)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (id != taiKhoan.TenDangNhap)
                return NotFound();

            _context.Update(taiKhoan);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật tài khoản thành công!";
            return RedirectToAction(nameof(Index));
        }

        // POST: TaiKhoan/ToggleStatus
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(string tenDangNhap)
        {
            if (!CheckPermission("Admin"))
                return Json(new { success = false, message = "Không có quyền" });

            var taiKhoan = await _context.TaiKhoan.FindAsync(tenDangNhap);
            if (taiKhoan == null)
                return Json(new { success = false, message = "Không tìm thấy tài khoản" });

            taiKhoan.TrangThai = !taiKhoan.TrangThai;
            await _context.SaveChangesAsync();

            return Json(new { success = true, trangThai = taiKhoan.TrangThai });
        }

        // POST: TaiKhoan/ResetPassword
        [HttpPost]
        public async Task<IActionResult> ResetPassword(string tenDangNhap)
        {
            if (!CheckPermission("Admin"))
                return Json(new { success = false, message = "Không có quyền" });

            var taiKhoan = await _context.TaiKhoan.FindAsync(tenDangNhap);
            if (taiKhoan == null)
                return Json(new { success = false, message = "Không tìm thấy tài khoản" });

            taiKhoan.MatKhau = "123456";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đã reset mật khẩu về 123456" });
        }

        // GET: TaiKhoan/Delete
        public async Task<IActionResult> Delete(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var taiKhoan = await _context.TaiKhoan.FindAsync(id);
            if (taiKhoan == null)
                return NotFound();

            // Lấy tên người dùng
            string hoTen = "";
            switch (taiKhoan.VaiTro)
            {
                case "SinhVien":
                    var sv = await _context.SinhVien.FindAsync(taiKhoan.MaNguoiDung);
                    hoTen = sv?.HoTen ?? "";
                    break;
                case "GiangVien":
                case "CoVan":
                    var gv = await _context.GiangVien.FindAsync(taiKhoan.MaNguoiDung);
                    hoTen = gv?.HoTen ?? "";
                    break;
                case "Admin":
                    hoTen = "Administrator";
                    break;
            }
            ViewBag.HoTen = hoTen;

            return View(taiKhoan);
        }

        // POST: TaiKhoan/Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var taiKhoan = await _context.TaiKhoan.FindAsync(id);
            if (taiKhoan != null)
            {
                _context.TaiKhoan.Remove(taiKhoan);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Xóa tài khoản thành công!";
            return RedirectToAction(nameof(Index));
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