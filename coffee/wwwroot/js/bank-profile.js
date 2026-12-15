(() => {
    const input = document.querySelector('#ReferenceImage');
    const form = input.form;
    const preview = document.querySelector('#bank-preview');
    const original = preview.getAttribute('src');
    const message = document.querySelector('#scan-status');
    const button = form.querySelector('.bank-save');
    const bank = form.elements.BankName, number = form.elements.AccountNumber, name = form.elements.AccountName;
    const initial = [bank.value, number.value, name.value];
    let url, request;
    input.addEventListener('change', async () => {
        request?.abort();
        if (url) URL.revokeObjectURL(url);
        const file = input.files[0];
        button.disabled = false;
        input.setCustomValidity('');
        [bank.value, number.value, name.value] = initial;
        preview.hidden = !original;
        if (original) preview.src = original;
        if (!file) { message.textContent = 'Chưa chọn ảnh mới.'; return; }
        if (file.size > 2097152) {
            message.textContent = 'Ảnh vượt quá 2 MB. Hãy chọn ảnh nhỏ hơn.';
            input.setCustomValidity(message.textContent);
            return;
        }
        preview.src = url = URL.createObjectURL(file);
        preview.hidden = false;
        bank.value = number.value = name.value = '';
        button.disabled = true;
        message.textContent = 'Đang đọc mã QR…';
        const controller = request = new AbortController();
        try {
            const response = await fetch(input.dataset.scan, {
                method: 'POST', body: new FormData(form), signal: controller.signal
            });
            if (!response.ok) throw new Error();
            const { account, aliasBank } = await response.json();
            if (controller.signal.aborted) return;
            if (account) {
                bank.value = account.bankName;
                number.value = account.accountNumber;
                message.textContent = 'Đã đọc mã QR. Kiểm tra lại ngân hàng, số tài khoản và nhập tên chủ tài khoản trước khi lưu.';
            } else if (aliasBank) {
                bank.value = aliasBank;
                message.textContent = 'Mã QR chứa mã nhận tiền có chữ. Hãy nhập số tài khoản ngân hàng bằng số, kể cả số 0 ở đầu. Mã QR của đơn sẽ dùng số bạn nhập.';
            } else {
                message.textContent = 'Không đọc được mã QR chuyển khoản. Chọn ảnh rõ hơn hoặc nhập thông tin bên dưới để tạo QR từ tài khoản.';
            }
        } catch {
            if (controller.signal.aborted) return;
            message.textContent = 'Không thể kiểm tra ảnh. Vui lòng chọn lại hoặc tải lại trang.';
            input.setCustomValidity(message.textContent);
        } finally {
            if (!controller.signal.aborted) button.disabled = false;
        }
    });
})();
