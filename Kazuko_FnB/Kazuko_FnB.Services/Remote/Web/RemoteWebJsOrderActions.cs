namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// Các thao tác gọi món, tăng/giảm/đặt SL/xóa/ghi chú dòng, sửa số khách và gửi bếp (ES2017, Safari iOS 13+).
    /// Chạy qua cầu nối window.__kazukoOrderCtx do RemoteWebJsOrder cung cấp.
    /// </summary>
    internal static class RemoteWebJsOrderActions
    {
        public const string Script = @"
(function () {
  'use strict';

  function core() { return window.__kazukoCore; }
  function ui() { return window.__kazukoOrderUi; }
  function ctx() { return window.__kazukoOrderCtx; }

  function onMenuItemClick(item) {
    var c = ctx();
    var order = c.order;
    if (!item || !order.bill || c.isWriteLocked()) return;
    if (item.isComboOpen) {
      core().showModal('Món này chỉ gọi được tại quầy.');
      return;
    }
    if (item.isOpen) {
      if (!order.menu.canEditUnitPrice) {
        core().showModal('Tài khoản của bạn không có quyền Sửa đơn giá.');
        return;
      }
      ui().showOpenItemDialog(item, order.menu.units, function (openName, openPrice, openUnitId) {
        sendAddItem(item, openName, openPrice, openUnitId);
      });
      return;
    }
    if (item.isPriceByTime) {
      ui().showPricePromptDialog(item, function (price) {
        sendAddItem(item, '', price, '');
      });
      return;
    }
    sendAddItem(item, '', null, '');
  }

  function sendAddItem(item, openName, openPrice, openUnitId) {
    var c = ctx();
    var order = c.order;
    if (!order.bill) return;
    var body = { billId: order.bill.id, tableId: order.tableId, productId: item.id, qty: 1 };
    if (openName) body.openName = openName;
    if (openPrice !== null && openPrice !== undefined) body.openPrice = openPrice;
    if (openUnitId) body.openUnitId = openUnitId;

    c.postWrite('/api/line/add', body, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        core().showModal(json.message || 'Không thêm được món.');
        return;
      }
      c.applyBillPayload(json.data);
      order.menu.flashItemId = item.id;
      window.setTimeout(function () {
        if (order.menu.flashItemId === item.id) {
          order.menu.flashItemId = '';
          ui().renderMenuItems(order.menu, c.isWriteLocked(), onMenuItemClick);
        }
      }, 260);
      ui().showToast('+1 ' + (openName || item.name || ''));
    });
  }

  function onLineTap(line) {
    var c = ctx();
    if (!line || !line.editable || c.isWriteLocked()) return;
    ui().showLineActionsDialog(line, c.order.perms, {
      onInc: onLineInc,
      onReduce: function (ln) { startReduceLine(ln); },
      onSetQty: onLineSetQty,
      onNote: onLineNote,
      onTransfer: function (ln) { if (window.__kazukoTransfer) window.__kazukoTransfer.startTransferItem(ln); },
      onDelete: function (ln) { startDeleteLine(ln); }
    });
  }

  function onLineInc(line) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line || c.isWriteLocked()) return;
    c.postWrite('/api/line/inc', { billId: order.bill.id, tableId: order.tableId, lineId: line.id, by: 1 }, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) { core().showModal(json.message || 'Không tăng được số lượng.'); return; }
      c.applyBillPayload(json.data);
    });
  }

  function startReduceLine(line, pwd, errMsg) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line) return;
    if (order.perms && order.perms.requiresReducePassword && pwd === undefined) {
      ui().showPasswordDialog('Giảm món: ' + (line.itemName || ''), errMsg || '', function (pw) {
        startReduceLine(line, pw, '');
      });
      return;
    }
    var payload = { billId: order.bill.id, tableId: order.tableId, lineId: line.id, by: 1 };
    if (pwd !== undefined) payload.reducePassword = pwd;
    c.postWrite('/api/line/reduce', payload, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        if (json.data && json.data.needsReducePassword) {
          if (!order.perms) order.perms = {};
          order.perms.requiresReducePassword = true;
          startReduceLine(line, undefined, json.data.wrongPassword ? json.message : '');
          return;
        }
        core().showModal(json.message || 'Không giảm được số lượng.');
        return;
      }
      c.applyBillPayload(json.data);
    });
  }

  function onLineSetQty(line) {
    var order = ctx().order;
    if (!order.bill || !line) return;
    ui().showSetQtyDialog(line, function (newQty) {
      submitSetQty(line, newQty, undefined, '');
    });
  }

  function submitSetQty(line, newQty, pwd, errMsg) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line) return;
    if (newQty < line.qty && order.perms && order.perms.requiresReducePassword && pwd === undefined) {
      ui().showPasswordDialog('Đặt SL: ' + (line.itemName || ''), errMsg || '', function (pw) {
        submitSetQty(line, newQty, pw, '');
      });
      return;
    }
    var payload = { billId: order.bill.id, tableId: order.tableId, lineId: line.id, qty: newQty };
    if (pwd !== undefined) payload.reducePassword = pwd;
    c.postWrite('/api/line/setqty', payload, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        if (json.data && json.data.needsReducePassword) {
          if (!order.perms) order.perms = {};
          order.perms.requiresReducePassword = true;
          submitSetQty(line, newQty, undefined, json.data.wrongPassword ? json.message : '');
          return;
        }
        core().showModal(json.message || 'Không đặt được số lượng.');
        return;
      }
      c.applyBillPayload(json.data);
    });
  }

  function startDeleteLine(line, reason, pwd, errMsg) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line) return;
    var needPwd = !!(order.perms && order.perms.requiresReducePassword);
    var needReason = !!(order.perms && order.perms.requiresDeleteReason);

    if (needPwd && pwd === undefined) {
      ui().showPasswordDialog('Xóa món: ' + (line.itemName || ''), errMsg || '', function (pw) {
        startDeleteLine(line, reason, pw, '');
      });
      return;
    }
    if (needReason && reason === undefined) {
      ui().showReasonDialog('Lý do xóa: ' + (line.itemName || ''), errMsg || '', function (rs) {
        startDeleteLine(line, rs, pwd, '');
      });
      return;
    }
    if (!needPwd && !needReason && reason === undefined) {
      ui().showConfirm('Xóa món', 'Bạn có muốn xóa mặt hàng đang chọn ra khỏi hóa đơn không?', [
        { label: 'Hủy', onClick: ui().closeDialog },
        {
          label: 'Xóa',
          cls: 'btn-danger',
          onClick: function () {
            ui().closeDialog();
            startDeleteLine(line, '', pwd, '');
          }
        }
      ]);
      return;
    }

    var payload = { billId: order.bill.id, tableId: order.tableId, lineId: line.id, reason: reason || '' };
    if (pwd !== undefined) payload.reducePassword = pwd;
    c.postWrite('/api/line/delete', payload, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (!json.ok) {
        if (json.data && json.data.needsReducePassword) {
          if (!order.perms) order.perms = {};
          order.perms.requiresReducePassword = true;
          startDeleteLine(line, reason, undefined, json.data.wrongPassword ? json.message : '');
          return;
        }
        if (json.data && json.data.needsReason) {
          if (!order.perms) order.perms = {};
          order.perms.requiresDeleteReason = true;
          startDeleteLine(line, undefined, pwd, json.message || '');
          return;
        }
        core().showModal(json.message || 'Không xóa được món.');
        return;
      }
      c.applyBillPayload(json.data);
    });
  }

  async function onLineNote(line) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || !line) return;
    var notes = await c.ensureQuickNotes();
    ui().showNoteDialog(line, notes, function (noteText) {
      c.postWrite('/api/line/note', {
        billId: order.bill.id,
        tableId: order.tableId,
        lineId: line.id,
        note: noteText
      }, function (json) {
        if (c.handleClosedOrLocked(json)) return;
        if (!json.ok) { core().showModal(json.message || 'Không lưu được ghi chú.'); return; }
        c.applyBillPayload(json.data);
      });
    });
  }

  function onGuestsClick() {
    var c = ctx();
    var order = c.order;
    if (!order.bill || c.isWriteLocked()) return;
    ui().showGuestsDialog(order.bill.guestCount, function (n) {
      c.postWrite('/api/bill/guests', { billId: order.bill.id, tableId: order.tableId, guests: n }, function (json) {
        if (c.handleClosedOrLocked(json)) return;
        if (!json.ok) { core().showModal(json.message || 'Không cập nhật được số khách.'); return; }
        c.applyBillPayload(json.data);
      });
    });
  }

  function doSendKitchen(leaveAfter, onSuccess) {
    var c = ctx();
    var order = c.order;
    if (!order.bill || c.isWriteLocked()) return;
    c.postWrite('/api/kitchen/send', { billId: order.bill.id, tableId: order.tableId }, function (json) {
      if (c.handleClosedOrLocked(json)) return;
      if (json.data && json.data.billPayload) {
        c.applyBillPayload(json.data.billPayload);
      }
      if (!json.ok) {
        core().showModal(json.message || 'Không gửi được bếp.');
        return;
      }
      ui().showToast(json.message || 'Đã gửi bếp.');
      if (onSuccess) onSuccess();
      else if (leaveAfter) c.leaveAndReturnToMap();
    });
  }

  window.__kazukoOrderActions = {
    onMenuItemClick: onMenuItemClick,
    onLineTap: onLineTap,
    onLineInc: onLineInc,
    startReduceLine: startReduceLine,
    onLineSetQty: onLineSetQty,
    onLineNote: onLineNote,
    startDeleteLine: startDeleteLine,
    onGuestsClick: onGuestsClick,
    doSendKitchen: doSendKitchen
  };
})();
";
    }
}
