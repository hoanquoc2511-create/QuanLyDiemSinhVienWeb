using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using QuanLyDiemSinhVien.Models;
using System.Drawing;

namespace QuanLyDiemSinhVien.Services
{
    // ==================== EMAIL SERVICE ====================
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string body);
        Task SendWelcomeEmailAsync(string toEmail, string hoTen, string tenDangNhap, string matKhau);
        Task SendGradeNotificationAsync(string toEmail, string hoTen, string tenMonHoc, double diemTongKet, string xepLoai);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                var emailSettings = _configuration.GetSection("EmailSettings");
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(
                    emailSettings["SenderName"],
                    emailSettings["SenderEmail"]
                ));
                message.To.Add(MailboxAddress.Parse(toEmail));
                message.Subject = subject;

                var builder = new BodyBuilder { HtmlBody = body };
                message.Body = builder.ToMessageBody();

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync(
                    emailSettings["SmtpServer"],
                    int.Parse(emailSettings["SmtpPort"] ?? "587"),
                    SecureSocketOptions.StartTls
                );
                await smtp.AuthenticateAsync(
                    emailSettings["SenderEmail"],
                    emailSettings["Password"]
                );
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Email sending failed: {ex.Message}");
            }
        }

        public async Task SendWelcomeEmailAsync(string toEmail, string hoTen, string tenDangNhap, string matKhau)
        {
            var subject = "Chào mừng đến với Hệ thống Quản lý Điểm";
            var body = $@"
                <h2>Chào mừng {hoTen}!</h2>
                <p>Tài khoản của bạn đã được tạo thành công.</p>
                <p><strong>Thông tin đăng nhập:</strong></p>
                <ul>
                    <li>Tên đăng nhập: <strong>{tenDangNhap}</strong></li>
                    <li>Mật khẩu: <strong>{matKhau}</strong></li>
                </ul>
                <p>Vui lòng đổi mật khẩu sau khi đăng nhập lần đầu.</p>
                <p>Trân trọng,<br/>Phòng Đào tạo</p>
            ";

            await SendEmailAsync(toEmail, subject, body);
        }

        public async Task SendGradeNotificationAsync(string toEmail, string hoTen, string tenMonHoc, double diemTongKet, string xepLoai)
        {
            var subject = $"Thông báo điểm môn {tenMonHoc}";
            var body = $@"
                <h2>Thông báo điểm</h2>
                <p>Xin chào {hoTen},</p>
                <p>Bạn đã có điểm môn <strong>{tenMonHoc}</strong>:</p>
                <ul>
                    <li>Điểm tổng kết: <strong>{diemTongKet:F2}</strong></li>
                    <li>Xếp loại: <strong>{xepLoai}</strong></li>
                </ul>
                <p>Trân trọng,<br/>Phòng Đào tạo</p>
            ";

            await SendEmailAsync(toEmail, subject, body);
        }
    }

    // ==================== EXCEL SERVICE ====================
    public interface IExcelService
    {
        Task<byte[]> ExportDanhSachSinhVienAsync(List<SinhVien> sinhViens);
        Task<byte[]> ExportBangDiemAsync(List<DiemViewModel> diems);
        Task<byte[]> ExportBangDiemCaNhanAsync(string maSV, List<DiemViewModel> diems, SinhVien sinhVien);
    }

    public class ExcelService : IExcelService
    {
        public ExcelService()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public async Task<byte[]> ExportDanhSachSinhVienAsync(List<SinhVien> sinhViens)
        {
            return await Task.Run(() =>
            {
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("DanhSachSinhVien");

                // Header
                worksheet.Cells["A1"].Value = "DANH SÁCH SINH VIÊN";
                worksheet.Cells["A1:H1"].Merge = true;
                worksheet.Cells["A1"].Style.Font.Size = 16;
                worksheet.Cells["A1"].Style.Font.Bold = true;
                worksheet.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                // Column headers
                var headers = new[] { "Mã SV", "Họ tên", "Ngày sinh", "Giới tính", "Lớp", "Khoa", "SĐT", "Email" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[3, i + 1].Value = headers[i];
                    worksheet.Cells[3, i + 1].Style.Font.Bold = true;
                    worksheet.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    worksheet.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                }

                // Data
                int row = 4;
                foreach (var sv in sinhViens)
                {
                    worksheet.Cells[row, 1].Value = sv.MaSV;
                    worksheet.Cells[row, 2].Value = sv.HoTen;
                    worksheet.Cells[row, 3].Value = sv.NgaySinh.ToString("dd/MM/yyyy");
                    worksheet.Cells[row, 4].Value = sv.GioiTinh;
                    worksheet.Cells[row, 5].Value = sv.LopHoc?.TenLop;
                    worksheet.Cells[row, 6].Value = sv.Khoa?.TenKhoa;
                    worksheet.Cells[row, 7].Value = sv.SoDienThoai;
                    worksheet.Cells[row, 8].Value = sv.Email;
                    row++;
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                return package.GetAsByteArray();
            });
        }

        public async Task<byte[]> ExportBangDiemAsync(List<DiemViewModel> diems)
        {
            return await Task.Run(() =>
            {
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("BangDiem");

                // Header
                worksheet.Cells["A1"].Value = "BẢNG ĐIỂM SINH VIÊN";
                worksheet.Cells["A1:J1"].Merge = true;
                worksheet.Cells["A1"].Style.Font.Size = 16;
                worksheet.Cells["A1"].Style.Font.Bold = true;
                worksheet.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                // Column headers
                var headers = new[] { "Mã SV", "Họ tên", "Môn học", "HK", "Năm", "CC", "QK", "Thi", "TK", "Xếp loại" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[3, i + 1].Value = headers[i];
                    worksheet.Cells[3, i + 1].Style.Font.Bold = true;
                    worksheet.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    worksheet.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGreen);
                }

                // Data
                int row = 4;
                foreach (var d in diems)
                {
                    worksheet.Cells[row, 1].Value = d.MaSV;
                    worksheet.Cells[row, 2].Value = d.HoTenSV;
                    worksheet.Cells[row, 3].Value = d.TenMH;
                    worksheet.Cells[row, 4].Value = d.HocKy;
                    worksheet.Cells[row, 5].Value = d.NamHoc;
                    worksheet.Cells[row, 6].Value = d.DiemChuyenCan?.ToString("F1");
                    worksheet.Cells[row, 7].Value = d.DiemQuaKy?.ToString("F1");
                    worksheet.Cells[row, 8].Value = d.DiemThi?.ToString("F1");
                    worksheet.Cells[row, 9].Value = d.DiemTongKet?.ToString("F2");
                    worksheet.Cells[row, 10].Value = d.XepLoai;
                    row++;
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                return package.GetAsByteArray();
            });
        }

        public async Task<byte[]> ExportBangDiemCaNhanAsync(string maSV, List<DiemViewModel> diems, SinhVien sinhVien)
        {
            return await Task.Run(() =>
            {
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("BangDiem");

                // Header
                worksheet.Cells["A1"].Value = $"BẢNG ĐIỂM CÁ NHÂN - {sinhVien.HoTen} ({maSV})";
                worksheet.Cells["A1:H1"].Merge = true;
                worksheet.Cells["A1"].Style.Font.Size = 16;
                worksheet.Cells["A1"].Style.Font.Bold = true;

                var headers = new[] { "Môn học", "HK", "Năm", "CC", "QK", "Thi", "TK", "Xếp loại" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[3, i + 1].Value = headers[i];
                    worksheet.Cells[3, i + 1].Style.Font.Bold = true;
                }

                int row = 4;
                foreach (var d in diems)
                {
                    worksheet.Cells[row, 1].Value = d.TenMH;
                    worksheet.Cells[row, 2].Value = d.HocKy;
                    worksheet.Cells[row, 3].Value = d.NamHoc;
                    worksheet.Cells[row, 4].Value = d.DiemChuyenCan?.ToString("F1");
                    worksheet.Cells[row, 5].Value = d.DiemQuaKy?.ToString("F1");
                    worksheet.Cells[row, 6].Value = d.DiemThi?.ToString("F1");
                    worksheet.Cells[row, 7].Value = d.DiemTongKet?.ToString("F2");
                    worksheet.Cells[row, 8].Value = d.XepLoai;
                    row++;
                }

                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();
                return package.GetAsByteArray();
            });
        }
    }

    // ==================== PDF SERVICE ====================
    public interface IPdfService
    {
        Task<byte[]> ExportBangDiemPdfAsync(string maSV, List<DiemViewModel> diems, SinhVien sinhVien);
    }

    public class PdfService : IPdfService
    {
        public async Task<byte[]> ExportBangDiemPdfAsync(string maSV, List<DiemViewModel> diems, SinhVien sinhVien)
        {
            return await Task.Run(() =>
            {
                using var stream = new MemoryStream();
                var writer = new PdfWriter(stream);
                var pdf = new PdfDocument(writer);
                var document = new Document(pdf);

                // Title
                var title = new Paragraph($"BẢNG ĐIỂM CÁ NHÂN\n{sinhVien.HoTen} - {maSV}")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFontSize(16)
                    .SetBold();
                document.Add(title);

                // Table
                var table = new Table(8);
                table.AddHeaderCell("Môn học");
                table.AddHeaderCell("HK");
                table.AddHeaderCell("Năm");
                table.AddHeaderCell("CC");
                table.AddHeaderCell("QK");
                table.AddHeaderCell("Thi");
                table.AddHeaderCell("TK");
                table.AddHeaderCell("Xếp loại");

                foreach (var d in diems)
                {
                    table.AddCell(d.TenMH);
                    table.AddCell(d.HocKy.ToString());
                    table.AddCell(d.NamHoc.ToString());
                    table.AddCell(d.DiemChuyenCan?.ToString("F1") ?? "");
                    table.AddCell(d.DiemQuaKy?.ToString("F1") ?? "");
                    table.AddCell(d.DiemThi?.ToString("F1") ?? "");
                    table.AddCell(d.DiemTongKet?.ToString("F2") ?? "");
                    table.AddCell(d.XepLoai ?? "");
                }

                document.Add(table);
                document.Close();

                return stream.ToArray();
            });
        }
    }
}