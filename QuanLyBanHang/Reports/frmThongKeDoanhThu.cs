using QuanLyBanHang.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Reporting.WinForms;
using QuanLyBanHang.Data;

namespace QuanLyBanHang.Reports
{
    public partial class frmThongKeDoanhThu : Form
    {
        QLBHDbContext context = new QLBHDbContext();
        QLBHDataSet.DanhSachDoanhThuDataTable danhSachDoanhThuDataTable = new QLBHDataSet.DanhSachDoanhThuDataTable();
        public frmThongKeDoanhThu()
        {
            InitializeComponent();
        }

        private void frmThongKeDoanhThu_Load(object sender, EventArgs e)
        {
            var data = context.HoaDon.Select(h => new
            {
                MaHoaDon = h.ID,
                NgayLap = h.NgayLap,
                TenKhachHang = h.KhachHang.HoVaTen,
                TenNhanVien = h.NhanVien.HoVaTen,
                TongTien = h.HoaDon_ChiTiet.Sum(ct => (double?)ct.SanPham.SoLuong * ct.SanPham.DonGia) ?? 0
            }).ToList();

            danhSachDoanhThuDataTable.Clear();
            foreach (var item in data)
            {
                danhSachDoanhThuDataTable.AddDanhSachDoanhThuRow(
                    item.MaHoaDon,
                    item.NgayLap,
                    item.TenKhachHang,
                    item.TenNhanVien,
                    Convert.ToDouble(item.TongTien)
                );
            }

            ReportDataSource rds = new ReportDataSource("DanhSachDoanhThu",(DataTable) danhSachDoanhThuDataTable);
            reportViewer.LocalReport.DataSources.Clear();
            reportViewer.LocalReport.DataSources.Add(rds);
            reportViewer.LocalReport.ReportPath = @"Reports\rptThongKeDoanhThu.rdlc";
            reportViewer.RefreshReport();
        }
    }
}
