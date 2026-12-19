document.addEventListener("click", event => {
    const button = event.target.closest("[data-show-dialog]");
    if (button) document.getElementById(button.dataset.showDialog)?.showModal();
});
document.addEventListener("change", event => {
    if (event.target.matches("[data-auto-submit]")) event.target.form.requestSubmit();
});
document.addEventListener("submit", event => {
    if (event.target.matches("[data-ask-delete]") &&
        !confirm("Xóa vĩnh viễn món, ảnh và các đánh giá? Chọn Ngừng bán nếu muốn giữ dữ liệu.")) event.preventDefault();
});
document.addEventListener("error", event => {
    const image = event.target;
    if (image instanceof HTMLImageElement && image.hasAttribute("data-menu-fallback")) {
        image.removeAttribute("data-menu-fallback");
        image.src = "/images/Menu/placeholder.svg";
    }
}, true);
