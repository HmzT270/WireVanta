const statusText = document.getElementById('status');
let delay = 500;
let requestId;
let timer;
function requestHealth() {
  requestId = crypto.randomUUID();
  chrome.webview.postMessage({
    version: 1, type: 'request', requestId, operation: 'health.get',
    timestampUtcMs: Date.now(), payload: {},
  });
  timer = setTimeout(retry, 5500);
}
function retry() {
  statusText.textContent = 'Waiting for the local service…';
  setTimeout(requestHealth, delay + Math.random() * 200);
  delay = Math.min(delay * 2, 15000);
}
chrome.webview.addEventListener('message', ({ data }) => {
  if (data.requestId !== requestId) return;
  clearTimeout(timer);
  if (data.status !== 'ok' || data.payload.state !== 'ready') {
    retry();
    return;
  }
  statusText.textContent = 'Local service connected';
  delay = 500;
  setTimeout(requestHealth, 2000);
});
requestHealth();
