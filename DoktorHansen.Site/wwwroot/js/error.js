function copyTraceId() {
    const el = document.getElementById("trace-id");
    if (!el) return;

    const text = el.innerText;
    navigator.clipboard.writeText(text).then(() => {
        window.showToast?.("Trace ID copied to clipboard!", { type: "success" });
    }).catch(err => {
        console.error("Failed to copy Trace ID:", err);
        window.showToast?.("Failed to copy Trace ID", { type: "error" });
    });
}

function expandAllDetails() {
    document.querySelectorAll('details').forEach(d => d.open = true);
    window.showToast?.("Expanded developer details", { type: "info" });
}

function collapseAllDetails() {
    document.querySelectorAll('details').forEach(d => d.open = false);
    window.showToast?.("Collapsed developer details", { type: "info" });
}

function toggleScroll() {
    const cells = document.querySelectorAll("#stack-table td.stack-line");
    if (!cells.length) return;

    // Default is 'whitespace-pre' (scroll). Toggle to wrapped.
    const isScrolling = cells[0].classList.contains("whitespace-pre");
    cells.forEach(cell => {
        if (isScrolling) {
            // Switch to wrapped mode
            cell.classList.remove("whitespace-pre", "overflow-x-auto");
            cell.classList.add("whitespace-pre-wrap", "break-words");
        } else {
            // Switch back to scrolling mode
            cell.classList.remove("whitespace-pre-wrap", "break-words");
            cell.classList.add("whitespace-pre", "overflow-x-auto");
        }
    });

    window.showToast?.(isScrolling ? "Wrap enabled" : "Horizontal scroll enabled", { type: "info" });
}