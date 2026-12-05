(function () {
    'use strict';

    const csrfToken = document.querySelector('meta[name="csrf-token"]')?.getAttribute('content') || '';

    const els = {
        drawer: document.getElementById('fc-cart-drawer'),
        drawerBackdrop: document.getElementById('fc-cart-backdrop'),
        drawerOpenBtn: document.getElementById('fc-cart-open'),
        drawerCloseBtn: document.getElementById('fc-cart-close'),
        badge: document.getElementById('fc-cart-badge'),
        countLabel: document.getElementById('fc-drawer-count-label'),
        shippingMsg: document.getElementById('fc-shipping-msg'),
        shippingBar: document.getElementById('fc-shipping-bar'),
        itemsContainer: document.getElementById('fc-drawer-items'),
        couponForm: document.getElementById('fc-drawer-coupon-form'),
        couponInput: document.getElementById('fc-drawer-coupon-input'),
        couponBadge: document.getElementById('fc-drawer-coupon-badge'),
        couponCode: document.getElementById('fc-drawer-coupon-code'),
        couponRemove: document.getElementById('fc-drawer-coupon-remove'),
        subtotal: document.getElementById('fc-drawer-subtotal'),
        discountRow: document.getElementById('fc-drawer-discount-row'),
        discount: document.getElementById('fc-drawer-discount'),
        total: document.getElementById('fc-drawer-total'),
        checkoutBtn: document.getElementById('fc-drawer-checkout-btn'),
        toast: document.getElementById('fc-toast'),
        mobileDrawer: document.getElementById('fc-mobile-drawer'),
        mobileOpen: document.getElementById('fc-mobile-menu-open'),
        mobileClose: document.getElementById('fc-mobile-menu-close'),
        mobileBackdrop: document.getElementById('fc-mobile-backdrop')
    };

    let toastTimer = null;

    function formatEgp(amount) {
        return Number(amount || 0).toLocaleString('en-US', {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        }) + ' EGP';
    }

    function showToast(message) {
        if (!els.toast || !message) return;
        els.toast.textContent = message;
        els.toast.classList.remove('hidden');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(() => els.toast.classList.add('hidden'), 3200);
    }

    async function apiRequest(url, method = 'GET', body = null) {
        const headers = { 'Accept': 'application/json' };
        if (method !== 'GET') {
            headers['Content-Type'] = 'application/json';
            if (csrfToken) headers['RequestVerificationToken'] = csrfToken;
        }
        const res = await fetch(url, {
            method,
            headers,
            body: body ? JSON.stringify(body) : null
        });
        return await res.json();
    }

    function openCartDrawer() {
        if (!els.drawer) return;
        els.drawer.classList.remove('hidden');
        els.drawer.setAttribute('aria-hidden', 'false');
        document.body.classList.add('overflow-hidden');
    }

    function closeCartDrawer() {
        if (!els.drawer) return;
        els.drawer.classList.add('hidden');
        els.drawer.setAttribute('aria-hidden', 'true');
        document.body.classList.remove('overflow-hidden');
    }

    function renderCart(cart) {
        if (!cart) return;

        if (els.badge) els.badge.textContent = cart.totalItems ?? 0;
        if (els.countLabel) els.countLabel.textContent = `${cart.totalItems ?? 0} ${(cart.totalItems === 1 ? 'Item' : 'Items')}`;

        if (els.shippingMsg && els.shippingBar) {
            els.shippingBar.style.width = `${cart.freeShippingProgressPercent ?? 0}%`;
            if (cart.qualifiesForFreeShipping) {
                els.shippingMsg.textContent = 'YOU UNLOCKED FREE EGYPTWIDE SHIPPING';
            } else if ((cart.totalItems ?? 0) === 0) {
                els.shippingMsg.textContent = `FREE SHIPPING OVER ${Number(cart.freeShippingThreshold || 0).toLocaleString('en-US')} EGP`;
            } else {
                els.shippingMsg.textContent = `ADD ${formatEgp(cart.remainingForFreeShipping)} MORE FOR FREE SHIPPING`;
            }
        }

        if (els.subtotal) els.subtotal.textContent = formatEgp(cart.subtotal);
        if (els.total) els.total.textContent = formatEgp(cart.estimatedTotalBeforeShipping);

        if (els.discountRow && els.discount) {
            if ((cart.discountAmount || 0) > 0) {
                els.discountRow.classList.remove('hidden');
                els.discountRow.classList.add('flex');
                els.discount.textContent = `-${formatEgp(cart.discountAmount)}`;
            } else {
                els.discountRow.classList.add('hidden');
                els.discountRow.classList.remove('flex');
            }
        }

        if (els.couponBadge && els.couponCode) {
            if (cart.appliedCouponCode) {
                els.couponBadge.classList.remove('hidden');
                els.couponBadge.classList.add('flex');
                els.couponCode.textContent = cart.appliedCouponCode;
            } else {
                els.couponBadge.classList.add('hidden');
                els.couponBadge.classList.remove('flex');
            }
        }

        if (!els.itemsContainer) return;

        if (!cart.items || cart.items.length === 0) {
            els.itemsContainer.innerHTML = '<div class="py-16 text-center text-xs uppercase tracking-editorial text-fc-muted">Your bag is empty.</div>';
            if (els.checkoutBtn) els.checkoutBtn.classList.add('pointer-events-none', 'opacity-40');
            return;
        }

        if (els.checkoutBtn) els.checkoutBtn.classList.remove('pointer-events-none', 'opacity-40');

        els.itemsContainer.innerHTML = cart.items.map(item => `
            <div class="py-4 flex gap-4">
                <img src="${item.imageUrl || '/images/products/hoodie-obsidian-front.svg'}" alt="${escapeHtml(item.name)}"
                     class="w-20 h-24 object-cover bg-black border border-fc-border shrink-0" />
                <div class="flex-1 min-w-0 flex flex-col justify-between">
                    <div>
                        <div class="flex items-start justify-between gap-2">
                            <p class="text-xs font-bold uppercase tracking-wider text-fc-text truncate">${escapeHtml(item.name)}</p>
                            <button type="button" data-remove-item="${item.id}" class="text-[10px] uppercase tracking-wider text-fc-muted hover:text-fc-text">Remove</button>
                        </div>
                        <p class="text-[11px] text-fc-muted mt-1">${escapeHtml(item.variantSummary || '')}</p>
                    </div>
                    <div class="flex items-center justify-between mt-3">
                        <div class="inline-flex items-center border border-fc-border">
                            <button type="button" data-qty-update="${item.id}" data-qty="${item.quantity - 1}"
                                    class="px-2.5 py-1 text-xs hover:bg-fc-bg">&minus;</button>
                            <span class="px-3 py-1 text-xs font-semibold">${item.quantity}</span>
                            <button type="button" data-qty-update="${item.id}" data-qty="${item.quantity + 1}"
                                    class="px-2.5 py-1 text-xs hover:bg-fc-bg">+</button>
                        </div>
                        <span class="text-xs font-semibold">${formatEgp(item.lineTotal)}</span>
                    </div>
                </div>
            </div>
        `).join('');
    }

    function escapeHtml(str) {
        return String(str || '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    async function refreshCart() {
        try {
            const cart = await apiRequest('/Cart/Drawer');
            renderCart(cart);
        } catch (err) {
            console.error('Cart load error:', err);
        }
    }

    async function addVariant(variantId, quantity = 1) {
        const res = await apiRequest('/Cart/Add', 'POST', { variantId: Number(variantId), quantity: Number(quantity) });
        renderCart(res.cart);
        showToast(res.message);
        if (res.succeeded) openCartDrawer();
    }

    async function addBundle(bundleId, selectedVariants, quantity = 1) {
        const res = await apiRequest('/Cart/AddBundle', 'POST', {
            bundleId: Number(bundleId),
            selectedVariants,
            quantity: Number(quantity)
        });
        renderCart(res.cart);
        showToast(res.message);
        if (res.succeeded) openCartDrawer();
    }

    els.drawerOpenBtn?.addEventListener('click', () => {
        refreshCart();
        openCartDrawer();
    });
    els.drawerCloseBtn?.addEventListener('click', closeCartDrawer);
    els.drawerBackdrop?.addEventListener('click', closeCartDrawer);

    els.mobileOpen?.addEventListener('click', () => els.mobileDrawer?.classList.remove('hidden'));
    els.mobileClose?.addEventListener('click', () => els.mobileDrawer?.classList.add('hidden'));
    els.mobileBackdrop?.addEventListener('click', () => els.mobileDrawer?.classList.add('hidden'));

    function slowScrollTo(targetEl, duration = 1100) {
        if (!targetEl) return;
        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
            targetEl.scrollIntoView();
            return;
        }
        const headerOffset = 84;
        const startY = window.scrollY;
        const targetY = Math.max(0, targetEl.getBoundingClientRect().top + startY - headerOffset);
        const distance = targetY - startY;
        let startTime = null;

        function easeInOutCubic(t) {
            return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2;
        }

        function step(timestamp) {
            if (!startTime) startTime = timestamp;
            const elapsed = timestamp - startTime;
            const progress = Math.min(elapsed / duration, 1);
            window.scrollTo(0, startY + distance * easeInOutCubic(progress));
            if (progress < 1) {
                window.requestAnimationFrame(step);
            }
        }

        window.requestAnimationFrame(step);
    }

    document.addEventListener('click', async (e) => {
        const smoothLink = e.target.closest('[data-smooth-scroll]');
        if (smoothLink) {
            const selector = smoothLink.dataset.smoothScroll;
            const target = selector ? document.querySelector(selector) : null;
            if (target) {
                e.preventDefault();
                els.mobileDrawer?.classList.add('hidden');
                slowScrollTo(target, 1100);
                return;
            }
        }

        const quickAddBtn = e.target.closest('[data-quick-add-variant]');
        if (quickAddBtn) {
            e.preventDefault();
            await addVariant(quickAddBtn.dataset.quickAddVariant, 1);
            return;
        }

        const qtyBtn = e.target.closest('[data-qty-update]');
        if (qtyBtn) {
            const itemId = Number(qtyBtn.dataset.qtyUpdate);
            const qty = Number(qtyBtn.dataset.qty);
            const res = await apiRequest('/Cart/Update', 'POST', { cartItemId: itemId, quantity: qty });
            renderCart(res.cart);
            return;
        }

        const removeBtn = e.target.closest('[data-remove-item]');
        if (removeBtn) {
            const itemId = Number(removeBtn.dataset.removeItem);
            const res = await apiRequest('/Cart/Remove', 'POST', { cartItemId: itemId });
            renderCart(res.cart);
            showToast(res.message);
            return;
        }

        const copyBtn = e.target.closest('[data-copy-text]');
        if (copyBtn) {
            navigator.clipboard?.writeText(copyBtn.dataset.copyText);
            showToast('Copied to clipboard');
            return;
        }

        const faqBtn = e.target.closest('[data-accordion-toggle]');
        if (faqBtn) {
            const target = document.getElementById(faqBtn.dataset.accordionToggle);
            if (target) target.classList.toggle('hidden');
        }
    });

    els.couponForm?.addEventListener('submit', async (e) => {
        e.preventDefault();
        const code = els.couponInput?.value?.trim();
        if (!code) return;
        const res = await apiRequest('/Cart/ApplyCoupon', 'POST', { code });
        renderCart(res.cart);
        showToast(res.message);
        if (res.succeeded && els.couponInput) els.couponInput.value = '';
    });

    els.couponRemove?.addEventListener('click', async () => {
        const res = await apiRequest('/Cart/RemoveCoupon', 'POST');
        renderCart(res.cart);
        showToast(res.message);
    });

    window.FCStore = {
        addVariant,
        addBundle,
        refreshCart,
        openCartDrawer,
        showToast,
        apiRequest,
        formatEgp
    };

    refreshCart();

    if (window.location.hash === '#shop-section') {
        const target = document.getElementById('shop-section');
        if (target) {
            setTimeout(() => slowScrollTo(target, 1100), 80);
        }
    }

    const heroVideo = document.getElementById('fc-hero-video');
    if (heroVideo && window.matchMedia) {
        const motionQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
        const syncHeroMotion = (mq) => {
            if (mq.matches) {
                heroVideo.pause();
                heroVideo.removeAttribute('autoplay');
            } else if (heroVideo.paused) {
                heroVideo.play().catch(() => { });
            }
        };
        syncHeroMotion(motionQuery);
        motionQuery.addEventListener?.('change', syncHeroMotion);
    }
})();
