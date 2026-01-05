using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyDiemSinhVien.Models;

namespace QuanLyDiemSinhVien.Controllers
{
    public class QuanLyLichHocController : Controller
    {
        private readonly ApplicationDbContext _context;

        public QuanLyLichHocController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: QuanLyLichHoc/Index
        public async Task<IActionResult> Index(string maGV, string maMH, int? hocKy, int? namHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var query = _context.GiangDay
                .Include(g => g.GiangVien)
                    .ThenInclude(gv => gv!.Khoa)
                .Include(g => g.MonHoc)
                    .ThenInclude(m => m!.Khoa)
                .AsQueryable();

            // Lọc theo giảng viên
            if (!string.IsNullOrEmpty(maGV))
                query = query.Where(g => g.MaGV == maGV);

            // Lọc theo môn học
            if (!string.IsNullOrEmpty(maMH))
                query = query.Where(g => g.MaMH == maMH);

            // Lọc theo học kỳ
            if (hocKy.HasValue)
                query = query.Where(g => g.HocKy == hocKy.Value);

            // Lọc theo năm học
            if (namHoc.HasValue)
                query = query.Where(g => g.NamHoc == namHoc.Value);

            ViewBag.GiangViens = await _context.GiangVien.OrderBy(g => g.HoTen).ToListAsync();
            ViewBag.MonHocs = await _context.MonHoc.OrderBy(m => m.TenMH).ToListAsync();

            var result = await query
                .OrderByDescending(g => g.NamHoc)
                .ThenBy(g => g.HocKy)
                .ThenBy(g => g.MonHoc!.TenMH)
                .ToListAsync();

            // Thống kê
            ViewBag.TongLichHoc = result.Count;
            ViewBag.SoGiangVien = result.Select(g => g.MaGV).Distinct().Count();
            ViewBag.SoMonHoc = result.Select(g => g.MaMH).Distinct().Count();

            return View(result);
        }

        // GET: QuanLyLichHoc/Create
        public async Task<IActionResult> Create()
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            ViewBag.GiangViens = await _context.GiangVien
                .Include(g => g.Khoa)
                .OrderBy(g => g.HoTen)
                .ToListAsync();

            ViewBag.MonHocs = await _context.MonHoc
                .Include(m => m.Khoa)
                .OrderBy(m => m.TenMH)
                .ToListAsync();

            // Giá trị mặc định
            var model = new GiangDay
            {
                HocKy = GetCurrentHocKy(),
                NamHoc = DateTime.Now.Year
            };

            return View(model);
        }

        // POST: QuanLyLichHoc/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GiangDay giangDay)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            // Kiểm tra trùng lịch
            var exists = await _context.GiangDay.AnyAsync(g =>
                g.MaGV == giangDay.MaGV &&
                g.MaMH == giangDay.MaMH &&
                g.HocKy == giangDay.HocKy &&
                g.NamHoc == giangDay.NamHoc
            );

            if (exists)
            {
                ModelState.AddModelError("", "Lịch học này đã tồn tại!");
                ViewBag.GiangViens = await _context.GiangVien
                    .Include(g => g.Khoa)
                    .OrderBy(g => g.HoTen)
                    .ToListAsync();
                ViewBag.MonHocs = await _context.MonHoc
                    .Include(m => m.Khoa)
                    .OrderBy(m => m.TenMH)
                    .ToListAsync();
                return View(giangDay);
            }

            _context.Add(giangDay);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Thêm lịch học thành công!";
            return RedirectToAction(nameof(Index));
        }

        // GET: QuanLyLichHoc/Edit
        public async Task<IActionResult> Edit(string maGV, string maMH, int hocKy, int namHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var giangDay = await _context.GiangDay
                .Include(g => g.GiangVien)
                .Include(g => g.MonHoc)
                .FirstOrDefaultAsync(g =>
                    g.MaGV == maGV &&
                    g.MaMH == maMH &&
                    g.HocKy == hocKy &&
                    g.NamHoc == namHoc
                );

            if (giangDay == null)
                return NotFound();

            ViewBag.GiangViens = await _context.GiangVien
                .Include(g => g.Khoa)
                .OrderBy(g => g.HoTen)
                .ToListAsync();

            ViewBag.MonHocs = await _context.MonHoc
                .Include(m => m.Khoa)
                .OrderBy(m => m.TenMH)
                .ToListAsync();

            // Lưu khóa cũ để xử lý khi update
            ViewBag.OldMaGV = maGV;
            ViewBag.OldMaMH = maMH;
            ViewBag.OldHocKy = hocKy;
            ViewBag.OldNamHoc = namHoc;

            return View(giangDay);
        }

        // POST: QuanLyLichHoc/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string oldMaGV, string oldMaMH, int oldHocKy, int oldNamHoc, GiangDay giangDay)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            // Tìm bản ghi cũ
            var oldGiangDay = await _context.GiangDay.FirstOrDefaultAsync(g =>
                g.MaGV == oldMaGV &&
                g.MaMH == oldMaMH &&
                g.HocKy == oldHocKy &&
                g.NamHoc == oldNamHoc
            );

            if (oldGiangDay == null)
                return NotFound();

            // Kiểm tra trùng lịch (nếu thay đổi khóa)
            if (oldMaGV != giangDay.MaGV || oldMaMH != giangDay.MaMH ||
                oldHocKy != giangDay.HocKy || oldNamHoc != giangDay.NamHoc)
            {
                var exists = await _context.GiangDay.AnyAsync(g =>
                    g.MaGV == giangDay.MaGV &&
                    g.MaMH == giangDay.MaMH &&
                    g.HocKy == giangDay.HocKy &&
                    g.NamHoc == giangDay.NamHoc
                );

                if (exists)
                {
                    ModelState.AddModelError("", "Lịch học này đã tồn tại!");
                    ViewBag.GiangViens = await _context.GiangVien.OrderBy(g => g.HoTen).ToListAsync();
                    ViewBag.MonHocs = await _context.MonHoc.OrderBy(m => m.TenMH).ToListAsync();
                    return View(giangDay);
                }

                // Xóa bản ghi cũ và thêm mới (vì khóa chính thay đổi)
                _context.GiangDay.Remove(oldGiangDay);
                _context.GiangDay.Add(giangDay);
            }
            else
            {
                // Cập nhật bản ghi cũ
                oldGiangDay.MaGV = giangDay.MaGV;
                oldGiangDay.MaMH = giangDay.MaMH;
                oldGiangDay.HocKy = giangDay.HocKy;
                oldGiangDay.NamHoc = giangDay.NamHoc;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật lịch học thành công!";
            return RedirectToAction(nameof(Index));
        }

        // GET: QuanLyLichHoc/Delete
        public async Task<IActionResult> Delete(string maGV, string maMH, int hocKy, int namHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var giangDay = await _context.GiangDay
                .Include(g => g.GiangVien)
                    .ThenInclude(gv => gv!.Khoa)
                .Include(g => g.MonHoc)
                .FirstOrDefaultAsync(g =>
                    g.MaGV == maGV &&
                    g.MaMH == maMH &&
                    g.HocKy == hocKy &&
                    g.NamHoc == namHoc
                );

            if (giangDay == null)
                return NotFound();

            // Kiểm tra có sinh viên đăng ký không
            var soSVDangKy = await _context.DangKyMonHoc.CountAsync(dk =>
                dk.MaMH == maMH &&
                dk.HocKy == hocKy &&
                dk.NamHoc == namHoc
            );

            ViewBag.SoSVDangKy = soSVDangKy;

            return View(giangDay);
        }

        // POST: QuanLyLichHoc/Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string maGV, string maMH, int hocKy, int namHoc)
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            var giangDay = await _context.GiangDay.FirstOrDefaultAsync(g =>
                g.MaGV == maGV &&
                g.MaMH == maMH &&
                g.HocKy == hocKy &&
                g.NamHoc == namHoc
            );

            if (giangDay != null)
            {
                _context.GiangDay.Remove(giangDay);
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Xóa lịch học thành công!";
            return RedirectToAction(nameof(Index));
        }

        // GET: QuanLyLichHoc/ThongKe
        public async Task<IActionResult> ThongKe()
        {
            if (!CheckPermission("Admin"))
                return RedirectToAction("Login", "Account");

            // Thống kê khối lượng công việc của giảng viên
            var giangViens = await _context.GiangVien
                .Include(g => g.Khoa)
                .OrderBy(g => g.HoTen)
                .ToListAsync();

            var thongKe = new List<dynamic>();

            foreach (var gv in giangViens)
            {
                var soMonDang = await _context.GiangDay
                    .Where(gd => gd.MaGV == gv.MaGV)
                    .Select(gd => gd.MaMH)
                    .Distinct()
                    .CountAsync();

                var lichHienTai = await _context.GiangDay
                    .Where(gd => gd.MaGV == gv.MaGV)
                    .Include(gd => gd.MonHoc)
                    .ToListAsync();

                var tongTinChi = lichHienTai.Sum(l => l.MonHoc?.SoTinChi ?? 0);

                thongKe.Add(new
                {
                    MaGV = gv.MaGV,
                    HoTen = gv.HoTen,
                    TenKhoa = gv.Khoa?.TenKhoa ?? "",
                    SoMonDang = soMonDang,
                    TongTinChi = tongTinChi,
                    SoLichHoc = lichHienTai.Count
                });
            }

            ViewBag.ThongKe = thongKe;

            // Môn học chưa có giảng viên
            var monHocChuaCoGV = await _context.MonHoc
                .Where(m => !_context.GiangDay.Any(gd => gd.MaMH == m.MaMH))
                .Include(m => m.Khoa)
                .ToListAsync();

            ViewBag.MonHocChuaCoGV = monHocChuaCoGV;

            return View();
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