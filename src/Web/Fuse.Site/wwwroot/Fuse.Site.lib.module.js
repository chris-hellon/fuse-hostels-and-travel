// Blazor runs this as the page arrives (a JavaScript initializer: before WebAssembly has downloaded), so photos still
// on their way show the site's bouncing dots from the first moment, on the server-drawn page and every page after.

/** Marks each photo (an <img>, or an element with a background-image) with .photo-loading until it has loaded. */
export function beforeWebStart() {
    watchPhotos();
}

const backgroundUrl = /url\(\s*['"]?([^'")]+)['"]?\s*\)/;
/** The photo each element is being watched for (an element given another photo is watched again). */
const watching = new WeakMap();

function track(el) {
    // Not the logo and icons: SVGs, and anything in the header.
    if (el.closest('header, [data-no-loader]')) return;
    const img = el.tagName === 'IMG';
    const src = img ? el.currentSrc || el.getAttribute('src') : backgroundUrl.exec(el.style.backgroundImage || '')?.[1];
    if (!src || /\.svg(\?|$)/i.test(src) || src.startsWith('data:')) {
        el.classList.remove('photo-loading');
        return;
    }
    if (watching.get(el) === src) return;
    watching.set(el, src);

    // For a background, an image of the same address: the browser fetches it once, for both.
    const probe = img ? el : Object.assign(new Image(), { src });
    if (probe.complete && probe.naturalWidth > 0) {
        el.classList.remove('photo-loading');
        return;
    }
    el.classList.add('photo-loading');
    // The dots sit over a background element (its ::after), which needs a box to sit in.
    if (!img && getComputedStyle(el).position === 'static') el.classList.add('photo-loading--static');
    const done = () => {
        if (watching.get(el) === src) el.classList.remove('photo-loading', 'photo-loading--static');
    };
    probe.addEventListener('load', done, { once: true });
    probe.addEventListener('error', done, { once: true });
}

function scan(root) {
    if (root.nodeType !== 1) return;
    if (root.matches('img, [style*="background-image"]')) track(root);
    root.querySelectorAll('img, [style*="background-image"]').forEach(track);
}

function watchPhotos() {
    scan(document.body);
    // Blazor adds and changes elements (a page's content once it loads, the next slide, another page): watch those.
    new MutationObserver(changes => {
        for (const change of changes) {
            if (change.type === 'attributes') scan(change.target);
            else change.addedNodes.forEach(scan);
        }
    }).observe(document.body, { childList: true, subtree: true, attributes: true, attributeFilter: ['src', 'style'] });
}
