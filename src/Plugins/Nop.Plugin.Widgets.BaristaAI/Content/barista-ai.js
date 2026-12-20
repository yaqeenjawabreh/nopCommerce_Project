/* Barista AI chat widget – Hail & Bean */
(function () {
  'use strict';

  function init() {
    var root = document.getElementById('barista-ai');
    if (!root || root.dataset.ready) return;
    root.dataset.ready = '1';

    var askUrl = root.dataset.askUrl;
    var productId = parseInt(root.dataset.productId || '0', 10) || 0;
    var texts = {};
    var starters = [];
    try { texts = JSON.parse(root.dataset.texts || '{}'); } catch (e) { texts = {}; }
    try { starters = JSON.parse(root.dataset.starters || '[]'); } catch (e) { starters = []; }

    var launcher = root.querySelector('.barista-ai__launcher');
    var panel = root.querySelector('.barista-ai__panel');
    var list = root.querySelector('.barista-ai__messages');
    var chips = root.querySelector('.barista-ai__suggestions');
    var form = root.querySelector('.barista-ai__form');
    var input = root.querySelector('.barista-ai__input');
    var sendBtn = root.querySelector('.barista-ai__send');
    var STORAGE_KEY = 'barista-ai-chat-v2-' + root.dataset.chatScope;
    var busy = false;

    // conversation state: [{role:'user'|'assistant', text, products:[], suggestions:[]}]
    var state = load();

    function load() {
      try {
        var raw = window.sessionStorage.getItem(STORAGE_KEY);
        var data = raw ? JSON.parse(raw) : null;
        return data && Array.isArray(data.messages) ? data : { messages: [] };
      } catch (e) { return { messages: [] }; }
    }

    function save() {
      try {
        state.messages = state.messages.slice(-30);
        window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify({ messages: state.messages.filter(function (m) { return !m.private; }) }));
      } catch (e) { /* storage not available */ }
    }

    function token() {
      var el = root.querySelector('input[name="__RequestVerificationToken"]') || document.querySelector('input[name="__RequestVerificationToken"]');
      return el ? el.value : '';
    }

    function escapeHtml(s) {
      return String(s || '').replace(/[&<>"']/g, function (c) {
        return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
      });
    }

    function inline(s) {
      return escapeHtml(s).replace(/\*\*(.+?)\*\*/g, '<b>$1</b>');
    }

    function render(text) {
      var lines = String(text || '').split(/\r?\n/);
      var html = '';
      var inList = false;
      lines.forEach(function (line) {
        var trimmed = line.trim();
        var bullet = /^([-•*]|\d+[.)])\s+/.exec(trimmed);
        if (bullet) {
          if (!inList) { html += '<ul>'; inList = true; }
          html += '<li>' + inline(trimmed.slice(bullet[0].length)) + '</li>';
        } else {
          if (inList) { html += '</ul>'; inList = false; }
          if (trimmed) html += '<p>' + inline(trimmed) + '</p>';
        }
      });
      if (inList) html += '</ul>';
      return html;
    }

    function scrollDown() {
      list.scrollTop = list.scrollHeight;
    }

    function addBubble(role, text) {
      var row = document.createElement('div');
      row.className = 'barista-ai__msg barista-ai__msg--' + (role === 'user' ? 'user' : 'bot');
      var bubble = document.createElement('div');
      bubble.className = 'barista-ai__bubble';
      bubble.setAttribute('dir', 'auto');
      bubble.innerHTML = render(text);
      row.appendChild(bubble);
      list.appendChild(row);
      return row;
    }

    function addProducts(products) {
      if (!products || !products.length) return;
      var wrap = document.createElement('div');
      wrap.className = 'barista-ai__products';
      products.forEach(function (p) {
        var card = document.createElement('div');
        card.className = 'barista-ai__card';
        var old = p.oldPrice ? '<bdi class="barista-ai__card-old">' + escapeHtml(p.oldPrice) + '</bdi>' : '';
        var button = p.addToCartUrl
          ? '<button type="button" class="barista-ai__card-btn" data-url="' + escapeHtml(p.addToCartUrl) + '">' + escapeHtml(texts.addToCart) + '</button>'
          : '<a class="barista-ai__card-btn barista-ai__card-btn--ghost" href="' + escapeHtml(p.url) + '">' + escapeHtml(p.inStock ? texts.view : texts.outOfStock) + '</a>';
        card.innerHTML =
          '<a class="barista-ai__card-img" href="' + escapeHtml(p.url) + '">' +
            (p.imageUrl ? '<img src="' + escapeHtml(p.imageUrl) + '" alt="' + escapeHtml(p.name) + '" loading="lazy" />' : '') +
          '</a>' +
          '<div class="barista-ai__card-body">' +
            '<a class="barista-ai__card-name" dir="auto" href="' + escapeHtml(p.url) + '" title="' + escapeHtml(p.name) + '">' + escapeHtml(p.name) + '</a>' +
            '<div class="barista-ai__card-price"><bdi>' + escapeHtml(p.price) + '</bdi>' + old + '</div>' +
            button +
          '</div>';
        wrap.appendChild(card);
      });
      list.appendChild(wrap);
    }

    function setSuggestions(items) {
      chips.innerHTML = '';
      (items || []).slice(0, 4).forEach(function (text) {
        var chip = document.createElement('button');
        chip.type = 'button';
        chip.className = 'barista-ai__chip';
        chip.setAttribute('dir', 'auto');
        chip.textContent = text;
        chip.addEventListener('click', function () { send(text); });
        chips.appendChild(chip);
      });
    }

    function renderAll() {
      list.innerHTML = '';
      addBubble('assistant', texts.welcome);
      state.messages.forEach(function (m) {
        addBubble(m.role, m.text);
        if (m.role === 'assistant') addProducts(m.products);
      });
      var last = state.messages[state.messages.length - 1];
      setSuggestions(last && last.role === 'assistant' && last.suggestions && last.suggestions.length ? last.suggestions : (state.messages.length ? [] : starters));
      scrollDown();
    }

    function showTyping() {
      var row = document.createElement('div');
      row.className = 'barista-ai__msg barista-ai__msg--bot barista-ai__typing-row';
      row.innerHTML = '<div class="barista-ai__bubble barista-ai__typing" aria-label="' + escapeHtml(texts.typing) + '"><span></span><span></span><span></span></div>';
      list.appendChild(row);
      scrollDown();
      return row;
    }

    function setBusy(value) {
      busy = value;
      sendBtn.disabled = value;
    }

    function send(text) {
      text = (text || '').trim();
      if (!text || busy) return;

      var history = state.messages.filter(function (m) { return !m.private; }).slice(-10).map(function (m) { return { role: m.role, text: m.text }; });
      var question = { role: 'user', text: text };
      state.messages.push(question);
      addBubble('user', text);
      setSuggestions([]);
      input.value = '';
      autosize();
      setBusy(true);
      var typing = showTyping();

      fetch(askUrl, {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token(), 'X-Requested-With': 'XMLHttpRequest' },
        body: JSON.stringify({ message: text, productId: productId, history: history })
      })
        .then(function (r) {
          if (!r.ok) throw new Error('HTTP ' + r.status);
          return r.json();
        })
        .then(function (data) {
          var reply = (data && (data.Reply || data.reply)) || texts.error;
          var products = ((data && (data.Products || data.products)) || []).map(normalizeProduct);
          var suggestions = (data && (data.Suggestions || data.suggestions)) || [];
          typing.remove();
          var personal = (data.Engine || data.engine) === 'Account';
          question.private = personal;
          state.messages.push({ role: 'assistant', text: reply, products: products, suggestions: suggestions, private: personal });
          save();
          addBubble('assistant', reply);
          addProducts(products);
          setSuggestions(suggestions);
          scrollDown();
        })
        .catch(function () {
          typing.remove();
          addBubble('assistant', texts.error);
          scrollDown();
        })
        .finally(function () {
          setBusy(false);
          input.focus();
        });
    }

    function normalizeProduct(p) {
      return {
        id: p.Id || p.id,
        name: p.Name || p.name,
        price: p.Price || p.price,
        oldPrice: p.OldPrice || p.oldPrice,
        url: p.Url || p.url,
        imageUrl: p.ImageUrl || p.imageUrl,
        inStock: p.InStock !== undefined ? p.InStock : p.inStock,
        addToCartUrl: p.AddToCartUrl || p.addToCartUrl
      };
    }

    function addToCart(button) {
      var url = button.getAttribute('data-url');
      if (!url || button.disabled) return;
      button.disabled = true;

      var done = function () {
        button.classList.add('is-done');
        button.textContent = texts.added;
      };

      if (window.AjaxCart && typeof window.AjaxCart.addproducttocart_catalog === 'function' && window.AjaxCart.loadWaiting === false) {
        window.AjaxCart.addproducttocart_catalog(url);
        done();
        return;
      }

      var body = new URLSearchParams();
      body.append('__RequestVerificationToken', token());
      fetch(url, { method: 'POST', credentials: 'same-origin', body: body, headers: { 'X-Requested-With': 'XMLHttpRequest' } })
        .then(function (r) { return r.json(); })
        .then(function (data) {
          if (data && data.redirect) { window.location.href = data.redirect; return; }
          if (data && data.success) {
            done();
            if (data.updatetopcartsectionhtml) {
              var qty = document.querySelector('.header-links .cart-qty');
              if (qty) qty.innerHTML = data.updatetopcartsectionhtml;
            }
          } else {
            button.disabled = false;
          }
        })
        .catch(function () { button.disabled = false; });
    }

    function autosize() {
      input.style.height = 'auto';
      input.style.height = Math.min(input.scrollHeight, 120) + 'px';
      input.style.overflowY = input.scrollHeight > 120 ? 'auto' : 'hidden';
    }

    function open() {
      root.classList.add('is-open');
      panel.hidden = false;
      launcher.setAttribute('aria-expanded', 'true');
      renderAll();
      setTimeout(function () { input.focus(); }, 50);
    }

    function close() {
      root.classList.remove('is-open');
      panel.hidden = true;
      launcher.setAttribute('aria-expanded', 'false');
      launcher.focus();
    }

    launcher.addEventListener('click', open);
    root.querySelector('.barista-ai__close').addEventListener('click', close);
    root.querySelector('.barista-ai__clear').addEventListener('click', function () {
      state = { messages: [] };
      save();
      renderAll();
      input.focus();
    });

    form.addEventListener('submit', function (e) {
      e.preventDefault();
      send(input.value);
    });

    input.addEventListener('keydown', function (e) {
      if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
        e.preventDefault();
        send(input.value);
      }
    });
    input.addEventListener('input', autosize);

    panel.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') close();
    });

    list.addEventListener('click', function (e) {
      var button = e.target.closest('.barista-ai__card-btn[data-url]');
      if (button) addToCart(button);
    });
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
  else init();
})();
