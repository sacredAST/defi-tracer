(function () {
  'use strict';

  function fmtUsd(v) {
    if (v == null || isNaN(v)) return '—';
    const abs = Math.abs(v);
    if (abs >= 1e9) return '$' + (v / 1e9).toFixed(2) + 'B';
    if (abs >= 1e6) return '$' + (v / 1e6).toFixed(2) + 'M';
    if (abs >= 1e3) return '$' + (v / 1e3).toFixed(2) + 'K';
    return '$' + v.toFixed(0);
  }

  function fmtPct(v) {
    if (v == null || isNaN(v)) return '—';
    const sign = v > 0 ? '+' : '';
    return sign + v.toFixed(2) + '%';
  }

  function fmtCount(v) {
    if (v == null) return '—';
    return v.toLocaleString();
  }

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text != null) node.textContent = text;
    return node;
  }

  async function loadJson(path) {
    const res = await fetch(path, { cache: 'no-store' });
    if (!res.ok) throw new Error(`Failed to load ${path}: ${res.status}`);
    return res.json();
  }

  function chainList(protocol) {
    return Array.isArray(protocol.chains) ? protocol.chains : [];
  }

  function chainsSummary(protocol) {
    const list = chainList(protocol);
    const shown = list.slice(0, 4).join(', ');
    return list.length > 4 ? `${shown} +${list.length - 4} more` : shown;
  }

  // ---- Export (same column names and order as the desktop app's ChainExportRow/ProtocolExportRow) ----

  function toChainExportRows(rows) {
    return rows.map((r) => ({ Name: r.name, Symbol: r.symbol ?? null, TvlUsd: r.tvl }));
  }

  function toProtocolExportRows(rows) {
    return rows.map((r) => ({
      Name: r.name,
      Category: r.category ?? null,
      TvlUsd: r.tvl,
      Change1dPct: r.change1d ?? null,
      Change7dPct: r.change7d ?? null,
      Chains: chainList(r).join(', '),
    }));
  }

  function csvCell(value) {
    if (value == null) return '';
    const text = String(value);
    return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
  }

  function toCsv(records) {
    if (!records.length) return '';
    const headers = Object.keys(records[0]);
    const lines = [headers.map(csvCell).join(',')];
    for (const record of records) {
      lines.push(headers.map((h) => csvCell(record[h])).join(','));
    }
    return lines.join('\r\n') + '\r\n';
  }

  function timestamp() {
    const d = new Date();
    const pad = (n) => String(n).padStart(2, '0');
    return `${d.getFullYear()}${pad(d.getMonth() + 1)}${pad(d.getDate())}-${pad(d.getHours())}${pad(d.getMinutes())}${pad(d.getSeconds())}`;
  }

  function download(filename, content, mime) {
    const url = URL.createObjectURL(new Blob([content], { type: mime }));
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  function exportRows(kind, records, format) {
    const name = `cptrace-${kind}-${timestamp()}.${format}`;
    if (format === 'csv') {
      download(name, toCsv(records), 'text/csv;charset=utf-8');
    } else {
      download(name, JSON.stringify(records, null, 2), 'application/json');
    }
  }

  // ---- Sorting (ascending-first-then-toggle, matching the desktop app's ColumnSorter) ----

  function makeSortState() {
    return { field: null, dir: 'asc' };
  }

  function applySort(rows, state, type) {
    if (!state.field) return rows;
    const sorted = rows.slice().sort((a, b) => {
      const av = a[state.field];
      const bv = b[state.field];
      if (av == null && bv == null) return 0;
      if (av == null) return 1;
      if (bv == null) return -1;
      if (type === 'num') return av - bv;
      return String(av).localeCompare(String(bv));
    });
    if (state.dir === 'desc') sorted.reverse();
    return sorted;
  }

  function wireSortableHeaders(tableId, state, onChange) {
    const table = document.getElementById(tableId);
    const headers = table.querySelectorAll('th.sortable');
    headers.forEach((th) => {
      th.addEventListener('click', () => {
        const field = th.dataset.field;
        state.dir = state.field === field && state.dir === 'asc' ? 'desc' : 'asc';
        state.field = field;
        headers.forEach((h) => {
          h.querySelector('.sort-arrow')?.remove();
        });
        const arrow = el('span', 'sort-arrow', state.dir === 'asc' ? '▲' : '▼');
        th.appendChild(arrow);
        onChange();
      });
    });
  }

  // ---- Detail modal ----

  const overlay = document.getElementById('detail-overlay');
  const closeBtn = document.getElementById('detail-close');

  function closeModal() {
    overlay.hidden = true;
  }

  closeBtn.addEventListener('click', closeModal);
  overlay.addEventListener('click', (e) => {
    if (e.target === overlay) closeModal();
  });
  document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && !overlay.hidden) closeModal();
  });

  function drawLineChart(canvas, points) {
    const ctx = canvas.getContext('2d');
    const dpr = window.devicePixelRatio || 1;
    const rect = canvas.getBoundingClientRect();
    canvas.width = rect.width * dpr;
    canvas.height = rect.height * dpr;
    ctx.scale(dpr, dpr);
    ctx.clearRect(0, 0, rect.width, rect.height);

    if (!points.length) return;

    const padL = 56;
    const padR = 12;
    const padT = 12;
    const padB = 24;
    const w = rect.width - padL - padR;
    const h = rect.height - padT - padB;

    const xs = points.map((p) => p.t);
    const ys = points.map((p) => p.v);
    const minX = Math.min(...xs);
    const maxX = Math.max(...xs);
    const minY = Math.min(...ys, 0);
    const maxY = Math.max(...ys) * 1.05 || 1;

    const x = (t) => padL + ((t - minX) / (maxX - minX || 1)) * w;
    const y = (v) => padT + h - ((v - minY) / (maxY - minY || 1)) * h;

    const styles = getComputedStyle(document.documentElement);
    const accent = styles.getPropertyValue('--accent').trim() || '#2b98f0';
    const border = styles.getPropertyValue('--border').trim() || '#333';
    const fgMuted = styles.getPropertyValue('--fg-muted').trim() || '#888';

    // gridlines + y labels
    ctx.strokeStyle = border;
    ctx.fillStyle = fgMuted;
    ctx.font = '11px Inter, sans-serif';
    ctx.lineWidth = 1;
    const ticks = 4;
    for (let i = 0; i <= ticks; i++) {
      const v = minY + ((maxY - minY) * i) / ticks;
      const yy = y(v);
      ctx.beginPath();
      ctx.moveTo(padL, yy);
      ctx.lineTo(padL + w, yy);
      ctx.stroke();
      ctx.textAlign = 'right';
      ctx.textBaseline = 'middle';
      ctx.fillText(fmtUsd(v), padL - 8, yy);
    }

    // x labels (first/last date)
    ctx.textAlign = 'left';
    ctx.textBaseline = 'top';
    ctx.fillText(new Date(minX).toLocaleDateString(undefined, { month: 'short', year: '2-digit' }), padL, padT + h + 6);
    ctx.textAlign = 'right';
    ctx.fillText(new Date(maxX).toLocaleDateString(undefined, { month: 'short', year: '2-digit' }), padL + w, padT + h + 6);

    // line
    ctx.beginPath();
    points.forEach((p, i) => {
      const px = x(p.t);
      const py = y(p.v);
      if (i === 0) ctx.moveTo(px, py);
      else ctx.lineTo(px, py);
    });
    ctx.strokeStyle = accent;
    ctx.lineWidth = 2;
    ctx.stroke();

    // fill under line
    ctx.lineTo(x(points[points.length - 1].t), padT + h);
    ctx.lineTo(x(points[0].t), padT + h);
    ctx.closePath();
    ctx.fillStyle = accent + '22';
    ctx.fill();
  }

  async function openChainDetail(row) {
    document.getElementById('detail-title').textContent = row.name;
    document.getElementById('detail-subtitle').textContent = `${row.symbol || '—'} · ${fmtUsd(row.tvl)} TVL`;
    document.getElementById('detail-chart-status').textContent = 'Loading TVL history…';
    document.getElementById('detail-extra').replaceChildren();
    overlay.hidden = false;

    try {
      const res = await fetch('https://api.llama.fi/v2/historicalChainTvl/' + encodeURIComponent(row.name));
      if (!res.ok) throw new Error(`${res.status}`);
      const data = await res.json();
      const points = (Array.isArray(data) ? data : [])
        .map((p) => ({ t: p.date * 1000, v: p.tvl }))
        .sort((a, b) => a.t - b.t);
      if (!points.length) {
        document.getElementById('detail-chart-status').textContent = 'No historical TVL data available for this chain.';
        return;
      }
      drawLineChart(document.getElementById('detail-chart'), points);
      document.getElementById('detail-chart-status').textContent = '';
    } catch (err) {
      document.getElementById('detail-chart-status').textContent = 'Could not load TVL history.';
      console.error(err);
    }
  }

  async function openProtocolDetail(row) {
    document.getElementById('detail-title').textContent = row.name;
    document.getElementById('detail-subtitle').textContent = `${row.category || '—'} · ${fmtUsd(row.tvl)} TVL`;
    document.getElementById('detail-chart-status').textContent = 'Loading TVL history…';

    const extra = document.getElementById('detail-extra');
    extra.replaceChildren(
      detailRow('1D change', fmtPct(row.change1d)),
      detailRow('7D change', fmtPct(row.change7d)),
      detailRow('Chains', chainList(row).join(', ') || '—')
    );
    overlay.hidden = false;

    if (!row.slug) {
      document.getElementById('detail-chart-status').textContent = 'No slug available for this protocol — cannot load history.';
      return;
    }

    try {
      const res = await fetch('https://api.llama.fi/protocol/' + encodeURIComponent(row.slug));
      if (!res.ok) throw new Error(`${res.status}`);
      const data = await res.json();
      const series = Array.isArray(data.tvl) ? data.tvl : [];
      const points = series
        .map((p) => ({ t: p.date * 1000, v: p.totalLiquidityUSD ?? p.tvl }))
        .filter((p) => p.v != null)
        .sort((a, b) => a.t - b.t);
      if (!points.length) {
        document.getElementById('detail-chart-status').textContent = 'No historical TVL data available for this protocol.';
        return;
      }
      drawLineChart(document.getElementById('detail-chart'), points);
      document.getElementById('detail-chart-status').textContent = '';
    } catch (err) {
      document.getElementById('detail-chart-status').textContent = 'Could not load TVL history.';
      console.error(err);
    }
  }

  function detailRow(label, value) {
    const row = el('div', 'detail-row');
    row.append(el('span', 'muted', label), el('span', null, value));
    return row;
  }

  // ---- Rendering ----

  function renderSummary(meta) {
    document.getElementById('summary-sentence').textContent =
      `${fmtUsd(meta.totalTvl)} tracked across ${fmtCount(meta.chainsTracked)} chains, led by ${meta.topChain}.`;
    document.getElementById('fetched-at').textContent = new Date(meta.fetchedAt).toLocaleString(undefined, {
      dateStyle: 'medium',
      timeStyle: 'short',
    });
    document.getElementById('tile-total-tvl').textContent = fmtUsd(meta.totalTvl);
    document.getElementById('tile-chains-tracked').textContent = fmtCount(meta.chainsTracked);
    document.getElementById('tile-protocols-tracked').textContent = fmtCount(meta.protocolsTracked);
    document.getElementById('tile-top-chain').textContent = meta.topChain;
    document.getElementById('protocols-total-count').textContent = fmtCount(meta.protocolsTracked);
  }

  function renderChainsChart(chains) {
    const container = document.getElementById('chains-chart');
    const top = chains.slice(0, 12);
    const max = top.length ? top[0].tvl : 1;
    container.replaceChildren(
      ...top.map((r) => {
        const row = el('div', 'chart-row');
        row.title = `${r.name}: ${fmtUsd(r.tvl)}`;
        const label = el('div', 'chart-label', r.name);
        const track = el('div', 'chart-track');
        const bar = el('div', 'chart-bar');
        bar.style.width = Math.max(2, (r.tvl / max) * 100) + '%';
        track.appendChild(bar);
        const value = el('div', 'chart-value', fmtUsd(r.tvl));
        row.append(label, track, value);
        return row;
      })
    );
  }

  const chainsSort = makeSortState();
  const protocolsSort = makeSortState();

  // What each table currently shows (after search/category filter and sort) — exports use these,
  // so a download always matches the rows on screen, same as the desktop app.
  let shownChains = [];
  let shownProtocols = [];

  function renderChainsRows(chains, filterText) {
    const tbody = document.getElementById('chains-rows');
    const needle = (filterText || '').trim().toLowerCase();
    let rows = needle ? chains.filter((r) => r.name.toLowerCase().includes(needle)) : chains;
    rows = applySort(rows, chainsSort, chainsSort.field === 'tvl' ? 'num' : 'text');
    shownChains = rows;
    tbody.replaceChildren(
      ...rows.map((r) => {
        const tr = document.createElement('tr');
        tr.className = 'clickable-row';
        tr.append(
          el('td', 'name', r.name),
          el('td', 'muted', r.symbol || '—'),
          el('td', 'num', fmtUsd(r.tvl))
        );
        tr.addEventListener('click', () => openChainDetail(r));
        return tr;
      })
    );
  }

  function renderCategorySelect(protocols) {
    const select = document.getElementById('category-select');
    const cats = Array.from(new Set(protocols.map((p) => p.category).filter(Boolean))).sort();
    for (const c of cats) {
      const opt = document.createElement('option');
      opt.value = c;
      opt.textContent = c;
      select.appendChild(opt);
    }
  }

  function renderProtocolsRows(protocols, category) {
    const tbody = document.getElementById('protocols-rows');
    let rows = category ? protocols.filter((p) => p.category === category) : protocols;
    rows = applySort(rows, protocolsSort, ['tvl', 'change1d', 'change7d'].includes(protocolsSort.field) ? 'num' : 'text');
    shownProtocols = rows;
    tbody.replaceChildren(
      ...rows.map((r) => {
        const tr = document.createElement('tr');
        tr.className = 'clickable-row';
        const td1d = el('td', 'num ' + (r.change1d > 0 ? 'change-up' : r.change1d < 0 ? 'change-down' : ''), fmtPct(r.change1d));
        const td7d = el('td', 'num ' + (r.change7d > 0 ? 'change-up' : r.change7d < 0 ? 'change-down' : ''), fmtPct(r.change7d));
        const chainsText = chainsSummary(r);
        tr.append(
          el('td', 'name', r.name),
          el('td', 'muted', r.category || '—'),
          el('td', 'num', fmtUsd(r.tvl)),
          td1d,
          td7d,
          el('td', 'muted', chainsText)
        );
        tr.addEventListener('click', () => openProtocolDetail(r));
        return tr;
      })
    );
  }

  async function init() {
    try {
      const [meta, chains, protocols] = await Promise.all([
        loadJson('data/meta.json'),
        loadJson('data/chains.json'),
        loadJson('data/protocols.json'),
      ]);

      renderSummary(meta);
      renderChainsChart(chains);
      renderChainsRows(chains, '');
      renderCategorySelect(protocols);
      renderProtocolsRows(protocols, '');
      document.getElementById('protocols-total-tvl').textContent = fmtUsd(protocols.reduce((sum, p) => sum + (p.tvl || 0), 0));

      document.getElementById('chains-search').addEventListener('input', (e) => {
        renderChainsRows(chains, e.target.value);
      });
      document.getElementById('category-select').addEventListener('change', (e) => {
        renderProtocolsRows(protocols, e.target.value);
      });

      document.getElementById('chains-export-csv').addEventListener('click', () =>
        exportRows('chains', toChainExportRows(shownChains), 'csv'));
      document.getElementById('chains-export-json').addEventListener('click', () =>
        exportRows('chains', toChainExportRows(shownChains), 'json'));
      document.getElementById('protocols-export-csv').addEventListener('click', () =>
        exportRows('protocols', toProtocolExportRows(shownProtocols), 'csv'));
      document.getElementById('protocols-export-json').addEventListener('click', () =>
        exportRows('protocols', toProtocolExportRows(shownProtocols), 'json'));

      wireSortableHeaders('chains-table', chainsSort, () => {
        renderChainsRows(chains, document.getElementById('chains-search').value);
      });
      wireSortableHeaders('protocols-table', protocolsSort, () => {
        renderProtocolsRows(protocols, document.getElementById('category-select').value);
      });
    } catch (err) {
      document.getElementById('summary-sentence').textContent = 'Could not load data — see console for details.';
      console.error(err);
    }
  }

  document.addEventListener('DOMContentLoaded', init);
})();
