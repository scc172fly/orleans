(() => {
  const sidebar = document.querySelector('#starlight__sidebar .sidebar-content');
  const originalTheme = document.querySelector('starlight-theme-select');
  if (sidebar && originalTheme && !sidebar.querySelector('.mobile-theme')) {
    const mobileTheme = originalTheme.cloneNode(true);
    mobileTheme.classList.add('md:sl-hidden');
    mobileTheme.style.cssText = 'padding:.75rem 1rem';
    sidebar.prepend(mobileTheme);
  }
  const themeSelectors = document.querySelectorAll('starlight-theme-select select');
  const systemTheme = window.matchMedia('(prefers-color-scheme: light)');
  function applyTheme(value) {
    document.documentElement.dataset.theme = value === 'auto' ? (systemTheme.matches ? 'light' : 'dark') : value;
    for (const selector of themeSelectors) selector.value = value;
  }
  let theme = localStorage.getItem('starlight-theme') || 'auto';
  applyTheme(theme);
  for (const selector of themeSelectors) {
    selector.addEventListener('change', () => {
      theme = selector.value;
      if (theme === 'auto') localStorage.removeItem('starlight-theme');
      else localStorage.setItem('starlight-theme', theme);
      applyTheme(theme);
    });
  }
  systemTheme.addEventListener('change', () => { if (theme === 'auto') applyTheme(theme); });
  const menu = document.querySelector('starlight-menu-button');
  const menuButton = menu?.querySelector('button');
  menuButton?.addEventListener('click', () => {
    const expanded = menu.getAttribute('aria-expanded') !== 'true';
    menu.setAttribute('aria-expanded', String(expanded));
    menuButton.setAttribute('aria-expanded', String(expanded));
    document.body.toggleAttribute('data-mobile-menu-expanded', expanded);
  });
  const button = document.querySelector('[data-offline-search]');
  if (!button) return;
  let indexPromise;
  const dialog = document.createElement('dialog');
  dialog.innerHTML = '<form method="dialog"><button aria-label="关闭搜索">关闭</button></form><label>搜索文档 <input type="search" placeholder="输入关键词" autocomplete="off"></label><p role="status"></p><ol></ol>';
  dialog.style.cssText = 'width:min(42rem,90vw);max-height:80vh;background:var(--sl-color-bg);color:var(--sl-color-text);border:1px solid var(--sl-color-gray-5);border-radius:.5rem;padding:1.5rem';
  document.body.append(dialog);
  const input = dialog.querySelector('input');
  const status = dialog.querySelector('[role=status]');
  const list = dialog.querySelector('ol');
  input.style.cssText = 'width:100%;padding:.5rem;background:var(--sl-color-bg);color:var(--sl-color-text);border:1px solid var(--sl-color-gray-3)';
  function loadIndex() {
    if (!indexPromise) indexPromise = new Promise((resolve, reject) => {
      const script = document.createElement('script');
      script.src = button.dataset.index;
      script.onload = () => resolve(window.orleansOfflineSearchIndex);
      script.onerror = () => reject(new Error('搜索索引加载失败'));
      document.head.append(script);
    });
    return indexPromise;
  }
  button.addEventListener('click', async () => {
    dialog.showModal();
    input.focus();
    status.textContent = '正在加载搜索索引…';
    try {
      await loadIndex();
      status.textContent = '请输入关键词';
      input.dispatchEvent(new Event('input'));
    } catch (error) {
      status.textContent = error.message;
    }
  });
  let timer;
  input.addEventListener('input', () => {
    clearTimeout(timer);
    timer = setTimeout(async () => {
      const query = input.value.trim().toLocaleLowerCase();
      list.replaceChildren();
      if (!query) { status.textContent = '请输入关键词'; return; }
      const index = await loadIndex();
      const words = query.split(/\s+/);
      const matches = index.filter((entry) => words.every((word) => entry[2].includes(word)));
      matches.sort((a, b) => Number(b[0].toLocaleLowerCase().includes(query)) - Number(a[0].toLocaleLowerCase().includes(query)));
      status.textContent = `找到 ${matches.length} 个页面，显示前 ${Math.min(matches.length, 30)} 个`;
      for (const [title, path] of matches.slice(0, 30)) {
        const item = document.createElement('li');
        const link = document.createElement('a');
        link.textContent = title;
        link.href = new URL(path, new URL(button.dataset.root, document.baseURI)).href;
        item.append(link);
        list.append(item);
      }
    }, 150);
  });
})();
