using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Services.CustomerDisplay
{
    /// <summary>3 trạng thái hiển thị của màn hình phụ cho khách (docs/specs/man-hinh-phu/nghiep-vu.md §2).</summary>
    public enum CustomerDisplayMode
    {
        Idle = 0,
        Bill = 1,
        ThankYou = 2
    }

    /// <summary>Thông tin quán hiển thị trên màn hình phụ (đọc từ SCONFIG: CompanyName/Address/Phone + LogoManHinhPhu).</summary>
    public sealed class CustomerDisplayStoreInfo
    {
        public string Name { get; set; }
        public string Address { get; set; }
        public string Phone { get; set; }
        public bool HasLogo { get; set; }
        public long LogoVersion { get; set; }

        public CustomerDisplayStoreInfo Clone()
        {
            return new CustomerDisplayStoreInfo
            {
                Name = Name ?? "",
                Address = Address ?? "",
                Phone = Phone ?? "",
                HasLogo = HasLogo,
                LogoVersion = LogoVersion
            };
        }
    }

    /// <summary>Cài đặt nội dung hiển thị hiện hành trên màn hình phụ.</summary>
    public sealed class CustomerDisplayContentOptions
    {
        public string Greeting { get; set; }
        public string ThankYouMessage { get; set; }
        public int ThankYouSeconds { get; set; }
        public bool ShowStoreName { get; set; }
        public bool ShowAddress { get; set; }
        public bool ShowPhone { get; set; }
        public bool ShowLogo { get; set; }
        public bool IdlePlaylistEnabled { get; set; }
        public string IdlePlaylistId { get; set; }

        public static CustomerDisplayContentOptions FromSettings(CustomerDisplaySettings s)
        {
            CustomerDisplaySettings src = (s ?? CustomerDisplaySettings.CreateDefault()).Clone();
            return new CustomerDisplayContentOptions
            {
                Greeting = src.Greeting,
                ThankYouMessage = src.ThankYouMessage,
                ThankYouSeconds = src.ThankYouSeconds,
                ShowStoreName = src.ShowStoreName,
                ShowAddress = src.ShowAddress,
                ShowPhone = src.ShowPhone,
                ShowLogo = src.ShowLogo,
                IdlePlaylistEnabled = src.IdlePlaylistEnabled,
                IdlePlaylistId = src.IdlePlaylistId ?? ""
            };
        }

        public CustomerDisplayContentOptions Clone()
        {
            return new CustomerDisplayContentOptions
            {
                Greeting = Greeting ?? "",
                ThankYouMessage = ThankYouMessage ?? "",
                ThankYouSeconds = ThankYouSeconds,
                ShowStoreName = ShowStoreName,
                ShowAddress = ShowAddress,
                ShowPhone = ShowPhone,
                ShowLogo = ShowLogo,
                IdlePlaylistEnabled = IdlePlaylistEnabled,
                IdlePlaylistId = IdlePlaylistId ?? ""
            };
        }
    }

    /// <summary>Bảng màu hiện tại của app gửi cho trang web màn hình phụ tô đồng bộ.</summary>
    public sealed class CustomerDisplayThemeColors
    {
        public string Background { get; set; }
        public string Surface { get; set; }
        public string Text { get; set; }
        public string TextMuted { get; set; }
        public string Primary { get; set; }
        public string OnPrimary { get; set; }
        public string Accent { get; set; }
        public string Border { get; set; }
        public string Success { get; set; }
        public string Danger { get; set; }

        public static CustomerDisplayThemeColors CreateFallback()
        {
            return new CustomerDisplayThemeColors
            {
                Background = "#FFF3EB",
                Surface = "#FEFCFB",
                Text = "#2E1F14",
                TextMuted = "#766356",
                Primary = "#BD5205",
                OnPrimary = "#FFFFFF",
                Accent = "#B4962D",
                Border = "#FBD3B6",
                Success = "#16742C",
                Danger = "#B02016"
            };
        }

        public CustomerDisplayThemeColors Clone()
        {
            return new CustomerDisplayThemeColors
            {
                Background = Background ?? "#FFF3EB",
                Surface = Surface ?? "#FEFCFB",
                Text = Text ?? "#2E1F14",
                TextMuted = TextMuted ?? "#766356",
                Primary = Primary ?? "#BD5205",
                OnPrimary = OnPrimary ?? "#FFFFFF",
                Accent = Accent ?? "#B4962D",
                Border = Border ?? "#FBD3B6",
                Success = Success ?? "#16742C",
                Danger = Danger ?? "#B02016"
            };
        }
    }

    /// <summary>Một dòng trong danh sách món (hoặc dòng tiêu đề bàn khi thanh toán chung).</summary>
    public sealed class CustomerDisplayLineItem
    {
        public bool IsSectionHeader { get; set; }
        public string Name { get; set; }
        public string Note { get; set; }
        public decimal Quantity { get; set; }
        public string QuantityText { get; set; }
        public decimal UnitPrice { get; set; }
        public string UnitPriceText { get; set; }
        public decimal Amount { get; set; }
        public string AmountText { get; set; }
        public bool IsComboChild { get; set; }
        public bool IsPromoGift { get; set; }

        public CustomerDisplayLineItem Clone()
        {
            return new CustomerDisplayLineItem
            {
                IsSectionHeader = IsSectionHeader,
                Name = Name ?? "",
                Note = Note ?? "",
                Quantity = Quantity,
                QuantityText = QuantityText ?? "",
                UnitPrice = UnitPrice,
                UnitPriceText = UnitPriceText ?? "",
                Amount = Amount,
                AmountText = AmountText ?? "",
                IsComboChild = IsComboChild,
                IsPromoGift = IsPromoGift
            };
        }
    }

    /// <summary>Thông tin VietQR đang hiện trong lúc thanh toán chuyển khoản (§5).</summary>
    public sealed class CustomerDisplayVietQr
    {
        public string Payload { get; set; }
        public string Bin { get; set; }
        public string BankName { get; set; }
        public string AccountNo { get; set; }
        public long AmountVnd { get; set; }
        public string AmountText { get; set; }
        public string Content { get; set; }
        public string QrKey { get; set; }

        public bool SameAs(CustomerDisplayVietQr other)
        {
            if (other == null)
                return false;
            return string.Equals(Payload ?? "", other.Payload ?? "", StringComparison.Ordinal)
                && string.Equals(BankName ?? "", other.BankName ?? "", StringComparison.Ordinal)
                && string.Equals(AccountNo ?? "", other.AccountNo ?? "", StringComparison.Ordinal)
                && AmountVnd == other.AmountVnd;
        }

        public CustomerDisplayVietQr Clone()
        {
            return new CustomerDisplayVietQr
            {
                Payload = Payload ?? "",
                Bin = Bin ?? "",
                BankName = BankName ?? "",
                AccountNo = AccountNo ?? "",
                AmountVnd = AmountVnd,
                AmountText = AmountText ?? "",
                Content = Content ?? "",
                QrKey = QrKey ?? ""
            };
        }
    }

    /// <summary>Bản chụp dữ liệu bill đẩy lên màn hình phụ khi bấm Thanh toán (không tính lại tiền).</summary>
    public sealed class CustomerDisplayBillSnapshot
    {
        public string TableTitle { get; set; }
        public string BillCode { get; set; }
        public bool IsGroupPayment { get; set; }
        public List<CustomerDisplayLineItem> Lines { get; set; }

        public decimal TienHang { get; set; }
        public string TienHangText { get; set; }
        public decimal TileGiamGia { get; set; }
        public decimal TienGiamGia { get; set; }
        public string TienGiamGiaText { get; set; }
        public decimal PhiDichVu { get; set; }
        public string PhiDichVuText { get; set; }
        public decimal TienThue { get; set; }
        public string TienThueText { get; set; }
        public decimal DatCoc { get; set; }
        public string DatCocText { get; set; }
        public decimal NoCu { get; set; }
        public string NoCuText { get; set; }
        public decimal TongCong { get; set; }
        public string TongCongText { get; set; }

        public CustomerDisplayVietQr VietQr { get; set; }

        public CustomerDisplayBillSnapshot()
        {
            Lines = new List<CustomerDisplayLineItem>();
        }

        public CustomerDisplayBillSnapshot Clone()
        {
            var copy = new CustomerDisplayBillSnapshot
            {
                TableTitle = TableTitle ?? "",
                BillCode = BillCode ?? "",
                IsGroupPayment = IsGroupPayment,
                Lines = new List<CustomerDisplayLineItem>(Lines != null ? Lines.Count : 0),
                TienHang = TienHang,
                TienHangText = TienHangText ?? "0",
                TileGiamGia = TileGiamGia,
                TienGiamGia = TienGiamGia,
                TienGiamGiaText = TienGiamGiaText ?? "0",
                PhiDichVu = PhiDichVu,
                PhiDichVuText = PhiDichVuText ?? "0",
                TienThue = TienThue,
                TienThueText = TienThueText ?? "0",
                DatCoc = DatCoc,
                DatCocText = DatCocText ?? "0",
                NoCu = NoCu,
                NoCuText = NoCuText ?? "0",
                TongCong = TongCong,
                TongCongText = TongCongText ?? "0",
                VietQr = VietQr != null ? VietQr.Clone() : null
            };
            if (Lines != null)
            {
                for (int i = 0; i < Lines.Count; i++)
                {
                    if (Lines[i] != null)
                        copy.Lines.Add(Lines[i].Clone());
                }
            }
            return copy;
        }
    }

    /// <summary>Trạng thái đầy đủ hiện hành của màn hình phụ (phiên bản tăng dần sau mỗi thay đổi).</summary>
    public sealed class CustomerDisplayState
    {
        public long Version { get; set; }
        public CustomerDisplayMode Mode { get; set; }
        public DateTime UpdatedAt { get; set; }
        public CustomerDisplayStoreInfo Store { get; set; }
        public CustomerDisplayContentOptions Content { get; set; }
        public CustomerDisplayThemeColors Theme { get; set; }
        public CustomerDisplayBillSnapshot Bill { get; set; }
        public decimal PaidAmount { get; set; }
        public string PaidAmountText { get; set; }

        public CustomerDisplayState Clone()
        {
            return new CustomerDisplayState
            {
                Version = Version,
                Mode = Mode,
                UpdatedAt = UpdatedAt,
                Store = Store != null ? Store.Clone() : new CustomerDisplayStoreInfo(),
                Content = Content != null ? Content.Clone() : CustomerDisplayContentOptions.FromSettings(null),
                Theme = Theme != null ? Theme.Clone() : CustomerDisplayThemeColors.CreateFallback(),
                Bill = Bill != null ? Bill.Clone() : null,
                PaidAmount = PaidAmount,
                PaidAmountText = PaidAmountText ?? "0"
            };
        }
    }
}
