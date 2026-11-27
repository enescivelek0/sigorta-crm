// SigortaCRM – küçük arayüz yardımcıları (framework gerektirmez)
(function () {
    if (window.lucide) lucide.createIcons();

    // Mobil kenar çubuğu
    const sidebar = document.getElementById('sidebar');
    const backdrop = document.getElementById('backdrop');
    const setSidebar = open => {
        sidebar.classList.toggle('-translate-x-full', !open);
        backdrop.classList.toggle('hidden', !open);
        document.body.classList.toggle('overflow-hidden', open);
    };
    document.querySelectorAll('[data-sidebar-open]').forEach(b => b.addEventListener('click', () => setSidebar(true)));
    document.querySelectorAll('[data-sidebar-close]').forEach(b => b.addEventListener('click', () => setSidebar(false)));
    document.addEventListener('keydown', e => { if (e.key === 'Escape') setSidebar(false); });

    // Koyu / açık tema
    document.querySelectorAll('[data-theme-toggle]').forEach(b => b.addEventListener('click', () => {
        const dark = document.documentElement.classList.toggle('dark');
        try { localStorage.setItem('theme', dark ? 'dark' : 'light'); } catch (e) { }
    }));

    // Bildirimler: kapat ve 5 sn sonra kendiliğinden kaybol
    document.querySelectorAll('[data-toast]').forEach(t => {
        const close = () => { t.style.transition = 'opacity .2s, transform .2s'; t.style.opacity = '0'; t.style.transform = 'translateY(6px)'; setTimeout(() => t.remove(), 200); };
        t.querySelector('[data-toast-close]')?.addEventListener('click', close);
        setTimeout(close, 5000);
    });

    // Onay isteyen formlar
    document.querySelectorAll('form[data-confirm]').forEach(f => f.addEventListener('submit', e => {
        if (!confirm(f.dataset.confirm)) e.preventDefault();
    }));

    // Gönderimde butonu kilitle ve yükleniyor göster
    document.querySelectorAll('form[data-loading]').forEach(f => f.addEventListener('submit', e => {
        if (window.jQuery && jQuery(f).valid && !jQuery(f).valid()) return;
        const b = f.querySelector('[type=submit],button:not([type])');
        if (!b) return;
        b.disabled = true;
        b.innerHTML = '<svg class="size-4 animate-spin" viewBox="0 0 24 24" fill="none"><circle cx="12" cy="12" r="10" stroke="currentColor" stroke-opacity=".25" stroke-width="3"/><path d="M22 12a10 10 0 0 0-10-10" stroke="currentColor" stroke-width="3" stroke-linecap="round"/></svg>' + f.dataset.loading;
    }));
})();
