using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class MonHocController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MonHocController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string search, string maKhoa)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var query = _context.MonHoc
                .Include(m => m.Khoa)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(m => m.TenMH.Contains(search) || m.MaMH.Contains(search));

            if (!string.IsNullOrEmpty(maKhoa))
                query = query.Where(m => m.MaKhoa == maKhoa);

            ViewBag.Khoas = await _context.Khoa.ToListAsync();

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> Details(string id)
        {
            if (!CheckPermission("Admin", "GiangVien"))
                return RedirectToAction("Login", "Account");

            var monHoc = await _context.MonHoc
                .Include(m => m.Khoa)
                .Include(m => m.GiangDays)
                    .ThenInclude(gd => gd.GiangVien)
                .FirstOrDefaultAsync(m => m.MaMH == id);

            if (monHoc == null)
                return NotFound();

            return View(monHoc);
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
        public async Task<IActionResult> Create(MonHoc monHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (await _context.MonHoc.AnyAsync(m => m.MaMH == monHoc.MaMH))
            {
                ModelState.AddModelError("MaMH", "Mã môn học đã tồn tại!");
                ViewBag.Khoas = await _context.Khoa.ToListAsync();
                return View(monHoc);
            }

            _context.Add(monHoc);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm môn học thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var monHoc = await _context.MonHoc.FindAsync(id);
            if (monHoc == null)
                return NotFound();

            ViewBag.Khoas = await _context.Khoa.ToListAsync();
            return View(monHoc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, MonHoc monHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            if (id != monHoc.MaMH)
                return NotFound();

            _context.Update(monHoc);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật môn học thành công!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var monHoc = await _context.MonHoc
                .Include(m => m.Khoa)
                .FirstOrDefaultAsync(m => m.MaMH == id);

            if (monHoc == null)
                return NotFound();

            return View(monHoc);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var monHoc = await _context.MonHoc.FindAsync(id);
            if (monHoc != null)
            {
                _context.MonHoc.Remove(monHoc);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Xóa môn học thành công!";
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