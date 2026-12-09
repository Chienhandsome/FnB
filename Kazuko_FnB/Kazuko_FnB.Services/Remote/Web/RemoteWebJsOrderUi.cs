namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// Phần dựng giao diện Thực đơn (nhóm, tìm không dấu, ảnh lazy-load) và danh sách dòng Bill (ES2017, Safari iOS 13+).
    /// </summary>
    internal static class RemoteWebJsOrderUi
    {
        public const string Script = @"
(function () {
  'use strict';

  function core() { return window.__kazukoCore; }
  function dlgs() { return window.__kazukoOrderDialogs; }
  function el(id) { return document.getElementById(id); }

  function foldVi(s) {
    if (!s) return '';
    var str = String(s).toLowerCase();
    if (str.normalize) {
      str = str.normalize('NFD').replace(/[\u0300-\u036f]/g, '');
    }
    return str.replace(/\u0111/g, 'd');
  }

  function collectDescendantGroupIds(groups, rootId) {
    if (!rootId) return null;
    var map = {};
    map[rootId] = true;
    var added = true;
    while (added) {
      added = false;
      for (var i = 0; i < groups.length; i++) {
        var g = groups[i];
        if (g.parentId && map[g.parentId] && !map[g.id]) {
          map[g.id] = true;
          added = true;
        }
      }
    }
    return map;
  }

  function renderMenuGroups(groups, selectedGroupId, onSelect) {
    var box = el('menu-groups');
    box.innerHTML = '';
    function makePill(id, name, imageId) {
      var btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'group-pill' + (id === selectedGroupId ? ' active' : '');
      if (imageId) {
        var img = document.createElement('img');
        img.className = 'group-thumb';
        img.loading = 'lazy';
        img.alt = '';
        img.src = '/api/img?id=' + encodeURIComponent(imageId);
        btn.appendChild(img);
      }
      var sp = document.createElement('span');
      sp.textContent = name;
      btn.appendChild(sp);
      btn.addEventListener('click', function () { onSelect(id); });
      box.appendChild(btn);
    }
    makePill('', 'Tất cả', '');
    for (var i = 0; i < groups.length; i++) {
      makePill(groups[i].id, groups[i].name || '', groups[i].imageId || '');
    }
  }

  function renderMenuItems(menuState, disabled, onItemClick) {
    var grid = el('menu-items');
    grid.innerHTML = '';
    var q = foldVi((menuState.search || '').trim());
    var allowedGroups = collectDescendantGroupIds(menuState.groups || [], menuState.selectedGroupId || '');
    var items = menuState.items || [];
    var canViewPrice = !!menuState.canViewPrice;
    var shown = 0;

    for (var i = 0; i < items.length; i++) {
      var it = items[i];
      if (allowedGroups && !allowedGroups[it.groupId]) continue;
      if (q) {
        if (foldVi(it.name).indexOf(q) < 0 && foldVi(it.code).indexOf(q) < 0) continue;
      }
      shown++;
      (function (item) {
        var card = document.createElement('button');
        card.type = 'button';
        card.className = 'menu-card'
          + (item.tempLocked ? ' card-locked' : '')
          + (menuState.flashItemId === item.id ? ' card-flash' : '');
        card.disabled = !!disabled;

        if (item.imageId) {
          var img = document.createElement('img');
          img.className = 'menu-card-img';
          img.loading = 'lazy';
          img.alt = '';
          img.src = '/api/img?id=' + encodeURIComponent(item.imageId);
          card.appendChild(img);
        }

        var nm = document.createElement('div');
        nm.className = 'menu-card-name';
        nm.textContent = item.name || '';
        card.appendChild(nm);

        if (item.isOpen) {
          var tg1 = document.createElement('span');
          tg1.className = 'menu-card-tag';
          tg1.textContent = 'Mặt hàng mở';
          card.appendChild(tg1);
        } else if (item.isComboOpen) {
          var tg2 = document.createElement('span');
          tg2.className = 'menu-card-tag';
          tg2.textContent = 'Chỉ tại quầy';
          card.appendChild(tg2);
        }

        var foot = document.createElement('div');
        foot.className = 'menu-card-foot';
        var pr = document.createElement('span');
        pr.className = 'menu-card-price';
        pr.textContent = canViewPrice ? core().formatMoney(item.price) : '—';
        var un = document.createElement('span');
        un.className = 'menu-card-unit';
        un.textContent = item.unitName || '';
        foot.appendChild(pr);
        foot.appendChild(un);
        card.appendChild(foot);

        card.addEventListener('click', function () { onItemClick(item, card); });
        grid.appendChild(card);
      })(it);
    }

    if (shown === 0) {
      var emp = document.createElement('div');
      emp.className = 'empty-state';
      emp.textContent = 'Không tìm thấy món phù hợp.';
      grid.appendChild(emp);
    }
  }

  function renderBill(bill, perms, disabled, handlers) {
    var canViewPrice = !!(perms && perms.canViewPrice);
    var canReduce = !!(perms && perms.canReduceOrDelete);
    var fmtQty = dlgs().formatQty;

    el('order-table-name').textContent = (bill && bill.tableName) || '';
    var metaParts = [];
    if (bill && bill.name) metaParts.push('#' + bill.name);
    if (bill && bill.startTime) metaParts.push('vào ' + bill.startTime);
    if (bill && bill.tempPrintCount > 0) metaParts.push('Đã in tạm tính');
    el('order-meta').textContent = metaParts.join(' · ');

    var guestsBtn = el('btn-order-guests');
    guestsBtn.textContent = ((bill && bill.guestCount) || 1) + ' khách';
    guestsBtn.disabled = !!disabled;

    el('order-head-total').textContent = (bill && canViewPrice) ? core().formatMoney(bill.tongCong) : '—';

    var lines = (bill && bill.lines) || [];
    var hasParentLine = false;
    for (var li = 0; li < lines.length; li++) {
      if (!lines[li].isComboChild) { hasParentLine = true; break; }
    }
    var canPayNow = !!(bill && perms && perms.canPay && hasParentLine);

    var moreBtn = el('btn-order-more');
    if (moreBtn) {
      var hasMore = !!(bill && perms && (perms.canMoveTable || perms.canMergeTable || canPayNow));
      moreBtn.classList.toggle('hidden', !hasMore);
      moreBtn.disabled = !!disabled || !hasMore;
    }

    var banner = el('bill-banner');
    if (bill && bill.billPromotionName && canViewPrice) {
      banner.textContent = 'KM: ' + bill.billPromotionName;
      banner.className = 'bill-banner bill-promo-tag';
    } else {
      banner.className = 'bill-banner hidden';
    }

    var linesBox = el('bill-lines');
    linesBox.innerHTML = '';
    if (lines.length === 0) {
      var emp = document.createElement('div');
      emp.className = 'empty-state';
      emp.textContent = 'Chưa có món nào. Bấm + Gọi món để thêm.';
      linesBox.appendChild(emp);
    } else {
      for (var i = 0; i < lines.length; i++) {
        (function (ln) {
          var card = document.createElement('div');
          var cls = 'line-card';
          if (ln.isComboChild) cls += ' line-child';
          else if (ln.isPromoGift) cls += ' line-gift';
          else if (ln.kitchenStatus === 'pending') cls += ' line-pending';
          card.className = cls;

          var top = document.createElement('div');
          top.className = 'line-top';
          var left = document.createElement('div');
          var nm = document.createElement('div');
          nm.className = 'line-name';
          nm.textContent = ln.isComboChild ? ('↳ ' + ln.itemName) : (ln.isPromoGift ? ('[KM] ' + ln.itemName) : ln.itemName);
          left.appendChild(nm);

          if (ln.note) {
            var nt = document.createElement('div');
            nt.className = 'line-note';
            nt.textContent = ln.note;
            left.appendChild(nt);
          }
          if (ln.promotionLabel && !ln.isPromoGift) {
            var pm = document.createElement('div');
            pm.className = 'line-promo';
            pm.textContent = 'KM: ' + ln.promotionLabel;
            left.appendChild(pm);
          }
          top.appendChild(left);

          if (bill.kitchenEnabled && ln.kitchenStatus && !ln.isComboChild) {
            var kb = document.createElement('span');
            if (ln.kitchenStatus === 'pending') {
              kb.className = 'kitchen-badge kb-pending';
              kb.textContent = (ln.pendingQty > 0 && ln.pendingQty < ln.qty)
                ? ('Chưa gửi bếp (' + fmtQty(ln.pendingQty) + ')')
                : 'Chưa gửi bếp';
            } else {
              kb.className = 'kitchen-badge kb-sent';
              kb.textContent = 'Đã gửi bếp';
            }
            top.appendChild(kb);
          }

          if (ln.editable && !disabled) {
            top.addEventListener('click', function () { handlers.onLineTap(ln); });
          }
          card.appendChild(top);

          var bot = document.createElement('div');
          bot.className = 'line-bottom';
          var step = document.createElement('div');
          step.className = 'qty-stepper';
          if (ln.editable) {
            var bMin = document.createElement('button');
            bMin.type = 'button';
            bMin.className = 'btn-step';
            bMin.textContent = '−';
            bMin.disabled = !!disabled || !canReduce || ln.qty <= 1;
            bMin.addEventListener('click', function () { handlers.onReduce(ln); });
            var qv = document.createElement('span');
            qv.className = 'qty-val';
            qv.textContent = fmtQty(ln.qty);
            var bPlus = document.createElement('button');
            bPlus.type = 'button';
            bPlus.className = 'btn-step';
            bPlus.textContent = '+';
            bPlus.disabled = !!disabled;
            bPlus.addEventListener('click', function () { handlers.onInc(ln); });
            step.appendChild(bMin);
            step.appendChild(qv);
            step.appendChild(bPlus);
          } else {
            var qRo = document.createElement('span');
            qRo.className = 'qty-val';
            qRo.textContent = 'SL: ' + fmtQty(ln.qty);
            step.appendChild(qRo);
          }
          bot.appendChild(step);

          var amtBox = document.createElement('div');
          amtBox.className = 'line-amount-box';
          var amt = document.createElement('div');
          amt.className = 'line-amount';
          amt.textContent = canViewPrice ? core().formatMoney(ln.amount) : '—';
          amtBox.appendChild(amt);
          if (canViewPrice && ln.unitPrice !== null && ln.unitPrice !== undefined && !ln.isComboChild) {
            var up = document.createElement('div');
            up.className = 'line-unit-price';
            up.textContent = core().formatMoney(ln.unitPrice) + (ln.discountRate > 0 ? (' (-' + fmtQty(ln.discountRate) + '%)') : '');
            amtBox.appendChild(up);
          }
          if (ln.editable && !disabled) {
            amtBox.addEventListener('click', function () { handlers.onLineTap(ln); });
          }
          bot.appendChild(amtBox);
          card.appendChild(bot);
          linesBox.appendChild(card);
        })(lines[i]);
      }
    }

    renderTotals(bill, canViewPrice, canPayNow, disabled, handlers);
  }

  function renderTotals(bill, canViewPrice, canPayNow, disabled, handlers) {
    var box = el('bill-totals');
    box.innerHTML = '';
    function addRow(label, valText, isGrand) {
      var r = document.createElement('div');
      r.className = 'total-row' + (isGrand ? ' total-grand' : '');
      var s1 = document.createElement('span');
      s1.textContent = label;
      var s2 = document.createElement('span');
      s2.textContent = valText;
      r.appendChild(s1);
      r.appendChild(s2);
      box.appendChild(r);
    }
    if (!bill || !canViewPrice) {
      addRow('Tổng cộng', '—', true);
      return;
    }
    if (bill.tienGiamGia > 0) addRow('Giảm giá', '-' + core().formatMoney(bill.tienGiamGia), false);
    if (bill.phiDichVu > 0) addRow('Phí dịch vụ', core().formatMoney(bill.phiDichVu), false);
    if (bill.tienThue > 0) addRow('Thuế', core().formatMoney(bill.tienThue), false);
    addRow('Tổng cộng', core().formatMoney(bill.tongCong), true);

    if (canPayNow && handlers && handlers.onPay) {
      var btnPay = document.createElement('button');
      btnPay.type = 'button';
      btnPay.className = 'btn btn-primary btn-full btn-pay-bill';
      btnPay.textContent = 'Thanh toán';
      btnPay.disabled = !!disabled;
      btnPay.addEventListener('click', function () { handlers.onPay(); });
      box.appendChild(btnPay);
    }
  }

  window.__kazukoOrderUi = {
    formatQty: function (v) { return dlgs().formatQty(v); },
    showToast: function (m) { dlgs().showToast(m); },
    openDialog: function (o) { dlgs().openDialog(o); },
    setDialogError: function (e, t) { dlgs().setDialogError(e, t); },
    closeDialog: function () { dlgs().closeDialog(); },
    showConfirm: function (t, m, b) { dlgs().showConfirm(t, m, b); },
    showGuestsDialog: function (g, s) { dlgs().showGuestsDialog(g, s); },
    showOpenItemDialog: function (i, u, s) { dlgs().showOpenItemDialog(i, u, s); },
    showPricePromptDialog: function (i, s) { dlgs().showPricePromptDialog(i, s); },
    showLineActionsDialog: function (l, p, h) { dlgs().showLineActionsDialog(l, p, h); },
    showSetQtyDialog: function (l, s) { dlgs().showSetQtyDialog(l, s); },
    showNoteDialog: function (l, n, s) { dlgs().showNoteDialog(l, n, s); },
    showPasswordDialog: function (t, e, s) { dlgs().showPasswordDialog(t, e, s); },
    showReasonDialog: function (t, e, s) { dlgs().showReasonDialog(t, e, s); },
    renderMenuGroups: renderMenuGroups,
    renderMenuItems: renderMenuItems,
    renderBill: renderBill
  };
})();
";
    }
}
