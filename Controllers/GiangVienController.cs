using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;
using QuanLyDiemSinhVien.Services;

namespace QuanLyDiemSinhVien.Controllers
{
    public class GiangVienController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public GiangVienController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<IActionResult> Index(string search, string maKhoa)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var query = _context.GiangVien
                .Include(g => g.Khoa)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(g => g.HoTen.Contains(search) || g.MaGV.Contains(search));

            if (!string.IsNullOrEmpty(maKhoa))
                query = query.Where(g => g.MaKhoa == maKhoa);

            ViewBag.Khoas = await _context.Khoa.ToListAsync();

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> Details(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var giangVien = await _context.GiangVien
                .Include(g => g.Khoa)
                .Include(g => g.GiangDays)
                    .ThenInclude(gd => gd.MonHoc)
                .Include(g => g.CoVanHocTaps)
                    .ThenInclude(cv => cv.LopHoc)
                .FirstOrDefaultAsync(g => g.MaGV == id);

            if (giangVien == null)
                return NotFound();

            return View(giangVien);
        }

        public async Task<IActionResult> Create()
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            ViewBag.Khoas = await _context.Khoa.ToListAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GiangVien giangVien)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (await _context.GiangVien.AnyAsync(g => g.MaGV == giangVien.MaGV))
            {
                ModelState.AddModelError("MaGV", "Mã giảng viên đã tồn tại!");
                ViewBag.Khoas = await _context.Khoa.ToListAsync();
                return View(giangVien);
            }

            _context.Add(giangVien);
            await _context.SaveChangesAsync();

            var taiKhoan = new TaiKhoan
            {
                TenDangNhap = giangVien.MaGV,
                MatKhau = "123456",
                VaiTro = "GiangVien",
                MaNguoiDung = giangVien.MaGV,
                TrangThai = true,
                NgayTao = DateTime.Now
            };
            _context.TaiKhoan.Add(taiKhoan);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(giangVien.Email))
            {
                await _emailService.SendWelcomeEmailAsync(giangVien.Email, giangVien.HoTen, giangVien.MaGV, "123456");
            }

            TempData["Success"] = "Thêm giảng viên thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var giangVien = await _context.GiangVien.FindAsync(id);
            if (giangVien == null)
                return NotFound();

            ViewBag.Khoas = await _context.Khoa.ToListAsync();
            return View(giangVien);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, GiangVien giangVien)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (id != giangVien.MaGV)
                return NotFound();

            _context.Update(giangVien);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật giảng viên thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var giangVien = await _context.GiangVien
                .Include(g => g.Khoa)
                .FirstOrDefaultAsync(g => g.MaGV == id);

            if (giangVien == null)
                return NotFound();

            return View(giangVien);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var giangVien = await _context.GiangVien.FindAsync(id);
            if (giangVien != null)
            {
                _context.GiangVien.Remove(giangVien);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Xóa giảng viên thành công!";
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