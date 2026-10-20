$(function () {
    function addLine() {
        if ($('.order-line').length >= 100) return;
        $('#lines').append($('#line-template').html());
    }
    $('#add-line').on('click', addLine);
    $('#lines').on('click', '.remove-line', function () { $(this).closest('.order-line').remove(); });
    $('#order-form').on('submit', function (event) {
        event.preventDefault();
        $('#order-error').text('');
        if (!$('.order-line').length) { $('#order-error').text('En az bir satır ekleyiniz.'); return; }
        $('.order-line').each(function (i) {
            $(this).find('.product').attr('name', 'Lines[' + i + '].ProductId');
            $(this).find('.quantity').attr('name', 'Lines[' + i + '].Quantity');
        });
        $('#save-order').prop('disabled', true);
        $.ajax({ url: this.action, type: 'POST', data: $(this).serialize() })
            .done(function (result) {
                if (result.success) window.location.href = result.redirectUrl;
                else $('#order-error').text(result.message);
            })
            .fail(function () { $('#order-error').text('İstek tamamlanamadı. Sipariş listesini kontrol ediniz; sayfayı yenileyerek tekrar deneyiniz.'); })
            .always(function () { $('#save-order').prop('disabled', false); });
    });
    addLine();
});
