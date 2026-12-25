using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>Nhóm lựa chọn bắt buộc có thể bị thiếu trên hộp chọn ly.</summary>
    public enum MilkTeaRequiredGroup
    {
        Size = 0,
        Sugar = 1,
        Ice = 2
    }

    /// <summary>
    /// Trạng thái một lần chọn ly dùng chung cho hộp desktop và cảm ứng (không đụng giao diện).
    /// Giá size và topping luôn lấy theo đúng mức giá khu vực như TableService.AddCup;
    /// mọi bước tính tiền và kiểm lựa chọn chỉ đi qua <see cref="MilkTeaCupCalculator"/>.
    /// </summary>
    public sealed partial class MilkTeaCupEditor
    {
        private readonly MilkTeaCatalogSnapshot _catalog;
        private readonly MilkTeaProduct _product;
        private readonly string _areaPriceLevelId;
        private readonly bool _isEditMode;
        private readonly List<MilkTeaOptionGroup> _optionGroups;
        private readonly List<MilkTeaSize> _sizes;
        private readonly List<MilkTeaOption> _sugarOptions;
        private readonly List<MilkTeaOption> _iceOptions;
        private readonly List<MilkTeaTopping> _toppings;
        private readonly Dictionary<string, int> _toppingQty = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<MilkTeaRequiredGroup> _missingRequiredGroups = new List<MilkTeaRequiredGroup>();

        private MilkTeaSize _selectedSize;
        private MilkTeaOption _selectedSugar;
        private MilkTeaOption _selectedIce;
        private bool _missingOldSugar;
        private bool _missingOldIce;
        private decimal _cupCount;
        private string _customerNote = "";
        private MilkTeaCupSummary _summary;
        private decimal _unitPrice;
        private decimal _lineTotal;

        public MilkTeaCupEditor(
            MilkTeaCatalogSnapshot catalog,
            MilkTeaProduct product,
            string preselectedSizeProductId = null,
            MilkTeaCupChoice existingChoice = null,
            string areaPriceLevelId = "1",
            decimal initialCupCount = 1m)
        {
            if (product == null)
                throw new ArgumentNullException("product");

            _catalog = catalog;
            _product = product;
            _areaPriceLevelId = string.IsNullOrEmpty(areaPriceLevelId) ? "1" : areaPriceLevelId;
            _isEditMode = existingChoice != null;

            _optionGroups = ResolveOptionGroups(catalog);
            List<MilkTeaOption> allOptions = ResolveOptions(catalog);
            _sugarOptions = FilterAndSortOptions(allOptions, MilkTeaOptionGroupKind.Sugar);
            _iceOptions = FilterAndSortOptions(allOptions, MilkTeaOptionGroupKind.Ice);
            _sizes = BuildResolvedSizes(product, _areaPriceLevelId);
            _toppings = BuildResolvedToppings(catalog, product, _areaPriceLevelId);

            if (existingChoice != null)
                ApplyExistingChoice(existingChoice);
            else
                ApplyDefaults(preselectedSizeProductId, initialCupCount);

            RefreshEvaluation();
        }

        // ------------------------------------------------------------------ Thuộc tính chỉ đọc

        public MilkTeaProduct Product { get { return _product; } }
        public string AreaPriceLevelId { get { return _areaPriceLevelId; } }
        public bool IsEditMode { get { return _isEditMode; } }
        public IList<MilkTeaSize> Sizes { get { return _sizes; } }
        public IList<MilkTeaOption> SugarOptions { get { return _sugarOptions; } }
        public IList<MilkTeaOption> IceOptions { get { return _iceOptions; } }
        public IList<MilkTeaTopping> Toppings { get { return _toppings; } }
        public bool UsesSugar { get { return _product.UsesSugar && _sugarOptions.Count > 0; } }
        public bool UsesIce { get { return _product.UsesIce && _iceOptions.Count > 0; } }
        public MilkTeaSize SelectedSize { get { return _selectedSize; } }
        public MilkTeaOption SelectedSugar { get { return _selectedSugar; } }
        public MilkTeaOption SelectedIce { get { return _selectedIce; } }
        public decimal CupCount { get { return _cupCount; } }
        public decimal UnitPrice { get { return _unitPrice; } }
        public decimal LineTotal { get { return _lineTotal; } }
        public MilkTeaCupSummary Summary { get { return _summary; } }
        public bool CanSubmit { get { return _summary != null && _summary.IsValid; } }
        public string ValidationError { get { return _summary != null ? _summary.ErrorMessage : null; } }
        public IList<MilkTeaRequiredGroup> MissingRequiredGroups { get { return _missingRequiredGroups; } }

        public bool IsMissingRequired(MilkTeaRequiredGroup group)
        {
            return _missingRequiredGroups.Contains(group);
        }

        public string CustomerNote
        {
            get { return _customerNote; }
            set
            {
                string next = value ?? "";
                if (string.Equals(_customerNote, next, StringComparison.Ordinal))
                    return;
                _customerNote = next;
                RefreshEvaluation();
            }
        }

        public int GetToppingQuantity(string toppingProductId)
        {
            if (string.IsNullOrEmpty(toppingProductId))
                return 0;
            int qty;
            return _toppingQty.TryGetValue(toppingProductId, out qty) ? qty : 0;
        }

        public int GetToppingMax(string toppingProductId)
        {
            MilkTeaTopping top = FindTopping(toppingProductId);
            if (top == null)
                return 0;
            return top.MaxPerCup > 0 ? top.MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup;
        }

        public bool CanIncreaseTopping(string toppingProductId)
        {
            MilkTeaTopping top = FindTopping(toppingProductId);
            if (top == null || !top.IsAvailable || top.IsOutOfStock || IsToppingRemovedFromProduct(top.ProductId))
                return false;
            return GetToppingQuantity(toppingProductId) < GetToppingMax(toppingProductId);
        }

        public bool CanDecreaseTopping(string toppingProductId)
        {
            return GetToppingQuantity(toppingProductId) > 0;
        }

        // ------------------------------------------------------------------ Thao tác chọn

        public bool SelectSize(string sizeProductId)
        {
            if (string.IsNullOrEmpty(sizeProductId))
            {
                _selectedSize = null;
                RefreshEvaluation();
                return true;
            }
            MilkTeaSize sz = FindSize(sizeProductId);
            if (sz == null || !sz.IsAvailable || sz.IsOutOfStock)
                return false;
            _selectedSize = sz;
            RefreshEvaluation();
            return true;
        }

        public bool SelectSugar(string optionId)
        {
            if (!UsesSugar)
                return false;
            if (string.IsNullOrEmpty(optionId))
            {
                _selectedSugar = null;
                RefreshEvaluation();
                return true;
            }
            MilkTeaOption opt = FindOption(_sugarOptions, optionId);
            if (opt == null)
                return false;
            _selectedSugar = opt;
            _missingOldSugar = false;
            RefreshEvaluation();
            return true;
        }

        public bool SelectIce(string optionId)
        {
            if (!UsesIce)
                return false;
            if (string.IsNullOrEmpty(optionId))
            {
                _selectedIce = null;
                RefreshEvaluation();
                return true;
            }
            MilkTeaOption opt = FindOption(_iceOptions, optionId);
            if (opt == null)
                return false;
            _selectedIce = opt;
            _missingOldIce = false;
            RefreshEvaluation();
            return true;
        }

        public bool IncrementTopping(string toppingProductId)
        {
            return SetToppingQuantity(toppingProductId, GetToppingQuantity(toppingProductId) + 1);
        }

        public bool DecrementTopping(string toppingProductId)
        {
            int cur = GetToppingQuantity(toppingProductId);
            if (cur <= 0)
                return false;
            return SetToppingQuantity(toppingProductId, cur - 1);
        }

        public bool SetToppingQuantity(string toppingProductId, int quantity)
        {
            MilkTeaTopping top = FindTopping(toppingProductId);
            if (top == null)
                return false;
            if (quantity < 0)
                return false;
            if (quantity == 0)
            {
                _toppingQty.Remove(top.ProductId);
                RefreshEvaluation();
                return true;
            }

            int current = GetToppingQuantity(top.ProductId);
            if (quantity < current)
            {
                // Cho phép giảm mọi topping đang có trên ly sửa (kể cả hết/ngừng bán/đã gỡ khỏi món/vượt tối đa).
                _toppingQty[top.ProductId] = quantity;
                RefreshEvaluation();
                return true;
            }

            if (!top.IsAvailable || top.IsOutOfStock || IsToppingRemovedFromProduct(top.ProductId))
                return false;
            int max = top.MaxPerCup > 0 ? top.MaxPerCup : MilkTeaConstants.DefaultMaxToppingPerCup;
            if (quantity > max)
                return false;

            _toppingQty[top.ProductId] = quantity;
            RefreshEvaluation();
            return true;
        }

        public bool SetCupCount(decimal count)
        {
            if (count <= 0m || count > 99999m)
                return false;
            _cupCount = count;
            RefreshEvaluation();
            return true;
        }

        public bool IncrementCupCount()
        {
            decimal next = _cupCount + 1m;
            if (next > 99999m)
                return false;
            _cupCount = next;
            RefreshEvaluation();
            return true;
        }

        public bool DecrementCupCount()
        {
            decimal next = _cupCount > 1m ? _cupCount - 1m : 1m;
            if (next < 1m)
                next = 1m;
            if (next == _cupCount)
                return false;
            _cupCount = next;
            RefreshEvaluation();
            return true;
        }

        /// <summary>Dựng bản chụp lựa chọn hiện tại để truyền sang TableService.AddCup hoặc EditCup.</summary>
        public MilkTeaCupChoice BuildChoice()
        {
            var toppings = new List<MilkTeaToppingChoice>();
            for (int i = 0; i < _toppings.Count; i++)
            {
                MilkTeaTopping top = _toppings[i];
                int qty = GetToppingQuantity(top.ProductId);
                if (qty > 0)
                    toppings.Add(new MilkTeaToppingChoice { Topping = top, Quantity = qty });
            }
            return new MilkTeaCupChoice
            {
                Product = _product,
                Size = _selectedSize,
                SugarOption = UsesSugar ? _selectedSugar : null,
                IceOption = UsesIce ? _selectedIce : null,
                Toppings = toppings,
                CustomerNote = _customerNote ?? "",
                CupCount = _cupCount
            };
        }

        // ------------------------------------------------------------------ Nội bộ

        private void ApplyDefaults(string preselectedSizeProductId, decimal initialCupCount)
        {
            _cupCount = initialCupCount > 0m ? initialCupCount : 1m;
            _customerNote = "";

            if (!string.IsNullOrEmpty(preselectedSizeProductId))
            {
                MilkTeaSize pre = FindSize(preselectedSizeProductId);
                if (pre != null && pre.IsAvailable && !pre.IsOutOfStock)
                    _selectedSize = pre;
            }
            if (_selectedSize == null)
            {
                MilkTeaSize def = _sizes.Find(s => s.IsDefault && s.IsAvailable && !s.IsOutOfStock);
                _selectedSize = def ?? _sizes.Find(s => s.IsAvailable && !s.IsOutOfStock);
            }

            if (UsesSugar)
                _selectedSugar = _sugarOptions.Find(o => o.IsDefault);
            if (UsesIce)
                _selectedIce = _iceOptions.Find(o => o.IsDefault);
        }

        private void ApplyExistingChoice(MilkTeaCupChoice existing)
        {
            _cupCount = existing.CupCount > 0m ? existing.CupCount : 1m;
            _customerNote = existing.CustomerNote ?? "";

            if (existing.Size != null && !string.IsNullOrEmpty(existing.Size.ProductId))
            {
                MilkTeaSize sz = FindSize(existing.Size.ProductId);
                if (sz == null)
                {
                    sz = CreateLegacyDisplaySize(existing.Size);
                    _sizes.Add(sz);
                }
                _selectedSize = sz;
            }

            if (UsesSugar && existing.SugarOption != null)
            {
                _selectedSugar = MatchExistingOption(_sugarOptions, existing.SugarOption);
                _missingOldSugar = _selectedSugar == null;
            }
            if (UsesIce && existing.IceOption != null)
            {
                _selectedIce = MatchExistingOption(_iceOptions, existing.IceOption);
                _missingOldIce = _selectedIce == null;
            }

            if (existing.Toppings != null)
            {
                for (int i = 0; i < existing.Toppings.Count; i++)
                {
                    MilkTeaToppingChoice tc = existing.Toppings[i];
                    if (tc == null || tc.Topping == null || tc.Quantity <= 0 || string.IsNullOrWhiteSpace(tc.Topping.ProductId))
                        continue;
                    string tid = tc.Topping.ProductId.Trim();
                    MilkTeaTopping top = FindTopping(tid);
                    if (top == null)
                    {
                        top = CreateLegacyDisplayTopping(tc.Topping);
                        _toppings.Add(top);
                    }
                    int prev;
                    _toppingQty.TryGetValue(top.ProductId, out prev);
                    _toppingQty[top.ProductId] = prev + tc.Quantity;
                }
            }
        }

        private void RefreshEvaluation()
        {
            MilkTeaCupChoice choice = BuildChoice();
            _unitPrice = MilkTeaCupCalculator.CalculateUnitPrice(choice);
            _lineTotal = MilkTeaCupCalculator.CalculateLineTotal(choice);
            _summary = MilkTeaCupCalculator.Evaluate(choice, _optionGroups);
            ApplyMissingOldOptionBlock();
            RebuildMissingRequiredGroups(choice);
        }

        private void ApplyMissingOldOptionBlock()
        {
            if (_summary == null || !_summary.IsValid)
                return;
            if (UsesSugar && _selectedSugar == null && _missingOldSugar)
            {
                _summary.ErrorMessage = "Mức đường cũ không còn trong danh mục, hãy chọn lại.";
                _summary.MissingGroup = MilkTeaOptionGroupKind.Sugar;
            }
            else if (UsesIce && _selectedIce == null && _missingOldIce)
            {
                _summary.ErrorMessage = "Mức đá cũ không còn trong danh mục, hãy chọn lại.";
                _summary.MissingGroup = MilkTeaOptionGroupKind.Ice;
            }
        }

        private void RebuildMissingRequiredGroups(MilkTeaCupChoice choice)
        {
            _missingRequiredGroups.Clear();

            MilkTeaCupValidationResult direct = MilkTeaCupCalculator.Validate(choice, _optionGroups);
            if (direct.MissingSize || (_selectedSize != null && (!_selectedSize.IsAvailable || _selectedSize.IsOutOfStock)))
                _missingRequiredGroups.Add(MilkTeaRequiredGroup.Size);

            var probeSize = (_selectedSize != null && _selectedSize.IsAvailable && !_selectedSize.IsOutOfStock)
                ? _selectedSize
                : new MilkTeaSize
                {
                    ProductId = "PROBE-SIZE",
                    SizeName = "M",
                    IsAvailable = true,
                    IsOutOfStock = false
                };

            if (UsesSugar && _selectedSugar == null)
            {
                if (_missingOldSugar)
                {
                    _missingRequiredGroups.Add(MilkTeaRequiredGroup.Sugar);
                }
                else
                {
                    var probeChoice = new MilkTeaCupChoice
                    {
                        Product = _product,
                        Size = probeSize,
                        SugarOption = null,
                        IceOption = _selectedIce ?? (_iceOptions.Count > 0 ? _iceOptions[0] : null),
                        CupCount = _cupCount > 0m ? _cupCount : 1m
                    };
                    MilkTeaCupValidationResult res = MilkTeaCupCalculator.Validate(probeChoice, _optionGroups);
                    if (res.MissingGroup == MilkTeaOptionGroupKind.Sugar)
                        _missingRequiredGroups.Add(MilkTeaRequiredGroup.Sugar);
                }
            }

            if (UsesIce && _selectedIce == null)
            {
                if (_missingOldIce)
                {
                    _missingRequiredGroups.Add(MilkTeaRequiredGroup.Ice);
                }
                else
                {
                    var probeChoice = new MilkTeaCupChoice
                    {
                        Product = _product,
                        Size = probeSize,
                        SugarOption = _selectedSugar ?? (_sugarOptions.Count > 0 ? _sugarOptions[0] : null),
                        IceOption = null,
                        CupCount = _cupCount > 0m ? _cupCount : 1m
                    };
                    MilkTeaCupValidationResult res = MilkTeaCupCalculator.Validate(probeChoice, _optionGroups);
                    if (res.MissingGroup == MilkTeaOptionGroupKind.Ice)
                        _missingRequiredGroups.Add(MilkTeaRequiredGroup.Ice);
                }
            }
        }

        private MilkTeaSize FindSize(string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return null;
            for (int i = 0; i < _sizes.Count; i++)
            {
                if (string.Equals(_sizes[i].ProductId, productId, StringComparison.Ordinal))
                    return _sizes[i];
            }
            return null;
        }

        private MilkTeaTopping FindTopping(string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return null;
            for (int i = 0; i < _toppings.Count; i++)
            {
                if (string.Equals(_toppings[i].ProductId, productId, StringComparison.Ordinal))
                    return _toppings[i];
            }
            return null;
        }
    }
}
