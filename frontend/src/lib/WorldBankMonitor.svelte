<!-- WorldBankMonitor.svelte -->
<script>
  import { onMount, onDestroy } from 'svelte';

  const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5081';

  let view = 'resumen';
  let onlyActiveAlerts = true;
  let runsLimit = 20;

  let healthy = false;
  let checkingHealth = true;
  let loading = false;
  let errorMsg = '';
  let feedbackMsg = '';

  let summary = null;
  let alerts = [];
  let runs = [];
  let rules = [];

  let pollTimer = null;

  $: statusVerdict = (() => {
    if (!summary) {
      return { tone: 'neutral', headline: 'Estado pendiente', subline: 'Verificando salud del pipeline' };
    }
    if (summary.estadoGeneral === 'CRITICA') {
      return {
        tone: 'critica',
        headline: `Intervención requerida (${summary.alertasCriticas} crítica${summary.alertasCriticas === 1 ? '' : 's'})`,
        subline: `${summary.alertasActivas} alerta${summary.alertasActivas === 1 ? '' : 's'} activa${summary.alertasActivas === 1 ? '' : 's'} · Última corrida: ${summary.ultimaCorridaEstado || '—'}`
      };
    }
    if (summary.estadoGeneral === 'WARN') {
      return {
        tone: 'warn',
        headline: `Atención preventiva (${summary.alertasActivas} aviso${summary.alertasActivas === 1 ? '' : 's'})`,
        subline: `Sin fallos críticos · Última corrida: ${summary.ultimaCorridaEstado || '—'}`
      };
    }
    return {
      tone: 'ok',
      headline: 'Pipeline estable',
      subline: `0 alertas activas · Última corrida: ${summary.ultimaCorridaEstado || 'OK'}`
    };
  })();

  function pulse(msg) {
    feedbackMsg = msg;
    setTimeout(() => { if (feedbackMsg === msg) feedbackMsg = ''; }, 1800);
  }

  function formatNum(v) {
    if (v === null || v === undefined || Number.isNaN(Number(v))) return '—';
    return Number(v).toLocaleString('es-DO');
  }

  function formatDuration(sec) {
    if (sec === null || sec === undefined || Number.isNaN(Number(sec))) return '—';
    const n = Number(sec);
    return n < 60 ? `${n.toFixed(1)}s` : `${(n / 60).toFixed(1)}m`;
  }

  function formatUtc(iso) {
    if (!iso) return '—';
    const d = new Date(iso);
    if (Number.isNaN(d.getTime())) return String(iso);
    return d.toLocaleString('es-DO', { month: 'short', day: '2-digit', hour: '2-digit', minute: '2-digit' });
  }

  async function getJson(path) {
    const res = await fetch(`${API_BASE}${path}`);
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    return res.json();
  }

  async function refreshHealth() {
    checkingHealth = true;
    try { await getJson('/health'); healthy = true; }
    catch (_) { healthy = false; }
    finally { checkingHealth = false; }
  }

  async function loadViewData(targetView = view, silent = false) {
    if (!silent) { loading = true; errorMsg = ''; }
    const t0 = performance.now();
    try {
      if (targetView === 'resumen') {
        const [resSummary, resAlerts] = await Promise.all([
          getJson('/api/salud/resumen'),
          getJson('/api/alertas?soloActivas=true&cantidad=8')
        ]);
        summary = resSummary;
        alerts = Array.isArray(resAlerts) ? resAlerts : [];
      } else if (targetView === 'alertas') {
        const resAlerts = await getJson(`/api/alertas?soloActivas=${onlyActiveAlerts}&cantidad=100`);
        alerts = Array.isArray(resAlerts) ? resAlerts : [];
      } else if (targetView === 'corridas') {
        const resRuns = await getJson(`/api/salud/corridas?cantidad=${runsLimit}`);
        runs = Array.isArray(resRuns) ? resRuns : [];
      } else if (targetView === 'reglas') {
        const resRules = await getJson('/api/reglas');
        rules = Array.isArray(resRules) ? resRules : [];
      }
      if (!silent) pulse(`Sincronizado · ${Math.round(performance.now() - t0)} ms`);
    } catch (err) {
      if (!silent) errorMsg = err.message || 'Error consultando el monitor.';
    } finally {
      if (!silent) loading = false;
    }
  }

  function selectView(nextView) {
    if (view === nextView) return;
    view = nextView;
    loadViewData(nextView);
  }

  function toggleAlertFilter() { onlyActiveAlerts = !onlyActiveAlerts; loadViewData('alertas'); }
  function onRunsLimitChange() { loadViewData('corridas'); }

  onMount(async () => {
    await refreshHealth();
    await loadViewData(view);
    pollTimer = setInterval(() => { refreshHealth(); loadViewData(view, true); }, 30000);
  });

  onDestroy(() => { if (pollTimer) clearInterval(pollTimer); });
</script>

<div class="wbm-wrap">
  <header class="wbm-head">
    <div>
      <p class="wbm-kicker">WorldBank ELT · Monitor Operativo</p>
      <h1 class="wbm-h1">{statusVerdict.headline}</h1>
      <p class="wbm-sub">{statusVerdict.subline}</p>
    </div>
    <div class="wbm-actions">
      {#if feedbackMsg}
        <span class="wbm-chip" role="status">{feedbackMsg}</span>
      {/if}
      <button type="button" class="wbm-btn-ghost" onclick={() => { refreshHealth(); loadViewData(view); }}>
        Actualizar
      </button>
      <span class="wbm-api" class:is-up={healthy} class:is-down={!checkingHealth && !healthy}>
        <i class="wbm-dot"></i>
        {checkingHealth ? 'API…' : healthy ? 'API viva' : 'API caída'}
      </span>
    </div>
  </header>

  <nav class="wbm-nav" aria-label="Secciones del monitor">
    <button type="button" class="wbm-tab" class:is-active={view === 'resumen'} onclick={() => selectView('resumen')}>Estado actual</button>
    <button type="button" class="wbm-tab" class:is-active={view === 'alertas'} onclick={() => selectView('alertas')}>Alertas</button>
    <button type="button" class="wbm-tab" class:is-active={view === 'corridas'} onclick={() => selectView('corridas')}>Corridas</button>
    <button type="button" class="wbm-tab" class:is-active={view === 'reglas'} onclick={() => selectView('reglas')}>Umbrales</button>
  </nav>

  <main class="wbm-panel">
    {#if loading}
      <div class="wbm-state"><div class="wbm-spinner"></div><span>Leyendo telemetría…</span></div>
    {:else if errorMsg}
      <div class="wbm-state wbm-state--err">
        <span>{errorMsg}</span>
        <button type="button" class="wbm-btn" onclick={() => loadViewData(view)}>Reintentar</button>
      </div>
    {:else if view === 'resumen'}
      {#if summary}
        <div class="wbm-kpi-grid">
          <div class="wbm-kpi">
            <span class="wbm-kpi-label">Alertas críticas</span>
            <strong class="wbm-kpi-val" class:is-crit={summary.alertasCriticas > 0}>{formatNum(summary.alertasCriticas)}</strong>
          </div>
          <div class="wbm-kpi">
            <span class="wbm-kpi-label">Alertas activas</span>
            <strong class="wbm-kpi-val" class:is-warn={summary.alertasActivas > 0 && summary.alertasCriticas === 0}>{formatNum(summary.alertasActivas)}</strong>
          </div>
          <div class="wbm-kpi">
            <span class="wbm-kpi-label">Última duración</span>
            <strong class="wbm-kpi-val">{formatDuration(summary.ultimaDuracionSegundos)}</strong>
          </div>
          <div class="wbm-kpi">
            <span class="wbm-kpi-label">Corridas fallidas</span>
            <strong class="wbm-kpi-val" class:is-warn={summary.corridasFallidas > 0}>{formatNum(summary.corridasFallidas)} / {formatNum(summary.corridasTotales)}</strong>
          </div>
        </div>

        <section class="wbm-section">
          <div class="wbm-section-head">
            <h2>Alertas activas</h2>
            <button type="button" class="wbm-link" onclick={() => selectView('alertas')}>Ver historial</button>
          </div>
          {#if alerts.length === 0}
            <p class="wbm-empty">Sin alertas activas en este momento.</p>
          {:else}
            <ul class="wbm-list">
              {#each alerts as a}
                <li class="wbm-item">
                  <span class="wbm-badge" class:is-crit={a.nivel === 'CRITICA'} class:is-warn={a.nivel !== 'CRITICA'}>{a.nivel}</span>
                  <div class="wbm-item-body">
                    <strong>{a.reglaNombre || a.reglaCodigo || `Regla #${a.reglaId}`}</strong>
                    <p>{a.mensaje}</p>
                  </div>
                  <time class="wbm-time">{formatUtc(a.creadaEn)}</time>
                </li>
              {/each}
            </ul>
          {/if}
        </section>
      {/if}
    {:else if view === 'alertas'}
      <div class="wbm-toolbar">
        <button type="button" class="wbm-filter-btn" class:is-on={onlyActiveAlerts} onclick={toggleAlertFilter}>
          {onlyActiveAlerts ? 'Solo activas' : 'Todas (activas y resueltas)'}
        </button>
      </div>
      {#if alerts.length === 0}
        <p class="wbm-empty">No hay alertas para el filtro seleccionado.</p>
      {:else}
        <ul class="wbm-list">
          {#each alerts as a}
            <li class="wbm-item" class:is-resolved={a.resuelta}>
              <span class="wbm-badge" class:is-crit={!a.resuelta && a.nivel === 'CRITICA'} class:is-warn={!a.resuelta && a.nivel !== 'CRITICA'}>
                {a.resuelta ? 'RESUELTA' : a.nivel}
              </span>
              <div class="wbm-item-body">
                <strong>{a.reglaNombre || a.reglaCodigo || `Regla #${a.reglaId}`}</strong>
                <p>{a.mensaje}</p>
              </div>
              <time class="wbm-time">{formatUtc(a.creadaEn)}</time>
            </li>
          {/each}
        </ul>
      {/if}
    {:else if view === 'corridas'}
      <div class="wbm-toolbar">
        <label class="wbm-select-wrap">
          <span>Mostrar</span>
          <select bind:value={runsLimit} onchange={onRunsLimitChange}>
            <option value={10}>Últimas 10</option>
            <option value={20}>Últimas 20</option>
            <option value={50}>Últimas 50</option>
            <option value={100}>Últimas 100</option>
          </select>
        </label>
      </div>
      <div class="wbm-table-box">
        <table>
          <thead>
            <tr><th>ID</th><th>Inicio</th><th>Estado</th><th>Extraídas</th><th>Cargadas</th><th>Nulos</th><th>Duración</th></tr>
          </thead>
          <tbody>
            {#each runs as r}
              <tr>
                <td>#{r.id}</td>
                <td>{formatUtc(r.fechaInicio)}</td>
                <td><span class="wbm-status-tag" class:is-ok={r.estado === 'EXITOSA'} class:is-crit={r.estado === 'FALLIDA'}>{r.estado}</span></td>
                <td>{formatNum(r.filasExtraidas)}</td>
                <td>{formatNum(r.filasCargadas)}</td>
                <td>{formatNum(r.filasConNulos)}</td>
                <td>{formatDuration(r.duracionSegundos)}</td>
              </tr>
            {/each}
          </tbody>
        </table>
      </div>
    {:else if view === 'reglas'}
      <ul class="wbm-list">
        {#each rules as rule}
          <li class="wbm-item">
            <span class="wbm-badge">{rule.tipo}</span>
            <div class="wbm-item-body">
              <strong>{rule.nombre} <code>({rule.codigo})</code></strong>
              {#if rule.descripcion}<p>{rule.descripcion}</p>{/if}
            </div>
            <span class="wbm-threshold">Umbral: {rule.umbral}</span>
          </li>
        {/each}
      </ul>
    {/if}
  </main>
</div>

<style>
  :global(body) { margin: 0; background: #0b0e13; }

  .wbm-wrap {
    --bg: #0b0e13; --panel: #121720; --panel-2: #18202c; --line: #232d3d;
    --ink: #eef2f7; --muted: #8b98ab; --accent: #a78bfa;
    --ok: #34d399; --warn: #fbbf24; --crit: #f87171;
    --r: 12px;
    --sans: system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif;
    --mono: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;

    max-width: 820px; margin: 0 auto; padding: 32px 20px 56px;
    background: var(--bg); color: var(--ink); font-family: var(--sans);
    min-height: 100vh; box-sizing: border-box;
  }
  .wbm-wrap * { box-sizing: border-box; }

  .wbm-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; margin-bottom: 20px; }
  .wbm-kicker { margin: 0 0 6px; font-size: 11.5px; letter-spacing: 0.06em; text-transform: uppercase; color: var(--muted); }
  .wbm-h1 { margin: 0; font-size: 21px; font-weight: 650; line-height: 1.25; }
  .wbm-sub { margin: 6px 0 0; font-size: 13px; color: var(--muted); }
  .wbm-actions { display: flex; align-items: center; gap: 8px; flex-shrink: 0; }
  .wbm-chip { font-size: 11.5px; color: var(--ok); background: rgba(52, 211, 153, 0.1); border: 1px solid rgba(52, 211, 153, 0.25); padding: 5px 10px; border-radius: 999px; }
  .wbm-btn-ghost { background: var(--panel); border: 1px solid var(--line); color: var(--ink); font-size: 12px; padding: 6px 11px; border-radius: 8px; cursor: pointer; }
  .wbm-btn-ghost:hover { border-color: var(--accent); }
  .wbm-api { display: inline-flex; align-items: center; gap: 6px; font-size: 12px; color: var(--muted); background: var(--panel); border: 1px solid var(--line); padding: 6px 11px; border-radius: 999px; }
  .wbm-dot { width: 7px; height: 7px; border-radius: 50%; background: var(--muted); }
  .wbm-api.is-up .wbm-dot { background: var(--ok); }
  .wbm-api.is-down .wbm-dot { background: var(--crit); }

  .wbm-nav { display: inline-flex; background: var(--panel); border: 1px solid var(--line); border-radius: 10px; padding: 4px; gap: 4px; margin-bottom: 16px; }
  .wbm-tab { background: transparent; border: none; color: var(--muted); font-size: 13px; font-weight: 550; padding: 8px 14px; border-radius: 7px; cursor: pointer; }
  .wbm-tab.is-active { background: var(--panel-2); color: var(--ink); }

  .wbm-panel { background: var(--panel); border: 1px solid var(--line); border-radius: var(--r); padding: 20px; }

  .wbm-kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 12px; margin-bottom: 22px; }
  .wbm-kpi { background: var(--bg); border: 1px solid var(--line); border-radius: 10px; padding: 14px; }
  .wbm-kpi-label { display: block; font-size: 12px; color: var(--muted); margin-bottom: 6px; }
  .wbm-kpi-val { font-size: 20px; font-weight: 700; font-family: var(--mono); }
  .wbm-kpi-val.is-crit { color: var(--crit); }
  .wbm-kpi-val.is-warn { color: var(--warn); }

  .wbm-section-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; }
  .wbm-section-head h2 { margin: 0; font-size: 14px; font-weight: 650; }
  .wbm-link { background: none; border: none; color: var(--accent); font-size: 12.5px; cursor: pointer; padding: 0; }

  .wbm-toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 14px; }
  .wbm-filter-btn { background: var(--bg); border: 1px solid var(--line); color: var(--muted); font-size: 12.5px; padding: 7px 12px; border-radius: 8px; cursor: pointer; }
  .wbm-filter-btn.is-on { border-color: var(--accent); color: var(--ink); }
  .wbm-select-wrap { display: inline-flex; align-items: center; gap: 8px; font-size: 12.5px; color: var(--muted); }
  .wbm-select-wrap select { background: var(--bg); border: 1px solid var(--line); color: var(--ink); border-radius: 7px; padding: 6px 10px; font-size: 12.5px; }

  .wbm-list { list-style: none; margin: 0; padding: 0; display: flex; flex-direction: column; gap: 10px; }
  .wbm-item { display: flex; align-items: flex-start; gap: 12px; background: var(--bg); border: 1px solid var(--line); border-radius: 10px; padding: 12px 14px; }
  .wbm-item.is-resolved { opacity: 0.6; }
  .wbm-badge { font-size: 11px; font-weight: 700; font-family: var(--mono); padding: 3px 8px; border-radius: 6px; background: var(--panel-2); color: var(--muted); flex-shrink: 0; }
  .wbm-badge.is-crit { background: rgba(248, 113, 113, 0.15); color: var(--crit); }
  .wbm-badge.is-warn { background: rgba(251, 191, 36, 0.15); color: var(--warn); }
  .wbm-item-body { flex: 1; min-width: 0; }
  .wbm-item-body strong { font-size: 13px; display: block; }
  .wbm-item-body code { font-family: var(--mono); font-size: 11.5px; color: var(--muted); font-weight: 400; }
  .wbm-item-body p { margin: 4px 0 0; font-size: 12.5px; color: var(--muted); }
  .wbm-time, .wbm-threshold { font-size: 11.5px; font-family: var(--mono); color: var(--muted); flex-shrink: 0; }

  .wbm-table-box { overflow-x: auto; border: 1px solid var(--line); border-radius: 10px; }
  table { width: 100%; border-collapse: collapse; font-size: 12px; font-family: var(--mono); }
  th, td { padding: 9px 12px; text-align: left; border-bottom: 1px solid var(--line); white-space: nowrap; }
  th { color: var(--muted); background: var(--bg); }
  .wbm-status-tag { padding: 2px 7px; border-radius: 5px; font-size: 11px; background: var(--panel-2); color: var(--muted); }
  .wbm-status-tag.is-ok { background: rgba(52, 211, 153, 0.14); color: var(--ok); }
  .wbm-status-tag.is-crit { background: rgba(248, 113, 113, 0.14); color: var(--crit); }

  .wbm-empty { margin: 0; font-size: 13px; color: var(--muted); }
  .wbm-state { padding: 36px 16px; text-align: center; color: var(--muted); font-size: 13px; display: flex; flex-direction: column; align-items: center; gap: 12px; }
  .wbm-state--err { color: var(--crit); }
  .wbm-spinner { width: 20px; height: 20px; border: 2px solid var(--line); border-top-color: var(--accent); border-radius: 50%; animation: wbm-spin 0.8s linear infinite; }
  .wbm-btn { background: var(--accent); color: #0c0918; border: none; border-radius: 8px; padding: 7px 14px; font-size: 12.5px; font-weight: 650; cursor: pointer; }
  @keyframes wbm-spin { to { transform: rotate(360deg); } }
</style>
