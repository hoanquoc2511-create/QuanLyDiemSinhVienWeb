using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyDiemSinhVien.Models
{
    // ==================== ENTITY CLASSES ====================

    // Bảng Khoa
    public class Khoa
    {
        [Key]
        [StringLength(10)]
        public string MaKhoa { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string TenKhoa { get; set; } = string.Empty;

        [StringLength(15)]
        public string? SoDienThoai { get; set; }

        [StringLength(100)]
        public string? Email { get; set; }

        // Navigation properties
        public virtual ICollection<SinhVien> SinhViens { get; set; } = new List<SinhVien>();
        public virtual ICollection<GiangVien> GiangViens { get; set; } = new List<GiangVien>();
        public virtual ICollection<MonHoc> MonHocs { get; set; } = new List<MonHoc>();
        public virtual ICollection<LopHoc> LopHocs { get; set; } = new List<LopHoc>();
    }

    // Bảng SinhVien
    public class SinhVien
    {
        [Key]
        [StringLength(10)]
        public string MaSV { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string HoTen { get; set; } = string.Empty;

        public DateTime NgaySinh { get; set; }

        [StringLength(3)]
        public string? GioiTinh { get; set; }

        [StringLength(200)]
        public string? DiaChi { get; set; }

        [StringLength(15)]
        public string? SoDienThoai { get; set; }

        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(255)]
        public string? AnhDaiDien { get; set; }

        [StringLength(10)]
        public string? MaKhoa { get; set; }

        [StringLength(10)]
        public string? MaLop { get; set; }
        public int? KhoaHoc { get; set; }

        // Navigation properties
        [ForeignKey("MaKhoa")]
        public virtual Khoa? Khoa { get; set; }

        [ForeignKey("MaLop")]
        public virtual LopHoc? LopHoc { get; set; }

        public virtual ICollection<Diem> Diems { get; set; } = new List<Diem>();
        public virtual ICollection<DangKyMonHoc> DangKyMonHocs { get; set; } = new List<DangKyMonHoc>();
    }

    // Bảng GiangVien
    public class GiangVien
    {
        [Key]
        [StringLength(10)]
        public string MaGV { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string HoTen { get; set; } = string.Empty;

        public DateTime NgaySinh { get; set; }

        [StringLength(3)]
        public string? GioiTinh { get; set; }

        [StringLength(50)]
        public string? ChucVu { get; set; }

        [StringLength(50)]
        public string? HocVi { get; set; }

        [StringLength(15)]
        public string? SoDienThoai { get; set; }

        [StringLength(100)]
        public string? Email { get; set; }

        [StringLength(10)]
        public string? MaKhoa { get; set; }

        // Navigation properties
        [ForeignKey("MaKhoa")]
        public virtual Khoa? Khoa { get; set; }

        public virtual ICollection<CoVanHocTap> CoVanHocTaps { get; set; } = new List<CoVanHocTap>();
        public virtual ICollection<GiangDay> GiangDays { get; set; } = new List<GiangDay>();
    }

    // Bảng MonHoc
    public class MonHoc
    {
        [Key]
        [StringLength(10)]
        public string MaMH { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string TenMH { get; set; } = string.Empty;

        public int SoTinChi { get; set; }

        public int SoTietLyThuyet { get; set; }

        public int SoTietThucHanh { get; set; }

        [StringLength(10)]
        public string? MaKhoa { get; set; }

        // Navigation properties
        [ForeignKey("MaKhoa")]
        public virtual Khoa? Khoa { get; set; }

        public virtual ICollection<Diem> Diems { get; set; } = new List<Diem>();
        public virtual ICollection<GiangDay> GiangDays { get; set; } = new List<GiangDay>();
        public virtual ICollection<DangKyMonHoc> DangKyMonHocs { get; set; } = new List<DangKyMonHoc>();
    }

    // Bảng LopHoc
    public class LopHoc
    {
        [Key]
        [StringLength(10)]
        public string MaLop { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string TenLop { get; set; } = string.Empty;

        public int NamNhapHoc { get; set; }

        public int SiSo { get; set; }

        [StringLength(10)]
        public string? MaKhoa { get; set; }

        // Navigation properties
        [ForeignKey("MaKhoa")]
        public virtual Khoa? Khoa { get; set; }

        public virtual ICollection<SinhVien> SinhViens { get; set; } = new List<SinhVien>();
        public virtual ICollection<CoVanHocTap> CoVanHocTaps { get; set; } = new List<CoVanHocTap>();
    }

    // Bảng Diem
    // Bảng Diem
    public class Diem
    {
        [Key]
        public int MaDiem { get; set; }

        [StringLength(10)]
        public string? MaSV { get; set; }

        [StringLength(10)]
        public string? MaMH { get; set; }

        public int HocKy { get; set; }

        public int NamHoc { get; set; }

        public double? DiemChuyenCan { get; set; }

        public double? DiemQuaKy { get; set; }

        public double? DiemThi { get; set; }

        public double? DiemTongKet { get; set; }

        [StringLength(20)]
        public string? XepLoai { get; set; }

        [StringLength(5)]
        public string? XepLoai4 { get; set; }  

        // Navigation properties
        [ForeignKey("MaSV")]
        public virtual SinhVien? SinhVien { get; set; }

        [ForeignKey("MaMH")]
        public virtual MonHoc? MonHoc { get; set; }
    }
    // Bảng TaiKhoan
    public class TaiKhoan
    {
        [Key]
        [StringLength(50)]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string MatKhau { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string VaiTro { get; set; } = string.Empty;

        [StringLength(10)]
        public string? MaNguoiDung { get; set; }

        public bool TrangThai { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;
    }

    // Bảng CoVanHocTap
    public class CoVanHocTap
    {
        [Key]
        [Column(Order = 0)]
        [StringLength(10)]
        public string MaGV { get; set; } = string.Empty;

        [Key]
        [Column(Order = 1)]
        [StringLength(10)]
        public string MaLop { get; set; } = string.Empty;

        public DateTime NgayBatDau { get; set; }

        public DateTime? NgayKetThuc { get; set; }

        // Navigation properties
        [ForeignKey("MaGV")]
        public virtual GiangVien? GiangVien { get; set; }

        [ForeignKey("MaLop")]
        public virtual LopHoc? LopHoc { get; set; }
    }

    // Bảng GiangDay
    public class GiangDay
    {
        [Key]
        [Column(Order = 0)]
        [StringLength(10)]
        public string MaGV { get; set; } = string.Empty;

        [Key]
        [Column(Order = 1)]
        [StringLength(10)]
        public string MaMH { get; set; } = string.Empty;

        public int HocKy { get; set; }

        public int NamHoc { get; set; }

        // Navigation properties
        [ForeignKey("MaGV")]
        public virtual GiangVien? GiangVien { get; set; }

        [ForeignKey("MaMH")]
        public virtual MonHoc? MonHoc { get; set; }
    }

    // Bảng DangKyMonHoc
    public class DangKyMonHoc
    {
        [Key]
        [Column(Order = 0)]
        [StringLength(10)]
        public string MaSV { get; set; } = string.Empty;

        [Key]
        [Column(Order = 1)]
        [StringLength(10)]
        public string MaMH { get; set; } = string.Empty;

        public int HocKy { get; set; }

        public int NamHoc { get; set; }

        public DateTime NgayDangKy { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("MaSV")]
        public virtual SinhVien? SinhVien { get; set; }

        [ForeignKey("MaMH")]
        public virtual MonHoc? MonHoc { get; set; }
    }

    // ==================== VIEW MODELS ====================

    // ViewModel cho đăng nhập
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
        [Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu không được để trống")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; } = string.Empty;

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool GhiNho { get; set; }
    }

    // ViewModel cho nhập điểm
    public class DiemViewModel
    {
        public int MaDiem { get; set; }
        public string MaSV { get; set; } = string.Empty;
        public string HoTenSV { get; set; } = string.Empty;
        public string MaMH { get; set; } = string.Empty;
        public string TenMH { get; set; } = string.Empty;
        public int HocKy { get; set; }
        public int NamHoc { get; set; }

        [Range(0, 10, ErrorMessage = "Điểm chuyên cần phải từ 0 đến 10")]
        public double? DiemChuyenCan { get; set; }  // ĐỔI THÀNH double

        [Range(0, 10, ErrorMessage = "Điểm quá kỳ phải từ 0 đến 10")]
        public double? DiemQuaKy { get; set; }      // ĐỔI THÀNH double

        [Range(0, 10, ErrorMessage = "Điểm thi phải từ 0 đến 10")]
        public double? DiemThi { get; set; }        // ĐỔI THÀNH double

        public double? DiemTongKet { get; set; }    // ĐỔI THÀNH double
        public string? XepLoai { get; set; }
    }

    // ViewModel cho thống kê
    public class ThongKeViewModel
    {
        public int TongSoSinhVien { get; set; }
        public int TongSoGiangVien { get; set; }
        public int TongSoMonHoc { get; set; }
        public int TongSoLopHoc { get; set; }
        public int SoSinhVienXuatSac { get; set; }
        public int SoSinhVienGioi { get; set; }
        public int SoSinhVienKha { get; set; }
        public int SoSinhVienTrungBinh { get; set; }
        public int SoSinhVienYeu { get; set; }
        public List<ThongKeKhoa> ThongKeTheoKhoa { get; set; } = new List<ThongKeKhoa>();
        public List<ThongKeMonHoc> ThongKeTheoMonHoc { get; set; } = new List<ThongKeMonHoc>();
    }

    public class ThongKeKhoa
    {
        public string MaKhoa { get; set; } = string.Empty;
        public string TenKhoa { get; set; } = string.Empty;
        public int SoSinhVien { get; set; }
        public int SoGiangVien { get; set; }
        public int SoMonHoc { get; set; }
    }

    public class ThongKeMonHoc
    {
        public string MaMH { get; set; } = string.Empty;
        public string TenMH { get; set; } = string.Empty;
        public double DiemTrungBinh { get; set; }  // ĐỔI THÀNH double
        public int SoSinhVienDat { get; set; }
        public int SoSinhVienKhongDat { get; set; }
    }
    // ViewModel cho GPA
    public class GPAViewModel
    {
        public double GPA10 { get; set; }
        public double GPA4 { get; set; }
        public string XepLoai10 { get; set; } = string.Empty;
        public string XepLoai4 { get; set; } = string.Empty;
        public int TongTinChi { get; set; }
        public int SoMonHoc { get; set; }
    }

}