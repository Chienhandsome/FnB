namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// Điều phối trạng thái Order từ xa đợt 2a (ES2017, Safari iOS 13+):
    /// chọn/mở/gia hạn 30s/rời bàn, visibilitychange, tải thực đơn + ghi chú nhanh,
    /// khóa nút tránh bấm đúp và gửi lại đúng X-Req-Id khi mất mạng rồi nối lại.
    /// </summary>
    internal static class RemoteWebJsOrder
    {
        public const string Script = @"
(function () {
  'use strict';

  function core() { return window.__kazukoCore; }
  function ui() { return window.__kazukoOrderUi; }
  function act() { return window.__kazukoOrderActions; }
  function el(id) { return document.getElementById(id); }

  var order = {
    tableId: '',
    tableInfo: null,
    bill: null,
    perms: null,
    mobileTab: 'bill',
    menu: { groups: [], items: [], units: [], canViewPrice: false, canEditUnitPrice: false, selectedGroupId: '', search: '', tableId: '', flashItemId: '' },
    quickNotes: null,
    renewTimer: null,
    writeBusy: false,
    pendingWrite: null
  };

  function isWriteLocked() {
    return order.writeBusy || core().state.offline;
  }

  function updateAllUi() {
    var locked = isWriteLocked();
    var a = act();
    ui().renderMenuItems(order.menu, locked, a.onMenuItemClick);
    ui().renderBill(order.bill, order.perms, locked, {
      onLineTap: a.onLineTap,
      onInc: a.onLineInc,
      onReduce: function (ln) { a.startReduceLine(ln); },
      onSetQty: a.onLineSetQty,
      onNote: a.onLineNote,
      onDelete: function (ln) { a.startDeleteLine(ln); },
      onPay: function () { if (window.__kazukoPay) window.__kazukoPay.startPayment(); }
    });
    updateBottomBar();
  }

  function updateBottomBar() {
    var bill = order.bill;
    var parentCount = 0;
    if (bill && bill.lines) {
      for (var i = 0; i < bill.lines.length; i++) {
        if (!bill.lines[i].isComboChild) parentCount++;
      }
    }
    el('tab-bill').textContent = 'Món đã gọi (' + parentCount + ')';
    el('tab-bill').classList.toggle('active', order.mobileTab === 'bill');
    el('tab-menu').classList.toggle('active', order.mobileTab === 'menu');
    el('pane-bill').classList.toggle('pane-hidden-mobile', order.mobileTab !== 'bill');
    el('pane-menu').classList.toggle('pane-hidden-mobile', order.mobileTab !== 'menu');

    var btnK = el('btn-send-kitchen');
    var pCount = (bill && bill.kitchenEnabled) ? (bill.pendingCount || 0) : 0;
    btnK.textContent = pCount > 0 ? ('Gửi bếp (' + pCount + ')') : 'Gửi bếp';
    btnK.classList.toggle('has-pending', pCount > 0);
    btnK.disabled = isWriteLocked() || !bill;
    el('btn-order-back').disabled = isWriteLocked();
  }

  function setMobileTab(tab) {
    order.mobileTab = tab;
    updateBottomBar();
  }

  async function postWrite(url, payload, onDone, existingReqId) {
    if (order.writeBusy) return;
    var reqId = existingReqId || core().newReqId();
    var bodyStr = typeof payload === 'string' ? payload : JSON.stringify(payload || {});

    order.writeBusy = true;
    order.pendingWrite = { url: url, body: bodyStr, reqId: reqId, onDone: onDone };
    updateAllUi();

    try {
      var res = await core().apiFetch(url, {
        method: 'POST',
        headers: { 'X-Req-Id': reqId },
        body: bodyStr
      });
      order.pendingWrite = null;
      order.writeBusy = false;
      if (res.handled) {
        updateAllUi();
        return;
      }
      if (onDone) onDone(res.json || { ok: false, data: null, message: 'Lỗi phản hồi máy chủ.' });
      updateAllUi();
    } catch (err) {
      // Mất mạng: giữ nguyên pendingWrite với đúng X-Req-Id cũ để tự gửi lại khi nối lại mạng.
      order.writeBusy = false;
      updateAllUi();
    }
  }

  function retryPendingWriteIfAny() {
    if (!order.pendingWrite || order.writeBusy || core().state.offline) return;
    var pw = order.pendingWrite;
    postWrite(pw.url, pw.body, pw.onDone, pw.reqId);
  }

  function handleClosedOrLocked(json) {
    if (!json || json.ok) return false;
    var d = json.data || {};
    if (d.billClosed || d.lockedByOther) {
      exitOrderState();
      core().showView('map');
      core().startMapRefresh();
      core().loadTablesOnly();
      core().showModal(json.message || 'Hóa đơn không còn mở.');
      return true;
    }
    return false;
  }

  function applyBillPayload(payload) {
    if (!payload) return;
    if (payload.table) order.tableInfo = payload.table;
    if (payload.permissions) order.perms = payload.permissions;
    if (payload.bill) {
      order.bill = payload.bill;
      order.tableId = payload.bill.tableId || (payload.table && payload.table.id) || order.tableId;
    }
    if (payload.promotionWarning) {
      core().showModal(payload.promotionWarning);
    }
  }

  function isInOrderFlow() {
    var v = core().state.currentView;
    return v === 'order' || v === 'pay';
  }

  function startRenewTimer() {
    stopRenewTimer();
    order.renewTimer = window.setInterval(function () {
      if (!order.tableId || document.hidden || core().state.offline || !isInOrderFlow()) return;
      core().apiFetch('/api/table/renew', {
        method: 'POST',
        body: JSON.stringify({ tableId: order.tableId })
      }).then(function (res) {
        if (res && !res.handled && res.json && !res.json.ok) {
          handleClosedOrLocked(res.json);
        }
      }).catch(function () {});
    }, 30000);
  }

  function stopRenewTimer() {
    if (order.renewTimer) {
      window.clearInterval(order.renewTimer);
      order.renewTimer = null;
    }
  }

  function exitOrderState() {
    stopRenewTimer();
    order.tableId = '';
    order.tableInfo = null;
    order.bill = null;
    order.pendingWrite = null;
    ui().closeDialog();
    if (window.__kazukoPay && window.__kazukoPay.reset) {
      window.__kazukoPay.reset();
    }
  }

  async function loadMenuForTable(tableId) {
    try {
      var qs = tableId ? ('?tableId=' + encodeURIComponent(tableId)) : '';
      var res = await core().apiFetch('/api/menu' + qs);
      if (res.handled || !res.json || !res.json.ok) return;
      var d = res.json.data || {};
      order.menu.groups = d.groups || [];
      order.menu.items = d.items || [];
      order.menu.units = d.units || [];
      order.menu.canViewPrice = !!d.canViewPrice;
      order.menu.canEditUnitPrice = !!d.canEditUnitPrice;
      order.menu.tableId = tableId || '';
      var onGroupSelect = function (gid) {
        order.menu.selectedGroupId = gid;
        ui().renderMenuGroups(order.menu.groups, gid, onGroupSelect);
        ui().renderMenuItems(order.menu, isWriteLocked(), act().onMenuItemClick);
      };
      ui().renderMenuGroups(order.menu.groups, order.menu.selectedGroupId, onGroupSelect);
      ui().renderMenuItems(order.menu, isWriteLocked(), act().onMenuItemClick);
    } catch (e) {}
  }

  async function ensureQuickNotes() {
    if (order.quickNotes !== null) return order.quickNotes;
    try {
      var res = await core().apiFetch('/api/notes');
      if (!res.handled && res.json && res.json.ok) {
        order.quickNotes = res.json.data || [];
        return order.quickNotes;
      }
    } catch (e) {}
    return [];
  }

  function enterOrderView(payload, preferMenu) {
    applyBillPayload(payload);
    order.mobileTab = preferMenu ? 'menu' : 'bill';
    order.menu.selectedGroupId = '';
    order.menu.search = '';
    order.menu.flashItemId = '';
    var sInp = el('menu-search');
    if (sInp) sInp.value = '';
    var sClr = el('btn-menu-clear');
    if (sClr) sClr.classList.add('hidden');
    core().showView('order');
    updateAllUi();
    startRenewTimer();
    loadMenuForTable(order.tableId);
  }

  function onTableClick(table) {
    if (!table || !table.id || isWriteLocked()) return;
    postWrite('/api/table/select', { tableId: table.id }, function (json) {
      if (!json.ok) {
        core().showModal(json.message || 'Không chọn được bàn.');
        return;
      }
      var d = json.data || {};
      if (d.bill) {
        enterOrderView(d, false);
        return;
      }
      var tName = (d.table && d.table.name) || table.name || '';
      ui().showConfirm('Mở bàn', 'Mở bàn ' + tName + '?', [
        { label: 'Hủy', onClick: ui().closeDialog },
        {
          label: 'Mở bàn',
          cls: 'btn-primary',
          onClick: function () {
            ui().closeDialog();
            doOpenTable(table.id, false);
          }
        }
      ]);
    });
  }

  function doOpenTable(tableId, confirmRepair) {
    postWrite('/api/table/open', { tableId: tableId, confirmRepair: !!confirmRepair }, function (json) {
      if (!json.ok) {
        if (json.data && json.data.needsConfirm) {
          ui().showConfirm('Xác nhận mở bàn', json.message || 'Bàn đang sửa chữa. Vẫn mở bàn?', [
            { label: 'Hủy', onClick: ui().closeDialog },
            {
              label: 'Vẫn mở bàn',
              cls: 'btn-primary',
              onClick: function () {
                ui().closeDialog();
                doOpenTable(tableId, true);
              }
            }
          ]);
          return;
        }
        core().showModal(json.message || 'Không mở được bàn.');
        return;
      }
      var d = json.data || {};
      var hasLines = d.bill && d.bill.lines && d.bill.lines.length > 0;
      enterOrderView(d, !hasLines);
    });
  }

  function requestBackToMap() {
    if (isWriteLocked()) return;
    var bill = order.bill;
    if (bill && bill.kitchenEnabled && bill.pendingCount > 0) {
      ui().showConfirm(
        'Chưa gửi bếp',
        'Còn ' + bill.pendingCount + ' món chưa gửi bếp. Gửi luôn không?',
        [
          { label: 'Gửi bếp', cls: 'btn-primary', onClick: function () { ui().closeDialog(); act().doSendKitchen(true); } },
          { label: 'Để sau', onClick: function () { ui().closeDialog(); leaveAndReturnToMap(); } },
          { label: 'Ở lại', onClick: ui().closeDialog }
        ]);
      return;
    }
    leaveAndReturnToMap();
  }

  function leaveAndReturnToMap() {
    var tid = order.tableId;
    exitOrderState();
    core().showView('map');
    core().startMapRefresh();
    if (tid && !core().state.offline) {
      core().apiFetch('/api/table/leave', {
        method: 'POST',
        body: JSON.stringify({ tableId: tid })
      }).then(function () {
        core().loadTablesOnly();
      }).catch(function () {});
    } else {
      core().loadTablesOnly();
    }
  }

  async function reselectOnVisible() {
    if (!order.tableId || !isInOrderFlow() || core().state.offline) return;
    try {
      var res = await core().apiFetch('/api/table/select', {
        method: 'POST',
        body: JSON.stringify({ tableId: order.tableId })
      });
      if (res.handled) return;
      var json = res.json || {};
      if (!json.ok) {
        exitOrderState();
        core().showView('map');
        core().startMapRefresh();
        core().loadTablesOnly();
        core().showModal(json.message || 'Không thể tiếp tục thao tác trên bàn này.');
        return;
      }
      var d = json.data || {};
      if (!d.bill) {
        exitOrderState();
        core().showView('map');
        core().startMapRefresh();
        core().loadTablesOnly();
        core().showModal('Hóa đơn này đã thanh toán, không thể thay đổi');
        return;
      }
      applyBillPayload(d);
      updateAllUi();
      startRenewTimer();
    } catch (e) {}
  }

  function bindOrderEvents() {
    el('btn-order-back').addEventListener('click', requestBackToMap);
    el('btn-order-guests').addEventListener('click', function () { act().onGuestsClick(); });
    var moreBtn = el('btn-order-more');
    if (moreBtn) moreBtn.addEventListener('click', function () { if (window.__kazukoTransfer) window.__kazukoTransfer.openMoreMenu(); });
    el('tab-bill').addEventListener('click', function () { setMobileTab('bill'); });
    el('tab-menu').addEventListener('click', function () { setMobileTab('menu'); });
    el('btn-send-kitchen').addEventListener('click', function () { act().doSendKitchen(false); });

    var searchInp = el('menu-search');
    var clearBtn = el('btn-menu-clear');
    searchInp.addEventListener('input', function () {
      order.menu.search = searchInp.value || '';
      clearBtn.classList.toggle('hidden', !order.menu.search);
      ui().renderMenuItems(order.menu, isWriteLocked(), act().onMenuItemClick);
    });
    clearBtn.addEventListener('click', function () {
      searchInp.value = '';
      order.menu.search = '';
      clearBtn.classList.add('hidden');
      ui().renderMenuItems(order.menu, isWriteLocked(), act().onMenuItemClick);
    });

    document.addEventListener('visibilitychange', function () {
      if (document.hidden) {
        stopRenewTimer();
      } else if (isInOrderFlow() && order.tableId) {
        reselectOnVisible();
      }
    });
  }

  window.__kazukoOrderCtx = {
    order: order,
    isWriteLocked: isWriteLocked,
    postWrite: postWrite,
    handleClosedOrLocked: handleClosedOrLocked,
    applyBillPayload: applyBillPayload,
    ensureQuickNotes: ensureQuickNotes,
    exitOrderState: exitOrderState,
    leaveAndReturnToMap: leaveAndReturnToMap,
    loadMenuForTable: loadMenuForTable,
    startRenewTimer: startRenewTimer,
    updateAllUi: updateAllUi
  };

  window.__kazukoOrder = {
    onTableClick: onTableClick,
    onOfflineChange: function (isOff) {
      updateAllUi();
      if (window.__kazukoPay && window.__kazukoPay.onOfflineChange) {
        window.__kazukoPay.onOfflineChange(isOff);
      }
      if (!isOff) {
        if (order.pendingWrite) {
          retryPendingWriteIfAny();
        } else if (isInOrderFlow() && order.tableId) {
          reselectOnVisible();
        }
      }
    },
    onSessionEnded: function () {
      exitOrderState();
    }
  };

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', bindOrderEvents);
  } else {
    bindOrderEvents();
  }
})();
";
    }
}
