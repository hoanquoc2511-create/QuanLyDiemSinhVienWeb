using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class LopHocController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LopHocController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string search, string maKhoa)
        {
            if (!CheckPermission("Admin", "GiangVien", "CoVan"))
                return RedirectToAction("Login", "Account");

            var query = _context.LopHoc
                .Include(l => l.Khoa)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(l => l.TenLop.Contains(search) || l.MaLop.Contains(search));

            if (!string.IsNullOrEmpty(maKhoa))
                query = query.Where(l => l.MaKhoa == maKhoa);

            ViewBag.Khoas = await _context.Khoa.ToListAsync();

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> Details(string id)
        {
            if (!CheckPermission("Admin", "GiangVien", "CoVan"))
                return RedirectToAction("Login", "Account");

            var lopHoc = await _context.LopHoc
                .Include(l => l.Khoa)
                .Include(l => l.SinhViens)
                .Include(l => l.CoVanHocTaps)
                    .ThenInclude(cv => cv.GiangVien)
                .FirstOrDefaultAsync(l => l.MaLop == id);

            if (lopHoc == null)
                return NotFound();

            return View(lopHoc);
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
        public async Task<IActionResult> Create(LopHoc lopHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (await _context.LopHoc.AnyAsync(l => l.MaLop == lopHoc.MaLop))
            {
                ModelState.AddModelError("MaLop", "Mã lớp học đã tồn tại!");
                ViewBag.Khoas = await _context.Khoa.ToListAsync();
                return View(lopHoc);
            }

            _context.Add(lopHoc);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm lớp học thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var lopHoc = await _context.LopHoc.FindAsync(id);
            if (lopHoc == null)
                return NotFound();

            ViewBag.Khoas = await _context.Khoa.ToListAsync();
            return View(lopHoc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, LopHoc lopHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (id != lopHoc.MaLop)
                return NotFound();

            _context.Update(lopHoc);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật lớp học thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var lopHoc = await _context.LopHoc
                .Include(l => l.Khoa)
                .FirstOrDefaultAsync(l => l.MaLop == id);

            if (lopHoc == null)
                return NotFound();

            return View(lopHoc);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var lopHoc = await _context.LopHoc.FindAsync(id);
            if (lopHoc != null)
            {
                _context.LopHoc.Remove(lopHoc);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Xóa lớp học thành công!";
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