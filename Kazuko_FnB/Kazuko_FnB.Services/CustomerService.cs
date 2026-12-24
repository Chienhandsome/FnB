using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Dịch vụ dùng chung cho form thêm/sửa khách hàng giữa desktop (<c>CustomerEditDialog</c>)
    /// và POS cảm ứng (<c>TouchCustomerEditDialog</c>): sinh mã tự động, tỉnh mặc định, tra cứu danh mục,
    /// kiểm tra điểm ban đầu, cấu hình ẩn/hiện theo SCONFIG, lưu qua <see cref="CustomerRepository"/> và ghi lưu vết.
    /// </summary>
    public sealed class CustomerService
    {
        private const string CustomerGroupTableName = "DNHOMKHACHHANG";

        private readonly UserSession _session;
        private readonly string _databasePath;
        private readonly CustomerRepository _repo;
        private readonly FormRepository _formRepo;

        public CustomerService(UserSession session)
        {
            _session = session ?? AppSession.Current;
            _databasePath = _session != null ? _session.DatabasePath : AppSession.DatabasePath;
            _repo = new CustomerRepository(_databasePath);
            _formRepo = new FormRepository(_databasePath);
        }

        public UserSession Session { get { return _session; } }
        public string DatabasePath { get { return _databasePath; } }

        public bool CanAdd()
        {
            return CustomerRules.Can(_session, RoleModes.Add);
        }

        public bool CanEdit()
        {
            return CustomerRules.Can(_session, RoleModes.Edit);
        }

        public bool CanEditPriceType(bool readOnly)
        {
            return !readOnly && SystemConfig.SuDungGiaTheoKhach;
        }

        public bool CanEditPrepaidCard(bool readOnly)
        {
            return !readOnly && SystemConfig.SuDungTheTraTruoc;
        }

        public CustomerRow PrepareNewCustomer(string presetGroupId)
        {
            CustomerRow row = CustomerRow.NewDefault();
            row.Code = _repo.NextCode();
            row.GroupId = string.IsNullOrEmpty(presetGroupId) ? null : presetGroupId;
            row.ProvinceId = DefaultProvinceId();
            return row;
        }

        public CustomerRow LoadCustomer(string customerId)
        {
            return _repo.LoadCustomer(customerId);
        }

        public List<LookupItem> LoadGroups()
        {
            return SafeLoad(() => _formRepo.LoadAll(CustomerGroupTableName));
        }

        public List<LookupItem> LoadEmployees()
        {
            return SafeLoad(() => _formRepo.LoadAll(EmployeeText.TableName));
        }

        public List<LookupItem> LoadProvinces(string keepProvinceId)
        {
            return SafeLoad(() => new ProvinceRepository(_databasePath).LoadLookup(keepProvinceId));
        }

        public List<LookupItem> LoadPrepaidCards()
        {
            return SafeLoad(() => _formRepo.LoadAll(PrepaidCardText.TableName));
        }

        public string DefaultProvinceId()
        {
            try
            {
                return new ProvinceRepository(_databasePath).LoadDefaultId();
            }
            catch (DataAccessException)
            {
                return null;
            }
        }

        /// <summary>
        /// Kiểm tra điểm ban đầu, áp quy tắc cấu hình giá bán/thẻ trả trước và lưu khách hàng
        /// trong một transaction kèm ghi lưu vết (cùng một đường cho desktop và POS cảm ứng).
        /// </summary>
        public CustomerSaveResult SaveCustomer(
            CustomerRow row,
            decimal rawInitialPoints,
            bool isNew,
            bool allowPriceType,
            bool allowPrepaidCard)
        {
            if (row == null)
                return new CustomerSaveResult { ErrorMessage = "Không có dữ liệu khách hàng." };

            if (!CustomerRules.IsValidInitialPoints(rawInitialPoints))
                return new CustomerSaveResult { ErrorMessage = CustomerText.PointsInvalid };

            row.InitialPoints = (int)rawInitialPoints;
            if (!allowPriceType && isNew)
                row.PriceType = 0;
            if (!allowPrepaidCard && isNew)
                row.PrepaidCardId = null;

            string actorId = (_session != null && !string.IsNullOrEmpty(_session.UserId))
                ? _session.UserId
                : (AppSession.UserId ?? "admin");
            var opts = new CustomerSaveOptions { AllowDuplicateName = SystemConfig.ChoPhepTrungTenKhachHang };

            try
            {
                return _repo.SaveCustomer(
                    row,
                    actorId,
                    opts,
                    id => AuditText.CustomerSavedEntries(_databasePath, _session, isNew, id, row.Name, row.Code));
            }
            catch (DataAccessException ex)
            {
                return new CustomerSaveResult { ErrorMessage = "Không ghi được dữ liệu: " + UserError.Text(ex) };
            }
        }

        private static List<LookupItem> SafeLoad(Func<List<LookupItem>> loader)
        {
            try
            {
                return loader() ?? new List<LookupItem>();
            }
            catch (DataAccessException)
            {
                return new List<LookupItem>();
            }
        }
    }
}
