using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Bảng gán màn hình, báo cáo và công tắc cấu hình cho phần bán theo gói (docs/specs/ban-theo-goi/phan-a-khao-sat.md §1-§3).
    /// Gán theo mã (SMENU.ID, SREPORT.ID, SCONFIG.NAME), không theo tên vì khách sửa được tên.
    /// Mã không có trong bảng là Cơ bản, luôn dùng được.
    /// </summary>
    public static class FeatureMap
    {
        private static readonly string[] Kho = { FeaturePart.Kho };
        private static readonly string[] CongNo = { FeaturePart.CongNo };
        private static readonly string[] CongNoNcc = { FeaturePart.CongNo, FeaturePart.Kho }; // nhà cung cấp cần cả hai phần
        private static readonly string[] KhuyenMai = { FeaturePart.KhuyenMai };
        private static readonly string[] TheTraTruoc = { FeaturePart.TheTraTruoc };
        private static readonly string[] TichDiem = { FeaturePart.TichDiem };
        private static readonly string[] NhanSu = { FeaturePart.NhanSu };
        private static readonly string[] Hddt = { FeaturePart.Hddt };
        private static readonly string[] AppFood = { FeaturePart.AppFood };
        private static readonly string[] ManPhu = { FeaturePart.ManPhu };
        private static readonly string[] Tv = { FeaturePart.Tv };

        private static readonly Dictionary<string, string[]> Menus = BuildMenus();
        private static readonly Dictionary<string, string[]> Reports = BuildReports();
        private static readonly Dictionary<string, string[]> Configs = BuildConfigs();
        private static readonly Dictionary<string, string[]> ForcedOff = BuildForcedOff();

        /// <summary>Gói đang dùng có mở được mục menu này không.</summary>
        public static bool AllowsMenu(string menuId)
        {
            return FeatureGate.HasAll(Find(Menus, menuId));
        }

        public static bool AllowsReport(string reportId)
        {
            return FeatureGate.HasAll(Find(Reports, reportId));
        }

        /// <summary>Công tắc cấu hình thuộc phần chưa có thì không hiện ở màn Cấu hình; giá trị trong CSDL giữ nguyên.</summary>
        public static bool ShowsConfig(string configName)
        {
            return FeatureGate.HasAll(Find(Configs, configName));
        }

        private static string[] Find(Dictionary<string, string[]> map, string id)
        {
            string[] parts;
            return !string.IsNullOrEmpty(id) && map.TryGetValue(id.Trim(), out parts) ? parts : null;
        }

        private static void Put(Dictionary<string, string[]> map, string[] parts, params string[] ids)
        {
            foreach (string id in ids)
                map.Add(id, parts);
        }

        private static Dictionary<string, string[]> BuildMenus()
        {
            var m = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            Put(m, Kho,
                "eb49f730-19d4-435e-b852-05b553600e88", // Kết quả kinh doanh
                "aad0140d-3805-490a-9698-6a947b1f8af5", // Danh mục kho
                "f09d2cb1-3d0f-471e-a117-e337d414c923", // Nhà cung cấp
                "65bbedd2-26eb-4688-9e81-c61fc0d205fa", // Nhập kho
                "1a67bd39-fd34-4874-b463-6cc4948f9232", // Xuất khác
                "4c765503-386c-4945-91ec-8eb24dd4ecd0", // Chuyển kho
                "f1f94bd1-ea07-4d82-8ae9-9feca984fbb1", // Kiểm kê
                "e955654d-3996-4a26-87f3-c9ccda60013b", // Tính lại giá vốn
                "d28ee7d5-4fc2-4dbe-97a0-d3af8598547b", // Xuất lại định lượng
                "16e86fc0-3991-4c96-9ebd-bfc1373d2d69", // Tồn kho
                "8443a755-2fa0-4910-8953-99d2888f7e85", // Tồn nhiều kho
                "touch.inventory.all", // nút Tồn kho ở menu cảm ứng
                "64875898-ae90-41af-a6e6-da4e352ead13"); // Tồn kho ban đầu
            Put(m, CongNo,
                "7c32dfd4-cc7e-4b25-a201-4548ecdd82ec", // Công nợ khách hàng
                "b20f8618-ea71-4902-810d-5101abfd53cd"); // Công nợ khách ban đầu
            Put(m, CongNoNcc,
                "216cb90b-1083-455a-879d-7328e64b9aa7", // Công nợ nhà cung cấp
                "3771b8bf-e417-4162-850a-0394867a9bee"); // Công nợ nhà cung cấp ban đầu
            Put(m, KhuyenMai,
                "e1bfaa55-e880-4835-94e4-b98443ded684", // Đợt khuyến mại
                "2685c062-7237-4d41-904b-28bde57c5ecc"); // Voucher
            Put(m, TheTraTruoc,
                "030d1d2c-4a0f-4939-b276-411820e2adde"); // Thẻ trả trước
            Put(m, TichDiem,
                "36b262c5-a08f-40c5-99aa-624d3c2d5f2a"); // Tích điểm
            Put(m, NhanSu,
                "39c7d32b-bc09-486d-b0ca-b5bcc2f18486", // Ca làm việc
                "7d09462c-0afb-44cf-beb0-c9e3f050fe87", // Chấm công
                "fff08f66-901a-4dfd-9581-7a97e7711442", // Tạm ứng lương
                "212d6859-31ee-4154-8be9-6b15cdab71af", // Thưởng phạt
                "504548e0-bc39-4bd1-b4a7-d91bb2e8508b"); // Bảng lương
            Put(m, Hddt,
                "ext.einvoice", // Nhóm hóa đơn điện tử
                "ext.einvoice.list", // Danh sách hóa đơn điện tử
                "ext.einvoice.config"); // Cấu hình kết nối
            Put(m, AppFood,
                "ext.appfood"); // AppFood
            Put(m, Tv,
                "admin.tv"); // TV quảng cáo
            return m;
        }

        private static Dictionary<string, string[]> BuildReports()
        {
            var m = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            Put(m, Kho,
                "791e3b0d-df33-43de-9b7a-44740497af44", // Báo cáo theo hạn dùng
                "bea7422c-faa3-4110-a78e-4ce9f1fb436d", // Báo cáo hàng đã hết hạn
                "04b53620-5e35-43b1-86f8-546f7fa3abff", // Báo cáo hàng tồn kho có hạn dùng
                "2e7fc029-e1ba-4454-b1c9-6e52692d7577", // Báo cáo xuất bán hàng theo ngày
                "718fa999-9ab9-4c27-b4c7-99bd6fc9c537", // Báo cáo xuất bán hàng theo đơn
                "14273915-b4f9-43be-a13e-2ba9d59ff341", // Báo cáo xuất định lượng theo đơn
                "4b5b6d54-12b8-48e0-9275-5e0e917b2b26", // Báo cáo hàng tồn kho
                "cc7ff016-3336-45f2-86bc-1094786cda00", // Báo cáo tổng hợp xuất nhập tồn
                "dc1361e9-853f-4fda-99ca-dde03489c77f", // Báo cáo tổng hợp xuất nhập tồn chi tiết
                "e3689095-2d2e-449a-b303-63cb37dd7944", // Thẻ kho
                "6f05434d-f9c9-4e2f-9c19-d94e3f4a4c66", // Danh sách phiếu nhập kho theo ngày
                "17faf5c4-ed52-4b66-b7c8-824769de095d", // Danh sách phiếu kiểm kê theo ngày
                "d578658d-8083-4285-851b-5b3c5ceac141", // Tổng hợp mặt hàng xuất theo ngày
                "d7c873b9-04df-4be2-977b-854b64678a1d", // Tổng hợp mặt hàng chuyển kho theo nhân viên nhận
                "380d3976-b898-4627-866a-fd52086c42a1", // Danh sách phiếu nhập kho theo nhà cung cấp
                "47018baf-6f53-4abf-b2c0-0c2f1a6d64b7", // Danh sách phiếu nhập kho theo nhân viên nhập
                "cfded01e-1791-408e-bcc4-aa720f918e0b", // Tổng hợp mặt hàng phiếu nhập theo nhà cung cấp
                "8231192b-9765-4593-a476-f821dcf2ad91", // Tổng hợp mặt hàng xuất theo nhân viên xuất
                "e2d3b083-669c-4609-95ce-afeb1f62ab8c", // Danh sách phiếu xuất kho theo nhân viên xuất
                "d60b4698-6429-4347-afb8-78f377b8ddc2", // Tổng hợp xuất khác theo ngày
                "281af06c-66ec-49a3-b14a-3dc0f7eea3c1", // Tổng hợp mặt hàng chuyển kho theo nhân viên chuyển
                "f139fd9c-95d3-4a2b-86aa-61e567661c10", // Tổng hợp mặt hàng chuyển kho theo ngày
                "c633486e-c0d5-46e9-8930-34bdb82093ff", // Danh sách phiếu chuyển kho theo nhân viên xuất
                "ea30a0cb-43c9-4998-a98e-da025d1ca86a", // Tổng hợp mặt hàng phiếu kiểm kê theo ngày
                "e6af21c3-dcb5-46a7-8850-990cb8dfbab9", // Danh sách phiếu chuyển kho theo nhân viên nhập
                "b155c9cc-e4cd-4647-81cf-667adb13db1c", // Tổng hợp mặt hàng phiếu kiểm kê theo nhân viên
                "f10371be-3fe1-486a-a49a-dc2e8530c082", // Danh sách phiếu kiểm kê theo nhân viên
                "658e1891-6add-4612-acb0-9a984f28577c", // Danh sách phiếu chuyển kho theo ngày
                "40f739fa-6f40-493d-9418-0689fef67518", // Tổng hợp mặt hàng phiếu nhập theo nhân viên nhập
                "2ca28b4f-f5c7-4e86-947a-9394ca394983", // Tổng hợp nhập theo ngày
                "9386e7c0-643a-41e2-b2d6-5c2eda78024a", // Tổng hợp nhập theo nhà cung cấp
                "98aa8988-1849-4ed7-8b0e-3b856ce770e2", // Tổng hợp nhập theo nhân viên nhập
                "efcf82c2-18f8-4690-86a3-f8b5e33a63d2", // Tổng hợp xuất khác theo nhân viên xuất
                "31880d2e-5a60-41b9-af75-7e18498141a0", // Danh sách phiếu xuất kho theo ngày
                "e91fe369-8a3c-4adc-8bea-2a9b65d4015b", // Tổng hợp mặt hàng nhập kho theo ngày
                "6e3181cd-95f2-429d-b9dd-59437d99b97c", // Danh sách nhà cung cấp theo nhóm
                "84e983b5-7289-4ad1-bfad-8ed364a59471", // Công thức định lượng
                "24236ec6-e84f-4926-b7e7-925f70095213", // Lãi gộp theo mặt hàng (giá nhập)
                "3063bf7d-f394-4b12-9fe1-fb74624befaa", // Lãi gộp theo mặt hàng (giá vốn)
                "ae8442a0-69af-40c5-b30c-315814067527", // Lãi theo hóa đơn (giá vốn)
                "af533035-d2ef-48c7-9225-298e403f22c2", // Lãi theo hóa đơn (giá nhập)
                "9c30f012-bec1-4d53-b8f9-7abf9d476d7d"); // Kết quả kinh doanh
            Put(m, CongNo,
                "3277f782-3e8c-4fe5-9e1b-190d9a97f50a", // Công nợ khách hàng
                "2fec6d44-956d-4a68-822c-7ab7d12ba7e4", // Tổng hợp công nợ khách hàng
                "46022918-6f6f-489d-aa9d-c026ba4490a5"); // Đối chiếu công nợ khách hàng
            Put(m, CongNoNcc,
                "0fa7c207-ee44-41be-84e1-322092d6793a", // Công nợ nhà cung cấp
                "14b4bc7d-1576-40ea-a471-05cc3afe18ef", // Tổng hợp công nợ nhà cung cấp
                "0d555613-5a3b-43d7-b7a3-4c5e6079dab7"); // Đối chiếu công nợ nhà cung cấp
            Put(m, KhuyenMai,
                "69f7261d-31e3-4399-ab76-7ad00de4643b", // Danh sách đợt khuyến mại
                "07005fb8-6d57-41ed-be32-a360d8dd7416"); // Chi tiết hàng khuyến mại
            Put(m, TheTraTruoc,
                "76a32bd1-8c05-4e1d-8a5b-f378b9fe4483"); // Danh sách thẻ trả trước
            Put(m, NhanSu,
                "aa5ccc8d-3855-4e7b-b11d-60641bbde77a"); // Hoa hồng theo nhân viên kinh doanh
            return m;
        }

        /// <summary>
        /// Công tắc phải coi như tắt khi gói thiếu phần, dù trong CSDL đang bật. CoThanhToanVoucher, SuDungTheTraTruoc không có
        /// ở đây: voucher và thẻ đã phát vẫn cho dùng nốt.
        /// </summary>
        public static bool ForcesConfigOff(string configName)
        {
            string[] parts = Find(ForcedOff, configName);
            return parts != null && !FeatureGate.HasAll(parts);
        }

        private static Dictionary<string, string[]> BuildForcedOff()
        {
            var m = new Dictionary<string, string[]>(StringComparer.Ordinal);
            Put(m, Kho,
                "TuDongTinhGiaVon", "TuDongCapNhatGiaNhapCuaMatHangDinhLuong", "TuDongCapNhatGiaVonCuaMatHangDinhLuong");
            Put(m, CongNo,
                "ChoPhepKhachNo");
            Put(m, KhuyenMai,
                "KichHoatKhuyenMaiTuDong");
            Put(m, ManPhu,
                "CoManHinhPhu", "CoCayHienThiGia");
            Put(m, NhanSu,
                "TinhLuongSuDungMayChamCong");
            Put(m, TichDiem,
                "SuDungDiemTichLuyDeThanhToan", "TuDongNangCapThanhVienKhiDatHanMuc", "HienThiDiemCuaKhachHangTrenHoaDon");
            return m;
        }

        private static Dictionary<string, string[]> BuildConfigs()
        {
            var m = new Dictionary<string, string[]>(StringComparer.Ordinal);
            Put(m, Kho,
                "TuDongTinhGiaVon", "TuDongCapNhatGiaNhapCuaMatHangDinhLuong", "TuDongCapNhatGiaVonCuaMatHangDinhLuong",
                "ThongBaoHangDuoiMuocAnToan", "SuDungNhieuKho", "BatBuocChonNhanVienTrongNhapKho",
                "BatBuocChonNhaCungCapTrongNhapKho", "NhapKhoBangDauDocMaVach", "GiaSuDungKhiChuyenXuatKho",
                "MatHangCoHanSuDung", "ThongBaoHangHetHanDung", "ThongBaoHangSapHetHanDung",
                "ThongBaoTruocNgay");
            Put(m, CongNo,
                "ChoPhepKhachNo");
            Put(m, KhuyenMai,
                "KichHoatKhuyenMaiTuDong", "CoThanhToanVoucher", "LuaChonVoucherTuDanhSach",
                "CanhBaoChuongTrinhKhuyenMai");
            Put(m, TheTraTruoc,
                "SuDungTheTraTruoc");
            Put(m, ManPhu,
                "CoManHinhPhu", "CoCayHienThiGia", "CayHienThiGia1Dong",
                "CongSuDung");
            Put(m, NhanSu,
                "TinhLuongSuDungMayChamCong", "IpMayChamCong");
            Put(m, TichDiem,
                "SuDungDiemTichLuyDeThanhToan", "QuyDoi1DiemSangTien", "DoanhSoTuongUngVoi1Diem",
                "CachTinhDiem", "TuDongNangCapThanhVienKhiDatHanMuc", "HienThiDiemCuaKhachHangTrenHoaDon");
            return m;
        }
    }
}
