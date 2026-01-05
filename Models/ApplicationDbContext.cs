using Microsoft.EntityFrameworkCore;

namespace QuanLyDiemSinhVien.Models
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSet cho các bảng
        public DbSet<Khoa> Khoa { get; set; }
        public DbSet<SinhVien> SinhVien { get; set; }
        public DbSet<GiangVien> GiangVien { get; set; }
        public DbSet<MonHoc> MonHoc { get; set; }
        public DbSet<LopHoc> LopHoc { get; set; }
        public DbSet<Diem> Diem { get; set; }
        public DbSet<TaiKhoan> TaiKhoan { get; set; }
        public DbSet<CoVanHocTap> CoVanHocTap { get; set; }
        public DbSet<GiangDay> GiangDay { get; set; }
        public DbSet<DangKyMonHoc> DangKyMonHoc { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cấu hình cho bảng Khoa
            modelBuilder.Entity<Khoa>(entity =>
            {
                entity.ToTable("Khoa");
                entity.HasKey(e => e.MaKhoa);
                entity.Property(e => e.MaKhoa).HasMaxLength(10).IsRequired();
                entity.Property(e => e.TenKhoa).HasMaxLength(100).IsRequired();
                entity.Property(e => e.SoDienThoai).HasMaxLength(15);
                entity.Property(e => e.Email).HasMaxLength(100);
            });

            // Cấu hình cho bảng SinhVien
            modelBuilder.Entity<SinhVien>(entity =>
            {
                entity.ToTable("SinhVien");
                entity.HasKey(e => e.MaSV);
                entity.Property(e => e.MaSV).HasMaxLength(10).IsRequired();
                entity.Property(e => e.HoTen).HasMaxLength(100).IsRequired();
                entity.Property(e => e.GioiTinh).HasMaxLength(3);
                entity.Property(e => e.DiaChi).HasMaxLength(200);
                entity.Property(e => e.SoDienThoai).HasMaxLength(15);
                entity.Property(e => e.Email).HasMaxLength(100);
                entity.Property(e => e.AnhDaiDien).HasMaxLength(255);

                entity.HasOne(e => e.Khoa)
                    .WithMany(k => k.SinhViens)
                    .HasForeignKey(e => e.MaKhoa)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.LopHoc)
                    .WithMany(l => l.SinhViens)
                    .HasForeignKey(e => e.MaLop)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Cấu hình cho bảng GiangVien
            modelBuilder.Entity<GiangVien>(entity =>
            {
                entity.ToTable("GiangVien");
                entity.HasKey(e => e.MaGV);
                entity.Property(e => e.MaGV).HasMaxLength(10).IsRequired();
                entity.Property(e => e.HoTen).HasMaxLength(100).IsRequired();
                entity.Property(e => e.GioiTinh).HasMaxLength(3);
                entity.Property(e => e.ChucVu).HasMaxLength(50);
                entity.Property(e => e.HocVi).HasMaxLength(50);
                entity.Property(e => e.SoDienThoai).HasMaxLength(15);
                entity.Property(e => e.Email).HasMaxLength(100);

                entity.HasOne(e => e.Khoa)
                    .WithMany(k => k.GiangViens)
                    .HasForeignKey(e => e.MaKhoa)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Cấu hình cho bảng MonHoc
            modelBuilder.Entity<MonHoc>(entity =>
            {
                entity.ToTable("MonHoc");
                entity.HasKey(e => e.MaMH);
                entity.Property(e => e.MaMH).HasMaxLength(10).IsRequired();
                entity.Property(e => e.TenMH).HasMaxLength(100).IsRequired();

                entity.HasOne(e => e.Khoa)
                    .WithMany(k => k.MonHocs)
                    .HasForeignKey(e => e.MaKhoa)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Cấu hình cho bảng LopHoc
            modelBuilder.Entity<LopHoc>(entity =>
            {
                entity.ToTable("LopHoc");
                entity.HasKey(e => e.MaLop);
                entity.Property(e => e.MaLop).HasMaxLength(10).IsRequired();
                entity.Property(e => e.TenLop).HasMaxLength(100).IsRequired();

                entity.HasOne(e => e.Khoa)
                    .WithMany(k => k.LopHocs)
                    .HasForeignKey(e => e.MaKhoa)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Cấu hình cho bảng Diem
            modelBuilder.Entity<Diem>(entity =>
            {
                entity.ToTable("Diem");
                entity.HasKey(e => e.MaDiem);
                entity.Property(e => e.XepLoai).HasMaxLength(20);

                entity.HasOne(e => e.SinhVien)
                    .WithMany(s => s.Diems)
                    .HasForeignKey(e => e.MaSV)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.MonHoc)
                    .WithMany(m => m.Diems)
                    .HasForeignKey(e => e.MaMH)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Cấu hình cho bảng TaiKhoan
            modelBuilder.Entity<TaiKhoan>(entity =>
            {
                entity.ToTable("TaiKhoan");
                entity.HasKey(e => e.TenDangNhap);
                entity.Property(e => e.TenDangNhap).HasMaxLength(50).IsRequired();
                entity.Property(e => e.MatKhau).HasMaxLength(255).IsRequired();
                entity.Property(e => e.VaiTro).HasMaxLength(20).IsRequired();
                entity.Property(e => e.MaNguoiDung).HasMaxLength(10);
            });

            // Cấu hình cho bảng CoVanHocTap
            modelBuilder.Entity<CoVanHocTap>(entity =>
            {
                entity.ToTable("CoVanHocTap");
                entity.HasKey(e => new { e.MaGV, e.MaLop });

                entity.HasOne(e => e.GiangVien)
                    .WithMany(g => g.CoVanHocTaps)
                    .HasForeignKey(e => e.MaGV)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.LopHoc)
                    .WithMany(l => l.CoVanHocTaps)
                    .HasForeignKey(e => e.MaLop)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Cấu hình cho bảng GiangDay
            modelBuilder.Entity<GiangDay>(entity =>
            {
                entity.ToTable("GiangDay");
                entity.HasKey(e => new { e.MaGV, e.MaMH, e.HocKy, e.NamHoc }); // ← ĐÃ SỬA

                entity.HasOne(e => e.GiangVien)
                    .WithMany(g => g.GiangDays)
                    .HasForeignKey(e => e.MaGV)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.MonHoc)
                    .WithMany(m => m.GiangDays)
                    .HasForeignKey(e => e.MaMH)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Cấu hình cho bảng DangKyMonHoc
            modelBuilder.Entity<DangKyMonHoc>(entity =>
            {
                entity.ToTable("DangKyMonHoc");
                entity.HasKey(e => new { e.MaSV, e.MaMH, e.HocKy, e.NamHoc }); // ← ĐÃ SỬA

                entity.HasOne(e => e.SinhVien)
                    .WithMany(s => s.DangKyMonHocs)
                    .HasForeignKey(e => e.MaSV)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.MonHoc)
                    .WithMany(m => m.DangKyMonHocs)
                    .HasForeignKey(e => e.MaMH)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}