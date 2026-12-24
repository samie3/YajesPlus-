(function () {
  "use strict";

  // Campaign run page ("campaign-run") and campaign results ("campaign-results"), inside the main window.
  // The C# side (YajesForm.CampaignRun.cs) pushes "campaign-run" messages every second while a campaign runs.
  var YAJES = window.YAJES;
  if (!YAJES || !YAJES.registerToolPage || !YAJES.ui) return;
  var ui = YAJES.ui;
  var t = ui.t, esc = ui.esc, icon = ui.icon, num = ui.num;

  var MAX_LIVE_ROWS = 500;
  var MAX_REPORT_ROWS = 2000;

  var run = { loaded: false, loading: false, info: { active: false }, rows: [], filter: "all", query: "" };
  var results = { loaded: false, loading: false, failed: false, list: [], id: "", report: null, reportLoading: false, filter: "all", query: "", expanded: {} };
  var lastState = "";

  function currentRoute() {
    return (location.hash || "").replace(/^#/, "");
  }

  function isRoute(name) {
    var content = document.getElementById("content");
    return currentRoute() === name && content && content.querySelector("[data-page='" + name + "']");
  }

  // ----- Formatting -----

  function duration(seconds) {
    var s = Math.max(0, Math.round(Number(seconds) || 0));
    if (s < 60) return t("run.dur.sec", { s: num(s) });
    var m = Math.round(s / 60);
    if (m < 60) return t("run.dur.min", { m: num(m) });
    return t("run.dur.hour", { h: num(Math.floor(m / 60)), m: num(m % 60) });
  }

  function targetHtml(value, kind) {
    var text = String(value || "");
    if (kind === "groups") return '<span class="cr-target-name" dir="auto">' + esc(text) + "</span>";
    return '<bdi class="mono" dir="ltr">' + esc(text) + "</bdi>";
  }

  function outcomeChip(outcome, reason) {
    var key = outcome === "sent" ? "sent" : outcome === "skipped" ? "skipped" : outcome === "notSent" ? "notSent" : "failed";
    var reasonText = "";
    if (key !== "sent" && reason) {
      var rk = "run.reason." + reason;
      reasonText = t(rk);
      if (reasonText === rk) reasonText = t("run.reason.Failed");
    }
    return '<span class="cr-chip cr-' + key + '">' + icon(key === "sent" ? "check" : key === "skipped" ? "arrow" : key === "notSent" ? "clock" : "alert") + esc(t("run.outcome." + key)) + "</span>" +
      (reasonText ? '<small class="cr-reason">' + esc(reasonText) + "</small>" : "");
  }

  // 1.0.19: WhatsApp's ticks for a sent message (2 delivered, 3+ read), shown next to "Sent".
  function ackTick(ack) {
    var level = Number(ack) || 0;
    if (level < 2) return "";
    var key = level >= 3 ? "3" : "2";
    var label = t("run.tick." + key);
    return '<span class="cr-tick cr-tick-' + key + '" role="img" aria-label="' + esc(label) + '" title="' + esc(label) + '"><svg viewBox="0 0 18 12" aria-hidden="true"><path d="M1 6.5l3.2 3.2L10.5 2.5M7.5 9.7l1 1L17 2.5" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg></span>';
  }

  // ----- ux20: ticks per recipient on the live table, and the review before Start kept with the run -----

  // Same key as SendQueue.AckTarget: digits only for a number, the id as it is for "...@c.us" / "...@g.us".
  function ackKey(target) {
    var text = String(target || "");
    if (text.indexOf("@") >= 0) return text.trim();
    return text.replace(/[^0-9]/g, "");
  }

  var ticks = { runId: "", map: {}, at: 0, loading: false, unsupported: false };

  function liveAck(row) {
    if (!row || row.outcome !== "sent") return 0;
    return Number(ticks.map[ackKey(row.target)]) || 0;
  }

  // Reads the highest tick per recipient of the running campaign (send-queue.db) at most every 8 seconds, and only
  // once WhatsApp has followed at least one of its messages. The table is drawn again only when a tick changed.
  function loadTicks(force) {
    var info = run.info || {};
    if (ticks.unsupported || ticks.loading || !info.active || !info.id || !(Number(info.tracked) > 0)) return;
    if (ticks.runId !== info.id) { ticks.runId = info.id; ticks.map = {}; ticks.at = 0; }
    if (!force && Date.now() - ticks.at < 8000) return;
    ticks.loading = true;
    ticks.at = Date.now();
    var id = info.id;
    ui.bridge.send("campaign-run.ticks", {}, 15000).then(function (data) {
      if (ticks.runId !== id) return;
      var next = (data && data.ticks && typeof data.ticks === "object") ? data.ticks : {};
      var changed = Object.keys(next).length !== Object.keys(ticks.map).length || Object.keys(next).some(function (k) { return ticks.map[k] !== next[k]; });
      ticks.map = next;
      if (changed && isRoute("campaign-run")) updateRunPage(true);
    }, function (error) {
      if (error && /unknown command/i.test(error.message || "")) ticks.unsupported = true;
    }).then(function () { ticks.loading = false; });
  }

  // The review shown before Start (ux19.js, bridge "review.campaign") is kept with the campaign it started, so the run
  // page and its results can say who was left out before sending and how long it was planned to take. Only the
  // counts are kept (no names, numbers or message text), in this window's local storage, for the last 40 runs.
  var REVIEW_KEY = "yajes.ux20.runReviews";
  var lastReview = null;
  var pendingReview = null;

  function reviewSummary(data) {
    var d = data || {};
    var s = d.skipped || {};
    return {
      at: Date.now(),
      audience: d.audience === "groups" ? "groups" : "contacts",
      total: Number(d.total) || 0,
      sendable: Number(d.sendable) || 0,
      skipped: { optedOut: Number(s.optedOut) || 0, duplicate: Number(s.duplicate) || 0, invalid: Number(s.invalid) || 0, recent: Number(s.recent) || 0 },
      messages: Number(d.messages) || 0,
      perRecipient: Number(d.perRecipient) || 1,
      estimateSeconds: Number(d.estimateSeconds) || 0,
      preset: d.pace && d.pace.preset ? String(d.pace.preset) : "",
      paused: !!d.paused
    };
  }

  function readReviews() {
    try { var value = JSON.parse(localStorage.getItem(REVIEW_KEY) || "{}"); return value && typeof value === "object" ? value : {}; } catch (error) { return {}; }
  }

  function writeReviews(store) {
    var keys = Object.keys(store).sort(function (a, b) { return (Number(store[b].at) || 0) - (Number(store[a].at) || 0); });
    var kept = {};
    keys.slice(0, 40).forEach(function (k) { kept[k] = store[k]; });
    try { localStorage.setItem(REVIEW_KEY, JSON.stringify(kept)); } catch (error) { /* storage full: the page works without it */ }
  }

  function reviewFor(id) {
    if (!id) return null;
    var store = readReviews();
    return store[id] || null;
  }

  // Binds the review to the run it started: the first run seen after a "campaign.start" that was not scheduled, of the
  // same audience, within 10 minutes, that has not finished and has sent to at most one recipient yet. When the run finishes, its report id gets the same review.
  function bindReview(info) {
    if (!info || !info.active || !info.id) return;
    var store = null;
    if (pendingReview && Date.now() - pendingReview.at < 600000) {
      store = readReviews();
      var fresh = !/^(finished|stopped|cancelled)$/.test(info.state || "") && (Number(info.done) || 0) <= 1;
      if (fresh && !store[info.id] && pendingReview.audience === (info.kind === "groups" ? "groups" : "contacts") && !info.scheduled) {
        store[info.id] = pendingReview;
        pendingReview = null;
        writeReviews(store);
      }
    } else {
      pendingReview = null;
    }
    if (info.reportId) {
      store = store || readReviews();
      if (store[info.id] && !store[info.reportId]) {
        store[info.reportId] = store[info.id];
        writeReviews(store);
      }
    }
  }

  (function watchLaunch() {
    var bridge = ui.bridge;
    if (!bridge || typeof bridge.send !== "function" || bridge.send.__ux20) return;
    var original = bridge.send;
    var wrapped = function (type, payload) {
      var promise = original.apply(bridge, arguments);
      if (type === "review.campaign") {
        promise.then(function (data) { lastReview = reviewSummary(data); }, function () { lastReview = null; });
      } else if (type === "campaign.start") {
        var reviewed = lastReview;
        lastReview = null;
        promise.then(function (data) {
          if (!reviewed || (data && data.scheduled) || (payload && payload.at) || Date.now() - reviewed.at > 1800000) return;
          reviewed.at = Date.now();
          pendingReview = reviewed;
        }, function () { });
      }
      return promise;
    };
    wrapped.__ux20 = true;
    bridge.send = wrapped;
  })();

  function percentOf(part, whole) {
    var w = Number(whole) || 0;
    if (w <= 0) return 0;
    return Math.max(0, Math.min(100, Math.round((Number(part) || 0) * 100 / w)));
  }

  function paceRange(from, to) {
    var a = Number(from) || 0, b = Number(to) || 0;
    if (b < a) { var c = a; a = b; b = c; }
    return a === b ? num(a) : t("ux20.run.range", { from: num(a), to: num(b) });
  }

  function messageCell(text, expanded, rowId) {
    var value = String(text || "");
    if (!value.trim()) return '<span class="muted">' + esc(t("run.noText")) + "</span>";
    return '<div class="cr-msg' + (expanded ? " open" : "") + '" dir="auto"' + (rowId != null ? ' data-action="results-toggle-row" data-row="' + rowId + '" title="' + esc(t("results.expand")) + '"' : ' title="' + esc(value) + '"') + ">" + esc(value) + "</div>";
  }

  function matches(row, filter, query) {
    if (filter !== "all" && row.outcome !== filter) return false;
    if (!query) return true;
    var q = query.toLowerCase();
    var texts = row.texts ? row.texts.join("\n") : (row.text || "");
    return String(row.target || "").toLowerCase().indexOf(q) >= 0 || String(row.name || "").toLowerCase().indexOf(q) >= 0 || texts.toLowerCase().indexOf(q) >= 0;
  }

  function filterTabs(action, active, counts) {
    var names = ["all", "sent", "failed", "skipped"];
    if (counts.notSent) names.push("notSent");
    return '<div class="panel-tabs cr-tabs" role="tablist">' + names.map(function (name) {
      var count = name === "all" ? counts.all : counts[name];
      return '<button type="button" role="tab" aria-selected="' + (active === name) + '" class="panel-tab ' + (active === name ? "active" : "") + '" data-action="' + action + '" data-filter="' + name + '">' + esc(t("run.filter." + name)) + '<span class="count">' + num(count || 0) + "</span></button>";
    }).join("") + "</div>";
  }

  function countRows(rows) {
    var c = { all: rows.length, sent: 0, failed: 0, skipped: 0, notSent: 0 };
    rows.forEach(function (row) { if (c[row.outcome] !== undefined) c[row.outcome]++; });
    return c;
  }

  // ----- Run page -----

  function loadRun() {
    if (run.loading) return;
    run.loading = true;
    ui.bridge.send("campaign-run.state", {}).then(function (data) {
      run.info = (data && data.run) || { active: false };
      run.rows = Array.isArray(data && data.rows) ? data.rows : [];
      bindReview(run.info);
      lastState = run.info.state || "";
    }).catch(function () {
      run.info = { active: false };
    }).finally(function () {
      run.loading = false;
      run.loaded = true;
      run.loadedAt = Date.now();
      if (isRoute("campaign-run")) ui.render();
    });
  }

  function onRunEvent(message) {
    var info = message.run || { active: false };
    var rows = Array.isArray(message.rows) ? message.rows : [];
    if (info.active && run.info.active && info.id !== run.info.id) {
      run.rows = [];
    }
    if (rows.length) {
      if (Number(message.rowBase) !== run.rows.length) {
        run.info = info;
        loadRun();
        return;
      }
      run.rows = run.rows.concat(rows);
    }
    var previous = lastState;
    run.info = info;
    bindReview(info);
    run.loaded = true;
    lastState = info.state || "";
    if (info.active && previous && previous !== lastState && (lastState === "finished" || lastState === "stopped")) {
      results.loaded = false;
      // 1.0.20: the Send page shows the finished run in place, so no toast there.
      if (!isRoute("campaign-run") && !isRoute("quick-send")) {
        ui.toast(t(lastState === "finished" ? "run.finishedToast" : "run.stoppedToast", { name: info.name || "", sent: num(info.sent), failed: num(info.failed) }), lastState === "finished" ? "success" : "info");
      }
    }
    if (isRoute("campaign-run")) updateRunPage(rows.length > 0);
  }

  function waBlock(info) {
    var c = info.connection || "idle";
    // "preparing": WhatsApp is already connected, the run is only getting its sending script ready (a few seconds).
    var dot = c === "connected" || c === "preparing" ? "connected" : c === "connecting" || c === "signin" || c === "elsewhere" || c === "offline" ? "connecting" : "";
    var finished = info.state === "finished" || info.state === "stopped" || info.state === "cancelled";
    var button = "";
    if (!finished) {
      if (c === "idle" || c === "failed" || c === "lost") {
        button = '<button type="button" class="button primary small" data-action="run-connect">' + icon("qr") + esc(t(c === "idle" ? "run.connect" : "run.reconnect")) + "</button>";
      } else if (c === "connecting" || c === "signin" || c === "elsewhere" || c === "offline") {
        button = '<button type="button" class="button secondary small" data-action="run-show-whatsapp">' + icon("external") + esc(t("run.showWhatsapp")) + "</button>";
      }
    } else if (c === "lost" || c === "failed") {
      button = '<button type="button" class="button secondary small" data-action="run-connect">' + icon("qr") + esc(t("run.reconnect")) + "</button>";
    }
    return '<div class="cr-block">' +
      '<span class="cr-label">' + esc(t("run.wa")) + "</span>" +
      '<div class="cr-line"><span class="status-dot ' + dot + (c === "failed" || c === "lost" ? " cr-dot-bad" : "") + '"></span><strong>' + esc(t("run.wa." + c)) + "</strong></div>" +
      '<p class="cr-hint">' + esc(t("run.wa." + c + "Hint")) + "</p>" +
      (button ? '<div class="cr-block-actions">' + button + "</div>" : "") +
      "</div>";
  }

  // ux20: the state chip beside the campaign name ("Sending · Careful pace").
  function stateTone(s) {
    return s === "running" || s === "finished" ? "success" : s === "paused" || s === "waiting" || s === "stopping" || s === "checking" ? "warning" : s === "stopped" || s === "cancelled" ? "danger" : "";
  }

  function stateChip(info) {
    var s = info.state || "waiting";
    var review = reviewFor(info.id);
    var pace = review && review.preset && (s === "running" || s === "paused") ? t("ux20.run.paceChip", { pace: t("pace." + (review.preset === "safe" ? "careful" : review.preset)) }) : "";
    return '<span class="status-chip cr20-chip ' + stateTone(s) + '">' + (s === "running" ? '<span class="cr-pulse"></span>' : icon(s === "paused" ? "pause" : s === "finished" ? "check" : s === "stopped" || s === "cancelled" ? "x" : "clock")) +
      esc(t("run.state." + s)) + (pace ? '<span class="cr20-chip-sep">·</span>' + esc(pace) : "") + "</span>" +
      (info.scheduled ? ' <span class="badge proxy">' + esc(t("run.scheduled")) + "</span>" : "");
  }

  function subLine(info, kind) {
    var review = reviewFor(info.id);
    var parts = [t("run.kind." + kind), t("run.recipients", { count: num(info.total || 0) })];
    if (review && review.messages > 1) parts.push(t("ux20.run.variations", { count: num(review.messages) }));
    if (info.elapsed > 0) parts.push(t("run.elapsed", { time: duration(info.elapsed) }));
    return parts.map(esc).join(" · ");
  }

  // What needs a word right now (side card): the pause note, the number check, a problem. Who is being sent to is on
  // the progress strip.
  function stateBlock(info) {
    var s = info.state || "waiting";
    var body = s === "paused" ? '<p class="cr-hint">' + esc(t("run.pausedNote")) + "</p>"
      : s === "checking" && info.check ? '<p class="cr-hint">' + esc(t("rel14.checkProgress", { done: num(info.check.done || 0), total: num(info.check.total || 0) })) + "</p>"
      : "";
    if (!body && !info.problem) return "";
    return '<div class="cr-block cr20-card' + (info.problem ? " cr20-attn" : "") + '">' +
      '<span class="cr-label">' + esc(t("run.status")) + "</span>" +
      body +
      (info.problem ? '<p class="cr-hint cr-problem" role="status">' + icon("alert") + "<span>" + esc(info.problem) + "</span></p>" : "") +
      "</div>";
  }

  // ux20 "Safety guard": the pace this run follows (from the engine) and who was left out before Start (the review).
  function safetyBlock(info) {
    var pace = info.pace;
    var review = reviewFor(info.id);
    var rows = [];
    if (pace) {
      rows.push([t("ux20.run.wait"), t("ux20.run.seconds", { range: paceRange(pace.waitFrom, pace.waitTo) })]);
      if (Number(pace.pauseEvery) > 0) rows.push([t("ux20.run.break"), t("ux20.run.breakValue", { every: num(pace.pauseEvery), range: paceRange(pace.pauseFrom, pace.pauseTo) })]);
    }
    if (review && review.preset) rows.push([t("ux19.review.pace"), t("pace." + (review.preset === "safe" ? "careful" : review.preset))]);
    var reasons = "";
    if (review) {
      var left = ["optedOut", "duplicate", "invalid", "recent"].filter(function (k) { return review.skipped[k] > 0; });
      rows.push([t("ux20.run.checked"), t("ux20.run.checkedValue", { send: num(review.sendable), total: num(review.total) })]);
      reasons = left.length ? '<ul class="cr20-reasons">' + left.map(function (k) {
        return "<li><span>" + esc(t("ux19.review." + k)) + "</span><strong>" + num(review.skipped[k]) + "</strong></li>";
      }).join("") + "</ul>" : "";
    }
    if (!rows.length) return "";
    return '<div class="cr-block cr20-card cr20-safety">' +
      '<div class="cr20-card-head"><span class="cr20-card-icon">' + icon("shield") + '</span><span class="cr-label">' + esc(t("ux20.run.safety")) + "</span></div>" +
      '<dl class="cr20-facts">' + rows.map(function (r) { return "<div><dt>" + esc(r[0]) + "</dt><dd>" + esc(r[1]) + "</dd></div>"; }).join("") + "</dl>" +
      reasons +
      (review && review.paused ? '<p class="cr-hint cr-problem">' + icon("pause") + "<span>" + esc(t("ux19.review.paused")) + "</span></p>" : "") +
      '<div class="cr-block-actions"><button type="button" class="text-link cr20-link" data-route="safety">' + esc(t("ux20.run.openSafety")) + icon("arrow") + "</button></div>" +
      "</div>";
  }

  function sideHtml(info) {
    return waBlock(info).replace('class="cr-block"', 'class="cr-block cr20-card"') + stateBlock(info) + safetyBlock(info);
  }

  // ux20: glanceable cards (sent, delivered, read, not sent, time).
  function metricCard(key, iconName, value, sub, tone) {
    return '<div class="cr20-metric cr20-m-' + key + (tone ? " " + tone : "") + '"><span class="cr20-m-icon">' + iconName + "</span>" +
      '<div class="cr20-m-text"><strong>' + value + "</strong><span>" + esc(sub) + "</span></div></div>";
  }

  function metricsHtml(info) {
    var s = info.state || "waiting";
    var finished = s === "finished" || s === "stopped" || s === "cancelled";
    var sent = Number(info.sent) || 0;
    var tracked = Number(info.tracked) > 0;
    var tickSvg = function (cls) { return '<svg class="icon ' + cls + '" viewBox="0 0 18 12" aria-hidden="true"><path d="M1 6.5l3.2 3.2L10.5 2.5M7.5 9.7l1 1L17 2.5" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>'; };
    var notSent = (Number(info.failed) || 0) + (Number(info.skipped) || 0);
    var time = finished ? duration(info.elapsed) : (info.eta >= 0 ? duration(info.eta) : "…");
    var timeSub = finished ? t("ux20.run.timeTaken") : info.eta >= 0 ? t("ux20.run.timeLeft") : t("run.etaUnknown");
    return [
      metricCard("sent", icon("check"), '<bdi>' + num(sent) + '</bdi><small> / ' + num(info.total || 0) + "</small>", t("ux20.run.sentPct", { pct: num(percentOf(sent, info.total)) }), "ok"),
      metricCard("delivered", tickSvg("cr20-tick2"), tracked ? num(info.delivered || 0) : "—", tracked ? t("ux20.run.ofSent", { pct: num(percentOf(info.delivered, sent)), label: t("run.delivered") }) : t("ux20.run.noTicks"), ""),
      metricCard("read", tickSvg("cr20-tick3"), tracked ? num(info.read || 0) : "—", tracked ? t("ux20.run.ofSent", { pct: num(percentOf(info.read, sent)), label: t("run.read") }) : t("run.read"), "read"),
      metricCard("notsent", icon("alert"), num(notSent), t("ux20.run.notSentSub", { failed: num(info.failed || 0), skipped: num(info.skipped || 0) }), notSent ? "bad" : ""),
      metricCard("time", icon("clock"), esc(time), timeSub, "")
    ].join("") + accountsHtml(info);
  }

  // 1.0.23: per sending account of a multi-number campaign: live status, sent in this run, left today.
  function accountsHtml(info) {
    var list = Array.isArray(info.accounts) ? info.accounts : [];
    if (list.length < 2) return "";
    var live = window.YAJES.accounts;
    var finished = info.state === "finished" || info.state === "stopped" || info.state === "cancelled";
    return '<div class="cr20-card p0-run-accounts" style="grid-column:1/-1">' + list.map(function (a) {
      var state = (live && live.find(a.id)) || { status: a.status, number: a.number, remainingToday: a.remainingToday };
      // 1.0.23: sent, delivered (WhatsApp's ticks, when followed) and failed per sending account.
      var bits = '<span class="p0-acc-cap">' + esc(t("acc.sentRun", { count: num(a.sent || 0) })) + "</span>";
      if (typeof a.delivered === "number" && a.delivered >= 0) bits += ' <span class="p0-acc-cap p0-acc-delivered">' + esc(t("acc.deliveredRun", { count: num(a.delivered) })) + "</span>";
      if (a.failed) bits += ' <span class="p0-acc-cap p0-acc-failed">' + esc(t("acc.failedRun", { count: num(a.failed) })) + "</span>";
      // 1.0.28: still to send from this account (its planned share; may move to another account at send time).
      if (a.pending > 0 && !finished) bits += ' <span class="p0-acc-cap p0-acc-pending" title="' + esc(t("acc.pendingRunHint")) + '">' + esc(t("acc.pendingRun", { count: num(a.pending) })) + "</span>";
      return '<div class="p0-run-account"><strong dir="auto">' + esc(a.name || a.id) + "</strong> " + (live ? live.statusHtml(state) : "") + " " + bits + "</div>";
    }).join("") + "</div>";
  }

  function progressBlock(info) {
    var pct = Math.max(0, Math.min(100, info.percent || 0));
    var s = info.state || "waiting";
    var finished = s === "finished" || s === "stopped" || s === "cancelled";
    var right = finished ? t("run.doneIn", { time: duration(info.elapsed) }) : t("ux20.run.remaining", { count: num(info.remaining || 0) });
    var current = info.current && s !== "paused"
      ? '<span class="cr-now cr20-now"><span class="cr-label">' + esc(t("run.now")) + "</span>" + targetHtml(info.current.target, info.kind) + (info.current.name ? ' <span class="muted cr-now-name" dir="auto">' + esc(info.current.name) + "</span>" : "") + "</span>"
      : "";
    return '<div class="cr-progress-head"><strong>' + esc(t("run.progress")) + '</strong><span class="muted">' + esc(t("run.progressOf", { done: num(info.done || 0), total: num(info.total || 0) })) + '</span>' + current +
      '<span class="muted cr20-strip-right">' + esc(right) + '</span><span class="cr-pct">' + num(pct) + "%</span></div>" +
      '<div class="cr-bar" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="' + pct + '"><span class="cr-bar-sent" style="width:' + ((info.total ? (info.sent / info.total) * 100 : 0).toFixed(2)) + '%"></span><span class="cr-bar-other" style="width:' + ((info.total ? ((info.failed + info.skipped) / info.total) * 100 : 0).toFixed(2)) + '%"></span></div>';
  }

  function runActions(info) {
    var s = info.state || "waiting";
    var html = "";
    if (s === "running") html += '<button type="button" class="button secondary" data-action="run-pause" data-keep-label>' + icon("pause") + esc(t("run.pause")) + "</button>";
    if (s === "paused") html += '<button type="button" class="button primary" data-action="run-resume">' + icon("play") + esc(t("run.resume")) + "</button>";
    if (s === "waiting" && info.connection === "connected") html += '<button type="button" class="button primary" data-action="run-start">' + icon("play") + esc(t("run.start")) + "</button>";
    if (s === "checking") html += '<button type="button" class="button secondary" data-action="run-skip-check" data-keep-label title="' + esc(t("rel14.skipCheckHint")) + '">' + icon("play") + esc(t("rel14.skipCheck")) + "</button>";
    if (s === "running" || s === "paused" || s === "waiting" || s === "checking") html += '<button type="button" class="button danger" data-action="run-stop">' + icon("x") + esc(t("run.stop")) + "</button>";
    if (s === "finished" || s === "stopped") {
      if (info.reportId) html += '<button type="button" class="button primary" data-action="run-open-results" data-id="' + esc(info.reportId) + '">' + icon("doc") + esc(t("run.openResults")) + "</button>";
      html += '<button type="button" class="button secondary" data-action="run-new">' + icon("campaigns") + esc(t("run.newCampaign")) + "</button>";
    }
    if (s === "cancelled") html += '<button type="button" class="button secondary" data-action="run-new">' + icon("campaigns") + esc(t("run.newCampaign")) + "</button>";
    return html;
  }

  function liveTableHead(kind) {
    return "<thead><tr>" +
      '<th class="cr-c-n">#</th>' +
      '<th class="cr-c-target">' + esc(t(kind === "groups" ? "run.col.group" : "run.col.target")) + "</th>" +
      (kind === "groups" ? "" : '<th class="cr-c-name">' + esc(t("run.col.name")) + "</th>") +
      '<th class="cr-c-result">' + esc(t("run.col.result")) + "</th>" +
      '<th class="cr-c-msg">' + esc(t("run.col.message")) + "</th>" +
      '<th class="cr-c-time">' + esc(t("run.col.time")) + "</th>" +
      "</tr></thead>";
  }

  function liveRowsHtml(kind) {
    var rows = [];
    for (var i = run.rows.length - 1; i >= 0 && rows.length < MAX_LIVE_ROWS; i--) {
      var row = run.rows[i];
      if (!matches(row, run.filter, run.query)) continue;
      rows.push("<tr>" +
        '<td class="cr-c-n muted">' + num(i + 1) + "</td>" +
        '<td class="cr-c-target">' + targetHtml(row.target, kind) + "</td>" +
        (kind === "groups" ? "" : '<td class="cr-c-name"><span class="cr-ellipsis" dir="auto">' + esc(row.name || "") + "</span></td>") +
        '<td class="cr-c-result">' + outcomeChip(row.outcome, row.reason) + ackTick(liveAck(row)) + "</td>" +
        '<td class="cr-c-msg">' + (row.outcome !== "sent" && !row.text ? '<span class="muted">—</span>' : messageCell(row.text, false, null)) + "</td>" +
        '<td class="cr-c-time muted">' + (row.at ? ui.formatDate(row.at, "time") : "") + "</td>" +
        "</tr>");
    }
    return rows;
  }

  function liveTableBody(kind) {
    if (!run.rows.length) return '<div class="empty-inline cr-table-empty">' + esc(t("run.tableEmpty")) + "</div>";
    var rows = liveRowsHtml(kind);
    if (!rows.length) return '<div class="empty-inline cr-table-empty">' + esc(t("run.noMatch")) + "</div>";
    return '<table class="cr-table">' + liveTableHead(kind) + "<tbody>" + rows.join("") + "</tbody></table>";
  }

  function liveFooter() {
    var counts = countRows(run.rows);
    var matched = run.filter === "all" && !run.query ? counts.all : run.rows.filter(function (r) { return matches(r, run.filter, run.query); }).length;
    return matched > MAX_LIVE_ROWS ? '<div class="table-footer">' + esc(t("run.showing", { shown: num(MAX_LIVE_ROWS), total: num(matched) })) + "</div>" : "";
  }

  function renderRun() {
    if (!run.loaded) {
      loadRun();
      return '<div class="page" data-page="campaign-run"><div class="empty-inline">' + esc(t("results.loading")) + "</div></div>";
    }
    var info = run.info || {};
    if (!info.active) {
      // A campaign may have started since the last look (the page is opened right after "Start sending").
      if (!run.loading && Date.now() - (run.loadedAt || 0) > 3000) setTimeout(loadRun, 0);
      var actions = '<button type="button" class="button primary" data-route="campaigns">' + icon("campaigns") + esc(t("run.openCampaigns")) + "</button>" +
        (info.lastReportId ? '<button type="button" class="button secondary" data-action="run-open-results" data-id="' + esc(info.lastReportId) + '">' + icon("doc") + esc(t("run.openLastResults")) + "</button>" : "") +
        '<button type="button" class="button ghost" data-route="campaign-results">' + icon("layers") + esc(t("run.allResults")) + "</button>";
      return '<div class="page" data-page="campaign-run">' + (ui.resumeCards ? ui.resumeCards() : "") + '<div class="card">' + ui.emptyState("campaigns", t("run.noneTitle"), info.lastReportId ? t("run.lastDone") : t("run.noneBody"), actions) + "</div></div>";
    }
    var kind = info.kind === "groups" ? "groups" : "contacts";
    bindReview(info);
    loadTicks(false);
    return '<div class="page cr-page cr20" data-page="campaign-run">' +
      '<div class="page-header cr-header cr20-head"><div class="cr20-title">' +
        '<span class="cr20-mark" aria-hidden="true">' + icon("campaigns") + "</span>" +
        '<div class="cr-min"><div class="eyebrow">' + esc(t("run.title")) + "</div>" +
        '<div class="cr20-titleline"><h1 dir="auto">' + esc(info.name || t("reports.unnamedCampaign")) + '</h1><span id="cr-chip">' + stateChip(info) + "</span></div>" +
        '<p id="cr-sub">' + subLine(info, kind) + "</p></div>" +
      '</div><div class="header-actions" id="cr-actions">' + runActions(info) + "</div></div>" +
      '<div class="cr20-metrics" id="cr-metrics">' + metricsHtml(info) + "</div>" +
      '<div class="card cr20-strip"><div class="cr-progress" id="cr-progress">' + progressBlock(info) + "</div></div>" +
      '<div class="cr20-grid">' +
        '<div class="card cr-table-card">' +
          '<div class="cr-table-tools"><h2>' + esc(t("run.table")) + '</h2><div id="cr-tabs">' + filterTabs("run-filter", run.filter, countRows(run.rows)) + "</div>" +
          '<label class="search-field cr-search">' + icon("search") + '<input type="search" id="cr-search" value="' + esc(run.query) + '" placeholder="' + esc(t("run.search")) + '" aria-label="' + esc(t("run.search")) + '"></label></div>' +
          '<div class="cr-table-scroll" id="cr-table">' + liveTableBody(kind) + "</div>" +
          '<div id="cr-footer">' + liveFooter() + "</div>" +
        "</div>" +
        '<aside class="cr20-side" id="cr-status" aria-label="' + esc(t("run.status")) + '">' + sideHtml(info) + "</aside>" +
      "</div>" +
      "</div>";
  }

  // Updates the parts that change, so the search box keeps its focus and the table keeps its scroll position.
  function updateRunPage(rowsChanged) {
    var info = run.info || {};
    var root = document.querySelector("[data-page='campaign-run']");
    if (!root) return;
    if (!info.active || !document.getElementById("cr-status")) {
      ui.render();
      return;
    }
    var kind = info.kind === "groups" ? "groups" : "contacts";
    var set = function (id, html) { var el = document.getElementById(id); if (el && el.innerHTML !== html) el.innerHTML = html; };
    bindReview(info);
    loadTicks(false);
    set("cr-actions", runActions(info));
    set("cr-chip", stateChip(info));
    set("cr-sub", subLine(info, kind));
    set("cr-metrics", metricsHtml(info));
    set("cr-status", sideHtml(info));
    set("cr-progress", progressBlock(info));
    set("cr-tabs", filterTabs("run-filter", run.filter, countRows(run.rows)));
    if (rowsChanged) {
      set("cr-table", liveTableBody(kind));
      set("cr-footer", liveFooter());
    }
  }

  function bindRun() {
    var input = document.getElementById("cr-search");
    if (!input) return;
    var timer = null;
    input.addEventListener("input", function () {
      clearTimeout(timer);
      timer = setTimeout(function () {
        run.query = input.value.trim();
        updateRunPage(true);
      }, 150);
    });
  }

  function send(type, payload) {
    return ui.bridge.send(type, payload || {}).catch(function (error) {
      ui.toast(window.YAJES.ui.plainError(error && error.message), "error");
      throw error;
    });
  }

  // ----- Results -----

  function loadResults(force) {
    if (results.loading || (results.loaded && !force)) return;
    results.loading = true;
    results.failed = false;
    ui.bridge.send("campaign-report.list", {}, 30000).then(function (data) {
      results.list = Array.isArray(data && data.reports) ? data.reports : [];
    }).catch(function () {
      results.failed = true;
    }).finally(function () {
      results.loading = false;
      results.loaded = true;
      if (isRoute("campaign-results") && !results.id) ui.render();
    });
  }

  function openReport(id) {
    results.id = id || "";
    results.report = null;
    results.filter = "all";
    results.query = "";
    results.expanded = {};
    if (currentRoute() !== "campaign-results") ui.navigate("campaign-results");
    else ui.render();
    if (!id) return;
    results.reportLoading = true;
    ui.bridge.send("campaign-report.get", { id: id }, 30000).then(function (data) {
      if (results.id !== id) return;
      results.report = data && data.report ? data.report : null;
    }).catch(function (error) {
      if (results.id !== id) return;
      results.id = "";
      ui.toast((error && error.message) || t("results.notFound"), "error");
    }).finally(function () {
      results.reportLoading = false;
      if (isRoute("campaign-results")) ui.render();
    });
  }

  function reportListHtml() {
    if (!results.loaded) {
      loadResults(false);
      return '<div class="card"><div class="empty-inline">' + esc(t("results.loading")) + "</div></div>";
    }
    if (results.failed) {
      return '<div class="card"><div class="card-body cr-pad"><div class="notice warning">' + icon("alert") + "<span>" + esc(t("results.loadFailed")) + '</span></div><button type="button" class="button secondary small mt-12" data-action="results-reload">' + icon("refresh") + esc(t("common.retry")) + "</button></div></div>";
    }
    if (!results.list.length) {
      return '<div class="card">' + ui.emptyState("doc", t("results.emptyTitle"), t("results.emptyBody"), '<button type="button" class="button primary" data-route="campaigns">' + icon("campaigns") + esc(t("run.openCampaigns")) + "</button>") + "</div>";
    }
    var rows = results.list.map(function (r) {
      var total = r.total || 0;
      return '<tr class="cr-click" data-action="results-open" data-id="' + esc(r.id) + '">' +
        '<td><div class="cell-main"><span class="row-avatar">' + icon(r.kind === "groups" ? "group" : "campaigns") + '</span><div class="cr-min"><div class="cell-name" dir="auto">' + esc(r.name || t("reports.unnamedCampaign")) + "</div>" +
        '<div class="cell-sub">' + esc(t("run.kind." + (r.kind === "groups" ? "groups" : "contacts"))) + (r.stopped ? " · " + esc(t("results.stoppedBadge")) : "") + (r.scheduled ? " · " + esc(t("results.scheduledBadge")) : "") + "</div></div></div></td>" +
        '<td class="muted">' + ui.formatDate(r.finishedAt || r.startedAt, "auto") + "</td>" +
        "<td>" + num(total) + "</td>" +
        '<td><span class="cr-num-sent">' + num(r.sent || 0) + '</span><span class="cr20-mini" title="' + esc(t("ux20.results.ofAll", { pct: num(percentOf(r.sent, total)) })) + '"><i style="width:' + percentOf(r.sent, total) + '%"></i></span></td>' +
        '<td><span class="' + (r.failed ? "cr-num-failed" : "muted") + '">' + num(r.failed || 0) + "</span></td>" +
        '<td class="muted">' + num((r.skipped || 0) + (r.notSent || 0)) + "</td>" +
        '<td class="' + (r.tracked ? "" : "muted") + '">' + (r.tracked ? num(r.delivered || 0) : "—") + "</td>" +
        '<td class="' + (r.tracked ? "cr-num-read" : "muted") + '">' + (r.tracked ? num(r.read || 0) : "—") + "</td>" +
        '<td class="align-end"><button type="button" class="button secondary small" data-action="results-open" data-id="' + esc(r.id) + '">' + esc(t("results.open")) + icon("arrow") + "</button></td>" +
        "</tr>";
    }).join("");
    return '<div class="table-wrap cr-list"><table><thead><tr>' +
      '<th class="cr-l-name">' + esc(t("launch.name")) + "</th>" +
      '<th class="cr-l-date">' + esc(t("run.col.time")) + "</th>" +
      '<th class="cr-l-n">' + esc(t("results.total")) + "</th>" +
      '<th class="cr-l-n">' + esc(t("run.sent")) + "</th>" +
      '<th class="cr-l-n">' + esc(t("run.failed")) + "</th>" +
      '<th class="cr-l-n">' + esc(t("run.skipped")) + "</th>" +
      '<th class="cr-l-n">' + esc(t("run.delivered")) + "</th>" +
      '<th class="cr-l-n">' + esc(t("run.read")) + "</th>" +
      '<th class="cr-l-act"></th>' +
      "</tr></thead><tbody>" + rows + "</tbody></table></div>";
  }

  function reportRowsHtml(report) {
    var kind = report.kind === "groups" ? "groups" : "contacts";
    var rows = report.rows || [];
    var out = [];
    for (var i = 0; i < rows.length && out.length < MAX_REPORT_ROWS; i++) {
      var row = rows[i];
      if (!matches(row, results.filter, results.query)) continue;
      var text = (row.texts || []).join("\n\n");
      out.push("<tr>" +
        '<td class="cr-c-n muted">' + num(i + 1) + "</td>" +
        '<td class="cr-c-target">' + targetHtml(row.target, kind) + (row.sender ? '<div class="cell-sub" dir="auto">' + esc(t("run.col.from")) + ": " + esc(row.sender) + "</div>" : "") + "</td>" +
        (kind === "groups" ? "" : '<td class="cr-c-name"><span class="cr-ellipsis" dir="auto">' + esc(row.name || "") + "</span></td>") +
        '<td class="cr-c-result">' + outcomeChip(row.outcome, row.reason) + (row.outcome === "sent" ? ackTick(row.ack) : "") + "</td>" +
        '<td class="cr-c-msg">' + (row.outcome !== "sent" && !text ? '<span class="muted">—</span>' : messageCell(text, !!results.expanded[i], i)) + "</td>" +
        '<td class="cr-c-time muted">' + (row.at ? ui.formatDate(row.at, "time") : "") + "</td>" +
        "</tr>");
    }
    if (!out.length) return '<div class="empty-inline cr-table-empty">' + esc(t("run.noMatch")) + "</div>";
    return '<table class="cr-table">' + liveTableHead(kind) + "<tbody>" + out.join("") + "</tbody></table>";
  }

  function reportDetailHtml() {
    var report = results.report;
    if (!report) {
      return '<div class="page" data-page="campaign-results"><div class="card"><div class="empty-inline">' + esc(t("results.loading")) + "</div></div></div>";
    }
    var counts = countRows(report.rows || []);
    var templates = (report.templates || []).map(function (tpl) {
      return '<div class="cr-template"><span class="cr-label">' + esc(t("results.message", { n: num(tpl.index) })) + "</span>" +
        '<div class="cr-template-text" dir="auto">' + esc(tpl.text || "") + "</div>" +
        (tpl.files && tpl.files.length ? '<div class="cell-sub">' + icon("paperclip") + esc(t("results.files", { files: tpl.files.join(", ") })) + "</div>" : "") +
        "</div>";
    }).join("");
    var badges = (report.stopped ? '<span class="badge danger">' + esc(t("results.stoppedBadge")) + "</span>" : "") + (report.scheduled ? '<span class="badge proxy">' + esc(t("results.scheduledBadge")) + "</span>" : "");
    var tiles = [
      ["total", "results.total", report.total],
      ["sent", "run.sent", report.sent],
      ["failed", "run.failed", report.failed],
      ["skipped", "run.skipped", (report.skipped || 0) + (report.notSent || 0)]
    ].concat(report.tracked ? [["delivered", "run.delivered", report.delivered], ["read", "run.read", report.read]] : []).concat([
      ["time", "results.duration", null]
    ]).map(function (x) {
      // ux20: the share under each count (of the recipients, or of the sent messages for the ticks).
      var share = x[0] === "sent" || x[0] === "failed" || x[0] === "skipped" ? percentOf(x[2], report.total) : x[0] === "delivered" || x[0] === "read" ? percentOf(x[2], report.sent) : -1;
      return '<div class="cr-tile cr-tile-' + x[0] + '"><span>' + esc(t(x[1])) + "</span><strong>" + (x[0] === "time" ? esc(duration(report.activeSeconds)) : num(x[2] || 0)) + "</strong>" +
        (share >= 0 && (report.total || 0) > 0 ? '<small class="cr20-share">' + esc(t(x[0] === "delivered" || x[0] === "read" ? "ux20.results.ofSent" : "ux20.results.ofAll", { pct: num(share) })) + "</small>" : "") + "</div>";
    }).join("");
    var before = reviewFor(report.id);
    var beforeHtml = "";
    if (before) {
      var left = ["optedOut", "duplicate", "invalid", "recent"].filter(function (k) { return before.skipped && before.skipped[k] > 0; });
      beforeHtml = '<div class="card cr20-before"><span class="cr20-card-icon">' + icon("shield") + "</span>" +
        "<div><strong>" + esc(t("ux20.results.before", { send: num(before.sendable), total: num(before.total) })) + "</strong>" +
        (left.length ? '<span class="muted"> · ' + left.map(function (k) { return esc(t("ux19.review." + k)) + " " + num(before.skipped[k]); }).join(" · ") + "</span>" : "") +
        (before.estimateSeconds ? '<span class="muted"> · ' + esc(t("ux20.results.planned", { time: duration(before.estimateSeconds) })) + "</span>" : "") +
        "</div></div>";
    }
    return '<div class="page cr-page" data-page="campaign-results">' +
      '<div class="page-header cr-header"><div>' +
        '<div class="eyebrow"><button type="button" class="text-link cr-back" data-action="results-back">' + icon("arrow") + esc(t("results.back")) + "</button></div>" +
        '<h1 dir="auto">' + esc(report.name || t("reports.unnamedCampaign")) + " " + badges + "</h1>" +
        "<p>" + esc(t("run.kind." + (report.kind === "groups" ? "groups" : "contacts"))) + " · " + ui.formatDate(report.startedAt, "dateTime") + " · " + esc(t("results.sentOf", { sent: num(report.sent || 0), total: num(report.total || 0) })) + "</p>" +
      '</div><div class="header-actions">' +
        '<button type="button" class="button ghost danger-text" data-action="results-delete">' + icon("trash") + esc(t("results.delete")) + "</button>" +
        '<button type="button" class="button primary" data-action="results-export">' + icon("download") + esc(t("results.export")) + "</button>" +
      "</div></div>" +
      '<div class="card cr-progress"><div class="cr-tiles ' + (report.tracked ? "cr-tiles-7" : "cr-tiles-5") + '">' + tiles + "</div></div>" +
      beforeHtml +
      '<details class="card cr-templates-inline"' + (results.templatesOpen ? " open" : "") + '><summary data-action="results-templates">' + icon("chevron") + "<strong>" + esc(t("results.messages")) + '</strong><span class="count">' + num((report.templates || []).length) + '</span><span class="muted cr-summary-hint">' + esc(t("results.messagesHint")) + '</span></summary><div class="cr-templates-row">' + (templates || '<div class="empty-inline">—</div>') + "</div></details>" +
      '<div class="cr-report-grid">' +
        '<div class="card cr-table-card">' +
          '<div class="cr-table-tools"><h2>' + esc(t("run.col.result")) + "</h2>" + filterTabs("results-filter", results.filter, counts) +
          '<label class="search-field cr-search">' + icon("search") + '<input type="search" id="cr-report-search" value="' + esc(results.query) + '" placeholder="' + esc(t("run.search")) + '" aria-label="' + esc(t("run.search")) + '"></label></div>' +
          '<div class="cr-table-scroll" id="cr-report-table">' + reportRowsHtml(report) + "</div>" +
        "</div>" +
        '<aside class="card cr-templates"><div class="card-header"><div><h2>' + esc(t("results.messages")) + "</h2><p>" + esc(t("results.messagesHint")) + '</p></div></div><div class="card-body">' + (templates || '<div class="empty-inline">—</div>') + "</div></aside>" +
      "</div>" +
      "</div>";
  }

  function renderResults() {
    if (results.id) return reportDetailHtml();
    return '<div class="page" data-page="campaign-results">' +
      '<div class="page-header"><div><h1>' + esc(t("results.title")) + "</h1><p>" + esc(t("results.subtitle")) + '</p></div><div class="header-actions">' +
      '<button type="button" class="button secondary" data-action="results-reload">' + icon("refresh") + esc(t("results.refresh")) + "</button></div></div>" +
      reportListHtml() + "</div>";
  }

  function bindResults() {
    var input = document.getElementById("cr-report-search");
    if (!input) return;
    var timer = null;
    input.addEventListener("input", function () {
      clearTimeout(timer);
      timer = setTimeout(function () {
        results.query = input.value.trim();
        var el = document.getElementById("cr-report-table");
        if (el && results.report) el.innerHTML = reportRowsHtml(results.report);
      }, 150);
    });
  }

  function exportReport() {
    if (!results.report) return;
    var id = results.report.id;
    var go = function (format) {
      ui.bridge.send("campaign-report.export", { id: id, format: format }, 600000).then(function (data) {
        if (data && data.path) ui.toast(t("results.exported", { path: data.path }), "success");
      }).catch(function (error) { ui.toast(window.YAJES.ui.plainError(error && error.message), "error"); });
    };
    ui.showModal(t("results.exportTitle"), t("results.exportBody"), [
      { label: t("common.cancel"), kind: "ghost" },
      { label: t("results.exportCsv"), kind: "secondary", onClick: function () { go("csv"); } },
      { label: t("results.exportExcel"), kind: "primary", onClick: function () { go("xlsx"); } }
    ]);
  }

  // ----- Registration -----

  YAJES.events = YAJES.events || {};
  YAJES.events.campaignRun = onRunEvent;

  YAJES.registerToolPage("campaign-run", {
    titleKey: "run.title",
    render: function () { return renderRun(); },
    bind: bindRun,
    onState: function () { if (isRoute("campaign-run")) updateRunPage(false); },
    actions: {
      "run-connect": function () { send("campaign-run.connect"); },
      "run-show-whatsapp": function () { send("campaign-run.show-whatsapp"); },
      "run-start": function () { send("campaign-run.start"); },
      "run-pause": function () { send("campaign-run.pause"); },
      "run-skip-check": function () { send("campaign-run.skip-check"); },
      "run-resume": function () { send("campaign-run.resume"); },
      "run-stop": function () {
        var waiting = (run.info.state || "") === "waiting" || (run.info.state || "") === "checking";
        ui.confirmAction(t(waiting ? "run.cancelTitle" : "run.stopTitle"), t(waiting ? "run.cancelBody" : "run.stopBody"), t("run.stopConfirm"), function () {
          send("campaign-run.stop").then(function (data) { if (data && data.cancelled) ui.toast(t("run.cancelled"), "info"); }).catch(function () { });
        });
      },
      "run-new": function () {
        send("campaign-run.close").then(function () {
          run.info = { active: false, lastReportId: run.info.reportId || run.info.lastReportId || "" };
          run.rows = [];
          ui.navigate("campaigns");
        }).catch(function () { });
      },
      "run-open-results": function (element) { openReport(element.getAttribute("data-id") || ""); },
      "run-filter": function (element) {
        run.filter = element.getAttribute("data-filter") || "all";
        updateRunPage(true);
      }
    }
  });

  YAJES.registerToolPage("campaign-results", {
    titleKey: "results.title",
    render: function () { return renderResults(); },
    bind: bindResults,
    onState: function () { },
    actions: {
      "results-open": function (element) { openReport(element.getAttribute("data-id") || ""); },
      "results-back": function () { results.id = ""; results.report = null; loadResults(true); ui.render(); },
      "results-reload": function () { loadResults(true); ui.render(); },
      "results-export": exportReport,
      "results-templates": function () { results.templatesOpen = !results.templatesOpen; },
      "results-filter": function (element) {
        results.filter = element.getAttribute("data-filter") || "all";
        ui.render();
      },
      "results-toggle-row": function (element) {
        var i = Number(element.getAttribute("data-row"));
        results.expanded[i] = !results.expanded[i];
        element.classList.toggle("open", !!results.expanded[i]);
      },
      "results-delete": function () {
        var report = results.report;
        if (!report) return;
        ui.confirmAction(t("results.deleteTitle"), t("results.deleteBody", { name: report.name || "" }), t("results.delete"), function () {
          send("campaign-report.delete", { id: report.id }).then(function () {
            ui.toast(t("results.deleted"), "success");
            results.id = "";
            results.report = null;
            loadResults(true);
            ui.render();
          }).catch(function () { });
        });
      }
    }
  });
})();
