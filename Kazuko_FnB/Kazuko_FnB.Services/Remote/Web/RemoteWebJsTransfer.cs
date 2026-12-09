namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// Luồng Chuyển bàn, Gộp bàn, Chuyển món trên web app Order từ xa đợt 2b (ES2017, Safari iOS 13+):
    /// - Menu "⋯" ở thanh đầu bill (Chuyển bàn, Gộp bàn theo quyền CanMoveTable / CanMergeTable).
    /// - Sơ đồ bàn thu nhỏ dùng lại /api/areas và /api/tables: chuyển bàn chỉ bật bàn trống; gộp và chuyển món chỉ bật bàn có khách;
    ///   làm mờ bàn nguồn và bàn đang bị người khác giữ.
    /// - Xác nhận bằng câu desktop lấy từ GET /api/transfer/confirm; chuyển món hỏi SL (mặc định cả dòng, nút "Tất cả") và mật khẩu giảm đồ.
    /// - Thành công chuyển/gộp bàn: màn bill chuyển sang bàn đích, nạp lại thực đơn theo mức giá bàn đích và gia hạn khóa bàn đích.
    /// </summary>
    internal static class RemoteWebJsTransfer
    {
        public const string Script = @"
(function () {
  'use strict';

  function core() { return window.__kazukoCore; }
  function ui() { return window.__kazukoOrderUi; }
  function ctx() { return window.__kazukoOrderCtx; }

  function isOccupied(t) {
    return t && (t.status === 'in_use' || t.status === 'temp_printed');
  }

  function openMoreMenu() {
    var c = ctx();
    var order = c.order;
    if (!order.bill || c.isWriteLocked()) return;
    var perms = order.perms || {};
    var lines = order.bill.lines || [];
    var hasLines = false;
    for (var i = 0; i < lines.length; i++) {
      if (!lines[i].isComboChild) { hasLines = true; break; }
    }
    var canPayNow = !!(perms.canPay && hasLines);
    if (!perms.canMoveTable && !perms.canMergeTable && !canPayNow) return;

    ui().openDialog({
      title: 'Thao tác bàn',
      message: (order.bill.tableName || '') + (order.bill.name ? (' · #' + order.bill.name) : ''),
      buildBody: function (box) {
        var stack = document.createElement('div');
        stack.className = 'sheet-stack';
        if (canPayNow) {
          var bPay = document.createElement('button');
          bPay.type = 'button';
          bPay.className = 'btn btn-primary btn-full';
          bPay.textContent = 'Thanh toán';
          bPay.addEventListener('click', function () {
            ui().closeDialog();
            if (window.__kazukoPay) window.__kazukoPay.startPayment();
          });
          stack.appendChild(bPay);
        }
        if (perms.canMoveTable) {
          var bMove = document.createElement('button');
          bMove.type = 'button';
          bMove.className = 'btn btn-full';
          bMove.textContent = 'Chuyển bàn';
          bMove.addEventListener('click', function () {
            ui().closeDialog();
            startMoveOrMerge('move');
          });
          stack.appendChild(bMove);
        }
        if (perms.canMergeTable) {
          var bMerge = document.createElement('button');
          bMerge.type = 'button';
          bMerge.className = 'btn btn-full';
          bMerge.textContent = 'Gộp bàn';
          bMerge.addEventListener('click', function () {
            ui().closeDialog();
            startMoveOrMerge('merge');
          });
          stack.appendChild(bMerge);
        }
        box.appendChild(stack);
      },
      buttons: [{ label: 'Đóng', onClick: ui().closeDialog }]
    });
  }

  function startMoveOrMerge(kind) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || c.isWriteLocked()) return;
    var isMove = kind === 'move';
    var title = isMove ? 'Chuyển bàn' : 'Gộp bàn';
    var sub = isMove
      ? ('Chọn bàn trống để chuyển hóa đơn từ ' + (order.bill.tableName || ''))
      : ('Chọn bàn đang có khách để gộp từ ' + (order.bill.tableName || ''));

    openTargetTablePicker(kind, title, sub, function (targetTable) {
      confirmAndRunMoveMerge(kind, targetTable);
    });
  }

  async function confirmAndRunMoveMerge(kind, targetTable) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !targetTable || c.isWriteLocked()) return;

    var confirmMsg = '';
    try {
      var qs = '?kind=' + encodeURIComponent(kind)
        + '&tableId=' + encodeURIComponent(order.tableId)
        + '&targetTableId=' + encodeURIComponent(targetTable.id);
      var res = await core().apiFetch('/api/transfer/confirm' + qs);
      if (res.handled) return;
      if (!res.json || !res.json.ok) {
        core().showModal((res.json && res.json.message) || 'Không thể lấy xác nhận thao tác.');
        return;
      }
      confirmMsg = (res.json.data && res.json.data.confirmMessage) || '';
    } catch (e) {
      core().showModal('Không kết nối được tới máy quầy.');
      return;
    }

    var isMove = kind === 'move';
    ui().showConfirm(isMove ? 'Chuyển bàn' : 'Gộp bàn', confirmMsg, [
      { label: 'Hủy', onClick: ui().closeDialog },
      {
        label: 'Đồng ý',
        cls: 'btn-primary',
        onClick: function () {
          ui().closeDialog();
          executeMoveOrMerge(kind, targetTable);
        }
      }
    ]);
  }

  function executeMoveOrMerge(kind, targetTable) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !targetTable) return;

    var url = kind === 'move' ? '/api/table/move' : '/api/table/merge';
    c.postWrite(url, {
      billId: order.bill.id,
      tableId: order.tableId,
      targetTableId: targetTable.id
    }, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        core().showModal(json.message || (kind === 'move' ? 'Không thể chuyển bàn.' : 'Không thể gộp bàn.'));
        return;
      }
      c.applyBillPayload(json.data);
      c.startRenewTimer();
      c.loadMenuForTable(order.tableId);
      c.updateAllUi();
      var dstName = (order.bill && order.bill.tableName) || targetTable.name || '';
      ui().showToast((kind === 'move' ? 'Đã chuyển sang ' : 'Đã gộp vào ') + dstName);
    });
  }

  function startTransferItem(line) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line || !line.editable || c.isWriteLocked()) return;

    var sub = 'Chọn bàn đang có khách để chuyển món \'' + (line.itemName || '') + '\' (SL: ' + ui().formatQty(line.qty) + ')';
    openTargetTablePicker('transfer', 'Chuyển món', sub, function (targetTable) {
      showTransferQtyAndConfirm(line, targetTable);
    });
  }

  function showTransferQtyAndConfirm(line, targetTable) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line || !targetTable) return;

    var maxQty = Number(line.qty) || 0;
    var fmt = ui().formatQty;
    var srcName = (order.bill && order.bill.tableName) || '';
    var dstName = targetTable.name || '';
    var inp = null;

    ui().openDialog({
      title: 'Chuyển món',
      message: 'Chuyển món \'' + (line.itemName || '') + '\' từ bàn \'' + srcName + '\' sang bàn \'' + dstName + '\'?',
      buildBody: function (box) {
        var lb = document.createElement('label');
        lb.className = 'dialog-label';
        lb.textContent = 'Số lượng chuyển (hiện có: ' + fmt(maxQty) + ')';
        box.appendChild(lb);

        var row = document.createElement('div');
        row.className = 'transfer-qty-row';

        var bDec = document.createElement('button');
        bDec.type = 'button';
        bDec.className = 'btn-step';
        bDec.textContent = '−';

        inp = document.createElement('input');
        inp.type = 'number';
        inp.min = '0.01';
        inp.max = String(maxQty);
        inp.step = 'any';
        inp.inputMode = 'decimal';
        inp.className = 'dialog-input';
        inp.value = fmt(maxQty);

        var bInc = document.createElement('button');
        bInc.type = 'button';
        bInc.className = 'btn-step';
        bInc.textContent = '+';

        var bAll = document.createElement('button');
        bAll.type = 'button';
        bAll.className = 'btn';
        bAll.textContent = 'Tất cả';

        bDec.addEventListener('click', function () {
          var cur = Number(inp.value);
          if (isNaN(cur)) cur = maxQty;
          var next = Math.max(1, Math.floor(cur) - 1);
          if (maxQty < 1) next = maxQty;
          inp.value = fmt(next);
        });
        bInc.addEventListener('click', function () {
          var cur = Number(inp.value);
          if (isNaN(cur)) cur = 0;
          var next = Math.min(maxQty, cur + 1);
          inp.value = fmt(next);
        });
        bAll.addEventListener('click', function () {
          inp.value = fmt(maxQty);
        });

        row.appendChild(bDec);
        row.appendChild(inp);
        row.appendChild(bInc);
        row.appendChild(bAll);
        box.appendChild(row);
      },
      buttons: [
        { label: 'Hủy', onClick: ui().closeDialog },
        {
          label: 'Chuyển món',
          cls: 'btn-primary',
          onClick: function (errEl) {
            var q = Number(inp.value);
            if (isNaN(q) || q <= 0 || q > maxQty + 0.00001) {
              ui().setDialogError(errEl, 'Số lượng chuyển phải lớn hơn 0 và không vượt quá số lượng hiện có.');
              return;
            }
            var sendQty = Math.abs(q - maxQty) < 0.0001 ? null : q;
            ui().closeDialog();
            submitTransferItem(line, targetTable, sendQty, undefined, '');
          }
        }
      ]
    });
    if (inp) { inp.focus(); inp.select(); }
  }

  function submitTransferItem(line, targetTable, qtyOrNull, pwd, errMsg) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line || !targetTable) return;

    if (order.perms && order.perms.requiresReducePassword && pwd === undefined) {
      ui().showPasswordDialog('Chuyển món: ' + (line.itemName || ''), errMsg || '', function (pw) {
        submitTransferItem(line, targetTable, qtyOrNull, pw, '');
      });
      return;
    }

    var payload = {
      billId: order.bill.id,
      tableId: order.tableId,
      lineId: line.id,
      targetTableId: targetTable.id,
      qty: qtyOrNull
    };
    if (pwd !== undefined) payload.reducePassword = pwd;

    c.postWrite('/api/line/transfer', payload, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        if (json.data && json.data.needsReducePassword) {
          if (!order.perms) order.perms = {};
          order.perms.requiresReducePassword = true;
          submitTransferItem(line, targetTable, qtyOrNull, undefined, json.data.wrongPassword ? json.message : '');
          return;
        }
        core().showModal(json.message || 'Không chuyển được món.');
        return;
      }
      c.applyBillPayload(json.data);
      c.updateAllUi();
      ui().showToast('Đã chuyển ' + (line.itemName || 'món') + ' sang ' + (targetTable.name || ''));
    });
  }

  function openTargetTablePicker(mode, title, subtitle, onPick) {
    var c = ctx();
    var order = c.order;
    var sourceTableId = order.tableId || '';
    var defaultAreaId = (order.bill && order.bill.areaId) || (order.tableInfo && order.tableInfo.areaId) || '';
    var pickerState = { areas: [], selectedAreaId: defaultAreaId, loadSeq: 0 };
    var areasBox = null;
    var gridBox = null;

    function isEligible(t) {
      if (!t || !t.id) return false;
      if (t.id === sourceTableId) return false;
      if (t.lockedByOther) return false;
      var occ = isOccupied(t);
      return mode === 'move' ? !occ : occ;
    }

    function renderPickerAreas() {
      if (!areasBox) return;
      areasBox.innerHTML = '';
      for (var i = 0; i < pickerState.areas.length; i++) {
        (function (area) {
          var btn = document.createElement('button');
          btn.type = 'button';
          btn.className = 'area-tab' + (area.id === pickerState.selectedAreaId ? ' active' : '');
          btn.textContent = area.name || '';
          btn.addEventListener('click', function () {
            pickerState.selectedAreaId = area.id;
            renderPickerAreas();
            loadPickerTables();
          });
          areasBox.appendChild(btn);
        })(pickerState.areas[i]);
      }
    }

    function renderPickerGrid(tables, canViewPrice) {
      if (!gridBox) return;
      gridBox.innerHTML = '';
      if (!tables || tables.length === 0) {
        var emp = document.createElement('div');
        emp.className = 'empty-state';
        emp.textContent = 'Không có bàn nào trong khu vực này.';
        gridBox.appendChild(emp);
        return;
      }
      for (var i = 0; i < tables.length; i++) {
        (function (t) {
          var ok = isEligible(t);
          var occ = isOccupied(t);
          var tile = document.createElement('button');
          tile.type = 'button';
          tile.className = 'picker-tile st-' + (t.status || 'empty') + (ok ? '' : ' picker-dim');
          tile.disabled = !ok;

          var nm = document.createElement('div');
          nm.className = 'picker-name';
          nm.textContent = t.name || '';
          tile.appendChild(nm);

          var sub = document.createElement('div');
          sub.className = 'picker-sub';
          if (t.id === sourceTableId) {
            sub.textContent = 'Bàn hiện tại';
          } else if (occ) {
            sub.textContent = canViewPrice ? core().formatMoney(t.total) : (t.statusLabel || 'Có khách');
          } else {
            sub.textContent = t.statusLabel || 'Trống';
          }
          tile.appendChild(sub);

          if (t.lockedByOther && t.lockedBy) {
            var lk = document.createElement('div');
            lk.className = 'picker-lock';
            lk.textContent = 'Đang giữ: ' + t.lockedBy;
            tile.appendChild(lk);
          }

          if (ok) {
            tile.addEventListener('click', function () {
              ui().closeDialog();
              onPick(t);
            });
          }
          gridBox.appendChild(tile);
        })(tables[i]);
      }
    }

    async function loadPickerTables() {
      if (!gridBox) return;
      var seq = ++pickerState.loadSeq;
      gridBox.innerHTML = '';
      var loading = document.createElement('div');
      loading.className = 'empty-state';
      loading.textContent = 'Đang tải danh sách bàn…';
      gridBox.appendChild(loading);
      try {
        var qs = pickerState.selectedAreaId ? ('?area=' + encodeURIComponent(pickerState.selectedAreaId)) : '';
        var res = await core().apiFetch('/api/tables' + qs);
        if (seq !== pickerState.loadSeq || res.handled) return;
        if (!res.json || !res.json.ok) {
          loading.textContent = (res.json && res.json.message) || 'Không tải được danh sách bàn.';
          return;
        }
        var d = res.json.data || {};
        renderPickerGrid(d.tables || [], !!d.canViewPrice);
      } catch (e) {
        if (seq === pickerState.loadSeq) loading.textContent = 'Mất kết nối với máy quầy.';
      }
    }

    async function initPickerData() {
      try {
        var res = await core().apiFetch('/api/areas');
        if (res.handled || !res.json || !res.json.ok) return;
        pickerState.areas = res.json.data || [];
        var found = false;
        for (var i = 0; i < pickerState.areas.length; i++) {
          if (pickerState.areas[i].id === pickerState.selectedAreaId) { found = true; break; }
        }
        if (!found && pickerState.areas.length > 0) {
          pickerState.selectedAreaId = pickerState.areas[0].id;
        }
        renderPickerAreas();
        await loadPickerTables();
      } catch (e) {}
    }

    ui().openDialog({
      title: title,
      message: subtitle,
      wide: true,
      buildBody: function (box) {
        areasBox = document.createElement('div');
        areasBox.className = 'picker-areas';
        gridBox = document.createElement('div');
        gridBox.className = 'picker-grid';
        box.appendChild(areasBox);
        box.appendChild(gridBox);
      },
      buttons: [{ label: 'Hủy', onClick: ui().closeDialog }]
    });

    initPickerData();
  }

  window.__kazukoTransfer = {
    openMoreMenu: openMoreMenu,
    startMoveTable: function () { startMoveOrMerge('move'); },
    startMergeTable: function () { startMoveOrMerge('merge'); },
    startTransferItem: startTransferItem
  };
})();
";
    }
}
