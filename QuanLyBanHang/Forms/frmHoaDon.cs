using QuanLyBanHang.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using static QuanLyBanHang.Data.HoaDon;
using ClosedXML.Excel;

namespace QuanLyBanHang.Forms
{
    public partial class frmHoaDon : Form
    {
        public frmHoaDon()
        {
            InitializeComponent();
        }
        QLBHDbContext context = new QLBHDbContext();
        int id;

        private void frmHoaDon_Load(object sender, EventArgs e)
        {
            dataGridView.AutoGenerateColumns = false;

            List<DanhSachHoaDon> hd = new List<DanhSachHoaDon>();
            hd = context.HoaDon.Select(r => new DanhSachHoaDon
            {
                ID = Convert.ToInt32(r.ID),
                NhanVienID = r.NhanVienID,
                HoVaTenNhanVien = r.NhanVien.HoVaTen,
                KhachHangID = r.KhachHangID,
                HoVaTenKhachHang = r.KhachHang.HoVaTen,
                NgayLap = r.NgayLap,
                GhiChuHoaDon = r.GhiChuHoaDon,
                TongTienHoaDon = r.HoaDon_ChiTiet.Sum(r => r.SoLuongBan * r.DonGiaBan),
                XemChiTiet = "Xem chi tiết"
            }).ToList();

            dataGridView.DataSource = hd;
        }

        private void btnLapHoadon_Click(object sender, EventArgs e)
        {
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet())
            {
                chiTiet.FormClosed += (s, args) => { frmHoaDon_Load(sender, e); };
                chiTiet.ShowDialog();
            }
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value.ToString());
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet(id))
            {
                chiTiet.ShowDialog();
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Xác nhận xóa hóa đơn ?", "Xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) ==
DialogResult.Yes)
            {
                id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value.ToString());
                HoaDon hd = context.HoaDon.Find(id);
                if (hd != null)
                {
                    context.HoaDon.Remove(hd);
                }
                context.SaveChanges();

                frmHoaDon_Load(sender, e);
            }
        }

        private void btnNhap_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Nhập dữ liệu từ tập tin Excel";
            openFileDialog.Filter = "Tập tin Excel|*.xls;*.xlsx";
            openFileDialog.Multiselect = false;

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    DataTable tableHoaDon = new DataTable();
                    DataTable tableHoaDonChiTiet = new DataTable();

                    using (XLWorkbook workbook = new XLWorkbook(openFileDialog.FileName))
                    {
                        // 1. ĐỌC SHEET HoaDon
                        IXLWorksheet wsHoaDon = workbook.Worksheet("HoaDon");
                        bool firstRow = true;
                        string readRange = "1:1";
                        foreach (IXLRow row in wsHoaDon.RowsUsed())
                        {
                            if (firstRow)
                            {
                                readRange = string.Format("{0}:{1}", 1, row.LastCellUsed().Address.ColumnNumber);
                                foreach (IXLCell cell in row.Cells(readRange))
                                    tableHoaDon.Columns.Add(cell.Value.ToString().Trim());
                                firstRow = false;
                            }
                            else
                            {
                                tableHoaDon.Rows.Add();
                                int cellIndex = 0;
                                foreach (IXLCell cell in row.Cells(readRange))
                                {
                                    tableHoaDon.Rows[tableHoaDon.Rows.Count - 1][cellIndex] = cell.Value.ToString();
                                    cellIndex++;
                                }
                            }
                        }

                        // 2. ĐỌC SHEET HoaDon_ChiTiet
                        IXLWorksheet wsHDCT = workbook.Worksheet("HoaDon_ChiTiet");
                        firstRow = true; // Reset lại biến firstRow cho sheet mới
                        readRange = "1:1";
                        foreach (IXLRow row in wsHDCT.RowsUsed())
                        {
                            if (firstRow)
                            {
                                readRange = string.Format("{0}:{1}", 1, row.LastCellUsed().Address.ColumnNumber);
                                foreach (IXLCell cell in row.Cells(readRange))
                                    tableHoaDonChiTiet.Columns.Add(cell.Value.ToString().Trim());
                                firstRow = false;
                            }
                            else
                            {
                                tableHoaDonChiTiet.Rows.Add();
                                int cellIndex = 0;
                                foreach (IXLCell cell in row.Cells(readRange))
                                {
                                    tableHoaDonChiTiet.Rows[tableHoaDonChiTiet.Rows.Count - 1][cellIndex] = cell.Value.ToString();
                                    cellIndex++;
                                }
                            }
                        }
                    }

                    // ================= 3. BẮT ĐẦU LƯU VÀ MAPPING ID =================
                    // Tạo từ điển để ghi nhớ: ID cũ trong Excel -> ID mới trong Database
                    Dictionary<int, int> mappingID = new Dictionary<int, int>();

                    if (tableHoaDon.Rows.Count > 0)
                    {
                        foreach (DataRow r in tableHoaDon.Rows)
                        {
                            HoaDon hd = new HoaDon();
                            hd.NhanVienID = Convert.ToInt32(r["NhanVienID"]);
                            hd.KhachHangID = Convert.ToInt32(r["KhachHangID"]);
                            hd.NgayLap = Convert.ToDateTime(r["NgayLap"]);
                            hd.GhiChuHoaDon = r["GhiChuHoaDon"].ToString();

                            context.HoaDon.Add(hd);

                            // LƯU NGAY để SQL Server tự động sinh ra hd.ID mới
                            context.SaveChanges();

                            // Lấy ID cũ từ Excel và lưu vào từ điển cùng ID mới
                            int oldID = Convert.ToInt32(r["ID"]);
                            mappingID.Add(oldID, hd.ID);
                        }
                    }

                    if (tableHoaDonChiTiet.Rows.Count > 0)
                    {
                        foreach (DataRow r in tableHoaDonChiTiet.Rows)
                        {
                            HoaDon_ChiTiet ct = new HoaDon_ChiTiet();

                            int oldHoaDonID = Convert.ToInt32(r["HoaDonID"]);

                            // GÁN ID MỚI: Kiểm tra xem ID cũ này tương ứng với ID mới nào
                            if (mappingID.ContainsKey(oldHoaDonID))
                            {
                                ct.HoaDonID = mappingID[oldHoaDonID];
                            }
                            else
                            {
                                ct.HoaDonID = oldHoaDonID; // Nếu không có thì giữ nguyên (thường hiếm khi xảy ra)
                            }

                            ct.SanPhamID = Convert.ToInt32(r["SanPhamID"]);
                            ct.SoLuongBan = Convert.ToInt32(r["SoLuongBan"]);
                            ct.DonGiaBan = Convert.ToInt32(r["DonGiaBan"]);

                            context.HoaDon_ChiTiet.Add(ct);
                        }

                        // Lưu toàn bộ chi tiết vào Database
                        context.SaveChanges();
                    }

                    MessageBox.Show("Đã nhập thành công dữ liệu.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    frmHoaDon_Load(sender, e);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
        }

        private void btnXuat_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Title = "Xuất dữ liệu ra tập tin Excel";
            saveFileDialog.Filter = "Tập tin Excel|*.xls;*.xlsx";
            saveFileDialog.FileName = "HoaDon_" + DateTime.Now.ToShortDateString().Replace("/", "_") + ".xlsx";

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    DataTable tableHoaDon = new DataTable();
                    tableHoaDon.Columns.AddRange(new DataColumn[] {
                        new DataColumn("ID", typeof(int)),
                        new DataColumn("NhanVienID", typeof(int)),
                        new DataColumn("KhachHangID", typeof(int)),
                        new DataColumn("NgayLap", typeof(DateTime)),
                        new DataColumn("GhiChuHoaDon", typeof(string))
                    });

                    DataTable tableHoaDonChiTiet = new DataTable();
                    tableHoaDonChiTiet.Columns.AddRange(new DataColumn[] {
                        new DataColumn("ID", typeof(int)),
                        new DataColumn("HoaDonID", typeof(int)),
                        new DataColumn("SanPhamID", typeof(int)),
                        new DataColumn("SoLuongBan", typeof(int)),
                        new DataColumn("DonGiaBan", typeof(int))
                    });

                    var hoaDons = context.HoaDon.ToList();
                    if (hoaDons != null)
                    {
                        foreach (var p in hoaDons)
                            tableHoaDon.Rows.Add(p.ID, p.NhanVienID, p.KhachHangID, p.NgayLap, p.GhiChuHoaDon);
                    }

                    var chiTiets = context.HoaDon_ChiTiet.ToList();
                    if (chiTiets != null)
                    {
                        foreach (var p in chiTiets)
                            tableHoaDonChiTiet.Rows.Add(p.ID, p.HoaDonID, p.SanPhamID, p.SoLuongBan, p.DonGiaBan);
                    }

                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var sheet1 = wb.Worksheets.Add(tableHoaDon, "HoaDon");
                        sheet1.Columns().AdjustToContents();

                        var sheet2 = wb.Worksheets.Add(tableHoaDonChiTiet, "HoaDon_ChiTiet");
                        sheet2.Columns().AdjustToContents();

                        wb.SaveAs(saveFileDialog.FileName);

                        MessageBox.Show("Đã xuất dữ liệu ra tập tin Excel thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
        }

        private void dataGridView_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // Kiểm tra xem người dùng có click vào dòng dữ liệu hợp lệ không (bỏ qua nếu click vào dòng tiêu đề)
            if (e.RowIndex >= 0)
            {
                // Lấy ID của hóa đơn tại dòng vừa được click đúp
                int selectedId = Convert.ToInt32(dataGridView.Rows[e.RowIndex].Cells["ID"].Value.ToString());

                // Mở form chi tiết và truyền ID sang (giống như logic của nút Sửa)
                using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet(selectedId))
                {
                    // Nếu có chỉnh sửa gì trong form chi tiết thì khi đóng lại sẽ tải lại danh sách
                    chiTiet.FormClosed += (s, args) => { frmHoaDon_Load(sender, e); };
                    chiTiet.ShowDialog();
                }
            }
        }

        private void btnThoat_Click(object sender, EventArgs e)
        {
            DialogResult traloi = MessageBox.Show("Bạn có muốn thoát không?", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Question);
            if (traloi == DialogResult.OK)
            {
                this.Close();
            }
        }
    }
}
