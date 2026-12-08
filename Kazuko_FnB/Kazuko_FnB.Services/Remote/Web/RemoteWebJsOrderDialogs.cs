namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// Hộp thoại tương tác và bảng thao tác dòng cho web app Order từ xa đợt 2a (ES2017, Safari iOS 13+).
    /// Toàn bộ chuỗi hiển thị gán qua textContent, không ghép HTML.
    /// </summary>
    internal static class RemoteWebJsOrderDialogs
    {
        public const string Script = @"
(function () {
  'use strict';

  function el(id) { return document.getElementById(id); }

  var toastTimer = null;

  function formatQty(v) {
    var n = Number(v);
    if (isNaN(n)) return '0';
    if (Math.abs(n - Math.round(n)) < 0.0001) return String(Math.round(n));
    return String(Math.round(n * 100) / 100);
  }

  function showToast(msg) {
    var t = el('toast');
    if (!t || !msg) return;
    t.textContent = msg;
    t.classList.remove('hidden');
    if (toastTimer) window.clearTimeout(toastTimer);
    toastTimer = window.setTimeout(function () {
      t.classList.add('hidden');
      toastTimer = null;
    }, 1300);
  }

  function closeDialog() {
    var bd = el('dialog-backdrop');
    bd.classList.add('hidden');
    if (bd.firstElementChild) bd.firstElementChild.classList.remove('dialog-wide');
    el('dialog-body').innerHTML = '';
    el('dialog-actions').innerHTML = '';
    el('dialog-err').textContent = '';
    el('dialog-err').classList.add('hidden');
  }

  function setDialogError(errEl, text) {
    if (!errEl) return;
    errEl.textContent = text || '';
    errEl.classList.toggle('hidden', !text);
  }

  function openDialog(opts) {
    var bd = el('dialog-backdrop');
    if (bd.firstElementChild) bd.firstElementChild.classList.toggle('dialog-wide', !!(opts && opts.wide));
    el('dialog-title').textContent = opts.title || '';
    var msgEl = el('dialog-msg');
    if (opts.message) {
      msgEl.textContent = opts.message;
      msgEl.classList.remove('hidden');
    } else {
      msgEl.textContent = '';
      msgEl.classList.add('hidden');
    }

    var bodyEl = el('dialog-body');
    bodyEl.innerHTML = '';
    if (opts.buildBody) {
      opts.buildBody(bodyEl);
      bodyEl.classList.remove('hidden');
    } else {
      bodyEl.classList.add('hidden');
    }

    var errEl = el('dialog-err');
    setDialogError(errEl, opts.errorText || '');

    var actionsEl = el('dialog-actions');
    actionsEl.innerHTML = '';
    var btns = opts.buttons || [];
    for (var i = 0; i < btns.length; i++) {
      (function (b) {
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn ' + (b.cls || '');
        btn.textContent = b.label;
        btn.addEventListener('click', function () {
          if (b.onClick) b.onClick(errEl);
          else closeDialog();
        });
        actionsEl.appendChild(btn);
      })(btns[i]);
    }
    el('dialog-backdrop').classList.remove('hidden');
  }

  function showConfirm(title, message, buttons) {
    openDialog({ title: title, message: message, buttons: buttons });
  }

  function showGuestsDialog(currentGuests, onSave) {
    var val = Math.max(1, parseInt(currentGuests, 10) || 1);
    var inp = null;
    openDialog({
      title: 'Số khách',
      buildBody: function (box) {
        var row = document.createElement('div');
        row.className = 'guests-row';
        var btnDec = document.createElement('button');
        btnDec.type = 'button';
        btnDec.className = 'btn-step';
        btnDec.textContent = '−';
        inp = document.createElement('input');
        inp.type = 'number';
        inp.min = '1';
        inp.max = '999';
        inp.inputMode = 'numeric';
        inp.className = 'dialog-input';
        inp.value = String(val);
        var btnInc = document.createElement('button');
        btnInc.type = 'button';
        btnInc.className = 'btn-step';
        btnInc.textContent = '+';
        btnDec.addEventListener('click', function () {
          inp.value = String(Math.max(1, (parseInt(inp.value, 10) || 1) - 1));
        });
        btnInc.addEventListener('click', function () {
          inp.value = String(Math.min(999, (parseInt(inp.value, 10) || 1) + 1));
        });
        row.appendChild(btnDec);
        row.appendChild(inp);
        row.appendChild(btnInc);
        box.appendChild(row);
      },
      buttons: [
        { label: 'Hủy', onClick: closeDialog },
        {
          label: 'Lưu',
          cls: 'btn-primary',
          onClick: function (errEl) {
            var n = parseInt(inp.value, 10);
            if (isNaN(n) || n < 1 || n > 999) {
              setDialogError(errEl, 'Số khách phải từ 1 đến 999.');
              return;
            }
            closeDialog();
            onSave(n);
          }
        }
      ]
    });
  }

  function showOpenItemDialog(item, units, onSubmit) {
    var inpName = null;
    var inpPrice = null;
    var selUnit = null;
    openDialog({
      title: 'Mặt hàng mở',
      buildBody: function (box) {
        var lb1 = document.createElement('label');
        lb1.className = 'dialog-label';
        lb1.textContent = 'Tên món';
        inpName = document.createElement('input');
        inpName.type = 'text';
        inpName.className = 'dialog-input';
        inpName.value = item.name || '';
        box.appendChild(lb1);
        box.appendChild(inpName);

        var lb2 = document.createElement('label');
        lb2.className = 'dialog-label';
        lb2.textContent = 'Đơn giá';
        inpPrice = document.createElement('input');
        inpPrice.type = 'number';
        inpPrice.min = '0';
        inpPrice.step = 'any';
        inpPrice.inputMode = 'decimal';
        inpPrice.className = 'dialog-input';
        inpPrice.value = (item.price !== null && item.price !== undefined) ? String(item.price) : '0';
        box.appendChild(lb2);
        box.appendChild(inpPrice);

        if (units && units.length > 0) {
          var lb3 = document.createElement('label');
          lb3.className = 'dialog-label';
          lb3.textContent = 'Đơn vị tính';
          selUnit = document.createElement('select');
          selUnit.className = 'dialog-select';
          for (var i = 0; i < units.length; i++) {
            var opt = document.createElement('option');
            opt.value = units[i].id;
            opt.textContent = units[i].name;
            if (units[i].id === item.unitId) opt.selected = true;
            selUnit.appendChild(opt);
          }
          box.appendChild(lb3);
          box.appendChild(selUnit);
        }
      },
      buttons: [
        { label: 'Hủy', onClick: closeDialog },
        {
          label: 'Thêm món',
          cls: 'btn-primary',
          onClick: function (errEl) {
            var nm = (inpName.value || '').trim();
            var pr = Number(inpPrice.value);
            if (!nm) { setDialogError(errEl, 'Mời nhập tên món.'); return; }
            if (isNaN(pr) || pr < 0) { setDialogError(errEl, 'Đơn giá không hợp lệ.'); return; }
            var uid = selUnit ? selUnit.value : (item.unitId || '');
            closeDialog();
            onSubmit(nm, pr, uid);
          }
        }
      ]
    });
    if (inpName) inpName.focus();
  }

  function showPricePromptDialog(item, onSubmit) {
    var inpPrice = null;
    openDialog({
      title: 'Nhập đơn giá',
      message: item.name || '',
      buildBody: function (box) {
        inpPrice = document.createElement('input');
        inpPrice.type = 'number';
        inpPrice.min = '0';
        inpPrice.step = 'any';
        inpPrice.inputMode = 'decimal';
        inpPrice.className = 'dialog-input';
        inpPrice.value = (item.price !== null && item.price !== undefined) ? String(item.price) : '0';
        box.appendChild(inpPrice);
      },
      buttons: [
        { label: 'Hủy', onClick: closeDialog },
        {
          label: 'Thêm món',
          cls: 'btn-primary',
          onClick: function (errEl) {
            var pr = Number(inpPrice.value);
            if (isNaN(pr) || pr < 0) { setDialogError(errEl, 'Đơn giá không hợp lệ.'); return; }
            closeDialog();
            onSubmit(pr);
          }
        }
      ]
    });
    if (inpPrice) inpPrice.focus();
  }

  function showLineActionsDialog(line, perms, handlers) {
    var canReduce = !!(perms && perms.canReduceOrDelete);
    var canTransfer = !!(perms && perms.canTransferItem && handlers.onTransfer);
    var sub = 'SL hiện tại: ' + formatQty(line.qty) + (line.unitName ? (' ' + line.unitName) : '');
    if (line.note) sub += '\nGhi chú: ' + line.note;

    openDialog({
      title: line.itemName || '',
      message: sub,
      buildBody: function (box) {
        var grid = document.createElement('div');
        grid.className = 'sheet-grid';
        function addBtn(text, cls, fn) {
          var b = document.createElement('button');
          b.type = 'button';
          b.className = 'btn ' + (cls || '');
          b.textContent = text;
          b.addEventListener('click', function () { closeDialog(); fn(); });
          grid.appendChild(b);
        }
        addBtn('+ Tăng 1', 'btn-primary', function () { handlers.onInc(line); });
        if (canReduce) addBtn('− Giảm 1', '', function () { handlers.onReduce(line); });
        addBtn('Đặt số lượng', '', function () { handlers.onSetQty(line); });
        addBtn('Ghi chú', '', function () { handlers.onNote(line); });
        if (canTransfer) addBtn('Chuyển món', '', function () { handlers.onTransfer(line); });
        if (canReduce) addBtn('Xóa món', 'btn-danger-outline', function () { handlers.onDelete(line); });
        box.appendChild(grid);
      },
      buttons: [{ label: 'Đóng', onClick: closeDialog }]
    });
  }

  function showSetQtyDialog(line, onSubmit) {
    var inp = null;
    openDialog({
      title: 'Đặt số lượng',
      message: line.itemName || '',
      buildBody: function (box) {
        inp = document.createElement('input');
        inp.type = 'number';
        inp.min = '0.01';
        inp.max = '99999';
        inp.step = 'any';
        inp.inputMode = 'decimal';
        inp.className = 'dialog-input';
        inp.value = formatQty(line.qty);
        box.appendChild(inp);
      },
      buttons: [
        { label: 'Hủy', onClick: closeDialog },
        {
          label: 'Lưu',
          cls: 'btn-primary',
          onClick: function (errEl) {
            var q = Number(inp.value);
            if (isNaN(q) || q <= 0) { setDialogError(errEl, 'Mời bạn nhập số lượng!'); return; }
            closeDialog();
            onSubmit(q);
          }
        }
      ]
    });
    if (inp) { inp.focus(); inp.select(); }
  }

  function showNoteDialog(line, quickNotes, onSubmit) {
    var inp = null;
    openDialog({
      title: 'Ghi chú món',
      message: line.itemName || '',
      buildBody: function (box) {
        inp = document.createElement('input');
        inp.type = 'text';
        inp.maxLength = 255;
        inp.className = 'dialog-input';
        inp.placeholder = 'Nhập ghi chú pha chế…';
        inp.value = line.note || '';
        box.appendChild(inp);

        if (quickNotes && quickNotes.length > 0) {
          var lb = document.createElement('label');
          lb.className = 'dialog-label';
          lb.textContent = 'Ghi chú nhanh';
          box.appendChild(lb);
          var wrap = document.createElement('div');
          wrap.className = 'quick-notes-wrap';
          for (var i = 0; i < quickNotes.length; i++) {
            (function (noteText) {
              var chip = document.createElement('button');
              chip.type = 'button';
              chip.className = 'note-chip';
              chip.textContent = noteText;
              chip.addEventListener('click', function () {
                var cur = (inp.value || '').trim();
                inp.value = cur ? (cur + ', ' + noteText) : noteText;
              });
              wrap.appendChild(chip);
            })(quickNotes[i].name || '');
          }
          box.appendChild(wrap);
        }
      },
      buttons: [
        { label: 'Xóa ghi chú', onClick: function () { inp.value = ''; } },
        { label: 'Hủy', onClick: closeDialog },
        {
          label: 'Lưu',
          cls: 'btn-primary',
          onClick: function () {
            var val = (inp.value || '').trim();
            closeDialog();
            onSubmit(val);
          }
        }
      ]
    });
    if (inp) inp.focus();
  }

  function showPasswordDialog(title, errorText, onSubmit) {
    var inp = null;
    openDialog({
      title: title || 'Mật khẩu giảm đồ',
      errorText: errorText || '',
      buildBody: function (box) {
        inp = document.createElement('input');
        inp.type = 'password';
        inp.className = 'dialog-input';
        inp.placeholder = 'Nhập mật khẩu giảm đồ';
        box.appendChild(inp);
      },
      buttons: [
        { label: 'Hủy', onClick: closeDialog },
        {
          label: 'Xác nhận',
          cls: 'btn-primary',
          onClick: function () {
            var pw = inp.value || '';
            closeDialog();
            onSubmit(pw);
          }
        }
      ]
    });
    if (inp) inp.focus();
  }

  function showReasonDialog(title, errorText, onSubmit) {
    var inp = null;
    openDialog({
      title: title || 'Lý do xóa món',
      errorText: errorText || '',
      buildBody: function (box) {
        inp = document.createElement('input');
        inp.type = 'text';
        inp.maxLength = 200;
        inp.className = 'dialog-input';
        inp.placeholder = 'Nhập lý do xóa món…';
        box.appendChild(inp);
      },
      buttons: [
        { label: 'Hủy', onClick: closeDialog },
        {
          label: 'Xóa món',
          cls: 'btn-danger',
          onClick: function (errEl) {
            var r = (inp.value || '').trim();
            if (!r) { setDialogError(errEl, 'Mời bạn nhập lý do xóa món.'); return; }
            closeDialog();
            onSubmit(r);
          }
        }
      ]
    });
    if (inp) inp.focus();
  }

  window.__kazukoOrderDialogs = {
    formatQty: formatQty,
    showToast: showToast,
    openDialog: openDialog,
    setDialogError: setDialogError,
    closeDialog: closeDialog,
    showConfirm: showConfirm,
    showGuestsDialog: showGuestsDialog,
    showOpenItemDialog: showOpenItemDialog,
    showPricePromptDialog: showPricePromptDialog,
    showLineActionsDialog: showLineActionsDialog,
    showSetQtyDialog: showSetQtyDialog,
    showNoteDialog: showNoteDialog,
    showPasswordDialog: showPasswordDialog,
    showReasonDialog: showReasonDialog
  };
})();
";
    }
}
