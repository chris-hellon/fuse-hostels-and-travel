// The Help side panel: links to other guides open in the panel (not a page change), and Escape closes it.
export function attach(panel, dotnet) {
    const onClick = e => {
        const link = e.target.closest('a');
        const guide = link?.getAttribute('href')?.match(/^\/admin\/help\/([^/?#]+)\/([^/?#]+)$/);
        if (guide) {
            e.preventDefault();
            dotnet.invokeMethodAsync('Show', guide[1], guide[2]);
            panel.querySelector('.help-panel__body')?.scrollTo(0, 0);
        }
    };
    const onKey = e => { if (e.key === 'Escape') dotnet.invokeMethodAsync('Close'); };
    panel.addEventListener('click', onClick);
    document.addEventListener('keydown', onKey);
    return { detach: () => { panel.removeEventListener('click', onClick); document.removeEventListener('keydown', onKey); } };
}
