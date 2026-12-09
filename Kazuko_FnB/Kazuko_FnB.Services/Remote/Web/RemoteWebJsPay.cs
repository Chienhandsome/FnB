namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// Màn hình Thanh toán trên web app Order từ xa đợt 3 (ES2017, Safari iOS 13+):
    /// kiểm món chưa gửi bếp, gọi /api/pay/prepare, nhập tiền mặt (nút nhanh Đủ tiền và mệnh giá làm tròn lên),
    /// chuyển khoản + chọn tài khoản nhận (nhớ localStorage), hiển thị ảnh VietQR từ /api/pay/vietqr.png,
    /// chọn nhân viên khi bắt buộc, chọn in hóa đơn, gửi POST /api/pay/execute qua postWrite (X-Req-Id).
    /// </summary>
    internal static class RemoteWebJsPay
    {
        public const string Script = @"
(function () {
  'use strict';

  var STORAGE_PAY_ACCOUNT = 'kazuko_remote_pay_account';

  function core() { return window.__kazukoCore; }
  function ui() { return window.__kazukoOrderUi; }
  function act() { return window.__kazukoOrderActions; }
  function ctx() { return window.__kazukoOrderCtx; }
  function el(id) { return document.getElementById(id); }

  var pay = {
    active: false,
    loading: false,
    data: null,
    cash: 0,
    transfer: 0,
    accountId: '',
    employeeId: '',
    print: false,
    qrTimer: null,
    lastQrUrl: ''
  };

  function parseVndInput(raw) {
    if (raw === null || raw === undefined) return 0;
    var digits = String(raw).replace(/[^\d]/g, '');
    if (!digits) return 0;
    var n = parseInt(digits, 10);
    return (isNaN(n) || n < 0) ? 0 : n;
  }

  function formatInputMoney(n) {
    return n > 0 ? core().formatMoney(n) : '';
  }

  function hasParentLines(bill) {
    if (!bill || !bill.lines) return false;
    for (var i = 0; i < bill.lines.length; i++) {
      if (!bill.lines[i].isComboChild) return true;
    }
    return false;
  }

  function resetPayState() {
    pay.active = false; pay.loading = false; pay.data = null;
    pay.cash = 0; pay.transfer = 0; pay.accountId = ''; pay.employeeId = ''; pay.print = false; pay.lastQrUrl = '';
    if (pay.qrTimer) { window.clearTimeout(pay.qrTimer); pay.qrTimer = null; }
    var img = el('pay-qr-img');
    if (img) img.removeAttribute('src');
  }

  function startPayment() {
    var c = ctx(), order = c.order;
    if (!order.bill || !order.perms || !order.perms.canPay || !hasParentLines(order.bill) || c.isWriteLocked() || pay.loading) return;
    if (order.bill.kitchenEnabled && order.bill.pendingCount > 0) {
      ui().showConfirm('Chưa gửi bếp', 'Còn ' + order.bill.pendingCount + ' món chưa gửi bếp. Gửi luôn không?', [
        { label: 'Gửi bếp', cls: 'btn-primary', onClick: function () { ui().closeDialog(); act().doSendKitchen(false, fetchAndOpenPay); } },
        { label: 'Để sau', onClick: function () { ui().closeDialog(); fetchAndOpenPay(); } },
        { label: 'Ở lại', onClick: ui().closeDialog }
      ]);
      return;
    }
    fetchAndOpenPay();
  }

  async function fetchAndOpenPay() {
    var c = ctx();
    var order = c.order;
    if (!order.tableId || pay.loading || c.isWriteLocked()) return;

    pay.loading = true;
    try {
      var res = await core().apiFetch('/api/pay/prepare?tableId=' + encodeURIComponent(order.tableId));
      pay.loading = false;
      if (res.handled) return;
      var json = res.json || {};
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        core().showModal(json.message || 'Không thể mở màn hình thanh toán.');
        return;
      }
      openPayView(json.data || {});
    } catch (err) {
      pay.loading = false;
      core().showModal('Không kết nối được tới máy quầy.');
    }
  }

  function findAccountById(accounts, id) {
    if (!accounts || !id) return null;
    for (var i = 0; i < accounts.length; i++) {
      if (accounts[i].id === id) return accounts[i];
    }
    return null;
  }

  function openPayView(data) {
    pay.active = true;
    pay.data = data;
    pay.cash = Math.max(0, Math.ceil(Number(data.amountDue) || 0));
    pay.transfer = 0;
    pay.employeeId = '';
    pay.print = !!data.requirePrint;
    pay.lastQrUrl = '';

    var accounts = data.bankAccounts || [];
    var savedAcc = core().safeStorageGet(STORAGE_PAY_ACCOUNT);
    if (savedAcc && findAccountById(accounts, savedAcc)) {
      pay.accountId = savedAcc;
    } else if (accounts.length === 1) {
      pay.accountId = accounts[0].id || '';
    } else {
      pay.accountId = '';
    }

    el('pay-table-name').textContent = 'Thanh toán — ' + (data.tableName || '');
    el('pay-meta').textContent = data.billName ? ('#' + data.billName) : '';
    el('pay-total-bills').textContent = core().formatMoney(data.totalBills);

    var dep = Number(data.totalDeposit) || 0;
    el('pay-deposit-row').classList.toggle('hidden', dep <= 0);
    el('pay-deposit').textContent = core().formatMoney(dep);

    var cust = (data.customerName || '').trim();
    el('pay-customer-row').classList.toggle('hidden', !cust);
    el('pay-customer').textContent = cust;

    el('pay-amount-due').textContent = core().formatMoney(data.amountDue);

    el('pay-cash').value = formatInputMoney(pay.cash);
    el('pay-transfer').value = '';

    var allowTransfer = !!data.allowTransfer;
    el('pay-transfer-card').classList.toggle('hidden', !allowTransfer);
    var accSel = el('pay-account');
    accSel.innerHTML = '';
    var optEmpty = document.createElement('option');
    optEmpty.value = '';
    optEmpty.textContent = '-- Chọn tài khoản nhận --';
    accSel.appendChild(optEmpty);
    for (var i = 0; i < accounts.length; i++) {
      var opt = document.createElement('option');
      opt.value = accounts[i].id || '';
      opt.textContent = (accounts[i].name || '') + (accounts[i].vietQr ? ' (VietQR)' : '');
      if (opt.value === pay.accountId) opt.selected = true;
      accSel.appendChild(opt);
    }

    var reqEmp = !!data.requireEmployee;
    el('pay-emp-card').classList.toggle('hidden', !reqEmp);
    var empSel = el('pay-employee');
    empSel.innerHTML = '';
    var empEmpty = document.createElement('option');
    empEmpty.value = '';
    empEmpty.textContent = '-- Chọn nhân viên --';
    empSel.appendChild(empEmpty);
    var emps = data.employees || [];
    for (var j = 0; j < emps.length; j++) {
      var eOpt = document.createElement('option');
      eOpt.value = emps[j].id || '';
      eOpt.textContent = emps[j].name || '';
      empSel.appendChild(eOpt);
    }

    var chkPrint = el('pay-print');
    chkPrint.checked = !!pay.print;
    chkPrint.disabled = !!data.requirePrint;

    core().showView('pay');
    renderQuickCashButtons();
    updatePayComputedUi(true);
  }

  function renderQuickCashButtons() {
    var box = el('pay-cash-quick');
    box.innerHTML = '';
    if (!pay.data) return;

    var due = Math.max(0, Math.ceil(Number(pay.data.amountDue) || 0));
    var rem = Math.max(0, due - pay.transfer);
    var base = rem > 0 ? rem : due;

    function addQuick(label, amount, isExact) {
      var btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'pay-quick-btn' + (isExact ? ' pay-quick-exact' : '');
      btn.textContent = label;
      btn.addEventListener('click', function () {
        pay.cash = amount;
        el('pay-cash').value = formatInputMoney(pay.cash);
        updatePayComputedUi(false);
      });
      box.appendChild(btn);
    }

    addQuick('Đủ tiền', rem, true);

    var steps = [10000, 50000, 100000, 500000];
    var added = {};
    added[rem] = true;
    for (var i = 0; i < steps.length; i++) {
      var step = steps[i];
      var val = base > 0 ? (Math.ceil(base / step) * step) : step;
      if (val > 0 && !added[val]) {
        added[val] = true;
        addQuick(core().formatMoney(val), val, false);
      }
    }
  }

  function updatePayComputedUi(immediateQr) {
    if (!pay.active || !pay.data) return;

    var due = Math.max(0, Math.ceil(Number(pay.data.amountDue) || 0));
    var totalPaid = pay.cash + pay.transfer;
    var change = Math.max(0, totalPaid - due);
    var shortfall = Math.max(0, due - totalPaid);

    el('pay-change').textContent = core().formatMoney(change);

    var warnEl = el('pay-shortfall');
    if (shortfall > 0) {
      warnEl.textContent = 'Khách trả thiếu ' + core().formatMoney(shortfall) + '. Ghi nợ chỉ làm tại quầy.';
      warnEl.classList.remove('hidden');
    } else if (pay.transfer > 0 && !pay.accountId) {
      warnEl.textContent = 'Mời bạn chọn tài khoản nhận chuyển khoản.';
      warnEl.classList.remove('hidden');
    } else if (pay.data.requireEmployee && !pay.employeeId) {
      warnEl.textContent = 'Mời bạn chọn nhân viên bán hàng.';
      warnEl.classList.remove('hidden');
    } else {
      warnEl.textContent = '';
      warnEl.classList.add('hidden');
    }

    var locked = ctx().isWriteLocked();
    var validMoney = pay.cash >= 0 && pay.transfer >= 0 && totalPaid >= due;
    var validTransfer = pay.transfer === 0 || (!!pay.data.allowTransfer && !!pay.accountId);
    var validEmp = !pay.data.requireEmployee || !!pay.employeeId;

    var btnSubmit = el('btn-pay-submit');
    btnSubmit.disabled = locked || !validMoney || !validTransfer || !validEmp;
    el('btn-pay-back').disabled = locked;

    updateQrSection(immediateQr);
  }

  function updateQrSection(immediate) {
    var qrCard = el('pay-qr-card');
    var imgWrap = el('pay-qr-img-wrap');
    var img = el('pay-qr-img');
    var infoEl = el('pay-qr-info');

    if (!pay.active || !pay.data || !pay.data.allowTransfer || pay.transfer <= 0 || !pay.accountId) {
      qrCard.classList.add('hidden');
      imgWrap.classList.add('hidden');
      if (pay.qrTimer) { window.clearTimeout(pay.qrTimer); pay.qrTimer = null; }
      pay.lastQrUrl = '';
      return;
    }

    var acc = findAccountById(pay.data.bankAccounts || [], pay.accountId);
    if (!acc) {
      qrCard.classList.add('hidden');
      return;
    }

    qrCard.classList.remove('hidden');
    var due = Math.max(0, Math.ceil(Number(pay.data.amountDue) || 0));
    var content = pay.data.qrContent || pay.data.billName || '';

    infoEl.innerHTML = '';
    function addInfoLine(label, val) {
      var d = document.createElement('div');
      var b = document.createElement('strong');
      b.textContent = label + ': ';
      var sp = document.createElement('span');
      sp.textContent = val;
      d.appendChild(b);
      d.appendChild(sp);
      infoEl.appendChild(d);
    }

    addInfoLine('Tài khoản', acc.name || '');
    if (acc.vietQr && acc.accountNo) {
      addInfoLine('Số TK', acc.accountNo + (acc.bin ? (' (BIN ' + acc.bin + ')') : ''));
    }
    addInfoLine('Số tiền', core().formatMoney(pay.transfer) + ' đ');
    if (content) addInfoLine('Nội dung', content);

    if (acc.vietQr && pay.transfer > 0 && pay.transfer <= due) {
      var qrUrl = '/api/pay/vietqr.png?tableId=' + encodeURIComponent(pay.data.tableId || '')
        + '&accountId=' + encodeURIComponent(acc.id || '')
        + '&amount=' + encodeURIComponent(String(pay.transfer));
      imgWrap.classList.remove('hidden');
      if (qrUrl !== pay.lastQrUrl) {
        if (pay.qrTimer) { window.clearTimeout(pay.qrTimer); pay.qrTimer = null; }
        var loadImg = function () {
          pay.lastQrUrl = qrUrl;
          img.src = qrUrl + '&_r=' + Date.now();
        };
        if (immediate) loadImg();
        else pay.qrTimer = window.setTimeout(loadImg, 220);
      }
    } else {
      if (pay.qrTimer) { window.clearTimeout(pay.qrTimer); pay.qrTimer = null; }
      pay.lastQrUrl = '';
      imgWrap.classList.add('hidden');
      if (acc.vietQr && pay.transfer > due) {
        addInfoLine('Ghi chú', 'Chuyển khoản vượt số phải trả — hiển thị thông tin dạng chữ.');
      }
    }
  }

  function submitPayment() {
    var c = ctx();
    if (!pay.active || !pay.data || c.isWriteLocked()) return;

    var payload = {
      billId: pay.data.billId,
      tableId: pay.data.tableId,
      cash: pay.cash,
      transfer: pay.data.allowTransfer ? pay.transfer : 0,
      accountId: (pay.data.allowTransfer && pay.transfer > 0) ? pay.accountId : '',
      employeeId: pay.data.requireEmployee ? pay.employeeId : '',
      print: pay.data.requirePrint ? true : !!pay.print
    };

    c.postWrite('/api/pay/execute', payload, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        if (json.data && json.data.counterOnly) {
          resetPayState();
          core().showView('order');
          c.updateAllUi();
          core().showModal(json.message || 'Hóa đơn này cần thanh toán tại quầy.');
          return;
        }
        core().showModal(json.message || 'Không thể thanh toán hóa đơn.');
        updatePayComputedUi(false);
        return;
      }

      var d = json.data || {};
      var tName = d.tableName || (pay.data && pay.data.tableName) || '';
      var lines = ['Đã thanh toán bàn ' + tName];
      if (d.change && Number(d.change) > 0) {
        lines.push('Trả lại khách: ' + core().formatMoney(d.change));
      }
      if (d.upgradedGroupName) {
        lines.push('Khách hàng \'' + (d.customerName || '') + '\' đã được tự động nâng hạng lên nhóm \'' + d.upgradedGroupName + '\'.');
      }
      if (d.printError) {
        lines.push('Đã thanh toán nhưng in hóa đơn lỗi: ' + d.printError);
      }

      resetPayState();
      c.exitOrderState();
      core().showView('map');
      core().startMapRefresh();
      core().loadTablesOnly();
      core().showModal(lines.join('\n'));
    });
    updatePayComputedUi(false);
  }

  function backToOrder() {
    if (ctx().isWriteLocked()) return;
    resetPayState();
    core().showView('order');
    ctx().updateAllUi();
  }

  function bindPayEvents() {
    el('btn-pay-back').addEventListener('click', backToOrder);
    el('btn-pay-submit').addEventListener('click', submitPayment);

    var cashInp = el('pay-cash');
    cashInp.addEventListener('focus', function () { cashInp.value = pay.cash > 0 ? String(pay.cash) : ''; try { cashInp.select(); } catch (e) {} });
    cashInp.addEventListener('input', function () { pay.cash = parseVndInput(cashInp.value); updatePayComputedUi(false); });
    cashInp.addEventListener('blur', function () { cashInp.value = formatInputMoney(pay.cash); });
    el('btn-pay-cash-clear').addEventListener('click', function () { pay.cash = 0; cashInp.value = ''; updatePayComputedUi(false); });

    var trInp = el('pay-transfer');
    trInp.addEventListener('focus', function () { trInp.value = pay.transfer > 0 ? String(pay.transfer) : ''; try { trInp.select(); } catch (e) {} });
    trInp.addEventListener('input', function () { pay.transfer = parseVndInput(trInp.value); renderQuickCashButtons(); updatePayComputedUi(false); });
    trInp.addEventListener('blur', function () { trInp.value = formatInputMoney(pay.transfer); });
    el('btn-pay-transfer-clear').addEventListener('click', function () { pay.transfer = 0; trInp.value = ''; renderQuickCashButtons(); updatePayComputedUi(true); });
    el('btn-pay-transfer-full').addEventListener('click', function () {
      if (!pay.data) return;
      var due = Math.max(0, Math.ceil(Number(pay.data.amountDue) || 0));
      var rem = Math.max(0, due - pay.cash);
      if (rem > 0) { pay.transfer = rem; }
      else { pay.cash = 0; pay.transfer = due; cashInp.value = ''; }
      trInp.value = formatInputMoney(pay.transfer);
      renderQuickCashButtons();
      updatePayComputedUi(true);
    });

    el('pay-account').addEventListener('change', function () {
      pay.accountId = el('pay-account').value || '';
      if (pay.accountId) core().safeStorageSet(STORAGE_PAY_ACCOUNT, pay.accountId);
      updatePayComputedUi(true);
    });

    el('pay-employee').addEventListener('change', function () {
      pay.employeeId = el('pay-employee').value || '';
      updatePayComputedUi(false);
    });

    el('pay-print').addEventListener('change', function () {
      if (pay.data && pay.data.requirePrint) {
        el('pay-print').checked = true;
        pay.print = true;
      } else {
        pay.print = !!el('pay-print').checked;
      }
    });
  }

  window.__kazukoPay = {
    startPayment: startPayment,
    reset: resetPayState,
    onOfflineChange: function () {
      if (pay.active) updatePayComputedUi(false);
    }
  };

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', bindPayEvents);
  } else {
    bindPayEvents();
  }
})();
";
    }
}
