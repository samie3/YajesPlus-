// 1.0.28 design pass (not shipped): load after mock-bridge.js to give the pickers long lists, so screenshots show the
// search and Select all bars. window.__DESIGN_MANY = number of senders / templates / groups (0 = unchanged).
(function () {
  "use strict";
  var n = Number(window.__DESIGN_MANY || 0);
  var names = ["المبيعات", "الدعم الفني", "فرع الرياض", "فرع جدة", "التسويق", "خدمة العملاء", "الإدارة", "فرع الدمام", "الحملات", "المتجر", "التوظيف", "العروض"];
  var types = {};
  var wv = window.chrome && window.chrome.webview;
  if (!wv) return;
  var post = wv.postMessage, add = wv.addEventListener;
  wv.postMessage = function (msg) { types[msg.id] = msg.type; return post.apply(this, arguments); };
  wv.addEventListener = function (name, fn) {
    if (name !== "message") return add.apply(this, arguments);
    return add.call(this, name, function (event) {
      var d = event && event.data;
      if (d && d.type === "bridgeResponse" && d.ok && d.data) {
        var type = types[d.id], i;
        if (type === "campaign.launch-info" && Array.isArray(d.data.accounts)) {
          for (i = d.data.accounts.length; i < n; i++) d.data.accounts.push({ sessionId: "s" + (i + 1), name: names[i % names.length], primary: false });
        }
        if (type === "templates.state" && Array.isArray(d.data.customs)) {
          for (i = d.data.customs.length; i < n; i++) d.data.customs.push({ id: "t" + (i + 1), name: "قالب " + names[i % names.length], text: "مرحبا [الاسم]" });
        }
      }
      // window.__DESIGN_DELAY: hold every answer but the first ("ready") this long, to see each page's loading state.
      var delay = Number(window.__DESIGN_DELAY || 0);
      if (delay && d && d.type === "bridgeResponse" && types[d.id] !== "ready") { setTimeout(function () { fn(event); }, delay); return; }
      return fn(event);
    });
  };
})();
